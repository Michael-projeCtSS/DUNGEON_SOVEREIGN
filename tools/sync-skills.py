"""Synchronise project skills from the canonical source `skills/` into `.agents/skills` (Codex) and `.claude/skills` (Claude).

    python tools/sync-skills.py           copy canonical project skills into both agent folders
    python tools/sync-skills.py --check   report drift (exit 1 if a copy differs or frontmatter is invalid), copy nothing

Only folders present in `skills/` are touched; imported third-party skills that live only in the agent folders stay
unchanged. Codex receives changes through Git (its clone pulls main); never write into another agent's worktree.
"""
import hashlib
import shutil
import sys
from pathlib import Path

r = Path(__file__).resolve().parents[1]
targets = [r / ".agents" / "skills", r / ".claude" / "skills"]


def digest(folder: Path) -> str:
    h = hashlib.sha256()
    for f in sorted(p for p in folder.rglob("*") if p.is_file()):
        h.update(f.relative_to(folder).as_posix().encode())
        h.update(f.read_bytes().replace(b"\r\n", b"\n"))
    return h.hexdigest()[:12]


def frontmatter_ok(src: Path) -> str | None:
    text = (src / "SKILL.md").read_text(encoding="utf-8")
    if not text.startswith("---"):
        return "missing frontmatter"
    head = text.split("---", 2)[1]
    fields = dict(line.split(":", 1) for line in head.strip().splitlines() if ":" in line)
    if fields.get("name", "").strip() != src.name:
        return f"name '{fields.get('name', '').strip()}' != folder"
    if not fields.get("description", "").strip():
        return "empty description"
    return None


check = "--check" in sys.argv
bad = 0
for src in sorted((r / "skills").iterdir()):
    if not (src / "SKILL.md").is_file():
        continue
    problem = frontmatter_ok(src)
    if problem:
        print(f"INVALID {src.name}: {problem}")
        bad += 1
    want = digest(src)
    for dest in [t / src.name for t in targets]:
        same = dest.is_dir() and digest(dest) == want
        if check:
            if not same:
                print(f"DRIFT   {dest.relative_to(r)} (canonical {want})")
                bad += 1
        elif not same:
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copytree(src, dest, dirs_exist_ok=True)
            print(f"synced  {dest.relative_to(r)}")
print(("Skills check: " if check else "Project skills synchronized; imported third-party skills unchanged. ") + (f"{bad} problem(s)" if bad else "OK"))
sys.exit(1 if bad and check else 0)

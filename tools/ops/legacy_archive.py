#!/usr/bin/env python3
"""Legacy Purge archive (CP052, Claude).

  archive <plan.txt> <BATCH> --reason "..." [--successor "..."]
      copies every '#exclusive' asset of a U09PurgePlan output (+ its .meta) to
      STUDIO/08_LEGACY_ARCHIVE/archive/<BATCH>/ keeping the Unity folder structure, writes MANIFEST.json (sha256, size, git
      tracked + last commit, reason, successor) and RESTORE.md, then re-reads every copy and compares hashes.
  verify <BATCH>      re-hashes the archive against its manifest.
  delete <BATCH>      removes the originals only when verify passes (git rm for tracked files, unlink for local ones).
  restore <BATCH>     copies the archive back into the project (Unity re-imports with the same GUIDs from the .meta files).

The archive lives outside Assets, so Unity never imports it. CP058/CP059: it lives inside the repo folder (STUDIO/08_LEGACY_ARCHIVE/archive, gitignored) -
the sibling folder ../DS_LEGACY_ARCHIVE was lost in a disk clean-up on 17.12.2026 - and every MANIFEST.json is also
copied to docs/production/legacy_manifests/ (tracked), so the file list, hashes and restore commits survive the archive.
Override the location with the DS_LEGACY_ARCHIVE environment variable (e.g. a second disk). Local-only (gitignored, e.g. Meshy-derived) files are
archived like the rest: git history is not a backup for them. Nothing here is published.
"""
import argparse, hashlib, json, shutil, subprocess, sys
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
UP = ROOT / 'Unity' / 'DUNGEON SOVEREIGN'
import os
ARCH = Path(os.environ.get('DS_LEGACY_ARCHIVE') or ROOT / 'STUDIO' / '08_LEGACY_ARCHIVE' / 'archive')   # CP059 studio layout
MANIFESTS = ROOT / 'docs' / 'production' / 'legacy_manifests'


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()


def git(*a):
    return subprocess.run(['git', *a], cwd=ROOT, capture_output=True, text=True, encoding='utf-8')


def plan_paths(plan):
    out, on = [], False
    for l in Path(plan).read_text(encoding='utf-8').splitlines():
        if l.startswith('#'):
            on = l.strip() == '#exclusive'
        elif on and l.strip():
            out.append(l.strip())
    return out


def archive(a):
    dst = ARCH / a.batch
    if (dst / 'MANIFEST.json').exists():
        sys.exit(f'{a.batch} already archived')
    files = []
    for asset in plan_paths(a.plan):
        for rel in (asset, asset + '.meta'):
            src = UP / rel
            if not src.is_file():
                continue
            repo_rel = src.relative_to(ROOT).as_posix()
            tracked = bool(git('ls-files', '--', repo_rel).stdout.strip())
            last = git('log', '-1', '--format=%h %ad', '--date=short', '--', repo_rel).stdout.strip() if tracked else ''
            out = dst / 'Unity' / rel
            out.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(src, out)
            files.append(dict(path=rel, sha256=sha(src), bytes=src.stat().st_size, git_tracked=tracked, last_commit=last))
    head = git('rev-parse', '--short', 'HEAD').stdout.strip()
    man = dict(batch=a.batch, created_utc=datetime.now(timezone.utc).isoformat(timespec='seconds'), project_head=head,
               reason=a.reason, successor=a.successor, files=files, total_bytes=sum(f['bytes'] for f in files),
               local_only=sum(not f['git_tracked'] for f in files))
    (dst / 'MANIFEST.json').write_text(json.dumps(man, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    MANIFESTS.mkdir(parents=True, exist_ok=True)
    (MANIFESTS / f'{a.batch}.json').write_text(json.dumps(man, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    (dst / 'RESTORE.md').write_text(
        f'# {a.batch} · odzyskanie\n\nPowód archiwizacji: {a.reason}\n\nNastępca: {a.successor}\n\n'
        f'Kopia z HEAD `{head}`; struktura `Unity/Assets/...` jak w projekcie, z plikami .meta (te same GUID).\n\n'
        f'Odzyskanie: `python tools/ops/legacy_archive.py restore {a.batch}` (z katalogu repo), potem odśwież AssetDatabase w Unity.\n'
        f'Ręcznie: skopiuj zawartość `Unity/` do `Unity/DUNGEON SOVEREIGN/`. Pliki śledzone w git można też przywrócić z historii '
        f'(`git checkout {head} -- <ścieżka>`); pliki lokalne (bez git) są tylko tutaj.\n', encoding='utf-8')
    return verify(a)


def verify(a):
    dst = ARCH / a.batch
    man = json.loads((dst / 'MANIFEST.json').read_text(encoding='utf-8'))
    bad = [f['path'] for f in man['files'] if not (dst / 'Unity' / f['path']).is_file() or sha(dst / 'Unity' / f['path']) != f['sha256']]
    print(f'{a.batch}: {len(man["files"])} files, {man["total_bytes"] / 1e6:.1f} MB, local-only {man["local_only"]}, verify '
          + ('PASS' if not bad else f'FAIL {bad[:5]}'))
    return 0 if not bad else 1


def delete(a):
    if verify(a):
        sys.exit('archive verify failed: nothing deleted')
    man = json.loads((ARCH / a.batch / 'MANIFEST.json').read_text(encoding='utf-8'))
    n = 0
    for f in man['files']:
        p = UP / f['path']
        if not p.is_file():
            continue
        if f['git_tracked']:
            git('rm', '-q', '--', p.relative_to(ROOT).as_posix())
        else:
            p.unlink()
        n += 1
    print(f'{a.batch}: deleted {n} files from the project')
    return 0


def restore(a):
    if verify(a):
        sys.exit('archive verify failed')
    man = json.loads((ARCH / a.batch / 'MANIFEST.json').read_text(encoding='utf-8'))
    for f in man['files']:
        out = UP / f['path']
        out.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(ARCH / a.batch / 'Unity' / f['path'], out)
    print(f'{a.batch}: restored {len(man["files"])} files; refresh the AssetDatabase')
    return 0


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    sp = ap.add_subparsers(dest='cmd', required=True)
    x = sp.add_parser('archive'); x.add_argument('plan'); x.add_argument('batch'); x.add_argument('--reason', required=True); x.add_argument('--successor', default='')
    for c in ('verify', 'delete', 'restore'):
        sp.add_parser(c).add_argument('batch')
    a = ap.parse_args()
    sys.exit({'archive': archive, 'verify': verify, 'delete': delete, 'restore': restore}[a.cmd](a))

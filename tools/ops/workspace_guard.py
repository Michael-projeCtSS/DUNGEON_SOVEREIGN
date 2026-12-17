#!/usr/bin/env python3
"""Workspace guard (U09-CP058, after the loss of the sibling agent folders on 17.12.2026).

  check                 every workspace and archive of tools/ops/workspaces.json: folder present, git healthy,
                        registered worktrees present (no 'prunable'), unpushed commits, uncommitted files,
                        legacy archive files vs their committed manifests, age of the last snapshot. Exit 1 on problems.
  snapshot [--dest D]   for each present workspace: SNAPSHOT.json (HEAD, branch, status), a git bundle of the commits
                        that exist on no remote, and a zip of uncommitted files (modified + untracked) plus the
                        gitignored-but-valuable globs ('keep_ignored'). Default destination: STUDIO/09_BACKUPS/snapshots
                        (gitignored, outside Unity Assets). Pass --dest on another disk for a second copy.

Read-only towards the workspaces: never runs prune, gc, reset, checkout or stash; never writes in another agent's tree.
Nothing is published. Snapshots of other agents' trees stay local (they may hold licence-restricted Meshy/Mirli files).
"""
import argparse, fnmatch, hashlib, json, os, subprocess, sys, time, zipfile
from datetime import datetime, timezone
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import studio_paths as SP  # noqa: E402
ROOT = SP.MAIN_ROOT
BASE = ROOT                      # CP059: every workspace lives inside DUNGEON_SOVEREIGN
CFG = json.loads((ROOT / 'tools' / 'ops' / 'workspaces.json').read_text(encoding='utf-8'))
SKIP_DIRS = {'.git', '.worktrees', 'snapshots', 'archive', 'Library', 'Temp', 'Logs', 'obj', 'UserSettings', 'node_modules', '__pycache__', 'backups', 'recovery'}


def git(cwd, *a):
    r = subprocess.run(['git', *a], cwd=cwd, capture_output=True, text=True, encoding='utf-8', errors='replace')
    return r.stdout.strip(), r.returncode


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()


def status(ws):
    p = BASE / ws['path']
    s = dict(id=ws['id'], agent=ws['agent'], path=ws['path'], present=p.is_dir())
    if not s['present']:
        return s
    head, rc = git(p, 'rev-parse', 'HEAD')
    s['git'] = rc == 0
    if rc:
        return s
    s['head'] = head[:12]
    s['branch'] = git(p, 'rev-parse', '--abbrev-ref', 'HEAD')[0]
    porc = git(p, 'status', '--porcelain=v1', '-uall')[0].splitlines()
    s['uncommitted'] = len(porc)
    s['unpushed'] = int(git(p, 'rev-list', '--count', '--branches', '--not', '--remotes')[0] or 0)
    s['unpushed_branches'] = [b for b in git(p, 'for-each-ref', '--format=%(refname:short) %(upstream:short)', 'refs/heads')[0].splitlines()
                              if len(b.split()) == 1]
    return s


def check(a):
    problems, rep = [], []
    for ws in CFG['workspaces']:
        s = status(ws)
        rep.append(s)
        if not s['present']:
            if not ws.get('optional'):
                problems.append(f"{ws['id']}: folder {ws['path']} missing")
        elif not s.get('git') and not ws.get('optional'):
            problems.append(f"{ws['id']}: not a git repository")
    wt, _ = git(ROOT, 'worktree', 'list', '--porcelain')
    for block in wt.split('\n\n'):
        lines = dict((l.split(' ', 1) + [''])[:2] for l in block.splitlines() if l)
        if 'prunable' in lines:
            problems.append(f"worktree {Path(lines.get('worktree', '?')).name}: prunable (folder gone) - DO NOT prune before recovery")
    unp, _ = git(ROOT, 'for-each-ref', '--format=%(refname:short)|%(upstream:short)', 'refs/heads')
    for l in unp.splitlines():
        b, up = l.split('|')
        if not up and not git(ROOT, 'rev-parse', '--verify', '-q', f'refs/remotes/origin/{b}')[0]:
            problems.append(f"branch {b}: exists only in the local .git (no remote copy) - covered only by snapshot bundles")
    for arc in CFG['archives']:
        man_dir = BASE / arc['manifests']
        for m in sorted(man_dir.glob('*.json')) if man_dir.is_dir() else []:
            man = json.loads(m.read_text(encoding='utf-8'))
            if man.get('status') == 'RECONSTRUCTED_AFTER_LOSS':
                continue
            for f in man.get('files', []):
                if isinstance(f.get('archived'), str):      # deliberately not restored (CP059 owner rule)
                    continue
                fp = ROOT / arc['path'] / man['batch'] / 'Unity' / f['path']
                if not fp.is_file():
                    problems.append(f"archive {man['batch']}: {f['path']} missing")
                    break
    dest = BASE / CFG['snapshot_dest']
    snaps = sorted(dest.glob('*/SNAPSHOT.json')) if dest.is_dir() else []
    age_h = (time.time() - snaps[-1].stat().st_mtime) / 3600 if snaps else None
    if age_h is None or age_h > 24:
        problems.append('no workspace snapshot in the last 24 h' if snaps else 'no workspace snapshot yet')
    for s in rep:
        print(f"{s['id']:<12} {s['agent']:<6} {'OK ' if s['present'] else 'MISSING'} {s.get('branch','-'):<34} "
              f"uncommitted {s.get('uncommitted','-'):>5}  unpushed {s.get('unpushed','-')}")
    print(f"last snapshot: {snaps[-1].parent.name if snaps else 'NONE'}" + (f' ({age_h:.1f} h ago)' if snaps else ''))
    for p in problems:
        print('PROBLEM', p)
    print(f'WORKSPACE GUARD: {len(problems)} PROBLEM(S)')
    return 1 if problems else 0


def files_to_keep(p, ws):
    out = set()
    porc = git(p, 'status', '--porcelain=v1', '-uall', '-z')[0]
    for e in porc.split('\0'):
        if len(e) > 3 and e[:2].strip() != 'D':
            out.add(e[3:])
    globs = ws.get('keep_ignored', [])
    if globs:
        for d, dirs, fs in os.walk(p):
            dirs[:] = [x for x in dirs if x not in SKIP_DIRS]
            for f in fs:
                rel = Path(d, f).relative_to(p).as_posix()
                if any(fnmatch.fnmatch(rel, g) for g in globs):
                    out.add(rel)
    return sorted(x for x in out if (p / x).is_file())


def snapshot(a):
    stamp = datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%SZ')
    dest = Path(a.dest) if a.dest else BASE / CFG['snapshot_dest']
    out = dest / stamp
    out.mkdir(parents=True, exist_ok=True)
    summary = dict(created_utc=stamp, workspaces=[])
    cap = CFG.get('max_ignored_mb', 4096) * 1 << 20
    for ws in CFG['workspaces']:
        s = status(ws)
        p = BASE / ws['path']
        if s['present'] and s.get('git'):
            if s['unpushed'] and ws.get('kind') != 'worktree':     # worktrees share the main .git (bundled once)
                b = out / f"{ws['id']}_unpushed.bundle"
                r = subprocess.run(['git', 'bundle', 'create', str(b), '--branches', '--not', '--remotes'], cwd=p,
                                   capture_output=True, text=True)
                s['bundle'] = dict(file=b.name, sha256=sha(b), bytes=b.stat().st_size) if r.returncode == 0 and b.exists() else 'FAILED'
            keep = files_to_keep(p, ws)
            total = sum((p / f).stat().st_size for f in keep)
            if total > cap:
                s['files_zip'] = f'SKIPPED: {total >> 20} MB > max_ignored_mb'
            elif keep:
                z = out / f"{ws['id']}_files.zip"
                with zipfile.ZipFile(z, 'w', zipfile.ZIP_DEFLATED, allowZip64=True) as zf:
                    for f in keep:
                        zf.write(p / f, f)
                s['files_zip'] = dict(file=z.name, files=len(keep), bytes=z.stat().st_size, sha256=sha(z))
        summary['workspaces'].append(s)
        print(ws['id'], 'present' if s['present'] else 'MISSING', s.get('bundle', ''), s.get('files_zip', ''))
    (out / 'SNAPSHOT.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print('snapshot', out.relative_to(BASE).as_posix() if out.is_relative_to(BASE) else out)
    return 0


if __name__ == '__main__':
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sp = ap.add_subparsers(dest='cmd', required=True)
    sp.add_parser('check')
    s = sp.add_parser('snapshot')
    s.add_argument('--dest')
    a = ap.parse_args()
    sys.exit(dict(check=check, snapshot=snapshot)[a.cmd](a))

"""Integration gate: does a branch only touch paths its agent owns, and is it free of private data? Read-only.

    python tools/ops/check_branch_scope.py GROK ops/cleanup-001            # diff against merge-base with main
    python tools/ops/check_branch_scope.py CODEX codex/u09-cf-cp004 --base main

Rules: docs/ops/path_ownership.json (first matching glob wins). Also flags .meta/GUID churn (a .meta change without its asset,
or a deleted .meta), private markers in added lines (Windows user paths, e-mail, signature/serial lines, API keys) and files
over 20 MB. Exit 1 on any FAIL. Used by the integration queue (docs/ops/INTEGRATION_QUEUE.md).
"""
import fnmatch
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RULES = json.loads((ROOT / 'docs' / 'ops' / 'path_ownership.json').read_text(encoding='utf-8'))['rules']
PRIVATE = re.compile(r'C:[\\/]+Users[\\/]+(?!%|<|\.\.\.)[A-Za-z0-9._-]+|@gmail\.com|Signature=|msy_[A-Za-z0-9]{12,}|sk-[A-Za-z0-9]{20,}|ghp_[A-Za-z0-9]{20,}', re.I)


def git(*a):
    return subprocess.run(['git', '-C', str(ROOT), *a], capture_output=True, text=True, encoding='utf-8', errors='replace', check=True).stdout


def owners(path):
    for r in RULES:
        if fnmatch.fnmatchcase(path, r['glob']):
            return r['owners']
    return []


def main():
    if len(sys.argv) < 3:
        print(__doc__); sys.exit(2)
    agent, branch = sys.argv[1].upper(), sys.argv[2]
    base = sys.argv[sys.argv.index('--base') + 1] if '--base' in sys.argv else 'main'
    mb = git('merge-base', base, branch).strip()
    rows = [l.split('\t') for l in git('diff', '--name-status', '-M', mb, branch).splitlines() if l]
    bad = warn = 0
    paths = set()
    for r in rows:
        st, path = r[0], r[-1]
        paths.add(path)
        if agent not in owners(path):
            print(f'FAIL  scope   {st} {path}  (owners {owners(path)})'); bad += 1
        if path.endswith('.meta') and st.startswith('D'):
            print(f'FAIL  guid    deleted meta {path}'); bad += 1
    for p in paths:
        if p.endswith('.meta') and p[:-5] not in paths and not any(x.startswith(p[:-5] + '/') for x in paths):
            print(f'WARN  guid    meta changed without its asset: {p}'); warn += 1
    for line in git('diff', mb, branch, '--unified=0', '--no-color').splitlines():
        if line.startswith('+') and not line.startswith('+++') and PRIVATE.search(line):
            print(f'FAIL  private {PRIVATE.search(line).group(0)[:24]}…  in: {line[:90]}'); bad += 1
    for l in git('diff', '--numstat', mb, branch).splitlines():
        a, d, p = l.split('\t', 2)
        if a == '-':
            size = int(git('cat-file', '-s', f'{branch}:{p}').strip() or 0) if p in paths else 0
            if size > 20 * 1024 * 1024:
                print(f'FAIL  size    {p} {size/1e6:.1f} MB'); bad += 1
    print(f'BRANCH SCOPE {agent} {branch} vs {base} ({mb[:7]}): {len(rows)} files, {bad} FAIL, {warn} WARN')
    sys.exit(1 if bad else 0)


if __name__ == '__main__':
    main()

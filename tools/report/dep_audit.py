#!/usr/bin/env python3
"""CP052 Legacy Purge · dependency audit (Claude).

Step 1 (`roots`): builds root sets for Unity (world scene, other scenes, Resources, Data, literal asset paths in
runtime/editor/test code and in tools) -> .local/purge/roots.txt.
Step 2: Unity `U09DepClosure.Run(roots.txt, closure.json)` returns the real AssetDatabase dependency closure per set.
Step 3 (`classify`): every asset under Art/, Prefabs/, Animation/, Scenes/ gets the root kinds that reach it, a git
tracked/local flag and size -> docs/production/LEGACY_PURGE_AUDIT.json (+ summary on stdout).

A missing GUID reference is not proof of non-use: name literals in code (FindAssets / Resources keys / prefab names) and
folder literals are matched too, and anything reached by code, Resources or Data is KEEP.
"""
import json, re, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
U = ROOT / 'Unity' / 'DUNGEON SOVEREIGN'
A = U / 'Assets'
DS = 'Assets/DungeonSovereign/'
WORK = ROOT / '.local' / 'purge'
WORLD = DS + 'Scenes/Dungeon/U09_Necropolis_World.unity'
SCOPE = [DS + d for d in ('Art/', 'Prefabs/', 'Animation/', 'Scenes/')] + ['Assets/Scenes/']
LIT = re.compile(r'Assets/[A-Za-z0-9_ ./\-]+')


def assets():
    out = []
    for p in A.rglob('*'):
        if p.is_file() and p.suffix != '.meta':
            out.append(p.relative_to(U).as_posix())
    return out


def literals(files):
    hits = set()
    for f in files:
        try:
            s = f.read_text(encoding='utf-8', errors='ignore')
        except OSError:
            continue
        for m in LIT.findall(s):
            m = m.rstrip('/. ')
            if m.count('/') >= 3:          # bare top folders (Assets/DungeonSovereign/Prefabs in a comment) are not references
                hits.add(m)
    return hits


def expand(lits, all_assets):
    res = set()
    for l in lits:
        for a in all_assets:
            if a == l or a.startswith(l + '/') or (l.endswith('_') and a.startswith(l)):
                res.add(a)
    return res


def code_files(sub, editor=None):
    fs = [p for p in (A / 'DungeonSovereign' / sub).rglob('*.cs')]
    if editor is None:
        return fs
    return [p for p in fs if ('/Editor/' in p.as_posix()) == editor]


def tool_files():
    fs = []
    for ext in ('*.cs', '*.py', '*.ps1', '*.sh'):
        fs += [p for p in (ROOT / 'tools').rglob(ext) if 'dep_audit' not in p.name]
    return fs


KEY = re.compile(r'(?:Characters|Equipment|Environment|VFX|Creatures|Heroes)/[A-Za-z0-9_\-/]+')


def prefab_keys(al):
    """ArchitectPrefabs / PartyRunner load prefabs by key: Prefabs/{key}.prefab. Keys live as strings in Data, Resources,
    scenes and runtime code."""
    prefabs = {a[len(DS + 'Prefabs/'):-len('.prefab')]: a for a in al if a.startswith(DS + 'Prefabs/') and a.endswith('.prefab')}
    files = [U / a for a in al if a.startswith(DS + 'Data/') or '/Resources/' in a or a.endswith('.unity')]
    files += code_files('Scripts', editor=False)
    found = set()
    for f in files:
        if f.suffix not in ('.asset', '.unity', '.prefab', '.cs', '.json', '.txt'):
            continue
        try:
            s = f.read_text(encoding='utf-8', errors='ignore')
        except OSError:
            continue
        for k in KEY.findall(s):
            if k in prefabs:
                found.add(prefabs[k])
    return found


def roots():
    WORK.mkdir(parents=True, exist_ok=True)
    al = assets()
    scenes = [a for a in al if a.endswith('.unity')]
    code_lit = literals(code_files('Scripts', editor=False))
    editor_lit = literals(code_files('Scripts', editor=True))
    test_lit = literals(code_files('Tests'))
    tool_lit = literals(tool_files())
    code_scenes = sorted(s for s in scenes if s in expand(code_lit | test_lit, scenes) and s != WORLD)
    sets = [
        ('world', [WORLD]),
        ('resources', [a for a in al if '/Resources/' in a]),
        ('data', [a for a in al if a.startswith(DS + 'Data/')]),
        ('code', sorted(expand(code_lit, al) | prefab_keys(al))),
        ('code_scenes', code_scenes),
        ('tests', sorted(expand(test_lit, al))),
        ('editor', sorted(expand(editor_lit, al))),
        ('tools', sorted(expand(tool_lit, al))),
        ('reconstruction', [a for a in al if '/Reconstruction/' in a]),
        ('other_scenes', [s for s in scenes if s != WORLD and s not in code_scenes]),
    ]
    (WORK / 'roots.txt').write_text(''.join(f'#{k}\n' + ''.join(p + '\n' for p in v) for k, v in sets), encoding='utf-8')
    for k, v in sets:
        print(f'{k:15} {len(v)} roots')
    return 0


def git_tracked():
    r = subprocess.run(['git', 'ls-files', '-z', 'Unity/DUNGEON SOVEREIGN/Assets'], cwd=ROOT, capture_output=True)
    return {p[len('Unity/DUNGEON SOVEREIGN/'):] for p in r.stdout.decode('utf-8', 'ignore').split('\0') if p}


KEEP_KINDS = ('world', 'resources', 'code', 'code_scenes', 'data')


def classify():
    clo = json.loads((WORK / 'closure.json').read_text(encoding='utf-8'))
    reach = {}
    for kind, paths in clo.items():
        for p in paths:
            reach.setdefault(p, set()).add(kind)
    tracked = git_tracked()
    code_txt = '\n'.join(f.read_text(encoding='utf-8', errors='ignore') for f in code_files('Scripts', editor=False))
    names = set(re.findall(r'"([A-Za-z0-9_\-]{6,})"', code_txt))
    rows, summ = [], {}
    for a in assets():
        if not any(a.startswith(s) for s in SCOPE):
            continue
        k = reach.get(a, set())
        stem = Path(a).stem
        name_ref = stem in names
        if k & set(KEEP_KINDS) or name_ref:
            cls = 'KEEP_RUNTIME'
        elif 'reconstruction' in k:
            cls = 'CANDIDATE_LOCAL'
        elif 'tests' in k:
            cls = 'TEST_ONLY'
        elif 'editor' in k:
            cls = 'EDITOR_TOOL_ONLY'
        elif False:
            cls = 'TEST_ONLY'
        elif 'other_scenes' in k:
            cls = 'LAB_SCENE_ONLY'
        elif 'tools' in k:
            cls = 'TOOLS_ONLY'
        else:
            cls = 'UNREFERENCED'
        size = (U / a).stat().st_size
        s = summ.setdefault(cls, {'files': 0, 'bytes': 0, 'local_only_files': 0})
        s['files'] += 1
        s['bytes'] += size
        s['local_only_files'] += a not in tracked
        rows.append({'path': a, 'class': cls, 'reached_by': sorted(k), 'name_ref': name_ref, 'git': a in tracked, 'bytes': size})
    out = ROOT / 'docs' / 'production' / 'LEGACY_PURGE_AUDIT.json'
    out.write_text(json.dumps({'generated': 'CP052', 'method': __doc__.strip().splitlines()[0], 'summary': summ,
                               'rows': [r for r in rows if r['class'] != 'KEEP_RUNTIME' or '/Prefabs/' in r['path']],
                               'keep_count': sum(r['class'] == 'KEEP_RUNTIME' for r in rows)}, ensure_ascii=False, indent=0) + '\n', encoding='utf-8')
    for c, s in sorted(summ.items()):
        print(f'{c:16} {s["files"]:6} files {s["bytes"] / 1e6:9.1f} MB  local-only {s["local_only_files"]}')
    return 0


if __name__ == '__main__':
    sys.exit({'roots': roots, 'classify': classify}[sys.argv[1]]())

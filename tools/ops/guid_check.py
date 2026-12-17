#!/usr/bin/env python3
"""Missing-reference check after a Legacy Purge batch (CP052, Claude).

Collects every GUID defined by a .meta file under Assets/ and Packages caches, then scans YAML assets (scenes, prefabs,
materials, controllers, ScriptableObjects, ...) for `guid:` references that resolve to nothing. Built-in Unity GUIDs
(0000000000000000e000000000000000 etc.) and package GUIDs found in Library/PackageCache are ignored.

  python tools/ops/guid_check.py [--save .local/purge/guid_<tag>.json] [--baseline <json>]
Exit 1 when there are missing references that are not in the baseline.
"""
import argparse, json, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
UP = ROOT / 'Unity' / 'DUNGEON SOVEREIGN'
YAML = {'.unity', '.prefab', '.mat', '.controller', '.overrideController', '.asset', '.anim', '.mask', '.playable', '.physicMaterial', '.lighting'}
REF = re.compile(r'guid: ([0-9a-f]{32})')
META = re.compile(r'^guid: ([0-9a-f]{32})', re.M)


def defined():
    g = set()
    for base in (UP / 'Assets', UP / 'Packages', UP / 'Library' / 'PackageCache'):
        if base.exists():
            for m in base.rglob('*.meta'):
                try:
                    x = META.search(m.read_text(encoding='utf-8', errors='ignore')[:400])
                except OSError:
                    continue
                if x:
                    g.add(x.group(1))
    return g


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--save')
    ap.add_argument('--baseline')
    a = ap.parse_args()
    have = defined()
    miss = {}
    for p in (UP / 'Assets').rglob('*'):
        if p.suffix not in YAML or not p.is_file():
            continue
        try:
            s = p.read_text(encoding='utf-8', errors='ignore')
        except OSError:
            continue
        if not s.startswith('%YAML'):
            continue
        bad = sorted({g for g in REF.findall(s) if g not in have and not g.startswith('0000000000000000')})
        if bad:
            miss[p.relative_to(UP).as_posix()] = bad
    base = json.loads(Path(a.baseline).read_text(encoding='utf-8')) if a.baseline else {}
    new = {k: [g for g in v if g not in set(base.get(k, []))] for k, v in miss.items()}
    new = {k: v for k, v in new.items() if v}
    if a.save:
        Path(a.save).write_text(json.dumps(miss, indent=1) + '\n', encoding='utf-8')
    print(f'defined GUIDs {len(have)}; files with missing refs {len(miss)}; NEW vs baseline {len(new)}')
    for k, v in list(new.items())[:20]:
        print(f'  NEW {k}: {len(v)} missing ({v[0]})')
    return 1 if new else 0


if __name__ == '__main__':
    sys.exit(main())

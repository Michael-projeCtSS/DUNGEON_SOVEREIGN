"""Install the selected animation libraries into the Unity project (U09 Animation Factory).

The Mixamo packs may be used in the game but not redistributed as raw files, so they are NOT versioned: the
target folder Assets/DungeonSovereign/Art/Animation/Library/ is gitignored and rebuilt on each machine from the
owner's downloads in .local/anim_sources (extracted by the Animation Factory to .local/anim_work/extracted).
Originals are never modified; existing files are not overwritten.

usage: python tools/anim_factory/install_library.py
"""
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
X = ROOT / '.local/anim_work/extracted'
LIB = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Animation/Library'
MIXAMO_PACKS = ['Great Sword Pack', 'Pro Sword and Shield Pack', 'Male Locomotion Pack', 'Pro Magic Pack', 'Magic Locomotion Pack',
                'Pro Longbow Pack', 'Longbow Locomotion Pack']   # CP044 VIS-E: hunter bow library
UAL = ['Quaternius-Universal-Animation-Library-Standard/Universal Animation Library[Standard]/Unity/UAL1_Standard.fbx',
       'Quaternius-Universal-Animation-Library-2-Standard/Universal Animation Library 2[Standard]/Unity/UAL2_Standard.fbx']


def copy(src: Path, dst_dir: Path) -> int:
    dst_dir.mkdir(parents=True, exist_ok=True)
    d = dst_dir / src.name
    if d.exists():
        return 0
    shutil.copy2(src, d)
    return 1


def main():
    if not X.exists():
        raise SystemExit(f'missing {X}: run the Animation Factory extraction first (see docs/ANIMATION_AUDIT.md)')
    n = 0
    for p in MIXAMO_PACKS:
        for f in sorted((X / p).rglob('*.fbx')):
            n += copy(f, LIB / 'Mixamo' / p)
    for f in sorted((X / '_single_fbx').glob('*.fbx')):
        n += copy(f, LIB / 'Mixamo' / 'Singles')
    for rel in UAL:
        n += copy(X / rel, LIB / 'Quaternius')
    total = sum(1 for _ in LIB.rglob('*.fbx'))
    print(f'copied {n} new files; library holds {total} FBX in {LIB.relative_to(ROOT)}')


if __name__ == '__main__':
    main()

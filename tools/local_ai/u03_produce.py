"""U03 · finish one generated base: keep-stage rig + Unity export + skin mask/tones + base card.

python tools/local_ai/u03_produce.py <base> [--tag sel] [--status "..."] [--no-export]

Reads .local/u03/bases/<base>/<tag>/raw.glb (Pixal3D, never modified) and the selected reference.
Writes Unity/.../Art/Characters/U03/<Key>/ (SK_<Key>.fbx, generator maps, SkinMask, Tone0..5, u03_base.json) and
.local/u03/bases/<base>/<tag>/<base>_rig.blend + keep.json. No remesh, no re-bake, no arm straightening.
"""
import argparse
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BLENDER = r'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
PY = r'C:\AI\ComfyUI_windows_portable\python_embeded\python.exe'
UNITY_ART = 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/U03'

RACES = {  # race key -> (Unity prefix, Polish name, palette names, height M, height F)
    'human': ('Human', 'Człowiek', ['jasna', 'piaskowa', 'opalona', 'brązowa', 'ciemna', 'głęboka'], 1.82, 1.72),
    'orc': ('Orc', 'Ork', ['oliwkowa', 'leśna', 'ciemnozielona', 'szarozielona', 'gliniana', 'rdzawa'], 2.10, 1.95),
    'undead': ('Undead', 'Nieumarły', ['popielata', 'grafitowa', 'mchowa', 'fioletowa', 'ziemista', 'mroczna'], 1.80, 1.72),
    'werewolf': ('Werewolf', 'Wilkołak', ['srebrne', 'szare', 'stalowe', 'czarne', 'brązowe', 'płowe'], 2.20, 2.05),
    'troll': ('Troll', 'Troll', ['turkusowa', 'morska', 'niebieska', 'granatowa', 'łupkowa', 'fioletowa'], 2.35, 2.20),
    'dwarf': ('Dwarf', 'Krasnolud', ['jasna', 'rumiana', 'opalona', 'miedziana', 'brązowa', 'ciemna'], 1.45, 1.38),
    'high_elf': ('HighElf', 'Wysoki elf', ['porcelanowa', 'jasna', 'złocista', 'oliwkowa', 'opalona', 'brązowa'], 1.92, 1.85),
    'dark_elf': ('DarkElf', 'Mroczny elf', ['lawendowa', 'fioletowa', 'stalowa', 'śliwkowa', 'grafitowa', 'nocna'], 1.88, 1.80),
    'goblin': ('Goblin', 'Goblin', ['żółtozielona', 'zielona', 'oliwkowa', 'bagienna', 'szarozielona', 'brunatna'], 1.20, 1.12),
    'minotaur': ('Minotaur', 'Minotaur', ['płowe', 'brązowe', 'kasztanowe', 'ciemne', 'szare', 'kremowe'], 2.50, 2.30),
    'gnome': ('Gnome', 'Gnom', ['jasna', 'różowa', 'piaskowa', 'opalona', 'brązowa', 'ciemna'], 1.05, 1.00),
    'ogre': ('Ogre', 'Ogr', ['beżowa', 'piaskowa', 'szara', 'oliwkowa', 'brązowa', 'ciemna'], 2.60, 2.45),
}

# U09 CP023: heights come from the single source of truth (Unity/.../Data/Races/race_heights.json, GD canonical table).
# The numbers above are only the fallback for a race missing from it. Minotaur bases belong to the bullkin race.
HEIGHTS_JSON = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Data/Races/race_heights.json'
RACE_ALIAS = {'minotaur': 'bullkin'}


def race_height(race, sex):
    try:
        table = json.loads(HEIGHTS_JSON.read_text(encoding='utf-8'))
        r = next(x for x in table['races'] if x['id'] == RACE_ALIAS.get(race, race))
        return r['male_m'] if sex == 'm' else r['female_m']
    except (OSError, StopIteration, KeyError, ValueError):
        hm, hf = RACES[race][3], RACES[race][4]
        return hm if sex == 'm' else hf


def split(base):
    race, sex = base.rsplit('_', 1)
    return race, sex


def run(cmd):
    p = subprocess.run(cmd, capture_output=True, text=True, encoding='utf-8', errors='replace')
    tail = [l for l in (p.stdout + p.stderr).splitlines() if 'U02_KEEP_OK' in l or 'SKIN_OK' in l or 'Error' in l
            or 'Traceback' in l or l.startswith('  File')]
    print('\n'.join(x[:300] for x in tail[-8:]), flush=True)
    if p.returncode != 0 or any('Traceback' in l for l in tail):
        sys.exit(f'FAILED: {cmd[0]}')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('base')
    ap.add_argument('--tag', default='sel')
    ap.add_argument('--status', default='REVISE: ocena właściciela')
    ap.add_argument('--no-export', action='store_true')
    ap.add_argument('--art', default=UNITY_ART, help='Unity art root (U03 FINAL: .../Characters/U03F, old U03 kept)')
    ap.add_argument('--ref', help='reference for the skin mask (default: .local/u03/selected.json entry)')
    a = ap.parse_args()
    race, sex = split(a.base)
    prefix, name_pl, tones, hm, hf = RACES[race]
    key = prefix + ('Male' if sex == 'm' else 'Female')
    height = race_height(race, sex)
    work = f'.local/u03/bases/{a.base}/{a.tag}'
    dest = f'{a.art}/{key}'
    cmd = [BLENDER, '-b', '--factory-startup', '--python', str(ROOT / 'tools/blender/u02_character.py'), '--',
           'keep', a.base, key, str(height), '--nosym', '--wsmooth', '12', '--face-variants', '--hang-swing', '--work', work]
    if not a.no_export:
        (ROOT / dest).mkdir(parents=True, exist_ok=True)
        cmd += ['--export', '--dest', dest]
    run(cmd)
    if a.no_export:
        return
    if a.ref:
        ref = ROOT / a.ref
    else:
        ref = ROOT / f".local/u03/refs/{a.base}/{json.loads((ROOT / '.local/u03/selected.json').read_text(encoding='utf-8'))[a.base]}"
    run([PY, str(ROOT / 'tools/local_ai/u03_skin.py'), str(ROOT / dest), key, race, str(ref),
         '--preview', str(ROOT / f'.local/u03/qa/{a.base}/skin_tones.png')])
    card = dict(key=key, displayPl=f"{name_pl} · {'mężczyzna' if sex == 'm' else 'kobieta'}", race=race, sex=sex,
                status=a.status, height=height, toneNames=tones)
    (ROOT / dest / 'u03_base.json').write_text(json.dumps(card, ensure_ascii=False, indent=1), encoding='utf-8')
    print('PRODUCE_OK', a.base, key, height, flush=True)


if __name__ == '__main__':
    main()

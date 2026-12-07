"""U01 · prepare report media and data (no generation).

python tools/local_ai/u01_report_media.py
- concepts/*.png and native/*.png -> WebP for the public report; lossless PNG originals move to .local/u01/
- native/<race>_turnaround.webp      front | side | back from the Unity captures
- private/compare_<race>.webp        owner reference | Unity front | side | back (gitignored, review ZIP only)
- data/races.json                    generator + Blender + Unity metrics, no absolute paths
"""
import json
import shutil
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U01'
LOCAL = ROOT / '.local/u01'
PACK = ROOT / '.local/refs/DS_RACE_REFERENCE_PACK/02_front_inputs'
RACES = [('human', 'Human', 'human.png'), ('orc', 'Orc', 'orc.png'), ('undead', 'Undead', 'undead_dark.png'), ('werewolf', 'Werewolf', 'werewolf.png')]
ROOTS = [str(ROOT).replace('\\', '/') + '/', str(ROOT) + '\\']


def font(size):
    try:
        return ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', size)
    except OSError:
        return ImageFont.load_default()


def to_webp(src_dir, archive, quality):
    archive.mkdir(parents=True, exist_ok=True)
    for png in sorted(src_dir.glob('*.png')):
        Image.open(png).save(png.with_suffix('.webp'), 'WEBP', quality=quality, method=6)
        shutil.move(str(png), archive / png.name)


def strip(text):
    for r in ROOTS:
        text = text.replace(r, '')
    return text


def strip_tree(value):
    if isinstance(value, str):
        return strip(value)
    if isinstance(value, list):
        return [strip_tree(v) for v in value]
    if isinstance(value, dict):
        return {k: strip_tree(v) for k, v in value.items()}
    return value


def labeled(images, labels, height=900):
    tiles = []
    for im in images:
        im = im.convert('RGB')
        tiles.append(im.resize((int(im.width * height / im.height), height)))
    pad = 56
    out = Image.new('RGB', (sum(t.width for t in tiles) + 12 * (len(tiles) - 1), height + pad), (20, 23, 30))
    d = ImageDraw.Draw(out)
    x = 0
    for t, label in zip(tiles, labels):
        out.paste(t, (x, pad))
        d.text((x + 10, 12), label, font=font(26), fill=(236, 230, 216))
        x += t.width + 12
    return out


def main():
    (REP / 'private').mkdir(exist_ok=True)
    # 1. Public WebP copies, private lossless originals.
    if list((REP / 'concepts').glob('*.png')):
        to_webp(REP / 'concepts', LOCAL / 'concepts-png', 90)
    if list((REP / 'concepts/rejected').glob('*.png')):
        to_webp(REP / 'concepts/rejected', LOCAL / 'concepts-png/rejected', 85)
    if list((REP / 'native').glob('*.png')):
        to_webp(REP / 'native', LOCAL / 'native-png', 92)
    native_png = LOCAL / 'native-png'
    # 2. Turnarounds and private comparisons.
    for race, key, ref in RACES:
        views = [Image.open(native_png / f'{race}_{v}.png') for v in ('front', 'side', 'back')]
        labeled(views, ['Unity URP · przód', 'bok', 'tył']).save(REP / 'native' / f'{race}_turnaround.webp', 'WEBP', quality=90, method=6)
        reference = Image.open(PACK / ref)
        labeled([reference] + views, ['Referencja właściciela (prywatna)', 'Unity · przód', 'bok', 'tył']).save(
            REP / 'private' / f'compare_{race}.webp', 'WEBP', quality=88, method=6)
    # 3. Data without local paths.
    for name in ('unity-build.json', 'unity-capture.json'):
        p = REP / 'data' / name
        if p.exists():
            p.write_text(strip(p.read_text(encoding='utf-8')), encoding='utf-8')
    build = json.loads((REP / 'data/unity-build.json').read_text(encoding='utf-8'))
    unity = {r['race'].replace('race.', ''): r for r in build['races']}
    races = []
    for race, key, ref in RACES:
        gen = json.loads((LOCAL / 'races' / race / 'generation.json').read_text(encoding='utf-8'))
        bl = json.loads((LOCAL / 'races' / race / 'blender.json').read_text(encoding='utf-8'))
        races.append(strip_tree(dict(race=race, key=key, reference=f'DS_RACE_REFERENCE_PACK/02_front_inputs/{ref}',
                                     generator=gen, blender=bl, unity=unity.get(race))))
    (REP / 'data/races.json').write_text(json.dumps(races, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    # 4. Concept ledger points to WebP files.
    led = REP / 'data/concepts.json'
    rows = json.loads(led.read_text(encoding='utf-8'))
    for r in rows:
        r['file'] = r['file'].replace('.png', '.webp')
        if r['id'] in {'WB-3', 'WM-0', 'EQ-L3', 'EQ-M2', 'EQ-P0'} and r.get('take', 1) == 1:
            r['status'] = 'rejected_take'
            r['file'] = f"concepts/rejected/{r['id']}-take1.webp"
            r['reason'] = {'WB-3': 'FLUX wpisał nazwę własną jako tekst', 'WM-0': 'zniekształcone podpisy mapy',
                           'EQ-L3': 'FLUX wpisał nazwę własną jako logo', 'EQ-M2': 'figury zamiast rozdzielonych części',
                           'EQ-P0': 'za słabe różnice konstrukcyjne poziomów; zastąpione planszą złożoną z EQ-P1..P4'}[r['id']]
        else:
            r.setdefault('status', 'proposal')
    rows = [r for r in rows if r.get('kind') != 'board']
    rows += [dict(id='WD-0', kind='board', file='concepts/WD-0.webp', status='proposal', tool='tools/local_ai/u01_boards.py',
                  composed_from=['WM-0', 'WB-1', 'WB-2', 'WB-3', 'DA-1', 'DA-2', 'DA-3', 'DI-1', 'DI-2', 'DI-3'], seconds=0, paid_pln=0),
             dict(id='EQ-P0', kind='board', file='concepts/EQ-P0.webp', status='proposal', tool='tools/local_ai/u01_boards.py',
                  composed_from=['EQ-P1', 'EQ-P2', 'EQ-P3', 'EQ-P4'], seconds=0, paid_pln=0)]
    led.write_text(json.dumps(rows, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print('media ok', len(races), 'races', len(rows), 'concept calls')


if __name__ == '__main__':
    main()

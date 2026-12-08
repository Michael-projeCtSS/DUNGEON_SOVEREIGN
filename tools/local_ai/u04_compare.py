"""U04 · reference vs in-engine model sheets: reports/U04/compare/<ID>.jpg and an overview sheet.

python tools/local_ai/u04_compare.py   (run with the ComfyUI embedded python: needs Pillow)
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
KIT = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/Crypt'
REP = ROOT / 'reports/U04'
OUT = REP / 'compare'


def label(img, text):
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, img.width, 30), fill=(20, 22, 26))
    d.text((10, 8), text, fill=(235, 225, 200))
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for kj in sorted(KIT.glob('*/kit.json')):
        aid = kj.parent.name
        meta = json.loads(kj.read_text(encoding='utf-8'))
        ref = meta.get('ref')
        shot = REP / 'unity/assets' / f'{aid}.png'
        if not ref or not shot.exists():
            continue
        rp = REP / 'refs' / f'{ref}.png'
        if not rp.exists():
            continue
        a = label(Image.open(rp).convert('RGB').resize((640, 640)), f'REF {ref} (FLUX, koncept roboczy)')
        b = label(Image.open(shot).convert('RGB').resize((640, 640)), f'UNITY {aid} · {meta.get("tris")} tri · U04-CRYPT-{aid}')
        sheet = Image.new('RGB', (1280, 640)); sheet.paste(a, (0, 0)); sheet.paste(b, (640, 0))
        sheet.save(OUT / f'{aid}.jpg', quality=86)
        rows.append((aid, ref))
    # overview: thumbnails of all pairs, 4 pairs per row
    cols, w = 4, 480
    ov = Image.new('RGB', (cols * w, ((len(rows) + cols - 1) // cols) * (w // 2)), (12, 13, 16))
    for i, (aid, _) in enumerate(rows):
        ov.paste(Image.open(OUT / f'{aid}.jpg').resize((w, w // 2)), ((i % cols) * w, (i // cols) * (w // 2)))
    ov.save(OUT / '_overview.jpg', quality=84)
    (REP / 'data').mkdir(exist_ok=True)
    (REP / 'data/compare.json').write_text(json.dumps([{'asset': a, 'ref': r} for a, r in rows], indent=1), encoding='utf-8')
    print('pairs', len(rows))


if __name__ == '__main__':
    main()

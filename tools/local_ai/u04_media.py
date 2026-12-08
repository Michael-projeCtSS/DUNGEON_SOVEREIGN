"""U04 · compact report media (webp) from the full-resolution local captures; contact sheets.

Full PNG captures (reports/U04/unity, refs, compare) stay local (git-ignored); reports/U04/media is published.
Run with the ComfyUI embedded python (Pillow): python -I tools/local_ai/u04_media.py
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U04'
M = REP / 'media'


def webp(src, dst, width, q=82):
    im = Image.open(src).convert('RGB')
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
    dst.parent.mkdir(parents=True, exist_ok=True)
    im.save(dst, 'WEBP', quality=q, method=6)


def sheet(files, dst, cols, cell, labels=True):
    rows = (len(files) + cols - 1) // cols
    out = Image.new('RGB', (cols * cell, rows * cell), (14, 15, 18))
    d = ImageDraw.Draw(out)
    for i, f in enumerate(files):
        im = Image.open(f).convert('RGB'); im.thumbnail((cell, cell))
        x, y = (i % cols) * cell, (i // cols) * cell
        out.paste(im, (x + (cell - im.width) // 2, y + (cell - im.height) // 2))
        if labels:
            d.rectangle((x, y + cell - 22, x + cell, y + cell), fill=(14, 15, 18)); d.text((x + 6, y + cell - 18), f.stem, fill=(230, 220, 195))
    dst.parent.mkdir(parents=True, exist_ok=True)
    out.save(dst, 'WEBP', quality=84, method=6)


def main():
    for p in sorted((REP / 'unity').glob('*.png')):
        webp(p, M / 'scenes' / f'{p.stem}.webp', 1600)
    assets = sorted((REP / 'unity/assets').glob('*.png'))
    for p in assets:
        webp(p, M / 'assets' / f'{p.stem}.webp', 640)
    refs = sorted((REP / 'refs').glob('*.png'))
    for p in refs:
        webp(p, M / 'refs' / f'{p.stem}.webp', 640, 80)
    for p in sorted((REP / 'compare').glob('*.jpg')):
        webp(p, M / 'compare' / f'{p.stem}.webp', 1280 if not p.stem.startswith('_') else 1920, 80)
    sheet(assets, M / 'sheet_assets.webp', 8, 320)
    sheet([p for p in refs if p.stem.startswith(('ARC', 'PRP'))], M / 'sheet_refs.webp', 7, 300)
    sheet([p for p in refs if p.stem.startswith(('MAT', 'SCN'))], M / 'sheet_refs_mat_scene.webp', 4, 420)
    tex = ROOT / '.local/u04/tex'
    det = sorted(tex.glob('detail_*.png')) if tex.exists() else []
    if det:
        sheet(det, M / 'sheet_detail_textures.webp', len(det), 360)
    print('media', sum(1 for _ in M.rglob('*.webp')), 'files', round(sum(f.stat().st_size for f in M.rglob('*.webp')) / 1e6, 1), 'MB')


if __name__ == '__main__':
    main()

"""Same-camera before/after strip: python u09_before_after.py <before_dir> <after_dir> <out.png> name1 name2 ...  (PIL only)."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
b, a, out, names = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3]), sys.argv[4:]
try:
    F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 26)
except OSError:
    F = ImageFont.load_default()
W = 960; rows = []
for n in names:
    pair = []
    for d, lab in ((b, 'PRZED'), (a, 'PO')):
        p = d / (n + '.png')
        im = Image.open(p).convert('RGB').resize((W, 540)) if p.exists() else Image.new('RGB', (W, 540), (40, 20, 20))
        ImageDraw.Draw(im).text((12, 8), f'{lab} · {n}', fill=(255, 255, 255), font=F, stroke_width=2, stroke_fill=(0, 0, 0))
        pair.append(im)
    rows.append(pair)
canvas = Image.new('RGB', (W * 2 + 10, len(rows) * 550), (14, 16, 22))
for i, (x, y) in enumerate(rows):
    canvas.paste(x, (0, i * 550)); canvas.paste(y, (W + 10, i * 550))
out.parent.mkdir(parents=True, exist_ok=True); canvas.save(out)
print(out, len(rows))

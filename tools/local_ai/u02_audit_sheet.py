"""U02-RECOVERY · compose audit render rows into labelled comparison sheets (one row per stage, one column per view).

python tools/local_ai/u02_audit_sheet.py <stages_dir> <out.png> <view,view,...> <label=Caption> [<label=Caption> ...]
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

src, out, views = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3].split(',')
rows = [a.split('=', 1) for a in sys.argv[4:]]
cell, head, lab = 360, 34, 230
try:
    font = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 20)
    small = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 16)
except OSError:
    font = small = ImageFont.load_default()
W, H = lab + cell * len(views), head + cell * len(rows)
sheet = Image.new('RGB', (W, H), (24, 26, 32))
d = ImageDraw.Draw(sheet)
for j, v in enumerate(views):
    d.text((lab + j * cell + 10, 6), v, fill=(220, 220, 220), font=font)
for i, (key, caption) in enumerate(rows):
    y = head + i * cell
    for k, line in enumerate(caption.split('|')):
        d.text((10, y + 12 + k * 24), line, fill=(235, 235, 235) if k == 0 else (170, 170, 170), font=font if k == 0 else small)
    for j, v in enumerate(views):
        p = src / f'{key}_{v}.png'
        if p.exists():
            sheet.paste(Image.open(p).convert('RGB').resize((cell, cell)), (lab + j * cell, y))
out.parent.mkdir(parents=True, exist_ok=True)
sheet.save(out)
print('SHEET', out, sheet.size)

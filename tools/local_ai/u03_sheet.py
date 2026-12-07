"""U03 · contact sheet of reference candidates with captions: python u03_sheet.py <out.png> <cell_h> <png>..."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

out, ch, files = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
ims = [Image.open(f).convert('RGB') for f in files]
cells = [im.resize((int(im.width * ch / im.height), ch), Image.Resampling.LANCZOS) for im in ims]
cols = min(6, len(cells))
cw = max(c.width for c in cells)
rows = (len(cells) + cols - 1) // cols
sheet = Image.new('RGB', (cw * cols, (ch + 22) * rows), (30, 30, 34))
d = ImageDraw.Draw(sheet)
try:
    font = ImageFont.truetype('arial.ttf', 15)
except OSError:
    font = ImageFont.load_default()
for i, (c, f) in enumerate(zip(cells, files)):
    x, y = (i % cols) * cw, (i // cols) * (ch + 22)
    sheet.paste(c, (x + (cw - c.width) // 2, y + 22))
    d.text((x + 4, y + 3), Path(f).parent.name + '/' + Path(f).stem, fill=(235, 235, 235), font=font)
sheet.save(out)
print(out, sheet.size)

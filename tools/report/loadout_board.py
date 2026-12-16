"""CP044 VIS-D/E board: per slice hero BEFORE (shared presentation) | AFTER (class loadout, F6), rest + action.
usage: python tools/report/loadout_board.py <probe_dir> <out.jpg>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

src, out = Path(sys.argv[1]), Path(sys.argv[2])
names = ['Tank · Borin (bez zmian: kit Codexa)', 'Uzdrowicielka · Alda (różdżka Vigil)', 'Łotrzyca · Kesh (2× sztylet Nightglass)',
         'Łowczyni · Sylwen (łuk Tracker + klipy łuku)', 'Mag · Ilmar (laska Orrery na plecach + klipy magii)']
cols = ['PRZED · spoczynek', 'PRZED · akcja', 'PO · spoczynek', 'PO · akcja']
W, H, HEAD, LAB = 330, 403, 44, 30
try:
    f = ImageFont.truetype('arial.ttf', 18); fb = ImageFont.truetype('arialbd.ttf', 20)
except OSError:
    f = fb = ImageFont.load_default()
c = Image.new('RGB', (4 * W, HEAD + 5 * (H + LAB)), (18, 18, 22))
d = ImageDraw.Draw(c)
for j, t in enumerate(cols):
    d.text((j * W + 10, 12), t, fill=(235, 200, 120) if j >= 2 else (200, 200, 205), font=fb)
for i in range(5):
    y = HEAD + i * (H + LAB)
    d.text((10, y + 5), names[i], fill=(230, 230, 235), font=f)
    for j, n in enumerate(['off_%d_rest', 'off_%d_action', 'on_%d_rest', 'on_%d_action']):
        c.paste(Image.open(src / f'{n % i}.png').convert('RGB').resize((W, H)), (j * W, y + LAB))
    d.line([(2 * W, y + LAB), (2 * W, y + LAB + H)], fill=(235, 200, 120), width=3)
c.save(out, quality=88)
print(out, c.size)

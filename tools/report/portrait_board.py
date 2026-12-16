"""VIS-05 board: live portraits PRZED (pre-VIS-05) / PO, states idle, glance, low HP, cast, dead, read from the portrait
RenderTexture in the real scene (probe tools/unity/u09/U09PortraitReact.cs).
usage: python tools/report/portrait_board.py <probe_dir> <out.jpg>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

src, out = Path(sys.argv[1]), Path(sys.argv[2])
states = [('a_idle', 'spoczynek'), ('b_glance', 'spojrzenie'), ('c_low', 'niskie HP'), ('d_cast', 'rzucanie'), ('e_dead', 'śmierć')]
heroes = [(0, 'Tank · Borin'), (1, 'Uzdrowicielka · Alda'), (4, 'Mag · Ilmar')]
S, LW, HEAD = 220, 190, 40
try:
    f = ImageFont.truetype('arial.ttf', 17); fb = ImageFont.truetype('arialbd.ttf', 18)
except OSError:
    f = fb = ImageFont.load_default()
rows = [(i, n, o) for i, n in heroes for o in ('off', 'on')]
c = Image.new('RGB', (LW + 5 * S, HEAD + len(rows) * S), (18, 18, 22))
d = ImageDraw.Draw(c)
for x, (_, t) in enumerate(states):
    d.text((LW + x * S + 10, 10), t, fill=(235, 200, 120), font=fb)
for y, (i, n, o) in enumerate(rows):
    yy = HEAD + y * S
    d.text((10, yy + S // 2 - 22), n, fill=(230, 230, 235), font=f)
    d.text((10, yy + S // 2 + 2), 'PO (VIS-05)' if o == 'on' else 'PRZED', fill=(235, 200, 120) if o == 'on' else (170, 170, 180), font=fb)
    for x, (k, _) in enumerate(states):
        im = Image.open(src / f'{o}_{i}_{k}.png').convert('RGBA').resize((S - 6, S - 6))
        bg = Image.new('RGBA', im.size, (40, 40, 48, 255)); bg.alpha_composite(im)
        c.paste(bg.convert('RGB'), (LW + x * S + 3, yy + 3))
c.save(out, quality=88)
print(out, c.size)

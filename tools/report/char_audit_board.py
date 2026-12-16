"""CHARACTER RECONSTRUCTION A2 board: rows = variants of one actor, columns = studio views (U09CharStudio).
usage: python tools/report/char_audit_board.py <studio_dir> <out.jpg> "<title>" tag[:label] ..."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
src, out, title, tags = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3], sys.argv[4:]
views = [('front', 'przód'), ('q45', '45°'), ('profile', 'profil'), ('back', 'tył'), ('face', 'twarz'), ('hand', 'dłoń'), ('full', 'sylwetka')]
S, LW, HEAD = 230, 210, 56
try:
    f = ImageFont.truetype('arial.ttf', 16); fb = ImageFont.truetype('arialbd.ttf', 20)
except OSError:
    f = fb = ImageFont.load_default()
c = Image.new('RGB', (LW + len(views) * S, HEAD + len(tags) * S), (16, 16, 20))
d = ImageDraw.Draw(c)
d.text((10, 6), title, fill=(240, 210, 130), font=fb)
for x, (_, t) in enumerate(views): d.text((LW + x * S + 8, 32), t, fill=(200, 200, 210), font=f)
for y, tg in enumerate(tags):
    tag, _, label = tg.partition(':')
    yy = HEAD + y * S
    for i, line in enumerate((label or tag).split('|')): d.text((10, yy + 10 + i * 20), line, fill=(230, 230, 235), font=f)
    for x, (v, _) in enumerate(views):
        p = src / tag / f'{v}.png'
        if p.exists(): c.paste(Image.open(p).convert('RGB').resize((S - 4, S - 4)), (LW + x * S + 2, yy + 2))
c.save(out, quality=87)
print(out, c.size)

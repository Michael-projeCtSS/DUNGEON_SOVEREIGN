"""CP053 archer shot sequence evidence: key-frame board and a 1x side-by-side video from U09ShotSeq.Record output
(frames <dir>/<view>/f_NNN.png, <dir>/phases.tsv with the BowString phase per frame).
python tools/report/shot_board.py <dir> <out_dir> <PFX> <title>"""
import os, sys, glob, subprocess
from PIL import Image, ImageDraw, ImageFont
d, out, PFX, title = sys.argv[1:5]
F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 20); FB = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 28); FS = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 17)
rows = [l.rstrip('\n').split('\t') for l in open(os.path.join(d, 'phases.tsv'), encoding='utf-8')][1:]
PL = {'Rest': 'spoczynek', 'Holding': 'strzała w dłoni', 'Drawn': 'naciąg', 'Released': 'puszczenie'}
CL = {'standing draw arrow': 'wyjęcie i nałożenie strzały', 'standing aim overdraw': 'celowanie (pełny naciąg)', 'standing aim recoil': 'puszczenie i odrzut', 'standing idle 01': 'powrót do idle'}
def first(pred, default=0):
    return next((int(r[0]) for r in rows if pred(r)), default)
f_take = first(lambda r: r[3] == 'Holding'); f_nock = first(lambda r: r[3] == 'Drawn'); f_rel = first(lambda r: r[3] == 'Released')
f_aim = first(lambda r: r[2] == 'standing aim overdraw'); f_ret = first(lambda r: r[2] == 'standing idle 01', len(rows) - 1)
keys = [(0, 'start (łuk w dłoni)'), (f_take + 3, 'sięgnięcie po strzałę'), (f_nock + 1, 'nałożenie na cięciwę'), (f_aim + 20, 'pełny naciąg, celowanie'), (f_rel + 1, 'puszczenie'), (min(len(rows) - 1, f_ret + 4), 'powrót')]
views = [v for v in ('front', 'bow', 'side') if os.path.isdir(os.path.join(d, v))]
cell = 300; W = 16 + len(keys) * (cell + 8); H = 100 + len(views) * (cell + 34)
b = Image.new('RGB', (W, H), (18, 19, 24)); dr = ImageDraw.Draw(b)
dr.text((16, 12), title, font=FB, fill=(235, 225, 200))
dr.text((16, 52), 'Unity URP, Play Mode, 20 kl./s 1x (Time.captureFramerate). Klipy Mixamo Pro Longbow tylko na kontrolerze demo kandydata; czasy walki w grze bez zmian.', font=FS, fill=(160, 165, 175))
for y, v in enumerate(views):
    for x, (f, cap) in enumerate(keys):
        ox, oy = 16 + x * (cell + 8), 100 + y * (cell + 34)
        b.paste(Image.open(os.path.join(d, v, f'f_{f:03d}.png')).convert('RGB').resize((cell, cell), Image.LANCZOS), (ox, oy))
        r = rows[f]; dr.text((ox + 4, oy + cell + 6), f'{cap} · kl. {f}', font=FS, fill=(190, 190, 195))
b.save(os.path.join(out, PFX + '_SHOT_SEQUENCE.jpg'), quality=90)
tmp = os.path.join(out, '_shot'); os.makedirs(tmp, exist_ok=True)
for i, r in enumerate(rows):
    c = Image.new('RGB', (1280, 690), (18, 19, 24)); cd = ImageDraw.Draw(c)
    for k, v in enumerate(views[:2]):
        c.paste(Image.open(os.path.join(d, v, f'f_{i:03d}.png')).convert('RGB').resize((632, 632), Image.LANCZOS), (6 + k * 640, 52))
    cd.text((12, 12), f'{title}  ·  {CL.get(r[2], r[2])}  ·  cięciwa: {PL.get(r[3], r[3])}  ·  naciąg {float(r[4].replace(",", ".")):.2f} m', font=F, fill=(235, 225, 200))
    cd.text((1180, 12), f'{float(r[1].replace(",", ".")) - float(rows[0][1].replace(",", ".")):.2f} s', font=F, fill=(170, 170, 175))
    c.save(os.path.join(tmp, f'f_{i:03d}.png'))
mp4 = os.path.join(out, PFX + '_SHOT_1X.mp4')
subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '20', '-i', os.path.join(tmp, 'f_%03d.png'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', mp4], check=True)
for f in glob.glob(os.path.join(tmp, '*.png')): os.remove(f)
os.rmdir(tmp); print(PFX + '_SHOT_SEQUENCE.jpg', PFX + '_SHOT_1X.mp4', 'keys', keys)

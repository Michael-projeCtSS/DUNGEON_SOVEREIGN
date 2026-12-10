"""Contact sheets for the animation quality gate: one row per recorded segment (U09AnimGate.Run output).
python tools/anim_gate_sheet.py <frames dir> [--view 0|1|2|all] [--cols 7] [--rows-per-sheet 6]
Reads <dir>_chapters.txt, writes <dir>_sheet_NN.jpg (row label: start time, state, speed)."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw
d = Path(sys.argv[1]); a = sys.argv[2:]
opt = {a[i][2:]: a[i + 1] for i in range(0, len(a) - 1, 2)}
view, cols, rps = opt.get('view', '0'), int(opt.get('cols', 7)), int(opt.get('rows-per-sheet', 6))
fps = 30
ch = [l.split(' ', 1) for l in (d.parent / (d.name + '_chapters.txt')).read_text().splitlines() if l.strip()]
starts = [round(float(t.replace(',', '.')) * fps) for t, _ in ch]
n = len(list(d.glob('f_*.png')))
starts.append(n)
rows = []
for k, (t, name) in enumerate(ch):
    a0, a1 = starts[k] + 3, starts[k + 1] - 1
    picks = [a0 + round(i * (a1 - a0) / (cols - 1)) for i in range(cols)]
    ims = []
    for f in picks:
        im = Image.open(d / f'f_{f:04d}.png').convert('RGB')
        W, H = im.size
        if view != 'all':
            v = int(view); im = im.crop((v * W // 3, 0, (v + 1) * W // 3, H))
        ims.append(im)
    w = 260 if view != 'all' else 600
    h = int(ims[0].height * w / ims[0].width)
    R = Image.new('RGB', (w * cols, h + 22), (10, 10, 12)); dr = ImageDraw.Draw(R)
    dr.text((6, 4), f'{k:02d}  t={t}s  {name}', fill=(255, 220, 90))
    for i, im in enumerate(ims):
        R.paste(im.resize((w, h)), (i * w, 22))
        dr.text((i * w + 4, 26), f'{(picks[i] - starts[k]) / fps:.1f}s', fill=(200, 200, 200))
    rows.append(R)
for s in range(0, len(rows), rps):
    part = rows[s:s + rps]
    S = Image.new('RGB', (part[0].width, sum(r.height for r in part))); y = 0
    for r in part:
        S.paste(r, (0, y)); y += r.height
    out = d.parent / f'{d.name}_sheet_{s // rps:02d}.jpg'; S.save(out, quality=86); print(out, S.size)

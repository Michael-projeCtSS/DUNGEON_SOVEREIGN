"""U03 FINAL · pixel-level anatomy edits of a reference, moving original pixels only (no AI re-render).

python tools/local_ai/u03f_anatomy.py <base> <src.png> <out.png> <spec.json>
spec = {"toes2": [foot, ...], "trim": [[[x,y], ...], ...]}
  foot = {"toe": [x0,y0,x1,y1],     big-toe patch (kept in place)
          "dst": [x,y],             where its mirrored copy goes (the outer toe of a two-toed troll foot)
          "clear": [[x,y], ...],    polygon of the replaced outer toes -> backdrop
          "cleft": [cx,y0,y1,hw]}   dark wedge in the crotch of the two toes
  trim = polygons set to backdrop (e.g. the horizontal ledge left under a rotated arm, cut along the armpit diagonal)
Why: FLUX inpainting does not respect digit counts (tries gave 3-5 toes) and low-denoise blending flattened detail
or re-grew a toe in the cleft. Writes <out.png> and a ledger entry in refs/<base>/refs.json.
"""
import hashlib
import json
import sys
from datetime import datetime
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[2]
base, src, dst, spec_p = sys.argv[1:5]
spec = json.loads(Path(spec_p).read_text(encoding='utf-8')) if Path(spec_p).exists() else json.loads(spec_p)
im = Image.open(ROOT / src).convert('RGB')
W, H = im.size
bg = im.getpixel((5, 5))
out = im.copy()


def backdrop(poly, blur=1.5):
    m = Image.new('L', (W, H), 0)
    ImageDraw.Draw(m).polygon([tuple(p) for p in poly], fill=255)
    out.paste(Image.new('RGB', (W, H), bg), (0, 0), m.filter(ImageFilter.GaussianBlur(blur)))


for f in spec.get('toes2', []):
    toe = ImageOps.mirror(im.crop(tuple(f['toe'])))
    backdrop(f['clear'])
    w, h = toe.size
    yy, xx = np.mgrid[0:h, 0:w]
    e = ((xx - (w - 1) / 2) / (w / 2 - 1.5)) ** 2 + ((yy - h * 0.55) / (h * 0.47)) ** 2
    a = np.clip((1 - e) * 4, 0, 1) * np.clip((yy - 2) / (h * 0.25), 0, 1)      # fades into the forefoot at the top
    out.paste(toe, tuple(f['dst']), Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1)))
    cx, y0, y1, hw = f['cleft']
    sh = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(sh)
    for i in range(y1 - y0):
        t = i / (y1 - y0)
        d.line([(cx - hw * (1 - t * 0.5), y0 + i), (cx + hw * (1 - t * 0.5), y0 + i)], fill=int(200 * (1 - t)))
    out.paste(Image.new('RGB', (W, H), (38, 52, 58)), (0, 0), sh.filter(ImageFilter.GaussianBlur(2)))
for poly in spec.get('trim', []):
    backdrop(poly, 1.2)
out.save(ROOT / dst)
led = ROOT / '.local/u03f/refs' / base / 'refs.json'
L = json.loads(led.read_text(encoding='utf-8')) if led.exists() else []
L.append(dict(base=base, file=Path(dst).name, method='u03f_anatomy.py: two-toed feet from mirrored original big-toe pixels, '
              'armpit ledge trim; original pixels only, no AI re-render', source=src, spec=spec,
              sha256=hashlib.sha256((ROOT / dst).read_bytes()).hexdigest(), paid_pln=0, at=datetime.now().isoformat(timespec='seconds')))
led.write_text(json.dumps(L, indent=1, ensure_ascii=False), encoding='utf-8')
print('ANATOMY_OK', dst)

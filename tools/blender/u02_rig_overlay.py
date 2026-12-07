"""Draw the landmark skeleton over the front wireframe render (evidence image). python tools/blender/u02_rig_overlay.py <key>"""
import json, sys
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
work = ROOT / '.local/u02/races' / sys.argv[1]
rep = json.loads((work / 'body.json').read_text(encoding='utf-8'))
name = 'wire_corrected_front.png' if 'wire_corrected_front.png' in rep['wire_views'] else 'wire_retopo_front.png'
view = rep['wire_views'][name]
im = Image.open(work / name).convert('RGB')
w, h = view['resolution']
px = view['ortho_scale'] / max(w, h)
J = rep['joints']
P = {k: (w / 2 + v[0] / px, h / 2 - (v[2] - view['center_z']) / px) for k, v in J.items()}
d = ImageDraw.Draw(im)
chain = [('Hips', 'Spine'), ('Spine', 'Spine1'), ('Spine1', 'Spine2'), ('Spine2', 'Neck'), ('Neck', 'Head'), ('Head', 'HeadEnd')]
for s in ('Left', 'Right'):
    chain += [('Spine2', s + 'Shoulder'), (s + 'Shoulder', s + 'Arm'), (s + 'Arm', s + 'ForeArm'), (s + 'ForeArm', s + 'Hand'),
              (s + 'Hand', s + 'HandEnd'), ('Hips', s + 'UpLeg'), (s + 'UpLeg', s + 'Leg'), (s + 'Leg', s + 'Foot'), (s + 'Foot', s + 'ToeBase')]
for a, b in chain:
    d.line([P[a], P[b]], fill=(230, 60, 40), width=4)
for k, (x, y) in P.items():
    d.ellipse((x - 6, y - 6, x + 6, y + 6), fill=(255, 210, 60), outline=(0, 0, 0))
out = work / 'rig_overlay.png'
im.save(out)
print(out)

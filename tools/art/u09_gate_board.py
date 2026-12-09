"""U09 · Character Geometry Gate board: turntable video (textured | solid | wireframe) and a close-up board from the renders of
tools/blender/u09_geometry_gate.py. CPU only (PIL + ffmpeg).

python tools/art/u09_gate_board.py <gate dir> <out prefix> "<title>"
writes <out>_turntable.mp4, <out>_board.png (front/left/back/right textured, solid, normals, components, wire + close-ups + metrics)
"""
import json
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

d, outp, title = Path(sys.argv[1]), sys.argv[2], sys.argv[3]
Path(outp).parent.mkdir(parents=True, exist_ok=True)
g = json.loads((d / 'gate.json').read_text(encoding='utf-8'))
try:
    F = ImageFont.truetype('arial.ttf', 20)
    FS = ImageFont.truetype('arial.ttf', 15)
except OSError:
    F = FS = ImageFont.load_default()

# turntable: three modes side by side, 12 fps
frames = sorted((d / 'tt_tex').glob('*.png'))
tmp = d / 'tt_join'
tmp.mkdir(exist_ok=True)
for f in frames:
    ims = [Image.open(d / m / f.name).convert('RGB') for m in ('tt_tex', 'tt_solid', 'tt_wire')]
    w, h = ims[0].size
    s = Image.new('RGB', (w * 3, h + 36), (20, 20, 22))
    for i, im in enumerate(ims):
        s.paste(im, (i * w, 36))
    dr = ImageDraw.Draw(s)
    dr.text((10, 8), f'{title}  |  textured  |  solid  |  wireframe  |  360°', fill=(235, 235, 235), font=F)
    s.save(tmp / f.name)
subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '12', '-i', str(tmp / '%04d.png'), '-vf', 'pad=ceil(iw/2)*2:ceil(ih/2)*2',
                '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '18', f'{outp}_turntable.mp4'], check=True)


def tile(names, size):
    ims = []
    for n in names:
        p = d / f'still_{n}.png'
        im = Image.open(p).convert('RGB').resize(size) if p.exists() else Image.new('RGB', size, (60, 0, 0))
        ImageDraw.Draw(im).text((6, 4), n, fill=(255, 230, 120), font=FS)
        ims.append(im)
    row = Image.new('RGB', (size[0] * len(ims), size[1]))
    for i, im in enumerate(ims):
        row.paste(im, (i * size[0], 0))
    return row


S = (300, 300)
rows = [tile([f'tex_{v}' for v in ('front', 'left', 'back', 'right')] + ['solid_front', 'solid_back'], S),
        tile([f'normals_{v}' for v in ('front', 'left', 'back', 'right')] + ['comp_front', 'comp_back'], S),
        tile(['tex_boots_front', 'tex_boots_side', 'tex_boots_back', 'solid_boots_side', 'wire_boots_side', 'tex_knees'], S),
        tile(['tex_hand_L', 'tex_hand_R', 'solid_hand_L', 'wire_hand_L', 'tex_hand_L_side', 'tex_back_torso'], S)]
W = rows[0].width
txt = [f'{title}',
       f"faces {g['faces']:,}  components {g['components']} (<50 faces: {g['components_lt50_faces']})  boundary edges {g['boundary_edges']:,}  "
       f"non-manifold {g['nonmanifold_edges']:,}",
       f"arm/torso separated rows {g['arm_torso_separation_rows']:.0%}  legs separated rows {g['leg_separation_rows']:.0%}  "
       f"crotch at {g['crotch_height_ratio']} H",
       f"ground footprint {g['ground_footprint']}  behind legs {g['back_depth_behind_legs_m']}  low thin islands {len(g['low_thin_islands'])}",
       f"AUTO: {g.get('auto_verdict', 'NOT RUN')}  (wizualny przegląd plansz rozstrzyga)"]
head = Image.new('RGB', (W, 30 + 24 * len(txt)), (24, 24, 28))
dr = ImageDraw.Draw(head)
for i, t in enumerate(txt):
    col = (255, 210, 120) if not i else ((120, 220, 140) if 'AUTO: PASS' in t else (235, 120, 120)) if t.startswith('AUTO') else (240, 240, 240)
    dr.text((10, 8 + 24 * i), t, fill=col, font=F if not i else FS)
board = Image.new('RGB', (W, head.height + sum(r.height for r in rows)))
board.paste(head, (0, 0))
y = head.height
for r in rows:
    board.paste(r, (0, y))
    y += r.height
board.save(f'{outp}_board.png')
print('GATE_BOARD', f'{outp}_board.png', f'{outp}_turntable.mp4')

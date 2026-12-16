"""Borin v3 · dwarf proportions on the transplanted TANK-B head (before the eye pass of u09_borin_face.py).
blender -b --factory-startup --python tools/blender/u09_borin_sculpt.py -- <BORIN_RECON_v1.blend> <out.blend> [strength]
Smooth, landmark-based deformations (gaussian falloff, measured on .local/borin/ortho front/side at 0.2 mm/px), with the
LDR-DWARF head as the level-of-execution reference (not its identity):
  nose   - bulbous and wider: scaled 1.32 about its root, tip pushed 3 mm forward
  brow   - heavier ridge: forward 2.5 mm, down 1.5 mm, broadened
  cheeks - fuller: out 3 mm and forward 1.5 mm
  jaw    - wider lower face: +3 mm each side below the mouth
  ears   - scaled 1.12 about their root
The eye apertures (the u09_borin_face.py cut, +-15 mm x / +-9 mm z around the eye centres) are masked out so the eye
pass measures the same surface; the B beard and the head move together (same field)."""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = a[0], a[1]
K = float(a[2]) if len(a) > 2 else 1.0
bpy.ops.wm.open_mainfile(filepath=SRC)
head = bpy.data.objects['SK_BORIN_HEAD_B']; beard = bpy.data.objects['SK_BORIN_BEARD_B']
EYES = [(0.0335, 1.5248), (-0.0350, 1.5248)]
def g(p, c, r): return math.exp(-((p - c).length / r) ** 2)
def eye_mask(p):
    m = 1.0
    for ex, ez in EYES:
        u = (p.x - ex) / 0.015; w = (p.z - ez) / 0.009
        d = u * u + w * w
        if d < 1: m = min(m, 0.0)
        elif d < 2.2: m = min(m, (d - 1) / 1.2)
    return m
NOSE_ROOT = Vector((0.0, -0.040, 1.505)); NOSE_TIP = Vector((0.0, -0.058, 1.497))
def field(p):
    d = Vector()
    front = 1.0 if p.y < 0.0 else max(0.0, 1 - p.y / 0.02)
    # nose: radial scale about the root, strongest at the tip
    wn = g(p, Vector((0, -0.052, 1.499)), 0.019) * front
    d += (p - NOSE_ROOT) * 0.32 * wn + Vector((0, -0.003, -0.001)) * g(p, NOSE_TIP, 0.012)
    d.x += (p.x - NOSE_ROOT.x) * 0.30 * g(p, Vector((0, -0.05, 1.495)), 0.016) * front   # wider nostrils / bulb
    # brow ridge (both sides + glabella)
    for bx in (-0.032, 0.0, 0.032):
        wb = g(p, Vector((bx, -0.046, 1.544)), 0.016) * front
        d += Vector((bx * 0.06, -0.0025, -0.0015)) * wb
    # cheeks
    for s in (-1, 1):
        wc = g(p, Vector((0.045 * s, -0.032, 1.497)), 0.02) * front
        d += Vector((0.003 * s, -0.0015, 0)) * wc
        wj = g(p, Vector((0.05 * s, -0.01, 1.46)), 0.025)
        d += Vector((0.003 * s, 0, 0)) * wj
        we = g(p, Vector((0.074 * s, 0.035, 1.515)), 0.018)
        d += (p - Vector((0.066 * s, 0.035, 1.515))) * 0.12 * we
    return d * K * eye_mask(p)
moved = 0
for o in (head, beard):
    mw = o.matrix_world; inv = mw.inverted()
    keys = o.data.shape_keys.key_blocks if o.data.shape_keys else None
    for i, v in enumerate(o.data.vertices):
        p = mw @ v.co
        d = field(p)
        if d.length < 1e-6: continue
        v.co = inv @ (p + d); moved += 1
        if keys:
            for kb in keys: kb.data[i].co = inv @ ((mw @ kb.data[i].co) + d)
    o.data.update()
print('SCULPT moved', moved, 'k', K)
bpy.ops.wm.save_as_mainfile(filepath=OUT)

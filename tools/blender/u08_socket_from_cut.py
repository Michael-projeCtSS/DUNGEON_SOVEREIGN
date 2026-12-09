"""U08 · hand socket for a weapon that was cut out of a fused image-to-3D mesh (see u08_split_region.py).

Reads the same spec: the blade = vertices inside the 'front' polygons and in front of the depth limit (the 'always' regions
excluded); the hand = vertices inside the first 'keep' box. Prints the socket in Unity coordinates of the imported FBX
(Unity x = -Blender x, y = Blender z, z = -Blender y): position = hand centre, up = towards the blade tip,
forward = the blade's flat-side normal turned to the front.

usage: blender -b --factory-startup --python u08_socket_from_cut.py -- <original.fbx> <spec.json> <out.json> [--height 3.0]
"""
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, spec_p, out_p = Path(argv[0]).resolve(), Path(argv[1]).resolve(), Path(argv[2]).resolve()
HEIGHT = float(argv[argv.index('--height') + 1]) if '--height' in argv else 3.0
spec = json.loads(spec_p.read_text(encoding='utf-8'))
RES = spec.get('res', 768)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src))
ob = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
W = ob.matrix_world
P = [W @ v.co for v in ob.data.vertices]
lo = Vector((min(p.x for p in P), min(p.y for p in P), min(p.z for p in P)))
hi = Vector((max(p.x for p in P), max(p.y for p in P), max(p.z for p in P)))
s = HEIGHT / (hi.z - lo.z)
size = (hi - lo) * s
ortho = max(size) * 1.15


def norm(p):
    return Vector(((p.x - (lo.x + hi.x) / 2) * s, (p.y - (lo.y + hi.y) / 2) * s, (p.z - lo.z) * s))


def inside(poly, x, y):
    c, j = False, len(poly) - 1
    for i in range(len(poly)):
        xi, yi = poly[i]; xj, yj = poly[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi:
            c = not c
        j = i
    return c


depth = sorted(spec.get('depth', []))


def limit(v):
    if v <= depth[0][0]:
        return depth[0][1]
    for (v0, u0), (v1, u1) in zip(depth, depth[1:]):
        if v <= v1:
            return u0 + (u1 - u0) * (v - v0) / (v1 - v0)
    return depth[-1][1]


blade, hand = [], []
k0 = spec['keep'][0]
for p in P:
    q = norm(p)
    u = (q.x / ortho + 0.5) * RES
    v = (0.5 - (q.z - size.z / 2) / ortho) * RES
    su = (q.y / ortho + 0.5) * RES
    if k0[0] <= u <= k0[2] and k0[1] <= v <= k0[3]:
        hand.append(p)
    elif any(inside(poly, u, v) for poly in spec['front']) and su < limit(v) and not any(inside(poly, u, v) for poly in spec.get('always', [])):
        blade.append(p)

c = sum(blade, Vector()) / len(blade)
C = Matrix(((0.0,) * 3,) * 3)
for p in blade:
    d = p - c
    for i in range(3):
        for j in range(3):
            C[i][j] += d[i] * d[j] / len(blade)


def principal(M, skip=()):
    x = Vector((0.577, 0.577, 0.577))
    for _ in range(200):
        for e in skip:
            x -= e * x.dot(e)
        x = (M @ x).normalized()
    return x


a1 = principal(C)
a2 = principal(C, (a1,))
n = a1.cross(a2).normalized()
if a1.z > 0:
    a1 = -a1  # towards the tip, which hangs low
if n.y > 0:
    n = -n  # flat side towards the front (Blender -Y)
h = sum(hand, Vector()) / len(hand)


def to_unity(v):
    return [round(-v.x, 4), round(v.z, 4), round(-v.y, 4)]


res = dict(source=str(src), blade_vertices=len(blade), hand_vertices=len(hand), position=to_unity(h), up=to_unity(a1), forward=to_unity(n),
           blade_centre=to_unity(c))
out_p.parent.mkdir(parents=True, exist_ok=True)
out_p.write_text(json.dumps(res, indent=1), encoding='utf-8')
print('SOCKET', json.dumps(res))

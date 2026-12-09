"""U08 · align an image-to-3D weapon for a hand socket.

The principal axis (PCA of the vertices) becomes Blender +Z (Unity +Y after export), the blade's flat side faces
Blender -Y (Unity +Z). The grip end is the end nearer to the widest cross-section (the guard). The pivot is placed
on the axis at --grip (fraction of the length from the grip end, default 0.05), and the weapon is scaled to --length.

usage: blender -b --factory-startup --python u08_weapon_align.py -- <game.glb> <out_dir> <SM_Name> [--length 2.4] [--grip 0.05]
"""
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out, NAME = Path(argv[0]).resolve(), Path(argv[1]).resolve(), argv[2]
opt = {argv[i][2:]: argv[i + 1] for i in range(3, len(argv) - 1, 2) if argv[i].startswith('--')}
LENGTH, GRIP = float(opt.get('length', 2.4)), float(opt.get('grip', 0.05))
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(src))
obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert len(obs) == 1, len(obs)
obj = obs[0]
me = obj.data
pts = [obj.matrix_world @ v.co for v in me.vertices]
n = len(pts)
c = sum(pts, Vector()) / n

# Covariance and its eigenvectors by power iteration (no numpy in Blender's Python by default).
C = Matrix(((0.0,) * 3,) * 3)
for p in pts:
    d = p - c
    for i in range(3):
        for j in range(3):
            C[i][j] += d[i] * d[j] / n


def principal(M, skip=()):
    v = Vector((0.577, 0.577, 0.577))
    for _ in range(200):
        for s in skip:
            v -= s * v.dot(s)
        v = (M @ v).normalized()
    return v


a1 = principal(C)
a2 = principal(C, (a1,))
a3 = a1.cross(a2).normalized()  # thinnest direction: the normal of the blade's flat side

t = [(p - c).dot(a1) for p in pts]
lo, hi = min(t), max(t)
bins = 40
width = [0.0] * bins
for p, ti in zip(pts, t):
    b = min(bins - 1, int((ti - lo) / (hi - lo) * bins))
    width[b] = max(width[b], abs((p - c).dot(a2)))
widest = max(range(bins), key=lambda b: width[b])
grip_at_hi = widest > bins / 2
# +Z points from the grip towards the tip.
up = -a1 if grip_at_hi else a1
grip_t = (hi - GRIP * (hi - lo)) if grip_at_hi else (lo + GRIP * (hi - lo))
pivot = c + a1 * grip_t
side = a2 - up * a2.dot(up)
side.normalize()
front = up.cross(side).normalized()  # completes a right-handed frame
R = Matrix((side, -front, up)).to_3x3()  # rows: new x, new y, new z expressed in old coordinates
s = LENGTH / (hi - lo)
for v in me.vertices:
    p = obj.matrix_world @ v.co
    v.co = (R @ (p - pivot)) * s
obj.matrix_world = Matrix.Identity(4)
me.update()
obj.name = me.name = NAME

for img in bpy.data.images:
    if img.size[0]:
        img.filepath_raw = str(out / f'T_{NAME[3:]}_{img.name}.png')
        img.file_format = 'PNG'
        img.save()
bpy.ops.export_scene.fbx(filepath=str(out / f'{NAME}.fbx'), use_selection=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='Z', axis_up='Y', path_mode='RELATIVE', mesh_smooth_type='FACE', add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=str(out / f'{NAME}.blend'))
zs = [v.co.z for v in me.vertices]
print('WEAPON', json.dumps(dict(src=str(src), length=LENGTH, grip=GRIP, grip_end='hi' if grip_at_hi else 'lo', widest_bin=widest,
                                z=[round(min(zs), 3), round(max(zs), 3)], tris=sum(len(p.vertices) - 2 for p in me.polygons))))

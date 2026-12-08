"""U08C · Death Sovereign (UNIQUE_FIXED) game mesh: proportions, scale, pivot, export.

blender -b --factory-startup --python tools/blender/u08_ds_process.py -- <game.glb> <out_dir> [--height 3.0] [--legs 1.18]
        [--legs_top 0.47] [--name SK_DeathSovereign]

* --legs stretches only the part of the body below --legs_top (fraction of the height, measured from the feet) by that factor,
  with a smooth falloff band so the belt and tabard do not tear; the upper body keeps its proportions.
* scales to --height metres, centres the pivot between the feet, front faces Blender -Y (Unity +Z after export).
* writes <out_dir>/<name>.fbx (Y-up, metres) with its textures, plus <name>.blend in .local for later rigging.
"""
import json
import sys
from pathlib import Path

import bpy
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
src, out = Path(a[0]).resolve(), Path(a[1]).resolve()
opt = {a[i][2:]: a[i + 1] for i in range(2, len(a) - 1, 2) if a[i].startswith('--')}
HEIGHT, LEGS, TOP = float(opt.get('height', 3.0)), float(opt.get('legs', 1.0)), float(opt.get('legs_top', 0.47))
NAME = opt.get('name', 'SK_DeathSovereign')
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(src))
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
bpy.context.view_layer.objects.active = obj
for o in bpy.context.scene.objects:
    o.select_set(o == obj)
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = obj.data
zs = [v.co.z for v in me.vertices]
lo, hi = min(zs), max(zs)
h = hi - lo

if LEGS != 1.0:
    cut = lo + TOP * h
    band = 0.06 * h
    extra = (LEGS - 1.0) * (cut - lo)
    for v in me.vertices:
        z = v.co.z
        if z <= cut - band:                       # legs: stretch from the feet
            v.co.z = lo + (z - lo) * LEGS
        elif z >= cut + band:                     # upper body: shift up rigidly
            v.co.z = z + extra
        else:                                     # smooth blend inside the band
            t = (z - (cut - band)) / (2 * band)
            t = t * t * (3 - 2 * t)
            stretched = lo + (z - lo) * LEGS
            v.co.z = stretched * (1 - t) + (z + extra) * t
    me.update()

pts = [v.co for v in me.vertices]
lo3 = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi3 = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
s = HEIGHT / (hi3.z - lo3.z)
# pivot between the feet: centre of the lowest 3% of vertices
feet = [p for p in pts if p.z < lo3.z + 0.03 * (hi3.z - lo3.z)]
fx = sum(p.x for p in feet) / len(feet)
fy = sum(p.y for p in feet) / len(feet)
for v in me.vertices:
    v.co = Vector(((v.co.x - fx) * s, (v.co.y - fy) * s, (v.co.z - lo3.z) * s))
me.update()
obj.name = me.name = NAME
for img in bpy.data.images:
    if img.size[0]:
        img.filepath_raw = str(out / f'T_{NAME[3:]}_{img.name}.png')
        img.file_format = 'PNG'
        img.save()
bpy.ops.export_scene.fbx(filepath=str(out / f'{NAME}.fbx'), use_selection=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='Z', axis_up='Y', path_mode='RELATIVE', mesh_smooth_type='FACE', add_leaf_bones=False)
blend = Path(opt.get('blend', str(Path(__file__).resolve().parents[2] / '.local/u08/blend' / f'{NAME}.blend')))
blend.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(blend))
size = [round(hi3[i] - lo3[i], 3) for i in range(3)]
print('DSPROC', json.dumps(dict(src=str(src), height=HEIGHT, legs=LEGS, legs_top=TOP, tris=sum(len(p.vertices) - 2 for p in me.polygons),
                                 source_size=size, images=[i.name for i in bpy.data.images if i.size[0]])))

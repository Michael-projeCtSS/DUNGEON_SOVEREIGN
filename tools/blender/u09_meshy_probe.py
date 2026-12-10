"""U09 · Meshy Factory probe: counts, bounds, textures and four neutral views of any Meshy model (glb or fbx).

blender -b --factory-startup --python tools/blender/u09_meshy_probe.py -- <in.glb|fbx> <abs out dir> [--res 640] [--modes tex,solid]
writes <out>/probe.json and <out>/<mode>_{front,left,back,right,3q}.png (orthographic, same framing for every model of the
same height, camera at -Y = front). Nothing is modified on disk.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = argv[0], Path(argv[1])
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1, 2) if argv[i].startswith('--')}
RES = int(opt.get('res', '640'))
MODES = opt.get('modes', 'tex,solid').split(',')
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
if src.lower().endswith('.fbx'):
    bpy.ops.import_scene.fbx(filepath=src)
else:
    bpy.ops.import_scene.gltf(filepath=src)
dg = bpy.context.evaluated_depsgraph_get()
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
objs = []
for o in meshes:
    me = o.data
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    for c in o.bound_box:
        w = o.matrix_world @ Vector(c)
        lo = Vector(map(min, lo, w))
        hi = Vector(map(max, hi, w))
    objs.append(dict(name=o.name, verts=len(me.vertices), faces=len(me.polygons), tris=tris,
                     quads=sum(1 for p in me.polygons if len(p.vertices) == 4), uv_layers=len(me.uv_layers),
                     materials=[m.name for m in me.materials if m]))
imgs = [dict(name=i.name, size=list(i.size)) for i in bpy.data.images if i.size[0]]
size = hi - lo
info = dict(source=src.replace('\\', '/').split('/DUNGEON_SOVEREIGN/')[-1], objects=objs, images=imgs,
            tris_total=sum(o['tris'] for o in objs), bbox_min=list(lo), bbox_max=list(hi), size=list(size),
            armatures=[a.name for a in bpy.context.scene.objects if a.type == 'ARMATURE'])
(out / 'probe.json').write_text(json.dumps(info, indent=1), encoding='utf-8')
print('PROBE', json.dumps({k: info[k] for k in ('tris_total', 'size', 'images', 'armatures')}))

sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.render.resolution_x = sc.render.resolution_y = RES
sc.display.shading.background_type = 'VIEWPORT'
sc.display.shading.background_color = (0.30, 0.31, 0.33)
sc.view_settings.view_transform = 'Standard'
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
ctr = (lo + hi) / 2
ext = max(size) * 1.1
for mode in MODES:
    d = sc.display.shading
    d.show_cavity = mode == 'solid'
    if mode == 'tex':
        d.light, d.color_type = 'FLAT', 'TEXTURE'
    else:
        d.light, d.color_type = 'STUDIO', 'SINGLE'
        d.single_color = (0.62, 0.62, 0.64)
    for name, az, el in (('front', 0, 0), ('left', -90, 0), ('back', 180, 0), ('right', 90, 0), ('3q', -40, 15)):
        a, e = math.radians(az), math.radians(el)
        v = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
        cam.location = ctr + v * (ext * 4)
        cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam.data.ortho_scale = ext
        sc.render.filepath = str(out / f'{mode}_{name}.png')
        bpy.ops.render.render(write_still=True)
print('PROBE_DONE', out)

"""U09 · decimate a Meshy HP prop for gameplay (collapse keeps UVs, so the original 4K textures stay valid).

blender -b --factory-startup --python tools/blender/u09_decimate_prop.py -- <in.fbx|glb> <out.fbx> --tris 24000 [--lods 0.5,0.25]
Writes <out>.fbx (LOD0) and <out>_LOD1.fbx ... for every ratio in --lods (relative to LOD0). Pivot and axes untouched.
"""
import sys
import bpy

a = sys.argv[sys.argv.index('--') + 1:]
src, dst = a[0], a[1]
opt = {a[i][2:]: a[i + 1] for i in range(2, len(a) - 1, 2) if a[i].startswith('--')}
import os
TRIS = int(opt.get('tris', 24000))
os.makedirs(os.path.dirname(dst), exist_ok=True)
LODS = [float(x) for x in opt.get('lods', '').split(',') if x]


def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.fbx if src.lower().endswith('.fbx') else bpy.ops.import_scene.gltf)(filepath=src)
    ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in ms:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for o in [o for o in bpy.context.scene.objects if o.type == 'EMPTY']:
        bpy.data.objects.remove(o)
    return ms


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


for i, ratio in enumerate([1.0] + LODS):
    ms = load()
    target = TRIS * ratio
    for o in ms:
        n0 = tris(o)
        if n0 > target:
            bpy.context.view_layer.objects.active = o
            d = o.modifiers.new('dec', 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.ratio = target / n0; d.use_collapse_triangulate = True
            bpy.ops.object.modifier_apply(modifier=d.name)
        print('LOD', i, o.name, n0, '->', tris(o))
    path = dst if i == 0 else dst.replace('.fbx', f'_LOD{i}.fbx')
    bpy.ops.export_scene.fbx(filepath=path, object_types={'MESH'}, path_mode='STRIP', apply_unit_scale=True,
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
    print('EXPORTED', path)

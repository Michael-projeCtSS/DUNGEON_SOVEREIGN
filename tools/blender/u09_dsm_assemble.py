"""U09 · Death Sovereign MESHY assembly: Meshy-rigged body + Meshy cape (owner ACCEPT_ART_SOURCE) on one skeleton.

blender -b --factory-startup --python tools/blender/u09_dsm_assemble.py -- <body_rig.fbx> <cape.glb> <abs out dir>
        [--top 1.53] [--bottom 0.06] [--y -0.04] [--xs 1.0] [--ys 1.0] [--clear 0.035] [--render 1] [--export 1]

* body: the Meshy rig_model FBX (mixamo skeleton with fingers), untouched geometry and weights;
* cape: the Meshy cape, scaled uniformly so its height spans top..bottom (world metres, Z-up, front = -Y),
  optional extra width (xs) / depth (ys), opening toward the front, placed with its front edge at y;
* collision fit: cape vertices that are inside the body (closer than `clear` to the body surface, on the inner side)
  are pushed out along the body normal (keeps the embroidery: no remesh, no texture change);
* skinning: the top band is rigid on Spine2 / shoulders (constraint origin for Unity Cloth), lower rows blend to
  Spine1 -> Spine -> Hips so the skinned rest shape follows the torso; Cloth does the rest in Unity;
* writes <out>/SK_DSM_Full_Rig.fbx (armature + Body + Cape), <out>/cape_fit.json and control renders.
"""
import json
import math
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
body_fbx, cape_glb, out = argv[0], argv[1], Path(argv[2])
opt = {argv[i][2:]: argv[i + 1] for i in range(3, len(argv) - 1, 2) if argv[i].startswith('--')}
TOP, BOTTOM = float(opt.get('top', 1.53)), float(opt.get('bottom', 0.06))
Y0, XS, YS = float(opt.get('y', -0.04)), float(opt.get('xs', 1.0)), float(opt.get('ys', 1.0))
CLEAR = float(opt.get('clear', 0.035))
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=body_fbx)
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
body = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
body.name = 'DSM_Body'
before = set(bpy.context.scene.objects)
if cape_glb.lower().endswith('.fbx'):
    bpy.ops.import_scene.fbx(filepath=cape_glb)
else:
    bpy.ops.import_scene.gltf(filepath=cape_glb)
cape = next(o for o in bpy.context.scene.objects if o not in before and o.type == 'MESH')
mw = cape.matrix_world.copy()                             # glTF importer: Y-up correction lives on a parent empty
cape.parent = None
cape.matrix_world = mw
for o in list(bpy.context.scene.objects):
    if o not in before and o is not cape and o.type == 'EMPTY':
        bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = cape
cape.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
cape.name = 'DSM_Cape'
TRIS = int(opt.get('tris', 0))                             # decimate the HP cape (collapse keeps UVs: no texture re-bake)
if TRIS:
    n0 = sum(len(p.vertices) - 2 for p in cape.data.polygons)
    if n0 > TRIS:
        dm = cape.modifiers.new('dec', 'DECIMATE'); dm.decimate_type = 'COLLAPSE'; dm.ratio = TRIS / n0
        dm.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=dm.name)
    print('DECIMATE', n0, '->', sum(len(p.vertices) - 2 for p in cape.data.polygons))

# ---- uniform fit (height), optional extra width / depth
me = cape.data
vs = [v.co.copy() for v in me.vertices]
lo = Vector([min(v[i] for v in vs) for i in range(3)]); hi = Vector([max(v[i] for v in vs) for i in range(3)])
s = (TOP - BOTTOM) / (hi.z - lo.z)
cx = (lo.x + hi.x) / 2
for v in me.vertices:
    c = v.co
    v.co = Vector(((c.x - cx) * s * XS, (c.y - lo.y) * s * YS + Y0, (c.z - lo.z) * s + BOTTOM))
me.update()

# ---- push cape vertices out of the body (inner side only)
dg = bpy.context.evaluated_depsgraph_get()
bm = bmesh.new(); bm.from_object(body, dg); bm.transform(body.matrix_world)
bvh = BVHTree.FromBMesh(bm)
def inside_body(p):
    # ray parity toward the back (+Y) and toward the side: Meshy normals are not reliable, parity is
    votes = 0
    for d in (Vector((0, 1, 0)), Vector((1, 0.3, 0)).normalized(), Vector((-1, 0.3, 0)).normalized()):
        n, o = 0, p.copy()
        for _ in range(64):
            hit = bvh.ray_cast(o, d)
            if hit[0] is None:
                break
            n += 1; o = hit[0] + d * 1e-4
        votes += n % 2
    return votes >= 2

# required +Y offset per vertex (inside the body -> move back until outside, plus clearance), then a smooth envelope
# over the mesh edges so the cloth moves as a sheet (per-vertex pushes tore the embroidery into stripes)
req = [0.0] * len(me.vertices)
for v in (me.vertices if opt.get('push', '1') == '1' else []):
    loc, nrm, idx, d = bvh.find_nearest(v.co, 0.3)
    if loc is None or not inside_body(v.co):
        continue
    p, k = v.co.copy(), 0
    while k < 50 and inside_body(p):
        p.y += 0.01; k += 1
    req[v.index] = k * 0.01 + CLEAR
nb = [[] for _ in me.vertices]
for e in me.edges:
    a, b = e.vertices; nb[a].append(b); nb[b].append(a)
disp = req[:]
for _ in range(int(opt.get('smooth', 40))):
    disp = [max(req[i], (disp[i] + sum(disp[j] for j in nb[i])) / (1 + len(nb[i]))) if nb[i] else disp[i] for i in range(len(disp))]
pushed = sum(1 for r in req if r > 0)
for v in me.vertices:
    v.co.y += disp[v.index]
me.update()

# ---- skinning on the body skeleton
P = 'mixamorig:'
def bpos(n):
    return arm.matrix_world @ arm.data.bones[P + n].head_local
zs2, zs1, zs0, zh = bpos('Spine2').z, bpos('Spine1').z, bpos('Spine').z, bpos('Hips').z
top_z = max(v.co.z for v in me.vertices)
for g in list(cape.vertex_groups):
    cape.vertex_groups.remove(g)
G = {n: cape.vertex_groups.new(name=P + n) for n in ('Spine2', 'Spine1', 'Spine', 'Hips', 'LeftShoulder', 'RightShoulder')}
band = 0.14
for v in me.vertices:
    z, x = v.co.z, v.co.x
    w = {}
    if z > top_z - band:                                   # pinned band: upper chest + shoulders by side
        side = max(0.0, min(1.0, abs(x) / 0.25))
        w['Spine2'] = 1.0 - 0.35 * side
        w['LeftShoulder' if x > 0 else 'RightShoulder'] = 0.35 * side
    else:                                                  # follow the torso down to the hips
        keys = [(top_z - band, 'Spine2'), (zs1, 'Spine1'), (zs0, 'Spine'), (zh, 'Hips')]
        if z >= keys[1][0]:
            t = (keys[0][0] - z) / max(1e-4, keys[0][0] - keys[1][0]); w = {'Spine2': 1 - t, 'Spine1': t}
        elif z >= keys[2][0]:
            t = (keys[1][0] - z) / max(1e-4, keys[1][0] - keys[2][0]); w = {'Spine1': 1 - t, 'Spine': t}
        elif z >= keys[3][0]:
            t = (keys[2][0] - z) / max(1e-4, keys[2][0] - keys[3][0]); w = {'Spine': 1 - t, 'Hips': t}
        else:
            w = {'Hips': 1.0}
    for n, ww in w.items():
        if ww > 1e-4:
            G[n].add([v.index], ww, 'REPLACE')
cape.parent = arm
cape.matrix_parent_inverse = arm.matrix_world.inverted()   # the FBX armature carries a 90 deg X rotation
mod = cape.modifiers.new('Armature', 'ARMATURE'); mod.object = arm

vs2 = [v.co for v in me.vertices]
fit = dict(scale=s, xs=XS, ys=YS, y0=Y0, top=TOP, bottom=BOTTOM, clear=CLEAR, pushed=pushed, verts=len(me.vertices), tris=sum(len(p.vertices) - 2 for p in me.polygons),
           bbox=[[round(min(v[i] for v in vs2), 3) for i in range(3)], [round(max(v[i] for v in vs2), 3) for i in range(3)]],
           bones=dict(spine2=zs2, spine1=zs1, spine=zs0, hips=zh))
dg = bpy.context.evaluated_depsgraph_get(); ev = cape.evaluated_get(dg); em = ev.to_mesh()
ew = [ev.matrix_world @ v.co for v in em.vertices]
fit['eval_bbox'] = [[round(min(v[i] for v in ew), 3) for i in range(3)], [round(max(v[i] for v in ew), 3) for i in range(3)]]
fit['cape_matrix_world'] = [[round(x, 3) for x in r] for r in cape.matrix_world]
ev.to_mesh_clear()
(out / 'cape_fit.json').write_text(json.dumps(fit, indent=1))
print('FIT', json.dumps(fit))

# ---- control renders (workbench, texture colours, ortho)
if opt.get('render', '1') == '1':
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
    sc.render.resolution_x, sc.render.resolution_y = 560, 900
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.1
    views = {'front': (0, -4, 0), 'side': (4, 0, 90), 'back': (0, 4, 180), 'q3back': (3, 3, 135)}
    for name, (x, y, rz) in views.items():
        cam.location = (x, y, 0.95); cam.rotation_euler = (math.radians(90), 0, math.radians(rz))
        sc.render.filepath = str(out / f'fit_{name}.png'); bpy.ops.render.render(write_still=True)

if opt.get('export', '1') == '1':
    bpy.ops.object.select_all(action='DESELECT')
    for o in (arm, body, cape):
        o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=str(out / 'SK_DSM_Full_Rig.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP', apply_unit_scale=True, global_scale=1.0,
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_armature_deform_only=False)
    print('EXPORTED', out / 'SK_DSM_Full_Rig.fbx')

"""OPERATION CHARACTER RECONSTRUCTION · Borin (HERO-TANK-C-MOD) head reconstruction candidate.

The owner's CP023 decision kept the face of HERO-TANK-B ("twarz i kierunek hełmu zachować"); HERO-TANK-C-MOD (in the
world since CP026) carries a different, generic bald Meshy head with a TRELLIS beard block and hair cap. This script
transplants the TANK-B head (same Mixamo skeleton, own Jaw and Eye bones) and its separate beard onto the TANK-C body.

blender -b --factory-startup --python tools/blender/u09_borin_head.py -- <C fbx> <B fbx> <out dir> [--report json]

Nothing is written next to the source FBX files (they belong to the Character Factory): the output is a new FBX with
the TANK-C armature (+ mixamorig:Jaw from B), the TANK-C body with its head removed, the B head and the B beard.
Steps
 1. Both FBX are imported; bone rest positions are read in world space.
 2. Neck cut: a horizontal plane at a fraction of the Neck->Head bone segment chosen inside the cuirass collar, so the
    seam is covered; the C body loses every face above it, the B head keeps every face above a slightly lower plane
    (overlap inside the collar, never a gap).
 3. The B head and beard are moved so B's Head joint lands on C's Head joint, uniformly scaled by the ratio of the
    Head->HeadTop_End lengths (same head size as the helmet fitted for C).
 4. Weights travel by bone name (same Mixamo names); the Jaw bone is added to the C armature at B's (transformed)
    position, parented to Head. Groups for bones C does not have are reported, never silently dropped.
"""
import bpy, bmesh, sys, json
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
C_FBX, B_FBX, OUT = a[0], a[1], a[2]
REPORT = a[a.index('--report') + 1] if '--report' in a else None
R = 'mixamorig:'
rep = {}

bpy.ops.wm.read_factory_settings(use_empty=True)
def imp(path, tag):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    for o in new: o['src'] = tag
    return new
cobjs = imp(C_FBX, 'C'); bobjs = imp(B_FBX, 'B')
carm = next(o for o in cobjs if o.type == 'ARMATURE'); barm = next(o for o in bobjs if o.type == 'ARMATURE')
def bw(arm, name, tail=False):
    b = arm.data.bones[R + name] if R + name in arm.data.bones else arm.data.bones[name]
    return arm.matrix_world @ (b.tail_local if tail else b.head_local)
cH, cN, cT = bw(carm, 'Head'), bw(carm, 'Neck'), bw(carm, 'HeadTop_End')
bH, bN, bT = bw(barm, 'Head'), bw(barm, 'Neck'), bw(barm, 'HeadTop_End')
s = (cT - cH).length / (bT - bH).length
M = Matrix.Translation(cH) @ Matrix.Scale(s, 4) @ Matrix.Translation(-bH)
rep['scale_B_to_C'] = round(s, 4); rep['C_head'] = list(map(lambda v: round(v, 4), cH)); rep['B_head'] = list(map(lambda v: round(v, 4), bH))
cbody = next(o for o in cobjs if o.name.endswith('_BODY')); bbody = next(o for o in bobjs if o.name.endswith('_BODY'))
bbeard = next(o for o in bobjs if 'BEARD' in o.name)
cuirass = next(o for o in cobjs if 'CUIRASS' in o.name)
collar_top = max((cuirass.matrix_world @ v.co).z for v in cuirass.data.vertices)
# cut inside the collar: 3 cm below its rim, never above the Head joint
cut = min(collar_top - 0.03, cH.z - 0.02)
rep['collar_top'] = round(collar_top, 4); rep['cut_C'] = round(cut, 4)

def keep_faces(obj, pred):
    me = obj.data; bm = bmesh.new(); bm.from_mesh(me)
    mw = obj.matrix_world
    dead = [f for f in bm.faces if not pred(mw @ f.calc_center_median())]
    n0 = len(bm.faces)
    bmesh.ops.delete(bm, geom=dead, context='FACES')
    bm.to_mesh(me); bm.free(); me.update()
    return n0, len(me.polygons)
# 1) C body: remove the head (faces above the cut, near the head column only)
r = keep_faces(cbody, lambda p: not (p.z > cut and (Vector((p.x, p.y)) - Vector((cH.x, cH.y))).length < 0.2))
rep['C_body_faces'] = r
# 2) B head: duplicate the B body, keep faces above the (B-space) overlap plane
head = bbody.copy(); head.data = bbody.data.copy(); bpy.context.scene.collection.objects.link(head); head.name = 'SK_BORIN_HEAD_B'
cutB = (cut - 0.025 - cH.z) / s + bH.z
r = keep_faces(head, lambda p: p.z > cutB and (Vector((p.x, p.y)) - Vector((bH.x, bH.y))).length < 0.2 / s)
rep['B_head_faces'] = r
# drop unused material slots on the head
used = {p.material_index for p in head.data.polygons}
rep['head_slots_used'] = sorted(head.data.materials[i].name for i in used if head.data.materials[i])
beard = bbeard.copy(); beard.data = bbeard.data.copy(); bpy.context.scene.collection.objects.link(beard); beard.name = 'SK_BORIN_BEARD_B'
for o in (head, beard):
    o['src'] = 'NEW'
    o.parent = None; o.modifiers.clear()
    o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4)
    o.data.transform(M)
# 3) Jaw bone into the C armature
bpy.context.view_layer.objects.active = carm; carm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = carm.data.edit_bones
inv = carm.matrix_world.inverted()
if R + 'Jaw' not in eb:
    jb = barm.data.bones[R + 'Jaw']
    j = eb.new(R + 'Jaw'); j.head = inv @ (M @ (barm.matrix_world @ jb.head_local)); j.tail = inv @ (M @ (barm.matrix_world @ jb.tail_local))
    j.parent = eb[R + 'Head']; j.use_connect = False
    rep['jaw_added'] = [round(v, 4) for v in (M @ (barm.matrix_world @ jb.head_local))]
bpy.ops.object.mode_set(mode='OBJECT')
cbones = {b.name for b in carm.data.bones}
for o in (head, beard):
    missing = sorted({g.name for g in o.vertex_groups} - cbones)
    rep[o.name + '_groups_missing_in_C'] = missing
    o.parent = carm; o.matrix_parent_inverse = carm.matrix_world.inverted()   # keep the world placement
    m = o.modifiers.new('Armature', 'ARMATURE'); m.object = carm
# 4) export: C armature + new body + B head + B beard (armor pieces stay the original C meshes in Unity)
for o in list(bpy.data.objects):
    if o.get('src') == 'B': bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
cbody.name = 'SK_BORIN_BODY_NOHEAD'
for o in (carm, cbody, head, beard): o.select_set(True)
import os; os.makedirs(OUT, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'SK_BORIN_RECON_v1.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE',
                         axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'BORIN_RECON_v1.blend'))
rep['out'] = 'SK_BORIN_RECON_v1.fbx'
print('REPORT', json.dumps(rep))
if REPORT: json.dump(rep, open(REPORT, 'w'), indent=1)

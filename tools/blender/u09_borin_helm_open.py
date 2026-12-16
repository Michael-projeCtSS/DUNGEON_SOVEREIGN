"""Borin v3 · helmet variant B (open face) cut from the TANK-C helmet (the same helmet, so silhouette and material stay):
faces in front of the face below the brow line are removed, the cut rim gets a 3 mm inward lip (no paper-thin edge), the
piece becomes a Head-skinned mesh SK_BORIN_HELM_OPEN in the v3 .blend/FBX. Variant A = original closed helmet (Unity
prefab), C = no helmet (ModularOutfit head slot off). Owner chooses; B is a proposal for review, not self-approved.
blender -b --factory-startup --python tools/blender/u09_borin_helm_open.py -- <BORIN_RECON_v3.blend> <src blend with SM_HERO_TANK_C_HELM> [brow_z face_y half_w]"""
import bpy, bmesh, sys, os, json
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
V3, SRC = a[0], a[1]
BROW, FACEY, HALFW = [float(x) for x in (a[2:5] if len(a) >= 5 else ('1.556', '-0.012', '0.074'))]
bpy.ops.wm.open_mainfile(filepath=V3)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
with bpy.data.libraries.load(SRC) as (s_, d_): d_.objects = ['SM_HERO_TANK_C_HELM']
h0 = next(o for o in d_.objects if o and o.name.startswith('SM_HERO_TANK_C_HELM'))
mw = h0.matrix_world.copy()
me = h0.data.copy(); me.transform(mw)
helm = bpy.data.objects.new('SK_BORIN_HELM_OPEN', me); bpy.context.scene.collection.objects.link(helm)
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
def cut(f):
    c = f.calc_center_median()
    return c.z < BROW and c.y < FACEY and abs(c.x) < HALFW
dead = [f for f in bm.faces if cut(f)]
deadset = set(dead)
cutv = {v for f in dead for v in f.verts if any(g not in deadset for g in v.link_faces)}   # the new rim only
n0 = len(bm.faces)
bmesh.ops.delete(bm, geom=dead, context='FACES')
bm.normal_update()
rim = [e for e in bm.edges if e.is_boundary and all(v in cutv for v in e.verts)]
res = bmesh.ops.extrude_edge_only(bm, edges=rim)
for v in [g for g in res['geom'] if isinstance(g, bmesh.types.BMVert)]:
    src_ = next((e.other_vert(v) for e in v.link_edges if e.other_vert(v).is_boundary is False), None)
    n = (src_.normal if src_ else Vector((0, -1, 0)))
    v.co -= n * 0.003
bm.to_mesh(me); bm.free(); me.update()
for p in me.polygons: p.use_smooth = True
helm.vertex_groups.new(name='mixamorig:Head').add(list(range(len(me.vertices))), 1.0, 'REPLACE')
helm.parent = arm; helm.matrix_parent_inverse = arm.matrix_world.inverted()
helm.modifiers.new('Armature', 'ARMATURE').object = arm
rep = {'helm_faces': n0, 'removed': len(dead), 'rim_edges': len(rim), 'brow_z': BROW, 'face_y': FACEY, 'half_w': HALFW,
       'materials': [m.name for m in me.materials]}
bpy.ops.wm.save_as_mainfile(filepath=V3)
OUT = os.path.dirname(V3)
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.data.objects:
    if o.name in bpy.context.view_layer.objects and (o == arm or (o.type == 'MESH' and o.name.startswith('SK_BORIN_'))): o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'SK_BORIN_RECON_v3.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE',
                         axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
print('REPORT', json.dumps(rep))

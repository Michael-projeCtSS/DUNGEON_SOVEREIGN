"""Borin v3 · beard without cracks, separate hair variants, export (after u09_borin_sculpt.py + u09_borin_face.py).
blender -b --factory-startup --python tools/blender/u09_borin_v3_post.py -- <face.blend> <out dir> <B body BaseColor png> <raw Meshy hair GLB>
 beard  - the TANK-B beard is a crust of separate strand shells with dark cracks between them: every open border gets
          a skirt (1.5 mm outward along the surface so plates overlap, 3.5 mm down), same UVs and weights as the border.
          Rejected on the way: voxel remesh + UV transfer (texture scrambled), voxel core (slab inverted, covered beard).
 hair A - the original Meshy TANK-C hairstyle with braid (raw GLB downloaded through Meshy MCP, 0 credits; the CF copy
          in Unity is a processed shell): scaled to the new scalp (HAIRFIT width factor, lift, back offset), vertices
          closer than 2 mm to the scalp pushed out along the normal, skinned to Head
 hair B - close crop: the hair painted on the TANK-B scalp is lifted into its own 1.6 mm shell (faces whose albedo is
          hair-dark above the temples), so it can be swapped or removed like any other part
 Bald (variant C) = no hair object. Output SK_BORIN_RECON_v3.fbx + BORIN_RECON_v3.blend + v3_report.json"""
import bpy, bmesh, sys, os, json, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT, ALB, HAIR = a[0], a[1], a[2], a[3]
FITW, LIFT, BACK = [float(x) for x in os.environ.get('HAIRFIT', '1.22,0.012,0.004').split(',')]
SKIRT_OUT, SKIRT_IN = [float(x) for x in os.environ.get('BEARDSKIRT', '0.0015,0.0035').split(',')]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SRC)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
head = bpy.data.objects['SK_BORIN_HEAD_B']; beard = bpy.data.objects['SK_BORIN_BEARD_B']
rep = {}
def world_bvh(o):
    dg = bpy.context.evaluated_depsgraph_get(); bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    t = BVHTree.FromBMesh(bm); bm.free(); return t
def smooth(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
# --- beard: keep the strand shells, close the cracks with skirts ----------------------------------------------------
# attempt 1: voxel remesh of the shells + UV transfer scrambled the strand texture (rejected)
# attempt 2: watertight voxel core under the shells - a remeshed open sheet is a slab, shrinking it turned the back face
#            outward and the core covered the beard (rejected)
# now: every open border of a shell gets a skirt - extruded 1.5 mm outward along the surface (plates overlap) and 3.5 mm
#      down into the beard, same UVs and weights as the border (strands continue into the gap, no dark seam)
if beard.data.shape_keys: bpy.context.view_layer.objects.active = beard; beard.shape_key_clear()
bm = bmesh.new(); bm.from_mesh(beard.data); bm.normal_update()
uvl_ = bm.loops.layers.uv.active
bnd = [e for e in bm.edges if e.is_boundary]
bverts = {v for e in bnd for v in e.verts}
dirs = {}
for v in bverts:
    inner = [e.other_vert(v).co for e in v.link_edges if not e.is_boundary]
    t = (v.co - sum(inner, Vector()) / len(inner)) if inner else Vector()
    t -= v.normal * t.dot(v.normal)
    dirs[v] = (t.normalized() if t.length > 1e-9 else Vector(), v.normal.copy())
uv_of = {}
for v in bverts:
    for l in v.link_loops: uv_of[v] = l[uvl_].uv.copy(); break
res = bmesh.ops.extrude_edge_only(bm, edges=bnd)
newv = [g for g in res['geom'] if isinstance(g, bmesh.types.BMVert)]
for nv in newv:
    src_ = next((e.other_vert(nv) for e in nv.link_edges if e.other_vert(nv) in dirs), None)
    if src_ is None: continue
    t, n = dirs[src_]; nv.co = src_.co + t * SKIRT_OUT - n * SKIRT_IN
for f in {f for v in newv for f in v.link_faces}:
    for l in f.loops:
        v = l.vert
        if v in uv_of: l[uvl_].uv = uv_of[v]
        else:
            src_ = next((e.other_vert(v) for e in v.link_edges if e.other_vert(v) in uv_of), None)
            if src_ is not None: l[uvl_].uv = uv_of[src_]
bm.to_mesh(beard.data); bm.free(); beard.data.update()
rep['beard_skirt_edges'] = len(bnd); rep['beard_shell_faces'] = len(beard.data.polygons)
# loose parts of the strand shells (moustache separable?)
bm = bmesh.new(); bm.from_mesh(beard.data); bm.verts.ensure_lookup_table(); seen = set(); parts = 0
for v in bm.verts:
    if v.index in seen: continue
    parts += 1; st = [v]; seen.add(v.index)
    while st:
        x = st.pop()
        for e in x.link_edges:
            o_ = e.other_vert(x)
            if o_.index not in seen: seen.add(o_.index); st.append(o_)
bm.free(); rep['beard_loose_parts'] = parts
# --- hair A: original Meshy TANK-C hair (raw GLB, 0 credits), fitted to the new scalp -------------------------------
hb = world_bvh(head)
hv = [head.matrix_world @ v.co for v in head.data.vertices]
ztop = max(p.z for p in hv)
band = [p for p in hv if ztop - 0.05 < p.z < ztop - 0.03]
hx = max(p.x for p in band) - min(p.x for p in band); hy = max(p.y for p in band) - min(p.y for p in band)
hcy = (max(p.y for p in band) + min(p.y for p in band)) / 2; hcx = (max(p.x for p in band) + min(p.x for p in band)) / 2
bpy.ops.import_scene.gltf(filepath=HAIR)
hairA = next(o for o in bpy.context.selected_objects if o.type == 'MESH'); hairA.name = 'SK_BORIN_HAIR_A'
bpy.ops.object.select_all(action='DESELECT'); hairA.select_set(True); bpy.context.view_layer.objects.active = hairA
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
gv = hairA.data.vertices
zmax = max(v.co.z for v in gv); zmin = min(v.co.z for v in gv)
low = [v.co for v in gv if v.co.z < zmin + 0.25 * (zmax - zmin)]
if sum(c.y for c in low) / len(low) < 0:                       # braid must hang at the back (+Y)
    for v in gv: v.co.x, v.co.y = -v.co.x, -v.co.y
cap = [v.co for v in gv if v.co.z > zmax - 0.30 * (zmax - zmin)]
cx = max(c.x for c in cap) - min(c.x for c in cap)
s_ = hx * FITW / cx
ccy = (max(c.y for c in cap) + min(c.y for c in cap)) / 2; ccx = (max(c.x for c in cap) + min(c.x for c in cap)) / 2
for v in gv:
    v.co = Vector(((v.co.x - ccx) * s_ + hcx, (v.co.y - ccy) * s_ + hcy + BACK, (v.co.z - zmax) * s_ + ztop + LIFT))
pushed = 0
for v in gv:
    p = v.co.copy(); loc, nrm, idx, dist = hb.find_nearest(p)
    if loc is None: continue
    side = (p - loc).dot(nrm)
    if side < 0.002: v.co = loc + nrm * (0.002 + 0.2 * max(0.0, -side)); pushed += 1
hairA.data.update()
for p_ in hairA.data.polygons: p_.use_smooth = True
hairA.data.materials[0].name = 'M_BORIN_RAW_HAIR_A'
for im_ in bpy.data.images:
    if im_.size[0] > 0 and im_.name.startswith('Image_0'):
        im_.filepath_raw = os.path.join(OUT, 'T_BORIN_HAIR_A_BaseColor.png'); im_.file_format = 'PNG'; im_.save()
hairA.vertex_groups.new(name='mixamorig:Head').add(list(range(len(gv))), 1.0, 'REPLACE')
hairA.modifiers.new('Armature', 'ARMATURE').object = arm; hairA.parent = arm; hairA.matrix_parent_inverse = arm.matrix_world.inverted()
bpy.context.view_layer.update()
wb = [hairA.matrix_world @ Vector(c) for c in hairA.bound_box]; rep['hairA_bounds_z'] = [round(min(v.z for v in wb), 3), round(max(v.z for v in wb), 3)]
rep['hairA'] = {'scale': round(s_, 4), 'head_band_w': round(hx, 4), 'pushed': pushed, 'verts': len(gv)}
bpy.data.objects.remove(bpy.data.objects['SK_HERO_TANK_C_HAIR'], do_unlink=True)
# --- hair B: close crop lifted off the painted scalp ------------------------------------------------------------------
img = bpy.data.images.load(ALB); W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
me = head.data; uvl = me.uv_layers.active.data
sel = []
for poly in me.polygons:
    c = head.matrix_world @ poly.center
    if c.z < 1.535 or (c.y < -0.03 and c.z < 1.585): continue          # scalp only: above the temples, not the forehead
    uv = sum((uvl[li].uv for li in poly.loop_indices), Vector((0, 0))) / poly.loop_total
    r, g, b, _ = px[min(H - 1, int(uv.y * H)), min(W - 1, int(uv.x * W))]
    if max(r, g, b) < 0.33: sel.append(poly.index)
rep['hairB_faces'] = len(sel)
hairB = head.copy(); hairB.data = head.data.copy(); bpy.context.scene.collection.objects.link(hairB); hairB.name = 'SK_BORIN_HAIR_B'
if hairB.data.shape_keys:
    bpy.context.view_layer.objects.active = hairB; hairB.shape_key_clear()
bm = bmesh.new(); bm.from_mesh(hairB.data); bm.faces.ensure_lookup_table()
keep = set(sel); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context='FACES')
for v in bm.verts: v.co += v.normal * 0.0016
bm.to_mesh(hairB.data); bm.free(); hairB.data.update()
for p in hairB.data.polygons: p.use_smooth = True
# --- export -------------------------------------------------------------------------------------------------------------
keepobjs = [arm, head, beard, hairA, hairB, bpy.data.objects['SK_BORIN_BODY_NOHEAD'], bpy.data.objects['SK_BORIN_EYE_L'], bpy.data.objects['SK_BORIN_EYE_R']]
bpy.ops.object.select_all(action='DESELECT')
for o in keepobjs: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'SK_BORIN_RECON_v3.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE',
                         axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'BORIN_RECON_v3.blend'))
json.dump(rep, open(os.path.join(OUT, 'v3_report.json'), 'w'), indent=1); print('REPORT', json.dumps(rep))

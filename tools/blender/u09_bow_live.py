"""CP053 Sylwen bow kit (procedural, local, 0 PLN). Reads the U07 kit bow SM_BOW_TRACKER.fbx (read only) and writes to
<out dir>:
  SM_BOW_TRACKER_LIVE.fbx  - the same bow with the modelled string removed and two empties NOCK_TOP / NOCK_BOTTOM at the
                             string ends (the runtime BowString draws the string between them and pulls it to the hand)
  SM_ARROW_TRACKER.fbx     - arrow along +Z, pivot at the nock (shaft / steel head / 3 fletchings, 3 material slots)
  SM_QUIVER_TRACKER.fbx    - leather quiver with rim, strap and 7 fletched arrows, separate object (pivot at its back
                             contact, opening towards +Z)
Same FBX settings as the U04/U07 kit (Unity: metres, Y up). Materials are assigned in Unity.
blender -b --factory-startup --python tools/blender/u09_bow_live.py -- <SM_BOW_TRACKER.fbx> <out dir>"""
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix

a = sys.argv[sys.argv.index('--') + 1:]
src, out = a[0], a[1]
os.makedirs(out, exist_ok=True)
FBX = dict(use_selection=True, object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
           axis_forward='Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=False,
           use_tspace=True, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)


def export(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name), **FBX)


# ---- bow: remove the string island, mark its ends
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src, axis_forward='Z', axis_up='Y')
bow = next(o for o in bpy.data.objects if o.type == 'MESH')
bm = bmesh.new(); bm.from_mesh(bow.data); bm.verts.ensure_lookup_table()
seen, isl = set(), []
for v in bm.verts:
    if v.index in seen: continue
    st, comp = [v], []; seen.add(v.index)
    while st:
        x = st.pop(); comp.append(x)
        for e in x.link_edges:
            y = e.other_vert(x)
            if y.index not in seen: seen.add(y.index); st.append(y)
    isl.append(comp)
def ext(c): return [max(v.co[i] for v in c) - min(v.co[i] for v in c) for i in range(3)]
string = max(isl, key=lambda c: max(ext(c)) / (sorted(ext(c))[1] + 1e-4))
e = ext(string); k = e.index(max(e))
lo = min(string, key=lambda v: v.co[k]).co.copy(); hi = max(string, key=lambda v: v.co[k]).co.copy()
mid = sum((v.co for v in string), Vector()) / len(string)
lo_p = mid.copy(); lo_p[k] = lo[k]; hi_p = mid.copy(); hi_p[k] = hi[k]
print('STRING verts', len(string), 'axis', k, 'len', round(e[k], 3), 'ends', [round(c, 4) for c in lo_p], [round(c, 4) for c in hi_p])
bmesh.ops.delete(bm, geom=string, context='VERTS'); bm.to_mesh(bow.data); bm.free()
bow.name = bow.data.name = 'SM_BOW_TRACKER_LIVE'
nocks = []
for n, p in (('NOCK_BOTTOM', lo_p), ('NOCK_TOP', hi_p)):
    em = bpy.data.objects.new(n, None); bpy.context.scene.collection.objects.link(em)
    em.parent = bow; em.location = p; em.empty_display_size = 0.02          # object-local (identity parent inverse)
    nocks.append(em)
export([bow] + nocks, 'SM_BOW_TRACKER_LIVE.fbx')


# ---- arrow and quiver (simple game meshes, 3 material slots on the arrow)
def mat(n):
    return bpy.data.materials.get(n) or bpy.data.materials.new(n)


def add_cyl(bm, matidx, base, r0, r1, length, seg=8, cap=True, axis=Matrix.Identity(4)):
    ring0, ring1 = [], []
    for i in range(seg):
        t = 2 * math.pi * i / seg
        ring0.append(bm.verts.new(axis @ (Vector(base) + Vector((r0 * math.cos(t), r0 * math.sin(t), 0)))))
        ring1.append(bm.verts.new(axis @ (Vector(base) + Vector((r1 * math.cos(t), r1 * math.sin(t), length)))))
    fs = []
    for i in range(seg):
        j = (i + 1) % seg
        fs.append(bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i])))
    if cap:
        fs.append(bm.faces.new(list(reversed(ring0)))); fs.append(bm.faces.new(ring1))
    for f in fs: f.material_index = matidx
    return ring1


def arrow_into(bm, M, length=0.76, mats=(0, 1, 2)):
    """Arrow along +Z of matrix M, nock at the origin."""
    add_cyl(bm, mats[0], (0, 0, 0), 0.0042, 0.0042, length - 0.055, seg=8, axis=M)
    # steel bodkin head: 4-sided pyramid
    base = [M @ Vector((0.009 * math.cos(t), 0.009 * math.sin(t), length - 0.06)) for t in (0, math.pi / 2, math.pi, 1.5 * math.pi)]
    vb = [bm.verts.new(p) for p in base]; tip = bm.verts.new(M @ Vector((0, 0, length)))
    fs = [bm.faces.new((vb[i], vb[(i + 1) % 4], tip)) for i in range(4)] + [bm.faces.new(list(reversed(vb)))]
    for f in fs: f.material_index = mats[1]
    # three fletchings (thin quads with a back face), 120 deg apart, near the nock
    for i in range(3):
        t = 2 * math.pi * i / 3 + math.pi / 2; d = Vector((math.cos(t), math.sin(t), 0))
        q = [Vector((0, 0, 0.025)) + d * 0.004, Vector((0, 0, 0.14)) + d * 0.004, Vector((0, 0, 0.12)) + d * 0.02, Vector((0, 0, 0.03)) + d * 0.022]
        vs = [bm.verts.new(M @ p) for p in q]
        f1 = bm.faces.new(vs); f2 = bm.faces.new(list(reversed([bm.verts.new(M @ (p + Vector((d.y, -d.x, 0)) * 0.0008)) for p in q])))
        f1.material_index = f2.material_index = mats[2]
    # nock
    add_cyl(bm, mats[1], (0, 0, -0.008), 0.0052, 0.0047, 0.01, seg=8, axis=M)


bpy.ops.wm.read_factory_settings(use_empty=True)
me = bpy.data.meshes.new('SM_ARROW_TRACKER'); bm = bmesh.new()
arrow_into(bm, Matrix.Identity(4)); bm.to_mesh(me); bm.free()
for pl in me.polygons: pl.use_smooth = True
for n in ('ARROW_WOOD', 'ARROW_STEEL', 'ARROW_FEATHER'): me.materials.append(mat(n))
ob = bpy.data.objects.new('SM_ARROW_TRACKER', me); bpy.context.scene.collection.objects.link(ob)
export([ob], 'SM_ARROW_TRACKER.fbx')

bpy.ops.wm.read_factory_settings(use_empty=True)
me = bpy.data.meshes.new('SM_QUIVER_TRACKER'); bm = bmesh.new()
H, R0, R1 = 0.52, 0.048, 0.058                       # body: tapered tube, opening at +Z; pivot = back contact (body at +Y)
C = Matrix.Translation((0, R1 * 0.9, 0))
add_cyl(bm, 0, (0, 0, 0), R0, R1, H, seg=14, cap=False, axis=C)
add_cyl(bm, 0, (0, 0, -0.012), R0 * 0.85, R0, 0.012, seg=14, cap=True, axis=C)              # bottom cap
add_cyl(bm, 1, (0, 0, H - 0.03), R1 + 0.004, R1 + 0.006, 0.035, seg=14, cap=False, axis=C)  # rim band
add_cyl(bm, 1, (0, 0, 0.08), R0 + 0.006, R0 + 0.007, 0.03, seg=14, cap=False, axis=C)        # lower band
for z in (0.12, 0.40):                                                                         # strap loops at the back
    add_cyl(bm, 1, (0, 0, z), 0.012, 0.012, 0.03, seg=6, axis=Matrix.Translation((0, 0.004, 0)))
for i, (dx, dy, tilt) in enumerate([(0, 0, 0), (0.022, 0.012, 4), (-0.022, 0.012, -4), (0.012, -0.022, 3), (-0.014, -0.02, -3), (0.03, -0.004, 6), (-0.03, -0.006, -6)]):
    # nock up, fletching out of the opening, head inside the tube
    M = C @ Matrix.Translation((dx, dy, H + 0.09 + 0.012 * (i % 3))) @ Matrix.Rotation(math.radians(tilt), 4, 'Y') @ Matrix.Rotation(math.pi, 4, 'X')
    arrow_into(bm, M, length=0.58, mats=(2, 3, 4))
bm.to_mesh(me); bm.free()
for pl in me.polygons: pl.use_smooth = True                  # round tube and shafts (FBX FACE smoothing)
for n in ('QUIVER_LEATHER', 'QUIVER_TRIM', 'ARROW_WOOD', 'ARROW_STEEL', 'ARROW_FEATHER'): me.materials.append(mat(n))
ob = bpy.data.objects.new('SM_QUIVER_TRACKER', me); bpy.context.scene.collection.objects.link(ob)
export([ob], 'SM_QUIVER_TRACKER.fbx')
print('BOWKIT done', out)

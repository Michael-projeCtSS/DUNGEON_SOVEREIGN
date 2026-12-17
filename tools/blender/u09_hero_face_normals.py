"""CP056 hero face normals pass (Kesh, reusable for the other RECON heads).

u09_borin_face.py welds the Meshy triangle soup and clears its custom normals so the new lids shade smoothly. On low-poly
Meshy faces (Kesh) the long triangles that run from the eye corner down the cheek keep their far vertex while the eye
end is pulled into the socket: the face tilts and smooth shading turns it into a dark wedge ("cheek streak").

This pass leaves geometry, UVs, weights and shape keys untouched and only writes custom split normals:
  - outside the eye zone: the smooth normals of the pre-surgery surface (v0, welded), inverse-distance blend of the
    nearest v0 vertices, optionally relaxed over the welded v1 neighbourhood;
  - lids/sockets (ellipse radius < R_IN): the v1 normals as they are;
  - transition ring R_IN..R_OUT: smoothstep blend.
Metric (printed, saved in the report): crease = angle between the shading normal and the v0 reference normal in the
cheek zone below each eye (p95, max), before/after.

blender -b --factory-startup --python tools/blender/u09_hero_face_normals.py -- <v1 .blend> <v0 .blend> <out dir> <cfg json>
  env R_IN (1.3), R_OUT (2.1), SPLIT (3 rounds; 0 = normals only), SPLIT_LEN (0.004 m)
Split step: edges that cross the transition ring (one end inside R_IN*1.2, the other beyond R_OUT) and are longer than
SPLIT_LEN are halved (bmesh subdivide interpolates UVs, weights and shape-key layers; the midpoint lies on the original
planar face, so the surface does not move). Without it a socket vertex's inward normal is interpolated over the whole
3-4 cm sliver triangle down to the cheek.
"""
import bpy, bmesh, sys, os, json, math
from mathutils import Vector, kdtree

a = sys.argv[sys.argv.index('--') + 1:]
V1, V0, OUT, CFGP = a
CFG = json.load(open(CFGP, encoding='utf-8'))
R_IN, R_OUT = float(os.environ.get('R_IN', 1.3)), float(os.environ.get('R_OUT', 2.1))
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=V1)
head = bpy.data.objects[CFG['head']]; me = head.data; mw = head.matrix_world
PFX = CFG['prefix']

# --- v0 reference surface (same object name in the v0 file -> appended as <name>.001) ---------------------------------
with bpy.data.libraries.load(V0, link=False) as (src, dst):
    dst.meshes = [n for n in src.meshes]
ref_me = None
for m in dst.meshes:
    if m is not None and len(m.vertices) > 1000 and (ref_me is None or len(m.vertices) > len(ref_me.vertices)): ref_me = m
assert ref_me is not None, 'v0 head mesh not found'
bm0 = bmesh.new(); bm0.from_mesh(ref_me)
bmesh.ops.remove_doubles(bm0, verts=bm0.verts, dist=0.00005)
bm0.normal_update()
kd = kdtree.KDTree(len(bm0.verts))
for v in bm0.verts: kd.insert(mw @ v.co, v.index)
kd.balance()
bm0.verts.ensure_lookup_table()
N0 = [(mw.to_3x3() @ v.normal).normalized() for v in bm0.verts]

def ref_normal(p, like=None):
    """IDW of the nearest v0 normals; with `like`, only those within ~60 deg of it (hair strands lying over the brow
    must not lend their normals to the skin under them)."""
    acc = Vector(); wsum = 0.0
    for co, i, d in kd.find_n(p, 16):
        if like is not None and N0[i].dot(like) < 0.5: continue
        w = 1.0 / max(d, 1e-4) ** 2; acc += N0[i] * w; wsum += w
    if wsum == 0: return like if like is not None else Vector((0, -1, 0))
    return (acc / wsum).normalized()

ZC, AX, AZ, TILT, CY = CFG['zc'], CFG['ax'], CFG['az'], CFG.get('tilt', 0.0), CFG['cy']
EYES = [CFG['eyes'][k] for k in ('L', 'R')]
def ell(p):
    best = 1e9
    for xc in EYES:
        side = 1 if xc > 0 else -1; dx = p.x - xc; w = p.z - ZC - side * dx * TILT
        best = min(best, math.sqrt((dx / AX) ** 2 + (w / AZ) ** 2))
    return best
def sstep(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
def cheek(p):          # zone below each eye where the streak runs (front faces only)
    return p.y < CY + 0.02 and any(abs(p.x - xc) < AX * 1.6 for xc in EYES) and ZC - 0.05 < p.z < ZC - AZ * 1.6

# --- split the long edges that cross the transition ring ----------------------------------------------------------------
SPLIT, SPLIT_LEN = int(os.environ.get('SPLIT', 3)), float(os.environ.get('SPLIT_LEN', 0.004))
n_before = len(me.vertices); split_edges = 0
for _ in range(SPLIT):
    bm = bmesh.new(); bm.from_mesh(me)
    eds = []
    for e in bm.edges:
        p1, p2 = mw @ e.verts[0].co, mw @ e.verts[1].co
        if (p1 - p2).length < SPLIT_LEN or min(p1.y, p2.y) > CY + 0.02: continue
        r1, r2 = ell(p1), ell(p2)
        if min(r1, r2) < R_IN * 1.2 and max(r1, r2) > R_OUT: eds.append(e)
    if not eds: bm.free(); break
    split_edges += len(eds)
    ret = bmesh.ops.subdivide_edges(bm, edges=eds, cuts=1, use_grid_fill=False)
    newv = {g for g in ret['geom_inner'] if isinstance(g, bmesh.types.BMVert)}
    bmesh.ops.triangulate(bm, faces=list({f for v in newv for f in v.link_faces if len(f.verts) > 3}))
    bm.to_mesh(me); bm.free(); me.update()
split_info = {'rounds': SPLIT, 'edges_split': split_edges, 'verts_added': len(me.vertices) - n_before}
print('SPLIT', split_info)

# --- current shading normals (smooth, per vertex since the mesh is welded) --------------------------------------------
me.calc_loop_triangles() if hasattr(me, 'calc_loop_triangles') else None
bm_n = bmesh.new(); bm_n.from_mesh(me); bm_n.normal_update(); bm_n.verts.ensure_lookup_table()
vn = [(mw.to_3x3() @ v.normal).normalized() if v.normal.length > 1e-8 else Vector((0, -1, 0)) for v in bm_n.verts]; bm_n.free()
pos = [mw @ v.co for v in me.vertices]
had_custom = me.has_custom_normals
cur_loop = [Vector(ln.vector) for ln in me.corner_normals] if hasattr(me, 'corner_normals') else None

def crease_stats(normal_of_vertex):
    angs = []
    for i, p in enumerate(pos):
        if not cheek(p) or ell(p) < R_IN: continue
        n = normal_of_vertex(i); r = ref_normal(p, vn[i])
        angs.append(math.degrees(n.angle(r)))
    angs.sort()
    if not angs: return {'n': 0}
    return {'n': len(angs), 'p50_deg': round(angs[len(angs) // 2], 2), 'p95_deg': round(angs[int(len(angs) * .95)], 2), 'max_deg': round(angs[-1], 2)}

before = crease_stats(lambda i: vn[i])

# --- new per-vertex normals -------------------------------------------------------------------------------------------
new_vn = []
for i, p in enumerate(pos):
    t = sstep((ell(p) - R_IN) / (R_OUT - R_IN))
    if p.y > CY + 0.06: t = 0.0                    # back of the head / hood: unchanged
    t *= sstep((ZC + AZ - p.z) / (2 * AZ))         # only at and below the eye line (brow, fringe: unchanged)
    new_vn.append(vn[i].lerp(ref_normal(p, vn[i]), t).normalized() if t > 0 else vn[i])
after = crease_stats(lambda i: new_vn[i])

inv = mw.to_3x3().inverted()
local = [(inv @ n).normalized() for n in new_vn]
me.normals_split_custom_set_from_vertices([tuple(n) for n in local])
for p in me.polygons: p.use_smooth = True
me.update()
rep = {'v1': os.path.basename(V1), 'v0': os.path.basename(V0), 'r_in': R_IN, 'r_out': R_OUT, 'had_custom_normals_before': had_custom,
       'split': split_info, 'cheek_crease_before': before, 'cheek_crease_after': after, 'verts': len(me.vertices)}
print('NORMALS', json.dumps(rep))

out_name = CFG.get('normals_out_name', CFG['out_name'] + '_1')
bpy.ops.object.select_all(action='DESELECT')
arm = head.find_armature() or next(o for o in bpy.data.objects if o.type == 'ARMATURE')
objs = [arm] + [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(f'SK_{PFX}_')]
for o in objs: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, out_name + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options=CFG.get('fbx_scale', 'FBX_SCALE_NONE'),
                         axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
for m in dst.meshes:
    if m is not None and m.users == 0: bpy.data.meshes.remove(m)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, out_name.replace('SK_', '') + '.blend'))
json.dump(rep, open(os.path.join(OUT, 'normals_report.json'), 'w'), indent=1)

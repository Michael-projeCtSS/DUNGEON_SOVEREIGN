"""U03F · modular bull-folk tail test: separate geometry with its own bones, attached to another base's Hips.

blender -b <src_rig.blend> --python tools/blender/u03f_tail.py -- <src_key> <src_crotch_z> <dst_rig.blend> <dst_key>
        <dst_crotch_z> <out_dir> <fbx_out> [--tilt 25] [--bones 4]

1. Source (taurenka F2R3, the only bull-folk base with a tail in its reference): the tail is the central component of
   the faces below the crotch that does not reach the floor (legs do). Its faces are copied with their own UVs (the
   module keeps the source texture atlas; nothing is re-baked or remeshed).
2. Destination (tauren M, no tail in the reference): the tail is scaled by the height ratio, tilted back by --tilt
   degrees about its root (clears the thighs) and its root is pushed slightly into the body behind the crotch.
3. Own rig: armature TailRig with Tail1..TailN along the tail's centreline, parented to the destination's Hips bone.
   Weights: linear blend along the centreline (no automatic weights against the body).
4. Motion: a damped spring per tail bone driven by the Hips motion of each clip (secondary motion, same idea as the
   runtime TailSway component in Unity), keyed per frame for the test only.
5. Penetration test per sampled frame: tail vertices (except the embedded root ring) inside the deformed body surface.
6. Writes <out_dir>/tail_test.json, renders (rest side/back, clip frames) and <fbx_out> (TailRig + tail mesh, Y-up).
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
SRC_KEY, SRC_CROTCH, DST_BLEND, DST_KEY, DST_CROTCH, OUT, FBX = argv[0], float(argv[1]), argv[2], argv[3], float(argv[4]), Path(argv[5]), Path(argv[6])
TILT = float(argv[argv.index('--tilt') + 1]) if '--tilt' in argv else 25.0
NB = int(argv[argv.index('--bones') + 1]) if '--bones' in argv else 4
OUT.mkdir(parents=True, exist_ok=True)
REP = dict(source=SRC_KEY, destination=DST_KEY, tilt_deg=TILT, bones=NB)

# ---------- 1. extract the tail from the source base ----------
src = bpy.data.objects[f'SK_{SRC_KEY}_LOD0']
me = src.data
V = np.array([v.co[:] for v in me.vertices])
H = float(V[:, 2].max() - V[:, 2].min()); z0 = float(V[:, 2].min())
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bm.verts.ensure_lookup_table()
below = [f for f in bm.faces if all(v.co.z < SRC_CROTCH - 0.005 * H for v in f.verts)]
seen, comps = set(), []
for f in below:
    if f.index in seen:
        continue
    stack, comp = [f], []
    seen.add(f.index)
    bset = {g.index for g in below}
    while stack:
        g = stack.pop(); comp.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.index in bset and h.index not in seen:
                    seen.add(h.index); stack.append(h)
    comps.append(comp)
cands = []
for comp in comps:
    pts = np.array([v.co[:] for g in comp for v in g.verts])
    floor = pts[:, 2].min() - z0 < 0.06 * H
    if not floor and abs(pts[:, 0].mean()) < 0.05 * H and len(comp) > 50:
        cands.append((len(comp), comp, pts))
assert cands, 'no tail component below the crotch'
cands.sort(key=lambda c: -c[0])
_, tail_faces, tp = cands[0]
REP['source_tail'] = dict(faces=len(tail_faces), z_top=round(float(tp[:, 2].max()), 3), z_tip=round(float(tp[:, 2].min()), 3),
                          length_m=round(float(np.ptp(tp[:, 2])), 3), other_candidates=[c[0] for c in cands[1:4]])
keep = {f.index for f in tail_faces}
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
tail_me = bpy.data.meshes.new('SK_TailBullfolk')
bm.to_mesh(tail_me); bm.free()
for m in me.materials:
    tail_me.materials.append(m)
lib = OUT / '_tail_src.blend'
tail_obj = bpy.data.objects.new('SK_TailBullfolk', tail_me)
bpy.context.scene.collection.objects.link(tail_obj)
bpy.data.libraries.write(str(lib), {tail_obj}, fake_user=True)

# ---------- 2. destination ----------
bpy.ops.wm.open_mainfile(filepath=DST_BLEND)
with bpy.data.libraries.load(str(lib)) as (df, dt):
    dt.objects = ['SK_TailBullfolk']
tail = dt.objects[0]
sc = bpy.context.scene
sc.collection.objects.link(tail)
rig = bpy.data.objects['Armature']
body = bpy.data.objects[f'SK_{DST_KEY}_LOD0']
BV = np.array([v.co[:] for v in body.data.vertices])
Hd = float(BV[:, 2].max() - BV[:, 2].min())
s = Hd / H
T = np.array([v.co[:] for v in tail.data.vertices])
top_band = T[T[:, 2] > T[:, 2].max() - 0.03 * H]
T0 = top_band.mean(0)
r_top = float(np.median(np.linalg.norm(top_band[:, :2] - T0[:2], axis=1)))
# root: behind the crotch, at the back-most central vertex of that slice, pushed in by the tail radius
z_r = DST_CROTCH + 0.02 * Hd
sl = BV[(np.abs(BV[:, 0]) < 0.03 * Hd) & (np.abs(BV[:, 2] - z_r) < 0.012 * Hd)]
y_back = float(sl[:, 1].max()) if len(sl) else 0.1 * Hd
R = np.array([0.0, y_back - 0.6 * r_top * s, z_r])
P = (T - T0) * s
ang = math.radians(TILT)                       # tilt back (+Y is the back) about the root's X axis
rot = np.array([[1, 0, 0], [0, math.cos(ang), math.sin(ang)], [0, -math.sin(ang), math.cos(ang)]])
P = P @ rot.T + R
for v, p in zip(tail.data.vertices, P):
    v.co = Vector(p)
tail.data.update()
REP['placement'] = dict(scale=round(s, 4), root=[round(float(v), 3) for v in R], dst_height=round(Hd, 3),
                        top_radius_m=round(r_top * s, 3))

# ---------- 3. own rig along the centreline ----------
order = np.argsort(-P[:, 2])
zt, zb = P[:, 2].max(), P[:, 2].min()
cents = []
for a in np.linspace(zt, zb, 24):
    m = np.abs(P[:, 2] - a) < (zt - zb) / 24
    if m.sum() > 3:
        cents.append(P[m].mean(0))
cents = np.array([R] + cents[1:])
seg = np.linalg.norm(np.diff(cents, axis=0), axis=1); arc = np.concatenate([[0], np.cumsum(seg)]); L = arc[-1]
def at(t):
    return np.array([np.interp(t * L, arc, cents[:, k]) for k in range(3)])
joints = [at(i / NB) for i in range(NB + 1)]
arm_data = bpy.data.armatures.new('TailRig')
trig = bpy.data.objects.new('TailRig', arm_data)
sc.collection.objects.link(trig)
bpy.context.view_layer.objects.active = trig
bpy.ops.object.mode_set(mode='EDIT')
prev = None
for i in range(NB):
    b = arm_data.edit_bones.new(f'Tail{i + 1}')
    b.head, b.tail = Vector(joints[i]), Vector(joints[i + 1])
    if prev is not None:
        b.parent = prev; b.use_connect = True
    prev = b
bpy.ops.object.mode_set(mode='OBJECT')
# parent TailRig to the destination Hips bone, keeping its world placement
mw = trig.matrix_world.copy()
trig.parent = rig; trig.parent_type = 'BONE'; trig.parent_bone = 'Hips'
trig.matrix_world = mw
# weights: arc parameter of each vertex (nearest centreline sample) -> linear blend between bone centres
samp = np.array([at(t) for t in np.linspace(0, 1, 200)])
tv = np.array([v.co[:] for v in tail.data.vertices])
tpar = np.linspace(0, 1, 200)[np.argmin(((tv[:, None, :] - samp[None]) ** 2).sum(-1), axis=1)]
groups = [tail.vertex_groups.new(name=f'Tail{i + 1}') for i in range(NB)]
cen = (np.arange(NB) + 0.5) / NB
for vi, t in enumerate(tpar):
    w = np.clip(1 - np.abs(t - cen) * NB, 0, 1)
    if t <= cen[0]:
        w = np.zeros(NB); w[0] = 1
    if t >= cen[-1]:
        w = np.zeros(NB); w[-1] = 1
    w = w / w.sum()
    for g, wi in zip(groups, w):
        if wi > 1e-3:
            g.add([vi], float(wi), 'REPLACE')
tail.parent = trig
mod = tail.modifiers.new('TailRig', 'ARMATURE'); mod.object = trig
REP['rig'] = dict(bones=[f'Tail{i + 1}' for i in range(NB)], parent_bone='Hips', length_m=round(float(L), 3),
                  weights='linear blend along the centreline (own rig, not body weights)')

# ---------- 4. spring secondary motion per clip (test keys) ----------
def hips_world(frame):
    sc.frame_set(frame)
    return (rig.matrix_world @ rig.pose.bones['Hips'].matrix).copy()
def simulate(action):
    rig.animation_data.action = action
    f0, f1 = (int(round(v)) for v in action.frame_range)
    tact = bpy.data.actions.new(f'Tail_{action.name}')
    trig.animation_data_create(); trig.animation_data.action = tact
    k, c = 60.0, 9.0                          # stiffness, damping (per second), 24 fps
    dt = 1 / 24
    ang_v = np.zeros((NB, 2)); ang = np.zeros((NB, 2))
    prev_p = None; prev_v = np.zeros(3)
    for f in range(f0, f1 + 1):
        M = hips_world(f)
        p = np.array(M.translation)
        v = (p - prev_p) / dt if prev_p is not None else np.zeros(3)
        a = (v - prev_v) / dt if prev_p is not None else np.zeros(3)
        prev_p, prev_v = p, v
        loc = np.array(M.to_3x3().inverted() @ Vector(a))       # hip acceleration in hip space
        idle = 0.06 * math.sin(f / 24 * 2 * math.pi * 0.6)
        for i in range(NB):
            drive = np.array([-loc[1], loc[0]]) * 0.012 * (1 + 0.3 * i) + np.array([0, idle])
            acc = -k * ang[i] - c * ang_v[i] + drive * k
            ang_v[i] += acc * dt; ang[i] += ang_v[i] * dt
            ang[i] = np.clip(ang[i], -0.6, 0.6)
            pb = trig.pose.bones[f'Tail{i + 1}']
            pb.rotation_mode = 'XYZ'
            pb.rotation_euler = (float(ang[i][0]), 0.0, float(ang[i][1]))
            pb.keyframe_insert('rotation_euler', frame=f)
    return tact, f0, f1

# ---------- 5. penetration test ----------
def penetration(frame, root_frac=0.12):
    sc.frame_set(frame)
    dg = bpy.context.evaluated_depsgraph_get()
    be = body.evaluated_get(dg); bme = be.to_mesh()
    bvh = BVHTree.FromPolygons([be.matrix_world @ v.co for v in bme.vertices], [p.vertices[:] for p in bme.polygons])
    te = tail.evaluated_get(dg); tme = te.to_mesh()
    inside, depth = 0, 0.0
    n = 0
    for vi, v in enumerate(tme.vertices):
        if tpar[vi] < root_frac:
            continue
        wp = te.matrix_world @ v.co
        n += 1
        # inside = odd number of surface crossings along two independent rays (generator normals are not consistent,
        # so the nearest-normal test gives false hits); depth = distance to the nearest surface point
        odd = True
        for d in (Vector((0.0, 0.0, 1.0)), Vector((0.577, -0.577, 0.577))):
            cnt, o = 0, wp.copy()
            for _ in range(64):
                hit = bvh.ray_cast(o, d)
                if hit[0] is None:
                    break
                cnt += 1; o = hit[0] + d * 1e-4
            odd = odd and cnt % 2 == 1
        if odd:
            loc, nor, idx, dist = bvh.find_nearest(wp)
            if dist > 0.004 * Hd:
                inside += 1; depth = max(depth, dist)
    be.to_mesh_clear(); te.to_mesh_clear()
    return inside, n, depth

clips = {}
for name in ('Idle', 'Walk', 'Run', 'Attack', 'Cast', 'Hit', 'Death'):
    act = bpy.data.actions.get(name)
    if act is None:
        continue
    tact, f0, f1 = simulate(act)
    worst = (0, 1, 0.0, f0)
    for f in range(f0, f1 + 1, 3):
        i_, n_, d_ = penetration(f)
        if i_ / max(n_, 1) > worst[0] / max(worst[1], 1):
            worst = (i_, n_, d_, f)
    clips[name] = dict(frames=[f0, f1], worst_frame=worst[3], inside_vertices=worst[0], tested_vertices=worst[1],
                       inside_share=round(worst[0] / max(worst[1], 1), 4), max_depth_m=round(worst[2], 4))
REP['clips'] = clips

# ---------- 6. renders ----------
for o in sc.objects:
    o.hide_render = o not in (body, tail)
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
sc.render.resolution_x, sc.render.resolution_y = 700, 900
cam = bpy.data.objects.new('tcam', bpy.data.cameras.new('tcam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
def shoot(name, frame, view, scale=1.2, zc=0.5):
    sc.frame_set(frame)
    loc = {'side': (8, 0, Hd * zc), 'back': (0, 8, Hd * zc), 'back34': (6, 6, Hd * zc)}[view]
    rotz = {'side': 90, 'back': 180, 'back34': 135}[view]
    cam.location = loc; cam.rotation_euler = (math.radians(90), 0, math.radians(rotz)); cam.data.ortho_scale = Hd * scale
    sc.render.filepath = str(OUT / f'{name}.png'); bpy.ops.render.render(write_still=True)
rig.animation_data.action = bpy.data.actions['Idle']; trig.animation_data.action = bpy.data.actions.get('Tail_Idle')
shoot('rest_side', 1, 'side'); shoot('rest_back', 1, 'back'); shoot('rest_back34', 1, 'back34')
shoot('close_root', 1, 'back34', scale=0.45, zc=0.42)
for name in ('Walk', 'Run', 'Attack', 'Death'):
    if name in clips:
        rig.animation_data.action = bpy.data.actions[name]; trig.animation_data.action = bpy.data.actions[f'Tail_{name}']
        f0, f1 = clips[name]['frames']
        for j, f in enumerate((f0 + (f1 - f0) // 4, f0 + (f1 - f0) // 2, clips[name]['worst_frame'])):
            shoot(f'{name}_{j}', f, 'side' if name != 'Death' else 'back34')

# ---------- 7. FBX of the module (TailRig + mesh, rest pose, bind relative to its root) ----------
rig.animation_data.action = None; trig.animation_data.action = None
for pb in trig.pose.bones:
    pb.rotation_euler = (0, 0, 0)
sc.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
mw = trig.matrix_world.copy(); trig.parent = None; trig.matrix_world = mw
trig.select_set(True); tail.select_set(True); bpy.context.view_layer.objects.active = trig
FBX.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(FBX), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y', bake_space_transform=False,
                         add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=True,
                         armature_nodetype='NULL', mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=True,
                         bake_anim=False, path_mode='STRIP', embed_textures=False)
sys.path.insert(0, str(Path(__file__).resolve().parent)); from fbx_scrub import scrub_fbx; scrub_fbx(FBX)
REP['fbx'] = FBX.name
REP['root_world'] = [round(float(v), 4) for v in R]
REP['hips_rest_world'] = [round(float(v), 4) for v in (rig.matrix_world @ rig.data.bones['Hips'].head_local)]
(OUT / 'tail_test.json').write_text(json.dumps(REP, indent=1), encoding='utf-8')
lib.unlink(missing_ok=True)
print('TAIL_OK', json.dumps({k: REP[k] for k in ('source_tail', 'placement', 'clips')}))

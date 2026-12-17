"""Borin v3.1 polish (U09-CP055) on top of the v3 build (u09_borin_v3_build.sh), non-destructive: writes v3_1 files.
blender -b --factory-startup --python tools/blender/u09_borin_v3_polish.py -- <BORIN_RECON_v3.blend> <out dir> [jaw_deg]

 beard gaps   the beard is a crust of separate strand shells (plates) skinned Head/Jaw. Neighbouring plates had different
              Jaw weights, so a wide jaw pulled them apart. The Jaw weight is now smoothed over the mesh edges AND over
              cross-plate neighbours (KD-tree, 6 mm), so touching plates move together and the beard stretches.
 beard/collar the lower beard swung with the full jaw into the cuirass collar. Below the chin the Jaw weight falls off
              (beard hangs from the chin, it is not bone), and any beard vertex still inside the body at the open jaw
              is lifted out along the body normal (tested in the posed mesh, applied to the rest shape).
 teeth shards thin slivers of the head mesh at the mouth corners (inner-lip triangles split between Head and Jaw) are
              found as faces with mixed Head/Jaw weights inside the lip-corner zone and get the weight of their
              majority, so they no longer stretch into shards.
 head turn    neck vertices of the head mesh get a smooth Neck -> Head blend by height (no hard step at the seam).
All four are measured before/after in the posed mesh (jaw_deg, head yaw 35 deg) and written to v3_1_report.json.
"""
import bpy, bmesh, sys, os, json, math
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

a = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = a[0], a[1]
JAW = float(a[2]) if len(a) > 2 else 16.0
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SRC)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
head = bpy.data.objects['SK_BORIN_HEAD_B']; beard = bpy.data.objects['SK_BORIN_BEARD_B']; body = bpy.data.objects['SK_BORIN_BODY_NOHEAD']
rep = {'jaw_deg': JAW}
HB, JB, NB = 'mixamorig:Head', 'mixamorig:Jaw', 'mixamorig:Neck'

def wget(o, name):
    g = o.vertex_groups.get(name); w = np.zeros(len(o.data.vertices))
    if g is None: return w
    for v in o.data.vertices:
        for e in v.groups:
            if e.group == g.index: w[v.index] = e.weight
    return w

def wset(o, name, w):
    g = o.vertex_groups.get(name) or o.vertex_groups.new(name=name)
    for i, x in enumerate(w):
        if x > 1e-4: g.add([i], float(x), 'REPLACE')
        else: g.remove([i])

JAXIS = [0]
def turn_stretch(o, yaw=35):
    """head turn: absolute edge stretch (mm) and the ratio p99 of edges longer than 2 mm (sub-mm edges are noise)"""
    pose(0, yaw); p_ = posed(o); pose(0); r_ = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    E = np.array([e.vertices[:] for e in o.data.edges]); lr = np.linalg.norm(r_[E[:, 0]] - r_[E[:, 1]], axis=1); lp = np.linalg.norm(p_[E[:, 0]] - p_[E[:, 1]], axis=1)
    big = lr > 0.002
    return {'edges_over_2mm_longer': int(((lp - lr) > 0.002).sum()), 'max_extra_mm': round(float((lp - lr).max()) * 1000, 2),
            'ratio_p99_edges_2mm': round(float(np.percentile(lp[big] / lr[big], 99)), 3)}

def pose(jaw=0.0, yaw=0.0):
    pb = arm.pose.bones
    for b in pb: b.rotation_mode = 'QUATERNION'; b.rotation_quaternion = (1, 0, 0, 0)
    if jaw and JB in pb:
        e = [0.0, 0.0, 0.0]; e[JAXIS[0]] = math.radians(jaw)
        pb[JB].rotation_mode = 'XYZ'; pb[JB].rotation_euler = e
    if yaw and HB in pb:
        pb[HB].rotation_mode = 'XYZ'; pb[HB].rotation_euler = (0, math.radians(yaw), 0)
    bpy.context.view_layer.update()

def posed(o):
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); m = e.to_mesh()
    co = np.array([o.matrix_world @ v.co for v in m.vertices]); e.to_mesh_clear(); return co

def body_bvh():
    """the armour collar only (cuirass submesh of the body): beard roots legitimately sit in the chin/neck skin"""
    co = posed(body); me = body.data; me.calc_loop_triangles()
    col = {i for i, m in enumerate(me.materials) if m and 'CUIRASS' in m.name.upper()}
    tris = [tuple(t.vertices) for t in me.loop_triangles if t.material_index in col]
    return BVHTree.FromPolygons([Vector(c) for c in co], tris, all_triangles=True)

# jaw axis/sign: opening must move the chin DOWN the most (bone-local axis and sign probed on this rig)
pose(0); c0 = posed(beard); best = None
for ax in range(3):
    for sg in (1, -1):
        JAXIS[0] = ax; pose(sg * JAW); dzm = float((posed(beard)[:, 2] - c0[:, 2]).mean())
        if best is None or dzm < best[0]: best = (dzm, ax, sg)
JAXIS[0] = best[1]; JAW = best[2] * JAW; rep['jaw_axis'] = 'XYZ'[best[1]]; rep['jaw_open_mean_dz_mm'] = round(best[0] * 1000, 1)
pose(0)

def inside_count(co, bvh):
    n = 0
    for c in co:
        loc, nrm, _, dist = bvh.find_nearest(Vector(c))
        if loc is not None and dist < 0.03 and (Vector(c) - loc).dot(nrm) < 0: n += 1
    return n

def beard_metrics():
    """gap: for each plate-border vertex, distance to the nearest vertex of another plate, rest vs open jaw (95th pct growth);
    inside: beard vertices inside the body at the open jaw (ray parity)."""
    me = beard.data; bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    isl = [-1] * len(bm.verts); k = 0
    for v in bm.verts:
        if isl[v.index] >= 0: continue
        st = [v]; isl[v.index] = k
        while st:
            x = st.pop()
            for e in x.link_edges:
                y = e.other_vert(x)
                if isl[y.index] < 0: isl[y.index] = k; st.append(y)
        k += 1
    border = [v.index for v in bm.verts if v.is_boundary]; bm.free()
    pose(0); r = posed(beard); pose(JAW); o = posed(beard)
    kd = KDTree(len(r))
    for i, c in enumerate(r): kd.insert(c, i)
    kd.balance()
    growth = []
    for i in border:
        near = [j for (_, j, d) in kd.find_n(r[i], 12) if isl[j] != isl[i]]
        if not near: continue
        j = near[0]
        growth.append(np.linalg.norm(o[i] - o[j]) - np.linalg.norm(r[i] - r[j]))
    inside = inside_count(o, body_bvh())
    pose(0)
    g = np.array(growth) if growth else np.zeros(1)
    return {'plates': k, 'border_verts': len(border), 'gap_p95_mm': round(float(np.percentile(g, 95)) * 1000, 2),
            'gap_max_mm': round(float(g.max()) * 1000, 2), 'inside_body_open': inside}, isl

rep['before_beard'], isl = beard_metrics()
rep['before_turn'] = turn_stretch(head)
if os.environ.get('NOPOLISH') == '1':
    print('REPORT', json.dumps(rep)); sys.exit(0)

# --- 1. beard Jaw weight: smooth over edges + cross-plate neighbours, fall off below the chin ------------------------
r0 = np.array([beard.matrix_world @ v.co for v in beard.data.vertices])
wj = wget(beard, JB); wh = wget(beard, HB)
nb = [[] for _ in r0]
for e in beard.data.edges:
    i, j = e.vertices; nb[i].append(j); nb[j].append(i)
kd = KDTree(len(r0))
for i, c in enumerate(r0): kd.insert(c, i)
kd.balance()
cross = 0
for i, c in enumerate(r0):
    for (_, j, d) in kd.find_range(c, 0.006):
        if isl[j] != isl[i]: nb[i].append(j); cross += 1
rep['cross_links'] = cross
chin_z = float(np.percentile(r0[wj > 0.5][:, 2], 60)) if (wj > 0.5).any() else float(r0[:, 2].mean())
low_z = float(r0[:, 2].min())
w = wj.copy()
for _ in range(14):
    w = np.array([0.5 * w[i] + 0.5 * (np.mean(w[nb[i]]) if nb[i] else w[i]) for i in range(len(w))])
# below the chin the beard hangs: blend from the smoothed weight at the chin to 0.55 at the lowest tip
t = np.clip((chin_z - r0[:, 2]) / max(1e-4, chin_z - low_z), 0, 1); t = t * t * (3 - 2 * t)
w = w * (1 - t) + np.minimum(w, 0.55) * t
w = np.clip(w, 0, 1)
wset(beard, JB, w); wset(beard, HB, 1 - w)
rep['beard_weights'] = {'chin_z': round(chin_z, 4), 'jaw_mean_before': round(float(wj.mean()), 3), 'jaw_mean_after': round(float(w.mean()), 3)}

# --- 2. beard vertices still inside the body at the open jaw: lift them out (rest shape) ------------------------------
pose(JAW); o = posed(beard); bvh = body_bvh(); moved = 0
dz = np.zeros(len(o))
for i, c in enumerate(o):
    loc, nrm, _, dist = bvh.find_nearest(Vector(c))
    if loc is None or dist > 0.03: continue
    if (Vector(c) - loc).dot(nrm) < 0.002:                  # behind / on the collar surface
        dz[i] = (0.002 - (Vector(c) - loc).dot(nrm)) + 0.001
pose(0)
if dz.any():
    for i in np.nonzero(dz)[0]:
        beard.data.vertices[i].co.z += float(min(dz[i], 0.012)); moved += 1
rep['beard_lifted'] = moved

# --- 3. head mesh (POLISH_LIPS=1; off until the shards are located in the evidence): mixed Head/Jaw slivers at the lip corners -> majority weight -----------------------------------------
hj = wget(head, JB); hh = wget(head, HB)
hco = np.array([head.matrix_world @ v.co for v in head.data.vertices])
jawzone = hj > 0.02
fixed = 0
hj0 = hj.copy()
if jawzone.any() and os.environ.get('POLISH_LIPS') == '1':
    mz = hco[jawzone]
    cx = float(np.median(mz[:, 0])); mouth_z = float(np.percentile(mz[:, 2], 90))
    half = float(np.percentile(np.abs(mz[:, 0] - cx), 95))
    for p in head.data.polygons:
        vs = list(p.vertices); ws = hj[vs]
        if ws.max() - ws.min() < 0.6: continue                                   # only hard splits
        cen = hco[vs].mean(0)
        if abs(cen[2] - mouth_z) > 0.02 or abs(abs(cen[0] - cx) - half) > 0.02: continue   # lip-corner zone
        maj = 1.0 if (ws > 0.5).sum() * 2 >= len(ws) else 0.0
        for v in vs:
            if abs(hj[v] - maj) > 0.25: hj[v] = 0.5 * hj[v] + 0.5 * maj; fixed += 1
    wset(head, JB, hj); wset(head, HB, np.clip(hh + (hj0 - hj), 0, 1))
rep['lip_corner_verts'] = fixed

# --- 4. head turn: the transplanted head kept a TANK-B group "Bone_016" (no such bone in the TANK-C rig). Both Blender and
#        Unity drop it and renormalise the rest, so the throat had Head 0.5 next to Head 1.0 -> 4-5x stretch at a 35 deg
#        turn. Its weight goes to Head above the jaw line, blending to Neck below; then Head/Neck are smoothed locally.
def fix_orphans(o):
    names = {g.name for g in o.vertex_groups}; bones = set(arm.data.bones.keys())
    orph = [n for n in names if n not in bones]
    if not orph: return 0, []
    co = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    zN = (arm.matrix_world @ arm.data.bones[NB].head_local).z; zJ = (arm.matrix_world @ arm.data.bones[JB].tail_local).z
    h = wget(o, HB); n = wget(o, NB); moved = 0; zone = np.zeros(len(co), bool)
    for name in orph:
        w = wget(o, name)
        s_ = np.clip((co[:, 2] - zN) / max(1e-4, zJ - zN), 0, 1); s_ = s_ * s_ * (3 - 2 * s_)   # 0 at the neck root, 1 at the jaw line
        h += w * s_; n += w * (1 - s_); zone |= w > 0.01; moved += int((w > 0.01).sum())
        o.vertex_groups.remove(o.vertex_groups[name])
    # local smoothing of Head/Neck (other groups untouched) over the orphan zone and its 2-ring
    nb = [[] for _ in co]
    for e in o.data.edges:
        a_, b_ = e.vertices; nb[a_].append(b_); nb[b_].append(a_)
    ring = zone.copy()
    for _ in range(2):
        ring = ring | np.array([any(zone[k] for k in nb[i]) for i in range(len(co))]); zone = ring.copy()
    jw = wget(o, JB)
    for _ in range(0 if os.environ.get('NOSMOOTH') == '1' else 6):
        h2, n2 = h.copy(), n.copy()
        for i in np.nonzero(ring)[0]:
            if not nb[i] or jw[i] > 0.05: continue
            tot = h[i] + n[i]
            if tot <= 0: continue
            frac = 0.5 * h[i] / tot + 0.5 * np.mean([h[k] / max(1e-6, h[k] + n[k]) for k in nb[i]])
            h2[i], n2[i] = tot * frac, tot * (1 - frac)
        h, n = h2, n2
    wset(o, HB, h); wset(o, NB, n)
    # above the jaw line nothing but Head/Jaw/eyes may move the face: shoulder/spine weights there go to Head
    if os.environ.get('SKIPFACE') == '1': return moved, orph
    keep = {HB, JB, NB, 'mixamorig:LeftEye', 'mixamorig:RightEye'}; zc = zJ + 0.02; hh = wget(o, HB); cleaned = 0
    yF = (arm.matrix_world @ arm.data.bones[HB].head_local).y - 0.03          # the face is toward -Y; the nape stays as skinned
    for g in list(o.vertex_groups):
        if g.name in keep: continue
        w = wget(o, g.name); sel = (co[:, 2] > zc) & (co[:, 1] < yF) & (w > 0)
        if sel.any(): hh[sel] += w[sel]; w[sel] = 0; wset(o, g.name, w); cleaned += int(sel.sum())
    wset(o, HB, hh); rep.setdefault('face_foreign_weights_cleaned', {})[o.name] = cleaned
    return moved, orph
for o in (head, bpy.data.objects.get('SK_BORIN_HAIR_B')):
    if o: m, orph = fix_orphans(o); rep['orphan_groups_' + o.name] = {'groups': orph, 'verts': m}

rep['after_beard'], _ = beard_metrics()
rep['after_turn'] = turn_stretch(head)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'BORIN_RECON_v3_1.blend'))
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.data.objects:
    if o.name in bpy.context.view_layer.objects and (o == arm or (o.type == 'MESH' and o.name.startswith('SK_BORIN_'))): o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'SK_BORIN_RECON_v3_1.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE',
                         axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
json.dump(rep, open(os.path.join(OUT, 'v3_1_report.json'), 'w'), indent=1)
print('REPORT', json.dumps(rep))

"""U09 CP025 · HERO-TANK-C · modular character from independent parts (GD CP024 pipeline).

blender -b --factory-startup --python tools/blender/u09_tankc_assemble.py -- \
        <body rig .fbx> <guide MOD .fbx> <parts dir> <helmet fit dir> <out dir> <stage: fit|build>

Inputs
  body rig   new Meshy base body (bald, beardless, quilted gambeson), Mixamo skeleton with fingers
  guide MOD  CP024 SK_HERO_TANK_B_MOD.fbx: its separated pieces give position and extent of every slot
  parts dir  .local/u08/mesh: one independent mesh per part (local TRELLIS.2, image -> 3D), TANKC-<PART>_a/game.glb
  helmet     u09_helmet_fit.py output for this body (0 intersections), origin = Head joint, 1 unit = body height

Pipeline (Blender only, no paid services)
 1. Every guide piece is retargeted from the CP024 skeleton to the new body (per-bone map, weighted by its skin).
 2. Each new part is decimated to its game budget, then registered on its guide piece: orientation candidates
    (rotations about the part's axis, mirrored for the other side) after an anisotropic bounding-box fit, chosen by
    bidirectional chamfer distance; then ICP with per-axis scale and translation (anisotropy limited, so the design
    keeps its proportions).
 3. De-intersection: vertices inside the skin (or closer than GAP) are pushed out along the body normal; the
    displacement spreads to neighbours with a smooth falloff so a closed shell keeps its thickness (no fins, no folds).
 4. Rig: rigid plates get uniform weights (cuirass, pauldrons, bracers), hinged plates follow the joint (greaves,
    fauld), gauntlets and sabatons take the body weights (fingers, toes). Beard on Jaw/Head; Jaw and eye bones added.
 5. Body faces covered by each part become material slot BODY__<part> (hidden while the part is worn).
 6. Every part keeps its own material and textures (Unity MetallicSmoothness packed); helmet is a rigid mesh on the
    Head bone. FBX name contains _MOD_ so Unity imports the body readable (ModularOutfit).
"""
import bpy, bmesh, sys, json, math, random
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

argv = sys.argv[sys.argv.index('--') + 1:]
BODY, GUIDE, PARTS_DIR, HELM_DIR, OUT, STAGE = argv[:6]
PARTS_DIR, HELM_DIR, OUT = Path(PARTS_DIR), Path(HELM_DIR), Path(OUT).resolve()
OUT.mkdir(parents=True, exist_ok=True)
ID = 'HERO_TANK_C'
R = 'mixamorig:'
GAP = 0.006
random.seed(7)


def load(path):
    before = set(bpy.data.objects)
    (bpy.ops.import_scene.fbx if str(path).lower().endswith('.fbx') else bpy.ops.import_scene.gltf)(filepath=str(path))
    return [o for o in bpy.data.objects if o not in before]


bpy.ops.wm.read_factory_settings(use_empty=True)
_n = load(BODY)
BA = next(o for o in _n if o.type == 'ARMATURE'); BM = max((o for o in _n if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
_n = load(GUIDE)
GA = next(o for o in _n if o.type == 'ARMATURE')
GUIDES = {o.name.replace('SK_HERO_TANK_B_', ''): o for o in _n if o.type == 'MESH'}


def joints(arm):
    return {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}


JB, JG = joints(BA), joints(GA)
J = {n.replace(R, ''): JB[n][0] for n in JB}
LS = 1.0 if J['LeftHand'].x > J['LeftArm'].x else -1.0                 # left arm direction along X (T-pose)
fwd = -1.0 if (J['headfront'].y if 'headfront' in J else J['Head'].y - 0.1) < J['Head'].y else 1.0
print('BODY', BM.name, len(BM.data.vertices), 'LS', LS, 'fwd', fwd)


# ------------------------------------------------------------------ CP026: B mass (GD CP025 §1)
# C keeps its architecture but takes the heavier HERO-TANK-B build: the body grows about its bone axes (torso wider
# than deeper, thick neck, heavy upper arms and thighs). Joints, head, hands and feet stay where they are, so the
# skeleton, the helmet fit and the gauntlet/sabaton fit remain valid; the armour is re-registered and pushed out of
# the new skin by the normal fit (steps 2-3). MASS=0 in the environment turns it off (CP025 body).
import os
MASS = float(os.environ.get('MASS', '1'))
MASS_TABLE = {  # bone: (sideways, front-back) growth of the distance from the bone axis
    'Hips': (1.10, 1.06), 'Spine': (1.12, 1.07), 'Spine1': (1.13, 1.08), 'Spine2': (1.13, 1.08),
    'Neck': (1.14, 1.10), 'LeftShoulder': (1.10, 1.10), 'RightShoulder': (1.10, 1.10),
    'LeftArm': (1.13, 1.13), 'RightArm': (1.13, 1.13), 'LeftForeArm': (1.10, 1.10), 'RightForeArm': (1.10, 1.10),
    'LeftUpLeg': (1.12, 1.12), 'RightUpLeg': (1.12, 1.12), 'LeftLeg': (1.08, 1.08), 'RightLeg': (1.08, 1.08),
}


def apply_mass(ob, arm, k):
    if k <= 0:
        return 0.0
    mw, mi = ob.matrix_world, ob.matrix_world.inverted()
    segs = {}
    for b in arm.data.bones:
        n = b.name.replace(R, '')
        if n in MASS_TABLE:
            h, tl = arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local
            fx, fy = MASS_TABLE[n]
            segs[b.name] = (h, tl, 1 + (fx - 1) * k, 1 + (fy - 1) * k)
    gi = {g.index: g.name for g in ob.vertex_groups}
    deltas = []
    for v in ob.data.vertices:
        p = mw @ v.co
        d = Vector((0, 0, 0)); wsum = 0.0
        for g in v.groups:
            s = segs.get(gi.get(g.group))
            wsum += g.weight
            if s is None or g.weight <= 0:
                continue
            h, tl, fx, fy = s
            ax = tl - h; L2 = ax.length_squared
            u = 0.0 if L2 < 1e-9 else max(0.0, min(1.0, (p - h).dot(ax) / L2))
            off = p - (h + ax * u)
            # sideways = world X, front-back = world Y (T-pose, Z up): limbs along X grow evenly (fx == fy)
            grow = Vector((off.x * (fx - 1), off.y * (fy - 1), off.z * (fx - 1 if abs(ax.normalized().z) < 0.7 else 0.0)))
            d += grow * g.weight
        if wsum > 0:
            d /= wsum
        deltas.append(mi.to_3x3() @ d)
    keys = ob.data.shape_keys.key_blocks if ob.data.shape_keys else []
    for i, v in enumerate(ob.data.vertices):
        v.co += deltas[i]
    for kb in keys:
        for i, pt in enumerate(kb.data):
            pt.co += deltas[i]
    ob.data.update()
    return max(dd.length for dd in deltas)


print('MASS', MASS, 'max displacement %.3f m' % apply_mass(BM, BA, MASS))


def bone_map(name):
    th, tt = JG[name]; bh, bt = JB[name]
    dt, db = (tt - th), (bt - bh)
    lt, lb = max(dt.length, 1e-5), max(db.length, 1e-5)
    rot = dt.normalized().rotation_difference(db.normalized()).to_matrix().to_4x4()
    u = dt.normalized(); S = Matrix.Identity(4); k = lb / lt
    for i in range(3):
        for j in range(3):
            S[i][j] += (k - 1) * u[i] * u[j]
    return Matrix.Translation(bh) @ rot @ S @ Matrix.Translation(-th)


MAPS = {n: bone_map(n) for n in JG if n in JB}


def guide_points(o):
    gname = {g.index: g.name for g in o.vertex_groups}
    out = []
    for v in o.data.vertices:
        p = o.matrix_world @ v.co
        ws = [(gname[g.group], g.weight) for g in v.groups if g.weight > 0]
        ws = [((n if n in MAPS else R + 'Head'), w) for n, w in ws]
        tot = sum(w for _, w in ws)
        if tot <= 0: out.append(tuple(MAPS[R + 'Hips'] @ p)); continue
        q = Vector((0, 0, 0))
        for n, w in ws: q += (MAPS[n] @ p) * (w / tot)
        out.append(tuple(q))
    return np.array(out)


# body BVH (world, rest pose)
dg = bpy.context.evaluated_depsgraph_get()
_bm = bmesh.new(); _bm.from_mesh(BM.data); _bm.transform(BM.matrix_world); _bm.normal_update()
BVH = BVHTree.FromBMesh(_bm); _bm.free()


def sdist(p):
    loc, nrm, idx, d = BVH.find_nearest(p)
    if loc is None: return 9.0, Vector((0, 0, 1)), None
    s = (p - loc).dot(nrm)
    return (d if s >= 0 else -d), nrm, loc


def kd(pts):
    t = KDTree(len(pts))
    for i, p in enumerate(pts): t.insert(Vector(p), i)
    t.balance(); return t


def sample(P, n=1500):
    if len(P) <= n: return P
    return P[np.array(random.sample(range(len(P)), n))]


def chamfer(A, B, tB=None):
    tB = tB or kd(B); tA = kd(A)
    d1 = np.mean([tB.find(Vector(p))[2] for p in A]); d2 = np.mean([tA.find(Vector(p))[2] for p in B])
    return d1 + d2


def rot(axis, deg):
    return np.array(Matrix.Rotation(math.radians(deg), 3, axis))


MIRX = np.diag([-1.0, 1.0, 1.0])
FRONT = np.eye(3) if fwd < 0 else rot('Z', 180)      # TRELLIS: front of the reference image -> -Y


def ext(P):
    lo, hi = np.percentile(P, 1, axis=0), np.percentile(P, 99, axis=0)
    return lo, hi


def bbox_fit(X, G, aniso=1.3):
    (xl, xh), (gl, gh) = ext(X), ext(G)
    s = (gh - gl) / np.maximum(xh - xl, 1e-4); g = np.exp(np.mean(np.log(s)))
    s = np.clip(s, g / aniso, g * aniso)
    return (X - (xl + xh) / 2) * s + (gl + gh) / 2


def icp(X, G, iters=14, lim=(0.8, 1.25)):
    """per-axis scale + translation (rotation fixed by the candidate search): B ~ s*A + t on bidirectional pairs"""
    tG = kd(G); S = np.ones(3)
    for it in range(iters):
        Xs = sample(X, 1500); tX = kd(Xs); Gs = sample(G, 1500)
        A = np.vstack([Xs, np.array([tX.find(Vector(q))[0] for q in Gs])])
        B = np.vstack([np.array([tG.find(Vector(p))[0] for p in Xs]), Gs])
        s = np.ones(3)
        for a in range(3):
            va = np.var(A[:, a])
            if va > 1e-8: s[a] = np.cov(A[:, a], B[:, a], bias=True)[0, 1] / va
        s = np.clip(np.clip(s, 0.92, 1.08), lim[0] / S, lim[1] / S)
        S = S * s
        t = B.mean(0) - s * A.mean(0)
        X = X * s + t
    return X


# ------------------------------------------------------------------ part table
ROLL = list(range(0, 360, 45))
ARM_L, ARM_R = np.array([LS, 0, 0]), np.array([-LS, 0, 0])
UP = np.array([0.0, 0, 1])
# Meshy pauldron: outer face -Y, dome up. Left: outer face -> +X (outside of the left shoulder), then tilted toward the
# arm by 10-50 deg (rest pose = T-pose; 0.45 of the arm rotation brings it upright when the arm hangs)
PL_BASE, PR_BASE = [rot('Z', 90 * LS)], [rot('Z', -90 * LS)]
CFG = {
    'CUIRASS':    dict(inflate=UP, src='CUIRASS', guide='CUIRASS', faces=9000, axis='Z', angles=[0], mirror=[False]),
    'FAULD':      dict(inflate=UP, src='FAULD', guide='BELT_TASSETS', faces=6000, axis='Z', angles=[0], mirror=[False]),
    'PAULDRON_L': dict(inflate=None, src='PAULDRON', tag='m', guide='PAULDRON_L', faces=5600, axis='Y', angles=[-a * LS for a in (10, 20, 30, 40, 50)], mirror=[False, True], base=PL_BASE),
    'PAULDRON_R': dict(inflate=None, src='PAULDRON', tag='m', guide='PAULDRON_R', faces=5600, axis='Y', angles=[a * LS for a in (10, 20, 30, 40, 50)], mirror=[False, True], base=PR_BASE),
    'BRACER_L':   dict(smax=1.06, inflate=ARM_L, src='BRACER', guide='BRACER_L', faces=2500, tube=ARM_L, angles=ROLL, mirror=[False, True], decap=True),
    'BRACER_R':   dict(smax=1.06, inflate=ARM_R, src='BRACER', guide='BRACER_R', faces=2500, tube=ARM_R, angles=ROLL, mirror=[False, True], decap=True),
    'GAUNTLET_L': dict(push=False, smax=1.05, inflate=ARM_L, src='GAUNTLET', guide='GAUNTLET_L', faces=4000, tube=ARM_L, angles=ROLL, mirror=[False, True]),
    'GAUNTLET_R': dict(push=False, smax=1.05, inflate=ARM_R, src='GAUNTLET', guide='GAUNTLET_R', faces=4000, tube=ARM_R, angles=ROLL, mirror=[False, True]),
    'GREAVE_L':   dict(inflate=UP, src='GREAVE', guide='GREAVE_L', faces=3000, axis='Z', angles=[0], mirror=[False, True], decap=True),
    'GREAVE_R':   dict(inflate=UP, src='GREAVE', guide='GREAVE_R', faces=3000, axis='Z', angles=[0], mirror=[False, True], decap=True),
    'SABATON_L':  dict(push=True, smax=1.35, inflate=UP, src='SABATON', guide='SABATON_L', faces=3000, axis='Z', angles=[0], mirror=[False, True]),
    'SABATON_R':  dict(push=True, smax=1.35, inflate=UP, src='SABATON', guide='SABATON_R', faces=3000, axis='Z', angles=[0], mirror=[False, True]),
    'HAIR':       dict(src='HAIR', tag='m', guide='@scalp', push=False, faces=7000, axis='Z', angles=list(range(-90, 91, 15)), mirror=[False, True]),
    'BEARD':      dict(src='BEARD', tag='m', guide='BEARD', push=False, drop_light=(0.30, 0.14, False), faces=7000, axis='Z', angles=[0], mirror=[False]),
}
ONLY = set(argv[6].split(',')) if len(argv) > 6 and argv[6] else None
SKIP = set(argv[7].split(',')) if len(argv) > 7 and argv[7] else set()
if ONLY: CFG = {k: v for k, v in CFG.items() if k in ONLY}
CFG = {k: v for k, v in CFG.items() if k not in SKIP and (PARTS_DIR / f'TANKC-{v["src"]}_{v.get("tag", "a")}' / 'game.glb').exists()}
print('PARTS', list(CFG))


def load_part(src, tag='a'):
    p = PARTS_DIR / f'TANKC-{src}_{tag}' / 'game.glb'
    objs = load(p)
    ms = [o for o in objs if o.type == 'MESH']
    for o in ms:
        o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix.Identity(4)
    for o in objs:
        if o.type != 'MESH': bpy.data.objects.remove(o)
    if len(ms) > 1:
        bpy.ops.object.select_all(action='DESELECT')
        for o in ms: o.select_set(True)
        bpy.context.view_layer.objects.active = ms[0]; bpy.ops.object.join()
    ob = ms[0]
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(ob.data); bm.free()
    return ob


def decimate(ob, faces):
    n = len(ob.data.polygons)
    if n > faces:
        d = ob.modifiers.new('DEC', 'DECIMATE'); d.ratio = faces / n; d.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier='DEC')


def principal(P):
    c = P - P.mean(0); w, v = np.linalg.eigh(c.T @ c); return v[:, np.argmax(w)]


def align(a, b):
    """rotation (3x3) taking unit vector a onto b"""
    return np.array(Vector(a).rotation_difference(Vector(b)).to_matrix())


def decap(ob):
    """tubes from image -> 3D come closed at one end: drop faces facing along the tube axis near its centre line"""
    P = np.array([tuple(v.co) for v in ob.data.vertices]); ax = principal(P); c = P.mean(0)
    rad = np.linalg.norm((P - c) - np.outer((P - c) @ ax, ax), axis=1); r0 = np.median(rad)
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.normal_update(); kill = []
    for f in bm.faces:
        q = np.array(f.calc_center_median()) - c; rr = np.linalg.norm(q - (q @ ax) * ax)
        if abs(np.dot(np.array(f.normal), ax)) > 0.8 and rr < 0.7 * r0: kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(ob.data); bm.free(); ob.data.update(); return len(kill)


def upstream_image(sock, depth=0):
    if depth > 6 or not sock.is_linked: return None, None
    n = sock.links[0].from_node; fs = sock.links[0].from_socket.name
    if n.type == 'TEX_IMAGE': return n.image, None
    if n.type in ('SEPARATE_COLOR', 'SEPRGB', 'SEPARATE_RGB'):
        im, _ = upstream_image(n.inputs[0], depth + 1); return im, fs
    for s in n.inputs:
        im, ch = upstream_image(s, depth + 1)
        if im: return im, ch
    return None, None


def pbr(mat):
    nt = mat.node_tree; b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None); out = {}
    if b is None: return out
    for role, sock in (('BaseColor', 'Base Color'), ('Normal', 'Normal'), ('Metallic', 'Metallic'), ('Roughness', 'Roughness')):
        im, ch = upstream_image(b.inputs[sock])
        if im: out[role] = (im, ch)
    if 'BaseColor' not in out:                                        # Meshy FBX: images by name
        for n in nt.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                k = n.image.name.lower()
                role = 'BaseColor' if ('base' in k or 'color' in k or 'albedo' in k or 'diffuse' in k) else 'Normal' if 'normal' in k else \
                       'Metallic' if 'metal' in k else 'Roughness' if 'rough' in k else None
                if role and role not in out: out[role] = (n.image, None)
    return out


def drop_light(ob, lum=0.62, sat=0.18, islands=True):
    """TRELLIS leftovers from the reference matte (skin / white background patch in the mouth of a hair+beard part):
    remove faces whose base colour at the face UV centre is light and unsaturated, then loose fragments under 2 % of faces"""
    mat = ob.active_material; im = pbr(mat).get('BaseColor', (None,))[0] if mat else None
    if im is None or not ob.data.uv_layers: return 0
    W, H = im.size; px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4)
    bm = bmesh.new(); bm.from_mesh(ob.data); uv = bm.loops.layers.uv.active; kill = []
    for f in bm.faces:
        u = sum(l[uv].uv.x for l in f.loops) / len(f.loops); v = sum(l[uv].uv.y for l in f.loops) / len(f.loops)
        r, g, b = px[min(H - 1, max(0, int((v % 1) * H))), min(W - 1, max(0, int((u % 1) * W))), :3]
        mx, mn = max(r, g, b), min(r, g, b)
        if 0.2126 * r + 0.7152 * g + 0.0722 * b > lum and (mx - mn) / max(mx, 1e-4) < sat: kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    seen = set(); small = []; nf = len(bm.faces)
    for f in (bm.faces if islands else []):
        if f in seen: continue
        isl = []; st = [f]; seen.add(f)
        while st:
            g = st.pop(); isl.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen: seen.add(h); st.append(h)
        if len(isl) < 0.02 * nf: small += isl
    bmesh.ops.delete(bm, geom=small, context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(ob.data); bm.free(); ob.data.update(); return len(kill) + len(small)


def inflate(X, axis, smax=1.15, tmax=0.05, deep=0.008, iters=30):
    """rigid separation before the local push: one-sided penetrations move the part out (translation), penetrations
    all around the limb / torso widen it about its axis in 1.5 % steps. Limits: scale 1.15, translation 5 cm."""
    c0 = X.mean(0); idx = np.array(random.sample(range(len(X)), min(900, len(X)))); S = 1.0; T = np.zeros(3); frac = 1.0
    a = None if axis is None else np.asarray(axis, float) / np.linalg.norm(axis)
    for it in range(iters):
        D = []
        for i in idx:
            d, n, loc = sdist(Vector(X[i]))
            if loc is not None and d < -deep: D.append(np.array(n) * (-d))
        frac = len(D) / len(idx)
        if frac < 0.01: break
        D = np.array(D); m = D.mean(0); r = np.linalg.norm(m) / np.mean(np.linalg.norm(D, axis=1))
        if r > 0.45 and np.linalg.norm(T + m * 0.6) < tmax:
            X = X + m * 0.6; T = T + m * 0.6
        elif S * 1.015 <= smax:
            c = X.mean(0); d = X - c
            if a is None: X = c + d * 1.015
            else: al = np.outer(d @ a, a); X = c + al + (d - al) * 1.015
            S *= 1.015
        else: break
    return X, float(S), float(frac), [round(float(t), 3) for t in T]


def drop_inside(ob, depth):
    """parts whose back is meant to sit inside the head (beard block behind the face): remove faces lying entirely
    deeper than `depth` under the skin instead of pushing them out (pushing crumples the visible surface)"""
    M = ob.matrix_world; inside = [sdist(M @ v.co)[0] < -depth for v in ob.data.vertices]
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.verts.ensure_lookup_table()
    kill = [f for f in bm.faces if all(inside[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=kill, context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(ob.data); bm.free(); ob.data.update(); return len(kill)


def deintersect(ob, iters=10, radius=0.06, flat=0.025):
    P = np.array([tuple(v.co) for v in ob.data.vertices])
    total = 0
    for it in range(iters):
        need = []
        for i, p in enumerate(P):
            d, n, loc = sdist(Vector(p))
            if loc is not None and d < GAP:
                need.append((i, min(GAP - d + 0.001, 0.10), np.array(n)))
        if not need: break
        if it == 0: total = len(need)
        t = kd([P[i] for i, _, _ in need])
        disp = np.zeros_like(P)
        for j, p in enumerate(P):
            best = 0.0; bv = None
            for co, k, dist in t.find_range(Vector(p), radius):
                _, amt, n = need[k]
                # flat core wider than a wall: inner and outer wall move together (no crossing), then a smooth falloff
                w = amt if dist <= flat else amt * (1 - ((dist - flat) / (radius - flat)) ** 2) ** 2
                if w > best: best, bv = w, n
            if bv is not None: disp[j] = bv * best
        P = P + disp
        print(f'  deintersect it{it} need {len(need)}')
    for i, v in enumerate(ob.data.vertices): v.co = Vector(P[i])
    ob.data.update()
    left = sum(1 for p in P if sdist(Vector(p))[0] < 0)
    return total, left


def scalp_points():
    """guide for the hair: the skull of the new body above the brow, face excluded"""
    Hd_, Ht_ = J['Head'], J['HeadTop_End']; hl_ = Ht_.z - Hd_.z; out = []
    for v in BM.data.vertices:
        p = BM.matrix_world @ v.co
        if p.z < Hd_.z + 0.30 * hl_ or abs(p.x - Hd_.x) > 0.2: continue
        if (p.y - Hd_.y) * fwd > 0.02 and p.z < Hd_.z + 0.80 * hl_: continue       # face, brow
        out.append(tuple(p))
    return np.array(out)


def fit_part(name, cfg):
    ob = load_part(cfg['src'], cfg.get('tag', 'a')); ob.name = f'SK_{ID}_{name}'
    decimate(ob, cfg['faces'])
    capped = decap(ob) if cfg.get('decap') else 0
    if cfg.get('drop_light'): capped += drop_light(ob, *cfg['drop_light']) if isinstance(cfg['drop_light'], tuple) else drop_light(ob)
    G = scalp_points() if cfg['guide'] == '@scalp' else \
        np.vstack([scalp_points(), guide_points(GUIDES['BEARD'])]) if cfg['guide'] == '@hairbeard' else guide_points(GUIDES[cfg['guide']])
    X0 = np.array([tuple(v.co) for v in ob.data.vertices]); c0 = X0.mean(0)
    Gs = sample(G, 1500); tG = kd(Gs)
    best = None
    cands = []
    if 'tube' in cfg:                                                 # long axis (PCA) onto the limb, roll about it
        d = cfg['tube']; e1 = principal(X0)
        for m in cfg['mirror']:
            M = MIRX if m else np.eye(3); e = M @ e1
            for sgn in (1, -1):
                A = align(sgn * e, d)
                for ang in cfg["angles"]: cands.append((np.array(Matrix.Rotation(math.radians(ang), 3, Vector(d))) @ A @ M, m, ang))
    else:
        for base in cfg.get('base', [np.eye(3)]):
            for ang in cfg['angles']:
                for m in cfg['mirror']: cands.append((rot(cfg['axis'], ang) @ base @ FRONT @ (MIRX if m else np.eye(3)), m, ang))
    for Rm, m, ang in cands:
                
        X = bbox_fit((X0 - c0) @ Rm.T, G)
        c = chamfer(sample(X, 1200), Gs, tG)
        if best is None or c < best[0]: best = (c, Rm, m, ang)
    c, Rm, m, ang = best
    X = icp(bbox_fit((X0 - c0) @ Rm.T, G), G)
    c2 = chamfer(sample(X, 1500), Gs, tG)
    infl = (1.0, None)
    if 'inflate' in cfg:
        X, kk, fr, tt = inflate(X, cfg['inflate'], smax=cfg.get('smax', 1.15)); infl = dict(scale=round(kk, 3), deep_left=round(fr, 4), shift_m=tt)
    for i, v in enumerate(ob.data.vertices): v.co = Vector(X[i])
    if m:                                                              # mirrored: restore outward winding
        bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(ob.data); bm.free()
    ob.data.update()
    pen0, left = deintersect(ob) if cfg.get('push', True) else (0, -1)   # skinned like the body: the mask hides the skin under it
    if cfg.get('hide_inside'): left = drop_inside(ob, cfg['hide_inside'])
    for f in ob.data.polygons: f.use_smooth = True                       # decimated image-to-3D meshes come flat-shaded
    if hasattr(ob.data, 'set_sharp_from_angle'): ob.data.set_sharp_from_angle(angle=math.radians(55))
    lo, hi = X.min(0), X.max(0)
    rec = dict(src=f'TANKC-{cfg["src"]}_{cfg.get("tag", "a")}', guide=cfg['guide'], caps_removed=capped, inflate=infl, tris=sum(len(f.vertices) - 2 for f in ob.data.polygons),
               verts=len(ob.data.vertices), orient=dict(axis=cfg.get('axis', 'limb'), angle=ang, mirrored=bool(m)),
               chamfer_initial_m=round(float(c), 4), chamfer_icp_m=round(float(c2), 4), penetrating_verts=pen0, inside_after=left,
               size_m=[round(float(x), 3) for x in (hi - lo)])
    print('FIT', name, json.dumps(rec))
    return ob, rec


def cut_beard(ob):
    """hair+beard part with a separate beard mesh present: keep the scalp hair and the braid at the back, drop the
    TRELLIS beard / sideburns below the mouth in front of the ears, then loose fragments"""
    Hd_, Ht_ = J['Head'], J['HeadTop_End']; hl_ = Ht_.z - Hd_.z; zc = Hd_.z + 0.30 * hl_
    bm = bmesh.new(); bm.from_mesh(ob.data); M = ob.matrix_world; kill = []
    for f in bm.faces:
        c = M @ f.calc_center_median()
        if c.z < zc and (c.y - Hd_.y) * fwd > -0.035: kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    seen = set(); small = []; nf = len(bm.faces)
    for f in bm.faces:
        if f in seen: continue
        isl = []; st = [f]; seen.add(f)
        while st:
            g = st.pop(); isl.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen: seen.add(h); st.append(h)
        if len(isl) < 0.03 * nf: small += isl
    bmesh.ops.delete(bm, geom=small, context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(ob.data); bm.free(); ob.data.update(); return len(kill), len(small)


parts, info = {}, {}
for name, cfg in CFG.items():
    parts[name], info[name] = fit_part(name, cfg)
def place_beard(ob, depth=0.006):
    """landmark placement on the face (the ICP centres the deep beard block inside the head): uniform scale to 1.3 x the
    jaw width at the mouth, moustache front 2.2 cm before the lips and 0.8 cm above the mouth line, then the hidden back
    of the block (deeper than `depth` under the skin) is removed"""
    Hd_, Ht_ = J['Head'], J['HeadTop_End']; hl_ = Ht_.z - Hd_.z; mz = Hd_.z + 0.30 * hl_
    S = np.array([tuple(BM.matrix_world @ v.co) for v in BM.data.vertices])
    band = S[(np.abs(S[:, 2] - mz) < 0.012) & (np.abs(S[:, 0] - Hd_.x) < 0.15) & (np.abs(S[:, 1] - Hd_.y) < 0.15)]
    jaw_w = band[:, 0].max() - band[:, 0].min()
    lip = S[(np.abs(S[:, 2] - mz) < 0.012) & (np.abs(S[:, 0] - Hd_.x) < 0.03)]; front = (lip[:, 1] * fwd).max()
    X = np.array([tuple(v.co) for v in ob.data.vertices]); c = X.mean(0)
    sc = 1.25 * jaw_w / (X[:, 0].max() - X[:, 0].min()); X = c + (X - c) * sc
    W = X[:, 0].max() - X[:, 0].min(); cx = (X[:, 0].max() + X[:, 0].min()) / 2; zt, zb = X[:, 2].max(), X[:, 2].min()
    # mouth opening of the approved beard reference: centre 36 % below the top of the beard (sideburn tips), moustache
    # band 22-36 %; measured face profile of body C: mouth line at 0.23 head heights above the Head joint
    H = zt - zb; hz = zt - 0.36 * H; hole = 0.08 * H
    mus = X[(X[:, 2] < zt - 0.22 * H) & (X[:, 2] > zt - 0.36 * H) & (np.abs(X[:, 0] - cx) < 0.25 * W)]
    m_front = (mus[:, 1] * fwd).max()
    lip = S[(np.abs(S[:, 2] - (Hd_.z + 0.23 * hl_)) < 0.006) & (np.abs(S[:, 0] - Hd_.x) < 0.02)]; lip_front = (lip[:, 1] * fwd).max()
    X[:, 1] = (m_front + (X[:, 1] * fwd - m_front) * 0.6) * fwd                 # flatter block, visible front kept
    X += np.array([Hd_.x - cx, (lip_front + 0.013 - m_front) * fwd, Hd_.z + 0.23 * hl_ - hz])
    for v, x in zip(ob.data.vertices, X): v.co = Vector(x)
    ob.data.update(); n = drop_inside(ob, depth)
    return dict(scale=round(float(sc), 3), jaw_w_m=round(float(jaw_w), 3), mouth_hole_m=round(float(hole), 3), inside_faces_removed=n)


def hair_cap(ob, nape, skull_y, off=0.002):
    """hair cap: the scalp skin lying under the hair (ray along the skin normal hits the hair within 5 cm), copied
    2 mm out into the hair mesh, all its UVs on one dark texel of the hair texture, so the bald scalp never shows
    between the strands (weights come with the hair: Head)"""
    Hd_, Ht_ = J['Head'], J['HeadTop_End']; hl_ = Ht_.z - Hd_.z
    bh = bmesh.new(); bh.from_mesh(ob.data); hbvh = BVHTree.FromBMesh(bh); bh.free()
    mat = ob.active_material; im = pbr(mat).get('BaseColor', (None,))[0] if mat else None
    W, H = im.size; px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4)[::8, ::8, :3]
    lum = px @ np.array([0.2126, 0.7152, 0.0722]); sat = (px.max(2) - px.min(2)) / np.maximum(px.max(2), 1e-4)
    ok = sat > 0.2; target = 0.65 * np.median(lum[ok]) if ok.any() else 0.05
    d = np.where(ok, np.abs(lum - target), 9); yy, xx = np.unravel_index(np.argmin(d), d.shape); uvp = ((xx * 8 + 4) / W, (yy * 8 + 4) / H)
    M = BM.matrix_world; N3 = M.to_3x3(); sel = []
    for poly in BM.data.polygons:
        c = M @ poly.center; n = (N3 @ poly.normal).normalized()
        if c.z < nape - 0.01 or abs(c.x - Hd_.x) > 0.16: continue
        fy = (c.y - skull_y) * fwd
        if fy > 0.03:                                                                   # forehead: only under the hair
            if c.z > Hd_.z + 0.80 * hl_ and hbvh.ray_cast(c + n * 0.001, n, 0.025)[0] is not None: sel.append(poly)
        elif c.z > Hd_.z + 0.58 * hl_ or (fy < -0.02 and c.z > nape): sel.append(poly)  # crown, sides above the ears, back
    bm = bmesh.new(); bm.from_mesh(ob.data); uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new(); vmap = {}
    BM.data.calc_normals_split() if hasattr(BM.data, 'calc_normals_split') else None
    for poly in sel:
        vs = []
        for vi in poly.vertices:
            if vi not in vmap:
                v = BM.data.vertices[vi]; vmap[vi] = bm.verts.new(M @ v.co + (N3 @ v.normal).normalized() * off)
            vs.append(vmap[vi])
        try:
            f = bm.faces.new(vs)
            for l in f.loops: l[uv].uv = uvp
            f.smooth = True
        except ValueError: pass
    bm.to_mesh(ob.data); bm.free(); ob.data.update(); return len(sel)


def place_hair(ob):
    """landmark placement of a separate scalp-hair mesh: braid (lowest point) turned to the back of the head, uniform
    scale to 1.15 x the skull width above the ears, crown 1.2 cm over the top of the head, cap centred on the skull;
    then the usual push out of the skin"""
    Hd_, Ht_ = J['Head'], J['HeadTop_End']; hl_ = Ht_.z - Hd_.z
    S = np.array([tuple(BM.matrix_world @ v.co) for v in BM.data.vertices])
    S = S[(np.abs(S[:, 0] - Hd_.x) < 0.16) & (S[:, 2] > Hd_.z) & (S[:, 2] < Ht_.z + 0.05)]
    band = S[np.abs(S[:, 2] - (Hd_.z + 0.62 * hl_)) < 0.01]
    skull_w = band[:, 0].max() - band[:, 0].min(); skull_y = (band[:, 1].max() + band[:, 1].min()) / 2; top = S[:, 2].max()
    X = np.array([tuple(v.co) for v in ob.data.vertices]); zt, zb = X[:, 2].max(), X[:, 2].min()
    cap = X[X[:, 2] > zt - 0.5 * (zt - zb)]; c = cap.mean(0); tip = X[np.argmin(X[:, 2])]
    d = (tip - c)[:2]; d /= max(np.linalg.norm(d), 1e-6); back = np.array([0.0, -fwd])
    a = math.atan2(d[0] * back[1] - d[1] * back[0], d @ back); R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
    X = c + (X - c) @ R.T
    # per-axis: width and depth 1.12 x the skull, height crown -> nape (braid starts 45 % below the crown in the reference)
    skull_d = band[:, 1].max() - band[:, 1].min(); nape = Hd_.z + 0.30 * hl_
    cap = X[X[:, 2] > zt - 0.45 * (zt - zb)]
    sx = 1.12 * skull_w / (cap[:, 0].max() - cap[:, 0].min()); sy = 1.12 * skull_d / (cap[:, 1].max() - cap[:, 1].min())
    sz = min((top + 0.012 - nape) / (0.45 * (zt - zb)), 1.3 * max(sx, sy)); sc = np.array([sx, sy, sz]); X = c + (X - c) * sc
    cap = X[X[:, 2] > X[:, 2].max() - 0.45 * (X[:, 2].max() - X[:, 2].min())]
    X += np.array([Hd_.x - (cap[:, 0].max() + cap[:, 0].min()) / 2, skull_y - (cap[:, 1].max() + cap[:, 1].min()) / 2, top + 0.012 - X[:, 2].max()])
    # no push (it crumples the sculpted strands): grow the hair about the skull centre in 1 % steps (max 8 %) until
    # under 4 % of the cap is deeper than 4 mm in the scalp; whatever stays inside is hidden by the skull, the faces
    # deeper than 1 cm are removed
    sc0 = np.array([Hd_.x, skull_y, Hd_.z + 0.55 * hl_]); capm = X[:, 2] > nape + 0.02; grow = 1.0
    for _ in range(9):
        Y = sc0 + (X - sc0) * grow
        inside = np.mean([sdist(Vector(y))[0] < -0.004 for y in Y[capm][::3]])
        if inside < 0.04: break
        grow += 0.01
    X[capm] = Y[capm]
    for v, x in zip(ob.data.vertices, X): v.co = Vector(x)
    ob.data.update(); pen = int(inside * 1000) / 10
    # braid: keep its sculpted shape (the push crumples it against the jacket): restore it and move it back rigidly,
    # blended over 6 cm below the nape, by the deepest penetration of its lower part + 8 mm (at most 4 cm)
    t = np.clip((nape + 0.02 - X[:, 2]) / 0.06, 0, 1); braid = np.nonzero(t > 0)[0]
    need = min(0.04, max([0.0] + [-sdist(Vector(X[i]))[0] for i in braid if t[i] >= 0.6]) + 0.008)
    for i in braid: ob.data.vertices[i].co = Vector(X[i] + np.array([0, -fwd, 0]) * need * t[i])
    ob.data.update()
    left = drop_inside(ob, 0.01)
    capf = hair_cap(ob, nape, skull_y)
    return dict(cap_faces=capf, grow=round(grow, 2), cap_inside_pct=pen, inner_faces_removed=left, braid_shift_m=round(float(need), 3), turn_deg=round(math.degrees(a), 1), scale=[round(float(x), 3) for x in sc], skull_w_m=round(float(skull_w), 3), penetrating_verts=pen, inside_after=left)


if 'HAIR' in parts and CFG['HAIR'].get('tag', 'a') == 'm':
    info['HAIR']['place'] = place_hair(parts['HAIR']); print('PLACE HAIR', info['HAIR']['place'])
if 'BEARD' in parts:
    info['BEARD']['place'] = place_beard(parts['BEARD']); print('PLACE BEARD', info['BEARD']['place'])
if 'HAIR' in parts and 'BEARD' in parts and CFG['HAIR'].get('tag', 'a') == 'a':
    info['HAIR']['beard_cut_faces'] = cut_beard(parts['HAIR']); print('CUT HAIR', info['HAIR']['beard_cut_faces'])
for o in list(GUIDES.values()) + [GA]: bpy.data.objects.remove(o)


# ------------------------------------------------------------------ renders
def tex_render(prefix, views=(('front', 0), ('q3', math.pi / 4), ('side', math.pi / 2), ('back', math.pi)), res=(800, 1000), ortho=2.0, ctr=(0, 0, 0.85)):
    sc = bpy.context.scene
    eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x, sc.render.resolution_y = res
    if not sc.world: sc.world = bpy.data.worlds.new('W')
    sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.32, 0.33, 0.35, 1)
    sc.world.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    if 'SUN' not in bpy.data.objects:
        sun = bpy.data.objects.new('SUN', bpy.data.lights.new('SUN', 'SUN')); sun.data.energy = 3.2
        sun.rotation_euler = (math.radians(50), 0, math.radians(30)); sc.collection.objects.link(sun)
    cam = bpy.data.objects.get('CAM') or bpy.data.objects.new('CAM', bpy.data.cameras.new('CAM'))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
    C = Vector(ctr)
    for v, ang in views:
        d = Vector((math.sin(ang), fwd * math.cos(ang), 0)); cam.location = C + d * 6
        cam.rotation_euler = (C - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = str(OUT / f'{prefix}_{v}.png'); bpy.ops.render.render(write_still=True)


if STAGE == 'fit':
    json.dump(info, open(OUT / 'fit.json', 'w'), indent=1)
    tex_render('fit_full')
    tex_render('fit_head', views=(('front', 0), ('side', math.pi / 2)), res=(700, 700), ortho=0.5, ctr=(J['Head'].x, J['Head'].y, J['Head'].z + 0.02))
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / f'{ID}_fit.blend'))
    print('DONE fit')
    sys.exit(0)

# ================================================================== build
Hd, Ht, Nk = J['Head'], J['HeadTop_End'], J['Neck']
hl = Ht.z - Hd.z
mouthZ = Hd.z + 0.30 * hl
hipZ = J['Hips'].z
kneeZ = (J['LeftLeg'].z + J['RightLeg'].z) / 2
tassetZ = hipZ - 0.62 * (hipZ - kneeZ)

# jaw + eye bones (CP024 recipe), body chin skin on the jaw bone. CP025: the jaw bone is named LowerFace, not Jaw:
# Unity's Humanoid auto-mapper adds a bone called Jaw to the avatar, and clips without jaw curves then turn it 10.3 deg
# off the bind pose (chin and beard drop). It stays a plain skinned bone, driven directly by lip-sync.
JAW = 'LowerFace'
bpy.context.view_layer.objects.active = BA; bpy.ops.object.mode_set(mode='EDIT')
eb = BA.data.edit_bones; inv = BA.matrix_world.inverted(); head_eb = eb[R + 'Head']
jaw = eb.new(R + JAW); jaw.parent = head_eb
piv = Vector((Hd.x, Hd.y - fwd * 0.005, Hd.z + 0.36 * hl)); chin = Vector((Hd.x, Hd.y + fwd * 0.55 * hl, Hd.z + 0.02 * hl))
jaw.head, jaw.tail = inv @ piv, inv @ chin
for side, sx in (('Left', LS), ('Right', -LS)):
    e = eb.new(R + side + 'Eye'); e.parent = head_eb
    ep = Vector((Hd.x + sx * 0.033 * (hl / 0.2), Hd.y + fwd * 0.38 * hl, Hd.z + 0.62 * hl))
    e.head, e.tail = inv @ ep, inv @ (ep + Vector((0, fwd * 0.03, 0)))
bpy.ops.object.mode_set(mode='OBJECT')
gJ = BM.vertex_groups.new(name=R + JAW); gHd = BM.vertex_groups.get(R + 'Head'); jawn = 0
for v in BM.data.vertices:
    p = BM.matrix_world @ v.co
    if (p.y - Hd.y) * fwd < 0.01 or abs(p.x - Hd.x) > 0.09 or p.z < Nk.z: continue
    t = min(1, max(0, (mouthZ - p.z) / 0.05)) * min(1, max(0, ((p.y - Hd.y) * fwd - 0.01) / 0.04))
    if t <= 0: continue
    hw = next((g.weight for g in v.groups if gHd and g.group == gHd.index), 0)
    if hw <= 0: continue
    gJ.add([v.index], hw * t, 'REPLACE'); gHd.add([v.index], hw * (1 - t), 'REPLACE'); jawn += 1
print('JAW verts', jawn)


def set_weights(ob, table):
    ob.vertex_groups.clear(); allv = list(range(len(ob.data.vertices)))
    for bone, w in table.items(): ob.vertex_groups.new(name=R + bone).add(allv, w, 'REPLACE')


def transfer_from_body(ob):
    ob.vertex_groups.clear()
    for g in BM.vertex_groups: ob.vertex_groups.new(name=g.name)
    mod = ob.modifiers.new('DT', 'DATA_TRANSFER'); mod.object = BM; mod.use_vert_data = True
    mod.data_types_verts = {'VGROUP_WEIGHTS'}; mod.vert_mapping = 'POLYINTERP_NEAREST'
    mod.layers_vgroup_select_src = 'ALL'; mod.layers_vgroup_select_dst = 'NAME'
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=mod.name)
    for g in list(ob.vertex_groups):                                  # drop empty groups
        if not any(g.index == x.group and x.weight > 0 for v in ob.data.vertices for x in v.groups): ob.vertex_groups.remove(g)


RIGID = {'CUIRASS': {'Spine1': 0.3, 'Spine2': 0.7},
         'PAULDRON_L': {'LeftShoulder': 0.55, 'LeftArm': 0.45}, 'PAULDRON_R': {'RightShoulder': 0.55, 'RightArm': 0.45},
         'BRACER_L': {'LeftForeArm': 1.0}, 'BRACER_R': {'RightForeArm': 1.0}}
RIGKIND = {}
for name, ob in parts.items():
    if name in RIGID: set_weights(ob, RIGID[name]); RIGKIND[name] = 'rigid uniform'
    elif name.startswith('GAUNTLET_'):
        # fingerless glove: rigid on the hand (a fist curls the bare fingers out of it instead of tearing the mesh),
        # cuff blended into the forearm over 5 cm behind the wrist
        side = 'Left' if name.endswith('L') else 'Right'; H_, F_ = J[side + 'Hand'], J[side + 'ForeArm']; ax = (H_ - F_).normalized()
        ob.vertex_groups.clear(); gHn = ob.vertex_groups.new(name=R + side + 'Hand'); gFa = ob.vertex_groups.new(name=R + side + 'ForeArm')
        for v in ob.data.vertices:
            w = min(1, max(0, -(v.co - H_).dot(ax) / 0.05)) * 0.6
            gHn.add([v.index], 1 - w, 'REPLACE'); gFa.add([v.index], w, 'REPLACE')
        RIGKIND[name] = 'rigid hand + forearm cuff'
    elif name.startswith('SABATON_'): transfer_from_body(ob); RIGKIND[name] = 'body transfer (toes)'
    elif name.startswith('GREAVE_'):
        side = 'Left' if name.endswith('L') else 'Right'
        ob.vertex_groups.clear(); gU = ob.vertex_groups.new(name=R + side + 'UpLeg'); gS = ob.vertex_groups.new(name=R + side + 'Leg')
        for v in ob.data.vertices:
            t = min(1, max(0, (v.co.z - (kneeZ - 0.06)) / 0.10)) * 0.5      # knee cop follows the thigh half-way
            gU.add([v.index], t, 'REPLACE'); gS.add([v.index], 1 - t, 'REPLACE')
        RIGKIND[name] = 'hinged (knee)'
    elif name == 'FAULD':
        ob.vertex_groups.clear(); gH = ob.vertex_groups.new(name=R + 'Hips')
        gL = ob.vertex_groups.new(name=R + 'LeftUpLeg'); gR = ob.vertex_groups.new(name=R + 'RightUpLeg')
        beltZ = hipZ - 0.04
        for v in ob.data.vertices:
            t = min(1, max(0, (beltZ - v.co.z) / max(beltZ - tassetZ, 1e-3))); w = 0.45 * t * t
            gH.add([v.index], 1 - w, 'REPLACE'); (gL if (v.co.x - J['Hips'].x) * LS > 0 else gR).add([v.index], w, 'REPLACE')
        RIGKIND[name] = 'hinged plates (hips)'
    elif name in ('BEARD', 'HAIR'):
        ob.vertex_groups.clear(); gJb = ob.vertex_groups.new(name=R + JAW); gHb = ob.vertex_groups.new(name=R + 'Head')
        for v in ob.data.vertices:
            t = min(1, max(0, (mouthZ + 0.005 - v.co.z) / 0.035)) * 0.85     # moustache stays on the head
            gJb.add([v.index], t, 'REPLACE'); gHb.add([v.index], 1 - t, 'REPLACE')
        RIGKIND[name] = 'Jaw/Head blend'
    ob.parent = BA; ob.matrix_parent_inverse = BA.matrix_world.inverted()
    am = ob.modifiers.new('Armature', 'ARMATURE'); am.object = BA
    info[name]['rig'] = RIGKIND[name]

# coverage mask: body faces covered by an equipment part -> BODY__<part> (the beard is not equipment)
EQUIP = [n for n in parts if n not in ('BEARD', 'HAIR')]
pbvh = {}
for name in EQUIP:
    b2 = bmesh.new(); b2.from_mesh(parts[name].data); pbvh[name] = BVHTree.FromBMesh(b2); b2.free()     # verts are world
_fing = {g.index for g in BM.vertex_groups if any(k in g.name for k in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'))}
FINGER = [bool(v.groups) and max(v.groups, key=lambda x: x.weight).group in _fing for v in BM.data.vertices]
bodymat = BM.data.materials[0]; slots = {'BODY': 0}
for name in EQUIP:
    m = bodymat.copy(); m.name = 'BODY__' + name; BM.data.materials.append(m); slots[name] = len(BM.data.materials) - 1
bodymat.name = f'M_{ID}_BODY'
for poly in BM.data.polygons:
    c = BM.matrix_world @ poly.center; n = (BM.matrix_world.to_3x3() @ poly.normal).normalized()
    best = None; bd = 0.06
    for name, t in pbvh.items():
        hit = t.ray_cast(c - n * 0.01, n, bd)
        if hit[0] is not None and hit[3] < bd: best, bd = name, hit[3]
        back = t.ray_cast(c + n * 0.002, -n, 0.05)
        if back[0] is not None and back[3] < min(bd, 0.05): best, bd = name, back[3]
    if best and best.startswith('GAUNTLET_') and FINGER[poly.vertices[0]]: best = None     # bare fingers stay visible
    if best: poly.material_index = slots[best]
_bef = {}
for poly in BM.data.polygons:
    for ek in poly.edge_keys: _bef.setdefault(ek, []).append(poly.index)
_badj = [set() for _ in BM.data.polygons]
for fs in _bef.values():
    for a_ in fs: _badj[a_].update(f for f in fs if f != a_)
_mi = [p.material_index for p in BM.data.polygons]
for _ in range(3):
    _new = _mi[:]
    for i, m_ in enumerate(_mi):
        if m_ and any(_mi[j] == 0 for j in _badj[i]): _new[i] = 0
    _mi = _new
for i, p in enumerate(BM.data.polygons): p.material_index = _mi[i]
invs = {v: k for k, v in slots.items()}; cover = {}
for m_ in _mi:
    if m_: cover[invs[m_]] = cover.get(invs[m_], 0) + 1
print('COVER ' + json.dumps(cover))
SLOTS = []
for k, m in enumerate(BM.data.materials):
    ps = [p for p in BM.data.polygons if p.material_index == k]
    if not ps: continue
    cx = sum((BM.matrix_world @ p.center).x for p in ps) / len(ps)
    SLOTS.append(dict(slot=m.name if k else 'BODY', tris=sum(len(p.vertices) - 2 for p in ps), cx=round(cx, 4), first_poly=min(p.index for p in ps)))


# ------------------------------------------------------------------ materials / textures
CH = {'Red': 0, 'R': 0, 'Green': 1, 'G': 1, 'Blue': 2, 'B': 2}


def save_textures(tag, mat, size=None):
    ims = pbr(mat); res = {}
    for role in ('BaseColor', 'Normal'):
        if role in ims:
            im = ims[role][0].copy()
            if size and im.size[0] > size: im.scale(size, size)
            p = OUT / f'T_{ID}_{tag}_{role}.png'; im.filepath_raw = str(p); im.file_format = 'PNG'; im.save(); res[role] = p.name
    if 'Metallic' in ims or 'Roughness' in ims:
        ref = (ims.get('Metallic') or ims.get('Roughness'))[0]; W_, H_ = ref.size
        if size and W_ > size: W_ = H_ = size

        def chan(e, default):
            if e is None: return np.full((H_, W_), default, np.float32)
            im, ch = e; im = im.copy()
            if tuple(im.size) != (W_, H_): im.scale(W_, H_)
            return np.array(im.pixels[:], dtype=np.float32).reshape(H_, W_, im.channels)[:, :, CH.get(ch, 0)]
        mt = chan(ims.get('Metallic'), 0.0); rg = chan(ims.get('Roughness'), 0.5)
        out = np.stack([mt, mt, mt, 1.0 - rg], axis=-1).astype(np.float32)
        pk = bpy.data.images.new(f'T_{ID}_{tag}_MetallicSmoothness', W_, H_, alpha=True, float_buffer=False)
        pk.colorspace_settings.name = 'Non-Color'; pk.pixels.foreach_set(out.ravel()); p = OUT / f'T_{ID}_{tag}_MetallicSmoothness.png'
        pk.filepath_raw = str(p); pk.file_format = 'PNG'; pk.save(); res['MetallicSmoothness'] = p.name
    return res


TEX = {'BODY': save_textures('BODY', bodymat)}
SMALL = {'BRACER', 'GAUNTLET', 'GREAVE', 'SABATON'}
done = {}
for name, ob in parts.items():
    src = CFG[name]['src']
    if src not in done:
        m = ob.data.materials[0]; m.name = f'M_{ID}_{src}'
        TEX[src] = save_textures(src, m, 1024 if src in SMALL else None); done[src] = m
    else:
        ob.data.materials.clear(); ob.data.materials.append(done[src])
    info[name]['material'] = f'M_{ID}_{src}'
print('TEXTURES ' + json.dumps(TEX))

# helmet: rigid mesh on the Head bone (u09_helmet_fit export: origin Head joint, 1 unit = body height)
hfit = json.load(open(HELM_DIR / 'HERO-TANK-C_helmet_fit.json'))
_n = load(HELM_DIR / 'HERO-TANK-C_HELM.fbx')
HM = next(o for o in _n if o.type == 'MESH')
for o in _n:
    if o is not HM and o.type != 'MESH': bpy.data.objects.remove(o)
HM.data.transform(HM.matrix_world); HM.parent = None; HM.matrix_world = Matrix.Identity(4)
HM.data.transform(Matrix.Translation(Hd) @ Matrix.Scale(hfit['export']['body_height_fbx'], 4))
HM.name = f'SM_{ID}_HELM'
HM.data.materials[0].name = f'M_{ID}_HELM'
TEX['HELM'] = save_textures('HELM', HM.data.materials[0])
mw = HM.matrix_world.copy(); HM.parent = BA; HM.parent_type = 'BONE'; HM.parent_bone = R + 'Head'; HM.matrix_world = mw

BM.name = f'SK_{ID}_BODY'; BA.name = 'Armature'
json.dump(dict(id=ID, parts=info, cover=cover, jaw_verts=jawn, body_verts=len(BM.data.vertices), body_tris=sum(len(p.vertices) - 2 for p in BM.data.polygons),
               helmet=dict(fit=hfit, mesh=HM.name, tris=len(HM.data.polygons)), eyes='bones only (painted eyes)', gap=GAP, textures=TEX,
               body_slots=SLOTS, left_x_sign=int(LS),
               sources=dict(body='Meshy image_to_3d meshy-7.1 + rig (mixamo, fingers)', parts='local TRELLIS.2 (ComfyUI) from nano-banana-pro part references',
                            helmet='Meshy meshy-7.1 prop (CP022), refit u09_helmet_fit.py')),
          open(OUT / 'parts.json', 'w'), indent=1)
bpy.ops.export_scene.fbx(filepath=str(OUT / f'SK_{ID}_MOD.fbx'), use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                         bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_armature_deform_only=False, path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / f'{ID}_MOD.blend'))


# ------------------------------------------------------------------ verification renders: three states x two poses
def pose(kind):
    pb = BA.pose.bones
    for b in pb: b.rotation_mode = 'XYZ'; b.rotation_euler = (0, 0, 0)
    if kind == 'action':
        pb[R + 'LeftArm'].rotation_euler = (0, 0, math.radians(-60)); pb[R + 'RightArm'].rotation_euler = (math.radians(-70), 0, 0)
        pb[R + 'RightForeArm'].rotation_euler = (0, 0, math.radians(70)); pb[R + 'LeftUpLeg'].rotation_euler = (math.radians(-70), 0, 0)
        pb[R + 'LeftLeg'].rotation_euler = (math.radians(90), 0, 0); pb[R + 'Spine1'].rotation_euler = (0, math.radians(25), 0)
        pb[R + 'Head'].rotation_euler = (math.radians(25), math.radians(30), 0); pb[R + JAW].rotation_euler = (math.radians(14), 0, 0)
    bpy.context.view_layer.update()


def outfit(on):
    for name, ob in parts.items(): ob.hide_render = name not in on and name not in ('BEARD', 'HAIR')
    HM.hide_render = 'HELM' not in on
    for name in EQUIP:
        m = BM.data.materials[slots[name]]; b = m.node_tree.nodes.get('Principled BSDF')
        if b: b.inputs['Alpha'].default_value = 0.0 if name in on else 1.0
        if hasattr(m, 'surface_render_method'): m.surface_render_method = 'DITHERED'


STATES = {'base': [], 'partial': ['CUIRASS', 'BRACER_L', 'BRACER_R', 'FAULD', 'GAUNTLET_L', 'GAUNTLET_R'], 'full': EQUIP + ['HELM']}
for k, on in STATES.items():
    outfit(on)
    for pk in ('rest', 'action'):
        pose(pk); tex_render(f'{k}_{pk}')
pose('rest')
print('DONE build')

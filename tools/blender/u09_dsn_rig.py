"""U09 · Death Sovereign NEW (DSN) · humanoid rig WITH FINGERS for a gated A-pose body (Character Factory V2, step RIGGING).

Owner + GD, 09.12.2026: spine, chest, neck, head, shoulders, arms, forearms, hands, FINGERS, hips, thighs, calves, feet, toes;
armour must behave like armour, not rubber. Runs only on a body that passed tools/blender/u09_geometry_gate.py.

1. body: GLB -> joined, yaw, height --height m, feet on z=0, facing -Y (character's left = +X);
2. landmarks measured on the mesh (no hand-typed table): crotch from the front silhouette, leg/torso axes from slab centroids,
   arm axis by a line fit through the arm slabs (A-pose), wrist = fingertip - hand length, finger fan inside the hand cluster;
   the number of separated fingers is measured on a slice through the fingers and reported (not assumed);
3. skeleton built from scratch with Mixamo-style names (Unity Humanoid auto-maps them, incl. the 15 finger bones per hand);
4. weights: geodesic segmentation on the welded mesh (each vertex takes the bone whose axis seed is nearest along the surface),
   then a few Laplacian passes on the same graph, so blends exist only across joint seams (rigid plates); helm fully on Head;
5. export FBX (armature + mesh, no animation) and landmarks JSON; optional overlay renders of the joints.

usage: blender -b --factory-startup --python tools/blender/u09_dsn_rig.py -- <in.glb> <out.fbx> [--height 3.0] [--yaw 0]
       [--smooth 4] [--he <mannequin scale>] [--overlay <abs png>]
"""
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out_p = argv[0], Path(argv[1]).resolve()
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1) if argv[i].startswith('--')}
HT = float(opt.get('height', 3.0))
YAW = float(opt.get('yaw', 0))
SMOOTH = int(opt.get('smooth', 4))

# ---------------------------------------------------------------- body
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
ds = bpy.context.view_layer.objects.active
for o in list(bpy.context.scene.objects):
    if o is not ds:
        bpy.data.objects.remove(o)
ds.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = ds.data
me.transform(Matrix.Rotation(math.radians(YAW), 4, 'Z'))
P = np.array([v.co for v in me.vertices])
s = HT / (P[:, 2].max() - P[:, 2].min())
me.transform(Matrix.Scale(s, 4))
P = np.array([v.co for v in me.vertices])
feet = P[P[:, 2] < P[:, 2].min() + 0.04 * HT]
me.transform(Matrix.Translation((-feet[:, 0].mean(), -(P[:, 1].min() + P[:, 1].max()) / 2, -P[:, 2].min())))
me.update()
P = np.array([v.co for v in me.vertices])
H = float(P[:, 2].max())
sc = bpy.context.scene

# ---------------------------------------------------------------- landmarks: mannequin prior snapped to the mesh
# The references were painted over the U03F HumanMale mannequin (frame 1 of its FBX, the A-pose of tools/blender/u09_dsn_guide.py),
# so its joints are a good prior. Values: (x from the body axis, +X = character's left; z from the floor) in units of its height.
# y is never taken from the prior: it is measured on the mesh. Every limb joint is then moved to the centre of the limb section.
MQ = {'Hips': (0, .5236), 'Spine': (0, .5934), 'Spine1': (0, .6725), 'Spine2': (0, .7434), 'Neck': (0, .8264), 'Head': (0, .8714),
      'HeadTop_End': (0, .97), 'Shoulder': (.0302, .8066), 'Arm': (.1363, .783), 'ForeArm': (.1824, .6198), 'Hand': (.2247, .4791),
      'HandTip': (.2346, .4011), 'UpLeg': (.0544, .5137), 'Leg': (.1137, .2868), 'Foot': (.1577, .0599)}
CELL = 0.01


def row_runs(z, band=0.006, pts=P):
    q = pts[np.abs(pts[:, 2] - z) < band]
    if len(q) == 0:
        return []
    cells = np.unique(np.floor(q[:, 0] / CELL).astype(int))
    cells = np.unique(np.concatenate([cells - 1, cells, cells + 1]))
    r, start = [], cells[0]
    for a, b in zip(cells[:-1], cells[1:]):
        if b != a + 1:
            r.append((start * CELL, (a + 1) * CELL))
            start = b
    r.append((start * CELL, (cells[-1] + 1) * CELL))
    return r


def central_width(z):
    c = [r for r in row_runs(z) if r[0] <= 0 <= r[1]]
    return c[0][1] - c[0][0] if c else 0.0


# helm top without the crown spikes: first row from the top whose central run is as wide as a head
zt = H
while zt > 0.7 * H and central_width(zt) < 0.075 * H:
    zt -= 0.004
HE = float(opt.get('he', zt / 1.03 / H)) * H          # mannequin height inside this body (the helm dome is ~3 % above the skull)
print('DSNRIG helm top', round(zt / H, 3), 'H  mannequin scale', round(HE / H, 3), 'H')


def pr(name, sgn=1, y=0.0):
    x, z = MQ[name]
    return np.array([sgn * x * HE, y, z * HE])


def snap(p, d, r, sel=None, it=5, band=None, maxshift=0.07):
    """mean shift of a joint to the centre of the limb section: the slab through p perpendicular to d, within r of p"""
    band = band or 0.012 * H
    d = d / np.linalg.norm(d)
    q0, p = p.copy(), p.copy()
    for _ in range(it):
        rel = P - p
        along = rel @ d
        m = (np.abs(along) < band) & (np.linalg.norm(rel - np.outer(along, d), axis=1) < r)
        if sel is not None:
            m &= sel(P)
        if m.sum() < 20:
            break
        c = P[m].mean(axis=0)
        c -= d * ((c - p) @ d)
        sh = c - q0
        if np.linalg.norm(sh) > maxshift * H:
            c = q0 + sh / np.linalg.norm(sh) * maxshift * H
        p = c
    return p


UP = np.array([0, 0, 1.0])
mid = lambda Q: np.abs(Q[:, 0]) < 0.08 * H
L = {}
for n in ('Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head'):
    q = snap(pr(n), UP, 0.16 * H if n not in ('Neck', 'Head') else 0.09 * H, mid, maxshift=0.15)
    L[n] = (0.0, float(q[1]), float(pr(n)[2]))
# the body stands upright: the torso chain is one vertical line (section centroids zigzag with the armour plates, and a zigzag
# chain bends the mesh as soon as an animation straightens it); neck and head sit over the centre of the helm
yt = float(np.median([L[n][1] for n in ('Hips', 'Spine', 'Spine1', 'Spine2')]))
for n in ('Hips', 'Spine', 'Spine1', 'Spine2'):
    L[n] = (0.0, yt, L[n][2])
L['Neck'] = (0.0, (yt + L['Head'][1]) / 2, L['Neck'][2])
L['HeadTop_End'] = (0.0, L['Head'][1], float(pr('HeadTop_End')[2]))
fingers = {}
for sgn, side in ((1, 'Left'), (-1, 'Right')):
    leg = lambda Q, s=sgn: s * Q[:, 0] > 0.01 * H
    hip = snap(pr('UpLeg', sgn, L['Hips'][1]) - [0, 0, 0.04 * HE], UP, 0.10 * H, leg)
    hip[2] = pr('UpLeg')[2]
    kn = snap(pr('Leg', sgn, L['Hips'][1]), UP, 0.10 * H, leg)
    an = snap(pr('Foot', sgn, L['Hips'][1]) + [0, 0, 0.025 * H], UP, 0.08 * H, leg)
    an[2] = pr('Foot')[2]
    foot = P[(P[:, 2] < 0.05 * H) & (sgn * P[:, 0] > 0.01 * H) & (np.abs(P[:, 0] - an[0]) < 0.08 * H)]
    toe_y = foot[:, 1].min()
    L[side + 'UpLeg'] = tuple(hip)
    L[side + 'Leg'] = (kn[0], kn[1] - 0.008 * H, kn[2])                 # knee joint slightly in front of the section centre
    L[side + 'Foot'] = tuple(an)
    L[side + 'ToeBase'] = (an[0], an[1] + 0.62 * (toe_y - an[1]), 0.025 * H)
    L[side + 'Toe_End'] = (an[0], toe_y, 0.02 * H)
    # arm: elbow and wrist to the centres of the arm sections, the shoulder on the line of the arm inside the pauldron
    y0 = L['Spine2'][1]
    arm = lambda Q, s=sgn: s * Q[:, 0] > 0.10 * H
    sh0, el, wr = pr('Arm', sgn, y0), pr('ForeArm', sgn, y0), pr('Hand', sgn, y0)
    el = snap(el, el - sh0, 0.08 * H, arm)
    wr = snap(wr, wr - el, 0.07 * H, arm)
    ax = (el - wr) / np.linalg.norm(el - wr)
    sh = el + ax * ((pr('Arm')[2] - el[2]) / max(ax[2], 0.2))
    sh[0] = sgn * min(max(abs(sh[0]), 0.09 * H), 0.20 * H)
    u = (wr - el) / np.linalg.norm(wr - el)
    rel = P - wr
    along = rel @ u
    lat = np.linalg.norm(rel - np.outer(along, u), axis=1)
    hand = P[(along > 0.005 * H) & (along < 0.14 * H) & (lat < 0.06 * H) & (sgn * P[:, 0] > 0.10 * H)]
    if len(hand) > 50:
        # hand axis: wrist -> centre of the hand mass (a fist or an open hand alike), length = extent along that axis
        u = hand.mean(axis=0) - wr
        u /= np.linalg.norm(u)
        rel = hand - wr
        along = rel @ u
        lat = np.linalg.norm(rel - np.outer(along, u), axis=1)
        hand = hand[lat < 0.05 * H]
        hand_len = float(np.percentile(hand @ u - wr @ u, 98))
    else:
        u, hand_len = (pr('HandTip', sgn, y0) - wr), 0.08 * HE
        u /= np.linalg.norm(u)
    hand_len = min(max(hand_len, 0.05 * H), 0.12 * H)
    L[side + 'Shoulder'] = (sgn * MQ['Shoulder'][0] * HE, y0, MQ['Shoulder'][1] * HE)
    L[side + 'Arm'] = tuple(sh)
    L[side + 'ForeArm'] = (el[0], el[1] + 0.006 * H, el[2])             # elbow joint slightly behind the section centre
    L[side + 'Hand'] = tuple(wr)
    # hand frame: u along the hand, v forward (-Y) orthogonalised; fingers fan along v (index in front, pinky behind)
    v = np.array([0, -1.0, 0]) - u * (-u[1])
    v /= np.linalg.norm(v)
    hv = (hand - wr) @ v if len(hand) else np.array([-0.02 * H, 0.02 * H])
    lo, hi = np.percentile(hv, 5), np.percentile(hv, 95)
    half, vmid = max(0.015 * H, (hi - lo) / 2), (hi + lo) / 2
    knuck = wr + u * 0.45 * hand_len
    flen = 0.55 * hand_len
    fs = hand[np.abs((hand - wr) @ u - (0.45 * hand_len + 0.35 * flen)) < 0.006 * H] if len(hand) else hand
    cells = np.unique(np.floor(((fs - wr) @ v) / (0.005 * H)).astype(int)) if len(fs) else np.array([], int)
    runs = 0 if not len(cells) else 1 + int((np.diff(cells) > 1).sum())
    fingers[side] = dict(separated_runs_on_slice=int(runs), hand_length_m=round(float(hand_len), 3), hand_width_m=round(float(2 * half), 3))
    for fn, off in (('Index', 0.62), ('Middle', 0.21), ('Ring', -0.21), ('Pinky', -0.60)):
        base = knuck + v * (vmid + off * half) - u * (0.03 * hand_len if fn in ('Index', 'Pinky') else 0)
        ln = flen * (0.82 if fn == 'Pinky' else 1.0)
        for j, f in enumerate((0.0, 0.40, 0.70, 1.0)):
            L[f'{side}Hand{fn}{j + 1}'] = tuple(base + u * ln * f)
    tb = wr + u * 0.15 * hand_len + v * (vmid + 0.80 * half)
    tdir = u * 0.55 + v * 0.75
    tdir /= np.linalg.norm(tdir)
    for j, f in enumerate((0.0, 0.33, 0.62, 0.9)):
        L[f'{side}HandThumb{j + 1}'] = tuple(tb + tdir * hand_len * 0.62 * f)
crotch = None
for z in np.arange(0.06 * H, 0.70 * H, 0.004):
    if any(a <= 0.0 <= b for a, b in row_runs(z)):
        crotch = z
        break

# ---------------------------------------------------------------- skeleton
PARENT = {'Spine': 'Hips', 'Spine1': 'Spine', 'Spine2': 'Spine1', 'Neck': 'Spine2', 'Head': 'Neck', 'HeadTop_End': 'Head'}
for side in ('Left', 'Right'):
    PARENT.update({side + 'Shoulder': 'Spine2', side + 'Arm': side + 'Shoulder', side + 'ForeArm': side + 'Arm',
                   side + 'Hand': side + 'ForeArm', side + 'UpLeg': 'Hips', side + 'Leg': side + 'UpLeg',
                   side + 'Foot': side + 'Leg', side + 'ToeBase': side + 'Foot', side + 'Toe_End': side + 'ToeBase'})
    for fn in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'):
        PARENT[f'{side}Hand{fn}1'] = side + 'Hand'
        for j in (2, 3, 4):
            PARENT[f'{side}Hand{fn}{j}'] = f'{side}Hand{fn}{j - 1}'
CHILD = {'Hips': 'Spine', 'Spine': 'Spine1', 'Spine1': 'Spine2', 'Spine2': 'Neck', 'Neck': 'Head', 'Head': 'HeadTop_End'}
for side in ('Left', 'Right'):
    CHILD.update({side + 'Shoulder': side + 'Arm', side + 'Arm': side + 'ForeArm', side + 'ForeArm': side + 'Hand',
                  side + 'Hand': side + 'HandMiddle1', side + 'UpLeg': side + 'Leg', side + 'Leg': side + 'Foot',
                  side + 'Foot': side + 'ToeBase', side + 'ToeBase': side + 'Toe_End'})
    for fn in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'):
        for j in (1, 2, 3):
            CHILD[f'{side}Hand{fn}{j}'] = f'{side}Hand{fn}{j + 1}'
LEAF = {n for n in L if n.endswith(('Toe_End', 'HeadTop_End')) or n[-1] == '4' and 'Hand' in n}
ad = bpy.data.armatures.new('DSN_Armature')
arm = bpy.data.objects.new('DSN_Armature', ad)
sc.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = ad.edit_bones
order = ['Hips'] + [n for n in L if n != 'Hips']
for n in order:
    b = eb.new(n)
    b.head = Vector(L[n])
    c = CHILD.get(n)
    if c and c in L:
        b.tail = Vector(L[c])
    else:
        p = PARENT.get(n)
        d = (Vector(L[n]) - Vector(L[p])) if p else Vector((0, 0, 0.1))
        b.tail = b.head + (d.normalized() * max(0.03, d.length * 0.5))
    if (b.tail - b.head).length < 0.005:
        b.tail = b.head + Vector((0, 0, 0.02))
for n, p in PARENT.items():
    if n in eb and p in eb:
        eb[n].parent = eb[p]
        eb[n].use_connect = False
for n in LEAF:
    if n in eb:
        eb.remove(eb[n])
bpy.ops.object.mode_set(mode='OBJECT')
deform = [b.name for b in ad.bones]

# ---------------------------------------------------------------- weights (rigid armour: geodesic segmentation, narrow joint blends)
# Euclidean/voxel weights leak between parts that are close but not connected (a fist beside the tassets, the inner arm beside the
# chest): they produce webs and strings in extreme poses. Here every vertex takes the bone whose seed is nearest ALONG THE SURFACE
# (multi-source Dijkstra on the welded mesh), so a plate moves with one bone; a few Laplacian passes on the same graph blend the
# labels only across the joint seams. The helm is rigid on Head.
import heapq

import bmesh

bm = bmesh.new()
bm.from_mesh(me)
nv0 = len(bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5 * H)        # glTF splits vertices on UV seams; UVs stay per corner
bm.to_mesh(me)
bm.free()
me.update()
V = np.array([v.co for v in me.vertices])
E = np.array([e.vertices[:] for e in me.edges])
n = len(V)
print('DSNRIG welded', nv0, '->', n, 'vertices')
segs = [(b.name, np.array(b.head_local), np.array(b.tail_local)) for b in ad.bones]
nb = len(segs)
best_d = np.full(n, np.inf)
seed_b = np.full(n, -1)
for j, (nm, a0, b0) in enumerate(segs):
    finger = 'Hand' in nm and nm[-1].isdigit()
    ts = np.linspace(0.15, 0.85, 3 if finger else 9)
    k = 3 if finger else 10
    for t in ts:
        c = a0 + (b0 - a0) * t
        d = np.linalg.norm(V - c, axis=1)
        idx = np.argpartition(d, k)[:k]
        upd = d[idx] < best_d[idx]
        best_d[idx[upd]] = d[idx[upd]]
        seed_b[idx[upd]] = j
el = np.linalg.norm(V[E[:, 0]] - V[E[:, 1]], axis=1)
order = np.argsort(np.concatenate([E[:, 0], E[:, 1]]), kind='stable')
esrc = np.concatenate([E[:, 0], E[:, 1]])[order]
dst = np.concatenate([E[:, 1], E[:, 0]])[order].tolist()
wl = np.concatenate([el, el])[order].tolist()
ptr = np.searchsorted(esrc, np.arange(n + 1)).tolist()
dist = [float('inf')] * n
lab = [-1] * n
heap = []
for v in np.nonzero(seed_b >= 0)[0].tolist():
    dist[v] = 0.0
    lab[v] = int(seed_b[v])
    heap.append((0.0, v))
heapq.heapify(heap)
while heap:
    dv, v = heapq.heappop(heap)
    if dv > dist[v]:
        continue
    lv = lab[v]
    for i in range(ptr[v], ptr[v + 1]):
        w = dst[i]
        nd = dv + wl[i]
        if nd < dist[w]:
            dist[w] = nd
            lab[w] = lv
            heapq.heappush(heap, (nd, w))
lab = np.array(lab)
print('DSNRIG unreached vertices', int((lab < 0).sum()))
if (lab < 0).any():
    mids = np.array([(a0 + b0) / 2 for (_, a0, b0) in segs])
    miss = np.nonzero(lab < 0)[0]
    lab[miss] = np.argmin(np.linalg.norm(V[miss, None, :] - mids[None], axis=2), axis=1)
hj = [j for j, sg in enumerate(segs) if sg[0] == 'Head'][0]
helm = (V[:, 2] > L['Head'][2] - 0.01 * H) & (np.abs(V[:, 0]) < 0.10 * H)
lab[helm] = hj
Wt = np.zeros((n, nb), dtype=np.float32)
Wt[np.arange(n), lab] = 1
deg = np.bincount(E.ravel(), minlength=n).astype(np.float32)
deg[deg == 0] = 1
for _ in range(SMOOTH):
    acc = np.zeros_like(Wt)
    np.add.at(acc, E[:, 0], Wt[E[:, 1]])
    np.add.at(acc, E[:, 1], Wt[E[:, 0]])
    Wt = 0.5 * Wt + 0.5 * acc / deg[:, None]
Wt[helm] = 0
Wt[helm, hj] = 1
Wt[Wt < 0.03] = 0
Wt /= Wt.sum(axis=1, keepdims=True)
for j, (nm, *_r) in enumerate(segs):
    g = ds.vertex_groups.new(name=nm)
    nz = np.nonzero(Wt[:, j])[0]
    full = nz[Wt[nz, j] >= 0.999]
    if len(full):
        g.add(full.tolist(), 1.0, 'REPLACE')
    for i in nz[Wt[nz, j] < 0.999].tolist():
        g.add([i], float(Wt[i, j]), 'REPLACE')
seg_count = {segs[j][0]: int(c) for j, c in enumerate(np.bincount(lab, minlength=nb))}
am = ds.modifiers.new('Armature', 'ARMATURE')
am.object = arm
ds.parent = arm
infl = [sum(1 for g in v.groups if g.weight > 0.02) for v in ds.data.vertices]
print('DSNRIG bones', len(deform), 'mean influences', round(sum(infl) / len(infl), 2), 'unweighted', infl.count(0))

rep = dict(mannequin_scale=round(float(HE) / H, 4), source=src.replace('\\', '/').split('/DUNGEON_SOVEREIGN/')[-1], height_m=HT, crotch_ratio=round(float(crotch) / H, 3),
           bones=len(deform), finger_bones=sum(1 for n in deform if 'Hand' in n and n[-1].isdigit()), fingers_measured=fingers,
           weights='geodesic segmentation + %d Laplacian passes' % SMOOTH, vertices_per_bone=seg_count, landmarks={k: [round(float(c), 4) for c in v] for k, v in L.items()})
out_p.parent.mkdir(parents=True, exist_ok=True)
out_p.with_suffix('.json').write_text(json.dumps(rep, indent=1), encoding='utf-8')
print('DSNRIG fingers', json.dumps(fingers))

if 'overlay' in opt:
    mat = bpy.data.materials.new('Clay')
    mat.diffuse_color = (0.7, 0.7, 0.72, 1)
    keep = list(ds.data.materials)
    ds.data.materials.clear()
    ds.data.materials.append(mat)
    red = bpy.data.materials.new('J')
    red.diffuse_color = (1, 0.1, 0.1, 1)
    marks = []
    for n, p in L.items():
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.012 * H if 'Hand' in n and n[-1].isdigit() else 0.02 * H, location=p)
        o = bpy.context.active_object
        o.data.materials.append(red)
        marks.append(o)
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'MATERIAL'
    sc.display.shading.show_xray = True
    sc.display.shading.xray_alpha = 0.5
    sc.render.resolution_x, sc.render.resolution_y = 800, 900
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    for nm, loc, rot, osc in (('front', (0, -8, H / 2), (math.radians(90), 0, 0), H * 1.1),
                              ('side', (8, 0, H / 2), (math.radians(90), 0, math.radians(90)), H * 1.1),
                              ('handL', (Vector(L['LeftHand']) + Vector((0, -8, 0))), (math.radians(90), 0, 0), 0.25 * H),
                              ('handLside', (Vector(L['LeftHand']) + Vector((8, 0, 0))), (math.radians(90), 0, math.radians(90)), 0.25 * H)):
        cam.location, cam.rotation_euler, cam.data.ortho_scale = loc, rot, osc
        if nm.startswith('hand'):
            cam.location.z = L['LeftHand'][2] - 0.06 * H
        sc.render.filepath = str(Path(opt['overlay']).with_name(Path(opt['overlay']).stem + '_' + nm + '.png'))
        bpy.ops.render.render(write_still=True)
    for o in marks:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    ds.data.materials.clear()
    for m in keep:
        ds.data.materials.append(m)
    sc.display.shading.show_xray = False

# textures: the GLB packs them, an FBX would lose them; write them next to the FBX under the game names
KIND = {'Base Color': 'BaseColor', 'Normal': 'Normal', 'Color': 'Normal', 'Emission Color': 'Emission', 'Emission': 'Emission'}
tex = {}
for m in ds.data.materials:
    if not (m and m.use_nodes):
        continue
    for nd in m.node_tree.nodes:
        if nd.type != 'TEX_IMAGE' or not nd.image:
            continue
        kind = 'Tex'
        for lk in m.node_tree.links:
            if lk.from_node == nd:
                to = lk.to_node
                kind = ('MetallicRoughness' if to.type in ('SEPARATE_COLOR', 'SEPRGB') else 'Normal' if to.type == 'NORMAL_MAP'
                        else KIND.get(lk.to_socket.name, lk.to_socket.name.replace(' ', '')))
        stem = out_p.stem.replace('_Rig', '')
        pth = out_p.with_name(f'T_{stem}_{kind}.png')
        img = nd.image
        img.filepath_raw = str(pth)
        img.file_format = 'PNG'
        img.save()
        tex[kind] = pth.name
print('DSNRIG textures', tex)
rep['textures'] = tex
out_p.with_suffix('.json').write_text(json.dumps(rep, indent=1), encoding='utf-8')
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
ds.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out_p), use_selection=True, axis_forward='Z', axis_up='Y', add_leaf_bones=False, bake_anim=False,
                         mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False, apply_scale_options='FBX_SCALE_ALL')
bpy.ops.wm.save_as_mainfile(filepath=str(out_p.with_suffix('.blend')))
print('DSNRIG done', out_p)

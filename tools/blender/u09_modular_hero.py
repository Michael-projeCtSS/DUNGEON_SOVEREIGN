"""U09 CP024 · Modular hero from a fused Meshy outfit + a Meshy underlayer body (GD CP023 P0: real equipment separation).

blender -b --factory-startup --python tools/blender/u09_modular_hero.py -- <outfit.fbx> <body.fbx> <out dir> <stage>
  stage = labels : retarget + part labels, diagnostic renders only
          build  : full build -> <out>/SK_<ID>_MOD.fbx + renders + parts.json

Pipeline (Blender only, no paid services):
 1. Both FBX share the Meshy/Mixamo skeleton. The outfit mesh is retargeted to the body's proportions per bone
    (minimal rotation of the bone direction + stretch along the bone; no roll, so nothing twists).
 2. Every outfit vertex gets a part label from its dominant bone and its signed distance to the body surface
    (plates stand off the body, mail and cloth lie on it). The outfit head is dropped: the body carries the head.
 3. Each part becomes its own mesh. Rigid metal parts get uniform per-piece weights (the piece moves as one plate);
    soft parts (mail, cloth) take the body weights by data transfer; gauntlets and sabatons keep the outfit weights.
 4. Fit: part vertices inside the body (or closer than GAP) are pushed out along the body normal; rigid plates get
    thickness (Solidify) so the open edges read as metal.
 5. Body regions covered by each part are tagged as their own material slot BODY__<part> (one submesh each), so the
    game hides exactly the skin under the equipped pieces (ModularOutfit in Unity).
 6. The body beard becomes its own mesh skinned to Head/Neck.
"""
import bpy, bmesh, sys, json, math
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
OUTFIT, BODY, OUT, STAGE = argv[0], argv[1], Path(argv[2]).resolve(), argv[3]
ID = argv[4] if len(argv) > 4 else 'HERO_TANK_B'
OUT.mkdir(parents=True, exist_ok=True)
GAP = 0.006            # minimum clearance part -> skin (m)
R = 'mixamorig:'


def load(path, tag):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == 'ARMATURE'); mesh = next(o for o in new if o.type == 'MESH')
    arm.name, mesh.name = tag + '_ARM', tag + '_MESH'
    return arm, mesh


bpy.ops.wm.read_factory_settings(use_empty=True)
BA, BM = load(BODY, 'BODY')
TA, TM = load(OUTFIT, 'OUTFIT')
# weld the UV-seam splits first (UVs are per loop, so they survive): decimating a split mesh tears the seams into spikes
_bm = bmesh.new(); _bm.from_mesh(TM.data); _nv = len(_bm.verts)
bmesh.ops.remove_doubles(_bm, verts=_bm.verts, dist=1e-5); _bm.to_mesh(TM.data); _bm.free(); TM.data.update()
print('WELD verts', _nv, '->', len(TM.data.vertices))
dec = TM.modifiers.new('DEC', 'DECIMATE'); dec.ratio = 0.5; dec.use_collapse_triangulate = True
bpy.context.view_layer.objects.active = TM
for m in list(TM.modifiers):
    if m.type == 'ARMATURE': TM.modifiers.move(TM.modifiers.find(m.name), len(TM.modifiers) - 1)
bpy.ops.object.modifier_apply(modifier='DEC')
bpy.context.view_layer.update()


def joints(arm):
    return {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}


JB, JT = joints(BA), joints(TA)


def bone_map(name):
    """outfit-rest -> body-rest affine map of one bone: rotate the bone direction onto the body's, stretch along it."""
    th, tt = JT[name]; bh, bt = JB[name]
    dt, db = (tt - th), (bt - bh)
    lt, lb = max(dt.length, 1e-5), max(db.length, 1e-5)
    rot = dt.normalized().rotation_difference(db.normalized()).to_matrix().to_4x4()
    u = dt.normalized()
    S = Matrix.Identity(4)
    k = lb / lt
    for i in range(3):
        for j in range(3):
            S[i][j] += (k - 1) * u[i] * u[j]
    return Matrix.Translation(bh) @ rot @ S @ Matrix.Translation(-th)


maps = {n: bone_map(n) for n in JT if n in JB}
# 1. retarget the outfit mesh (world space, rest pose)
mw = TM.matrix_world.copy(); mwi = mw.inverted()
gname = {g.index: g.name for g in TM.vertex_groups}
dom = []
for v in TM.data.vertices:
    ws = [(gname[g.group], g.weight) for g in v.groups if g.weight > 0 and gname[g.group] in maps]
    tot = sum(w for _, w in ws)
    p = mw @ v.co
    if tot <= 0:
        dom.append(''); continue
    q = Vector((0, 0, 0))
    for n, w in ws:
        q += (maps[n] @ p) * (w / tot)
    v.co = mwi @ q
    dom.append(max(ws, key=lambda x: x[1])[0])
TM.data.update()
bpy.context.view_layer.update()

# body BVH (world)
dg = bpy.context.evaluated_depsgraph_get()
bme = bmesh.new(); bme.from_object(BM, dg); bme.transform(BM.matrix_world); bme.normal_update()
bvh = BVHTree.FromBMesh(bme)


def sdist(p):
    loc, nrm, idx, d = bvh.find_nearest(p)
    if loc is None: return 9.0, Vector((0, 0, 1)), None
    s = (p - loc).dot(nrm)
    return (d if s >= 0 else -d), nrm, loc


def fam(n):
    n = n.replace(R, '')
    if n.startswith(('Neck', 'Head', 'headfront')): return 'head'
    for side in ('Left', 'Right'):
        s = side[0]
        if n == side + 'Shoulder': return 'sh' + s
        if n == side + 'Arm': return 'ua' + s
        if n == side + 'ForeArm': return 'fa' + s
        if n.startswith(side + 'Hand'): return 'ha' + s
        if n == side + 'UpLeg': return 'th' + s
        if n == side + 'Leg': return 'sn' + s
        if n.startswith((side + 'Foot', side + 'Toe')): return 'ft' + s
    if n.startswith('Spine'): return 'sp'
    if n == 'Hips': return 'hp'
    return '?'


J = {n.replace(R, ''): JB[n][0] for n in JB}
hipZ = J['Hips'].z
kneeZ = (J['LeftLeg'].z + J['RightLeg'].z) / 2
tassetZ = hipZ - 0.62 * (hipZ - kneeZ)       # lower edge of the tassets (ref: ~60 % hip -> knee)
headCut = J['Neck'].z + 0.30 * (J['Head'].z - J['Neck'].z)
print('JOINTS', {k: tuple(round(c, 3) for c in J[k]) for k in ('LeftShoulder', 'LeftArm', 'LeftForeArm', 'LeftHand', 'Neck', 'Spine2')})



def pauldron(p, d, f=''):
    """shoulder dome around the arm joint (geometric, not bone-dominance): lateral of ~11 cm inside the joint,
    up to 65 % of the upper arm; the upper half or the outer shell (> 5 cm off the body). The armpit / underside
    close to the body stays MAIL."""
    side = 'Left' if p.x * J['LeftArm'].x > 0 else 'Right'
    a, b = J[side + 'Arm'], J[side + 'ForeArm']
    sg = 1.0 if a.x > 0 else -1.0
    dv = p - a
    if dv.x * sg < -0.11 or dv.length > 0.30: return False
    ax = (b - a); L = ax.length; t = dv.dot(ax.normalized())
    if t > 0.65 * L: return False
    if f in ('faL', 'faR') and d < 0.05: return False
    return dv.z > -0.03 or d > 0.05


labels, dist = [], []
for i, v in enumerate(TM.data.vertices):
    p = mw @ v.co
    d, _, _ = sdist(p); dist.append(d)
    f = fam(dom[i]); s = f[-1] if f[-1] in 'LR' else ''
    if f == 'head':
        lab = 'HEAD' if p.z > headCut else 'CUIRASS'
    elif f in ('shL', 'shR', 'uaL', 'uaR', 'sp', 'faL', 'faR') and pauldron(p, d, f):
        lab = 'PAULDRON_' + ('L' if p.x * J['LeftArm'].x > 0 else 'R')
    elif f in ('shL', 'shR'): lab = 'CUIRASS'
    elif f in ('uaL', 'uaR'): lab = 'MAIL_' + s
    elif f in ('faL', 'faR'): lab = 'BRACER_' + s
    elif f in ('haL', 'haR'): lab = 'GAUNTLET_' + s
    elif f == 'sp': lab = 'CUIRASS'
    elif f == 'hp': lab = 'BELT_TASSETS'
    elif f in ('thL', 'thR'):
        lab = 'BELT_TASSETS' if (p.z > tassetZ and d > 0.018) or p.z > hipZ - 0.05 else ('GREAVE_' + s if p.z < kneeZ + 0.09 else 'CUISSES')
    elif f in ('snL', 'snR'): lab = 'GREAVE_' + s
    elif f in ('ftL', 'ftR'): lab = 'SABATON_' + s
    else: lab = 'CUIRASS'
    labels.append(lab)

if STAGE == 'labels':
    np.save(str(OUT / 'raw_labels.npy'), np.array(labels)); np.save(str(OUT / 'dom.npy'), np.array(dom))
    np.save(str(OUT / 'pos.npy'), np.array([tuple(mw @ v.co) for v in TM.data.vertices]))
# majority smoothing over the mesh: clean seams between pieces (per-vertex rules leave jagged borders)
adj = [[] for _ in TM.data.vertices]
for e in TM.data.edges:
    a, b = e.vertices; adj[a].append(b); adj[b].append(a)
# Meshy meshes are split at UV seams: weld coincident vertices in the adjacency graph,
# otherwise the cuirass breaks into small islands that the island merge relabels
from mathutils import kdtree
_kd = kdtree.KDTree(len(TM.data.vertices))
_wp = [mw @ v.co for v in TM.data.vertices]
for i, p_ in enumerate(_wp): _kd.insert(p_, i)
_kd.balance()
_welds = 0
for i, p_ in enumerate(_wp):
    for _, j, _ in _kd.find_range(p_, 0.0015):
        if j != i and j not in adj[i]: adj[i].append(j); _welds += 1
print('WELD_EDGES', _welds)
for _ in range(6):
    new = labels[:]
    for i, nb in enumerate(adj):
        if labels[i] == 'HEAD' or not nb: continue
        ls = [labels[j] for j in nb if labels[j] != 'HEAD'] + [labels[i]]
        best = max(set(ls), key=ls.count)
        if ls.count(best) > ls.count(labels[i]): new[i] = best
    labels = new
# merge small islands of a label into the surrounding label (stray holes / specks)
from collections import deque
seen = [False] * len(labels)
_merged = []
for i0 in range(len(labels)):
    if seen[i0]: continue
    lab0 = labels[i0]; comp = []; q = deque([i0]); seen[i0] = True
    while q:
        i = q.popleft(); comp.append(i)
        for j in adj[i]:
            if not seen[j] and labels[j] == lab0: seen[j] = True; q.append(j)
    if len(comp) < 250 and lab0 != 'HEAD':
        nb = [labels[j] for i in comp for j in adj[i] if labels[j] != lab0]
        if nb:
            rep = max(set(nb), key=nb.count)
            _merged.append((lab0, rep, len(comp)))
            for i in comp: labels[i] = rep
print('MERGED', len(_merged), sum(m[2] for m in _merged), sorted(_merged, key=lambda m: -m[2])[:8])


# pauldron / cuirass boundary along the gold trim: Meshy fuses the dome and the cuirass into one surface, so a
# geometric rule leaves ragged enamel shards on the cuirass. Grow the dome from its outer half through
# non-gold vertices; the gold trim (metallic map) of the cuirass collar is the barrier.
def outfit_metal():
    for m in TM.data.materials:
        if m and m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image and 'metal' in n.image.name.lower(): return n.image
    return None


_mimg = outfit_metal()
if _mimg is not None:
    _W, _H = _mimg.size; _px = np.array(_mimg.pixels[:]).reshape(_H, _W, _mimg.channels)[:, :, 0]
    _uv = TM.data.uv_layers.active.data
    _met = np.zeros(len(TM.data.vertices)); _cnt = np.zeros(len(TM.data.vertices))
    for l in TM.data.loops:
        u, v = _uv[l.index].uv
        _met[l.vertex_index] += _px[min(_H - 1, max(0, int(v % 1 * _H))), min(_W - 1, max(0, int(u % 1 * _W)))]; _cnt[l.vertex_index] += 1
    gold = (_met / np.maximum(_cnt, 1)) > 0.5
    print('GOLD share', round(float(gold.mean()), 3))
    for S, side in (('L', 'Left'), ('R', 'Right')):
        a, b = J[side + 'Arm'], J[side + 'ForeArm']; sg = 1.0 if a.x > 0 else -1.0
        axn = (b - a).normalized(); Lr = (b - a).length
        zone = set()
        for i, p_ in enumerate(_wp):
            if labels[i] not in ('PAULDRON_' + S, 'CUIRASS', 'MAIL_' + S): continue
            dv = p_ - a
            lat = (p_.x - a.x) * sg
            if lat > -0.13 and dv.length < 0.32 and dv.dot(axn) < 0.65 * Lr and (lat > 0.05 or dv.z > -0.12): zone.add(i)
        seeds = [i for i in zone if labels[i] == 'PAULDRON_' + S and (_wp[i].x - a.x) * sg > 0.0 and not gold[i]]
        grown = set(seeds); q = deque(seeds)
        while q:
            i = q.popleft()
            for j in adj[i]:
                if j in grown or j not in zone: continue
                if gold[j] and (_wp[j].x - a.x) * sg < -0.06: continue      # collar trim = barrier
                grown.add(j); q.append(j)
        moved = 0
        for i in zone:
            new_l = 'PAULDRON_' + S if i in grown else (labels[i] if labels[i] != 'PAULDRON_' + S else
                    ('MAIL_' + S if fam(dom[i]) in ('ua' + S, 'fa' + S) else 'CUIRASS'))
            if new_l != labels[i]: labels[i] = new_l; moved += 1
        print('TRIM_CUT', S, 'zone', len(zone), 'seeds', len(seeds), 'grown', len(grown), 'relabelled', moved)
PARTS = sorted(set(labels) - {'HEAD'})
COL = {}
for k, n in enumerate(PARTS + ['HEAD']):
    h = (k * 0.618034) % 1.0
    import colorsys
    COL[n] = colorsys.hsv_to_rgb(h, 0.75, 0.95) if n != 'HEAD' else (0.05, 0.05, 0.05)
stats = {n: labels.count(n) for n in PARTS + ['HEAD']}
print('LABELS ' + json.dumps(stats))
np.save(str(OUT / 'labels.npy'), np.array([PARTS.index(l) if l in PARTS else -1 for l in labels]))
np.save(str(OUT / 'dist.npy'), np.array(dist))


def render(prefix, objs, views=('front', 'back', 'side', 'q3')):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'VERTEX'
    sc.render.resolution_x, sc.render.resolution_y = 900, 1100
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o not in objs
    cam = bpy.data.objects.get('CAM') or bpy.data.objects.new('CAM', bpy.data.cameras.new('CAM'))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.95
    c = Vector((0, 0, 0.82))
    for v in views:
        ang = {'front': 0, 'back': math.pi, 'side': math.pi / 2, 'q3': math.pi / 4}[v]
        d = Vector((math.sin(ang), -math.cos(ang), 0))
        cam.location = c + d * 6; cam.rotation_euler = (math.pi / 2, 0, ang)
        sc.render.filepath = str(OUT / f'{prefix}_{v}.png'); bpy.ops.render.render(write_still=True)


def paint(obj, colfn):
    ca = obj.data.color_attributes.get('C') or obj.data.color_attributes.new('C', 'FLOAT_COLOR', 'POINT')
    for i in range(len(obj.data.vertices)):
        c = colfn(i); ca.data[i].color = (c[0], c[1], c[2], 1)
    obj.data.color_attributes.active_color = ca


if STAGE == 'labels':
    paint(TM, lambda i: COL[labels[i]])
    paint(BM, lambda i: (0.55, 0.55, 0.55))
    render('labels', [TM])
    render('overlay', [TM, BM])
    # interpenetration view: outfit vertices inside the body in red
    paint(TM, lambda i: (1, 0, 0) if dist[i] < 0 else (0.85, 0.85, 0.85))
    render('inside', [TM])
    print('DONE labels')
    sys.exit(0)

# ============================================================== build
import colorsys
RIGID = {  # uniform per-piece weights (bone-name suffix -> weight); None = keep / transfer
    'PAULDRON_L': {'LeftShoulder': 0.55, 'LeftArm': 0.45}, 'PAULDRON_R': {'RightShoulder': 0.55, 'RightArm': 0.45},
    'CUIRASS': {'Spine1': 0.3, 'Spine2': 0.7},
    'BRACER_L': {'LeftForeArm': 1.0}, 'BRACER_R': {'RightForeArm': 1.0},
}
KEEP = {'GAUNTLET_L', 'GAUNTLET_R', 'SABATON_L', 'SABATON_R'}        # outfit weights (hands, feet)
SOFT = {'MAIL_L', 'MAIL_R', 'CUISSES'}
DECIMATE = {'GAUNTLET_L': 0.6, 'GAUNTLET_R': 0.6, 'PAULDRON_L': 0.6, 'PAULDRON_R': 0.6, 'MAIL_L': 0.6, 'MAIL_R': 0.6}   # default 0.45                              # body weights by data transfer
METAL = set(RIGID) | {'GREAVE_L', 'GREAVE_R', 'BELT_TASSETS', 'GAUNTLET_L', 'GAUNTLET_R', 'SABATON_L', 'SABATON_R'}

# face -> part by majority of its vertex labels
fl = []
for poly in TM.data.polygons:
    ls = [labels[i] for i in poly.vertices]
    fl.append(max(set(ls), key=ls.count))
# face islands: a piece must not carry slivers / small detached shards along a cut (backface-culled in Unity they read
# as broken glass). Face components (edge adjacency) under 40 faces join the neighbouring part sharing most edges;
# a face whose edge neighbours mostly belong to one other part (a spur on the cut line) follows them.
_ef = {}
for poly in TM.data.polygons:
    for ek in poly.edge_keys: _ef.setdefault(ek, []).append(poly.index)
fadj = [[] for _ in TM.data.polygons]
for fs in _ef.values():
    for a_ in fs:
        for b_ in fs:
            if a_ != b_: fadj[a_].append(b_)
for _ in range(2):
    nf = fl[:]
    for i, nb in enumerate(fadj):
        if not nb or fl[i] == 'HEAD': continue
        other = [fl[j] for j in nb if fl[j] != fl[i] and fl[j] != 'HEAD']
        if len(other) >= 2 and len(other) > len(nb) / 2: nf[i] = max(set(other), key=other.count)
    fl = nf
seenf = [False] * len(fl); _fm = 0
for i0 in range(len(fl)):
    if seenf[i0] or fl[i0] == 'HEAD': continue
    lab0 = fl[i0]; comp = []; q = deque([i0]); seenf[i0] = True
    while q:
        i = q.popleft(); comp.append(i)
        for j in fadj[i]:
            if not seenf[j] and fl[j] == lab0: seenf[j] = True; q.append(j)
    if len(comp) < 40:
        nb = [fl[j] for i in comp for j in fadj[i] if fl[j] != lab0 and fl[j] != 'HEAD']
        if nb:
            rep = max(set(nb), key=nb.count)
            for i in comp: fl[i] = rep
            _fm += len(comp)
print('FACE_ISLANDS merged faces', _fm)


def body_image(obj):
    for m in obj.data.materials:
        if m and m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image and any(k in n.image.name.lower() for k in ('base', 'albedo', 'diffuse', 'color')): return n.image
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image: return n.image
    return None


def vert_colors(obj, img):
    W, H = img.size; px = np.array(img.pixels[:]).reshape(H, W, img.channels)[:, :, :3]
    uv = obj.data.uv_layers.active.data
    col = np.zeros((len(obj.data.vertices), 3)); cnt = np.zeros(len(obj.data.vertices))
    for l in obj.data.loops:
        u, v = uv[l.index].uv
        col[l.vertex_index] += px[min(H - 1, max(0, int(v % 1 * H))), min(W - 1, max(0, int(u % 1 * W)))]; cnt[l.vertex_index] += 1
    return col / np.maximum(cnt, 1)[:, None]


DEBRIS = {}


def split_part(name):
    bpy.ops.object.select_all(action='DESELECT')
    ob = TM.copy(); ob.data = TM.data.copy(); ob.name = 'SK_' + ID + '_' + name; bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if fl[f.index] != name], context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context='VERTS')
    # floating debris: geometric islands under 12 faces (decimation leftovers) are removed
    bm.faces.ensure_lookup_table(); seen_ = set(); junk = []
    for f0 in bm.faces:
        if f0.index in seen_: continue
        comp = [f0]; seen_.add(f0.index); k = 0
        while k < len(comp):
            for e in comp[k].edges:
                for f in e.link_faces:
                    if f.index not in seen_: seen_.add(f.index); comp.append(f)
            k += 1
        if len(comp) < 12: junk += comp
    if junk:
        bmesh.ops.delete(bm, geom=junk, context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(ob.data); bm.free(); ob.data.update()
    DEBRIS[name] = len(junk)
    return ob


def set_weights(ob, table):
    ob.vertex_groups.clear()
    allv = list(range(len(ob.data.vertices)))
    for bone, w in table.items():
        g = ob.vertex_groups.new(name=R + bone); g.add(allv, w, 'REPLACE')


def transfer_from_body(ob):
    ob.vertex_groups.clear()
    for g in BM.vertex_groups: ob.vertex_groups.new(name=g.name)
    mod = ob.modifiers.new('DT', 'DATA_TRANSFER'); mod.object = BM; mod.use_vert_data = True
    mod.data_types_verts = {'VGROUP_WEIGHTS'}; mod.vert_mapping = 'POLYINTERP_NEAREST'
    mod.layers_vgroup_select_src = 'ALL'; mod.layers_vgroup_select_dst = 'NAME'
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=mod.name)


def push_out(ob, limit=0.012):
    """part vertices inside the skin (or closer than GAP) move out along the body normal, up to `limit` deep;
    deeper ones stay (the body there is hidden while the part is worn)."""
    n = 0
    for v in ob.data.vertices:
        p = ob.matrix_world @ v.co; d, nrm, loc = sdist(p)
        if loc is not None and -limit < d < GAP:
            v.co = ob.matrix_world.inverted() @ (loc + nrm * GAP); n += 1
    ob.data.update(); return n


parts, info = {}, {}
for name in PARTS:
    ob = split_part(name)
    moved = push_out(ob)
    if name in RIGID: set_weights(ob, RIGID[name])
    elif name in SOFT: transfer_from_body(ob)
    elif name == 'BELT_TASSETS':
        ob.vertex_groups.clear(); gH = ob.vertex_groups.new(name=R + 'Hips')
        gL = ob.vertex_groups.new(name=R + 'LeftUpLeg'); gR = ob.vertex_groups.new(name=R + 'RightUpLeg')
        beltZ = hipZ - 0.04
        for v in ob.data.vertices:
            p = ob.matrix_world @ v.co; t = min(1, max(0, (beltZ - p.z) / max(beltZ - tassetZ, 1e-3)))
            w = 0.45 * t * t
            gH.add([v.index], 1 - w, 'REPLACE'); (gL if p.x * J['LeftArm'].x > 0 else gR).add([v.index], w, 'REPLACE')
    elif name.startswith('GREAVE_'):
        side = 'Left' if name.endswith('L') else 'Right'
        ob.vertex_groups.clear(); gU = ob.vertex_groups.new(name=R + side + 'UpLeg'); gS = ob.vertex_groups.new(name=R + side + 'Leg')
        for v in ob.data.vertices:
            p = ob.matrix_world @ v.co; up = 0.5 if p.z > kneeZ - 0.05 else 0.0
            gU.add([v.index], up, 'REPLACE'); gS.add([v.index], 1 - up, 'REPLACE')
    # KEEP: outfit weights retained (same mixamo names as the body skeleton)
    if name in METAL:
        sol = ob.modifiers.new('SOL', 'SOLIDIFY'); sol.thickness = 0.004; sol.offset = -1; sol.use_rim = True; sol.use_rim_only = True
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=sol.name)
    for m in list(ob.modifiers):
        if m.type == 'ARMATURE': ob.modifiers.remove(m)
    mwo = ob.matrix_world.copy(); ob.parent = BA; ob.matrix_world = mwo
    am = ob.modifiers.new('Armature', 'ARMATURE'); am.object = BA
    parts[name] = ob
    info[name] = dict(verts=len(ob.data.vertices), tris=sum(len(f.vertices) - 2 for f in ob.data.polygons), pushed=moved,
                      rig='rigid uniform' if name in RIGID else 'outfit weights' if name in KEEP else 'body transfer' if name in SOFT else 'hinged plates',
                      metal=name in METAL)
    print('PART', name, json.dumps(info[name]))

# ---- body: beard, jaw, eyes, coverage mask
img = body_image(BM); colB = vert_colors(BM, img) if img else None
Hd, Ht, Nk = J['Head'], J['HeadTop_End'], J['Neck']
hl = Ht.z - Hd.z
fwd = -1.0 if (J['headfront'].y if 'headfront' in J else Hd.y - 0.1) < Hd.y else 1.0   # face direction along Y
mouthZ = Hd.z + 0.30 * hl
beard = set()
for v in BM.data.vertices:
    p = BM.matrix_world @ v.co
    if not (Nk.z - 0.04 < p.z < mouthZ + 0.03): continue
    if (p.y - Hd.y) * fwd < 0.015: continue
    if abs(p.x - Hd.x) > 0.11: continue
    r, g, b = colB[v.index] if colB is not None else (0.3, 0.2, 0.1)
    h, s_, val = colorsys.rgb_to_hsv(r, g, b)
    if val < 0.42 and s_ > 0.2: beard.add(v.index)
# close the selection: faces with >= 2 beard vertices
bmb = bmesh.new(); bmb.from_mesh(BM.data); bmb.faces.ensure_lookup_table()
bface = [f.index for f in bmb.faces if sum(1 for v in f.verts if v.index in beard) >= 2]
bmb.free()
print('BEARD faces', len(bface))
# beard mesh = copy of those faces, 2 mm out; body faces under it sink 6 mm (covered skin)
BR = BM.copy(); BR.data = BM.data.copy(); BR.name = 'SK_' + ID + '_BEARD'; bpy.context.scene.collection.objects.link(BR)
bm = bmesh.new(); bm.from_mesh(BR.data); bm.faces.ensure_lookup_table(); keep = set(bface)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
bm.normal_update()
for v in bm.verts: v.co += v.normal * 0.002
bm.to_mesh(BR.data); bm.free()
bm = bmesh.new(); bm.from_mesh(BM.data); bm.verts.ensure_lookup_table(); bm.normal_update()
under = {i for f in bface for i in BM.data.polygons[f].vertices}
for i in under: bm.verts[i].co -= bm.verts[i].normal * 0.006
bm.to_mesh(BM.data); bm.free()

# jaw + eye bones
bpy.context.view_layer.objects.active = BA; bpy.ops.object.mode_set(mode='EDIT')
eb = BA.data.edit_bones; inv = BA.matrix_world.inverted()
head_eb = eb[R + 'Head']
jaw = eb.new(R + 'Jaw'); jaw.parent = head_eb
piv = Vector((Hd.x, Hd.y - fwd * 0.005, Hd.z + 0.36 * hl)); chin = Vector((Hd.x, Hd.y + fwd * 0.55 * hl, Hd.z + 0.02 * hl))
jaw.head, jaw.tail = inv @ piv, inv @ chin
for side, sx in (('Left', 1), ('Right', -1)):
    e = eb.new(R + side + 'Eye'); e.parent = head_eb
    ep = Vector((Hd.x + sx * abs(J['LeftArm'].x) / abs(J['LeftArm'].x) * 0.033 * (hl / 0.2), Hd.y + fwd * 0.38 * hl, Hd.z + 0.62 * hl))
    e.head, e.tail = inv @ ep, inv @ (ep + Vector((0, fwd * 0.03, 0)))
bpy.ops.object.mode_set(mode='OBJECT')
gJ = BM.vertex_groups.new(name=R + 'Jaw'); gHd = BM.vertex_groups.get(R + 'Head')
jawn = 0
for v in BM.data.vertices:
    p = BM.matrix_world @ v.co
    if (p.y - Hd.y) * fwd < 0.01 or abs(p.x - Hd.x) > 0.09 or p.z < Nk.z: continue
    t = min(1, max(0, (mouthZ - p.z) / 0.05)) * min(1, max(0, ((p.y - Hd.y) * fwd - 0.01) / 0.04))
    if t <= 0: continue
    hw = 0
    for g in v.groups:
        if gHd and g.group == gHd.index: hw = g.weight
    if hw <= 0: continue
    gJ.add([v.index], hw * t, 'REPLACE'); gHd.add([v.index], hw * (1 - t), 'REPLACE'); jawn += 1
BR.vertex_groups.clear(); a = list(range(len(BR.data.vertices)))
BR.vertex_groups.new(name=R + 'Jaw').add(a, 0.8, 'REPLACE'); BR.vertex_groups.new(name=R + 'Head').add(a, 0.2, 'REPLACE')
BR.parent = BA
print('JAW verts', jawn)

# coverage mask: every body face covered by a part goes to material slot BODY__<part>
pbvh = {}
for name, ob in parts.items():
    b2 = bmesh.new(); b2.from_mesh(ob.data); b2.transform(ob.matrix_world)
    pbvh[name] = BVHTree.FromBMesh(b2); b2.free()
bodymat = BM.data.materials[0]
slots = {'BODY': 0}
for name in PARTS:
    m = bodymat.copy(); m.name = 'BODY__' + name; BM.data.materials.append(m); slots[name] = len(BM.data.materials) - 1
bodymat.name = 'M_' + ID + '_BODY'
cover = {}
for poly in BM.data.polygons:
    c = BM.matrix_world @ poly.center; n = (BM.matrix_world.to_3x3() @ poly.normal).normalized()
    best = None; bd = 0.06
    for name, t in pbvh.items():
        hit = t.ray_cast(c - n * 0.01, n, bd)                     # part outside the skin
        if hit[0] is not None and hit[3] < bd: best, bd = name, hit[3]
        back = t.ray_cast(c + n * 0.002, -n, 0.05)                 # skin poking out through the part
        if back[0] is not None and back[3] < min(bd, 0.05): best, bd = name, back[3]
    if best: poly.material_index = slots[best]; cover[best] = cover.get(best, 0) + 1
# erode the hidden regions by 3 face rings: in motion the skin slides relative to rigid plates (shoulder under the
# cuirass strap, deltoid under the pauldron); a mask cut flush with the plate edge opens jagged holes into the body.
# The kept margin stays under the plate (parts sit >= GAP outside the skin in the rest pose).
_bef = {}
for poly in BM.data.polygons:
    for ek in poly.edge_keys: _bef.setdefault(ek, []).append(poly.index)
_badj = [set() for _ in BM.data.polygons]
for fs in _bef.values():
    for a_ in fs:
        _badj[a_].update(f for f in fs if f != a_)
_mi = [p.material_index for p in BM.data.polygons]; _er = 0
for _ in range(3):
    _new = _mi[:]
    for i, m_ in enumerate(_mi):
        if m_ and any(_mi[j] == 0 for j in _badj[i]): _new[i] = 0; _er += 1
    _mi = _new
for i, p in enumerate(BM.data.polygons): p.material_index = _mi[i]
inv = {v: k for k, v in slots.items()}
cover = {}
for m_ in _mi:
    if m_: cover[inv[m_]] = cover.get(inv[m_], 0) + 1
print('MASK_ERODED faces', _er)
print('COVER ' + json.dumps(cover))
print('DEBRIS ' + json.dumps(DEBRIS))
# body slot signatures: Unity orders submeshes by first use in the FBX, not by slot index, so the importer matches
# submeshes by triangle count (and side for _L/_R pieces); counts are triangles after triangulation
SLOTS = []
for k, m in enumerate(BM.data.materials):
    ps = [p for p in BM.data.polygons if p.material_index == k]
    if not ps: continue
    cx = sum((BM.matrix_world @ p.center).x for p in ps) / len(ps)
    SLOTS.append(dict(slot=m.name if k else 'BODY', tris=sum(len(p.vertices) - 2 for p in ps), cx=round(cx, 4),
                      first_poly=min(p.index for p in ps)))
print('SLOTS ' + json.dumps(SLOTS))

# materials: outfit parts share the outfit material
om = TM.data.materials[0]; om.name = 'M_' + ID + '_ARMOR'
BM.name = 'SK_' + ID + '_BODY'; BR.data.materials.clear(); BR.data.materials.append(bodymat)
bpy.data.objects.remove(TM); bpy.data.objects.remove(TA)
BA.name = 'Armature'

# save textures next to the FBX, named per material and role, with Unity's packed MetallicSmoothness
# (R = metallic, A = 1 - roughness)
def mat_images(mat):
    roles = {}
    for n in mat.node_tree.nodes:
        if n.type != 'TEX_IMAGE' or not n.image: continue
        k = n.image.name.lower()
        role = 'BaseColor' if ('base' in k or 'color' in k or 'albedo' in k) else 'Normal' if 'normal' in k else \
               'Metallic' if 'metal' in k else 'Roughness' if 'rough' in k else None
        if role: roles[role] = n.image
    return roles


TEX = {}
for tag, mat in (('BODY', bodymat), ('ARMOR', om)):
    ims = mat_images(mat); TEX[tag] = {}
    for role in ('BaseColor', 'Normal'):
        if role in ims:
            p = OUT / f'T_{ID}_{tag}_{role}.png'; im = ims[role]; im.filepath_raw = str(p); im.file_format = 'PNG'; im.save()
            TEX[tag][role] = p.name
    if 'Metallic' in ims or 'Roughness' in ims:
        ref = ims.get('Metallic') or ims.get('Roughness'); W_, H_ = ref.size
        def chan(im):
            if im is None: return None
            if tuple(im.size) != (W_, H_): im.scale(W_, H_)
            return np.array(im.pixels[:], dtype=np.float32).reshape(H_, W_, im.channels)[:, :, 0]
        mt = chan(ims.get('Metallic')); rg = chan(ims.get('Roughness'))
        if mt is None: mt = np.zeros((H_, W_), np.float32)
        if rg is None: rg = np.full((H_, W_), 0.5, np.float32)
        out = np.stack([mt, mt, mt, 1.0 - rg], axis=-1).astype(np.float32)
        pk = bpy.data.images.new(f'T_{ID}_{tag}_MetallicSmoothness', W_, H_, alpha=True, float_buffer=False)
        pk.colorspace_settings.name = 'Non-Color'; pk.pixels.foreach_set(out.ravel()); p = OUT / f'T_{ID}_{tag}_MetallicSmoothness.png'
        pk.filepath_raw = str(p); pk.file_format = 'PNG'; pk.save(); TEX[tag]['MetallicSmoothness'] = p.name
print('TEXTURES ' + json.dumps(TEX))

json.dump(dict(id=ID, parts=info, cover=cover, beard_faces=len(bface), jaw_verts=jawn, body_verts=len(BM.data.vertices),
               eyes='bones only (painted eyes, no eyeball mesh)', gap=GAP, textures=TEX, body_slots=SLOTS, left_x_sign=(1 if J['LeftArm'].x > 0 else -1)), open(OUT / 'parts.json', 'w'), indent=1)
bpy.ops.export_scene.fbx(filepath=str(OUT / f'SK_{ID}_MOD.fbx'), use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                         bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_armature_deform_only=False, path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / f'{ID}_MOD.blend'))


# ---- verification renders: three outfits x poses
def show(parts_on, hide_cover=True):
    for name, ob in parts.items(): ob.hide_render = name not in parts_on
    BR.hide_render = False; BM.hide_render = False
    return parts_on


def pose(kind):
    pb = BA.pose.bones
    for b in pb: b.rotation_mode = 'XYZ'; b.rotation_euler = (0, 0, 0)
    if kind == 'action':
        pb[R + 'LeftArm'].rotation_euler = (0, 0, math.radians(-60)); pb[R + 'RightArm'].rotation_euler = (math.radians(-70), 0, 0)
        pb[R + 'RightForeArm'].rotation_euler = (0, 0, math.radians(70)); pb[R + 'LeftUpLeg'].rotation_euler = (math.radians(-70), 0, 0)
        pb[R + 'LeftLeg'].rotation_euler = (math.radians(90), 0, 0); pb[R + 'Spine1'].rotation_euler = (0, math.radians(25), 0)
        pb[R + 'Head'].rotation_euler = (math.radians(25), math.radians(30), 0); pb[R + 'Jaw'].rotation_euler = (math.radians(14), 0, 0)
    bpy.context.view_layer.update()


def tex_render(prefix):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x, sc.render.resolution_y = 700, 900
    if not sc.world: sc.world = bpy.data.worlds.new('W')
    sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[1].default_value = 1.2
    if 'SUN' not in bpy.data.objects:
        sun = bpy.data.objects.new('SUN', bpy.data.lights.new('SUN', 'SUN')); sun.data.energy = 3; sun.rotation_euler = (math.radians(50), 0, math.radians(30)); sc.collection.objects.link(sun)
    cam = bpy.data.objects.get('CAM') or bpy.data.objects.new('CAM', bpy.data.cameras.new('CAM'))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.0
    for v, ang in (('front', 0), ('q3', math.pi / 4), ('back', math.pi)):
        d = Vector((math.sin(ang), fwd * math.cos(ang), 0)); cam.location = Vector((0, 0, 0.85)) + d * 6
        cam.rotation_euler = (Vector((0, 0, 0.85)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = str(OUT / f'{prefix}_{v}.png'); bpy.ops.render.render(write_still=True)


def apply_mask(on):
    """hide body faces covered by worn parts (the in-game ModularOutfit does the same per submesh)"""
    for i, m in enumerate(BM.data.materials):
        if m.name.startswith('BODY__'):
            m.blend_method = 'CLIP' if hasattr(m, 'blend_method') else None
    # simple: render hides covered faces by assigning a transparent material copy
    for name in PARTS:
        m = BM.data.materials[slots[name]]
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        if bsdf: bsdf.inputs['Alpha'].default_value = 0.0 if name in on else 1.0
        m.surface_render_method = 'DITHERED' if hasattr(m, 'surface_render_method') else m.blend_method


OUTFITS = {'naked': [], 'partial': ['CUIRASS', 'BRACER_L', 'BRACER_R', 'BELT_TASSETS', 'MAIL_L', 'MAIL_R'], 'full': PARTS}
for k, on in OUTFITS.items():
    show(on); apply_mask(on)
    for pk in ('rest', 'action'):
        pose(pk); tex_render(f'{k}_{pk}')
pose('rest')
print('DONE build')

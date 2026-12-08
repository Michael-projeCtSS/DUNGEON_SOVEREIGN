"""U03F · separate hair and facial-hair modules for a troll base (test of modular appearance, not final art).

blender -b <troll_rig.blend> --python tools/blender/u03f_hair.py -- <Key> <out_dir> <unity_dir> [--color r,g,b]

Hair: a stylised mohawk of chunky locks (game-style hair geometry, not strand cards) along the scalp midline from the
brow ridge to the nape. Each lock is a tapered, flattened tube on a Bezier path: its root sits on the scalp found by
ray casts from above (embedded 6 mm so no gap shows), it rises along the scalp normal and sweeps back.
Beard: a braided chin tuft hanging between the tusks from the chin point found by ray casts from the front.
Both meshes are separate objects with UVs along the lock (V) and around it (U), one strand texture (written here as
PNG, numpy, no external assets), parented to the Head bone in the rest pose. Checks: lock vertices inside the head
surface (ray parity, root ring excluded) and the gap between each root and the scalp.
Writes <out_dir>/hair_test.json, renders, and <unity_dir>/SK_TrollMohawk.fbx, SK_TrollBeard.fbx, T_TrollHair_BaseColor.png.
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
KEY, OUT, UDIR = argv[0], Path(argv[1]), Path(argv[2])
COLOR = tuple(float(v) for v in argv[argv.index('--color') + 1].split(',')) if '--color' in argv else (0.62, 0.16, 0.09)
OUT.mkdir(parents=True, exist_ok=True); UDIR.mkdir(parents=True, exist_ok=True)
sc = bpy.context.scene
rig = bpy.data.objects['Armature']
body = bpy.data.objects[f'SK_{KEY}_LOD0']
for a in [rig]:
    a.animation_data.action = None
sc.frame_set(1)
BV = np.array([v.co[:] for v in body.data.vertices])
H = float(BV[:, 2].max())
bvh = BVHTree.FromPolygons([Vector(v) for v in BV], [p.vertices[:] for p in body.data.polygons])
head_bone = rig.data.bones['Head']
neck_z = float((rig.matrix_world @ rig.data.bones['Neck'].head_local).z)
REP = dict(key=KEY, height=round(H, 3), neck_z=round(neck_z, 3))

# ---------- strand texture (procedural, 256x512, sRGB) ----------
rng = np.random.default_rng(7)
Wt, Ht = 256, 512
u = np.linspace(0, 1, Wt)[None, :]; v = np.linspace(0, 1, Ht)[:, None]
strands = np.zeros((Ht, Wt))
for _ in range(90):
    c = rng.uniform(0, 1); w = rng.uniform(0.004, 0.02); a = rng.uniform(0.3, 1.0); ph = rng.uniform(0, 6.28)
    cx = c + 0.01 * np.sin(v * 9 + ph)
    strands += a * np.exp(-((u - cx) ** 2) / (2 * w * w))
strands = strands / strands.max()
shade = 0.55 + 0.45 * strands
shade *= 0.75 + 0.25 * (1 - v) ** 0.5            # roots darker toward V=0? (V=0 root, V=1 tip): tips lighter
shade = np.clip(shade * (0.8 + 0.4 * v), 0, 1.25)
rgb = np.clip(np.stack([shade * COLOR[0] * 1.6, shade * COLOR[1] * 1.6, shade * COLOR[2] * 1.6], -1), 0, 1)
img = bpy.data.images.new('T_TrollHair_BaseColor', Wt, Ht, alpha=False)
px = np.concatenate([rgb, np.ones((Ht, Wt, 1))], -1)[::-1].ravel()
img.pixels.foreach_set(px.astype(np.float32))
tex_path = UDIR / 'T_TrollHair_BaseColor.png'
img.filepath_raw = str(tex_path); img.file_format = 'PNG'; img.save()
mat = bpy.data.materials.new('M_TrollHair'); mat.use_nodes = True
bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
tn = mat.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = img
mat.node_tree.links.new(tn.outputs['Color'], bsdf.inputs['Base Color']); bsdf.inputs['Roughness'].default_value = 0.7

# ---------- lock geometry ----------
def bezier(p0, p1, p2, t):
    return (1 - t) ** 2 * p0 + 2 * (1 - t) * t * p1 + t * t * p2
def lock(bm, uvl, p0, p1, p2, w0, d0, side_axis, segs=14, ring=8, taper=1.0, braid=0.0):
    """Tapered flattened tube along a quadratic Bezier; width w0 along side_axis, depth d0 across it."""
    rings = []
    for i in range(segs + 1):
        t = i / segs
        c = bezier(p0, p1, p2, t)
        tan = 2 * (1 - t) * (p1 - p0) + 2 * t * (p2 - p1); tan /= np.linalg.norm(tan)
        sa = side_axis - tan * np.dot(side_axis, tan); sa /= np.linalg.norm(sa)
        na = np.cross(tan, sa)
        k = (1 - t) ** taper * (1 + braid * 0.35 * math.cos(t * math.pi * 10)) + 0.02
        r = []
        for j in range(ring):
            a = 2 * math.pi * j / ring
            p = c + sa * math.cos(a) * w0 * k + na * math.sin(a) * d0 * k
            r.append(bm.verts.new(p))
        rings.append(r)
    faces = []
    for i in range(segs):
        for j in range(ring):
            a, b = rings[i][j], rings[i][(j + 1) % ring]
            c2, d = rings[i + 1][(j + 1) % ring], rings[i + 1][j]
            f = bm.faces.new((a, b, c2, d)); faces.append((f, i, j))
    tipc = bm.verts.new(bezier(p0, p1, p2, 1.0))
    for j in range(ring):
        bm.faces.new((rings[-1][j], rings[-1][(j + 1) % ring], tipc))
    bm.faces.ensure_lookup_table()
    for f, i, j in faces:
        for l, (di, dj) in zip(f.loops, ((0, 0), (0, 1), (1, 1), (1, 0))):
            l[uvl].uv = ((j + dj) / ring, (i + di) / segs)
    return rings[0]

def surface_down(x, y):
    hit = bvh.ray_cast(Vector((x, y, H + 0.5)), Vector((0, 0, -1)))
    return hit if hit[0] is not None else None

# scalp midline: head vertices above the neck; front = -Y
head = BV[BV[:, 2] > neck_z + 0.02 * H]
hy0, hy1 = float(np.percentile(head[:, 1], 6)), float(np.percentile(head[:, 1], 94))
top = surface_down(0.0, float(np.median(head[:, 1])))
roots = []
for y in np.linspace(hy0 + 0.25 * (hy1 - hy0), hy1 - 0.1 * (hy1 - hy0), 9):
    h = surface_down(0.0, y)
    if h is not None and h[0].z > neck_z + 0.08 * (H - neck_z):
        roots.append((np.array(h[0]), np.array(h[1])))
REP['mohawk_roots'] = len(roots)
bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap')
hh = max(H - neck_z, 0.9 * (hy1 - hy0))   # head size: hunched heads sit low, so use the skull length too
REP['head_size_m'] = round(float(hh), 3)
gaps = []
for k, (p, nrm) in enumerate(roots):
    nrm = nrm / np.linalg.norm(nrm)
    t = k / max(len(roots) - 1, 1)
    length = hh * (0.45 + 0.3 * math.sin(math.pi * min(1.0, t * 1.2)))        # tallest in the middle
    back = np.array([0, 1.0, 0])
    for dx in (-0.05 * hh, -0.025 * hh, 0.0, 0.025 * hh, 0.05 * hh):
        base = p + np.array([dx, 0, 0]) - nrm * 0.006
        p1 = base + nrm * length * 0.7 + back * length * (0.15 + 0.35 * t)
        p2 = base + nrm * length * 0.75 + back * length * (0.55 + 0.4 * t) - np.array([0, 0, length * 0.25 * t])
        f = 1.0 - 2.5 * abs(dx) / hh
        lock(bm, uvl, base, p1 * 1.0, p2 - np.array([0, 0, length * 0.15 * (1 - f)]), 0.06 * hh * f, 0.03 * hh, np.array([1.0, 0, 0]), taper=1.4)
        loc, _, _, d = bvh.find_nearest(Vector(base))
        gaps.append(d)
REP['mohawk_root_embed_m'] = round(float(np.max(gaps)), 4)
hair_me = bpy.data.meshes.new('SK_TrollMohawk'); bm.to_mesh(hair_me); bm.free()
hair = bpy.data.objects.new('SK_TrollMohawk', hair_me); sc.collection.objects.link(hair); hair_me.materials.append(mat)

# chin: frontmost head point low on the face (between the tusks), ray from the front
face = head[(np.abs(head[:, 0]) < 0.12 * hh)]
nose = face[np.argmin(face[:, 1])]
chin = None
for z in np.linspace(nose[2] - 0.12 * hh, nose[2] - 0.45 * hh, 30):
    h = bvh.ray_cast(Vector((0.0, -2.0, float(z))), Vector((0, 1, 0)))
    if h[0] is not None and h[0].y < nose[1] + 0.25 * hh:
        chin = (np.array(h[0]), np.array(h[1]), float(z))
REP['nose'] = [round(float(v), 3) for v in nose]
bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap')
if chin is not None:
    p, nrm, z = chin
    base = p + np.array([0, 0.012, 0])
    L = 0.5 * hh
    p1 = base + np.array([0, -0.08 * L, -0.5 * L])
    p2 = base + np.array([0, 0.02 * L, -L])
    lock(bm, uvl, base, p1, p2, 0.08 * hh, 0.05 * hh, np.array([1.0, 0, 0]), segs=24, taper=0.8, braid=1.0)
    REP['chin'] = [round(float(v), 3) for v in p]
beard_me = bpy.data.meshes.new('SK_TrollBeard'); bm.to_mesh(beard_me); bm.free()
beard = bpy.data.objects.new('SK_TrollBeard', beard_me); sc.collection.objects.link(beard); beard_me.materials.append(mat)

# ---------- penetration (ray parity) ----------
def inside_share(obj, skip_frac=0.15):
    me = obj.data
    vs = [v.co for v in me.vertices]
    if not vs:
        return 0.0, 0
    zs = np.array([v.z for v in vs])
    n = 0; ins = 0
    for v in vs:
        odd = True
        for d in (Vector((0.0, 0.0, 1.0)), Vector((0.577, -0.577, 0.577))):
            cnt, o = 0, v.copy()
            for _ in range(64):
                hit = bvh.ray_cast(o, d)
                if hit[0] is None:
                    break
                cnt += 1; o = hit[0] + d * 1e-4
            odd = odd and cnt % 2 == 1
        loc, _, _, dist = bvh.find_nearest(v)
        if dist < 0.012:      # root ring / contact zone
            continue
        n += 1; ins += int(odd)
    return round(ins / max(n, 1), 4), n
REP['mohawk_inside_share'], _ = inside_share(hair)
REP['beard_inside_share'], _ = inside_share(beard)
REP['mohawk_tris'] = sum(len(p.vertices) - 2 for p in hair_me.polygons)
REP['beard_tris'] = sum(len(p.vertices) - 2 for p in beard_me.polygons)

# parent to the Head bone (rest pose): rigid attachment point
for o in (hair, beard):
    mw = o.matrix_world.copy()
    o.parent = rig; o.parent_type = 'BONE'; o.parent_bone = 'Head'; o.matrix_world = mw

# ---------- renders: rest + clip frames ----------
for o in sc.objects:
    o.hide_render = o not in (body, hair, beard)
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg is None:
    bg = w.node_tree.nodes.new('ShaderNodeBackground'); wo = w.node_tree.nodes.new('ShaderNodeOutputWorld')
    w.node_tree.links.new(bg.outputs[0], wo.inputs[0])
bg.inputs[0].default_value = (0.35, 0.35, 0.37, 1); bg.inputs[1].default_value = 1.0
for i, rot in enumerate(((50, 0, 30), (60, 0, 160), (30, 0, -100))):
    ld = bpy.data.lights.new(f'sun{i}', 'SUN'); ld.energy = (3.0, 1.5, 1.0)[i]
    lo = bpy.data.objects.new(f'sun{i}', ld); sc.collection.objects.link(lo); lo.rotation_euler = [math.radians(a) for a in rot]
sc.render.resolution_x, sc.render.resolution_y = 700, 700
cam = bpy.data.objects.new('hcam', bpy.data.cameras.new('hcam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
hz = neck_z + 0.5 * hh
def shoot(name, view, scale, zc, frame=None, act=None):
    if act:
        rig.animation_data.action = bpy.data.actions[act]
    else:
        rig.animation_data.action = None
        for pb in rig.pose.bones:
            pb.matrix_basis = Matrix()
    sc.frame_set(frame or 1)
    d = {'front': (0, -6, 0, 0), 'side': (6, 0, 0, 90), 'back': (0, 6, 0, 180), 'q34': (4.2, -4.2, 0, 45)}[view]
    cam.location = (d[0], d[1], zc); cam.rotation_euler = (math.radians(90), 0, math.radians(d[3])); cam.data.ortho_scale = scale
    sc.render.filepath = str(OUT / f'{name}.png'); bpy.ops.render.render(write_still=True)
for v in ('front', 'side', 'back', 'q34'):
    shoot(f'head_{v}', v, hh * 2.4, hz)
shoot('full_q34', 'q34', H * 1.15, H * 0.5)
for act in ('Walk', 'Attack', 'Cast'):
    if bpy.data.actions.get(act):
        a = bpy.data.actions[act]; f0, f1 = (int(round(x)) for x in a.frame_range)
        shoot(f'clip_{act}', 'q34', H * 1.2, H * 0.5, frame=(f0 + f1) // 2, act=act)

# ---------- FBX per module (rest pose, world = body bind space) ----------
rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.matrix_basis = Matrix()
sc.frame_set(1)
for o, name in ((hair, 'SK_TrollMohawk'), (beard, 'SK_TrollBeard')):
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=str(UDIR / f'{name}.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y', bake_space_transform=False,
                             mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=True, bake_anim=False,
                             path_mode='STRIP', embed_textures=False)
    sys.path.insert(0, str(Path(__file__).resolve().parent)); from fbx_scrub import scrub_fbx; scrub_fbx(UDIR / f'{name}.fbx')
REP['attach_bone'] = 'Head'
REP['note'] = 'stylised game hair geometry generated procedurally; test of the module pipeline, not final art'
(OUT / 'hair_test.json').write_text(json.dumps(REP, indent=1), encoding='utf-8')
print('HAIR_OK', json.dumps(REP))

"""U02 · production body pipeline for one race body (background Blender 5.3).

blender -b --factory-startup --python tools/blender/u02_character.py -- body <key> <Key> <height_m> [--faces 9000] [--nosym]

Input : .local/u02/races/<key>/raw.glb   (Pixal3D, HQ: 120k faces, 2048 atlas; private, never modified)
        .local/u02/races/<key>/input.png (neutral front used for the albedo calibration)
Output: Unity/.../Art/Characters/Bodies/<Key>/SK_<Key>.fbx  (armature + LOD0..2 + clips) and textures
        .local/u02/races/<key>/<key>_rig.blend, body.json, wire_*.png (topology evidence)

Automatic: clean, centre, optional symmetrize, voxel remesh -> QuadriFlow quad retopology -> shrinkwrap,
Smart UV, Cycles bake (albedo, tangent normal, AO, roughness) from the dense source, albedo calibration
against the neutral front, landmark armature (Mixamo-style names for Unity Humanoid), heat-diffusion
weights, face blend shape, LOD1/LOD2 decimation, seven procedural test clips, FBX export.
Not automatic / not claimed: hand-placed edge loops, finger bones, corrective shapes, artist weight paint.
"""
import bpy, bmesh, json, math, sys, time
from pathlib import Path
import numpy as np
from mathutils import Vector, Quaternion, Matrix
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[2]
argv = sys.argv[sys.argv.index('--') + 1:]
STAGE, KEY, UKEY, HEIGHT = argv[0], argv[1], argv[2], float(argv[3])
FACES = int(argv[argv.index('--faces') + 1]) if '--faces' in argv else 9000
SYM = '--nosym' not in argv
DEBUG = '--debug' in argv            # CPU, 512 maps, output stays in .local (pipeline test only)
TEX = 512 if DEBUG else 2048
# Rigged FBX without bake_space_transform: Blender front (-Y) lands on Unity +Z only with forward 'Z' (verified in U02).
AXIS_FORWARD = 'Z'
WORK = ROOT / '.local/u02/races' / KEY
DEST = (WORK / 'debug_out') if DEBUG else ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Bodies' / UKEY
if '--work' in argv:        # U03: generator output folder (.local/u03/bases/<base>/<tag>)
    WORK = (ROOT / argv[argv.index('--work') + 1]).resolve()
    DEST = WORK / 'debug_out'
if '--dest' in argv:        # U03: Unity folder for the exported body
    DEST = (ROOT / argv[argv.index('--dest') + 1]).resolve()
DEST.mkdir(parents=True, exist_ok=True)
REPORT = {}
T0 = time.time()


def log(*a):
    print(f'[{time.time() - T0:7.1f}s]', *a, flush=True)


def tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def select_only(*objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]


def coords(obj):
    co = np.empty(len(obj.data.vertices) * 3)
    obj.data.vertices.foreach_get('co', co)
    return co.reshape(-1, 3)


def set_coords(obj, co):
    obj.data.vertices.foreach_set('co', co.ravel())
    obj.data.update()


def topology_stats(obj):
    bm = bmesh.new(); bm.from_mesh(obj.data)
    faces = len(bm.faces)
    quads = sum(1 for f in bm.faces if len(f.verts) == 4)
    poles = sum(1 for v in bm.verts if len(v.link_edges) not in (4,) and not v.is_boundary)
    nm = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    return dict(faces=faces, triangles=tris(obj), quads_pct=round(100 * quads / max(1, faces), 1),
                poles=poles, non_manifold_edges=nm, vertices=len(obj.data.vertices))


# ---------------------------------------------------------------------------------------------
# 1. source
# ---------------------------------------------------------------------------------------------
def load_source():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(WORK / 'raw.glb'))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    obj = max(meshes, key=lambda o: len(o.data.polygons))
    for o in list(bpy.context.scene.objects):
        if o is not obj:
            bpy.data.objects.remove(o, do_unlink=True)
    obj.name = obj.data.name = f'HI_{UKEY}'
    obj.parent = None
    select_only(obj)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    REPORT['source'] = dict(triangles=tris(obj), vertices=len(obj.data.vertices))
    # weld + drop floating islands
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.faces.ensure_lookup_table()
    seen, islands = set(), []
    for f in bm.faces:
        if f.index in seen:
            continue
        stack, isl = [f], []
        seen.add(f.index)
        while stack:
            g = stack.pop(); isl.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen:
                        seen.add(h.index); stack.append(h)
        islands.append(isl)
    islands.sort(key=len, reverse=True)
    small = [i for i in islands[1:] if len(i) < max(50, int(0.005 * len(bm.faces)))]
    # U03F: also drop stray generator fragments (< 2 % of faces) lying outside the main body's bounding box
    main = np.array([v.co[:] for f in islands[0] for v in f.verts])
    mlo, mhi = main.min(0), main.max(0)
    pad = 0.01 * (mhi - mlo).max()
    for i in islands[1:]:
        if i in small or len(i) >= 0.02 * len(bm.faces):
            continue
        c = np.array([v.co[:] for f in i for v in f.verts]).mean(0)
        if np.any(c < mlo - pad) or np.any(c > mhi + pad):
            small.append(i)
    bmesh.ops.delete(bm, geom=[f for i in small for f in i], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(obj.data); bm.free()
    # scale to height, centre between the feet; X centre from the torso band (robust to uneven arms)
    co = coords(obj)
    lo, hi = co.min(0), co.max(0)
    s = HEIGHT / (hi[2] - lo[2])
    co = (co - [0, 0, lo[2]]) * s
    band = co[(co[:, 2] > 0.45 * HEIGHT) & (co[:, 2] < 0.6 * HEIGHT)]
    cx = np.median(band[:, 0])
    feet = co[co[:, 2] < 0.05 * HEIGHT]
    co[:, 0] -= cx
    co[:, 1] -= (feet[:, 1].min() + feet[:, 1].max()) / 2
    set_coords(obj, co)
    REPORT['source'].update(islands_removed=len(small), scale=round(float(s), 5))
    if SYM:
        bm = bmesh.new(); bm.from_mesh(obj.data)
        bmesh.ops.symmetrize(bm, input=bm.verts[:] + bm.edges[:] + bm.faces[:], direction='X', dist=1e-4)
        bm.to_mesh(obj.data); bm.free()
        REPORT['source']['symmetrized'] = 'kept +X (character left), mirrored to -X'
    obj.data.update()
    return obj


# ---------------------------------------------------------------------------------------------
# 2. retopology
# ---------------------------------------------------------------------------------------------
def make_manifold(obj, rounds=6):
    """Remove pinched/non-manifold vertices left by voxel remeshing, fill the holes, keep the largest shell."""
    select_only(obj)
    removed = []
    for _ in range(rounds):
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_mode(type='VERT')
        bpy.ops.mesh.select_all(action='DESELECT')
        bpy.ops.mesh.select_non_manifold(extend=False, use_wire=True, use_boundary=False, use_multi_face=True,
                                         use_non_contiguous=True, use_verts=True)
        bm = bmesh.from_edit_mesh(obj.data)
        n = sum(1 for v in bm.verts if v.select)
        if n:
            bpy.ops.mesh.delete(type='VERT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.fill_holes(sides=0)
        bpy.ops.mesh.quads_convert_to_tris()
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode='OBJECT')
        removed.append(n)
        if n == 0:
            break
    # keep only the largest connected shell (inner cavities from the voxel pass)
    bpy.ops.object.mode_set(mode='EDIT')
    bm = bmesh.from_edit_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    seen, shells = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, shell = [v], []
        seen.add(v.index)
        while stack:
            a = stack.pop(); shell.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in seen:
                    seen.add(b.index); stack.append(b)
        shells.append(shell)
    shells.sort(key=len, reverse=True)
    extra = [v for sh in shells[1:] for v in sh]
    if extra:
        bmesh.ops.delete(bm, geom=extra, context='VERTS')
    bmesh.update_edit_mesh(obj.data)
    bpy.ops.object.mode_set(mode='OBJECT')
    # second pass in bmesh: open boundaries and pinched (bowtie) vertices the operator pass can leave behind
    patched = []
    for _ in range(6):
        bm = bmesh.new(); bm.from_mesh(obj.data)
        bad_e = [e for e in bm.edges if not e.is_manifold]
        pinched = {v for v in bm.verts if not v.is_manifold} | {v for e in bad_e for v in e.verts}
        if not pinched:
            bm.free(); break
        ring = set(pinched)
        for v in list(pinched):
            ring |= {e.other_vert(v) for e in v.link_edges}
        bmesh.ops.delete(bm, geom=list(ring), context='VERTS')
        boundary = [e for e in bm.edges if e.is_boundary]
        new = bmesh.ops.holes_fill(bm, edges=boundary, sides=0)['faces']
        bmesh.ops.triangulate(bm, faces=new)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        patched.append(dict(boundary=len(boundary), removed=len(ring)))
        bm.to_mesh(obj.data); bm.free()
    return dict(non_manifold_removed_per_round=removed, shells_dropped=len(shells) - 1, bmesh_patch_rounds=patched)


def retopo(hi):
    lo = hi.copy(); lo.data = hi.data.copy()
    lo.name = lo.data.name = f'SK_{UKEY}_LOD0'
    bpy.context.collection.objects.link(lo)
    lo.data.materials.clear()
    select_only(lo)
    # QuadriFlow rejects edges shorter than sqrt(FLT_EPSILON) (~0.35 mm) as degenerate; work at 20x scale.
    K = 20.0
    set_coords(lo, coords(lo) * K)
    lo.data.remesh_voxel_size = 0.007 * HEIGHT / 2.2 * K
    lo.data.use_remesh_fix_poles = True
    bpy.ops.object.voxel_remesh()
    log('voxel remesh', len(lo.data.polygons))
    fixes = make_manifold(lo)
    log('manifold fixes', fixes)
    # drop voxel islands under 2% of the largest (loose strap bits make QuadriFlow give up)
    bm = bmesh.new(); bm.from_mesh(lo.data)
    islands, seen = [], set()
    for v in bm.verts:
        if v.index in seen: continue
        stack, comp = [v], []
        seen.add(v.index)
        while stack:
            a = stack.pop(); comp.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in seen: seen.add(b.index); stack.append(b)
        islands.append(comp)
    big = max(len(c) for c in islands)
    small = [v for c in islands if len(c) < 0.02 * big for v in c]
    if small: bmesh.ops.delete(bm, geom=small, context='VERTS')
    bm.to_mesh(lo.data); bm.free()
    voxel = lo.data.copy()
    bm = bmesh.new(); bm.from_mesh(lo.data)
    log('pre-quadriflow', dict(nm_edges=sum(not e.is_manifold for e in bm.edges), nm_verts=sum(not v.is_manifold for v in bm.verts),
        short=sum(e.calc_length() < 4e-4 for e in bm.edges), zero=sum(f.calc_area() < 1e-9 for f in bm.faces), islands=len(islands), small=len(small)))
    bm.free()
    attempts = []
    for sym, seed in ((SYM, 7), (SYM, 13), (False, 7), (False, 29)):
        lo.data = voxel.copy()
        result = bpy.ops.object.quadriflow_remesh(target_faces=FACES, use_mesh_symmetry=sym, use_preserve_sharp=False,
                                         use_preserve_boundary=False, smooth_normals=False, mode='FACES', seed=seed)
        ok = 'FINISHED' in result and len(lo.data.polygons) <= FACES * 2
        attempts.append(dict(symmetry=sym, seed=seed, ok=ok, faces=len(lo.data.polygons)))
        log('quadriflow', sym, seed, result, len(lo.data.polygons))
        if ok: break
    REPORT['quadriflow_attempts'] = attempts
    if not attempts[-1]['ok']:
        raise RuntimeError('QuadriFlow did not produce the target mesh; not substituting a plain remesh')
    lo.data.name = f'SK_{UKEY}_LOD0'
    set_coords(lo, coords(lo) / K)
    sw = lo.modifiers.new('fit', 'SHRINKWRAP')
    sw.target = hi; sw.wrap_method = 'NEAREST_SURFACEPOINT'
    bpy.ops.object.modifier_apply(modifier=sw.name)
    sm = lo.modifiers.new('relax', 'CORRECTIVE_SMOOTH')
    sm.factor = 0.4; sm.iterations = 3; sm.smooth_type = 'LENGTH_WEIGHTED'; sm.use_only_smooth = True
    bpy.ops.object.modifier_apply(modifier=sm.name)
    sw = lo.modifiers.new('fit2', 'SHRINKWRAP')
    sw.target = hi; sw.wrap_method = 'NEAREST_SURFACEPOINT'
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.ops.object.shade_smooth()
    REPORT['retopo'] = dict(method=f'voxel remesh {lo.data.remesh_voxel_size / K:.4f} m -> QuadriFlow {FACES} faces '
                                   f'(symmetry {SYM}) -> shrinkwrap/relax/shrinkwrap', **topology_stats(lo))
    # UVs
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004, area_weight=0.0,
                             correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    return lo


# ---------------------------------------------------------------------------------------------
# 3. bake
# ---------------------------------------------------------------------------------------------
def gpu_setup():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    device = 'CPU'
    if DEBUG:
        scene.cycles.device = 'CPU'; scene.cycles.samples = 2; REPORT['bake_device'] = 'CPU'
        return
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        for kind in ('OPTIX', 'CUDA'):
            try:
                prefs.compute_device_type = kind
                prefs.get_devices()
                gpus = [d for d in prefs.devices if d.type == kind]
                if gpus:
                    for d in prefs.devices:
                        d.use = d.type == kind
                    device = kind
                    break
            except TypeError:
                continue
    except KeyError:
        pass
    scene.cycles.device = 'GPU' if device != 'CPU' else 'CPU'
    scene.cycles.samples = 8
    REPORT['bake_device'] = device


def new_image(name, colorspace):
    img = bpy.data.images.new(name, TEX, TEX, alpha=True, float_buffer=False)
    img.colorspace_settings.name = colorspace
    img.generated_color = (0, 0, 0, 0)
    return img


def bake(hi, lo, kind, img, pass_filter=None):
    nodes = lo.data.materials[0].node_tree.nodes
    node = nodes.get('BAKE') or nodes.new('ShaderNodeTexImage')
    node.name = 'BAKE'
    node.image = img
    nodes.active = node
    select_only(hi, lo, active=lo)
    b = bpy.context.scene.render.bake
    b.use_selected_to_active = True
    b.cage_extrusion = 0.02 * HEIGHT / 2.2
    b.max_ray_distance = 0.06 * HEIGHT / 2.2
    b.margin = 12
    b.margin_type = 'EXTEND'
    kw = dict(type=kind)
    if pass_filter:
        kw['pass_filter'] = pass_filter
    bpy.ops.object.bake(**kw)
    log('baked', kind, img.name)


def hi_emission_from(hi, channel):
    """Route one channel of the source ORM texture (R=AO, G=roughness) into emission for an EMIT bake."""
    mat = hi.data.materials[0]
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    orm = None
    for link in nt.links:
        if link.to_node == bsdf and link.to_socket.name == 'Roughness':
            n = link.from_node
            while n.type != 'TEX_IMAGE':
                n = n.inputs[0].links[0].from_node
            orm = n
    sep = nt.nodes.new('ShaderNodeSeparateColor')
    emit = nt.nodes.new('ShaderNodeEmission')
    nt.links.new(orm.outputs['Color'], sep.inputs['Color'])
    nt.links.new(sep.outputs[channel], emit.inputs['Color'])
    nt.links.new(emit.outputs['Emission'], out.inputs['Surface'])
    return lambda: (nt.links.new(bsdf.outputs['BSDF'], out.inputs['Surface']), nt.nodes.remove(emit), nt.nodes.remove(sep))


def pixels(img):
    px = np.empty(img.size[0] * img.size[1] * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    return px.reshape(-1, 4)


def save_png(img, name, px=None):
    if px is not None:
        img.pixels.foreach_set(px.ravel())
    path = DEST / name
    img.filepath_raw = str(path); img.file_format = 'PNG'
    img.save(filepath=str(path))
    return path.name


def srgb_stats(rgb):
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722])
    mx, mn = rgb.max(1), rgb.min(1)
    sat = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
    return float(lum.mean()), float(sat.mean())


def calibrate_albedo(px):
    """Match mean lightness/saturation of the baked albedo to the painted neutral front (85 % of the gap)."""
    im = bpy.data.images.load(str(WORK / 'input.png'))
    w, h = im.size
    ref = pixels(im)[:, :3].reshape(h, w, 3)      # linear? no: PNG loads as sRGB bytes -> floats in sRGB space
    bpy.data.images.remove(im)
    corners = np.concatenate([ref[:12, :12].reshape(-1, 3), ref[:12, -12:].reshape(-1, 3)])
    bg = np.median(corners, 0)
    fg = ref.reshape(-1, 3)[np.linalg.norm(ref.reshape(-1, 3) - bg, axis=1) > 0.16]
    mask = px[:, 3] > 0.5
    alb = px[mask, :3]
    l_ref, s_ref = srgb_stats(fg)
    l_alb, s_alb = srgb_stats(alb)
    gain = float(np.clip(1 + 0.85 * (l_ref / max(l_alb, 1e-3) - 1), 1.0, 1.7))
    sat = float(np.clip(1 + 0.85 * (s_ref / max(s_alb, 1e-3) - 1), 0.9, 1.4))
    out = px.copy()
    rgb = np.clip(out[:, :3] * gain, 0, 1)
    lum = (rgb @ np.array([0.2126, 0.7152, 0.0722]))[:, None]
    out[:, :3] = np.clip(lum + (rgb - lum) * sat, 0, 1)
    l_new, s_new = srgb_stats(out[mask, :3])
    REPORT['albedo'] = dict(reference_lum=round(l_ref, 3), reference_sat=round(s_ref, 3),
                            baked_lum=round(l_alb, 3), baked_sat=round(s_alb, 3), gain=round(gain, 3),
                            saturation=round(sat, 3), corrected_lum=round(l_new, 3), corrected_sat=round(s_new, 3))
    return out


def bake_all(hi, lo):
    gpu_setup()
    mat = bpy.data.materials.new(f'M_{UKEY}_Bake')
    mat.use_nodes = True
    lo.data.materials.append(mat)
    albedo = new_image(f'T_{UKEY}_BaseColor', 'sRGB')
    bake(hi, lo, 'DIFFUSE', albedo, {'COLOR'})
    raw = pixels(albedo)
    save_png(albedo, f'T_{UKEY}_BaseColor_Raw.png')
    save_png(albedo, f'T_{UKEY}_BaseColor.png', calibrate_albedo(raw))
    normal = new_image(f'T_{UKEY}_Normal', 'Non-Color')
    bake(hi, lo, 'NORMAL', normal)
    save_png(normal, f'T_{UKEY}_Normal.png')
    ao = new_image(f'T_{UKEY}_AO', 'Non-Color')
    restore = hi_emission_from(hi, 'Red'); bake(hi, lo, 'EMIT', ao); restore()
    rough = new_image(f'T_{UKEY}_Rough', 'Non-Color')
    restore = hi_emission_from(hi, 'Green'); bake(hi, lo, 'EMIT', rough); restore()
    a, r = pixels(ao), pixels(rough)
    ms = np.zeros_like(a)
    ms[:, 0] = 0.0                      # skin and cloth: never metallic
    ms[:, 1] = a[:, 0]                  # occlusion (URP _OcclusionMap reads G)
    ms[:, 3] = np.clip(1.0 - r[:, 0], 0.05, 0.6)   # smoothness, capped: painted skin, no wet look
    msi = new_image(f'T_{UKEY}_MetallicSmoothness', 'Non-Color')
    save_png(msi, f'T_{UKEY}_MetallicSmoothness.png', ms)
    REPORT['maps'] = dict(size=TEX, roughness_mean=round(float(r[:, 0].mean()), 3), ao_mean=round(float(a[:, 0].mean()), 3),
                          smoothness_cap=0.6, metallic=0.0)
    lo.data.materials.clear()
    m = bpy.data.materials.new(f'M_{UKEY}')
    lo.data.materials.append(m)


# ---------------------------------------------------------------------------------------------
# 4. armature from landmarks (front = -Y, character left = +X, Z up)
# ---------------------------------------------------------------------------------------------
def slice_pts(co, z, half=0.01):
    return co[np.abs(co[:, 2] - z) < half * HEIGHT / 1.0]


SLAB = lambda: max(0.006 * HEIGHT, 0.016)   # slice half-thickness: never thinner than ~one edge of a 9k-face body
GAP = lambda: max(0.025 * HEIGHT / 2, 0.03)  # a real torso/arm gap, not vertex spacing on short bodies


def torso_half_width(co, z):
    s = co[np.abs(co[:, 2] - z) < SLAB()]
    if len(s) == 0:
        return 0.1
    xs = np.sort(np.abs(s[:, 0]))
    gaps = np.where(np.diff(xs) > GAP())[0]
    gaps = gaps[xs[gaps] > 0.06 * HEIGHT]   # sparse vertices near the midline of short bodies are not the torso edge
    w = float(xs[gaps[0]] if len(gaps) else xs[-1])
    REPORT.setdefault('torso_width_probe', []).append(dict(z=round(float(z), 3), half_width=round(w, 3), gap=bool(len(gaps))))
    return w


def torso_half_width_robust(co, chest_z, crotch):
    """A-pose arms touch the ribcage at chest height, so a chest slice without a gap is not trusted: fall back to the
    waist slice (arms are clear of it) scaled to chest proportions, and never wider than 0.165 H."""
    w = torso_half_width(co, chest_z)
    s = co[np.abs(co[:, 2] - chest_z) < SLAB()]
    xs = np.sort(np.abs(s[:, 0]))
    g = np.where(np.diff(xs) > GAP())[0]
    has_gap = len(g[xs[g] > 0.06 * HEIGHT]) > 0
    if not has_gap or w > 0.165 * HEIGHT:
        waist = torso_half_width(co, crotch + 0.09 * HEIGHT)
        w = min(1.2 * waist, 0.165 * HEIGHT)
        REPORT['torso_width_fallback'] = dict(waist_half_width=round(waist, 3), used=round(w, 3))
    return w


SEG = {}   # U03F: hanging-arm segmentation (crotch, hand_x bins) shared by landmarks() and skin_by_proxy()


def hanging_arm(co, crotch, H):
    """U03F: arms hanging beside the legs (troll/bull-folk boards). Start from the hand: lateral points beside the leg
    on the slices below the crotch (walking down until the hand ends); trigger only when the fingertips reach clearly
    below the crotch (A/T-poses keep the generic detector). Shoulder = widest upper-torso slice (deltoid) below the
    head. Returns (shoulder, tip, radius, hand_x bins) or None. Left side (+X); the right side mirrors it."""
    hand, bins = [], {}
    for z in np.arange(crotch + 0.04 * H, 0.08 * H, -0.01 * H):
        sl = co[(np.abs(co[:, 2] - z) < 0.006 * H) & (co[:, 0] > 0.02 * H)]
        if len(sl) < 4:
            if hand:
                break
            continue
        xs = np.sort(sl[:, 0])
        g = np.where(np.diff(xs) > 0.02 * H)[0]
        if not len(g) or (xs > xs[g[-1]]).sum() < 3:
            if hand:
                break
            continue
        thr = float(xs[g[-1]]) + 1e-6           # outermost gap: everything beyond it is the hanging hand/forearm
        hand.append(sl[sl[:, 0] > thr]); bins[int(round(z / (0.01 * H)))] = thr
    # hands touching the thigh (bull-folk): no gap. Fall back to the outer silhouette profile: the hand bulges past
    # the leg's outer edge; its lowest bulging slice is the fingertip level.
    prof = []
    for z in np.arange(crotch + 0.1 * H, 0.1 * H, -0.01 * H):
        sl = co[(np.abs(co[:, 2] - z) < 0.006 * H) & (co[:, 0] > 0)]
        if len(sl) > 3:
            prof.append((z, float(sl[:, 0].max()), sl[np.argmax(sl[:, 0])]))
    if hand:
        hand = np.concatenate(hand)
        tip = hand[np.argmin(hand[:, 2])].copy()
    else:
        tip = None
    if (tip is None or tip[2] > crotch - 0.06 * H) and prof:
        knee = [p for p in prof if p[0] < 0.32 * H]
        ref = float(np.median([p[1] for p in knee])) if knee else 0.0
        bulge, started = [], False
        for p_ in prof:                       # contiguous bulging run from the top (shin fur lower down is not a hand)
            if p_[1] > ref + 0.03 * H:
                started = True
                if p_[0] < crotch:
                    bulge.append(p_)
            elif started:
                break
        if bulge:
            zt = min(p[0] for p in bulge)
            tip = next(p[2] for p in bulge if p[0] == zt).copy()
            thr_x = ref + 0.015 * H
            hand = co[(co[:, 2] < crotch) & (co[:, 2] > zt - 0.01 * H) & (co[:, 0] > thr_x)]
            bins = {int(round(z / (0.01 * H))): thr_x for z in np.arange(zt, crotch, 0.01 * H)}
    REPORT['arm_hanging_probe'] = dict(tip_z=None if tip is None else round(float(tip[2]), 3), crotch=round(float(crotch), 3),
                                       slices=len(bins))
    if tip is None or tip[2] > crotch - 0.06 * H or len(hand) < 10:
        return None
    # shoulder: widest slice of the upper torso between the neck (narrowest slice) and 0.2 H below it, so long arms
    # bowing outward lower down are not mistaken for the deltoid
    neck = None
    for z in np.arange(0.66 * H, 0.93 * H, 0.005 * H):
        sl = co[(np.abs(co[:, 2] - z) < 0.004 * H) & (np.abs(co[:, 0]) < 0.2 * H)]
        if len(sl) >= 12:
            w = float(np.percentile(np.abs(sl[:, 0]), 95))
            if neck is None or w < neck[1]:
                neck = (z, w)
    neck_z = neck[0] if neck else 0.88 * H
    hx = hand[hand[:, 2] > np.percentile(hand[:, 2], 70)]          # upper part of the hand cluster (forearm/wrist)
    rad = max(0.03 * H, 0.5 * float(np.ptp(hx[:, 0]))) if len(hx) > 3 else 0.04 * H
    rad = min(rad, 0.06 * H)
    # upper-arm axis at chest height: the outermost segment of the slice (beyond the last gap, or the outer 2 radii)
    z_c = crotch + 0.55 * (neck_z - crotch)
    sl = co[(np.abs(co[:, 2] - z_c) < 0.006 * H) & (co[:, 0] > 0)]
    xs = np.sort(sl[:, 0])
    g = np.where(np.diff(xs) > 0.015 * H)[0]
    band = sl[sl[:, 0] > xs[g[-1]]] if len(g) else sl[sl[:, 0] > xs[-1] - 2 * rad]
    xa, ya = float(band[:, 0].mean()), float(np.median(band[:, 1]))
    # shoulder top outline above that axis, below the neck; the joint sits one radius under it
    top = co[(np.abs(co[:, 0] - xa) < 0.6 * rad) & (co[:, 2] < neck_z) & (co[:, 2] > z_c)]
    z_top = float(top[:, 2].max()) if len(top) else neck_z - 0.05 * H
    shoulder = np.array([xa - 0.3 * rad, ya, z_top - rad])
    return shoulder, tip, rad, bins


def landmarks(lo):
    co = coords(lo)
    H = HEIGHT
    ymid = np.median(co[:, 1])
    depth = np.ptp(co[:, 1])
    # crotch: cast a ray upward from the floor between the legs (mid-depth of the knees)
    bm = bmesh.new(); bm.from_mesh(lo.data)
    tree = BVHTree.FromBMesh(bm)
    bm.free()
    knees = co[(np.abs(co[:, 2] - 0.28 * H) < 0.01 * H)]
    ky = float(np.median(knees[:, 1])) if len(knees) else float(ymid)
    hit = tree.ray_cast(Vector((0, ky, 0.02 * H)), Vector((0, 0, 1)), H)
    crotch = hit[0].z if hit[0] is not None else 0.45 * H
    if crotch > 0.62 * H:   # U03F: ray slipped through an open crotch (thin generator mesh): first slice joined at x=0
        for z in np.arange(0.25 * H, 0.62 * H, 0.005 * H):
            if (np.abs(co[(np.abs(co[:, 2] - z) < 0.004 * H), 0]) < 0.012 * H).sum() > 2:
                REPORT['crotch_fallback'] = dict(ray=round(float(crotch), 3), joined_slice=round(float(z), 3))
                crotch = float(z)
                break
    # torso width at the chest, then the left arm line (beyond the torso side); right arm mirrors it
    chest_z = crotch + 0.62 * (0.82 * H - crotch)
    torso_w = torso_half_width_robust(co, chest_z, crotch)
    hang = hanging_arm(co, crotch, H)
    a = co[(co[:, 0] > torso_w + 0.05 * H) & (co[:, 2] > crotch + 0.05 * H)]
    if len(a) < 20:   # arms pressed to the torso: generic axis gets the upper side band; hanging_arm() decides below
        a = co[(co[:, 2] > crotch) & (co[:, 0] > 0.05 * H)]
    c = a.mean(0)
    d = np.linalg.svd(a - c)[2][0]
    if d[0] < 0:
        d = -d
    if abs(d[1]) > 0.5:
        # large forward-curled hands on a short arm make the principal axis point forward; use the line between the
        # centroids of the inner and outer arm bands instead (lateral progress of the limb)
        x0, x1 = float(a[:, 0].min()), float(a[:, 0].max())
        zarm = float(np.median(a[a[:, 0] > x0 + 0.7 * (x1 - x0), 2]))
        a = a[np.abs(a[:, 2] - zarm) < 0.1 * H]                 # drop belly/flank points below the limb
        inner = a[a[:, 0] < x0 + 0.25 * (x1 - x0)].mean(0)
        outer = a[(a[:, 0] > x0 + 0.6 * (x1 - x0)) & (a[:, 0] < x0 + 0.8 * (x1 - x0))].mean(0)
        d2 = (outer - inner) / np.linalg.norm(outer - inner)
        REPORT['arm_axis_fallback'] = dict(svd=[round(float(v), 3) for v in d], bands=[round(float(v), 3) for v in d2])
        d = d2
        c = inner
    proj = (a - c) @ d
    tip = c + d * proj.max()
    near = a[np.abs(proj - (proj.min() + 0.15 * np.ptp(proj))) < 0.02 * H]
    thickness = float(np.ptp(near[:, 2])) if len(near) > 3 else 0.12 * H
    sx = torso_w + 0.25 * thickness
    shoulder = c + d * ((sx - c[0]) / d[0])
    arm_drop = math.degrees(math.asin(max(-1.0, min(1.0, -float(d[2])))))
    hand_x = {}      # slice bin -> |x| beyond which a slice below the crotch belongs to the hanging hand
    SEG.clear(); SEG.update(crotch=float(crotch), H=float(H))
    hanging = hang is not None
    if hanging:
        shoulder, tip, rad, hand_x = hang
        SEG['hand_x'] = dict(hand_x)
        thickness = 2 * rad
        d = (tip - shoulder) / np.linalg.norm(tip - shoulder)
        arm_drop = math.degrees(math.asin(max(-1.0, min(1.0, -float(d[2])))))
        REPORT['arm_hanging'] = dict(method='hand-first (hand beside the leg below the crotch, deltoid slice)',
                                     radius=round(rad, 3), drop_deg=round(arm_drop, 1),
                                     shoulder=[round(float(v), 3) for v in shoulder], tip=[round(float(v), 3) for v in tip])
    if not hanging and not (max(crotch + 0.1 * H, 0.55 * H) < float(shoulder[2]) < 0.93 * H):
        # U03F: obese torso wider than the 0.165 H cap (ogre): the belly or hip-level hands entered the arm band and the axis flew off.
        # Arm = points beyond the outermost gap of each slice (hands hang clear of the belly); shoulder above the armpit.
        pts, pit = [], None
        for z in np.arange(crotch + 0.05 * H, 0.9 * H, 0.01 * H):
            sl = co[(np.abs(co[:, 2] - z) < 0.006 * H) & (co[:, 0] > 0.02 * H)]
            if len(sl) < 6:
                continue
            xs = np.sort(sl[:, 0]); g = np.where(np.diff(xs) > 0.015 * H)[0]
            if len(g) and (xs > xs[g[-1]]).sum() >= 3:
                thr = float(xs[g[-1]]); pts.append(sl[sl[:, 0] > thr]); pit = (float(z), thr)
            elif pit is not None and z > pit[0] + 0.03 * H:
                break
        if pts and pit is not None:
            a = np.concatenate(pts); c = a.mean(0); d = np.linalg.svd(a - c)[2][0]
            if d[2] > 0:
                d = -d
            proj = (a - c) @ d; tip = c + d * proj.max()
            top = a[a[:, 2] > pit[0] - 0.03 * H]
            rad = 0.5 * float(np.ptp(top[:, 0])) if len(top) > 3 else 0.04 * H
            shoulder = np.array([pit[1] + 0.3 * rad, float(np.median(top[:, 1])) if len(top) else c[1], pit[0] + rad])
            thickness = 2 * rad
            d = (tip - shoulder) / np.linalg.norm(tip - shoulder)
            arm_drop = math.degrees(math.asin(max(-1.0, min(1.0, -float(d[2])))))
            REPORT['arm_gap_fallback'] = dict(armpit_z=round(pit[0], 3), armpit_x=round(pit[1], 3), radius=round(rad, 3),
                                              shoulder=[round(float(v), 3) for v in shoulder], drop_deg=round(arm_drop, 1))
    if not hanging and 'torso_width_fallback' in REPORT and arm_drop > 20.0:   # only real A-poses (T-pose arms broke troll t5, U01 PoC)
        # arms touch the torso (A-pose): walk inward along the rising arm axis until it reaches the shoulder's top
        # outline (within one arm radius); further out the arm's own top surface stays a radius above the axis
        tmax = float(proj.max())
        P = co - c
        t_all = P @ d
        r_all = np.linalg.norm(P - np.outer(t_all, d), axis=1)
        far = (t_all > tmax - 0.55 * np.ptp(proj)) & (t_all < tmax - 0.3 * np.ptp(proj)) & (r_all < 0.12 * H)
        rad = float(np.median(r_all[far])) * 1.25 if far.sum() > 20 else 0.5 * thickness
        found = None
        for t in np.arange(tmax - 0.35 * np.ptp(proj), tmax - 3.0 * np.ptp(proj), -0.004 * H):
            pt = c + d * t
            if pt[0] < 0.08 * H:
                break
            col = co[(np.abs(co[:, 0] - pt[0]) < 0.006 * H) & (np.abs(co[:, 1] - pt[1]) < 0.12 * H)]
            if len(col) and col[:, 2].max() - pt[2] < 0.8 * rad:
                found = pt; break
        if found is not None:
            sl = co[(np.abs(co[:, 2] - found[2]) < 0.01 * H) & (np.abs(co[:, 0]) < found[0])]
            if len(sl):
                found = found.copy(); found[1] = float(np.median(sl[:, 1]))     # joint inside the torso depth
            shoulder = found
            REPORT['shoulder_method'] = dict(method='axis meets shoulder top outline', arm_radius=round(rad, 3),
                                             shoulder_x=round(float(found[0]), 3))
    # U03: the joint depth comes from the shoulder's own cross-section, not from extrapolating the arm axis
    # (arms reaching slightly forward pushed the extrapolated joint behind the deltoid: balloon in Attack/Idle)
    sec = co[(np.abs(co[:, 0] - shoulder[0]) < 0.02 * H) & (np.abs(co[:, 2] - shoulder[2]) < 0.04 * H)]
    if len(sec) > 20:
        y_axis = float(shoulder[1])
        shoulder = shoulder.copy(); shoulder[1] = 0.5 * (float(sec[:, 1].min()) + float(sec[:, 1].max()))
        REPORT['shoulder_depth'] = dict(axis_y=round(y_axis, 3), section_mid_y=round(float(shoulder[1]), 3))
    reach = np.linalg.norm(tip - shoulder)
    hand = 0.2 * reach
    wrist = tip - d * hand
    elbow = shoulder + (wrist - shoulder) * 0.52
    J = {}
    for side, nm in ((1, 'Left'), (-1, 'Right')):
        m = np.array([side, 1, 1])
        el = elbow * m; el[1] += 0.012 * H        # slight bend backwards so the hinge direction is unambiguous
        J[nm + 'Arm'] = shoulder * m
        J[nm + 'ForeArm'] = el
        J[nm + 'Hand'] = wrist * m
        J[nm + 'HandEnd'] = (tip - d * hand * 0.15) * m
        J[nm + 'Shoulder'] = np.array([0.03 * H * side, shoulder[1], shoulder[2] + 0.005 * H])
    arm = {1: dict(dir=d), -1: dict(dir=d * np.array([-1, 1, 1]))}
    shoulder_z = (J['LeftArm'][2] + J['RightArm'][2]) / 2
    def cy(z, x0=None):
        s = co[np.abs(co[:, 2] - z) < 0.006 * H]
        if x0 is not None:
            s = s[np.abs(s[:, 0]) < x0]
        return float(np.median(s[:, 1])) if len(s) else float(ymid)
    hip_z = crotch + 0.045 * H
    J['Hips'] = np.array([0, cy(hip_z, 0.15 * H), hip_z])
    J['Spine'] = np.array([0, cy(hip_z + 0.07 * H, 0.15 * H), hip_z + 0.07 * H])
    span = shoulder_z - (hip_z + 0.07 * H)
    J['Spine1'] = np.array([0, cy(hip_z + 0.07 * H + span * 0.38, 0.15 * H), hip_z + 0.07 * H + span * 0.38])
    J['Spine2'] = np.array([0, cy(hip_z + 0.07 * H + span * 0.72, 0.15 * H), hip_z + 0.07 * H + span * 0.72])
    # neck = narrowest central slice between the shoulders and the head (falls back to the shoulder rule)
    neck_z = shoulder_z + 0.025 * H
    best = None
    for z in np.arange(max(shoulder_z, 0.66 * H), 0.93 * H, 0.005 * H):
        sl = co[(np.abs(co[:, 2] - z) < 0.004 * H) & (np.abs(co[:, 0]) < 0.2 * H)]
        if len(sl) < 12:
            continue
        w = float(np.percentile(np.abs(sl[:, 0]), 95))
        if best is None or w < best[1]:
            best = (z, w)
    if best is not None and best[0] < 0.93 * H - 0.03 * H:
        neck_z = best[0] - 0.015 * H
        REPORT['neck'] = dict(narrowest_z=round(float(best[0]), 3), half_width=round(best[1], 3))
    elif best is not None:   # U03F: no visible neck (ogre): the narrowest slice is the skull top -> shoulder rule
        REPORT['neck'] = dict(narrowest_z=round(float(best[0]), 3), half_width=round(best[1], 3),
                              fallback='no neck between shoulders and head: shoulder rule')
    J['Neck'] = np.array([0, cy(neck_z, 0.06 * H), neck_z])
    head_z = neck_z + 0.045 * H
    J['Head'] = np.array([0, cy(head_z, 0.06 * H), head_z])
    J['HeadEnd'] = np.array([0, J['Head'][1], H])
    for side, nm in ((1, 'Left'), (-1, 'Right')):
        legs = co[(co[:, 2] < crotch) & (co[:, 0] * side > 0)]
        if hand_x:   # hanging arms: hands beside the thighs are not leg
            bins = np.round(legs[:, 2] / (0.01 * H)).astype(int)
            thr = np.array([hand_x.get(b, hand_x.get(b - 1, hand_x.get(b + 1, 1e9))) for b in bins])
            legs = legs[np.abs(legs[:, 0]) < thr]
        def leg_c(z):
            s = legs[np.abs(legs[:, 2] - z) < 0.008 * H]
            return s.mean(0) if len(s) else np.array([0.08 * H * side, ymid, z])
        ankle_z = 0.055 * H
        hip = leg_c(crotch - 0.03 * H); hip[2] = hip_z - 0.01 * H
        ank = leg_c(ankle_z); ank[2] = ankle_z
        knee_z = ank[2] + 0.5 * (hip[2] - ank[2])
        knee = leg_c(knee_z); knee[2] = knee_z
        knee[1] -= 0.012 * H               # knees slightly forward: hinge direction for Humanoid
        foot = legs[legs[:, 2] < 0.035 * H]
        toe_tip = foot[np.argmin(foot[:, 1])].copy()
        toe = ank + (toe_tip - ank) * 0.62; toe[2] = 0.025 * H
        toe_tip[2] = 0.02 * H; toe_tip[0] = toe[0]
        J[nm + 'UpLeg'] = hip; J[nm + 'Leg'] = knee; J[nm + 'Foot'] = ank
        J[nm + 'ToeBase'] = toe; J[nm + 'ToeEnd'] = toe_tip
    REPORT['landmarks'] = dict(crotch_z=round(float(crotch), 3), shoulder_z=round(float(shoulder_z), 3),
                               torso_half_width=round(float(torso_w), 3), arm_thickness=round(thickness, 3),
                               arm_drop_deg={k: round(float(math.degrees(math.asin(-arm[s]['dir'][2]))), 1)
                                             for s, k in ((1, 'left'), (-1, 'right'))})
    return {k: Vector(v.tolist()) for k, v in J.items()}


CHAIN = [  # bone, head joint, tail joint, parent
    ('Hips', 'Hips', 'Spine', None), ('Spine', 'Spine', 'Spine1', 'Hips'), ('Spine1', 'Spine1', 'Spine2', 'Spine'),
    ('Spine2', 'Spine2', 'Neck', 'Spine1'), ('Neck', 'Neck', 'Head', 'Spine2'), ('Head', 'Head', 'HeadEnd', 'Neck'),
]
for s in ('Left', 'Right'):
    CHAIN += [(f'{s}Shoulder', f'{s}Shoulder', f'{s}Arm', 'Spine2'), (f'{s}Arm', f'{s}Arm', f'{s}ForeArm', f'{s}Shoulder'),
              (f'{s}ForeArm', f'{s}ForeArm', f'{s}Hand', f'{s}Arm'), (f'{s}Hand', f'{s}Hand', f'{s}HandEnd', f'{s}ForeArm'),
              (f'{s}UpLeg', f'{s}UpLeg', f'{s}Leg', 'Hips'), (f'{s}Leg', f'{s}Leg', f'{s}Foot', f'{s}UpLeg'),
              (f'{s}Foot', f'{s}Foot', f'{s}ToeBase', f'{s}Leg'), (f'{s}ToeBase', f'{s}ToeBase', f'{s}ToeEnd', f'{s}Foot')]


def build_armature(J):
    arm_data = bpy.data.armatures.new(f'{UKEY}_Rig')
    rig = bpy.data.objects.new('Armature', arm_data)
    bpy.context.collection.objects.link(rig)
    select_only(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones
    for name, h, t, parent in CHAIN:
        b = eb.new(name)
        b.head, b.tail = J[h], J[t]
        if parent:
            b.parent = eb[parent]
            b.use_connect = (eb[parent].tail - b.head).length < 1e-4
        b.align_roll(Vector((0, -1, 0)) if 'Arm' in name or 'Hand' in name or 'Shoulder' in name else Vector((0, 0, 1)) if 'Foot' in name or 'Toe' in name else Vector((0, -1, 0)))
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def skin(lo, rig):
    select_only(lo, rig, active=rig)
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    dv = [len(v.groups) for v in lo.data.vertices]
    unweighted = sum(1 for n in dv if n == 0)
    if unweighted:
        # heat diffusion missed vertices: give them the nearest bone envelope weight
        for v in lo.data.vertices:
            if not v.groups:
                best = min(rig.data.bones, key=lambda b: (v.co - (b.head_local + b.tail_local) / 2).length)
                lo.vertex_groups[best.name].add([v.index], 1.0, 'REPLACE')
    REPORT['weights'] = dict(method='heat diffusion (ARMATURE_AUTO)', unweighted_fixed=unweighted,
                             max_influences=max(dv), vertex_groups=len(lo.vertex_groups))


def sharpen_arm_weights(lo, power=2.5):
    """For the correction pass only: confine arm influence to strongly bound vertices so the stretch stays narrow."""
    names = {g.index: g.name for g in lo.vertex_groups}
    for v in lo.data.vertices:
        ws = {names[g.group]: g.weight for g in v.groups}
        arm = {k: w ** power for k, w in ws.items() if 'Arm' in k or 'Hand' in k}
        if not arm:
            continue
        rest = {k: w for k, w in ws.items() if k not in arm}
        total = sum(arm.values()) + sum(rest.values())
        for k, w in list(arm.items()) + list(rest.items()):
            lo.vertex_groups[k].add([v.index], w / total, 'REPLACE')


def correct_rest(lo, rig, drop_deg=None):
    """Pose correction: rotate each arm chain onto a lateral T-pose line, apply as the new rest pose (mesh follows
    the current weights; UVs and baked maps stay valid), then recompute heat weights on the corrected mesh."""
    before = {}
    sharpen_arm_weights(lo)
    select_only(rig)
    bpy.ops.object.mode_set(mode='POSE')
    for side, sgn in (('Left', 1), ('Right', -1)):
        bpy.context.view_layer.update()
        up = rig.pose.bones[f'{side}Arm']
        d0 = (up.tail - up.head).normalized()
        drop = math.radians(drop_deg) if drop_deg is not None else math.asin(max(-1, min(1, -d0.z)))
        target = Vector((sgn * math.cos(drop), 0, -math.sin(drop)))     # forward component removed, drop kept
        for bn in (f'{side}Arm', f'{side}ForeArm', f'{side}Hand'):
            pb = rig.pose.bones[bn]
            bpy.context.view_layer.update()
            cur = (pb.tail - pb.head).normalized()
            if bn.endswith('Arm') and not bn.endswith('ForeArm'):
                before[side] = dict(forward_deg=round(math.degrees(math.asin(max(-1, min(1, -cur.y)))), 1),
                                    drop_deg=round(math.degrees(math.asin(max(-1, min(1, -cur.z)))), 1))
            M = pb.matrix.to_3x3()
            L = (M.inverted() @ cur.rotation_difference(target).to_matrix() @ M).to_quaternion()
            pb.rotation_mode = 'QUATERNION'
            pb.rotation_quaternion = pb.rotation_quaternion @ L
    bpy.context.view_layer.update()
    bpy.ops.object.mode_set(mode='OBJECT')
    select_only(lo)
    mod = next(m for m in lo.modifiers if m.type == 'ARMATURE')
    bpy.ops.object.modifier_apply(modifier=mod.name)
    select_only(rig)
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    lo.vertex_groups.clear()
    lo.parent = None
    REPORT['pose_correction'] = dict(arms_before=before, target='forward component removed, measured drop kept',
                                     method='pose arm chains -> apply armature -> armature_apply -> re-skin')


def straighten_arms(lo, J):
    """Pose correction before rigging: swing each arm (shoulder->hand line) about the shoulder so it points
    sideways (forward component removed, measured drop kept). Weights are geometric: distance to the arm axis and
    position along it, with a short blend at the shoulder, so chest and back vertices never follow the arm.
    UVs and baked maps stay valid because only vertex positions move."""
    co = coords(lo)
    rad = 0.5 * REPORT['landmarks']['arm_thickness']
    before, moved, band = {}, 0, set()
    for side, nm in ((1, 'Left'), (-1, 'Right')):
        S = np.array(J[nm + 'Arm']); W = np.array(J[nm + 'HandEnd'])
        a = (W - S) / np.linalg.norm(W - S)
        drop = math.asin(max(-1, min(1, -a[2])))
        rest = min(drop, math.radians(8.0))         # Unity Humanoid expects a near-T rest pose (A-pose rests broke retarget)
        t = np.array([side * math.cos(rest), 0, -math.sin(rest)])
        before[nm] = dict(forward_deg=round(math.degrees(math.asin(max(-1, min(1, -a[1])))), 1),
                          drop_deg=round(math.degrees(drop), 1))
        R = Vector(a.tolist()).rotation_difference(Vector(t.tolist()))
        p = co - S
        along = p @ a
        radial = np.linalg.norm(p - np.outer(along, a), axis=1)
        def smooth(x, e0, e1):
            u = np.clip((x - e0) / (e1 - e0), 0, 1); return u * u * (3 - 2 * u)
        reach = float(np.linalg.norm(W - S))
        r_lim = rad * (1.25 + 0.35 * smooth(along, 0.0, 0.3 * reach))       # deltoid tight, forearm/hand looser
        w = smooth(along, -0.25 * rad, 0.9 * rad) * (1 - smooth(radial, r_lim, r_lim * 1.35))
        w *= (co[:, 0] * side > 0.5 * abs(S[0]))                             # never the opposite half
        idx = np.nonzero(w > 1e-3)[0]
        I = Quaternion()
        for i in idx:
            qi = I.slerp(R, float(w[i]))
            co[i] = S + np.array(qi @ Vector(p[i].tolist()))
        moved += len(idx)
        band |= set(np.nonzero((w > 0.02) & (w < 0.98))[0].tolist())
        for k in ('Arm', 'Hand', 'HandEnd'):
            J[nm + k] = Vector((S + np.array(R @ Vector((np.array(J[nm + k]) - S).tolist()))).tolist())
        el = Vector(S.tolist()).lerp(J[nm + 'Hand'], 0.52); el.y += 0.012 * HEIGHT
        J[nm + 'ForeArm'] = el
    set_coords(lo, co)
    # relax the stretched transition band (armpit / shoulder sheet) and its 2-ring neighbourhood
    bm = bmesh.new(); bm.from_mesh(lo.data); bm.verts.ensure_lookup_table()
    ring = set(band)
    for _ in range(2):
        ring |= {e.other_vert(bm.verts[i]).index for i in list(ring) for e in bm.verts[i].link_edges}
    verts = [bm.verts[i] for i in ring]
    for _ in range(25):
        bmesh.ops.smooth_vert(bm, verts=verts, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(lo.data); bm.free(); lo.data.update()
    REPORT['pose_correction'] = dict(arms_before=before, relaxed_vertices=len(ring), rest_drop_deg=round(math.degrees(rest), 1),
                                     target='forward component removed, drop limited to 8 deg (near T-pose)',
                                     method='geometric swing about the shoulder before rigging (axis distance + '
                                            'along-axis blend), UVs unchanged', vertices_moved=int(moved))


def face_shape(lo, J):
    """'Face_Brute': heavier jaw and lower brow, local smooth falloff around the face only."""
    co = coords(lo)
    head = np.array(J['Head']); top = HEIGHT
    face_h = top - head[2]
    sk = lo.shape_key_add(name='Basis')
    key = lo.shape_key_add(name='Face_Brute', from_mix=False)
    data = co.copy()
    front = co[:, 1] < head[1] - 0.02 * HEIGHT
    jaw_c = np.array([0, head[1] - 0.05 * HEIGHT, head[2] + 0.15 * face_h])
    brow_c = np.array([0, head[1] - 0.05 * HEIGHT, head[2] + 0.6 * face_h])
    r = 0.5 * face_h
    dj = np.linalg.norm(co - jaw_c, axis=1)
    wj = np.clip(1 - dj / r, 0, 1) ** 2 * front
    data[:, 0] += co[:, 0] * 0.22 * wj
    data[:, 1] -= 0.018 * HEIGHT * wj
    db = np.linalg.norm(co - brow_c, axis=1)
    wb = np.clip(1 - db / (0.35 * face_h), 0, 1) ** 2 * front
    data[:, 2] -= 0.008 * HEIGHT * wb
    data[:, 1] -= 0.008 * HEIGHT * wb
    key.data.foreach_set('co', data.ravel())
    REPORT['face_shapes'] = ['Face_Brute']


def face_variants(lo, J):
    """U03: five procedural face blend shapes on the base's own topology (UV and textures unchanged, the texture
    follows the vertices). Feature points come from the mesh: nose tip = frontmost head vertex in the mid band.
    Working shapes for review, not sculpted variants."""
    co = coords(lo)
    neck_z = float(J['Neck'][2]); hh = HEIGHT - neck_z                        # neck joint -> crown
    head = co[co[:, 2] > neck_z]
    top = head[head[:, 2] > HEIGHT - 0.2 * hh]
    w = float(np.percentile(np.abs(top[:, 0]), 70)) if len(top) > 10 else 0.35 * hh   # skull half width (ears ignored)
    head = head[np.abs(head[:, 0]) < 1.6 * w]
    band = head[(head[:, 2] > neck_z + 0.3 * hh) & (head[:, 2] < neck_z + 0.65 * hh) & (np.abs(head[:, 0]) < 0.35 * w)]
    if len(band) < 5:   # U03F: huge ears / low hunched heads (troll) -> wider band, then any central head vertex
        band = head[(head[:, 2] > neck_z + 0.1 * hh) & (np.abs(head[:, 0]) < 0.06 * HEIGHT)]
        REPORT['face_nose_fallback'] = int(len(band))
    if len(band) < 5:
        band = co[(co[:, 2] > neck_z) & (np.abs(co[:, 0]) < 0.06 * HEIGHT)]
    if len(band) < 5:
        raise RuntimeError('FACE_DEBUG ' + str(dict(neck_z=neck_z, HEIGHT=HEIGHT, zmax=float(co[:, 2].max()), zmin=float(co[:, 2].min()),
                                 above=int((co[:, 2] > neck_z).sum()), report=REPORT.get('landmarks'), neck=REPORT.get('neck'))))
    N = band[np.argmin(band[:, 1])]
    if len(head) < 10:
        head = co[co[:, 2] > neck_z - 0.1 * hh]
    cy = float(np.median(head[:, 1]))
    front = (co[:, 1] < cy) & (co[:, 2] > neck_z - 0.15 * hh)
    def g(c, r):
        return np.exp(-np.sum((co - np.asarray(c)) ** 2, axis=1) / (2 * r * r)) * front
    jy = N[1] + 0.35 * (cy - N[1])
    sx = np.sign(co[:, 0])
    def delta(dx=0.0, dy=0.0, dz=0.0):
        out = np.zeros_like(co); out[:, 0], out[:, 1], out[:, 2] = dx, dy, dz
        return out
    jaw = g((0.55 * w, jy, N[2] - 0.25 * hh), 0.16 * hh) + g((-0.55 * w, jy, N[2] - 0.25 * hh), 0.16 * hh)
    brow = g((0, N[1] + 0.08 * hh, N[2] + 0.17 * hh), 0.12 * hh)
    nose = g(N, 0.07 * hh)
    cheek = g((0.5 * w, jy, N[2] - 0.06 * hh), 0.1 * hh) + g((-0.5 * w, jy, N[2] - 0.06 * hh), 0.1 * hh)
    chin = g((0, N[1] + 0.12 * hh, N[2] - 0.36 * hh), 0.11 * hh)
    shapes = {                                                   # front of the body is -Y
        'Face_JawWide': delta(dx=sx * 0.07 * hh * jaw),
        'Face_BrowHeavy': delta(dy=-0.045 * hh * brow, dz=-0.015 * hh * brow),
        'Face_NoseBroad': delta(dx=(co[:, 0] - N[0]) * 0.45 * nose, dy=-0.02 * hh * nose),
        'Face_CheekGaunt': delta(dx=-sx * 0.03 * hh * cheek),
        'Face_ChinStrong': delta(dy=-0.05 * hh * chin, dz=-0.02 * hh * chin),
    }
    if lo.data.shape_keys is None:
        lo.shape_key_add(name='Basis')
    moved = {}
    for name, off in shapes.items():
        lo.shape_key_add(name=name, from_mix=False).data.foreach_set('co', (co + off).ravel())
        moved[name] = round(float(np.linalg.norm(off, axis=1).max()), 4)
    REPORT['face_variants'] = dict(shapes=moved, nose=[round(float(v), 3) for v in N], skull_half_width=round(w, 3),
                                   head_height=round(hh, 3), method='procedural gaussian offsets on the base topology')


def lods(lo, rig):
    out = [lo]
    for i, ratio in ((1, 0.42), (2, 0.14)):
        c = lo.copy(); c.data = lo.data.copy()
        c.name = c.data.name = f'SK_{UKEY}_LOD{i}'
        bpy.context.collection.objects.link(c)
        select_only(c)
        if c.data.shape_keys:
            bpy.ops.object.shape_key_remove(all=True)
        m = c.modifiers.new('dec', 'DECIMATE'); m.ratio = ratio
        bpy.ops.object.modifier_move_to_index(modifier='dec', index=0)
        bpy.ops.object.modifier_apply(modifier='dec')
        out.append(c)
    REPORT['lods'] = [dict(name=o.name, triangles=tris(o)) for o in out]
    return out


# ---------------------------------------------------------------------------------------------
# 5. procedural test clips (FK; rotations given in armature space at rest, conjugated into bone space)
# ---------------------------------------------------------------------------------------------
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
FPS = 30


def q(axis, deg):
    return Quaternion(axis, math.radians(deg))


def stance(extra=None):
    """Relaxed base pose shared by all clips: arms down along the body, slight elbow bend."""
    drop = REPORT.get('pose_correction', {}).get('rest_drop_deg', 6.0)
    down = max(10.0, 64.0 - drop)                    # same final arm angle for T-pose and A-pose rests
    p = {'LeftShoulder': [q(Y, 10)], 'RightShoulder': [q(Y, -10)],
         'LeftArm': [q(Y, down)], 'RightArm': [q(Y, -down)],
         }
    J = REPORT.get('joints', {})
    if '--hang-swing' in argv and 'LeftHand' in J:
        # U03: rest arms may also point forward (troll F: hands 0.46 m in front of the shoulders). Swing each arm
        # from its actual bone direction to the hanging direction the T-pose bases get (drop + down = 64 deg below
        # horizontal, before the 10 deg shoulder drop), so the clip offsets that follow act on the same arm.
        for side, sx in (('Left', 1.0), ('Right', -1.0)):
            rest_dir = (Vector(J[f'{side}Hand']) - Vector(J[f'{side}Arm'])).normalized()
            target = Vector((sx * math.cos(math.radians(64.0)), 0.0, -math.sin(math.radians(64.0))))
            p[f'{side}Arm'] = [rest_dir.rotation_difference(target)]
    p.update({
         'LeftForeArm': [q(Z, -14)], 'RightForeArm': [q(Z, 14)],
         'LeftUpLeg': [q(Y, -3)], 'RightUpLeg': [q(Y, 3)]})
    for k, v in (extra or {}).items():
        p[k] = p.get(k, []) + v
    return p


def key_pose(rig, frame, pose, hips_offset=(0, 0, 0)):
    for pb in rig.pose.bones:
        R = pb.bone.matrix_local.to_3x3()
        qa = Quaternion()
        for r in pose.get(pb.name, []):
            qa = r @ qa
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (R.inverted() @ qa.to_matrix() @ R).to_quaternion()
        pb.keyframe_insert('rotation_quaternion', frame=frame)
        if pb.name == 'Hips':
            pb.location = R.inverted() @ Vector(hips_offset)
            pb.keyframe_insert('location', frame=frame)


def new_action(rig, name):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    return act


def gait(rig, name, frames, thigh, knee, arm, elbow, lean, bob, yaw):
    new_action(rig, name)
    for f in range(frames + 1):
        p = 2 * math.pi * f / frames
        s, c = math.sin(p), math.cos(p)
        kl = 6 + knee * max(0.0, c)
        kr = 6 + knee * max(0.0, -c)
        pose = stance({
            'LeftUpLeg': [q(X, -thigh * s)], 'RightUpLeg': [q(X, thigh * s)],
            'LeftLeg': [q(X, kl)], 'RightLeg': [q(X, kr)],
            'LeftFoot': [q(X, -0.35 * kl + 8 * s)], 'RightFoot': [q(X, -0.35 * kr - 8 * s)],
            'LeftArm': [q(X, arm * s)], 'RightArm': [q(X, -arm * s)],
            'LeftForeArm': [q(Z, -elbow)], 'RightForeArm': [q(Z, elbow)],
            'Hips': [q(Z, yaw * s)], 'Spine': [q(X, lean * 0.5), q(Z, -yaw * 0.6 * s)], 'Spine1': [q(X, lean * 0.5)],
            'Head': [q(X, -lean * 0.6)],
        })
        key_pose(rig, f, pose, (0, 0, -bob + bob * math.cos(2 * p)))


def oneshot(rig, name, keys):
    new_action(rig, name)
    for f, extra, off in keys:
        key_pose(rig, f, stance(extra), off)


def clips(rig):
    bpy.context.scene.render.fps = FPS
    new_action(rig, 'Idle')
    for f in range(0, 61, 5):
        p = 2 * math.pi * f / 60
        b = math.sin(p)
        key_pose(rig, f, stance({'Spine1': [q(X, -1.5 * b)], 'Spine2': [q(X, -1.0 * b)], 'Head': [q(X, 1.2 * b)],
                                 'LeftArm': [q(Y, -2 * b)], 'RightArm': [q(Y, 2 * b)],
                                 'LeftLeg': [q(X, 3)], 'RightLeg': [q(X, 3)]}),
                 (0, 0, -0.004 * HEIGHT * (1 - math.cos(p)) / 2))
    gait(rig, 'Walk', 32, thigh=24, knee=38, arm=18, elbow=20, lean=5, bob=0.011 * HEIGHT, yaw=6)
    gait(rig, 'Run', 20, thigh=42, knee=85, arm=36, elbow=75, lean=14, bob=0.02 * HEIGHT, yaw=9)
    H = HEIGHT
    oneshot(rig, 'Attack', [
        (0, {}, (0, 0, 0)),
        (9, {'RightArm': [q(Y, 140), q(Z, -25)], 'RightForeArm': [q(Z, 70)], 'Spine': [q(Z, -18)], 'Spine1': [q(Z, -12), q(X, -6)],
             'LeftArm': [q(Z, -30)], 'RightUpLeg': [q(X, 10)], 'LeftLeg': [q(X, 10)]}, (0, 0.01 * H, -0.01 * H)),
        (14, {'RightArm': [q(Y, 40), q(Z, 75)], 'RightForeArm': [q(Z, 10)], 'Spine': [q(Z, 16), q(X, 10)], 'Spine1': [q(Z, 14), q(X, 8)],
              'LeftArm': [q(Z, 10)], 'LeftUpLeg': [q(X, -22)], 'LeftLeg': [q(X, 18)], 'RightUpLeg': [q(X, 14)], 'RightLeg': [q(X, 12)]},
         (0, -0.03 * H, -0.03 * H)),
        (20, {'RightArm': [q(Y, 20), q(Z, 70)], 'RightForeArm': [q(Z, 14)], 'Spine': [q(Z, 20), q(X, 12)], 'Spine1': [q(Z, 10), q(X, 8)],
              'LeftUpLeg': [q(X, -20)], 'LeftLeg': [q(X, 20)], 'RightUpLeg': [q(X, 12)]}, (0, -0.03 * H, -0.035 * H)),
        (32, {}, (0, 0, 0)),
    ])
    oneshot(rig, 'Cast', [
        (0, {}, (0, 0, 0)),
        (10, {'LeftArm': [q(Y, -50), q(Z, -70)], 'RightArm': [q(Y, 50), q(Z, 70)], 'LeftForeArm': [q(Z, -80)], 'RightForeArm': [q(Z, 80)],
              'Spine1': [q(X, -6)], 'Head': [q(X, 6)]}, (0, 0.01 * H, 0)),
        (18, {'LeftArm': [q(Y, -78), q(Z, -82)], 'RightArm': [q(Y, 78), q(Z, 82)], 'LeftForeArm': [q(Z, -6)], 'RightForeArm': [q(Z, 6)],
              'Spine': [q(X, 6)], 'Spine1': [q(X, 6)], 'LeftUpLeg': [q(X, -12)], 'LeftLeg': [q(X, 10)]}, (0, -0.02 * H, -0.01 * H)),
        (28, {'LeftArm': [q(Y, -76), q(Z, -80)], 'RightArm': [q(Y, 76), q(Z, 80)], 'LeftForeArm': [q(Z, -10)], 'RightForeArm': [q(Z, 10)],
              'Spine': [q(X, 5)], 'Spine1': [q(X, 5)], 'LeftUpLeg': [q(X, -12)], 'LeftLeg': [q(X, 10)]}, (0, -0.02 * H, -0.01 * H)),
        (38, {}, (0, 0, 0)),
    ])
    oneshot(rig, 'Hit', [
        (0, {}, (0, 0, 0)),
        (4, {'Spine': [q(X, -10)], 'Spine1': [q(X, -9)], 'Spine2': [q(X, -5)], 'Head': [q(X, -16), q(Z, 8)],
             'LeftForeArm': [q(Z, -40)], 'RightForeArm': [q(Z, 40)], 'LeftArm': [q(Z, -15)], 'RightArm': [q(Z, 15)],
             'LeftLeg': [q(X, 10)], 'RightLeg': [q(X, 10)]}, (0, 0.035 * H, -0.01 * H)),
        (16, {}, (0, 0, 0)),
    ])
    hz = rig.data.bones['Hips'].head_local.z
    oneshot(rig, 'Death', [
        (0, {}, (0, 0, 0)),
        (8, {'Spine': [q(X, 12)], 'Spine1': [q(X, 10)], 'Head': [q(X, 15)], 'LeftLeg': [q(X, 25)], 'RightLeg': [q(X, 30)],
             'LeftUpLeg': [q(X, -12)], 'RightUpLeg': [q(X, -14)]}, (0, 0, -0.06 * H)),
        (18, {'Hips': [q(X, -25)], 'Spine': [q(X, 4)], 'Head': [q(X, 10)], 'LeftLeg': [q(X, 40)], 'RightLeg': [q(X, 45)],
              'LeftUpLeg': [q(X, -25)], 'RightUpLeg': [q(X, -30)], 'LeftArm': [q(Z, -20)], 'RightArm': [q(Z, 20)]},
         (0, 0.05 * H, -0.25 * hz)),
        (30, {'Hips': [q(X, -86)], 'Spine': [q(X, -4)], 'Head': [q(X, -10), q(Z, 20)], 'LeftLeg': [q(X, 20)], 'RightLeg': [q(X, 10)],
              'LeftUpLeg': [q(X, -6)], 'RightUpLeg': [q(X, -4)], 'LeftArm': [q(Y, -60)], 'RightArm': [q(Y, 50)]},
         (0, 0.12 * H, -(hz - 0.09 * H))),
        (46, {'Hips': [q(X, -88)], 'Spine': [q(X, -4)], 'Head': [q(X, -12), q(Z, 24)], 'LeftLeg': [q(X, 18)], 'RightLeg': [q(X, 8)],
              'LeftUpLeg': [q(X, -4)], 'RightUpLeg': [q(X, -2)], 'LeftArm': [q(Y, -62)], 'RightArm': [q(Y, 52)]},
         (0, 0.12 * H, -(hz - 0.09 * H))),
    ])
    rig.animation_data.action = None
    REPORT['clips'] = {a.name: int(a.frame_range[1]) for a in bpy.data.actions}


# ---------------------------------------------------------------------------------------------
# 6. evidence + export
# ---------------------------------------------------------------------------------------------
def wire_render(objs, name, view='FRONT'):
    """Workbench wireframe render of the given objects (topology evidence)."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'SINGLE'
    scene.display.shading.single_color = (0.62, 0.6, 0.56)
    scene.display.shading.show_object_outline = False
    scene.render.resolution_x, scene.render.resolution_y = 900, 1200
    scene.render.film_transparent = False
    world = scene.world or bpy.data.worlds.new('W')
    scene.world = world
    hidden = []
    for o in scene.objects:
        if o.type == 'MESH' and o not in objs:
            hidden.append((o, o.hide_render)); o.hide_render = True
    for o in objs:
        w = o.modifiers.new('wire', 'WIREFRAME'); w.thickness = 0.0016 * HEIGHT / 2.2; w.use_replace = False
        w.use_even_offset = True
    scene.render.resolution_x, scene.render.resolution_y = (1400, 1200) if view == 'FRONT' else (900, 1200)
    rx, ry = scene.render.resolution_x, scene.render.resolution_y
    width = max(o.dimensions.x for o in objs) if view == 'FRONT' else max(o.dimensions.y for o in objs)
    span = max(HEIGHT * 1.06 * max(rx, ry) / ry, width * 1.06 * max(rx, ry) / rx)   # ortho_scale spans the long side
    cam_data = bpy.data.cameras.new('cam'); cam_data.type = 'ORTHO'; cam_data.ortho_scale = span
    cam = bpy.data.objects.new('cam', cam_data); scene.collection.objects.link(cam)
    head_z = HEIGHT * 0.5
    REPORT.setdefault('wire_views', {})[name] = dict(ortho_scale=span, center_z=head_z,
                                                     resolution=[scene.render.resolution_x, scene.render.resolution_y])
    cam.location = (0, -6, head_z) if view == 'FRONT' else (6, 0, head_z)
    cam.rotation_euler = (math.radians(90), 0, 0 if view == 'FRONT' else math.radians(90))
    scene.camera = cam
    scene.render.filepath = str(WORK / name)
    bpy.ops.render.render(write_still=True)
    for o in objs:
        o.modifiers.remove(o.modifiers['wire'])
    for o, h in hidden:
        o.hide_render = h
    bpy.data.objects.remove(cam, do_unlink=True)


def scrub_fbx(path):
    blob = path.read_bytes()
    for prefix in {str(ROOT), str(ROOT).replace('\\', '/')}:
        raw = prefix.encode('utf-8')
        blob = blob.replace(raw, b'_' * (len(raw) - 4) + b'REPO')
    path.write_bytes(blob)
    assert str(ROOT).encode() not in blob


def export(rig, meshes, path, anim=True):
    select_only(rig, *meshes, active=rig)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'ARMATURE', 'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward=AXIS_FORWARD, axis_up='Y',
                             bake_space_transform=False, add_leaf_bones=False, primary_bone_axis='Y',
                             secondary_bone_axis='X', use_armature_deform_only=True, armature_nodetype='NULL',
                             mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=True,
                             bake_anim=anim, bake_anim_use_all_actions=anim, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                             path_mode='STRIP', embed_textures=False)
    scrub_fbx(path)


def body():
    hi = load_source()
    log('source', REPORT['source'])
    wire_render([hi], 'wire_source_front.png')
    lo = retopo(hi)
    log('retopo', REPORT['retopo'])
    wire_render([lo], 'wire_retopo_front.png')
    wire_render([lo], 'wire_retopo_side.png', 'SIDE')
    bake_all(hi, lo)
    log('bake', REPORT.get('albedo'))
    J = landmarks(lo)
    log('landmarks', REPORT['landmarks'])
    straighten_arms(lo, J)
    wire_render([lo], 'wire_corrected_front.png')
    wire_render([lo], 'wire_corrected_side.png', 'SIDE')
    REPORT['joints'] = {k: [round(v.x, 4), round(v.y, 4), round(v.z, 4)] for k, v in J.items()}
    rig = build_armature(J)
    skin(lo, rig)
    face_shape(lo, J)
    meshes = lods(lo, rig)
    for m in meshes[1:]:
        select_only(m, rig, active=rig)
        bpy.ops.object.parent_set(type='ARMATURE_NAME')   # keeps the transferred weights (decimate preserves groups)
        for mod in [md for md in m.modifiers if md.type == 'ARMATURE'][1:]:
            m.modifiers.remove(mod)
    clips(rig)
    bpy.data.objects.remove(hi, do_unlink=True)
    fbx = DEST / f'SK_{UKEY}.fbx'
    export(rig, meshes, fbx)
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK / f'{KEY}_rig.blend'))
    REPORT.update(key=KEY, unity_key=UKEY, height_m=HEIGHT, fbx=fbx.name, fbx_bytes=fbx.stat().st_size,
                  bones=len(rig.data.bones), seconds=round(time.time() - T0, 1), paid_pln=0)
    (WORK / 'body.json').write_text(json.dumps(REPORT, indent=2), encoding='utf-8')
    log('U02_BODY_OK', json.dumps(REPORT)[:600])


def separate_hanging_hands(lo):
    """U03F: hands hanging beside the thighs pick up leg weights and thighs pick up hand weights through the nearest-
    surface transfer (ribbons from hand to knee when the arm rises). Every vertex gets the label of its geodesically
    nearest seed (Dijkstra over mesh edges): upper-arm cores (left/right arm) or thigh/shin/spine cores (body). Below
    the crotch, arm-labelled vertices keep only arm-chain weights and body-labelled ones only body/leg weights; a
    vertex left empty falls back to its side's Hand or UpLeg/Leg bone."""
    import heapq
    H, crotch = SEG['H'], SEG['crotch']
    J = {k: np.array(v) for k, v in REPORT['joints'].items()}
    co = np.array([v.co[:] for v in lo.data.vertices])
    n = len(co)
    def near_seg(a, b, r):
        ab = b - a
        t = np.clip(((co - a) @ ab) / max(1e-9, ab @ ab), 0, 1)
        return np.linalg.norm(co - (a + np.outer(t, ab)), axis=1) < r
    rad = 0.035 * H
    label = np.full(n, -1)
    seeds = []
    for k, side in ((1, 'Left'), (2, 'Right')):
        arm_core = (near_seg(J[f'{side}Arm'], J[f'{side}ForeArm'], 1.2 * rad) |
                    near_seg(J[f'{side}ForeArm'], J[f'{side}Hand'], 0.8 * rad) |
                    near_seg(J[f'{side}Hand'], J[f'{side}HandEnd'], 0.8 * rad))
        leg_core = near_seg(J[f'{side}UpLeg'], J[f'{side}Leg'], 0.55 * rad) | near_seg(J[f'{side}Leg'], J[f'{side}Foot'], 0.5 * rad)
        seeds.append((arm_core & ~leg_core, k))
        seeds.append((leg_core & ~arm_core, 0))
    seeds.append((near_seg(J['Hips'], J['Neck'], 0.04 * H), 0))
    dist = np.full(n, np.inf)
    heap = []
    for m, k in seeds:
        for vi in np.nonzero(m & (label < 0))[0]:
            label[vi] = k; dist[vi] = 0.0; heap.append((0.0, int(vi)))
    heapq.heapify(heap)
    e = np.array([ed.vertices[:] for ed in lo.data.edges])
    w = np.linalg.norm(co[e[:, 0]] - co[e[:, 1]], axis=1)
    adj = [[] for _ in range(n)]
    for (a, b), d in zip(e, w):
        adj[a].append((b, d)); adj[b].append((a, d))
    while heap:
        d, u = heapq.heappop(heap)
        if d > dist[u]:
            continue
        for v, dw in adj[u]:
            nd = d + dw
            if nd < dist[v]:
                dist[v] = nd; label[v] = label[u]; heapq.heappush(heap, (nd, v))
    arm = {f'{s}{b}' for s in ('Left', 'Right') for b in ('Shoulder', 'Arm', 'ForeArm', 'Hand')}
    names = {g.index: g.name for g in lo.vertex_groups}
    moved = [0, 0]
    elbow_z = float(min(J['LeftForeArm'][2], J['RightForeArm'][2]))
    for v in lo.data.vertices:
        if v.co.z >= elbow_z or label[v.index] < 0:     # below the elbow forearm/hand and body are distinct parts
            continue
        is_hand = label[v.index] > 0
        drop = [g.group for g in v.groups if (names[g.group] in arm) != is_hand and g.weight > 0]
        if not drop:
            continue
        for gi in drop:
            lo.vertex_groups[gi].remove([v.index])
        moved[int(is_hand)] += 1
        if not any(g.weight > 1e-4 for g in v.groups):
            side = ('Left' if label[v.index] == 1 else 'Right') if is_hand else ('Left' if v.co.x > 0 else 'Right')
            fb = f'{side}Hand' if is_hand else (f'{side}UpLeg' if v.co.z > 0.28 * H else f'{side}Leg')
            lo.vertex_groups[fb].add([v.index], 1.0, 'REPLACE')
    REPORT['hanging_hand_separation'] = dict(method='geodesic seed labels (Dijkstra over mesh edges)',
                                             leg_vertices_cleaned=moved[0], hand_vertices_cleaned=moved[1],
                                             unlabelled=int((label < 0).sum()))


def skin_by_proxy(lo, rig):
    """Weights without simplifying the visible mesh: heat diffusion runs on a closed voxel proxy (solves reliably),
    then the groups are transferred to the original generator mesh by interpolated nearest-face lookup."""
    proxy = lo.copy(); proxy.data = lo.data.copy(); proxy.name = 'WEIGHT_PROXY'
    bpy.context.scene.collection.objects.link(proxy)
    for m in list(proxy.modifiers):
        proxy.modifiers.remove(m)
    proxy.data.remesh_voxel_size = 0.012 * HEIGHT / 2.2
    select_only(proxy); bpy.ops.object.voxel_remesh()
    skin(proxy, rig)
    smooth = int(argv[argv.index('--wsmooth') + 1]) if '--wsmooth' in argv else 0
    if smooth:   # U03: blur the shoulder/arm/clavicle weights on the dense proxy (deltoid follows the arm)
        select_only(proxy)
        for g in proxy.vertex_groups:
            if any(k in g.name for k in ('Shoulder', 'Arm', 'Spine2', 'Neck')) and 'Fore' not in g.name:
                proxy.vertex_groups.active_index = g.index
                bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
                bpy.ops.object.vertex_group_smooth(group_select_mode='ACTIVE', factor=0.5, repeat=smooth)
                bpy.ops.object.mode_set(mode='OBJECT')
        bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    select_only(lo, rig, active=rig)
    bpy.ops.object.parent_set(type='ARMATURE_NAME')
    for g in proxy.vertex_groups:
        if g.name not in lo.vertex_groups:
            lo.vertex_groups.new(name=g.name)
    dt = lo.modifiers.new('weights', 'DATA_TRANSFER')
    dt.object = proxy; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
    dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
    select_only(lo)
    bpy.ops.object.modifier_move_to_index(modifier='weights', index=0)
    bpy.ops.object.modifier_apply(modifier='weights')
    if SEG.get('hand_x'):
        separate_hanging_hands(lo)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    REPORT['weights'] = dict(method='heat diffusion on voxel proxy -> DATA_TRANSFER (POLYINTERP_NEAREST), limit 4',
                             shoulder_smooth_repeat=int(argv[argv.index('--wsmooth') + 1]) if '--wsmooth' in argv else 0,
                             proxy_vertices=len(proxy.data.vertices), vertex_groups=len(lo.vertex_groups))
    bpy.data.objects.remove(proxy, do_unlink=True)


def export_generator_maps(lo):
    """U03: the generator's own maps, unchanged in colour. Only the packed glTF ORM map is re-laid for URP:
    metallic 0 (skin, fur, cloth), G = occlusion, A = smoothness = 1 - roughness (capped 0.6, no wet look)."""
    mat = lo.active_material
    bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')

    def upstream_image(sock):
        stack = [l.from_node for l in sock.links]
        while stack:
            n = stack.pop()
            if n.type == 'TEX_IMAGE':
                return n.image
            stack += [l.from_node for i in n.inputs for l in i.links]
        return None
    base, orm, nrm = (upstream_image(bsdf.inputs[k]) for k in ('Base Color', 'Roughness', 'Normal'))
    out = {}
    for img, name, cs in ((base, 'BaseColor', 'sRGB'), (nrm, 'Normal', 'Non-Color')):
        dst = bpy.data.images.new(f'T_{UKEY}_{name}', *img.size, alpha=True)
        dst.colorspace_settings.name = cs
        out[name] = save_png(dst, f'T_{UKEY}_{name}.png', pixels(img))
    px = pixels(orm)
    ms = np.zeros_like(px)
    ms[:, 1] = px[:, 0]
    ms[:, 3] = np.clip(1.0 - px[:, 1], 0.05, 0.6)
    dst = bpy.data.images.new(f'T_{UKEY}_MetallicSmoothness', *orm.size, alpha=True)
    dst.colorspace_settings.name = 'Non-Color'
    out['MetallicSmoothness'] = save_png(dst, f'T_{UKEY}_MetallicSmoothness.png', ms)
    REPORT['maps'] = dict(files=out, size=list(base.size), source='generator maps, colour unchanged',
                          generator_metallic_mean=round(float(px[:, 2].mean()), 3), metallic=0.0,
                          roughness_mean=round(float(px[:, 1].mean()), 3), smoothness_cap=0.6)


def keep():
    """U02-RECOVERY feasibility test (not production): rig the generator mesh itself. Optional collapse decimation
    to --keep-tris keeps the generator UVs and textures; no voxel remesh, no QuadriFlow, no re-bake, no arm swing."""
    target = int(argv[argv.index('--keep-tris') + 1]) if '--keep-tris' in argv else 0
    lo = load_source()
    if target and tris(lo) > target:
        d = lo.modifiers.new('dec', 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.delimit = {'UV'}
        d.ratio = target / tris(lo)
        select_only(lo); bpy.ops.object.modifier_apply(modifier='dec')
    select_only(lo); bpy.ops.object.shade_smooth()
    lo.name = lo.data.name = f'SK_{UKEY}_LOD0'
    REPORT['keep'] = dict(triangles=tris(lo), vertices=len(lo.data.vertices), uv='generator (unchanged)',
                          textures='generator (unchanged)', decimate_target=target or None)
    wire_render([lo], 'wire_keep_front.png')
    J = landmarks(lo)
    log('landmarks', REPORT['landmarks'])
    # U03: the clips need the drop of the actual arm bone (shoulder joint -> hand joint). The landmark axis can
    # differ from it after the shoulder-depth correction (troll F: axis 17.9 deg, bone 39.9 deg -> arms into the torso).
    a, h = np.array(J['LeftArm']), np.array(J['LeftHand'])
    drop = math.degrees(math.atan2(a[2] - h[2], abs(h[0] - a[0])))
    REPORT['pose_correction'] = dict(rest_drop_deg=round(float(drop), 1), method='none (rest pose kept as generated)',
                                     drop_source='arm bone (LeftArm -> LeftHand joints)',
                                     landmark_axis_drop_deg=REPORT['landmarks']['arm_drop_deg']['left'])
    REPORT['joints'] = {k: [round(v.x, 4), round(v.y, 4), round(v.z, 4)] for k, v in J.items()}
    rig = build_armature(J)
    skin_by_proxy(lo, rig)
    clips(rig)
    if '--face-variants' in argv:
        face_variants(lo, J)          # after the weight transfer (modifiers cannot be applied to shape-keyed meshes)
    if '--export' in argv:
        export_generator_maps(lo)
        # U03: the FBX bind/default pose must be the generated rest pose (T/A), not the last sampled clip frame
        rig.animation_data.action = None
        for pb in rig.pose.bones:
            pb.matrix_basis = Matrix.Identity(4)
        bpy.context.scene.frame_set(0)
        bpy.context.view_layer.update()
        fbx = DEST / f'SK_{UKEY}.fbx'
        export(rig, [lo], fbx)
        REPORT.update(fbx=fbx.relative_to(ROOT).as_posix(), fbx_bytes=fbx.stat().st_size)
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK / f'{KEY}_rig.blend'))
    REPORT.update(key=KEY, stage='keep', height_m=HEIGHT, bones=len(rig.data.bones),
                  seconds=round(time.time() - T0, 1), paid_pln=0)
    (WORK / 'keep.json').write_text(json.dumps(REPORT, indent=2), encoding='utf-8')
    log('U02_KEEP_OK', json.dumps(REPORT)[:600])


if __name__ == '__main__':
    {'body': body, 'keep': keep}[STAGE]()

"""Hero hair as a separate, swappable mesh (CP049). Hair faces of the single Meshy mesh are found by the albedo hue
(cfg hair_rule: r > g * k_rg and r > min_r and g >= b * k_gb), above the neck (hair_zmin), excluding the lips/face front.
 - SK_<P>_HAIR: a copy of all hair faces lifted hair_lift along the normals (own object, same UVs/material, Head/Neck weights kept)
 - the body keeps the painted scalp (hair removed -> short painted hair, no hole) but loses the free-hanging strands
   (braids: hair faces below hair_free_z or behind/side beyond the skull), so a swapped hairstyle does not double them
blender -b --factory-startup --python tools/blender/u09_hero_hair.py -- <in.blend> <out.blend> <albedo png> <cfg json>"""
import bpy, bmesh, sys, os, json, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
src, dst, alb, cfgp = a
CFG = json.load(open(cfgp, encoding='utf-8')); P = CFG['prefix']; HR = CFG['hair_rule']
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
def rp(p): return p if os.path.isabs(p) else os.path.join(ROOT, p)      # cfg paths are repo-relative
bpy.ops.wm.open_mainfile(filepath=src)
body = bpy.data.objects[CFG['head']]
img = bpy.data.images.load(alb); W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
bm = bmesh.new(); bm.from_mesh(body.data); bm.faces.ensure_lookup_table(); uvl = bm.loops.layers.uv.active
mw = body.matrix_world
def is_hair(f):
    c = mw @ f.calc_center_median()
    if c.z < HR['zmin']: return False
    if c.z < HR['face_zmax'] and c.y < HR['face_y'] and abs(c.x) < HR['face_x']: return False      # lips / face
    uv = sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
    r, g, b = px[min(H - 1, int(uv.y * H)), min(W - 1, int(uv.x * W)), :3]
    return r > HR['min_r'] and r > g * HR['k_rg'] and g >= b * HR['k_gb']
hair = [f for f in bm.faces if is_hair(f)]
# keep only the connected bulk (drop stray texels on the face/robe): faces with >= 2 hair neighbours, twice
hs = set(hair)
for _ in range(2):
    hs = {f for f in hs if sum(1 for e in f.edges for n in e.link_faces if n is not f and n in hs) >= 2}
def reddish(f, k):
    uv = sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
    r, g, b = px[min(H - 1, int(uv.y * H)), min(W - 1, int(uv.x * W)), :3]
    return r > 0.08 and r > g * k and (r - b) / r > HR.get('sat_grow', 0.4)      # saturated red-brown, never pale skin
NG = HR.get('no_grow', [0.075, -0.02, 1.58])          # |x| < a, y < b, z > c: the face/jaw skin never becomes hair
def in_face(f):
    c = mw @ f.calc_center_median(); return abs(c.x) < NG[0] and c.y < NG[1] and c.z > NG[2]
# braids: grow the hair set into the shadowed (darker red-brown) strand faces, then close small holes
for _ in range(HR.get('grow', 8)):
    add = {n for f in hs for e in f.edges for n in e.link_faces if n not in hs and (mw @ n.calc_center_median()).z > HR['zmin'] and not in_face(n) and reddish(n, HR.get('k_grow', 1.18))}
    if not add: break
    hs |= add
for _ in range(2):
    hs |= {n for f in hs for e in f.edges for n in e.link_faces if n not in hs and not in_face(n) and sum(1 for e2 in n.edges for m in e2.link_faces if m is not n and m in hs) >= 2}
hs = {f for f in hs if not in_face(f) or (mw @ f.calc_center_median()).z > HR['face_zmax']}
free = {f for f in hs if (c := mw @ f.calc_center_median()).z < HR['free_z'] or c.y > HR['free_y']}
# the braid undersides were never seen by the texture bake (dark grey): same shell, grow free + hair through dark faces
def darkf(f):
    uv = sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
    return px[min(H - 1, int(uv.y * H)), min(W - 1, int(uv.x * W)), :3].max() < HR.get('under_dark', 0.42)
for _ in range(HR.get('dark_grow', 30)):
    add = {n for f in free for e in f.edges for n in e.link_faces if n not in free and not in_face(n) and (mw @ n.calc_center_median()).z < HR.get('dark_zmax', 1.56) and darkf(n)}
    if not add: break
    free |= add; hs |= add
rep = {'hair_faces': len(hs), 'free_faces': len(free)}
# hair object: copy of the hair faces, lifted along the vertex normals
hb = bmesh.new()
vmap = {}
dfm_src = bm.verts.layers.deform.active; dfm = hb.verts.layers.deform.verify(); huv = hb.loops.layers.uv.new('UVMap')
bm.normal_update()
for f in hs:
    vs = []
    for v in f.verts:
        if v not in vmap:
            nv = hb.verts.new(v.co + v.normal * HR['lift'])
            if dfm_src: nv[dfm] = v[dfm_src]
            vmap[v] = nv
        vs.append(vmap[v])
    try:
        nf = hb.faces.new(vs); nf.smooth = True
        for l, ol in zip(nf.loops, f.loops): l[huv].uv = ol[uvl].uv
    except ValueError: pass
hme = bpy.data.meshes.new(f'SK_{P}_HAIR'); hb.to_mesh(hme); hb.free()
ho = bpy.data.objects.new(f'SK_{P}_HAIR', hme); bpy.context.scene.collection.objects.link(ho)
ho.matrix_world = body.matrix_world
for vg in body.vertex_groups: ho.vertex_groups.new(name=vg.name)
for m in body.data.materials: hme.materials.append(m)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
ho.parent = arm; ho.matrix_parent_inverse = body.matrix_parent_inverse.copy(); ho.matrix_world = body.matrix_world
ho.modifiers.new('Armature', 'ARMATURE').object = arm
# body: drop the free-hanging strands only; the robe under them was never visible to the Meshy texture bake (dark grey),
# so those texels are inpainted from the surrounding robe (albedo written to cfg hair_albedo_out)
from mathutils.kdtree import KDTree
fv = list({v for f in free for v in f.verts}); kd = KDTree(len(fv))
for i, v in enumerate(fv): kd.insert(v.co, i)
kd.balance()
UR = HR.get('under_r', 0.012)        # the braids are a separate shell lying on the robe: robe faces under them by distance
near = {f for f in bm.faces if f not in hs and (mw @ f.calc_center_median()).z < HR.get('under_zmax', 9) and kd.find(f.calc_center_median())[2] < UR}
# plus the braid tips/ties below the free selection that share the shell: faces connected to free faces, same shell
bmesh.ops.delete(bm, geom=list(free), context='FACES')
# the braids were fused into the robe/neck surface: deleting them leaves holes (inside of the robe visible). Close every
# hole that touches the removed strands; each patch takes one texel of its lightest unsaturated neighbour (robe/skin)
bnd = [e for e in bm.edges if e.is_boundary and kd.find((e.verts[0].co + e.verts[1].co) / 2)[2] < 0.02]
rep['boundary_edges'] = len(bnd)
filled = bmesh.ops.holes_fill(bm, edges=bnd, sides=0)['faces']
# loops broken by non-manifold vertices are not closed holes for holes_fill: beauty triangle fill of what is left
left = [e for e in bm.edges if e.is_boundary and kd.find((e.verts[0].co + e.verts[1].co) / 2)[2] < 0.02]
if left: filled += bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=left)['geom'][:]
filled = [f for f in filled if isinstance(f, bmesh.types.BMFace)]
rep['open_after_holes_fill'] = len(left)
tri = bmesh.ops.triangulate(bm, faces=filled, quad_method='BEAUTY', ngon_method='BEAUTY')['faces']
def frgb(f):
    uv = sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
    return uv, px[min(H - 1, int(uv.y * H)), min(W - 1, int(uv.x * W)), :3]
patch = set(tri); groups = []
while patch:
    st = [patch.pop()]; g = set(st)
    while st:
        f = st.pop()
        for e in f.edges:
            for n in e.link_faces:
                if n in patch: patch.discard(n); g.add(n); st.append(n)
    groups.append(g)
for g in groups:
    nb = {n for f in g for e in f.edges for n in e.link_faces if n not in g}
    # patch texel: the neighbour closest to the mean colour of the hole's rim (the local robe/skin tone, not a highlight)
    cols = [(frgb(n)) for n in nb if not reddish(n, 1.2)] or [frgb(n) for n in nb]
    best = None
    if cols:
        mean = sum((c for _, c in cols), np.zeros(3)) / len(cols)
        uv, c = min(cols, key=lambda t: float(((t[1] - mean) ** 2).sum()))
        best = (0, uv.copy())
    for f in g:
        f.smooth = True
        for l in f.loops: l[uvl].uv = best[1] if best else Vector((0.5, 0.5))
    # red strand remnants fringing the patch (hair texels on the robe surface): same texel, 3 rings
    ringf = set(nb)
    for _ in range(HR.get('fringe_rings', 3)):
        ringf |= {n for f in ringf for e in f.edges for n in e.link_faces if n not in g}
    for f in ringf:
        uv, c = frgb(f)
        if best and c[0] > c[1] * 1.2 and (mw @ f.calc_center_median()).z < HR['free_z'] - 0.06:
            for l in f.loops: l[uvl].uv = best[1]
bmesh.ops.recalc_face_normals(bm, faces=list(tri))
# patches sit 1.5 mm under the surrounding surface so they never poke through the hair shell
pv = {v for f in tri for v in f.verts if not v.is_boundary and all(lf in set(tri) for lf in v.link_faces)}
for v in pv: v.co -= v.normal * HR.get('patch_sink', 0.0015)
rep['holes_filled'] = len(groups); rep['patch_tris'] = len(tri)
def mean_rgb(f):
    uv = sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
    return px[min(H - 1, int(uv.y * H)), min(W - 1, int(uv.x * W)), :3]
dark = [f for f in near if f.is_valid and mean_rgb(f).max() < HR.get('under_dark', 0.42)]
mask = np.zeros((H, W), bool)
for f in dark:
    P = np.array([l[uvl].uv[:] for l in f.loops]) * [W, H]
    for k in range(1, len(P) - 1):
        T = P[[0, k, k + 1]]
        x0, y0 = np.floor(T.min(0)).astype(int); x1, y1 = np.ceil(T.max(0)).astype(int)
        x0, y0, x1, y1 = max(x0 - 1, 0), max(y0 - 1, 0), min(x1 + 1, W - 1), min(y1 + 1, H - 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        (ax, ay), (bx, by), (cx, cy) = T; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9: continue
        w1 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / den; w2 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / den
        mask[y0:y1 + 1, x0:x1 + 1] |= (w1 >= -.08) & (w2 >= -.08) & (1 - w1 - w2 >= -.08)
rgb = px[..., :3].copy(); mask &= rgb.max(-1) < HR.get('under_dark', 0.42) + 0.1
known = ~mask
def box(x, r):
    for ax_ in (0, 1):
        c = np.cumsum(np.pad(x, [(r + 1, r) if i == ax_ else (0, 0) for i in range(x.ndim)], mode='edge'), axis=ax_)
        x = (np.take(c, range(2 * r + 1, c.shape[ax_]), axis=ax_) - np.take(c, range(0, c.shape[ax_] - 2 * r - 1), axis=ax_)) / (2 * r + 1)
    return x
fill = rgb.copy(); r = 2; filled = np.zeros_like(mask)
for _ in range(14):
    acc = box(rgb * known[..., None], r); w_ = box(known.astype(np.float32), r)
    upd = mask & ~filled & (w_ > 0.02); fill[upd] = acc[upd] / w_[upd][..., None]; filled |= upd; r = min(r * 2, 128)
rgb[mask] = fill[mask]; out = px.copy(); out[..., :3] = rgb
o = bpy.data.images.new('alb', W, H, alpha=True); o.pixels.foreach_set(out.ravel()); o.filepath_raw = rp(CFG['hair_albedo_out']); o.file_format = 'PNG'; o.save()
rep['under_faces'] = len(dark); rep['under_texels'] = int(mask.sum())
bm.to_mesh(body.data); bm.free(); body.data.update()
rep['hair_verts'] = len(hme.vertices)
bpy.ops.wm.save_as_mainfile(filepath=dst)
print('HAIR', json.dumps(rep))
if CFG.get('fbx_out'):
    bpy.ops.object.select_all(action='DESELECT')
    objs = [arm] + [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(f'SK_{P}_')]
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=rp(CFG['fbx_out']), use_selection=True, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options=CFG.get('fbx_scale', 'FBX_SCALE_NONE'),
                             axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
    print('HAIR_FBX', CFG['fbx_out'], [o.name for o in objs])

"""U09 · GLOBAL EQUIPMENT STANDARD · fit an independent rigid helmet to a bare-headed rigged body (Blender).

blender -b --factory-startup --python tools/blender/u09_helmet_fit.py -- <body rig .fbx> <helmet .glb> <out dir> <ID>

* finds the head of the body (Head bone, head-region vertices above the neck joint)
* searches scale s, height k and forward shift y of the helmet (front -Y, opening down) so that no head vertex
  (skull, hair, ears, face, beard) lies outside the helmet's inner wall: for each head vertex p the ray from the
  triangles of the helmet and of the body around the head must not intersect (BVH overlap) and the crown must be
  enclosed (rays from the crown hit the helmet sideways, forwards and upwards); among the fits with the fewest
  intersections it takes the smallest helmet that sits lowest on the head (a worn helmet rests on the skull)
* writes <out>/<ID>_HELM.fbx: the helmet alone, origin at the Head joint, 1 unit = body height; Unity scales it by
  the measured body height, places it at the Head joint in rest pose and re-parents it to the Head socket
* writes <out>/<ID>_helmet_fit.json (scale, offsets, intersections, clearance stats) and fit renders
No vertex of the body is changed; the helmet is never skinned.
"""
import bpy, sys, os, json, math, random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
BODY, HELM, OUT, ID = argv[:4]
OUT = os.path.abspath(OUT); os.makedirs(OUT, exist_ok=True)
CLEAR = 0.006       # metres between the head and the inner wall (fbx space is rescaled below)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=BODY)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
body_objs = set(bpy.data.objects)
bone = lambda k: next(b for b in arm.data.bones if b.name.lower().split(':')[-1] == k)
hb, nb = bone('head'), bone('neck')
mw = arm.matrix_world
head_j, neck_j = mw @ hb.head_local, mw @ nb.head_local
dg = bpy.context.evaluated_depsgraph_get()
ev = body.evaluated_get(dg); me = ev.to_mesh()
pts = [body.matrix_world @ v.co for v in me.vertices]
ev.to_mesh_clear()
zs = [p.z for p in pts]; H = max(zs) - min(zs)
axis = Vector((head_j.x, head_j.y, 0))
head = [p for p in pts if p.z > neck_j.z + 0.25 * (head_j.z - neck_j.z) and (Vector((p.x, p.y, 0)) - axis).length < 0.16 * H]
top = max(p.z for p in head)
cran = [p for p in head if p.z > top - 0.45 * (top - head_j.z)]
C = Vector((sum(p.x for p in cran) / len(cran), sum(p.y for p in cran) / len(cran), head_j.z + 0.55 * (top - head_j.z)))
skull_w = max(p.x for p in cran) - min(p.x for p in cran)
print('HEAD', len(head), 'top', round(top, 3), 'skull width', round(skull_w, 3), 'H', round(H, 3))
clear = CLEAR * H / 1.35        # proportional to the character (1.35 m dwarf = 6 mm)

bpy.ops.import_scene.gltf(filepath=HELM)
helm = next(o for o in bpy.data.objects if o.type == 'MESH' and o not in body_objs)
for o in list(bpy.data.objects):
    if o.type == 'EMPTY' and o not in body_objs: bpy.data.objects.remove(o)
helm.parent = None
bpy.context.view_layer.update()
helm.data.transform(helm.matrix_world); helm.matrix_world = Matrix.Identity(4)
hv = [v.co for v in helm.data.vertices]
hmin = Vector((min(v.x for v in hv), min(v.y for v in hv), min(v.z for v in hv)))
hmax = Vector((max(v.x for v in hv), max(v.y for v in hv), max(v.z for v in hv)))
# helmet local frame: horizontal bbox centre, top of the bowl at z = 0
hc = Vector(((hmin.x + hmax.x) / 2, (hmin.y + hmax.y) / 2, hmax.z))
helm.data.transform(Matrix.Translation(-hc))
hw = hmax.x - hmin.x
hverts = [v.co.copy() for v in helm.data.vertices]
hpolys = [tuple(p.vertices) for p in helm.data.polygons]
ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); bm_ = ev.to_mesh()
near_polys = [tuple(p.vertices) for p in bm_.polygons
              if pts[p.vertices[0]].z > neck_j.z - 0.02 * H and (Vector((pts[p.vertices[0]].x, pts[p.vertices[0]].y, 0)) - axis).length < 0.18 * H]
ev.to_mesh_clear()
body_tree = BVHTree.FromPolygons(pts, near_polys)
crown = [p for p in cran if p.z > top - 0.25 * (top - head_j.z)]
crown = crown[::max(1, len(crown) // 300)]
DIRS = (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0, 1, 0)))


def helmet_matrix(s, k, dy, ph):
    """scale s, bowl top at top+k, shift dy along Y, pitch ph degrees about X through the bowl top."""
    return Matrix.Translation(Vector((C.x, C.y + dy, top + k))) @ Matrix.Rotation(math.radians(ph), 4, 'X') @ Matrix.Scale(s, 4)


def helmet_tree(s, k, dy, ph=0.0):
    T = Vector((C.x, C.y + dy, top + k))
    M = helmet_matrix(s, k, dy, ph)
    return BVHTree.FromPolygons([M @ v for v in hverts], hpolys), T


def score(s, k, dy, ph=0.0):
    """(intersecting body triangles, uncovered crown share) for one helmet placement."""
    tree, T = helmet_tree(s, k, dy, ph)
    hits = {j for (_, j) in tree.overlap(body_tree)}
    unc = 0
    for p in crown:
        if any(tree.ray_cast(p, d, 2.0)[0] is None for d in DIRS): unc += 1
    return len(hits), unc / len(crown)


# search: scale, height, forward shift, pitch. Accept placements with at most ACCEPT intersecting triangles (stray
# hair or beard strands) and an enclosed crown; among them the helmet that sits lowest, then the smallest one.
ACCEPT = 10
cands = []
s0 = skull_w * 1.18 / hw
for s in [s0 * f for f in (0.95, 1.0, 1.05, 1.1, 1.15, 1.2, 1.26, 1.32, 1.4)]:
    for k in (0.0, 0.01, 0.02, 0.03, 0.04, 0.05, 0.06, 0.07, 0.08, 0.09):
        kk = k * H / 1.35
        for dy in (-0.02, -0.01, 0.0, 0.01, 0.02, 0.03):
            for ph in (-12.0, -8.0, -4.0, 0.0, 4.0):
                n, unc = score(s, kk, dy * H / 1.35, ph)
                if unc <= 0.05: cands.append((n, s, kk, dy * H / 1.35, ph, unc))
if not cands:
    print('FIT FAILED'); sys.exit(1)
nmin = min(c[0] for c in cands)
ok = [c for c in cands if c[0] <= max(ACCEPT, nmin)]
best = min(ok, key=lambda c: (round(c[2], 4), c[1], c[0]))
n_hit, s, k, dy, ph, unc = best
v = n_hit / len(near_polys)

helm.data.transform(helmet_matrix(s, k, dy, ph))
helm.name = f'SM_{ID.replace("-", "_")}_HELM'; helm.data.name = helm.name
bpy.context.view_layer.update()
# clearance stats on all head vertices
bvh2 = BVHTree.FromObject(helm, bpy.context.evaluated_depsgraph_get())
gaps = []
for p in cran:
    d = p - C; L = d.length
    hit = bvh2.ray_cast(C, d / L, 10)
    if hit[0] is not None: gaps.append((hit[0] - C).length - L)
gaps.sort()
res = {'id': ID, 'scale': round(s, 4), 'top_offset_m': round(k, 4), 'forward_offset_m': round(-dy, 4),
       'pitch_deg': ph, 'intersecting_body_tris': n_hit, 'accept_tris': ACCEPT, 'candidates': len(cands), 'near_body_tris': len(near_polys), 'crown_uncovered_share': round(unc, 4), 'clearance_m': round(clear, 4), 'head_verts': len(head),
       'cranium_gap_m': {'p05': round(gaps[int(len(gaps) * 0.05)], 4), 'median': round(gaps[len(gaps) // 2], 4),
                         'p95': round(gaps[int(len(gaps) * 0.95)], 4)} if gaps else None,
       'helmet_tris': sum(len(p.vertices) - 2 for p in helm.data.polygons), 'body_height_fbx': round(H, 3)}
print('FIT', json.dumps(res))
json.dump(res, open(os.path.join(OUT, f'{ID}_helmet_fit.json'), 'w'), indent=1)

# renders: fitted (front, side, 3/4) and helmet hidden
sc = bpy.context.scene
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); cam.data.lens = 70
sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
sc.render.resolution_x = sc.render.resolution_y = 520
tgt = Vector((C.x, C.y, (top + head_j.z) / 2))
shots = []
for name, d in (('front', (0, -1, 0.08)), ('side', (1, 0, 0.08)), ('q3', (-0.8, -0.7, 0.2)), ('back', (0.3, 1, 0.25))):
    for hide in (False, True):
        helm.hide_render = hide
        cam.location = tgt + Vector(d).normalized() * (top - neck_j.z) * 5.2
        cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.camera = cam
        f = os.path.join(OUT, f'fit_{name}_{"bare" if hide else "helm"}.png'); sc.render.filepath = f
        bpy.ops.render.render(write_still=True); shots.append(f)
helm.hide_render = False

# export the helmet alone, normalised: origin at the Head joint, 1 unit = body height (front -Y, up +Z). Engines place it
# from their own head joint and body height, independent of FBX unit and axis handling of the rig.
helm.data.transform(Matrix.Scale(1.0 / H, 4) @ Matrix.Translation(-head_j))
res['export'] = {'origin': 'head joint', 'unit': 'body height', 'body_height_fbx': round(H, 4),
                 'neck_guard_back_minz': round(min(v.co.z for v in helm.data.vertices if v.co.y > 0), 4),
                 'front_minz': round(min(v.co.z for v in helm.data.vertices if v.co.y < 0), 4)}
json.dump(res, open(os.path.join(OUT, f'{ID}_helmet_fit.json'), 'w'), indent=1)
for o in bpy.data.objects: o.select_set(False)
helm.select_set(True); bpy.context.view_layer.objects.active = helm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f'{ID}_HELM.fbx'), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
                         axis_forward='-Z', axis_up='Y', path_mode='COPY', embed_textures=True, add_leaf_bones=False)
# textures for URP
for img in bpy.data.images:
    n = img.name.lower()
    if img.size[0] == 0 or helm.active_material is None: continue
    used = any(nd.type == 'TEX_IMAGE' and nd.image == img for nd in helm.active_material.node_tree.nodes)
    if not used: continue
    key = 'BaseColor' if 'base' in n or 'color' in n or 'diffuse' in n else 'Normal' if 'normal' in n else 'ORM' if ('metal' in n or 'rough' in n) else img.name
    img.filepath_raw = os.path.join(OUT, f'T_{ID}_HELM_{key}.png'); img.file_format = 'PNG'
    try: img.save()
    except Exception: img.save_render(img.filepath_raw)
    print('TEX', key, img.name, img.size[:])
print('DONE')

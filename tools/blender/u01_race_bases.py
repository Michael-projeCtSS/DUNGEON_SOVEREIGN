"""U01 · clean one Pixal3D race base in a background Blender process and export it for Unity.

blender -b --factory-startup --python tools/blender/u01_race_bases.py -- <race> <Key> <height_m>

Input : .local/u01/races/<race>/raw.glb (private raw generator output, never modified)
Output: Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Races/<Key>/
          SM_Race_<Key>_Base.fbx, T_Race_<Key>_BaseColor.png, _Normal.png, _MetallicSmoothness.png
        .local/u01/races/<race>/<race>.blend, clean.glb, blender.json
Automatic steps: weld, drop tiny islands, scale to height, pivot at feet, metres/Y-up export,
glTF ORM -> URP MetallicSmoothness (R metal=0 for organic base, G occlusion, A 1-roughness), pose metrics.
Not automatic (reported as open): retopology, splitting hair/underlayer, true T-pose correction, skeleton, weights.
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
race, key, height = sys.argv[sys.argv.index('--') + 1:][:3]
height = float(height)
WORK = ROOT / '.local/u01/races' / race
DEST = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Races' / key
DEST.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(WORK / 'raw.glb'))
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert len(meshes) == 1, f'expected one mesh, got {len(meshes)}'
obj = meshes[0]
for o in list(bpy.context.scene.objects):
    if o is not obj:
        bpy.data.objects.remove(o, do_unlink=True)
obj.name = obj.data.name = f'SM_Race_{key}_Base'
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
obj.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

def tri_count(me):
    me.calc_loop_triangles()
    return len(me.loop_triangles)

raw = dict(triangles=tri_count(obj.data), vertices=len(obj.data.vertices))

# --- topology clean-up -------------------------------------------------------------------
bm = bmesh.new(); bm.from_mesh(obj.data)
welded_before = len(bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
welded = welded_before - len(bm.verts)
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
limit = max(50, int(0.005 * len(bm.faces)))
small = [isl for isl in islands[1:] if len(isl) < limit]
bmesh.ops.delete(bm, geom=[f for isl in small for f in isl], context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
bm.to_mesh(obj.data); bm.free()
obj.data.update()

# --- scale and pivot ---------------------------------------------------------------------
co = np.empty(len(obj.data.vertices) * 3); obj.data.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
lo, hi = co.min(0), co.max(0)
scale = height / (hi[2] - lo[2])
co = (co - np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])) * scale
obj.data.vertices.foreach_set('co', co.ravel()); obj.data.update()

# --- pose metrics (front faces -Y; X is the character's side axis) ------------------------
def arm(side):
    xs = co[:, 0] * side
    half = xs.max()
    sel = co[(xs > 0.45 * half) & (xs < 0.95 * half)]
    sx = sel[:, 0] * side
    slope = np.polyfit(sx, sel[:, 2], 1)[0]
    tip = co[np.argmax(xs)]
    return dict(drop_deg=round(float(-math.degrees(math.atan(slope))), 1),
                tip_height_ratio=round(float(tip[2] / height), 3), reach_m=round(float(half), 3))
pose = dict(left=arm(-1), right=arm(1), span_ratio=round(float((co[:, 0].max() - co[:, 0].min()) / height), 3))
pose['symmetry_deg'] = round(abs(pose['left']['drop_deg'] - pose['right']['drop_deg']), 1)
mean_drop = (pose['left']['drop_deg'] + pose['right']['drop_deg']) / 2
pose['class'] = 'T-pose' if mean_drop < 12 else ('A-pose' if mean_drop < 55 else 'irregular')

# --- textures: glTF baseColor / ORM / normal -> Unity names ------------------------------
mat = obj.data.materials[0]
nodes = mat.node_tree.nodes
bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')

def linked_image(socket):
    stack = [socket]
    while stack:
        s = stack.pop()
        for link in s.links:
            n = link.from_node
            if n.type == 'TEX_IMAGE':
                return n.image
            stack.extend(i for i in n.inputs if i.is_linked)
    return None

base = linked_image(bsdf.inputs['Base Color'])
normal = linked_image(bsdf.inputs['Normal'])
orm = linked_image(bsdf.inputs['Roughness'])
textures = {}
def save(img, name):
    path = DEST / f'T_Race_{key}_{name}.png'
    img.filepath_raw = str(path); img.file_format = 'PNG'
    img.save(filepath=str(path))
    textures[name] = dict(file=path.name, size=list(img.size))
save(base, 'BaseColor')
save(normal, 'Normal')
w, h = orm.size
px = np.empty(w * h * 4, dtype=np.float32); orm.pixels.foreach_get(px); px = px.reshape(-1, 4)
ms = np.zeros_like(px)
ms[:, 0] = 0.0                 # organic base body: no metal
ms[:, 1] = px[:, 0]            # occlusion
ms[:, 3] = 1.0 - px[:, 1]      # smoothness = 1 - roughness
out = bpy.data.images.new(f'T_Race_{key}_MetallicSmoothness', w, h, alpha=True, float_buffer=False)
out.colorspace_settings.name = 'Non-Color'
out.pixels.foreach_set(ms.ravel())
save(out, 'MetallicSmoothness')
orm_stats = dict(roughness_mean=round(float(px[:, 1].mean()), 3), metallic_mean_raw=round(float(px[:, 2].mean()), 3),
                 occlusion_mean=round(float(px[:, 0].mean()), 3))

# --- export ------------------------------------------------------------------------------
bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True)
bpy.context.view_layer.objects.active = obj
fbx = DEST / f'SM_Race_{key}_Base.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                         mesh_smooth_type='OFF', use_mesh_modifiers=True, add_leaf_bones=False,
                         path_mode='STRIP', embed_textures=False)
# Blender writes the absolute export path into FBX document fields; replace the local repo prefix
# with a same-length neutral token so the public file carries no machine/user path.
blob = fbx.read_bytes()
for prefix in {str(ROOT), str(ROOT).replace('\\', '/')}:
    raw_prefix = prefix.encode('utf-8')
    blob = blob.replace(raw_prefix, b'_' * (len(raw_prefix) - 4) + b'REPO')
fbx.write_bytes(blob)
assert str(ROOT).encode() not in blob
bpy.ops.export_scene.gltf(filepath=str(WORK / 'clean.glb'), export_format='GLB', use_selection=True)
bpy.ops.wm.save_as_mainfile(filepath=str(WORK / f'{race}.blend'))

report = dict(race=race, key=key, height_m=height, scale_factor=round(float(scale), 5), raw=raw,
              triangles=tri_count(obj.data), vertices=len(obj.data.vertices), welded_vertices=welded,
              islands_total=len(islands), islands_removed=len(small), island_face_limit=limit,
              non_manifold_edges=non_manifold, uv_layers=len(obj.data.uv_layers), materials=len(obj.data.materials),
              bounds_m=dict(width=round(float(np.ptp(co[:, 0])), 3), depth=round(float(np.ptp(co[:, 1])), 3), height=height),
              pose=pose, textures=textures, orm=orm_stats, fbx=fbx.name, fbx_bytes=fbx.stat().st_size,
              armature=False, weights=False, rig_ready=False)
(WORK / 'blender.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('U01_BLENDER_OK', json.dumps(report))

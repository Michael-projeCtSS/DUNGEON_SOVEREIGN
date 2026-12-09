"""U08 · remove a fused prop (e.g. a sword) from a single-shell image-to-3D mesh.

Selection is defined in the pixel space of the u08_review.py renders (front and side, same RES, same framing):
a vertex is cut when it lies inside one of the front polygons AND in front of the depth limit read from the side
render (side pixel u < limit(v)); 'always' polygons are cut regardless of depth; 'keep' boxes are never cut.

usage: blender -b --factory-startup --python u08_split_region.py -- <in.fbx> <spec.json> <out_dir> <Name> [--height 3.0]
spec: {"res":768, "front":[[[u,v],...],...], "always":[[[u,v],...]], "keep":[[u0,v0,u1,v1]], "depth":[[v,u_limit],...]}
Writes <Name>.fbx (remaining mesh, same transform as input), <Name>_cut.fbx (removed part) and <Name>.blend.
"""
import json
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, spec_p, out, NAME = Path(argv[0]).resolve(), Path(argv[1]).resolve(), Path(argv[2]).resolve(), argv[3]
HEIGHT = float(argv[argv.index('--height') + 1]) if '--height' in argv else 3.0
spec = json.loads(spec_p.read_text(encoding='utf-8'))
RES = spec.get('res', 768)
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src))
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert len(meshes) == 1, f'expected one mesh, got {len(meshes)}'
ob = meshes[0]
bpy.context.view_layer.update()

# The same framing as u08_review.py: scale to HEIGHT, centre x/y on the bounding box, feet at z=0.
W = ob.matrix_world
pts = [W @ v.co for v in ob.data.vertices]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
s = HEIGHT / (hi.z - lo.z)
size = (hi - lo) * s
ortho = max(size) * 1.15
cx, cy, cz = 0.0, 0.0, size.z / 2


def norm(p):
    return Vector(((p.x - (lo.x + hi.x) / 2) * s, (p.y - (lo.y + hi.y) / 2) * s, (p.z - lo.z) * s))


def front_px(q):  # camera at -Y looking +Y: image right = +X
    return ((q.x - cx) / ortho + 0.5) * RES, (0.5 - (q.z - cz) / ortho) * RES


def side_u(q):  # camera at +X looking -X: image right = +Y
    return ((q.y - cy) / ortho + 0.5) * RES


def inside(poly, x, y):
    c = False
    j = len(poly) - 1
    for i in range(len(poly)):
        xi, yi = poly[i]; xj, yj = poly[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi:
            c = not c
        j = i
    return c


depth = sorted(spec.get('depth', []))


def limit(v):
    if not depth:
        return 1e9
    if v <= depth[0][0]:
        return depth[0][1]
    for (v0, u0), (v1, u1) in zip(depth, depth[1:]):
        if v <= v1:
            return u0 + (u1 - u0) * (v - v0) / (v1 - v0)
    return depth[-1][1]


cut = set()
for v in ob.data.vertices:
    q = norm(W @ v.co)
    u, vv = front_px(q)
    if any(a <= u <= c and b <= vv <= d for a, b, c, d in spec.get('keep', [])):
        continue
    if any(inside(p, u, vv) for p in spec.get('always', [])):
        cut.add(v.index)
    elif any(inside(p, u, vv) for p in spec.get('front', [])) and side_u(q) < limit(vv):
        cut.add(v.index)
print(f'cut {len(cut)} of {len(ob.data.vertices)} vertices')

# Duplicate the object: one keeps the cut faces, the other the rest. A face goes with the cut when all of its vertices are cut.
part = ob.copy(); part.data = ob.data.copy(); part.name = NAME + '_cut'
bpy.context.scene.collection.objects.link(part)
for obj, keep_cut in ((ob, False), (part, True)):
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    sel = {bm.verts[i] for i in cut}
    faces = [f for f in bm.faces if all(v in sel for v in f.verts) != keep_cut]
    bmesh.ops.delete(bm, geom=faces, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(obj.data); bm.free()
ob.name = NAME
print('remaining faces', len(ob.data.polygons), 'cut faces', len(part.data.polygons))

for obj, fn in ((ob, NAME), (part, NAME + '_cut')):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True); bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=str(out / f'{fn}.fbx'), use_selection=True, axis_forward='Z', axis_up='Y',
                             apply_scale_options='FBX_SCALE_UNITS', path_mode='COPY', embed_textures=False,
                             mesh_smooth_type='FACE', add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=str(out / f'{NAME}.blend'))

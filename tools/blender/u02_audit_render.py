"""U02-RECOVERY · render one character stage under fixed, identical conditions for before/after audits.

blender -b --factory-startup --python tools/blender/u02_audit_render.py -- <out_dir> <label> <source> [options]

<source>  .glb (generator output, its own material) or .blend (the largest mesh, armature modifiers disabled so the
          bind pose is shown). Options:
  --object NAME        mesh to take from a .blend
  --base PNG --normal PNG   replace the material with these textures (Unity maps)
  --clay               geometry only (uniform grey material, same lights)
  --matte              generator material with metallic forced to 0 (as imported into Unity), roughness map kept
  --decimate N         collapse-decimate to N triangles first, keeping UVs/textures (comparison)

Fixed conditions for every stage: orthographic cameras framed from the model's own height (front -Y, left side +X,
back +Y), the same three sun lights, grey world, Filmic-free Standard view, EEVEE, 1024 px full views and 640 px
close-ups (face, left shoulder, left hand, lower legs). Writes <out_dir>/<label>_<view>.png and <label>.json
(triangles, vertices, UV islands, texture sizes, bbox).
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
OUT, LABEL, SRC = Path(argv[0]).resolve(), argv[1], Path(argv[2]).resolve()   # Blender resolves relative render paths elsewhere
opt = {}
i = 3
while i < len(argv):
    if argv[i] in ('--clay', '--matte'):
        opt[argv[i][2:]] = True; i += 1
    else:
        opt[argv[i][2:]] = argv[i + 1]; i += 2
OUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
if SRC.suffix.lower() == '.glb':
    bpy.ops.import_scene.gltf(filepath=str(SRC))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
else:
    with bpy.data.libraries.load(str(SRC), link=False) as (src, dst):
        dst.objects = list(src.objects)
    for o in dst.objects:
        if o is not None:
            bpy.context.scene.collection.objects.link(o)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    if 'object' in opt:
        meshes = [o for o in meshes if o.name == opt['object']]
obj = max(meshes, key=lambda o: len(o.data.vertices))
for o in list(bpy.context.scene.objects):
    if o is not obj:
        bpy.data.objects.remove(o, do_unlink=True)
if 'decimate' in opt:
    # comparison only: plain collapse decimation that keeps the generator's UVs and textures (no remesh, no re-bake)
    d = obj.modifiers.new('audit_decimate', 'DECIMATE'); d.decimate_type = 'COLLAPSE'
    obj.data.calc_loop_triangles()
    d.ratio = int(opt['decimate']) / len(obj.data.loop_triangles)
    d.delimit = {'UV'}; d.use_symmetry = False
for m in obj.modifiers:
    if m.type == 'ARMATURE':
        m.show_viewport = False; m.show_render = False
obj.parent = None
bpy.context.view_layer.update()

# world-space bbox (generator glTF imports carry a node rotation)
dg = bpy.context.evaluated_depsgraph_get()
me_eval = obj.evaluated_get(dg).to_mesh()
co = np.array([obj.matrix_world @ v.co for v in me_eval.vertices])
me_eval.calc_loop_triangles()
tris = len(me_eval.loop_triangles)
obj.evaluated_get(dg).to_mesh_clear()
lo, hi = co.min(0), co.max(0)
H = float(hi[2] - lo[2])
cx, cy = float((lo[0] + hi[0]) / 2), float((lo[1] + hi[1]) / 2)


def uv_islands(me):
    bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    if uv is None:
        bm.free(); return 0
    bm.faces.ensure_lookup_table()
    seen, n = set(), 0
    for f in bm.faces:
        if f.index in seen:
            continue
        n += 1; stack = [f]; seen.add(f.index)
        while stack:
            g = stack.pop()
            for l in g.loops:
                e = l.edge
                for h in e.link_faces:
                    if h.index in seen:
                        continue
                    # same island when the shared edge has matching UVs on both faces
                    la = [x for x in g.loops if x.edge == e]
                    lb = [x for x in h.loops if x.edge == e]
                    if la and lb:
                        a0, a1 = la[0][uv].uv, la[0].link_loop_next[uv].uv
                        b0, b1 = lb[0][uv].uv, lb[0].link_loop_next[uv].uv
                        if ((a0 - b1).length < 1e-5 and (a1 - b0).length < 1e-5) or \
                           ((a0 - b0).length < 1e-5 and (a1 - b1).length < 1e-5):
                            seen.add(h.index); stack.append(h)
    bm.free()
    return n


stats = dict(label=LABEL, source=SRC.name, object=obj.name, triangles=tris, vertices=len(obj.data.vertices),
             uv_islands=uv_islands(obj.data), height_units=round(H, 4),
             images=sorted({f'{im.name}:{im.size[0]}x{im.size[1]}' for im in bpy.data.images if im.size[0] > 0}))

# --- material ------------------------------------------------------------------------------
if opt.get('clay') or 'base' in opt:
    mat = bpy.data.materials.new(f'audit_{LABEL}')
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Roughness'].default_value = 0.75
    if opt.get('clay'):
        bsdf.inputs['Base Color'].default_value = (0.42, 0.42, 0.42, 1)
    else:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(opt['base'])
        nt.links.new(t.outputs['Color'], bsdf.inputs['Base Color'])
        if 'normal' in opt:
            n = nt.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(opt['normal'])
            n.image.colorspace_settings.name = 'Non-Color'
            nm = nt.nodes.new('ShaderNodeNormalMap')
            nt.links.new(n.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
        stats['images'] = [f'{Path(opt["base"]).name}', Path(opt.get('normal', '')).name]
    obj.data.materials.clear(); obj.data.materials.append(mat)
else:
    for slot in obj.material_slots:   # generator materials: keep maps
        if opt.get('matte') and slot.material and slot.material.use_nodes:
            # Unity URP setup for skin/fur: metallic 0 (the generator packs ~0.7 metallic), roughness map kept
            nt = slot.material.node_tree
            for b in (n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'):
                for l in list(b.inputs['Metallic'].links):
                    nt.links.remove(l)
                b.inputs['Metallic'].default_value = 0.0

# --- fixed lights / world / render ---------------------------------------------------------
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
sc.view_settings.look = 'None'
sc.render.film_transparent = False
w = bpy.data.worlds.new('audit'); sc.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.16, 0.16, 0.17, 1)
w.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.0
for name, rot, energy in (('key', (50, 0, -35), 3.2), ('fill', (65, 0, 140), 1.1), ('rim', (35, 0, 180), 1.6)):
    ld = bpy.data.lights.new(name, 'SUN'); ld.energy = energy; ld.angle = math.radians(8)
    lo_ = bpy.data.objects.new(name, ld); sc.collection.objects.link(lo_)
    lo_.rotation_euler = [math.radians(a) for a in rot]
cam_d = bpy.data.cameras.new('cam'); cam_d.type = 'ORTHO'
cam = bpy.data.objects.new('cam', cam_d); sc.collection.objects.link(cam); sc.camera = cam
cam_d.clip_start = 0.01 * H; cam_d.clip_end = 20 * H


def shoot(name, view, centre, size, px):
    """view: 'front' (looks +Y), 'back' (looks -Y), 'side' (from +X, looks -X)."""
    c = Vector(centre)
    d = {'front': Vector((0, -1, 0)), 'back': Vector((0, 1, 0)), 'side': Vector((1, 0, 0))}[view]
    cam.location = c + d * 5 * H
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    cam_d.ortho_scale = size
    sc.render.resolution_x = sc.render.resolution_y = px
    sc.render.filepath = str(OUT / f'{LABEL}_{name}.png')
    bpy.ops.render.render(write_still=True)


mid = (cx, cy, float(lo[2]) + 0.5 * H)
for v in ('front', 'side', 'back'):
    shoot(v, v, mid, 1.32 * H, 1024)
# close-ups from the model's own landmarks (fractions of its height), left side of the character (+X)
z0 = float(lo[2])
left = co[co[:, 0] > cx]
tip = left[np.argmax(left[:, 0])]
shoot('face', 'front', (cx, cy, z0 + 0.88 * H), 0.24 * H, 640)
shoot('face_side', 'side', (cx, cy, z0 + 0.88 * H), 0.24 * H, 640)
shoot('shoulder', 'front', (cx + 0.17 * H, cy, z0 + 0.74 * H), 0.30 * H, 640)
shoot('shoulder_back', 'back', (cx + 0.17 * H, cy, z0 + 0.74 * H), 0.30 * H, 640)
hand_c = tip.copy(); hand_c[0] -= 0.07 * H
shoot('hand', 'front', tuple(hand_c), 0.2 * H, 640)
shoot('legs', 'front', (cx, cy, z0 + 0.2 * H), 0.42 * H, 640)
(OUT / f'{LABEL}.json').write_text(json.dumps(stats, indent=1), encoding='utf-8')
print('AUDIT_OK', json.dumps(stats))

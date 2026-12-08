"""U08 · review renders of a GLB/FBX: front, side, back, 3/4, wireframe, stats.

blender -b --factory-startup --python tools/blender/u08_review.py -- <model> <out_dir> [--height 2.6] [--res 1024]
                                                                       [--engine EEVEE|WORKBENCH] [--yaw 0]
Writes <out_dir>/{front,side,back,q34,wire_front,wire_q34,clay_q34}.png and stats.json.
--height rescales to that height in metres (0 keeps the file scale). --yaw rotates the model so it faces -Y (Blender front).
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = Path(argv[0]).resolve(), Path(argv[1]).resolve()
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1, 2) if argv[i].startswith('--')}
HEIGHT, RES = float(opt.get('height', 0)), int(opt.get('res', 1024))
ENGINE, YAW = opt.get('engine', 'EEVEE'), float(opt.get('yaw', 0))
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
if src.suffix.lower() in ('.glb', '.gltf'):
    bpy.ops.import_scene.gltf(filepath=str(src))
else:
    bpy.ops.import_scene.fbx(filepath=str(src))
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
root = bpy.data.objects.new('ROOT', None)
bpy.context.scene.collection.objects.link(root)
for o in bpy.context.scene.objects:
    if o.parent is None and o is not root:
        o.parent = root
root.rotation_euler.z = math.radians(YAW)
bpy.context.view_layer.update()


def bounds():
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


lo, hi = bounds()
if HEIGHT > 0:
    s = HEIGHT / max(hi.z - lo.z, 1e-6)
    root.scale = (s, s, s)
    bpy.context.view_layer.update()
    lo, hi = bounds()
root.location -= Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
bpy.context.view_layer.update()
lo, hi = bounds()
size = hi - lo
centre = (lo + hi) / 2

stats = dict(source=str(src).replace('\\', '/'), objects=len(meshes),
             triangles=sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes),
             vertices=sum(len(o.data.vertices) for o in meshes),
             materials=sorted({s.material.name for o in meshes for s in o.material_slots if s.material}),
             images=sorted(f'{i.name} {i.size[0]}x{i.size[1]}' for i in bpy.data.images if i.size[0]),
             uv_layers=sorted({u.name for o in meshes for u in o.data.uv_layers}),
             size_m=[round(v, 3) for v in size], scaled_to=HEIGHT or None)

sc = bpy.context.scene
sc.render.resolution_x = sc.render.resolution_y = RES
sc.render.film_transparent = False
world = bpy.data.worlds.new('W')
sc.world = world
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (0.11, 0.12, 0.14, 1)
world.node_tree.nodes['Background'].inputs[1].default_value = 0.6


def light(name, rot, energy, color=(1, 1, 1)):
    d = bpy.data.lights.new(name, 'SUN')
    d.energy, d.color, d.angle = energy, color, math.radians(4)
    o = bpy.data.objects.new(name, d)
    o.rotation_euler = [math.radians(a) for a in rot]
    sc.collection.objects.link(o)


light('Key', (50, 0, -35), 3.2, (1, 0.96, 0.9))
light('Fill', (65, 0, 140), 0.9, (0.75, 0.82, 1))
light('Rim', (20, 0, 175), 2.2, (0.8, 0.9, 1))

cam_d = bpy.data.cameras.new('Cam')
cam_d.type = 'ORTHO'
cam_d.ortho_scale = max(size.x, size.y, size.z) * 1.15
cam = bpy.data.objects.new('Cam', cam_d)
sc.collection.objects.link(cam)
sc.camera = cam


def shoot(name, yaw_deg, elev_deg=0):
    r = max(size) * 3
    a, e = math.radians(yaw_deg), math.radians(elev_deg)
    cam.location = centre + Vector((math.sin(a) * math.cos(e) * r, -math.cos(a) * math.cos(e) * r, math.sin(e) * r))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = str(out / f'{name}.png')
    bpy.ops.render.render(write_still=True)


if ENGINE == 'EEVEE':
    sc.render.engine = 'BLENDER_EEVEE'
else:
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'TEXTURE'
sc.view_settings.view_transform = 'AgX' if 'AgX' in [v.identifier for v in type(sc.view_settings).bl_rna.properties['view_transform'].enum_items] else 'Standard'
shoot('front', 0)
shoot('side', 90)
shoot('back', 180)
shoot('q34', 35, 8)

sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'MATCAP'
sc.display.shading.color_type = 'SINGLE'
sc.display.shading.single_color = (0.75, 0.75, 0.75)
shoot('clay_q34', 35, 8)
shoot('clay_front', 0)
sc.display.shading.show_object_outline = False
for o in meshes:
    o.show_wire = True
    o.show_all_edges = True
sc.render.use_freestyle = False
# Workbench draws object wire overlays only in the viewport; use a wireframe modifier copy for the still.
for o in meshes:
    m = o.modifiers.new('wire', 'WIREFRAME')
    m.thickness = max(size) * 0.0006
    m.use_replace = False
shoot('wire_q34', 35, 8)
(out / 'stats.json').write_text(json.dumps(stats, indent=1), encoding='utf-8')
print('REVIEW', json.dumps(stats))

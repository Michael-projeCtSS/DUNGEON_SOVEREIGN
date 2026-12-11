"""Turntable preview of a GLB/FBX (4 views, Eevee, neutral light): blender -b --factory-startup --python tools/blender/u09_preview_glb.py -- <model> <out.png>"""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
src, out = a[0], a[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
(bpy.ops.import_scene.gltf if src.lower().endswith(('.glb', '.gltf')) else bpy.ops.import_scene.fbx)(filepath=src)
ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
for o in ms:
    for c in o.bound_box:
        w = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
ctr = (lo + hi) / 2; size = max(hi - lo)
sc = bpy.context.scene
eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x, sc.render.resolution_y = 600, 600
sc.world = bpy.data.worlds.new('W'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.3, 0.3, 0.32, 1)
sun = bpy.data.objects.new('SUN', bpy.data.lights.new('SUN', 'SUN')); sun.data.energy = 3.5; sun.rotation_euler = (math.radians(50), 0, math.radians(30)); sc.collection.objects.link(sun)
cam = bpy.data.objects.new('CAM', bpy.data.cameras.new('CAM')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = size * 1.15
import os
tiles = []
for i, ang in enumerate((0, 90, 180, 270)):
    r = math.radians(ang); d = Vector((math.sin(r), -math.cos(r), 0.35)).normalized()
    cam.location = ctr + d * size * 4; cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    p = out.replace('.png', f'_{i}.png'); sc.render.filepath = p; bpy.ops.render.render(write_still=True); tiles.append(p)
print('PREVIEW', out, 'size', [round(x, 3) for x in (hi - lo)], 'tris', sum(len(o.data.polygons) for o in ms))

"""U09 · render a DS rig FBX without its cape (front | side | back, workbench, texture colours) for the mesh audit.
usage: blender -b --factory-startup --python u09_ds_body_render.py -- <rig.fbx> <out.png> [--with-cape]"""
import sys, math, bpy
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
src, out, with_cape = a[0], a[1], '--with-cape' in a
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
sc = bpy.context.scene
meshes = [o for o in sc.objects if o.type == 'MESH']
for o in meshes:
    if 'Cape' in o.name and not with_cape:
        o.hide_render = True
vis = [o for o in meshes if not o.hide_render]
pts = [o.matrix_world @ Vector(c) for o in vis for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
ctr = (lo + hi) / 2; H = hi.z - lo.z
sc.render.engine = 'BLENDER_WORKBENCH'
sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = "TEXTURE" if "--flat" not in a else "MATERIAL"; sh.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 700, 1100
sc.render.film_transparent = False
w = bpy.data.worlds.new('W'); sc.world = w
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = H * 1.12
import os
tiles = []
for name, d in (('front', Vector((0, -1, 0))), ('side', Vector((1, 0, 0))), ('back', Vector((0, 1, 0)))):
    cam.location = ctr + d * 8
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    p = out.replace('.png', f'_{name}.png'); sc.render.filepath = p
    bpy.ops.render.render(write_still=True); tiles.append(p)
print('BODY RENDER', tiles, 'meshes', [(o.name, len(o.data.polygons), o.hide_render) for o in meshes])

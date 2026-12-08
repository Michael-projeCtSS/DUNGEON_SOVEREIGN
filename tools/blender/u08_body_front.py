"""U08D · flat front render of an atlas base body (bind pose) as the img2img base of a dressed-hero reference, so the dressed
reference keeps the exact proportions and pose of the body the armour has to fit.
blender -b --factory-startup --python tools/blender/u08_body_front.py -- <SK_x.fbx> <basecolor.png> <out.png> [W H]"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
fbx, tex, out = Path(a[0]).resolve(), Path(a[1]).resolve(), Path(a[2]).resolve()
W, H = (int(a[3]), int(a[4])) if len(a) > 4 else (1024, 1536)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx))
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
img = bpy.data.images.load(str(tex))
mat = bpy.data.materials.new('Body')
nt = mat.node_tree
bsdf = nt.nodes['Principled BSDF']
t = nt.nodes.new('ShaderNodeTexImage'); t.image = img
nt.links.new(t.outputs[0], bsdf.inputs['Base Color'])
bsdf.inputs['Roughness'].default_value = 0.7
for o in meshes:
    o.data.materials.clear(); o.data.materials.append(mat)
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c = (lo + hi) / 2
sc = bpy.context.scene
sc.render.resolution_x, sc.render.resolution_y = W, H
sc.render.engine = 'BLENDER_EEVEE'
w = bpy.data.worlds.new('W'); sc.world = w
w.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.5, 0.5, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = 1.0
sc.view_settings.view_transform = 'Standard'
for name, rot, e in (('K', (40, 0, -20), 2.5), ('F', (60, 0, 160), 1.2)):
    d = bpy.data.lights.new(name, 'SUN'); d.energy = e
    o = bpy.data.objects.new(name, d); o.rotation_euler = [math.radians(v) for v in rot]; sc.collection.objects.link(o)
cd = bpy.data.cameras.new('C'); cd.type = 'ORTHO'
size = hi - lo
cd.ortho_scale = max(size.z * 1.08, size.x * 1.08 * H / W)
cam = bpy.data.objects.new('C', cd); sc.collection.objects.link(cam); sc.camera = cam
cam.location = Vector((c.x, lo.y - 10, c.z)); cam.rotation_euler = (math.radians(90), 0, 0)
sc.render.filepath = str(out)
bpy.ops.render.render(write_still=True)
print('BODY', out, [round(v, 3) for v in size])

"""Ortho front/side render of a hero head for landmark placement (eyes, mouth): 0.2 mm/px at the default 0.14 m frame.
blender -b --factory-startup --python tools/blender/u09_hero_ortho.py -- <fbx> <out dir> <centre z> [frame m]
The albedo is taken from T_*_BaseColor.png next to the FBX (Meshy single-material heroes)."""
import bpy, sys, os, glob
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
fbx, out, cz = a[0], a[1], float(a[2]); fr = float(a[3]) if len(a) > 3 else 0.14
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=fbx)
alb = (glob.glob(os.path.join(os.path.dirname(fbx), 'T_*_BaseColor.png')) or [None])[0]
for m in bpy.data.materials:
    m.use_nodes = True; nt = m.node_tree; b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b and alb:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(alb); nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
        b.inputs['Metallic'].default_value = 0; b.inputs['Roughness'].default_value = 0.7
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x = sc.render.resolution_y = int(round(fr / 0.0002))
w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 1.0; sc.world = w
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = fr
for n, loc, rot in (('front', (0, -1, cz), (1.5708, 0, 0)), ('side', (1, 0, cz), (1.5708, 0, 1.5708))):
    cam.location = loc; cam.rotation_euler = rot
    sc.render.filepath = os.path.join(out, f'ortho_{n}.png'); bpy.ops.render.render(write_still=True)
print('ORTHO', out, 'px', sc.render.resolution_x, 'm/px', fr / sc.render.resolution_x, 'cz', cz)

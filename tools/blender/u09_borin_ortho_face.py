# ortho front/profile render of the candidate head for eye/mouth placement (0.14 m frame, 700 px -> 0.2 mm/px)
import bpy, sys, os
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
blend, out, cx, cz = a[0], a[1], float(a[2]), float(a[3])
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
texdirs = os.environ['TEXDIR'].split(';')
for m in bpy.data.materials:
    m.use_nodes = True; nt = m.node_tree
    bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not bsdf: continue
    base = 'T_HERO_TANK_B_BODY' if 'TANK_B' in m.name else ('T_HERO_TANK_C_BODY' if ('BODY' in m.name) else None)
    if not base: continue
    for d in texdirs:
        f = os.path.join(d, base + '_BaseColor.png')
        if os.path.exists(f):
            tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images.load(f)
            nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color']); break
for o in sc.objects:
    if o.type == 'MESH': o.hide_render = o.name != 'SK_BORIN_HEAD_B' and o.name != 'SK_BORIN_BEARD_B'
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x = sc.render.resolution_y = 700
w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 1.0; sc.world = w
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 0.14
for n, loc, rot in (('front', (cx, -1, cz), (1.5708, 0, 0)), ('side', (1, 0, cz), (1.5708, 0, 1.5708))):
    cam.location = loc; cam.rotation_euler = rot
    sc.render.filepath = f'{out}/ortho_{n}.png'; bpy.ops.render.render(write_still=True)

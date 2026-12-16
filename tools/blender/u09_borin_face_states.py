# renders the v2 face in states: open / blink / jaw open / gaze left, front and 3/4 (perspective 85 mm)
import bpy, sys, os, math
from mathutils import Vector, Euler
a = sys.argv[sys.argv.index('--') + 1:]
blend, out = a[0], a[1]
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
texdirs = os.environ['TEXDIR'].split(';')
for m in bpy.data.materials:
    if m.name.startswith('M_BORIN_EYE') or m.name.startswith('M_BORIN_RAW'): continue
    m.use_nodes = True; nt = m.node_tree
    bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not bsdf: continue
    base = os.environ.get('BASETEX') if os.environ.get('BASETEX') and 'EYE' not in m.name.upper() and 'IRIS' not in m.name.upper() else 'T_HERO_TANK_B_BODY' if 'TANK_B' in m.name else ('T_HERO_TANK_C_HAIR' if 'HAIR' in m.name else ('T_HERO_TANK_C_BODY' if 'BODY' in m.name else None))
    if not base: continue
    for kind in ('BaseColor', 'Normal'):
        for d in texdirs:
            f = os.path.join(d, base + '_' + kind + '.png')
            if os.path.exists(f):
                tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images.load(f)
                if kind == 'BaseColor': nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color'])
                else:
                    tn.image.colorspace_settings.name = 'Non-Color'; nm = nt.nodes.new('ShaderNodeNormalMap')
                    nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
                break
    bsdf.inputs['Metallic'].default_value = 0; bsdf.inputs['Roughness'].default_value = 0.6
for o in sc.objects:
    if o.type == 'MESH': o.hide_render = not (o.name.startswith('SK_' + os.environ.get('PFX', 'BORIN') + '_')) or any(h and h in o.name for h in os.environ.get('HIDE', '').split(','))
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x = sc.render.resolution_y = 520
w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.16, 0.16, 0.18, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.7; sc.world = w
c = Vector((0.0, float(os.environ.get('CY_', '-0.02')), float(os.environ.get('CZ', '1.515'))))
def light(name, loc, energy):
    l = bpy.data.lights.new(name, 'AREA'); l.energy = energy; l.size = 0.5
    ob = bpy.data.objects.new(name, l); sc.collection.objects.link(ob); ob.location = c + Vector(loc)
    ob.rotation_euler = (c - ob.location).to_track_quat('-Z', 'Y').to_euler()
light('key', (-0.6, -0.9, 0.5), 45); light('fill', (0.8, -0.7, 0.1), 18); light('rim', (0.3, 0.9, 0.6), 30)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 85
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
head = bpy.data.objects[os.environ.get('HEAD', 'SK_BORIN_HEAD_B')]
kb = head.data.shape_keys.key_blocks['Blink']
pb = arm.pose.bones
def state(blink=0.0, jaw=0.0, gaze=0.0, gazex=0.0, gazey=0.0):
    kb.value = blink
    pb['mixamorig:Jaw'].rotation_mode = 'XYZ'; pb['mixamorig:Jaw'].rotation_euler = Euler((math.radians(jaw), 0, 0))
    for e in ('mixamorig:LeftEye', 'mixamorig:RightEye'):
        pb[e].rotation_mode = 'XYZ'; pb[e].rotation_euler = Euler((math.radians(gazex), math.radians(gazey), math.radians(gaze)))
    bpy.context.view_layer.update()
STATES = {'open': {}, 'blink': {'blink': 1.0}, 'half': {'blink': 0.5}, 'jaw': {'jaw': float(os.environ.get('JAW', '14'))}, 'jawneg': {'jaw': -float(os.environ.get('JAW', '14'))},
          'gaze': {'gaze': float(os.environ.get('GAZE', '18'))}, 'gazex': {'gazex': 18.0}, 'gazey': {'gazey': 18.0}}
for tag in os.environ.get('STATES', 'open,blink,half,jaw,gaze').split(','):
    kw = STATES[tag]
    state(**kw)
    for vn, ang, d in (('front', 0, float(os.environ.get('CD', '0.62'))), ('q45', 40, float(os.environ.get('CD', '0.62')))):
        r = math.radians(ang)
        cam.location = c + Vector((math.sin(r) * d, -math.cos(r) * d, 0.01))
        cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = f'{out}/{tag}_{vn}.png'; bpy.ops.render.render(write_still=True)

# Headless studio renders of a character head: same lights/camera for every candidate.
# blender -b --factory-startup --python render_head.py -- <fbx> <outdir> <tag> [hide_csv] [height_m]
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
fbx, out, tag = a[0], a[1], a[2]
hide = [h for h in (a[3].split(',') if len(a) > 3 and a[3] != '-' else []) if h]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
sc = bpy.context.scene
arm = next((o for o in sc.objects if o.type == 'ARMATURE'), None)
for o in sc.objects:
    if o.type == 'MESH' and any(h.lower() in o.name.lower() for h in hide): o.hide_render = True
meshes = [o for o in sc.objects if o.type == 'MESH' and not o.hide_render]
import os, re, glob
texdirs = (os.environ.get('TEXDIR') or os.path.dirname(fbx)).split(';')
texs = [t for d in texdirs for t in glob.glob(os.path.join(d, 'T_*_BaseColor.png'))]
def find_tex(matname, kind):
    if os.environ.get('TEXALL'):   # one atlas for every material (e.g. the CF09 orc/troll share T_CF09_*)
        q = os.environ['TEXALL'].replace('_BaseColor.png', '_' + kind + '.png'); return q if os.path.exists(q) else None
    n = re.sub(r'\.\d+$', '', matname)
    key = 'T_HERO_TANK_C_BODY' if n.startswith('BODY__') else 'T_' + n[2:].replace('_MOD_', '_')
    for t in texs:
        if os.path.basename(t) == key + '_BaseColor.png':
            q = t.replace('_BaseColor.png', '_' + kind + '.png')
            return q if os.path.exists(q) else None
    return None
for m in bpy.data.materials:
    m.use_nodes = True; nt = m.node_tree
    bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not bsdf: continue
    for kind, inp in (('BaseColor', 'Base Color'), ('Normal', None)):
        f = find_tex(m.name, kind)
        if not f: continue
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images.load(f)
        if kind == 'BaseColor': nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color'])
        else:
            tn.image.colorspace_settings.name = 'Non-Color'; nm = nt.nodes.new('ShaderNodeNormalMap')
            nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    bsdf.inputs['Metallic'].default_value = 0.0; bsdf.inputs['Roughness'].default_value = 0.6
# head centre from the Head bone, else the top of the bounds
head = None
if arm:
    for b in arm.data.bones:
        if b.name.lower().endswith('head') and 'top' not in b.name.lower(): head = arm.matrix_world @ b.head_local; break
zmax = max((o.matrix_world @ Vector(c)).z for o in meshes for c in o.bound_box)
if head is None: head = Vector((0, 0, zmax - 0.12))
c = Vector((head.x, head.y, (head.z + zmax) / 2 - 0.02))
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x = sc.render.resolution_y = 720
sc.render.film_transparent = False
w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.16, 0.16, 0.18, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.6; sc.world = w
def light(name, loc, energy, col):
    l = bpy.data.lights.new(name, 'AREA'); l.energy = energy; l.color = col; l.size = 0.6
    ob = bpy.data.objects.new(name, l); sc.collection.objects.link(ob); ob.location = c + Vector(loc)
    ob.rotation_euler = (c - ob.location).to_track_quat('-Z', 'Y').to_euler()
light('key', (-0.7, -1.0, 0.6), 60, (1, 0.95, 0.9)); light('fill', (0.9, -0.8, 0.1), 25, (0.85, 0.9, 1)); light('rim', (0.3, 1.0, 0.7), 40, (1, 1, 1))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 85
# front = -Y (Blender FBX import of a +Z-forward Unity model faces -Y)
views = {'front': 0, 'q45': 45, 'profile': 90, 'back': 180}
for n, ang in views.items():
    r = math.radians(ang); d = 1.35
    cam.location = c + Vector((math.sin(r) * d, -math.cos(r) * d, 0.02))
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f'{out}/{tag}_{n}.png'
    bpy.ops.render.render(write_still=True)

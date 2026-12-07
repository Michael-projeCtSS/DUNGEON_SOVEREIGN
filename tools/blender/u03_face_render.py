"""U03 · face blend-shape evidence: the textured head (matte) at weight 0 and each Face_* shape at 1.0, front + 3/4.

blender -b <.local/u03/bases/<base>/<tag>/<base>_rig.blend> --python tools/blender/u03_face_render.py -- <out_dir> <Key>
Writes <out_dir>/face_<Key>_<shape>_<view>.png (EEVEE, same three lights for every base).
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
out, key = Path(sys.argv[sys.argv.index('--') + 1]), sys.argv[sys.argv.index('--') + 2]
out.mkdir(parents=True, exist_ok=True)
lo = bpy.data.objects[f'SK_{key}_LOD0']
rig = bpy.data.objects['Armature']
rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.matrix_basis.identity()
scene = bpy.context.scene
for o in scene.objects:
    o.hide_render = o is not lo
for m in lo.data.materials:                                  # matte, as in Unity (generator ORM metallic forced to 0)
    b = m.node_tree.nodes.get('Principled BSDF') if m and m.use_nodes else None
    if b:
        for l in list(b.inputs['Metallic'].links):
            m.node_tree.links.remove(l)
        b.inputs['Metallic'].default_value = 0.0
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = scene.render.resolution_y = 640
scene.world = scene.world or bpy.data.worlds.new('w')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0.32, 0.33, 0.35, 1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value = 0.6
for n, e, r in (('key', 3.2, (55, 0, 30)), ('fill', 1.2, (60, 0, -50)), ('rim', 2.0, (110, 0, 180))):
    l = bpy.data.objects.new(n, bpy.data.lights.new(n, 'SUN')); l.data.energy = e
    l.rotation_euler = [math.radians(a) for a in r]; scene.collection.objects.link(l)
zs = [v.co.z for v in lo.data.vertices]
H = max(zs); head = [v.co for v in lo.data.vertices if v.co.z > H * 0.86]
c = sum(head, Vector()) / len(head); hh = H - min(v.z for v in head)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(cam)
cam.data.lens = 85; scene.camera = cam
keys = lo.data.shape_keys.key_blocks if lo.data.shape_keys else []
names = ['Standard'] + [k.name for k in keys if k.name.startswith('Face_')]
for name in names:
    for k in keys:
        k.value = 1.0 if k.name == name else 0.0
    for view, d in (('front', Vector((0, -1, 0.05))), ('34', Vector((-0.7, -1, 0.1)))):
        cam.location = c + d.normalized() * hh * 5.2
        cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(out / f'face_{key}_{name}_{view}.png')
        bpy.ops.render.render(write_still=True)
print('FACE_OK', key, names)

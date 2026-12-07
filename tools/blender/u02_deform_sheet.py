"""U02 · deformation evidence: render every test clip at its key frame, front + side, plus a weight view.

blender -b <.local/u02/races/<key>/<key>_rig.blend> --python tools/blender/u02_deform_sheet.py -- <out_dir> <Key> [--tex]
Writes <out_dir>/deform_<Key>_<Clip>_<view>.png and weights_<Key>_<group>.png (workbench, matcap-free grey).
"""
import bpy, math, sys
from pathlib import Path
args = [a for a in sys.argv[sys.argv.index('--') + 1:] if a != '--tex']
TEX = '--tex' in sys.argv                    # textured variant (generator/baked albedo, same studio light)
out, key = Path(args[0]), args[1]
out.mkdir(parents=True, exist_ok=True)
rig = bpy.data.objects['Armature']
lo = bpy.data.objects[f'SK_{key}_LOD0']
scene = bpy.context.scene
for o in scene.objects:
    o.hide_render = o is not lo
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'SINGLE'
scene.display.shading.single_color = (0.62, 0.6, 0.56)
if TEX:
    scene.display.shading.color_type = 'TEXTURE'
scene.render.resolution_x, scene.render.resolution_y = 700, 900
H = max(v.co.z for v in lo.data.vertices)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(cam)
cam.data.type = 'ORTHO'; cam.data.ortho_scale = H * 1.35
scene.camera = cam
views = {'front': ((0, -8, H * 0.48), (90, 0, 0)), 'side': ((8, 0, H * 0.48), (90, 0, 90))}
frames = {'Idle': 15, 'Walk': 8, 'Run': 5, 'Attack': 9, 'Cast': 18, 'Hit': 4, 'Death': 30}
for clip, f in frames.items():
    rig.animation_data.action = bpy.data.actions[clip]
    scene.frame_set(f)
    for v, (loc, rot) in views.items():
        cam.location = loc; cam.rotation_euler = [math.radians(a) for a in rot]
        scene.render.filepath = str(out / f'deform_{key}_{clip}_{v}{"_tex" if TEX else ""}.png')
        bpy.ops.render.render(write_still=True)
# weight views at bind pose: vertex colours from one group
rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.matrix_basis.identity()
scene.frame_set(0)
scene.display.shading.color_type = 'VERTEX'
me = lo.data
for group in ('LeftArm', 'LeftForeArm', 'Spine1', 'LeftUpLeg'):
    gi = lo.vertex_groups[group].index
    attr = me.color_attributes.get('w') or me.color_attributes.new('w', 'FLOAT_COLOR', 'POINT')
    me.color_attributes.active_color = attr
    for v in me.vertices:
        w = next((g.weight for g in v.groups if g.group == gi), 0.0)
        attr.data[v.index].color = (w, 0.15 + 0.2 * (1 - w), 1 - w, 1)
    cam.location, cam.rotation_euler = (0, -8, H * 0.55), [math.radians(90), 0, 0]
    scene.render.filepath = str(out / f'weights_{key}_{group}.png')
    bpy.ops.render.render(write_still=True)
print('DEFORM_OK')

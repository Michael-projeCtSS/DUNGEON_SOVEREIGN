"""U09 · DSN · extreme pose test of the rigged body WITHOUT cape and weapon (owner + GD, 09.12.2026, section 5), in Blender,
before any equipment is integrated. Poses are rotations about world axes applied in each bone's rest frame (character faces -Y,
left = +X): arms up, arms forward with bent elbows, deep squat, high knee, torso twist, fists (all 30 finger bones curled).

blender -b --factory-startup --python tools/blender/u09_dsn_posetest.py -- <rig.blend> <abs out dir> [--res 640] [--steps 10]
writes <out>/pose_<name>_<view>_<mode>.png (stills) and <out>/seq/<frame>.png (front | side | back, textured, transitions)
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
blend, out = argv[0], Path(argv[1])
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1) if argv[i].startswith('--')}
RES = int(opt.get('res', 640))
STEPS = int(opt.get('steps', 10))
out.mkdir(parents=True, exist_ok=True)
(out / 'seq').mkdir(exist_ok=True)
TPOSE = opt.get('tpose', '0') == '1'
if blend.lower().endswith('.blend'):
    bpy.ops.wm.open_mainfile(filepath=blend)
else:  # Meshy rig (fbx/glb): mixamo skeleton, T-pose, bones prefixed 'mixamorig:'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if blend.lower().endswith('.fbx'):
        bpy.ops.import_scene.fbx(filepath=blend)
    else:
        bpy.ops.import_scene.gltf(filepath=blend)
    for ob_ in bpy.context.scene.objects:
        if ob_.type == 'ARMATURE':
            ob_.animation_data_clear()  # the Meshy rig ships a walk action that would overwrite every pose
            for b_ in ob_.data.bones:
                b_.name = b_.name.split(':')[-1]
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
body = max((o for o in sc.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
# normalise world placement: feet on z=0
zs = [(body.matrix_world @ v.co).z for v in list(body.data.vertices)[::50]]
arm.location.z -= min(zs)
bpy.context.view_layer.update()
H = max((body.matrix_world @ v.co).z for v in list(body.data.vertices)[::20])
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def world_rot(bone, axis, deg):
    rest = arm.data.bones[bone].matrix_local.to_quaternion()
    qw = Quaternion(axis, math.radians(deg))
    return rest.inverted() @ qw @ rest


def curl(bone, deg):
    b = arm.data.bones[bone]
    u = (b.tail_local - b.head_local).normalized()
    side = 1 if bone.startswith('Left') else -1
    palm = Vector((0, 0, -1)) if TPOSE else Vector((-side, 0, 0))  # T-pose palms face down, A-pose the thighs
    ax = u.cross(palm).normalized()
    return world_rot(bone, ax, deg)


FING = [f'{s}Hand{f}{j}' for s in ('Left', 'Right') for f in ('Index', 'Middle', 'Ring', 'Pinky') for j in (1, 2, 3)]
THUMB = [f'{s}HandThumb{j}' for s in ('Left', 'Right') for j in (1, 2, 3)]
POSES = {
    'arms_up': {'LeftArm': (Y, -115), 'RightArm': (Y, 115), 'LeftForeArm': (Y, -15), 'RightForeArm': (Y, 15)},
    'arms_forward': {'LeftArm': (X, -85), 'RightArm': (X, -85), 'LeftForeArm': (X, -70), 'RightForeArm': (X, -70)},
    'squat': {'LeftUpLeg': (X, -95), 'RightUpLeg': (X, -95), 'LeftLeg': (X, 125), 'RightLeg': (X, 125), 'LeftFoot': (X, -30),
              'RightFoot': (X, -30), 'Spine': (X, -20), 'Spine1': (X, -10), 'LeftArm': (X, -60), 'RightArm': (X, -60)},
    'high_knee': {'LeftUpLeg': (X, -90), 'LeftLeg': (X, 95), 'RightUpLeg': (X, 15), 'Spine': (X, 8)},
    'twist': {'Spine': (Z, 15), 'Spine1': (Z, 20), 'Spine2': (Z, 15), 'Neck': (Z, 15), 'LeftArm': (X, -70), 'RightArm': (Y, 60)},
    'fists': {**{b: ('curl', 75) for b in FING}, **{b: ('curl', 40) for b in THUMB}, 'LeftForeArm': (X, -60), 'RightForeArm': (X, -60)},
}
DROP = {'squat': 0.27}
if TPOSE:  # from a T-pose the arms start horizontal
    POSES['arms_up'].update({'LeftArm': (Y, -70), 'RightArm': (Y, 70)})
    POSES['arms_forward'].update({'LeftArm': (Z, 80), 'RightArm': (Z, -80)})
    POSES['squat'].update({'LeftArm': (Y, 45), 'RightArm': (Y, -45)})
    POSES['twist'].update({'LeftArm': (Y, 60), 'RightArm': (Y, -30)})
    POSES['fists'].update({'LeftArm': (Y, 70), 'RightArm': (Y, -70), 'LeftForeArm': (Z, 60), 'RightForeArm': (Z, -60)})


def q_of(bone, spec):
    return curl(bone, spec[1]) if spec[0] == 'curl' else world_rot(bone, spec[0], spec[1])


def apply(pose, t):
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    for bone, spec in POSES.get(pose, {}).items():
        if bone in arm.pose.bones:
            arm.pose.bones[bone].rotation_quaternion = Quaternion().slerp(q_of(bone, spec), t)
    if pose in DROP:
        hips = arm.pose.bones['Hips']
        rest = arm.data.bones['Hips'].matrix_local.to_3x3()
        hips.location = rest.inverted() @ Vector((0, 0.03 * H * t, -DROP[pose] * H * t))
    bpy.context.view_layer.update()


sc.render.engine = 'BLENDER_WORKBENCH'
sc.render.resolution_x, sc.render.resolution_y = RES, int(RES * 1.25)
sc.display.shading.background_type = 'VIEWPORT'
sc.display.shading.background_color = (0.30, 0.31, 0.33)
sc.view_settings.view_transform = 'Standard'
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
cam.data.ortho_scale = H * 1.35


def shade(mode):
    d = sc.display.shading
    if mode == 'tex':
        d.light, d.color_type, d.show_cavity = 'FLAT', 'TEXTURE', False
    else:
        d.light, d.color_type, d.show_cavity = 'STUDIO', 'SINGLE', True
        d.single_color = (0.62, 0.62, 0.64)


def shot(path, az):
    a = math.radians(az)
    tgt = Vector((0, 0, H * 0.52))
    cam.location = tgt + Vector((math.sin(a), -math.cos(a), 0.12)) * 10
    cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


VIEWS = (('front', 0), ('side', -90), ('back', 180), ('q', -35))
for pose in POSES:
    apply(pose, 1.0)
    for mode in ('tex', 'solid'):
        shade(mode)
        for vn, az in VIEWS:
            shot(out / f'pose_{pose}_{vn}_{mode}.png', az)
# transition sequence for the film: rest -> pose -> rest, front / side / back textured
shade('tex')
f = 0
for pose in POSES:
    for t in [i / STEPS for i in range(STEPS + 1)] + [1.0] * 4 + [1 - i / STEPS for i in range(1, STEPS + 1)]:
        apply(pose, t)
        for vn, az in VIEWS[:3]:
            shot(out / 'seq' / f'{f:04d}_{vn}.png', az)
        f += 1
apply('rest', 0)
print('POSETEST frames', f, out)

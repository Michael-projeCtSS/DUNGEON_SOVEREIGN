"""U08E · prototype fix of the wide bind-pose stance (see docs/RACE_AUDIT_U08.md): rotate each thigh inwards about the
forward axis around the hip so that the ankle spacing becomes --target x height, counter-rotate the foot so the sole stays
flat, bake the deformation into the meshes and apply the pose as the new rest pose. Works on a COPY: writes
<out_dir>/<name>_legfix.fbx plus before/after front renders; the Unity assets are not touched.

usage: blender -b --factory-startup --python u08_leg_fix.py -- <SK.fbx> <out_dir> [--target 0.14]
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = Path(argv[0]).resolve(), Path(argv[1]).resolve()
TARGET = float(argv[argv.index('--target') + 1]) if '--target' in argv else 0.14
out.mkdir(parents=True, exist_ok=True)
name = src.stem

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src))
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
sc = bpy.context.scene


def render(tag):
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    cam = bpy.data.objects.get('Cam')
    if cam is None:
        cd = bpy.data.cameras.new('Cam'); cd.type = 'ORTHO'
        cam = bpy.data.objects.new('Cam', cd); sc.collection.objects.link(cam); sc.camera = cam
        sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'MATCAP'
        sc.render.resolution_x, sc.render.resolution_y = 600, 900
    cam.data.ortho_scale = (hi.z - lo.z) * 1.1
    c = (lo + hi) / 2
    cam.location = (c.x, c.y - 10, c.z); cam.rotation_euler = (math.radians(90), 0, 0)
    sc.render.filepath = str(out / f'{name}_{tag}.png')
    bpy.ops.render.render(write_still=True)


def bone(*keys):
    for b in arm.pose.bones:
        n = b.name.lower()
        if all(k in n for k in keys):
            return b
    raise KeyError(keys)


# The U03F SK files carry a rest pose (T-pose bind) plus an action that poses the A-pose. Work on the rest pose:
# drop the action and clear pose transforms, otherwise the action re-applies on top of the new rest pose.
had_action = bool(arm.animation_data and arm.animation_data.action)
arm.animation_data_clear()
for pb in arm.pose.bones:
    pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()
print('action dropped:', had_action)
render('before')
H = max((o.matrix_world @ Vector(c)).z for o in meshes for c in o.bound_box) - min((o.matrix_world @ Vector(c)).z for o in meshes for c in o.bound_box)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
M = arm.matrix_world
report = {}
for side, sgn in (('l', 1), ('r', -1)):
    th = bone('thigh', side) if any('thigh' in b.name.lower() for b in arm.pose.bones) else bone('upleg', side)
    ft = bone('foot', side)
    Mi = M.inverted()
    hip = M @ th.head; ank = M @ ft.head                    # world space (the FBX armature object may carry a rotation/scale)
    dz = hip.z - ank.z
    ax_goal = max(TARGET * H / 2, abs(hip.x) * 1.08)  # wide-hipped bodies (ogre): never past vertical
    ang = math.atan2(abs(ank.x) - abs(hip.x), dz) - math.atan2(ax_goal - abs(hip.x), dz)
    # world rotation about +Y around the hip: a positive angle moves the left (+x) ankle towards the centre
    Rw = Matrix.Translation(hip) @ Matrix.Rotation(sgn * ang, 4, 'Y') @ Matrix.Translation(-hip)
    th.matrix = Mi @ Rw @ M @ th.matrix
    bpy.context.view_layer.update()
    fh = M @ ft.head
    Rf = Matrix.Translation(fh) @ Matrix.Rotation(-sgn * ang, 4, 'Y') @ Matrix.Translation(-fh)
    ft.matrix = Mi @ Rf @ M @ ft.matrix
    bpy.context.view_layer.update()
    ax_now = abs(ank.x)
    report[side] = dict(ankle_x_before=round(ax_now, 3), ankle_x_after=round(abs((M @ ft.head).x), 3), degrees=round(math.degrees(ang), 2))
bpy.ops.object.mode_set(mode='OBJECT')

# Bake the pose into the meshes, then make it the rest pose.
for o in meshes:
    mod = next((m for m in o.modifiers if m.type == 'ARMATURE'), None)
    if mod is None:
        continue
    if o.data.shape_keys:
        # bake the armature deformation into every shape key: evaluate each key alone, write the deformed positions back
        kb = o.data.shape_keys.key_blocks
        baked = []
        o.show_only_shape_key = True
        for i in range(len(kb)):
            o.active_shape_key_index = i
            dg = bpy.context.evaluated_depsgraph_get()
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            baked.append([v.co.copy() for v in me.vertices])
            ev.to_mesh_clear()
        for i, k in enumerate(kb):
            for d, co in zip(k.data, baked[i]):
                d.co = co
        o.show_only_shape_key = False
        o.active_shape_key_index = 0
        print('baked shape keys:', o.name, len(kb))
        continue
    bpy.context.view_layer.objects.active = o
    keep = mod.name
    bpy.ops.object.modifier_copy(modifier=keep)
    bpy.ops.object.modifier_apply(modifier=keep)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')
render('after')
bpy.ops.export_scene.fbx(filepath=str(out / f'{name}_legfix.fbx'), use_selection=False, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False)
print('LEGFIX', report, 'height', round(H, 3))

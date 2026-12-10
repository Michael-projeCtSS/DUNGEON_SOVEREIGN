"""Strip a Meshy/Mixamo animated FBX to armature + animation (no skin mesh, no textures) for Unity clip import.
blender -b --factory-startup --python tools/blender/u09_anim_strip.py -- <in.fbx> <out.fbx>"""
import sys, bpy
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=a[0])
for o in list(bpy.context.scene.objects):
    if o.type != 'ARMATURE':
        bpy.data.objects.remove(o, do_unlink=True)
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
act = arm.animation_data.action if arm.animation_data else None
fr = act.frame_range if act else (0, 0)
bpy.context.scene.frame_start, bpy.context.scene.frame_end = int(fr[0]), int(fr[1])
arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=a[1], use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True,
                         bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0,
                         apply_unit_scale=True, axis_forward='-Z', axis_up='Y', use_armature_deform_only=False)
print('STRIPPED', a[1], 'frames', fr, 'fps', bpy.context.scene.render.fps, 'bones', len(arm.data.bones))

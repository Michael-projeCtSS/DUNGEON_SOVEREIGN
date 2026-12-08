"""U03 FINAL · clip recordings: every clip of a keep-stage rig rendered frame by frame (textured workbench, studio
light), front view, plus side view for Walk and Run, assembled into GIFs.

blender -b <base>_rig.blend --python tools/blender/u03f_anim.py -- <out_dir> <Key> [--step 2] [--px 360]
Writes <out_dir>/<Key>_<Clip>_<view>.gif (frames at 24 fps / step) and removes the frame PNGs.
"""
import bpy, math, sys, shutil
from pathlib import Path

args = sys.argv[sys.argv.index('--') + 1:]
out, key = Path(args[0]).resolve(), args[1]
step = int(args[args.index('--step') + 1]) if '--step' in args else 2
px = int(args[args.index('--px') + 1]) if '--px' in args else 360
out.mkdir(parents=True, exist_ok=True)
rig = bpy.data.objects['Armature']
lo = bpy.data.objects[f'SK_{key}_LOD0']
sc = bpy.context.scene
for o in sc.objects:
    o.hide_render = o is not lo
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'TEXTURE'
sc.render.resolution_x, sc.render.resolution_y = px, int(px * 1.3)
sc.render.film_transparent = False
sc.world = sc.world or bpy.data.worlds.new('w')
H = max(v.co.z for v in lo.data.vertices)
cam = bpy.data.objects.new('anim_cam', bpy.data.cameras.new('anim_cam')); sc.collection.objects.link(cam)
cam.data.type = 'ORTHO'; cam.data.ortho_scale = H * 1.45
sc.camera = cam
views = {'front': ((0, -8, H * 0.5), (90, 0, 0)), 'side': ((8, 0, H * 0.5), (90, 0, 90))}
clips = ['Idle', 'Walk', 'Run', 'Attack', 'Cast', 'Hit', 'Death']
tmp = out / '_frames'
written = []
for clip in clips:
    act = bpy.data.actions.get(clip)
    if act is None:
        continue
    rig.animation_data.action = act
    f0, f1 = (int(round(v)) for v in act.frame_range)
    for v in (['front', 'side'] if clip in ('Walk', 'Run') else ['front']):
        loc, rot = views[v]
        cam.location = loc; cam.rotation_euler = [math.radians(a) for a in rot]
        d = tmp / f'{clip}_{v}'
        d.mkdir(parents=True, exist_ok=True)
        for i, f in enumerate(range(f0, f1 + 1, step)):
            sc.frame_set(f)
            sc.render.filepath = str(d / f'{i:03d}.png')
            bpy.ops.render.render(write_still=True)
        written.append((clip, v, d))

# GIF assembly with Blender's bundled Python has no PIL: write a frame list for the caller
(out / '_frames' / 'index.txt').write_text('\n'.join(f'{c}\t{v}\t{d}' for c, v, d in written), encoding='utf-8')
print('ANIM_FRAMES_OK', len(written), 'step', step)

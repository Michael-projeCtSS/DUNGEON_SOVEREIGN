"""U02-RECOVERY · render every animation clip of a rig .blend as one frame sequence (for mp4 review videos).

blender -b <rig.blend> --python tools/blender/u02_clip_video.py -- <out_dir> <mesh_name> <view: front|threequarter> [--clay]

Fixed conditions (same as u02_audit_render): EEVEE, Standard view, grey world, three sun lights, orthographic
camera framed from the mesh height. Clips play in order Idle, Walk, Run, Attack, Cast, Hit, Death; each clip is
rendered over its own action frame range. Writes <out_dir>/f_0001.png ... and clips.json (clip -> frame span).
"""
import bpy, json, math, sys
from pathlib import Path
from mathutils import Vector

args = [a for a in sys.argv[sys.argv.index('--') + 1:] if a != '--clay']
CLAY = '--clay' in sys.argv
out, mesh_name, view = Path(args[0]), args[1], args[2]
out.mkdir(parents=True, exist_ok=True)
sc = bpy.context.scene
rig = bpy.data.objects['Armature']
lo = bpy.data.objects[mesh_name]
for o in sc.objects:
    o.hide_render = o not in (lo,)
if CLAY:
    m = bpy.data.materials.new('clay'); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (0.42, 0.42, 0.42, 1); b.inputs['Roughness'].default_value = 0.75
    lo.data.materials.clear(); lo.data.materials.append(m)
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('rev'); sc.world = w; w.use_nodes = True
nt = w.node_tree
bg = next((n for n in nt.nodes if n.type == 'BACKGROUND'), None) or nt.nodes.new('ShaderNodeBackground')
wo = next((n for n in nt.nodes if n.type == 'OUTPUT_WORLD'), None) or nt.nodes.new('ShaderNodeOutputWorld')
nt.links.new(bg.outputs['Background'], wo.inputs['Surface'])
bg.inputs['Color'].default_value = (0.16, 0.16, 0.17, 1)
for name, rot, energy in (('key', (50, 0, -35), 3.2), ('fill', (65, 0, 140), 1.1), ('rim', (35, 0, 180), 1.6)):
    ld = bpy.data.lights.new(name, 'SUN'); ld.energy = energy; ld.angle = math.radians(8)
    ob = bpy.data.objects.new(name, ld); sc.collection.objects.link(ob)
    ob.rotation_euler = [math.radians(a) for a in rot]
H = max(v.co.z for v in lo.data.vertices)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.45 * H
d = Vector((0, -1, 0)) if view == 'front' else Vector((0.7, -1, 0)).normalized()
cam.location = Vector((0, 0, 0.5 * H)) + d * 6 * H
cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
sc.render.resolution_x, sc.render.resolution_y = 720, 900
spans, n = {}, 0
for clip in ('Idle', 'Walk', 'Run', 'Attack', 'Cast', 'Hit', 'Death'):
    act = bpy.data.actions.get(clip)
    if act is None:
        continue
    rig.animation_data.action = act
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    reps = 2 if clip in ('Walk', 'Run') else 1          # cycles shown twice
    spans[clip] = [n + 1, None]
    for _ in range(reps):
        for f in range(f0, f1 + 1):
            sc.frame_set(f); n += 1
            sc.render.filepath = str(out / f'f_{n:04d}.png')
            bpy.ops.render.render(write_still=True)
    spans[clip][1] = n
(out / 'clips.json').write_text(json.dumps(dict(frames=n, spans=spans, view=view, clay=CLAY), indent=1), encoding='utf-8')
print('CLIPVIDEO_OK', n, spans)

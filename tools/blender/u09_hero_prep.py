"""Hero reconstruction prep (CP049): import the CF/Meshy hero FBX (read only), rename the single mesh to SK_<P>_BODY,
measure face landmarks from the mesh + albedo (sclera = bright low-saturation texels in the eye band, per side; mouth =
darkest-red texels on the lower face midline; nose tip = most forward vertex) and save <P>_RECON_v0.blend + landmarks.json.
blender -b --factory-startup --python tools/blender/u09_hero_prep.py -- <fbx> <out dir> <PREFIX> <eye band z0> <z1>"""
import bpy, sys, os, glob, json, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
fbx, out, P, z0, z1 = a[0], a[1], a[2], float(a[3]), float(a[4])
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=fbx)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
me_o = next(o for o in bpy.data.objects if o.type == 'MESH'); me_o.name = f'SK_{P}_BODY'
alb = glob.glob(os.path.join(os.path.dirname(fbx), 'T_*_BaseColor.png'))[0]
img = bpy.data.images.load(alb); W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
me = me_o.data; uv = me.uv_layers.active.data; mw = me_o.matrix_world
vuv = {}
for l in me.loops: vuv.setdefault(l.vertex_index, uv[l.index].uv)
def col(i):
    u = vuv[i]; return px[min(H - 1, int(u.y * H)), min(W - 1, int(u.x * W)), :3]
V = [(i, mw @ v.co) for i, v in enumerate(me.vertices)]
face = [(i, p) for i, p in V if z0 - 0.08 < p.z < z1 + 0.02 and abs(p.x) < 0.09]
ymin = min(p.y for _, p in face)
front = [(i, p) for i, p in face if p.y < ymin + 0.045]
nose = min(front, key=lambda t: t[1].y)[1]
res = {'nose_tip': [round(c, 4) for c in nose]}
for side, sgn in (('L', 1), ('R', -1)):
    pts = []
    for i, p in front:
        if not (z0 < p.z < z1 and sgn * p.x > 0.012): continue
        c = col(i); mx, mn = c.max(), c.min()
        if mx > 0.45 and (mx - mn) < 0.12: pts.append(p)       # sclera: light, unsaturated
    if pts:
        xs = [p.x for p in pts]; zs = [p.z for p in pts]; ys = [p.y for p in pts]
        res['eye_' + side] = {'n': len(pts), 'x': round(sum(xs) / len(xs), 4), 'z': round(sum(zs) / len(zs), 4), 'y_surface': round(min(ys), 4),
                              'half_w': round((max(xs) - min(xs)) / 2, 4), 'half_h': round((max(zs) - min(zs)) / 2, 4)}
lips = []
for i, p in front:
    if abs(p.x) < 0.02 and z0 - 0.08 < p.z < nose.z - 0.01:
        c = col(i)
        if c[0] > c[1] * 1.25 and c[0] > c[2] * 1.15: lips.append(p)
if lips: res['lips'] = {'n': len(lips), 'z_mid': round(sum(p.z for p in lips) / len(lips), 4), 'z_lo': round(min(p.z for p in lips), 4), 'z_hi': round(max(p.z for p in lips), 4), 'y': round(min(p.y for p in lips), 4)}
chin = [p for _, p in front if abs(p.x) < 0.012]
res['chin_z_min_front'] = round(min(p.z for p in chin), 4) if chin else None
res['bones'] = {n: [round(c, 4) for c in arm.matrix_world @ arm.data.bones[n].head_local] for n in ('mixamorig:Neck', 'mixamorig:Head', 'mixamorig:HeadTop_End') if n in arm.data.bones}
json.dump(res, open(os.path.join(out, 'landmarks.json'), 'w'), indent=1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, f'{P}_RECON_v0.blend'))
print('LANDMARKS', json.dumps(res))

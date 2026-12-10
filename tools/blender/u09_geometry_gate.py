"""U09 · CHARACTER GEOMETRY GATE (Character Factory V2, step 4; docs/CHARACTER_GEOMETRY_STANDARD.md). Runs BEFORE rigging.

Owner + GD, 09.12.2026: a generated body is rigged only after this gate. It measures and renders, it does not repair anything:
  * normalised copy (height --height m, feet on z=0, centred), counts, connected components, boundary (hole) edges;
  * arms separate from the torso and legs separate from each other (rows of the front silhouette with 3 / 2 runs);
  * flat fragments under the boots ("skis"): ground-slice footprint per foot and thin low islands;
  * cloth remnants behind the legs: back depth of the side silhouette at knee and calf height;
  * renders: 360 turntables (textured, solid, wireframe), normals (matcap), connected components (random colour per island),
    close-ups of boots, hands, knees and back, neutral front/side/back.

blender -b --factory-startup --python tools/blender/u09_geometry_gate.py -- <in.glb> <abs out dir> [--height 3.0] [--yaw 0]
        [--frames 36] [--res 720]
writes <out>/gate.json, <out>/tt_{tex,solid,wire}/####.png, <out>/still_*.png
"""
import json
import math
import sys
from collections import defaultdict
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = argv[0], Path(argv[1])
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1, 2) if argv[i].startswith('--')}
HT = float(opt.get('height', '3.0'))
YAW = float(opt.get('yaw', '0'))
FR = int(opt.get('frames', '36'))
NOWIRE = opt.get('wire', '1') == '0'
RES = int(opt.get('res', '720'))
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
if src.lower().endswith('.fbx'):
    bpy.ops.import_scene.fbx(filepath=src)
else:
    bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active
for o in list(bpy.context.scene.objects):
    if o is not ob:
        bpy.data.objects.remove(o)
ob.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = ob.data
# normalise: yaw, height, feet on the ground, centred on the bounding box in x/y
R = Matrix.Rotation(math.radians(YAW), 4, 'Z')
me.transform(R)
zs = [v.co.z for v in me.vertices]
s = HT / (max(zs) - min(zs))
me.transform(Matrix.Scale(s, 4))
xs, ys, zs = ([v.co[i] for v in me.vertices] for i in range(3))
me.transform(Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -min(zs))))
me.update()
V = [v.co.copy() for v in me.vertices]
H = max(v.z for v in V)

# ---- topology
bm = bmesh.new()
bm.from_mesh(me)
# glTF import splits vertices along UV seams: weld them first, otherwise every UV chart counts as an island with open edges
seam_split = len(bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5 * HT)
seam_split -= len(bm.verts)
bm.verts.ensure_lookup_table()
bm.faces.ensure_lookup_table()
boundary = sum(1 for e in bm.edges if len(e.link_faces) == 1)
nonmanifold = sum(1 for e in bm.edges if len(e.link_faces) > 2)
comp_of = [-1] * len(bm.faces)
comps = []
for f0 in bm.faces:
    if comp_of[f0.index] >= 0:
        continue
    cid = len(comps)
    stack, faces = [f0], []
    comp_of[f0.index] = cid
    while stack:
        f = stack.pop()
        faces.append(f.index)
        for e in f.edges:
            for g in e.link_faces:
                if comp_of[g.index] < 0:
                    comp_of[g.index] = cid
                    stack.append(g)
    comps.append(faces)
cinfo = []
for cid, fl in enumerate(comps):
    pts = list({v.index: v.co.copy() for i in fl for v in bm.faces[i].verts}.values())
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    cinfo.append(dict(id=cid, faces=len(fl), lo=[round(c, 3) for c in lo], hi=[round(c, 3) for c in hi]))
cinfo.sort(key=lambda c: -c['faces'])
tiny = [c for c in cinfo if c['faces'] < 50]
low_thin = [c for c in cinfo if c['hi'][2] < 0.12 * H and (c['hi'][2] - c['lo'][2]) < 0.03 * H and c['faces'] < 5000]

# ---- silhouettes from the vertices (1 cm cells, 1-cell dilation)
CELL = 0.01 * HT / 3.0


def raster(axis_u, axis_v):
    occ = defaultdict(set)
    for p in V:
        u, v = int(math.floor(p[axis_u] / CELL)), int(math.floor(p[axis_v] / CELL))
        for du in (-1, 0, 1):
            occ[v].add(u + du)
    return occ


def runs(cells):
    if not cells:
        return []
    c = sorted(cells)
    r, start, prev = [], c[0], c[0]
    for x in c[1:]:
        if x != prev + 1:
            r.append((start, prev))
            start = x
        prev = x
    r.append((start, prev))
    return r


front = raster(0, 2)  # x across, z up (seen from the front)
side = raster(1, 2)   # y across, z up
arm_rows = [z for z in range(int(0.55 * H / CELL), int(0.74 * H / CELL))]
arm_sep = sum(1 for z in arm_rows if len(runs(front.get(z, set()))) >= 3) / max(1, len(arm_rows))
leg_rows = [z for z in range(int(0.08 * H / CELL), int(0.38 * H / CELL))]
leg_sep = sum(1 for z in leg_rows if len(runs(front.get(z, set()))) >= 2) / max(1, len(leg_rows))
# crotch: the lowest row (going up) where the centre column becomes occupied
crotch = None
for z in range(int(0.05 * H / CELL), int(0.7 * H / CELL)):
    if 0 in front.get(z, set()) or -1 in front.get(z, set()):
        crotch = round(z * CELL / H, 3)
        break
# ground slice footprint per foot (skis)
g = [p for p in V if p.z < 0.035 * H]
feet = {}
for side_name, sgn in (('right', -1), ('left', 1)):
    q = [p for p in g if sgn * p.x > 0]
    if q:
        feet[side_name] = dict(length=round(max(p.y for p in q) - min(p.y for p in q), 3),
                               width=round(max(p.x for p in q) - min(p.x for p in q), 3), n=len(q))
# behind the legs (cloth remnant): depth of the silhouette behind the median of the leg columns at knee/calf height
back_depth = {}
for name, zr in (('calf', 0.15), ('knee', 0.27)):
    row = [p for p in V if abs(p.z - zr * H) < 0.01 * H]
    if row:
        ymid = sorted(p.y for p in row)[len(row) // 2]
        back_depth[name] = round(max(p.y for p in row) - ymid, 3)
gate = dict(source=src.replace('\\', '/').split('/DUNGEON_SOVEREIGN/')[-1], height_m=HT, verts=len(me.vertices), faces=len(me.polygons),
            components=len(comps), components_lt50_faces=len(tiny), welded_seam_verts=seam_split, low_thin_islands=low_thin[:20],
            biggest_components=cinfo[:12], boundary_edges=boundary, nonmanifold_edges=nonmanifold,
            arm_torso_separation_rows=round(arm_sep, 3), leg_separation_rows=round(leg_sep, 3), crotch_height_ratio=crotch,
            ground_footprint=feet, back_depth_behind_legs_m=back_depth, yaw_deg=YAW)
# automatic checks (thresholds from the A-G comparison, 09.12.2026; the visual review of the boards still decides):
# arms below 70 % separated rows fused with the chest in the rig test of candidate C (webs in arms-up); feet longer than 0.22 H
# are skis (candidate F 0.29 H); thin islands near the floor are flat pieces under the boots
fp = max((f.get('length', 0) for f in feet.values()), default=0)
checks = {'single_watertight_shell': len(comps) <= 2 and boundary == 0, 'arms_clear_of_torso': arm_sep >= 0.70,
          'legs_separated': leg_sep >= 0.95, 'no_skis': fp <= 0.22 * HT, 'no_flat_pieces_on_floor': len(low_thin) == 0,
          'nothing_hanging_behind_legs': back_depth.get('calf', 0) <= 0.09 * HT}
gate['auto_checks'] = checks
gate['auto_verdict'] = 'PASS' if all(checks.values()) else 'FAIL: ' + ', '.join(k for k, v in checks.items() if not v)
(out / 'gate.json').write_text(json.dumps(gate, indent=1), encoding='utf-8')
print('GATE', json.dumps({k: gate[k] for k in ('faces', 'components', 'components_lt50_faces', 'boundary_edges',
                                             'arm_torso_separation_rows', 'leg_separation_rows', 'crotch_height_ratio',
                                             'ground_footprint', 'back_depth_behind_legs_m', 'auto_verdict')}))

# ---- renders
sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.render.resolution_x = sc.render.resolution_y = RES
sc.display.shading.background_type = 'VIEWPORT'
sc.display.shading.background_color = (0.30, 0.31, 0.33)
sc.view_settings.view_transform = 'Standard'
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
pivot = bpy.data.objects.new('pivot', None)
sc.collection.objects.link(pivot)
ob.parent = pivot


def shade(mode):
    d = sc.display.shading
    d.show_cavity = mode in ('solid', 'wire')
    d.cavity_type = 'BOTH'
    if mode == 'tex':
        d.light, d.color_type = 'FLAT', 'TEXTURE'
    elif mode == 'normals':
        d.light, d.color_type, d.studio_light = 'MATCAP', 'SINGLE', 'check_normal+y.exr'
    elif mode == 'comp':
        d.light, d.color_type = 'STUDIO', 'RANDOM'
    else:
        d.light, d.color_type = 'STUDIO', 'SINGLE'
        d.single_color = (0.62, 0.62, 0.64)


def shot(path, az, target, scale, elev=0.0):
    a, e = math.radians(az), math.radians(elev)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))  # az 0: camera at -Y (front)
    cam.location = target + d * 10
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.ortho_scale = scale
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


full = Vector((0, 0, H * 0.5))
for mode in ('tex', 'solid'):
    shade(mode)
    (out / f'tt_{mode}').mkdir(exist_ok=True)
    for i in range(FR):
        pivot.rotation_euler = (0, 0, 2 * math.pi * i / FR)
        shot(out / f'tt_{mode}' / f'{i:04d}.png', 0, full, H * 1.08)
pivot.rotation_euler = (0, 0, 0)
for name, az in (('front', 0), ('left', -90), ('back', 180), ('right', 90)):
    for mode in ('tex', 'solid', 'normals'):
        shade(mode)
        shot(out / f'still_{mode}_{name}.png', az, full, H * 1.08)
# close-ups (textured + solid): boots, hands, knees, back
# hands: the outermost points below the pauldrons (A-pose); pauldron spikes are higher and excluded
low = [p for p in V if 0.30 * H < p.z < 0.60 * H]
hand_pts = sorted(low, key=lambda p: -abs(p.x))[:300]
hz = sum(p.z for p in hand_pts) / len(hand_pts)
hx = sum(abs(p.x) for p in hand_pts) / len(hand_pts) - 0.03 * H
for mode in ('tex', 'solid'):
    shade(mode)
    shot(out / f'still_{mode}_boots_front.png', 0, Vector((0, 0, 0.09 * H)), 0.30 * H, 8)
    shot(out / f'still_{mode}_boots_side.png', -90, Vector((0, 0, 0.09 * H)), 0.30 * H, 8)
    shot(out / f'still_{mode}_boots_back.png', 180, Vector((0, 0, 0.09 * H)), 0.30 * H, 8)
    shot(out / f'still_{mode}_knees.png', 0, Vector((0, 0, 0.28 * H)), 0.30 * H)
    shot(out / f'still_{mode}_back_torso.png', 180, Vector((0, 0, 0.66 * H)), 0.45 * H)
    for sgn, nm in ((-1, 'R'), (1, 'L')):
        shot(out / f'still_{mode}_hand_{nm}.png', 0, Vector((sgn * hx, 0, hz)), 0.20 * H)
        shot(out / f'still_{mode}_hand_{nm}_side.png', -90 * sgn, Vector((sgn * hx, 0, hz)), 0.20 * H)
# wireframe: a wireframe modifier on the evaluated copy, dark lines over the solid body
if NOWIRE:
    sys.exit(0)
shade('solid')
w = ob.copy()
w.data = ob.data.copy()
sc.collection.objects.link(w)
w.parent = pivot
mod = w.modifiers.new('wire', 'WIREFRAME')
mod.thickness = 0.0025 * HT / 3.0
mod.use_replace = True
w.color = (0.05, 0.05, 0.06, 1)
sc.display.shading.color_type = 'OBJECT'
ob.color = (0.72, 0.72, 0.74, 1)
(out / 'tt_wire').mkdir(exist_ok=True)
for i in range(FR):
    pivot.rotation_euler = (0, 0, 2 * math.pi * i / FR)
    shot(out / 'tt_wire' / f'{i:04d}.png', 0, full, H * 1.08)
pivot.rotation_euler = (0, 0, 0)
shot(out / 'still_wire_front.png', 0, full, H * 1.08)
shot(out / 'still_wire_hand_L.png', 0, Vector((hx, 0, hz)), 0.20 * H)
shot(out / 'still_wire_boots_side.png', -90, Vector((0, 0, 0.09 * H)), 0.30 * H, 8)
bpy.data.objects.remove(w)
# connected components: one object per loose part, random colours
shade('comp')
bpy.context.view_layer.objects.active = ob
bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')
for name, az in (('front', 0), ('back', 180), ('left', -90)):
    shot(out / f'still_comp_{name}.png', az, full, H * 1.08)
print('GATE_RENDERS', out)

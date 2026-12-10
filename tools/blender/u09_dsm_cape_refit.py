"""U09 · Death Sovereign MESHY cape REFIT (GD CP19 critical fix): fit the Meshy cloak to the DSM silhouette.

blender -b --factory-startup --python tools/blender/u09_dsm_cape_refit.py -- <body_rig.fbx> <cape_hp.fbx> <abs out dir> [--key value ...]

The Meshy cape is a full cloak (standing collar, two front medallion clasps, open front with embroidered panels).
u09_dsm_assemble.py scaled it uniformly and pushed it out of the body, so it hung as a slab ~0.2 m behind the back.
This refit rebuilds its shape around the DSM, keeping the source UVs / 4K embroidery (no re-bake, no regeneration):

* polar mapping around the torso axis: each vertex = (theta, height, radius); radius splits into the cloak's smooth
  inner surface + residual (folds, hem, collar roll); the inner surface is replaced by the DSM torso envelope
  (torso + neck + armour skirt, WITHOUT pauldrons and arms) with clearance and a hanging-cloth rule (cloth falls from
  the widest point above, slowly), so the collar sits on the gorget/trapezius between the pauldrons and the cloak
  comes out from under them;
* collar zone keeps the full wrap so the two medallion clasps close on the chest; below it the open front panels are
  swept back (theta compressed) so they hang behind the arms and do not hide the breastplate or the 3/4 silhouette;
* skinning: collar on Spine2/Neck/shoulders, lower rows down the spine chain; vertex colour R = cloth freedom
  (0 = pinned constraint, 1 = hem), read by CapeClothRig.pinFromVertexColor in Unity;
* writes <out>/SK_DSM_Full_Rig.fbx (armature + Body + Cape, same names as before), cape_refit.json, control renders.
"""
import json
import math
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
body_fbx, cape_src, out = argv[0], argv[1], Path(argv[2])
opt = {argv[i][2:]: argv[i + 1] for i in range(3, len(argv) - 1, 2) if argv[i].startswith('--')}
F = lambda k, d: float(opt.get(k, d))
TOP, BOTTOM = F('top', 1.57), F('bottom', 0.05)          # back-centre top of the collar, lowest hem point (Blender m)
TRIS = int(F('tris', 14000))
COLLAR_U = F('collar_u', 0.82)                           # raw normalised height above which the cloak keeps its wrap
SWEEP = F('sweep', 0.18)                                 # height (u) over which the front panels sweep back
THETA_PANEL, THETA_HEM = F('theta_panel', 112), F('theta_hem', 96)   # half-angle of the open front below the collar (deg)
THETA_KEEP = F('theta_keep', 55)                         # back sector kept 1:1 (embroidery width)
CLEAR_TOP, CLEAR_LOW = F('clear_top', 0.022), F('clear_low', 0.04)
GRAV = F('grav', 0.08)                                   # how fast hanging cloth may come back in (m per m down)
FLARE = F('flare', 0.07)                                 # extra radius per metre below the hips (royal volume)
FOLD = F('fold', 0.85)                                   # residual (fold depth) scale
AXIS_Y = F('axis_y', 0.01)
out.mkdir(parents=True, exist_ok=True)
log = {}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=body_fbx)
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
body = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
body.name = 'DSM_Body'
P = 'mixamorig:'
bpos = lambda n: arm.matrix_world @ arm.data.bones[P + n].head_local

# ---------------------------------------------------------------- torso-only collision envelope
dg = bpy.context.evaluated_depsgraph_get()
bm = bmesh.new(); bm.from_object(body, dg); bm.transform(body.matrix_world)
gname = {g.index: g.name.replace(P, '') for g in body.vertex_groups}
TORSO = {'Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head', 'HeadTop_End'}
keep = []
for v in body.data.vertices:
    gs = sorted(((g.weight, gname.get(g.group, '')) for g in v.groups), reverse=True)
    dom = gs[0][1] if gs else ''
    p = body.matrix_world @ v.co
    ok = dom in TORSO or (dom.endswith('Shoulder') and abs(p.x) < 0.2) or (dom.endswith('UpLeg') and p.z > 0.78)
    keep.append(ok)
tb = bm.copy()
tb.verts.ensure_lookup_table()
bmesh.ops.delete(tb, geom=[v for v in tb.verts if not keep[v.index]], context='VERTS')
torso = BVHTree.FromBMesh(tb)
full = BVHTree.FromBMesh(bm)
log['torso_verts'] = len(tb.verts)

def ray_r(bvh, th, z):
    d = Vector((math.sin(th), math.cos(th), 0))
    o = Vector((0, AXIS_Y, z)) + d * 1.5
    h = bvh.ray_cast(o, -d, 1.5)
    return 0.0 if h[0] is None else max(0.0, 1.5 - (h[0] - o).length)

NT, DZ = 90, 0.01
ZS = [BOTTOM + i * DZ for i in range(int((TOP + 0.05 - BOTTOM) / DZ) + 1)]
thetas = [-math.pi + (i + 0.5) * 2 * math.pi / NT for i in range(NT)]
rb = [[ray_r(torso, th, z) for th in thetas] for z in ZS]
# hanging cloth: from the top down the envelope may only come in slowly (cloth bridges hollows below the shoulder blades)
E = [row[:] for row in rb]
for zi in range(len(ZS) - 2, -1, -1):
    for ti in range(NT):
        E[zi][ti] = max(E[zi][ti], E[zi + 1][ti] - GRAV * DZ)
for _ in range(3):                                       # bridge small concavities around the torso
    E = [[max(row[ti], (row[ti - 1] + row[ti] + row[(ti + 1) % NT]) / 3) for ti in range(NT)] for row in E]
zh = bpos('Hips').z
for zi, z in enumerate(ZS):                              # below the waist the cloak falls as one sheet (no leg lobes)
    if z < zh + 0.15:
        row = E[zi]
        for _ in range(int(F('convex', 14))):
            row = [max(row[ti], sum(row[(ti + k) % NT] for k in range(-3, 4)) / 7) for ti in range(NT)]
        E[zi] = row
for zi, z in enumerate(ZS):
    if z < zh:
        E[zi] = [r + FLARE * (zh - z) for r in E[zi]]

def env(th, z):
    zi = min(len(ZS) - 2, max(0, int((z - BOTTOM) / DZ))); fz = min(1, max(0, (z - ZS[zi]) / DZ))
    t = (th + math.pi) / (2 * math.pi) * NT - 0.5; ti = math.floor(t); ft = t - ti
    g = lambda a, b: E[a][b % NT]
    return ((g(zi, ti) * (1 - ft) + g(zi, ti + 1) * ft) * (1 - fz) + (g(zi + 1, ti) * (1 - ft) + g(zi + 1, ti + 1) * ft) * fz)

# ---------------------------------------------------------------- cape
before = set(bpy.context.scene.objects)
(bpy.ops.import_scene.fbx if cape_src.lower().endswith('.fbx') else bpy.ops.import_scene.gltf)(filepath=cape_src)
cape = next(o for o in bpy.context.scene.objects if o not in before and o.type == 'MESH')
mw = cape.matrix_world.copy(); cape.parent = None; cape.matrix_world = mw
for o in list(bpy.context.scene.objects):
    if o not in before and o is not cape and o.type != 'MESH':
        bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = cape; cape.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
cape.name = 'DSM_Cape'
n0 = sum(len(p.vertices) - 2 for p in cape.data.polygons)
if n0 > TRIS:
    dm = cape.modifiers.new('dec', 'DECIMATE'); dm.decimate_type = 'COLLAPSE'; dm.ratio = TRIS / n0; dm.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=dm.name)
me = cape.data
V = [v.co.copy() for v in me.vertices]
lo = Vector([min(v[i] for v in V) for i in range(3)]); hi = Vector([max(v[i] for v in V) for i in range(3)])
H = hi.z - lo.z
NU = 120
ub = lambda u: min(NU - 1, max(0, int(u * NU)))
# raw axis per height: centre of x extent, y midway between back-most and front-most
cyb = [[] for _ in range(NU)]
for v in V:
    cyb[ub((v.z - lo.z) / H)].append(v)
cy = []
for b in cyb:
    cy.append(None if not b else (max(v.y for v in b) + min(v.y for v in b)) / 2)
last = next(c for c in cy if c is not None)
for i in range(NU):
    cy[i] = last = cy[i] if cy[i] is not None else last
cy = [sum(cy[max(0, i - 4):i + 5]) / len(cy[max(0, i - 4):i + 5]) for i in range(NU)]
cx = (lo.x + hi.x) / 2

def polar(v):
    u = (v.z - lo.z) / H
    dx, dy = v.x - cx, v.y - cy[ub(u)]
    return u, math.atan2(dx, dy), math.hypot(dx, dy)
PV = [polar(v) for v in V]
# inner surface r_in(theta, u): binned minimum, filled and blurred (folds stay in the residual)
NTB = 72
INF = 9.0
rin = [[INF] * NTB for _ in range(NU)]
tmax = [0.0] * NU
tb_ = lambda th: min(NTB - 1, int((th + math.pi) / (2 * math.pi) * NTB))
for u, th, r in PV:
    rin[ub(u)][tb_(th)] = min(rin[ub(u)][tb_(th)], r)
    tmax[ub(u)] = max(tmax[ub(u)], abs(th))
for i in range(NU):                                      # fill empty bins along theta, then along u
    row = rin[i]
    if all(x >= INF for x in row):
        continue
    for j in range(NTB):
        if row[j] >= INF:
            k = min((abs(j - jj), jj) for jj in range(NTB) if row[jj] < INF)[1]; row[j] = row[k]
for i in range(NU):
    if rin[i][0] >= INF:
        k = min((abs(i - ii), ii) for ii in range(NU) if rin[ii][0] < INF)[1]; rin[i] = rin[k][:]
for _ in range(2):
    rin = [[sum(rin[ii][jj % NTB] for ii in range(max(0, i - 3), min(NU, i + 4)) for jj in range(j - 2, j + 3)) /
            (5 * (min(NU, i + 4) - max(0, i - 3))) for j in range(NTB)] for i in range(NU)]
tmax = [max(tmax[max(0, i - 3):i + 4]) for i in range(NU)]

def theta_target(u):
    raw = tmax[ub(u)]
    if u >= COLLAR_U:
        return raw
    low = THETA_HEM + (THETA_PANEL - THETA_HEM) * (u / COLLAR_U)
    low = math.radians(low)
    w = max(0.0, min(1.0, (u - (COLLAR_U - SWEEP)) / SWEEP))
    w = w * w * (3 - 2 * w)
    return min(raw, low * (1 - w) + raw * w)

keep_r = math.radians(THETA_KEEP)
s = (TOP - BOTTOM) / H
newco, U, TH = [], [], []
for v, (u, th, r) in zip(V, PV):
    tr, tt = tmax[ub(u)], theta_target(u)
    a = abs(th)
    if a > keep_r and tr > keep_r + 1e-3:
        a = keep_r + (a - keep_r) * (tt - keep_r) / (tr - keep_r)
    th2 = math.copysign(a, th)
    z2 = (v.z - lo.z) * s + BOTTOM
    resid = max(-0.01, r - rin[ub(u)][tb_(th)])
    clear = CLEAR_LOW + (CLEAR_TOP - CLEAR_LOW) * max(0.0, min(1.0, (u - 0.7) / 0.25))
    r2 = env(th2, z2) + clear + resid * FOLD
    newco.append(Vector((r2 * math.sin(th2), AXIS_Y + r2 * math.cos(th2), z2)))
    U.append(u); TH.append(th2)
# smooth the displacement field over the mesh edges (removes binning seams; keeps the fold residual)
nb = [[] for _ in V]
for e in me.edges:
    a, b = e.vertices; nb[a].append(b); nb[b].append(a)
D = [n - o for n, o in zip(newco, V)]
for _ in range(int(F('smooth', 6))):
    D = [(D[i] * 2 + sum((D[j] for j in nb[i]), Vector())) / (2 + len(nb[i])) if nb[i] else D[i] for i in range(len(D))]
for i, v in enumerate(me.vertices):
    v.co = V[i] + D[i]
me.update()
# final push-out against the torso (not the pauldrons: the cloak goes under them)
pushed = 0
for v in me.vertices:
    loc, nrm, idx, dist = torso.find_nearest(v.co, 0.08)
    if loc is None:
        continue
    d = v.co - loc
    if d.dot(nrm) < 0 or dist < 0.012:
        v.co = loc + nrm * 0.015; pushed += 1
me.update()
log.update(src_tris=n0, tris=sum(len(p.vertices) - 2 for p in me.polygons), verts=len(me.vertices), scale=s, pushed=pushed,
           raw_bbox=[list(map(lambda x: round(x, 3), lo)), list(map(lambda x: round(x, 3), hi))],
           theta_raw_deg=[round(math.degrees(tmax[i]), 1) for i in range(0, NU, 10)])

# ---------------------------------------------------------------- skinning + cloth freedom (vertex colour R)
for g in list(cape.vertex_groups):
    cape.vertex_groups.remove(g)
G = {n: cape.vertex_groups.new(name=P + n) for n in ('Neck', 'Spine2', 'Spine1', 'Spine', 'Hips', 'LeftShoulder', 'RightShoulder')}
zs2, zs1, zs0 = bpos('Spine2').z, bpos('Spine1').z, bpos('Spine').z
# attachment line: top of the cape per theta bin
NA = 48
topz = [-9.0] * NA
ab = lambda th: min(NA - 1, int((th + math.pi) / (2 * math.pi) * NA))
for v, th in zip(me.vertices, TH):
    topz[ab(th)] = max(topz[ab(th)], v.co.z)
for i in range(NA):
    if topz[i] < -1:
        topz[i] = max(topz[(i - 1) % NA], topz[(i + 1) % NA])
PIN_BACK, PIN_FRONT, PIN_SIDE_Z = F('pin_back', 0.13), F('pin_front', 0.07), F('pin_side_z', 1.30)
col = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
free_hist = [0] * 5
for v, th in zip(me.vertices, TH):
    z, a = v.co.z, abs(th)
    band = PIN_BACK + (PIN_FRONT - PIN_BACK) * max(0.0, min(1.0, (a - math.radians(60)) / math.radians(80)))
    zpin = topz[ab(th)] - band
    if math.radians(65) < a < math.radians(125):         # under the pauldrons: keep the cloth tucked in
        zpin = min(zpin, PIN_SIDE_Z)
    f = 0.0 if z >= zpin else min(1.0, (zpin - z) / max(0.05, zpin - BOTTOM))
    col.data[v.index].color = (f, 0.0, 0.0, 1.0)
    free_hist[min(4, int(f * 5))] += 1
    w = {}
    if z >= zpin - 0.02:                                  # pinned collar/attachment band
        side = max(0.0, min(1.0, (a - math.radians(50)) / math.radians(50)))
        front = max(0.0, min(1.0, (a - math.radians(115)) / math.radians(30)))
        neck = max(0.0, 1 - a / math.radians(60)) * max(0.0, min(1.0, (z - 1.48) / 0.08))
        sh = 0.4 * side * (1 - front)
        w = {'Spine2': max(0.0, 1 - sh - 0.35 * neck), 'Neck': 0.35 * neck}
        if sh > 0:
            w['LeftShoulder' if v.co.x > 0 else 'RightShoulder'] = sh
    else:
        keys = [(zpin, 'Spine2'), (zs1, 'Spine1'), (zs0, 'Spine'), (zh, 'Hips')]
        if z >= keys[1][0]:
            t = (keys[0][0] - z) / max(1e-4, keys[0][0] - keys[1][0]); w = {'Spine2': 1 - t, 'Spine1': t}
        elif z >= keys[2][0]:
            t = (keys[1][0] - z) / max(1e-4, keys[1][0] - keys[2][0]); w = {'Spine1': 1 - t, 'Spine': t}
        elif z >= keys[3][0]:
            t = (keys[2][0] - z) / max(1e-4, keys[2][0] - keys[3][0]); w = {'Spine': 1 - t, 'Hips': t}
        else:
            w = {'Hips': 1.0}
    for n, ww in w.items():
        if ww > 1e-4:
            G[n].add([v.index], ww, 'REPLACE')
log['freedom_hist'] = free_hist
cape.parent = arm
cape.matrix_parent_inverse = arm.matrix_world.inverted()
mod = cape.modifiers.new('Armature', 'ARMATURE'); mod.object = arm

# ---------------------------------------------------------------- metrics: gap to the back, penetration with full body
gaps, inside = [], 0
for v in me.vertices:
    loc, nrm, idx, dist = full.find_nearest(v.co, 1.0)
    if loc is not None and (v.co - loc).dot(nrm) < 0:
        inside += 1
for z in (1.45, 1.35, 1.2, 1.0):
    rbz = ray_r(torso, 0.0, z)
    cz = [v.co for v, th in zip(me.vertices, TH) if abs(v.co.z - z) < 0.01 and abs(th) < 0.15]
    if cz:
        gaps.append((z, round(min(c.y for c in cz) - (AXIS_Y + rbz), 3)))
cv = [v.co for v in me.vertices]
log.update(back_gap=gaps, inside_full_body=inside, bbox=[[round(min(c[i] for c in cv), 3) for i in range(3)], [round(max(c[i] for c in cv), 3) for i in range(3)]],
           opts={k: opt[k] for k in opt})
(out / 'cape_refit.json').write_text(json.dumps(log, indent=1))
print('REFIT', json.dumps(log))

# ---------------------------------------------------------------- control renders
if opt.get('render', '1') == '1':
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
    sc.display.shading.show_cavity = True
    sc.render.resolution_x, sc.render.resolution_y = 640, 900
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'
    views = {'front': (0, -4, 0, 0.95, 2.1), 'side': (4, 0, 90, 0.95, 2.1), 'back': (0, 4, 180, 0.95, 2.1), 'q3back': (3, 3, 135, 0.95, 2.1),
             'q3front': (2.8, -2.8, 45, 0.95, 2.1), 'cu_back': (0, 4, 180, 1.42, 0.8), 'cu_side': (4, 0, 90, 1.42, 0.8),
             'cu_front': (0, -4, 0, 1.42, 0.8), 'cu_q3': (2.8, 2.8, 135, 1.42, 0.8)}
    for name, (x, y, rz, cz, osc) in views.items():
        cam.data.ortho_scale = osc
        cam.location = (x, y, cz); cam.rotation_euler = (math.radians(90), 0, math.radians(rz))
        sc.render.filepath = str(out / f'refit_{name}.png'); bpy.ops.render.render(write_still=True)

if opt.get('export', '1') == '1':
    bpy.ops.object.select_all(action='DESELECT')
    for o in (arm, body, cape):
        o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=str(out / 'SK_DSM_Full_Rig.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP', apply_unit_scale=True, global_scale=1.0,
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_armature_deform_only=False,
                             colors_type='LINEAR')
    print('EXPORTED', out / 'SK_DSM_Full_Rig.fbx')

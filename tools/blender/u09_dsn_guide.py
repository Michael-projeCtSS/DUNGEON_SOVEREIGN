"""U09 · Death Sovereign NEW (DSN) · pose guide for the clean body references (Character Factory V2, step CLEAN BODY REFERENCE).

The local FLUX.1 Schnell has no ControlNet, so the pose and the six camera angles are fixed by an image-to-image guide: the
U03F HumanMale body (A-pose bind mesh) rendered as a grey clay mannequin from six views and composed into ONE sheet
(3 x 2: front, three-quarter front, left side / back, three-quarter back, right side). One FLUX generation of the whole
sheet then draws one armoured figure six times; views generated separately would not describe one model (owner, 09.12.2026).

Optional rough armour volumes (--blocks 1): pauldron ellipsoids and a taller helm volume, so every view carries the same
monumental silhouette. No cape, weapon, cloth, chain or base is modelled.

blender -b --factory-startup --python tools/blender/u09_dsn_guide.py -- <SK_HumanMale.fbx> <abs out dir> [--blocks 1] [--cell 597x768] [--front -y|+y] [--color 1] [--armor 1] [--inflate 0.03] [--tone light|dark] [--arms <deg>]
writes <out>/view_<name>.png and <out>/guide_sheet.png
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = argv[0], Path(argv[1])
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1, 2) if argv[i].startswith('--')}
BLOCKS = opt.get('blocks', '1') in ('1', '2')
CW, CH = (int(v) for v in opt.get('cell', '597x768').split('x'))
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
ARMS = float(opt.get('arms', '0'))
if ARMS:
    # wider A-pose (09.12.2026): with the bind arms (~16 deg from vertical) the generated armour fills the armpit and TRELLIS fuses
    # the inner arm with the chest (candidate C: arms separated on only 39 % of the rows). Frame 1 pose is frozen (action unlinked)
    # and both upper arms are abducted by ARMS degrees about the world forward axis.
    from mathutils import Matrix
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()
    if rig.animation_data:
        rig.animation_data.action = None
    A = rig.matrix_world.copy()
    for name, s in (('LeftArm', -1), ('RightArm', 1)):
        pb = rig.pose.bones[name]
        Mw = A @ pb.matrix
        hw = Mw.translation.copy()
        Mw = Matrix.Translation(hw) @ Matrix.Rotation(math.radians(s * ARMS), 4, 'Y') @ Matrix.Translation(-hw) @ Mw
        pb.matrix = A.inverted() @ Mw
        bpy.context.view_layer.update()
    print('DSN guide arms abducted by', ARMS, 'deg; LeftHand at', tuple(round(c, 3) for c in (A @ rig.pose.bones['LeftHand'].head)))
body = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
for o in list(bpy.data.objects):
    if o is not body and o.type == 'MESH':
        bpy.data.objects.remove(o)
dg = bpy.context.evaluated_depsgraph_get()
ev = body.evaluated_get(dg)
W = [ev.matrix_world @ v.co for v in ev.data.vertices]
xs, ys, zs = [p.x for p in W], [p.y for p in W], [p.z for p in W]
zmin, zmax = min(zs), max(zs)
cy = (min(ys) + max(ys)) / 2
H = zmax - zmin
# FBX characters import facing -Y (Unity +Z forward); the head-bump heuristic was wrong on this body (ears), so it is a flag
FY = -1 if opt.get('front', '-y') == '-y' else 1
print('DSN guide body', body.name, 'H', round(H, 3), 'front', 'Y-' if FY < 0 else 'Y+')

COLOR = opt.get('color', '0') == '1'   # dark steel body + silver pauldrons/helm, so img2img keeps the palette at a lower denoise
mat = bpy.data.materials.new('clay')
mat.diffuse_color = (0.55, 0.55, 0.55, 1)
body.data.materials.clear()
body.data.materials.append(mat)
body.color = (0.10, 0.11, 0.14, 1) if COLOR else (0.55, 0.55, 0.55, 1)


def ellipsoid(name, c, r):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, location=c)
    o = bpy.context.object
    o.name = name
    o.scale = r
    o.data.materials.append(mat)
    o.color = (0.50, 0.52, 0.56, 1) if COLOR else (0.55, 0.55, 0.55, 1)
    bpy.ops.object.shade_smooth()
    return o


if BLOCKS and opt.get('armor', '0') != '1' and opt.get('blocks') != '2':
    # shoulders: the outermost torso vertices in the deltoid band (not the arms hanging lower)
    band = [p for p in W if zmin + 0.79 * H < p.z < zmin + 0.83 * H]
    sx = max(abs(p.x) for p in band)
    for s in (-1, 1):
        ellipsoid('pauldron', Vector((s * (sx - 0.075), cy, zmin + 0.815 * H)), (0.135, 0.13, 0.085))
    hx = [p for p in W if p.z > zmax - 0.12 * H]
    hc = Vector((0, sum(p.y for p in hx) / len(hx), zmax - 0.065 * H))
    ellipsoid('helm', hc, (0.105, 0.118, 0.13))
    bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=0.025, depth=0.16, location=hc + Vector((0, 0, 0.19)))
    bpy.context.object.data.materials.append(mat)
    bpy.context.object.color = (0.50, 0.52, 0.56, 1) if COLOR else (0.55, 0.55, 0.55, 1)

INFLATE = float(opt.get('inflate', '0'))
if INFLATE > 0:
    # heroic bulk without blobs: torso and limbs pushed out along the normals, hands, feet and head untouched
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.normal_update()
    for v in bm.verts:
        p = body.matrix_world @ v.co
        if (abs(p.x) > 0.30 and p.z < zmin + 0.60 * H) or p.z < zmin + 0.06 * H or p.z > zmax - 0.15 * H:
            continue
        v.co += v.normal * INFLATE
    bm.to_mesh(body.data)
    bm.free()
ARMOR = opt.get('armor', '0') == '1'
SILVER, DARK, STEEL = (0.50, 0.52, 0.57, 1), (0.10, 0.11, 0.14, 1), (0.17, 0.18, 0.22, 1)


def tint(o, c):
    o.color = c if COLOR else (0.55, 0.55, 0.55, 1)
    return o


def cone(c, r1, r2, depth, direction, col):
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=r1, radius2=r2, depth=depth, location=c)
    o = bpy.context.object
    o.rotation_euler = Vector(direction).to_track_quat('Z', 'Y').to_euler()
    o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return tint(o, col)


if ARMOR:
    # armoured blockout: heroic bulk so the image model draws monumental plate instead of a bodysuit (pose and views unchanged)
    import bmesh
    me = body.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.normal_update()
    for v in bm.verts:
        p = body.matrix_world @ v.co
        hand = abs(p.x) > 0.30 and p.z < zmin + 0.58 * H
        headz = p.z > zmax - 0.14 * H
        t = 0.012 if hand else 0.0 if headz else 0.045
        v.co += v.normal * t
    bm.to_mesh(me)
    bm.free()
    zsh = zmin + 0.815 * H
    band = [p for p in W if zmin + 0.79 * H < p.z < zmin + 0.83 * H]
    sx = max(abs(p.x) for p in band)
    zk, za = zmin + 0.285 * H, zmin + 0.06 * H
    for s in (-1, 1):
        # layered pauldron: dome + two lower lames + three spikes
        S = Vector((s * (sx - 0.06), cy, zsh))
        tint(ellipsoid('pauldron', S, (0.175, 0.16, 0.115)), SILVER)
        tint(ellipsoid('lame1', S + Vector((s * 0.03, 0, -0.07)), (0.17, 0.155, 0.06)), SILVER)
        tint(ellipsoid('lame2', S + Vector((s * 0.05, 0, -0.12)), (0.15, 0.14, 0.05)), STEEL)
        for k, off in enumerate((-0.07, 0.0, 0.07)):
            cone(S + Vector((s * 0.06, off, 0.10)), 0.022, 0.0, 0.10, (s * 0.6, off * 4, 1), STEEL)
        knee = [p for p in W if abs(p.z - zk) < 0.02 and 0 < s * p.x < 0.3]
        kx = sum(p.x for p in knee) / len(knee)
        tint(ellipsoid('knee', Vector((kx, cy - 0.075, zk + 0.01)), (0.075, 0.06, 0.08)), SILVER)
        # forearm: fingertip = lowest arm point, wrist 0.19 m up the arm line
        arm = [p for p in W if s * p.x > 0.30 and p.z < zmin + 0.62 * H]
        tip = min(arm, key=lambda p: p.z)
        u = (tip - S).normalized()
        wr = tip - u * 0.20
        cone(wr - u * 0.07, 0.085, 0.06, 0.15, -u, SILVER)       # flared gauntlet cuff
        cone(wr - u * 0.22, 0.07, 0.075, 0.16, -u, STEEL)        # vambrace
        ank = [p for p in W if abs(p.z - za) < 0.02 and 0 < s * p.x < 0.3]
        ax = sum(p.x for p in ank) / len(ank)
        cone(Vector((ax, cy - 0.01, za + 0.07)), 0.085, 0.07, 0.14, (0, 0, 1), STEEL)  # greave top of the sabaton
    tint(ellipsoid('breast', Vector((0, cy - 0.05, zmin + 0.705 * H)), (0.215, 0.15, 0.17)), STEEL)
    tint(ellipsoid('back', Vector((0, cy + 0.05, zmin + 0.71 * H)), (0.215, 0.14, 0.175)), STEEL)
    tint(ellipsoid('belt', Vector((0, cy, zmin + 0.555 * H)), (0.205, 0.165, 0.045)), SILVER)
    hx = [p for p in W if p.z > zmax - 0.12 * H]
    hc = Vector((0, sum(p.y for p in hx) / len(hx), zmax - 0.065 * H))
    tint(ellipsoid('helm', hc, (0.112, 0.125, 0.14)), SILVER)
    cone(hc + Vector((0, 0, 0.22)), 0.03, 0.0, 0.2, (0, 0, 1), SILVER)
    for dx, dy in ((-0.06, -0.03), (0.06, -0.03), (-0.05, 0.05), (0.05, 0.05)):
        cone(hc + Vector((dx, dy, 0.17)), 0.02, 0.0, 0.15, (dx * 6, dy * 3, 1), SILVER)

if opt.get('blocks') == '2':
    # identity carriers of the DS3 concept, large and silver: domed pauldrons with spikes, crown-helm with a spear spike and
    # four horn spikes; the body stays the (inflated) mannequin, so pose and views are unchanged
    SIL = (0.58, 0.60, 0.65, 1) if opt.get('tone', 'light') == 'light' else (0.36, 0.38, 0.42, 1)
    band = [p for p in W if zmin + 0.79 * H < p.z < zmin + 0.83 * H]
    sx = max(abs(p.x) for p in band)
    for s in (-1, 1):
        S = Vector((s * (sx - 0.06), cy, zmin + 0.80 * H))
        tint(ellipsoid('pauldron', S, (0.185, 0.17, 0.15)), SIL)
        for off, up in ((-0.09, 0.6), (0.0, 0.9), (0.09, 0.6)):
            cone(S + Vector((s * 0.10, off, 0.10)), 0.038, 0.0, 0.19, (s * 1.0, off * 3, up), STEEL)
    hx = [p for p in W if p.z > zmax - 0.12 * H]
    hc = Vector((0, sum(p.y for p in hx) / len(hx), zmax - 0.065 * H))
    tint(ellipsoid('helm', hc, (0.11, 0.122, 0.135)), SIL)
    cone(hc + Vector((0, -0.01, 0.25)), 0.032, 0.0, 0.26, (0, 0, 1), SIL)
    for dx, dy in ((-0.065, -0.04), (0.065, -0.04), (-0.07, 0.03), (0.07, 0.03)):
        cone(hc + Vector((dx * 1.1, dy, 0.17)), 0.022, 0.0, 0.17, (dx * 5, dy * 2, 1), SIL)

sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'OBJECT'
sc.display.shading.single_color = (0.55, 0.55, 0.55)
sc.display.shading.show_cavity = True
sc.display.shading.cavity_type = 'BOTH'
sc.world = bpy.data.worlds.new('w')
sc.display.shading.background_type = 'VIEWPORT'
sc.display.shading.background_color = (0.42, 0.42, 0.42)
sc.render.resolution_x, sc.render.resolution_y = CW, CH
sc.render.film_transparent = False
sc.view_settings.view_transform = 'Standard'

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
cam.data.ortho_scale = H * 1.16
target = Vector((0, cy, zmin + H * 0.5))
# azimuth measured from the front direction; positive turns the camera towards the figure's left side
# az -90 puts the camera on +X, the figure's LEFT side (verified on the toes, 09.12.2026); names = the side of the figure seen
VIEWS = [('front', 0), ('q_front', 40), ('left', -90), ('back', 180), ('q_back', 140), ('right', 90)]
for name, az in VIEWS:
    a = math.radians(az)
    d = Vector((math.sin(a) * FY, math.cos(a) * FY, 0))  # a=0: camera on the face side
    cam.location = target + d * 8
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = str(out / f'view_{name}.png')
    bpy.ops.render.render(write_still=True)

try:
    from PIL import Image
    sheet = Image.new('RGB', (CW * 3, CH * 2), (107, 107, 107))
    for i, (name, _) in enumerate(VIEWS):
        sheet.paste(Image.open(out / f'view_{name}.png').convert('RGB'), ((i % 3) * CW, (i // 3) * CH))
    sheet.save(out / 'guide_sheet.png')
    print('DSN guide sheet', out / 'guide_sheet.png')
except ImportError:
    print('DSN guide: PIL not available inside Blender, compose the sheet outside')

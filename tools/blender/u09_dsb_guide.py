"""U09 · Death Sovereign BASE (DSB) · 3D-guided reference views (GD hard reset 10.12.2026, step NEW REFERENCES).

DSN v1 came out lean and flat because its FLUX guide was a thin clay mannequin and TRELLIS got a small crop of a six-view sheet.
The GD target is DS V4's artistic level, so the guide is now the DS V4 body itself (the approved DS3 identity at full bulk): cape
object deleted, upper arms abducted into a wide A-pose, thighs abducted so the legs and feet are clearly apart, rendered with its
own textures from six orthographic cameras. The six views are renders of ONE 3D model, so they are geometrically consistent; FLUX
img2img then redraws the surface (designed back plate, separate armoured legs, no cloth) at a moderate denoise.

Optional --gap 1: between the legs below the crotch, everything that is not a leg (the hanging tabard of V4) is deleted, so the
image model sees empty space there.

blender -b --factory-startup --python tools/blender/u09_dsb_guide.py -- <SK_DeathSovereign_v4_Rig.fbx> <abs out dir>
        [--arms 22] [--legs 6] [--cell 592x768] [--front 1024x1536] [--gap 1] [--tex <texture dir>]
writes <out>/view_<name>.png, <out>/guide_sheet.png (3 x 2) and <out>/front_hi.png
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = argv[0], Path(argv[1])
opt = {argv[i][2:]: argv[i + 1] for i in range(2, len(argv) - 1, 2) if argv[i].startswith('--')}
ARMS, LEGS = float(opt.get('arms', '22')), float(opt.get('legs', '6'))
CW, CH = (int(v) for v in opt.get('cell', '592x768').split('x'))
FW, FH = (int(v) for v in opt.get('front', '1024x1536').split('x'))
out.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
for o in list(bpy.data.objects):
    if o.type == 'MESH' and 'cape' in o.name.lower():
        bpy.data.objects.remove(o)
# the rig FBX points at a .fbm folder that is not kept; relink the body textures by file name (--tex <dir>)
TEX = Path(opt.get('tex', str(Path(src).resolve().parents[2] / 'u08/ds_split/SK_DeathSovereign_NoSword.fbm')))
for im in bpy.data.images:
    f = TEX / Path(im.filepath.replace(chr(92), '/')).name
    if f.exists():
        im.filepath = str(f)
        im.reload()
        print('DSB guide texture', im.name, '->', f.name)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
if rig.animation_data:
    rig.animation_data.action = None
A = rig.matrix_world.copy()


def bone(*names):
    for n in names:
        if n in rig.pose.bones:
            return rig.pose.bones[n]
    raise KeyError(names)


def abduct(pb, deg):
    """rotate a pose bone about the world forward axis (Y) around its head; left side negative = outward"""
    Mw = A @ pb.matrix
    h = Mw.translation.copy()
    pb.matrix = A.inverted() @ (Matrix.Translation(h) @ Matrix.Rotation(math.radians(deg), 4, 'Y') @ Matrix.Translation(-h) @ Mw)
    bpy.context.view_layer.update()


for side, s in (('Left', -1), ('Right', 1)):
    abduct(bone(side + 'Arm'), s * ARMS)
    abduct(bone(side + 'UpLeg', side + 'Thigh'), s * LEGS)
    # keep the feet flat after the thigh abduction: counter-rotate the foot
    abduct(bone(side + 'Foot'), -s * LEGS)

dg = bpy.context.evaluated_depsgraph_get()
me = bpy.data.meshes.new_from_object(body.evaluated_get(dg), depsgraph=dg)
me.transform(body.matrix_world)
posed = bpy.data.objects.new('DSB_guide', me)
bpy.context.scene.collection.objects.link(posed)
for o in list(bpy.data.objects):
    if o is not posed and o.type in ('MESH', 'ARMATURE'):
        bpy.data.objects.remove(o)

P = [v.co for v in me.vertices]
zmin, zmax = min(p.z for p in P), max(p.z for p in P)
H = zmax - zmin
cy = (min(p.y for p in P) + max(p.y for p in P)) / 2
# centre on the body midline (median x of the helm), not on the FBX pivot: V4 sits ~0.12 m off x = 0
import statistics
mx = statistics.median(p.x for p in P if p.z > zmin + 0.86 * H)
for v in me.vertices:
    v.co.z -= zmin
    v.co.x -= mx
print('DSB guide midline shift', round(-mx, 3), 'm')
zmax, zmin = H, 0.0

if opt.get('gap', '0') == '1':
    # the V4 tabard hangs in a central band between the spread legs: faces with |x| < GAPW below 0.40 H go (the inner thigh edge
    # near the crotch may be clipped a little; the image model redraws it)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    GAPW, crotch = float(opt.get('gapw', '0.11')), 0.40 * H
    dead = [f for f in bm.faces if f.calc_center_median().z < crotch and abs(f.calc_center_median().x) < GAPW]
    print('DSB guide gap: removing', len(dead), 'faces with |x| <', GAPW, 'm below', round(crotch, 2), 'm')
    bmesh.ops.delete(bm, geom=dead, context='FACES')
    bm.to_mesh(me)
    bm.free()

ISL = int(opt.get('islands', '0'))
HAND = opt.get('handclean', '0') == '1'
if ISL or HAND:
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    # components over POSITIONS (the glTF-derived mesh is split on UV seams): union-find on welded keys
    key = {v.index: (round(v.co.x, 5), round(v.co.y, 5), round(v.co.z, 5)) for v in bm.verts}
    parent = {}

    def find(k):
        while parent.setdefault(k, k) != k:
            parent[k] = parent[parent[k]]
            k = parent[k]
        return k
    for e in bm.edges:
        a_, b_ = find(key[e.verts[0].index]), find(key[e.verts[1].index])
        if a_ != b_:
            parent[a_] = b_
    from collections import Counter
    size = Counter(find(k) for k in set(key.values()))
    dead = [v for v in bm.verts if size[find(key[v.index])] < ISL] if ISL else []
    kept = sum(1 for n in size.values() if n >= ISL) if ISL else len(size)
    # the cut sword cord of V4 hangs from both fists: warm (gold) or saturated blue texels below the wrists are removed
    print('DSB guide islands: removing', len(dead), 'verts in small islands, kept', kept, 'components')
    bmesh.ops.delete(bm, geom=dead, context='VERTS')
    if HAND:
        uv = bm.loops.layers.uv.active
        img = next((i for i in bpy.data.images if i.size[0] > 0 and 'Image_0' in i.name), None)
        if uv and img:
            import numpy as np
            W_, H_ = img.size
            px = np.array(img.pixels[:], dtype=np.float32).reshape(H_, W_, 4)
            bad = []
            for f in bm.faces:
                c = f.calc_center_median()
                if not (0.25 * H < c.z < 0.50 * H and abs(c.x) > 0.45):
                    continue
                u, v = sum((l[uv].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
                r, g, b, _ = px[min(H_ - 1, max(0, int(v * H_))), min(W_ - 1, max(0, int(u * W_)))]
                warm = r > 0.25 and r > b * 1.4 and g > b
                blue = b > 0.35 and b > r * 1.8
                if warm or blue:
                    bad.append(f)
            print('DSB guide hands: removing', len(bad), 'cord faces')
            bmesh.ops.delete(bm, geom=bad, context='FACES')
    bm.to_mesh(me)
    bm.free()

sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sh = sc.display.shading
sh.light = 'STUDIO'
sh.color_type = 'TEXTURE'
sh.show_cavity = True
sh.cavity_type = 'BOTH'
sh.show_specular_highlight = True
sh.background_type = 'VIEWPORT'
sh.background_color = (0.42, 0.42, 0.42)
sc.render.film_transparent = False
sc.view_settings.view_transform = 'Standard'

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
target = Vector((0, cy, H * 0.5))
FY = -1   # FBX characters face -Y
VIEWS = [('front', 0), ('q_front', 40), ('left', -90), ('back', 180), ('q_back', 140), ('right', 90)]


def shoot(az, path, w, h, scale):
    sc.render.resolution_x, sc.render.resolution_y = w, h
    cam.data.ortho_scale = scale
    a = math.radians(az)
    d = Vector((math.sin(a) * FY, math.cos(a) * FY, 0))
    cam.location = target + d * 8
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


for name, az in VIEWS:
    shoot(az, out / f'view_{name}.png', CW, CH, H * 1.16)
shoot(0, out / 'front_hi.png', FW, FH, H * 1.12)
print('DSB guide H', round(H, 3), 'arms', ARMS, 'legs', LEGS, '->', out)

try:
    from PIL import Image
    sheet = Image.new('RGB', (CW * 3, CH * 2), (107, 107, 107))
    for i, (name, _) in enumerate(VIEWS):
        sheet.paste(Image.open(out / f'view_{name}.png').convert('RGB'), ((i % 3) * CW, (i // 3) * CH))
    sheet.save(out / 'guide_sheet.png')
except ImportError:
    print('DSB guide: PIL not available inside Blender, compose the sheet outside')

"""U09 · Death Sovereign rig: fit the U03F Humanoid skeleton (UndeadMale bone names, so the race clips retarget) to the 3 m DS mesh.

Why not u08_autoskin: DS is a bulky armoured giant (pauldrons, gauntlets near the hips, full cape, tabard); weights copied from the
thin race body by nearest surface bound the arms to the torso. Here:
1. skeleton = UndeadMale armature in its Idle first frame, every major joint moved to a DS landmark (metres, measured on the mesh
   silhouette, see LANDMARKS); finger/toe/head-end subtrees follow their parent joint rigidly (scaled);
2. weights = Blender bone heat on a watertight voxel proxy of DS (TRELLIS meshes are non-manifold, heat fails on them), transferred
   to the full mesh by nearest-face interpolation;
3. cloth rules: cape (behind the back plane, below the shoulders) follows Hips/Spine chain only; the front tabard between the knees
   follows Hips blended towards the nearer thigh (as u08_autoskin --skirt), so legs do not tear the cloth;
4. export armature + mesh, no animation (Unity Humanoid retargets AC_U03F_UndeadMale).

usage: blender -b --factory-startup --python u09_ds_rig.py -- <body SK.fbx> <DS mesh.fbx> <out.fbx> [--voxel 0.028] [--overlay out.png]
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from mathutils.geometry import intersect_point_line

argv = sys.argv[sys.argv.index('--') + 1:]
body_p, ds_p, out_p = (Path(a).resolve() for a in argv[:3])
opt = {argv[i][2:]: argv[i + 1] for i in range(3, len(argv) - 1) if argv[i].startswith('--')}
VOX = float(opt.get('voxel', 0.028))

# DS landmarks in metres (feet on z=0, facing -Y, character's left = +X), read from the front/side silhouette of
# SK_DeathSovereign_v1_NoSword (3.0 m incl. crown spikes) and the slice table in reports/U09/review/DS_rig.
L = {
    'Hips': (0, -0.08, 1.50), 'Spine': (0, -0.08, 1.66), 'Spine1': (0, -0.06, 1.84), 'Spine2': (0, -0.06, 2.02),
    'Neck': (0, -0.14, 2.32), 'Head': (0, -0.22, 2.44),
    'LeftShoulder': (0.12, -0.08, 2.18), 'LeftArm': (0.47, -0.08, 2.14), 'LeftForeArm': (0.60, -0.16, 1.76), 'LeftHand': (0.64, -0.30, 1.40),
    'LeftUpLeg': (0.22, -0.06, 1.44), 'LeftLeg': (0.33, -0.12, 0.98), 'LeftFoot': (0.42, -0.02, 0.17), 'LeftToeBase': (0.44, -0.30, 0.06),
}
for k in list(L):
    if k.startswith('Left'):
        x, y, z = L[k]
        L['Right' + k[4:]] = (-x, y, z)
# the pose is not symmetric: right fist hangs further back, right foot is set back (region centroids of the mesh)
L.update({'LeftHand': (0.58, -0.30, 1.42), 'RightForeArm': (-0.60, -0.04, 1.76), 'RightHand': (-0.64, -0.06, 1.36),
          'RightLeg': (-0.33, -0.04, 0.98), 'RightFoot': (-0.46, 0.14, 0.17), 'RightToeBase': (-0.50, -0.14, 0.06)})

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(body_p))
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
sc = bpy.context.scene
idle = next((a for a in bpy.data.actions if a.name.endswith('|Idle')), None)
if idle and arm.animation_data:
    arm.animation_data.action = idle
sc.frame_set(int(idle.frame_range[0]) if idle else 1)
bpy.context.view_layer.update()
for o in [o for o in sc.objects if o.type == 'MESH']:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')
arm.animation_data_clear()
# armature object transform into the bones (FBX import puts a 0.01 scale / rotation on the object)
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# ---- move joints to the landmarks (edit mode, world == armature space now)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
old_head = {b.name: b.head.copy() for b in eb}
old_tail = {b.name: b.tail.copy() for b in eb}
H_body = max(b.head.z for b in eb if b.name == 'Head') or 1.66
k_extra = 2.44 / H_body          # scale for unlisted subtrees (fingers, toes ends, head end)
new_head = {}
def place(b):
    if b.name in L:
        new_head[b.name] = Vector(L[b.name])
    else:
        p = b.parent
        # rigid follow of the nearest listed ancestor, offsets scaled
        anc = p
        while anc is not None and anc.name not in L:
            anc = anc.parent
        if anc is None:
            new_head[b.name] = old_head[b.name] * k_extra
        else:
            new_head[b.name] = Vector(L[anc.name]) + (old_head[b.name] - old_head[anc.name]) * k_extra
    for c in b.children:
        place(c)
for root in [b for b in eb if b.parent is None]:
    place(root)
for b in eb:
    b.use_connect = False
for b in eb:
    kids = [c for c in b.children if c.name in L and not c.name.endswith(('Shoulder', 'UpLeg'))] if b.name in L else []
    head = new_head[b.name]
    if len(kids) == 1:
        tail = new_head[kids[0].name]
    else:
        tail = head + (old_tail[b.name] - old_head[b.name]) * k_extra
    if (tail - head).length < 1e-3:
        tail = head + Vector((0, 0, 0.05))
    b.head, b.tail = head, tail
# Hand/Head/Foot directions: keep original direction but scaled
for n in ('LeftHand', 'RightHand', 'Head', 'LeftToeBase', 'RightToeBase'):
    b = eb.get(n)
    if b:
        b.tail = b.head + (old_tail[n] - old_head[n]) * k_extra
bpy.ops.object.mode_set(mode='OBJECT')

# ---- DS mesh, feet on z=0, centred on the feet
before = set(sc.objects)
bpy.ops.import_scene.fbx(filepath=str(ds_p))
ds = next(o for o in set(sc.objects) - before if o.type == 'MESH')
for o in set(sc.objects) - before - {ds}:
    bpy.data.objects.remove(o, do_unlink=True)
ds.parent = None
bpy.context.view_layer.update()
W = ds.matrix_world.copy()
for v in ds.data.vertices:
    v.co = W @ v.co
ds.matrix_world = Matrix.Identity(4)
P = [v.co for v in ds.data.vertices]
z0 = min(p.z for p in P)
feet = [p for p in P if p.z < z0 + 0.05]
fx = sum(p.x for p in feet) / len(feet)
for v in ds.data.vertices:
    v.co = Vector((v.co.x - fx, v.co.y, v.co.z - z0))
ds.data.update()
H = max(v.co.z for v in ds.data.vertices)

# ---- watertight proxy + capsule weights + surface smoothing
# (Blender bone heat returned no solution at all on this proxy; capsule distance with per-bone radii keeps the torso surface on the
#  spine even where the gauntlets hang 0.2 m from it, and Laplacian smoothing over the proxy surface gives heat-like falloff.)
import numpy as np
proxy = ds.copy(); proxy.data = ds.data.copy(); proxy.name = 'DS_Proxy'; sc.collection.objects.link(proxy)
rm = proxy.modifiers.new('Voxel', 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = VOX; rm.adaptivity = 0.0
bpy.context.view_layer.objects.active = proxy
bpy.ops.object.modifier_apply(modifier=rm.name)
print('PROXY verts', len(proxy.data.vertices))
RAD = {'Hips': 0.40, 'Spine': 0.42, 'Spine1': 0.44, 'Spine2': 0.46, 'Neck': 0.22, 'Head': 0.26, 'Shoulder': 0.30, 'Arm': 0.22,
       'ForeArm': 0.18, 'Hand': 0.14, 'UpLeg': 0.24, 'Leg': 0.20, 'Foot': 0.14, 'ToeBase': 0.10}
def rad(n):
    k = n[4:] if n.startswith('Left') else n[5:] if n.startswith('Right') else n
    return RAD.get(k, 0.12)
segs = [(b.name, np.array(b.head_local), np.array(b.tail_local), rad(b.name)) for b in arm.data.bones if b.use_deform]
V = np.array([v.co for v in proxy.data.vertices])
D = np.zeros((len(V), len(segs)))
for j, (n, a, bb, r) in enumerate(segs):
    ab = bb - a; t = np.clip(((V - a) @ ab) / max(ab @ ab, 1e-9), 0, 1)
    D[:, j] = np.linalg.norm(V - (a + t[:, None] * ab), axis=1) - r
Wt = np.exp(-(D - D.min(axis=1, keepdims=True)) / 0.035)
Wt[Wt < 0.02] = 0; Wt /= Wt.sum(axis=1, keepdims=True)
# surface Laplacian smoothing over proxy edges
E = np.array([e.vertices[:] for e in proxy.data.edges])
deg = np.bincount(E.ravel(), minlength=len(V)).astype(float); deg[deg == 0] = 1
for _ in range(12):
    acc = np.zeros_like(Wt)
    np.add.at(acc, E[:, 0], Wt[E[:, 1]]); np.add.at(acc, E[:, 1], Wt[E[:, 0]])
    Wt = 0.5 * Wt + 0.5 * acc / deg[:, None]
Wt[Wt < 0.01] = 0; Wt /= Wt.sum(axis=1, keepdims=True)
for j, (n, *_r) in enumerate(segs):
    g = proxy.vertex_groups.new(name=n)
    idx = np.nonzero(Wt[:, j])[0]
    for i in idx:
        g.add([int(i)], float(Wt[i, j]), 'REPLACE')
print('CAPSULE weights: bones', len(segs), 'mean influences', round(float((Wt > 0).sum(axis=1).mean()), 2))

# ---- transfer to the full mesh
for g in proxy.vertex_groups:
    ds.vertex_groups.new(name=g.name)
dt = ds.modifiers.new('FromProxy', 'DATA_TRANSFER')
dt.object = proxy; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
bpy.context.view_layer.objects.active = ds
bpy.ops.object.modifier_apply(modifier=dt.name)

# ---- cloth rules
bones = arm.data.bones
J = lambda n: bones[n].head_local.copy()
gi = {g.name: g.index for g in ds.vertex_groups}
def set_weights(v, target, t):
    old = {ds.vertex_groups[g.group].name: g.weight for g in v.groups}
    new = {n: (1 - t) * old.get(n, 0.0) + t * target.get(n, 0.0) for n in set(old) | set(target)}
    for n, w in new.items():
        if n not in gi:
            continue
        if w > 1e-4:
            ds.vertex_groups[gi[n]].add([v.index], w, 'REPLACE')
        elif n in old:
            ds.vertex_groups[gi[n]].remove([v.index])
back_y = J('Spine1').y + 0.30           # behind this plane = cape (DS faces -Y, the back is +Y)
sh_z, hip_z, knee_z = J('LeftArm').z, J('Hips').z, J('LeftLeg').z
legsegs = {s: ((J(s + 'UpLeg'), J(s + 'Leg')), (J(s + 'Leg'), J(s + 'Foot'))) for s in ('Left', 'Right')}
def dseg(p, s):
    c, t = intersect_point_line(p, *s); t = min(max(t, 0.0), 1.0)
    return (p - (s[0] + (s[1] - s[0]) * t)).length
cape = tabard = 0
for v in ds.data.vertices:
    p = v.co
    # (tried: side panels outside the arms -> spine chain; on the fused TRELLIS mesh the hard arm/cape split tore into streaks when
    #  the arm rises, see reports/U09/unity/ds_rig/failed_side_cape_rule.png; a soft arm-driven flap looks better until the cape is a
    #  separate mesh with its own bones)
    side = False
    if (p.y > back_y or side) and p.z < sh_z - 0.05:
        # cape: spine chain by height, hips at the hem; fades in over 0.12 m behind the back plane / 0.08 m outside the arms
        t = max(min((p.y - back_y) / 0.12, 1.0), min((abs(p.x) - 0.70) / 0.08, 1.0) if side else 0.0)
        if p.z > J('Spine2').z: target = {'Spine2': 1.0}
        elif p.z > J('Spine1').z: target = {'Spine1': 0.6, 'Spine2': 0.4}
        elif p.z > hip_z: target = {'Spine': 0.6, 'Spine1': 0.4}
        else: target = {'Hips': 0.85, 'Spine': 0.15}
        set_weights(v, target, t); cape += 1
    elif knee_z - 0.35 < p.z < hip_z and p.y < back_y and abs(p.x) < 0.42 and not any(
            'Arm' in ds.vertex_groups[g.group].name or 'Hand' in ds.vertex_groups[g.group].name for g in v.groups if g.weight > 0.3):
        d = min(dseg(p, s) for side in legsegs for s in legsegs[side])
        t = min(max((d - 0.16) / 0.14, 0.0), 1.0)
        if t > 0:
            sx = min(max(p.x / 0.35, -1.0), 1.0)
            set_weights(v, {'Hips': 0.5, 'LeftUpLeg': 0.25 * (1 + sx), 'RightUpLeg': 0.25 * (1 - sx)}, t); tabard += 1
print('CLOTH cape', cape, 'tabard', tabard)
# normalise
for v in ds.data.vertices:
    s = sum(g.weight for g in v.groups)
    if s > 1e-6:
        for g in v.groups:
            g.weight /= s
unweighted = sum(1 for v in ds.data.vertices if not v.groups)
print('UNWEIGHTED', unweighted, 'of', len(ds.data.vertices))
if 'cape' in opt:   # U09 cape rework: independent cape mesh + bones, body shell closed (tools/blender/u09_ds_cape.py)
    exec(compile((Path(__file__).resolve().parent / 'u09_ds_cape.py').read_text(encoding='utf-8'), 'u09_ds_cape.py', 'exec'))

bpy.data.objects.remove(proxy, do_unlink=True)
am = ds.modifiers.new('Armature', 'ARMATURE'); am.object = arm
ds.parent = arm
ds.matrix_parent_inverse = arm.matrix_world.inverted()

if 'overlay' in opt:
    # front + side clay with the joints drawn as spheres: quick check that landmarks sit inside the mesh
    import bpy_extras
    mat = bpy.data.materials.new('Clay'); mat.diffuse_color = (0.7, 0.7, 0.72, 1)
    ds.data.materials.clear(); ds.data.materials.append(mat)
    red = bpy.data.materials.new('J'); red.diffuse_color = (1, 0.1, 0.1, 1)
    for b in arm.data.bones:
        if b.name in L:
            bpy.ops.mesh.primitive_uv_sphere_add(radius=0.045, location=b.head_local)
            s_ = bpy.context.active_object; s_.data.materials.append(red); s_.show_in_front = True
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'MATERIAL'
    sc.display.shading.show_xray = True; sc.display.shading.xray_alpha = 0.55
    sc.render.resolution_x, sc.render.resolution_y = 700, 900
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.4
    for nm, loc, rot in (('front', (0, -8, 1.5), (math.radians(90), 0, 0)), ('side', (8, 0, 1.5), (math.radians(90), 0, math.radians(90)))):
        cam.location, cam.rotation_euler = loc, rot
        sc.render.filepath = str(Path(opt['overlay']).resolve().with_name(Path(opt['overlay']).stem + '_' + nm + '.png'))
        bpy.ops.render.render(write_still=True)
    for o in list(sc.objects):
        if o.type == 'MESH' and o is not ds:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.objects.remove(cam, do_unlink=True)

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True); ds.select_set(True)
if 'cape' in opt:
    CAPE_OBJ.select_set(True)
out_p.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(out_p), use_selection=True, axis_forward='Z', axis_up='Y', add_leaf_bones=False, bake_anim=False,
                         mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False, apply_scale_options='FBX_SCALE_ALL')
print('DSRIG verts', len(ds.data.vertices), 'height', round(H, 3), 'groups', len(ds.vertex_groups))

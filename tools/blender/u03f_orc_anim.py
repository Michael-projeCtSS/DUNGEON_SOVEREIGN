"""U03F · representative animation-quality test on the orc base (method test, not mass production).

blender -b .local/u03/bases/orc_m/t6s2/orc_m_rig.blend --python tools/blender/u03f_orc_anim.py -- <out_dir> <fbx_out>
        [--only-render]

Method (all local, Blender only, 0 PLN):
1. Finger bones from the mesh: the hand vertices beyond the knuckle line split into connected components (4 fingers +
   thumb on this base). Each finger gets a 3-bone chain named like the Unity Humanoid auto-mapper expects
   (LeftHandIndex1..3, ..., LeftHandThumb1..3); weights blend along each finger and fade into the palm.
2. Control rig: IK for both legs (feet stay planted, pole bones at the knees, foot rotation copied from the foot
   control), IK for the left arm to a grip bone on the two-handed weapon. Clips are authored as poses on this control
   rig with eased keys (anticipation -> action -> impact/hold -> recovery, overlapping spine/head/arm offsets), then
   baked to plain FK keys (visual keying) and the control bones and constraints are removed before export.
3. Nine clips: Idle (breathing), Walk, Run, Attack1H, Attack2H, CastOffense, CastHeal, Hit, Death.
4. Weapons for the grip test are skinned 100 % to RightHand (sword 1H, axe 2H), exported in the same FBX.
Writes <out_dir>/anim_test.json, key-frame renders, <out_dir>/orc_m_anim.blend and <fbx_out>.
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector, Quaternion, Matrix

argv = sys.argv[sys.argv.index('--') + 1:]
OUT, FBX = Path(argv[0]), Path(argv[1])
OUT.mkdir(parents=True, exist_ok=True)
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
sc = bpy.context.scene
sc.render.fps = 30
rig = bpy.data.objects['Armature']
body = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('_LOD0'))
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o is not body:
        bpy.data.objects.remove(o, do_unlink=True)            # LOD1/2 are rebuilt by Unity tests only from LOD0 here
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)                                # the 7 TECHNICAL PLACEHOLDER clips stay in the U03 FBX
rig.animation_data_create(); rig.animation_data.action = None
REP = dict(base='orc_m', source='U03 t6s2 rig (the base in Unity)', method='Blender: finger bones + IK control rig + eased keys, baked to FK')
V = np.array([v.co[:] for v in body.data.vertices])
H = float(V[:, 2].max() - V[:, 2].min())
REP['height_m'] = round(H, 3)


def select_only(*objs, active=None):
    bpy.ops.object.mode_set(mode='OBJECT') if bpy.context.object and bpy.context.object.mode != 'OBJECT' else None
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]


# ------------------------------------------------------------------ 1. finger bones
me = body.data
adj = [[] for _ in me.vertices]
for e in me.edges:
    a, b = e.vertices
    adj[a].append(b); adj[b].append(a)
FINGERS = ('Index', 'Middle', 'Ring', 'Little')


def finger_chains(side):
    hb = rig.data.bones[f'{side}Hand']
    h, t = np.array(hb.head_local), np.array(hb.tail_local)
    d = (t - h) / np.linalg.norm(t - h)
    gi = body.vertex_groups[f'{side}Hand'].index
    hw = np.zeros(len(me.vertices))
    for v in me.vertices:
        for g in v.groups:
            if g.group == gi:
                hw[v.index] = g.weight
    idx = np.where(hw > 0.5)[0]
    P = V[idx]
    proj = (P - h) @ d
    c0 = P - P.mean(0)
    n = np.linalg.svd(c0, full_matrices=False)[2][2]           # palm normal = least-variance axis of the hand
    pmax = proj.max()

    def components(cut, exclude=()):
        sel = set(idx[proj > cut].tolist()) - set(exclude)
        seen, comps = set(), []
        for s0 in sel:
            if s0 in seen:
                continue
            stack, comp = [s0], []
            seen.add(s0)
            while stack:
                u0 = stack.pop(); comp.append(u0)
                for w0 in adj[u0]:
                    if w0 in sel and w0 not in seen:
                        seen.add(w0); stack.append(w0)
            if len(comp) >= 8:
                comps.append(comp)
        return comps

    # thumb: an island that is already separate at a low cut (it joins the palm only through low hand weights)
    thumb = None
    for frac in np.linspace(0.0, 0.3, 13):
        cc = sorted(components(pmax * frac), key=len)
        if len(cc) == 2 and len(cc[0]) < 0.4 * len(cc[1]):
            thumb = cc[0]
            break
    # fingers: the cut with the most separate components (thumb excluded), lowest such cut
    best = None
    for frac in np.linspace(0.15, 0.8, 27):
        cc = components(pmax * frac, thumb or ())
        if best is None or len(cc) > len(best[1]):
            best = (pmax * frac, cc)
    cut, comps = best
    comps = [np.array(c) for c in comps]
    # palm normal sign from the curled rest fingers, lateral axis in the palm plane
    tips0 = np.array([V[c].mean(0) for c in comps])
    if ((tips0 - (h + d * cut)) @ n).mean() < 0:
        n = -n
    a = np.cross(n, d)
    # fewer than four: split the laterally widest component at its largest lateral gap (two fused fingers)
    while len(comps) < 4:
        spans = [np.ptp((V[c] - h) @ a) for c in comps]
        k = int(np.argmax(spans))
        c = comps.pop(k)
        la = (V[c] - h) @ a
        srt = np.sort(la)
        g = int(np.argmax(np.diff(srt[len(srt) // 5: -len(srt) // 5 or None]))) + len(srt) // 5
        thr = 0.5 * (srt[g] + srt[g + 1])
        comps += [c[la <= thr], c[la > thr]]
    if thumb is not None:
        comps.append(np.array(thumb))
        ti = len(comps) - 1
    else:
        ti = None
    tips = np.array([V[c].mean(0) for c in comps])
    lat = (tips - h) @ a
    order = [i for i in range(len(comps)) if i != ti]
    tsign = 1.0
    if ti is not None:
        tsign = 1.0 if lat[ti] > np.median(lat[order]) else -1.0
    order.sort(key=lambda i: -tsign * lat[i])                  # index nearest the thumb
    chains = {}
    for name, ci in list(zip(FINGERS, order)) + ([('Thumb', ti)] if ti is not None else []):
        comp = np.array(comps[ci])
        Pc = V[comp]
        pc = (Pc - h) @ d
        root_band = Pc[pc < pc.min() + 0.012 * H * 0.5 + 1e-4]
        root = root_band.mean(0)
        dist = np.linalg.norm(Pc - root, axis=1)
        L = dist.max()
        js = []
        for k in (1, 2):
            m = np.abs(dist - L * k / 3) < L / 9
            js.append(Pc[m].mean(0) if m.any() else root + (Pc[np.argmax(dist)] - root) * k / 3)
        tip = Pc[dist > 0.92 * L].mean(0)
        seg = np.linalg.norm(js[0] - root)
        if name == 'Thumb':
            base = root - d * 0.6 * seg + (h + d * 0.2 * np.linalg.norm(t - h) - root) * 0.35
        else:
            base = root - d * 0.45 * seg
        chains[name] = dict(joints=[base, js[0], js[1], tip], verts=comp, dist=dist / L, lat=float(lat[ci]))
    return chains, dict(h=h, d=d, n=n, a=a, cut=cut, tsign=tsign, hand_idx=idx, hand_w=hw, proj_all=(V - h) @ d)


HANDS = {}
bpy.context.view_layer.objects.active = rig
for side in ('Left', 'Right'):
    HANDS[side] = finger_chains(side)
select_only(rig)
bpy.ops.object.mode_set(mode='EDIT')
eb = rig.data.edit_bones
for side, (chains, info) in HANDS.items():
    for name, c in chains.items():
        prev = eb[f'{side}Hand']
        for k in range(3):
            b = eb.new(f'{side}Hand{name}{k + 1}')
            b.head, b.tail = Vector(c['joints'][k]), Vector(c['joints'][k + 1])
            b.parent = prev; b.use_connect = k > 0
            b.align_roll(Vector(info['n']))
            prev = b
bpy.ops.object.mode_set(mode='OBJECT')
# weights: fingers take the hand weight beyond the knuckle; a palm band fades from hand to the proximal bones
for side, (chains, info) in HANDS.items():
    hg = body.vertex_groups[f'{side}Hand']
    groups = {f'{side}Hand{n}{k + 1}': body.vertex_groups.new(name=f'{side}Hand{n}{k + 1}') for n in chains for k in range(3)}
    owner = {}
    for n, c in chains.items():
        for vi, t in zip(c['verts'], c['dist']):
            owner[int(vi)] = (n, float(t))
    band = 0.35 * info['cut']
    lat_all = (V - info['h']) @ info['a']
    names4 = [n for n in chains if n != 'Thumb']
    for vi in info['hand_idx']:
        w0 = info['hand_w'][vi]
        if vi in owner:
            n, t = owner[vi]
            # 3 segments: blend between neighbouring bones around t = 1/3, 2/3
            seg = np.array([1 / 6, 1 / 2, 5 / 6])
            ws = np.clip(1 - np.abs(t - seg) * 3, 0, 1)
            if t < seg[0]:
                ws = np.array([1.0, 0, 0])
            if t > seg[2]:
                ws = np.array([0, 0, 1.0])
            ws = ws / ws.sum() * w0
            hg.remove([int(vi)])
            for k in range(3):
                if ws[k] > 1e-3:
                    groups[f'{side}Hand{n}{k + 1}'].add([int(vi)], float(ws[k]), 'REPLACE')
        else:
            p = info['proj_all'][vi]
            if info['cut'] - band < p <= info['cut'] + 0.01:
                f = (p - (info['cut'] - band)) / band * 0.5
                n = min(names4, key=lambda k: abs(chains[k]['lat'] - lat_all[vi]))
                hg.add([int(vi)], float(w0 * (1 - f)), 'REPLACE')
                groups[f'{side}Hand{n}1'].add([int(vi)], float(w0 * f), 'REPLACE')
select_only(body)
bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
REP['fingers'] = {s: dict(chains=sorted(c.keys()), cut_m=round(float(i['cut']), 3)) for s, (c, i) in HANDS.items()}

# ------------------------------------------------------------------ 2. weapons (skinned to RightHand)
_, RI = HANDS['Right']
hbR = rig.data.bones['RightHand']
LR = (Vector(hbR.tail_local) - Vector(hbR.head_local)).length
grip = np.array(hbR.head_local) + RI['d'] * 0.55 * LR + RI['n'] * 0.045 * H / 2.1
U = RI['a'] * RI['tsign']                                     # handle axis, towards the thumb side
U = U / np.linalg.norm(U)
SIDE = np.cross(U, RI['d']); SIDE /= np.linalg.norm(SIDE)       # blade edge plane
REP['grip'] = dict(point=[round(float(v), 3) for v in grip], axis=[round(float(v), 3) for v in U])


def box(bm, c, ax_u, ax_s, ax_t, su, ss, st, taper=1.0):
    vs = []
    for du in (-1, 1):
        k = taper if du > 0 else 1.0
        for ds in (-1, 1):
            for dt in (-1, 1):
                vs.append(bm.verts.new(c + ax_u * du * su + ax_s * ds * ss * k + ax_t * dt * st * k))
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        bm.faces.new([vs[i] for i in f])


def weapon(name, parts, colors):
    bm = bmesh.new()
    mat_idx = []
    for (c, su, ss, st, taper, mi) in parts:
        n0 = len(bm.faces)
        box(bm, Vector(c), Vector(U), Vector(SIDE), Vector(RI['d']), su, ss, st, taper)
        bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]:
            f.material_index = mi
    bm.normal_update()
    m = bpy.data.meshes.new(name); bm.to_mesh(m); bm.free()
    for i, col in enumerate(colors):
        mat = bpy.data.materials.new(f'{name}_{i}'); mat.diffuse_color = (*col, 1)
        mat.use_nodes = True
        bs = next(nd for nd in mat.node_tree.nodes if nd.type == 'BSDF_PRINCIPLED'); bs.inputs['Base Color'].default_value = (*col, 1)
        bs.inputs['Metallic'].default_value = 0.8 if i == 0 else 0.0; bs.inputs['Roughness'].default_value = 0.35 if i == 0 else 0.7
        m.materials.append(mat)
    o = bpy.data.objects.new(name, m); sc.collection.objects.link(o)
    o.parent = rig
    g = o.vertex_groups.new(name='RightHand'); g.add(list(range(len(m.vertices))), 1.0, 'REPLACE')
    mod = o.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
    return o


s = H / 2.1
G = Vector(grip)
u = Vector(U)
STEEL, WOOD, DARK = (0.62, 0.63, 0.66), (0.33, 0.22, 0.13), (0.18, 0.16, 0.15)
sword = weapon('SK_Sword1H', [
    (G, 0.075 * s, 0.017 * s, 0.017 * s, 1.0, 1),                                  # grip
    (G + u * 0.09 * s, 0.012 * s, 0.11 * s, 0.022 * s, 1.0, 2),                    # guard
    (G + u * (0.1 + 0.37) * s, 0.37 * s, 0.032 * s, 0.007 * s, 0.35, 0),           # blade
    (G - u * 0.09 * s, 0.02 * s, 0.026 * s, 0.026 * s, 1.0, 2),                    # pommel
], [STEEL, WOOD, DARK])
# 2H axe: right hand low on the haft, left hand 0.32 m higher (IK target)
AX0 = G - u * 0.12 * s
axe = weapon('SK_Axe2H', [
    (AX0 + u * 0.55 * s, 0.75 * s, 0.02 * s, 0.02 * s, 1.0, 1),                    # haft
    (AX0 + u * 1.18 * s + Vector(SIDE) * 0.16 * s, 0.13 * s, 0.17 * s, 0.012 * s, 0.6, 0),   # head
    (AX0 + u * 1.18 * s - Vector(SIDE) * 0.05 * s, 0.05 * s, 0.05 * s, 0.03 * s, 1.0, 2),    # back spike
], [STEEL, WOOD, DARK])
LGRIP = G + u * 0.34 * s
REP['weapons'] = dict(sword_len_m=round(0.94 * s, 2), axe_len_m=round(1.5 * s, 2), left_grip_on_haft_m=round(0.34 * s, 3))

# ------------------------------------------------------------------ 3. control rig (IK)
select_only(rig)
bpy.ops.object.mode_set(mode='EDIT')
eb = rig.data.edit_bones
ctrl = []
for side in ('Left', 'Right'):
    f = eb[f'{side}Foot']
    ik = eb.new(f'IK_Foot{side}'); ik.head, ik.tail, ik.roll = f.head.copy(), f.tail.copy(), f.roll; ik.use_deform = False
    knee = eb[f'{side}Leg'].head
    pole = eb.new(f'Pole_Knee{side}'); pole.head = knee + Vector((0, -0.6 * s, 0)); pole.tail = pole.head + Vector((0, 0, 0.1)); pole.use_deform = False
    ctrl += [ik.name, pole.name]
la = eb['LeftHand']
ikh = eb.new('IK_HandLeft'); ikh.head = Vector(LGRIP); ikh.tail = Vector(LGRIP) + (la.tail - la.head); ikh.roll = la.roll
ikh.parent = eb['RightHand']; ikh.use_deform = False
pe = eb.new('Pole_ElbowLeft'); pe.head = eb['LeftForeArm'].head + Vector((0.3 * s, 0.5 * s, -0.2 * s)); pe.tail = pe.head + Vector((0, 0, 0.1)); pe.use_deform = False
ctrl += ['IK_HandLeft', 'Pole_ElbowLeft']
bpy.ops.object.mode_set(mode='POSE')
for side in ('Left', 'Right'):
    c = rig.pose.bones[f'{side}Leg'].constraints.new('IK'); c.name = 'IK'
    c.target = rig; c.subtarget = f'IK_Foot{side}'; c.pole_target = rig; c.pole_subtarget = f'Pole_Knee{side}'; c.chain_count = 2
    cr = rig.pose.bones[f'{side}Foot'].constraints.new('COPY_ROTATION'); cr.target = rig; cr.subtarget = f'IK_Foot{side}'
ca = rig.pose.bones['LeftForeArm'].constraints.new('IK'); ca.name = 'ArmIK'
ca.target = rig; ca.subtarget = 'IK_HandLeft'; ca.pole_target = rig; ca.pole_subtarget = 'Pole_ElbowLeft'; ca.chain_count = 2; ca.influence = 0.0
cra = rig.pose.bones['LeftHand'].constraints.new('COPY_ROTATION'); cra.name = 'HandCopy'; cra.target = rig; cra.subtarget = 'IK_HandLeft'; cra.influence = 0.0


def fit_pole(con, joint_bone):
    """Pole angle that reproduces the FK rest position of the middle joint."""
    rest = Vector(rig.data.bones[joint_bone].head_local)
    best = None
    for ang in range(-180, 181, 3):
        con.pole_angle = math.radians(ang)
        bpy.context.view_layer.update()
        p = rig.pose.bones[joint_bone].head
        e = (p - rest).length
        if best is None or e < best[0]:
            best = (e, ang)
    con.pole_angle = math.radians(best[1])
    return best


REP['ik'] = {}
for side in ('Left', 'Right'):
    REP['ik'][f'leg_{side}'] = [round(v, 4) for v in fit_pole(rig.pose.bones[f'{side}Leg'].constraints['IK'], f'{side}Leg')]
ca.influence = 1.0
bpy.ops.object.mode_set(mode='OBJECT')

# ------------------------------------------------------------------ 4. authoring helpers
REST_DROP = {}
for side, sx in (('Left', 1), ('Right', -1)):
    b = rig.data.bones[f'{side}Arm']
    dv = (b.tail_local - b.head_local).normalized()
    REST_DROP[side] = math.degrees(math.asin(max(-1, min(1, -dv.z))))


def q(axis, deg):
    return Quaternion(axis, math.radians(deg))


def bone_axis(name, col):
    """Rest axis of a bone in armature space (col 0 = local X, 2 = local Z)."""
    m = rig.data.bones[name].matrix_local
    return Vector((m[0][col], m[1][col], m[2][col])).normalized()


def hand_pose(side, curl=0.0, spread=0.0, thumb=0.0):
    """Finger rotations: curl 0..1 (fist ~1, negative opens beyond the curled rest), spread -1..1, thumb 0..1.
    Finger bones have their roll aligned to the palm normal (local Z), so +rotation about local X curls palmward."""
    chains, info = HANDS[side]
    out = {}
    # palmward sign: the rest fingers already curl towards the palm, so the sign is taken from the rest pose
    b0 = rig.data.bones[f'{side}HandMiddle1']; b3 = rig.data.bones[f'{side}HandMiddle3']
    sg = 1.0 if (b3.tail_local - b0.head_local).dot(bone_axis(b0.name, 2)) > 0 else -1.0
    curl, thumb = curl * sg, thumb * sg
    for i, name in enumerate(FINGERS):
        if name not in chains:
            continue
        b = [f'{side}Hand{name}{k}' for k in (1, 2, 3)]
        fan = (i - 1.5) / 1.5 * 9 * spread * info['tsign']
        out[b[0]] = [q(bone_axis(b[0], 2), -fan), q(bone_axis(b[0], 0), 62 * curl)]
        out[b[1]] = [q(bone_axis(b[1], 0), 78 * curl)]
        out[b[2]] = [q(bone_axis(b[2], 0), 48 * curl)]
    if 'Thumb' in chains:
        b = [f'{side}HandThumb{k}' for k in (1, 2, 3)]
        out[b[0]] = [q(Vector(info['d']), -25 * abs(thumb) * info['tsign']), q(bone_axis(b[0], 0), 15 * thumb)]
        out[b[1]] = [q(bone_axis(b[1], 0), 35 * thumb)]
        out[b[2]] = [q(bone_axis(b[2], 0), 40 * thumb)]
    return out


def base_pose(arm_down=70.0, forward=8.0, elbow=16.0):
    p = {}
    for side, sx in (('Left', 1), ('Right', -1)):
        d = arm_down - REST_DROP[side]
        p[f'{side}Shoulder'] = [q(Y, 6 * sx)]
        p[f'{side}Arm'] = [q(Y, d * sx), q(Z, -forward * sx)]
        p[f'{side}ForeArm'] = [q(Z, -elbow * sx)]
        p.update(hand_pose(side, curl=0.1, spread=0.1, thumb=0.15))
    return p


def merge(*ps):
    out = {}
    for p in ps:
        for k, v in p.items():
            out[k] = out.get(k, []) + list(v)
    return out


FOOT0 = {s: Vector(rig.data.bones[f'{s}Foot'].head_local) for s in ('Left', 'Right')}


def key(frame, pose, hips=(0, 0, 0), feet=None, arm_ik=0.0, interp='BEZIER'):
    """pose: bone -> rotations in armature axes at rest; feet: side -> (offset, yaw_deg) of the foot control."""
    for pb in rig.pose.bones:
        if pb.name.startswith(('IK_', 'Pole_')):
            continue
        R = pb.bone.matrix_local.to_3x3()
        qa = Quaternion()
        for r in pose.get(pb.name, []):
            qa = r @ qa
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (R.inverted() @ qa.to_matrix() @ R).to_quaternion()
        pb.keyframe_insert('rotation_quaternion', frame=frame)
        if pb.name == 'Hips':
            pb.location = R.inverted() @ Vector(hips)
            pb.keyframe_insert('location', frame=frame)
    for side in ('Left', 'Right'):
        pb = rig.pose.bones[f'IK_Foot{side}']
        off, yaw, pitch = (feet or {}).get(side, ((0, 0, 0), 0.0, 0.0))
        R = pb.bone.matrix_local.to_3x3()
        pb.location = R.inverted() @ Vector(off)
        qa = q(Z, yaw) @ q(X, pitch)
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (R.inverted() @ qa.to_matrix() @ R).to_quaternion()
        pb.keyframe_insert('location', frame=frame); pb.keyframe_insert('rotation_quaternion', frame=frame)
    for c in (rig.pose.bones['LeftForeArm'].constraints['ArmIK'], rig.pose.bones['LeftHand'].constraints['HandCopy']):
        c.influence = arm_ik
        c.keyframe_insert('influence', frame=frame)


def new_action(name):
    act = bpy.data.actions.new(f'_ctrl_{name}')
    rig.animation_data.action = act
    return act


def set_interp(act, mode='BEZIER'):
    fcs = act.fcurves if hasattr(act, 'fcurves') else [fc for l in act.layers for st in l.strips for cb in st.channelbags for fc in cb.fcurves]
    for fc in fcs:
        for kp in fc.keyframe_points:
            kp.interpolation = mode
            kp.handle_left_type = kp.handle_right_type = 'AUTO_CLAMPED'


ACTIONS = {}
FR = {}

# ------------------------------------------------------------------ 5. clips
# Idle: breathing (chest rises, shoulders lift slightly), weight shift between feet, fingers relax, 3 s loop
act = new_action('Idle')
for f in range(0, 91, 5):
    p = 2 * math.pi * f / 90
    b = math.sin(p); w = math.sin(p * 0.5 * 2)                       # breath and slower weight shift (same loop)
    pose = merge(base_pose(), {
        'Spine1': [q(X, -1.8 * b)], 'Spine2': [q(X, -1.6 * b)], 'Neck': [q(X, 1.2 * b)], 'Head': [q(X, 1.6 * b), q(Z, 2.0 * w)],
        'LeftShoulder': [q(Y, -1.5 * b)], 'RightShoulder': [q(Y, 1.5 * b)],
        'LeftArm': [q(Y, -1.5 * b)], 'RightArm': [q(Y, 1.5 * b)],
        'Hips': [q(Y, 1.5 * w)], 'Spine': [q(Y, -1.2 * w)],
    })
    key(f, pose, hips=(0.012 * s * w, 0, -0.006 * s - 0.004 * s * (1 - math.cos(p)) / 2),
        feet={'Left': ((0.02 * s, 0, 0), -6, 0), 'Right': ((-0.02 * s, 0, 0), 6, 0)})
ACTIONS['Idle'] = act; FR['Idle'] = (0, 90)


def gait(name, N, stride, lift, bob, lean, arm, elbow, yaw, roll, heavy):
    """In-place gait with planted feet: stance = foot slides back at constant speed (matches the root speed),
    swing = arc forward. Hips lowest just after contact. Arms counter-swing, lagging the legs by 10 % of the cycle."""
    act = new_action(name)
    duty = 0.62 if name == 'Walk' else 0.40
    for f in range(0, N + 1):
        feet = {}
        for side, ph0 in (('Left', 0.0), ('Right', 0.5)):
            ph = (f / N + ph0) % 1.0
            if ph < duty:                                            # stance: front -> back
                t = ph / duty
                y = -stride / 2 + stride * t; z = 0.0; pitch = 0.0
            else:                                                    # swing: back -> front, lifted
                t = (ph - duty) / (1 - duty)
                e = 0.5 - 0.5 * math.cos(math.pi * t)
                y = stride / 2 - stride * e; z = lift * math.sin(math.pi * t); pitch = -25 * math.sin(math.pi * t) * (1 - t) + 12 * math.sin(math.pi * t) * t
            sx = 1 if side == 'Left' else -1
            feet[side] = ((0.015 * s * sx, y, z), -5 * sx, pitch)
        p = 2 * math.pi * f / N
        lag = 2 * math.pi * 0.1
        pose = merge(base_pose(arm_down=74 if name == 'Walk' else 66, forward=10, elbow=elbow), {
            'Hips': [q(Z, yaw * math.sin(p)), q(Y, roll * math.cos(2 * p))],
            'Spine': [q(X, lean * 0.4), q(Z, -yaw * 0.7 * math.sin(p))], 'Spine1': [q(X, lean * 0.35)],
            'Spine2': [q(X, lean * 0.25), q(Z, -yaw * 0.5 * math.sin(p - lag))],
            'Neck': [q(X, -lean * 0.3)], 'Head': [q(X, -lean * 0.4), q(Z, yaw * 0.6 * math.sin(p))],
            'LeftArm': [q(X, arm * math.sin(p - lag))], 'RightArm': [q(X, -arm * math.sin(p - lag))],
            'LeftForeArm': [q(Z, -elbow * 0.3 * (1 + math.sin(p - 2 * lag)))], 'RightForeArm': [q(Z, elbow * 0.3 * (1 - math.sin(p - 2 * lag)))],
            'LeftShoulder': [q(X, heavy * math.sin(p - lag))], 'RightShoulder': [q(X, -heavy * math.sin(p - lag))],
        })
        if name == 'Run':
            pose = merge(pose, hand_pose('Left', 0.55, 0, 0.4), hand_pose('Right', 0.55, 0, 0.4))
        bz = -bob * (0.5 + 0.5 * math.cos(2 * p - 2 * math.pi * 0.12)) - 0.02 * s
        key(f, pose, hips=(0, 0.01 * s * lean / 10, bz), feet=feet)
    ACTIONS[name] = act; FR[name] = (0, N)


gait('Walk', 36, stride=0.62 * s, lift=0.11 * s, bob=0.03 * s, lean=6, arm=20, elbow=24, yaw=7, roll=3, heavy=4)
gait('Run', 22, stride=1.05 * s, lift=0.24 * s, bob=0.055 * s, lean=16, arm=42, elbow=70, yaw=10, roll=4, heavy=7)


def oneshot(name, keys):
    act = new_action(name)
    for f, pose, hips, feet, ik in keys:
        key(f, pose, hips, feet, ik)
    ACTIONS[name] = act; FR[name] = (keys[0][0], keys[-1][0])


FEET_WIDE = {'Left': ((0.05 * s, 0.10 * s, 0), -10, 0), 'Right': ((-0.05 * s, -0.12 * s, 0), 12, 0)}   # fighting stance
FEET_LUNGE = {'Left': ((0.05 * s, -0.32 * s, 0), -6, 0), 'Right': ((-0.05 * s, 0.10 * s, 0), 18, 0)}
fistR = hand_pose('Right', curl=0.8, spread=0, thumb=0.8)
fistL = hand_pose('Left', curl=0.8, spread=0, thumb=0.8)
ready = base_pose(arm_down=72)
# 1H sword: ready -> anticipation (wind up over the right shoulder, torso coils right, weight back) -> fast diagonal
# cut (hips lead, then chest, shoulder, arm) -> impact frame held 2 frames -> follow-through -> recovery to ready
A = lambda **k: k
oneshot('Attack1H', [
    (0, merge(ready, fistR, {'RightArm': [q(Z, 20)], 'RightForeArm': [q(Z, 40)]}), (0, 0, -0.02 * s), FEET_WIDE, 0),
    (10, merge(ready, fistR, {'RightShoulder': [q(Y, 10), q(Z, -8)], 'RightArm': [q(Y, 105), q(Z, -40)], 'RightForeArm': [q(Z, 95)],
                               'RightHand': [q(X, -30)], 'Hips': [q(Z, -14)], 'Spine': [q(Z, -12), q(X, -4)], 'Spine1': [q(Z, -10)], 'Spine2': [q(Z, -8), q(Y, -6)],
                               'Head': [q(Z, 16)], 'LeftArm': [q(Z, -35), q(Y, -10)], 'LeftForeArm': [q(Z, -40)]}),
     (0.03 * s, 0.05 * s, -0.05 * s), FEET_WIDE, 0),
    (13, merge(ready, fistR, {'RightShoulder': [q(Y, 8)], 'RightArm': [q(Y, 100), q(Z, -20)], 'RightForeArm': [q(Z, 80)], 'RightHand': [q(X, -20)],
                               'Hips': [q(Z, 6)], 'Spine': [q(Z, -6), q(X, 4)], 'Spine1': [q(Z, -8)], 'Spine2': [q(Z, -8)],
                               'Head': [q(Z, 10)], 'LeftArm': [q(Z, -20)], 'LeftForeArm': [q(Z, -50)]}),
     (0.0, -0.05 * s, -0.07 * s), FEET_LUNGE, 0),
    (16, merge(ready, fistR, {'RightShoulder': [q(Z, 14)], 'RightArm': [q(Y, 35), q(Z, 70)], 'RightForeArm': [q(Z, 12)], 'RightHand': [q(X, 25)],
                               'Hips': [q(Z, 18)], 'Spine': [q(Z, 14), q(X, 12)], 'Spine1': [q(Z, 12), q(X, 8)], 'Spine2': [q(Z, 10), q(X, 6)],
                               'Head': [q(Z, -8), q(X, -8)], 'LeftArm': [q(Z, 25), q(Y, 10)], 'LeftForeArm': [q(Z, -70)]}),
     (-0.02 * s, -0.14 * s, -0.10 * s), FEET_LUNGE, 0),
    (18, merge(ready, fistR, {'RightShoulder': [q(Z, 16)], 'RightArm': [q(Y, 28), q(Z, 78)], 'RightForeArm': [q(Z, 10)], 'RightHand': [q(X, 30)],
                               'Hips': [q(Z, 20)], 'Spine': [q(Z, 16), q(X, 13)], 'Spine1': [q(Z, 13), q(X, 9)], 'Spine2': [q(Z, 11), q(X, 7)],
                               'Head': [q(Z, -10), q(X, -9)], 'LeftArm': [q(Z, 28), q(Y, 10)], 'LeftForeArm': [q(Z, -72)]}),
     (-0.02 * s, -0.15 * s, -0.105 * s), FEET_LUNGE, 0),
    (24, merge(ready, fistR, {'RightArm': [q(Y, 30), q(Z, 55)], 'RightForeArm': [q(Z, 25)], 'Hips': [q(Z, 10)], 'Spine': [q(Z, 8), q(X, 8)],
                               'Spine1': [q(Z, 6), q(X, 5)], 'LeftForeArm': [q(Z, -45)]}),
     (-0.01 * s, -0.08 * s, -0.07 * s), FEET_LUNGE, 0),
    (36, merge(ready, fistR, {'RightArm': [q(Z, 20)], 'RightForeArm': [q(Z, 40)]}), (0, 0, -0.02 * s), FEET_WIDE, 0),
])
# 2H axe: both hands on the haft (left hand IK to the grip), big overhead wind-up with the back arched, downward chop
# driven by the hips and a deep knee bend, axe head stops low (impact), heavy recovery
two = lambda extra: merge(ready, fistR, fistL, extra)
oneshot('Attack2H', [
    (0, two({'RightArm': [q(Y, 30), q(Z, 55)], 'RightForeArm': [q(Z, 60)], 'RightHand': [q(X, -10)], 'Spine': [q(Z, -10)]}), (0, 0, -0.03 * s), FEET_WIDE, 1.0),
    (14, two({'RightShoulder': [q(Y, 14)], 'RightArm': [q(Y, 120), q(Z, 10)], 'RightForeArm': [q(Z, 80)], 'RightHand': [q(X, -40)],
              'Hips': [q(Z, -8)], 'Spine': [q(X, -10), q(Z, -8)], 'Spine1': [q(X, -8)], 'Spine2': [q(X, -6)], 'Head': [q(X, 10)]}),
     (0, 0.06 * s, -0.02 * s), FEET_WIDE, 1.0),
    (18, two({'RightShoulder': [q(Y, 15)], 'RightArm': [q(Y, 125), q(Z, 14)], 'RightForeArm': [q(Z, 86)], 'RightHand': [q(X, -45)],
              'Hips': [q(Z, -9)], 'Spine': [q(X, -12), q(Z, -9)], 'Spine1': [q(X, -9)], 'Spine2': [q(X, -7)], 'Head': [q(X, 12)]}),
     (0, 0.07 * s, -0.02 * s), FEET_WIDE, 1.0),
    (23, two({'RightArm': [q(Y, 60), q(Z, 60)], 'RightForeArm': [q(Z, 30)], 'RightHand': [q(X, 10)],
              'Hips': [q(X, 10), q(Z, 6)], 'Spine': [q(X, 16)], 'Spine1': [q(X, 12)], 'Spine2': [q(X, 8)], 'Head': [q(X, -10)]}),
     (0, -0.10 * s, -0.12 * s), FEET_LUNGE, 1.0),
    (26, two({'RightArm': [q(Y, 15), q(Z, 72)], 'RightForeArm': [q(Z, 10)], 'RightHand': [q(X, 30)],
              'Hips': [q(X, 16), q(Z, 8)], 'Spine': [q(X, 22)], 'Spine1': [q(X, 16)], 'Spine2': [q(X, 10)], 'Head': [q(X, -16)]}),
     (0, -0.16 * s, -0.20 * s), FEET_LUNGE, 1.0),
    (29, two({'RightArm': [q(Y, 14), q(Z, 73)], 'RightForeArm': [q(Z, 10)], 'RightHand': [q(X, 32)],
              'Hips': [q(X, 17), q(Z, 8)], 'Spine': [q(X, 23)], 'Spine1': [q(X, 17)], 'Spine2': [q(X, 11)], 'Head': [q(X, -17)]}),
     (0, -0.165 * s, -0.21 * s), FEET_LUNGE, 1.0),
    (38, two({'RightArm': [q(Y, 25), q(Z, 62)], 'RightForeArm': [q(Z, 40)], 'Hips': [q(X, 6)], 'Spine': [q(X, 8)], 'Spine1': [q(X, 6)]}),
     (0, -0.06 * s, -0.08 * s), FEET_LUNGE, 1.0),
    (50, two({'RightArm': [q(Y, 30), q(Z, 55)], 'RightForeArm': [q(Z, 60)], 'RightHand': [q(X, -10)], 'Spine': [q(Z, -10)]}), (0, 0, -0.03 * s), FEET_WIDE, 1.0),
])
openL = hand_pose('Left', curl=-0.5, spread=1.0, thumb=-0.3)
openR = hand_pose('Right', curl=-0.5, spread=1.0, thumb=-0.3)
clawL = hand_pose('Left', curl=0.55, spread=0.8, thumb=0.3)
clawR = hand_pose('Right', curl=0.55, spread=0.8, thumb=0.3)
cupL = hand_pose('Left', curl=0.3, spread=0.3, thumb=0.1)
cupR = hand_pose('Right', curl=0.3, spread=0.3, thumb=0.1)
# offensive spell: gather energy at the right hip (hands claw, torso coils), lift to chest, thrust both palms forward
# (release: wrists extend, fingers spread, chest forward, step), recoil, recover
oneshot('CastOffense', [
    (0, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
    (12, merge(ready, clawL, clawR, {'LeftArm': [q(Z, -40), q(Y, -20)], 'LeftForeArm': [q(Z, -95)], 'RightArm': [q(Z, 30), q(Y, 10)], 'RightForeArm': [q(Z, 70)],
                                     'LeftHand': [q(X, 20)], 'RightHand': [q(X, -20)],
                                     'Hips': [q(Z, -12)], 'Spine': [q(Z, -10), q(X, -4)], 'Spine1': [q(Z, -8)], 'Head': [q(Z, 8), q(X, 6)]}),
     (0.02 * s, 0.05 * s, -0.05 * s), FEET_WIDE, 0),
    (20, merge(ready, clawL, clawR, {'LeftArm': [q(Z, -55), q(Y, -30)], 'LeftForeArm': [q(Z, -110)], 'RightArm': [q(Z, 50), q(Y, 25)], 'RightForeArm': [q(Z, 100)],
                                     'Hips': [q(Z, -14)], 'Spine': [q(Z, -12), q(X, -6)], 'Spine1': [q(Z, -10), q(X, -4)], 'Head': [q(Z, 10), q(X, 8)]}),
     (0.02 * s, 0.07 * s, -0.06 * s), FEET_WIDE, 0),
    (25, merge(ready, openL, openR, {'LeftArm': [q(Y, -96), q(Z, -80)], 'RightArm': [q(Y, 96), q(Z, 80)], 'LeftForeArm': [q(Z, -6)], 'RightForeArm': [q(Z, 6)],
                                     'LeftHand': [q(Y, -50)], 'RightHand': [q(Y, 50)],
                                     'Hips': [q(Z, 6), q(X, 6)], 'Spine': [q(X, 10), q(Z, 4)], 'Spine1': [q(X, 8)], 'Spine2': [q(X, 6)], 'Head': [q(X, -10)]}),
     (0, -0.12 * s, -0.08 * s), FEET_LUNGE, 0),
    (30, merge(ready, openL, openR, {'LeftArm': [q(Y, -98), q(Z, -82)], 'RightArm': [q(Y, 98), q(Z, 82)], 'LeftForeArm': [q(Z, -4)], 'RightForeArm': [q(Z, 4)],
                                     'LeftHand': [q(Y, -58)], 'RightHand': [q(Y, 58)],
                                     'Hips': [q(Z, 6), q(X, 7)], 'Spine': [q(X, 11), q(Z, 4)], 'Spine1': [q(X, 9)], 'Spine2': [q(X, 7)], 'Head': [q(X, -11)]}),
     (0, -0.13 * s, -0.085 * s), FEET_LUNGE, 0),
    (36, merge(ready, cupL, cupR, {'LeftArm': [q(Y, -60), q(Z, -70)], 'RightArm': [q(Y, 60), q(Z, 70)], 'LeftForeArm': [q(Z, -30)], 'RightForeArm': [q(Z, 30)],
                                   'Spine': [q(X, 2)], 'Head': [q(X, -2)]}),
     (0, -0.04 * s, -0.05 * s), FEET_LUNGE, 0),
    (52, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
])
# healing spell: calm, slower; hands rise palms up in front of the belly, gather to the chest, then open upward and
# outward (release), head lifts, chest opens, settles
palmUpL = merge(cupL, {'LeftHand': [q(X, -20)]})
palmUpR = merge(cupR, {'RightHand': [q(X, -20)]})
oneshot('CastHeal', [
    (0, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
    (16, merge(ready, palmUpL, palmUpR, {'LeftArm': [q(Y, -25), q(Z, -45)], 'RightArm': [q(Y, 25), q(Z, 45)], 'LeftForeArm': [q(Z, -80), q(X, -60)], 'RightForeArm': [q(Z, 80), q(X, -60)],
                                         'Spine': [q(X, 4)], 'Head': [q(X, 10)]}),
     (0, 0, -0.04 * s), FEET_WIDE, 0),
    (30, merge(ready, cupL, cupR, {'LeftArm': [q(Y, -35), q(Z, -70)], 'RightArm': [q(Y, 35), q(Z, 70)], 'LeftForeArm': [q(Z, -115)], 'RightForeArm': [q(Z, 115)],
                                   'Spine': [q(X, 2)], 'Spine2': [q(X, -2)], 'Head': [q(X, 14)]}),
     (0, 0.01 * s, -0.05 * s), FEET_WIDE, 0),
    (42, merge(ready, openL, openR, {'LeftArm': [q(Y, -125), q(Z, -30)], 'RightArm': [q(Y, 125), q(Z, 30)], 'LeftForeArm': [q(Z, -20)], 'RightForeArm': [q(Z, 20)],
                                     'LeftHand': [q(X, -25)], 'RightHand': [q(X, -25)],
                                     'Spine': [q(X, -8)], 'Spine1': [q(X, -6)], 'Spine2': [q(X, -4)], 'Head': [q(X, -18)]}),
     (0, 0.03 * s, 0.0), FEET_WIDE, 0),
    (50, merge(ready, openL, openR, {'LeftArm': [q(Y, -122), q(Z, -28)], 'RightArm': [q(Y, 122), q(Z, 28)], 'LeftForeArm': [q(Z, -22)], 'RightForeArm': [q(Z, 22)],
                                     'LeftHand': [q(X, -25)], 'RightHand': [q(X, -25)],
                                     'Spine': [q(X, -9)], 'Spine1': [q(X, -7)], 'Spine2': [q(X, -5)], 'Head': [q(X, -20)]}),
     (0, 0.03 * s, 0.0), FEET_WIDE, 0),
    (68, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
])
# hit from the front: head snaps first, chest caves, pelvis pushed back, one foot steps back to catch the weight
oneshot('Hit', [
    (0, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
    (3, merge(ready, openL, openR, {'Head': [q(X, -22), q(Z, 10)], 'Neck': [q(X, -8)], 'Spine2': [q(X, -10)], 'Spine1': [q(X, -6)],
                                    'LeftArm': [q(Z, 25), q(Y, -15)], 'RightArm': [q(Z, -25), q(Y, 15)], 'LeftForeArm': [q(Z, -30)], 'RightForeArm': [q(Z, 30)]}),
     (0, 0.04 * s, -0.03 * s), FEET_WIDE, 0),
    (7, merge(ready, cupL, cupR, {'Head': [q(X, -12), q(Z, 6)], 'Spine2': [q(X, -12)], 'Spine1': [q(X, -9)], 'Spine': [q(X, -6)],
                                  'LeftArm': [q(Z, 15)], 'RightArm': [q(Z, -15)], 'LeftForeArm': [q(Z, -45)], 'RightForeArm': [q(Z, 45)]}),
     (0, 0.10 * s, -0.06 * s), {'Left': ((0.05 * s, 0.10 * s, 0), -10, 0), 'Right': ((-0.05 * s, 0.14 * s, 0.0), 14, 0)}, 0),
    (12, merge(ready, {'Spine2': [q(X, -4)], 'Spine1': [q(X, -3)], 'Head': [q(X, 4)]}), (0, 0.06 * s, -0.04 * s),
     {'Left': ((0.05 * s, 0.10 * s, 0), -10, 0), 'Right': ((-0.05 * s, 0.14 * s, 0), 14, 0)}, 0),
    (22, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
])
# death: hit, knees buckle (feet planted by IK), kneel, torso falls forward to the side, arms limp; IK released on the
# ground so the legs follow the body
hz = rig.data.bones['Hips'].head_local.z
oneshot('Death', [
    (0, ready, (0, 0, -0.02 * s), FEET_WIDE, 0),
    (5, merge(ready, openL, openR, {'Head': [q(X, -20)], 'Spine2': [q(X, -12)], 'Spine1': [q(X, -8)], 'LeftArm': [q(Z, 20)], 'RightArm': [q(Z, -20)]}),
     (0, 0.05 * s, -0.04 * s), FEET_WIDE, 0),
    (16, merge(ready, cupL, cupR, {'Head': [q(X, 25)], 'Spine2': [q(X, 14)], 'Spine1': [q(X, 10)], 'Spine': [q(X, 8)], 'LeftArm': [q(Y, -8)], 'RightArm': [q(Y, 8)]}),
     (0, 0.02 * s, -0.30 * hz), FEET_WIDE, 0),
    (26, merge(ready, cupL, cupR, {'Hips': [q(X, 14), q(Y, 10)], 'Head': [q(X, 30), q(Z, 10)], 'Spine2': [q(X, 18)], 'Spine1': [q(X, 14)], 'Spine': [q(X, 10)],
                                   'LeftArm': [q(Y, -10)], 'RightArm': [q(Y, 10)]}),
     (0.03 * s, -0.02 * s, -0.55 * hz), FEET_WIDE, 0),
    (38, merge(ready, cupL, cupR, {'Hips': [q(X, 70), q(Y, 30)], 'Head': [q(X, -10), q(Z, 40)], 'Spine2': [q(X, 4)], 'Spine1': [q(X, 4)],
                                   'LeftArm': [q(Y, -30), q(X, -40)], 'RightArm': [q(Y, 10), q(X, -30)], 'LeftLeg': [q(X, 30)], 'RightLeg': [q(X, 50)]}),
     (0.10 * s, -0.35 * s, -(hz - 0.12 * s)), {'Left': ((0.05 * s, 0.25 * s, 0.02 * s), -10, 40), 'Right': ((-0.05 * s, 0.22 * s, 0.02 * s), 12, 50)}, 0),
    (46, merge(ready, cupL, cupR, {'Hips': [q(X, 84), q(Y, 34)], 'Head': [q(X, -14), q(Z, 50)], 'Spine2': [q(X, -4)], 'Spine1': [q(X, -2)],
                                   'LeftArm': [q(Y, -40), q(X, -50)], 'RightArm': [q(Y, 14), q(X, -40)], 'LeftLeg': [q(X, 20)], 'RightLeg': [q(X, 35)]}),
     (0.12 * s, -0.45 * s, -(hz - 0.10 * s)), {'Left': ((0.05 * s, 0.30 * s, 0.03 * s), -10, 60), 'Right': ((-0.05 * s, 0.26 * s, 0.03 * s), 12, 70)}, 0),
    (60, merge(ready, cupL, cupR, {'Hips': [q(X, 86), q(Y, 34)], 'Head': [q(X, -15), q(Z, 52)], 'Spine2': [q(X, -5)], 'Spine1': [q(X, -3)],
                                   'LeftArm': [q(Y, -42), q(X, -52)], 'RightArm': [q(Y, 14), q(X, -42)], 'LeftLeg': [q(X, 18)], 'RightLeg': [q(X, 32)]}),
     (0.12 * s, -0.46 * s, -(hz - 0.10 * s)), {'Left': ((0.05 * s, 0.30 * s, 0.03 * s), -10, 62), 'Right': ((-0.05 * s, 0.26 * s, 0.03 * s), 12, 72)}, 0),
])
for a in ACTIONS.values():
    set_interp(a)

# ------------------------------------------------------------------ 6. bake to FK, remove the control rig
select_only(rig)
bpy.ops.object.mode_set(mode='POSE')
deform = [pb for pb in rig.pose.bones if not pb.name.startswith(('IK_', 'Pole_'))]
BAKED = {}
for name, act in ACTIONS.items():
    rig.animation_data.action = act
    f0, f1 = FR[name]
    for pb in rig.pose.bones:
        sel = not pb.name.startswith(('IK_', 'Pole_'))
        if hasattr(pb, 'select'):
            pb.select = sel
        else:
            pb.bone.select = sel
    bpy.ops.nla.bake(frame_start=f0, frame_end=f1, only_selected=True, visual_keying=True, clear_constraints=False,
                     use_current_action=False, bake_types={'POSE'})
    baked = rig.animation_data.action
    baked.name = name; baked.use_fake_user = True
    BAKED[name] = baked
for a in list(ACTIONS.values()):
    bpy.data.actions.remove(a)
for pb in rig.pose.bones:
    for c in list(pb.constraints):
        pb.constraints.remove(c)
bpy.ops.object.mode_set(mode='EDIT')
for n in ctrl:
    rig.data.edit_bones.remove(rig.data.edit_bones[n])
bpy.ops.object.mode_set(mode='OBJECT')
REP['clips'] = {n: list(FR[n]) for n in BAKED}

# ------------------------------------------------------------------ 7. foot-slide check on the baked clips (planted phases)
def foot_world(side, f):
    sc.frame_set(f)
    return rig.matrix_world @ rig.pose.bones[f'{side}Foot'].head
slide = {}
for name in ('Idle', 'Attack1H', 'Attack2H', 'CastOffense', 'CastHeal'):
    rig.animation_data.action = BAKED[name]
    f0, f1 = FR[name]
    for side in ('Left', 'Right'):
        pts = [foot_world(side, f) for f in range(f0, f1 + 1, 2)]
        slide[f'{name}_{side}'] = round(max((p - pts[0]).length for p in pts), 4)
REP['foot_travel_m'] = slide
# finger bend (angle between the hand bone and knuckle->fingertip of the middle finger), rest vs fist vs open
def bend(act, f, side):
    rig.animation_data.action = BAKED[act] if act else None
    if act is None:
        for pb in rig.pose.bones:
            pb.matrix_basis = Matrix()
    sc.frame_set(f)
    pb = rig.pose.bones
    hd = (pb[f'{side}Hand'].tail - pb[f'{side}Hand'].head).normalized()
    fd = (pb[f'{side}HandMiddle3'].tail - pb[f'{side}HandMiddle1'].head).normalized()
    b0 = rig.data.bones[f'{side}HandMiddle1']; b3 = rig.data.bones[f'{side}HandMiddle3']
    palm = pb[f'{side}Hand'].matrix.to_3x3() @ (b0.matrix_local.to_3x3().inverted() @ Vector((0, 0, 1)))   # placeholder axis
    rest_fd = (b3.tail_local - b0.head_local).normalized()
    sg = 1.0 if rest_fd.dot(bone_axis(b0.name, 2)) > 0 else -1.0
    zp = pb[f'{side}HandMiddle1'].matrix.col[2].xyz.normalized() * sg            # palm side in pose
    ang = math.degrees(hd.angle(fd))
    return round(ang if fd.dot(zp) >= -1e-3 or ang < 1 else -ang, 1)          # + = curled palmward, - = bent back
REP['finger_bend_deg'] = dict(rest=bend(None, 0, 'Right'), fist_Attack1H_17=bend('Attack1H', 17, 'Right'),
                              open_CastOffense_28=bend('CastOffense', 28, 'Left'), relaxed_Idle_0=bend('Idle', 0, 'Left'))

# ------------------------------------------------------------------ 8. renders
for o in sc.objects:
    o.hide_render = o.type != 'MESH'
sc.render.engine = 'BLENDER_EEVEE'; sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg is None:
    bg = w.node_tree.nodes.new('ShaderNodeBackground'); wo = w.node_tree.nodes.new('ShaderNodeOutputWorld'); w.node_tree.links.new(bg.outputs[0], wo.inputs[0])
bg.inputs[0].default_value = (0.36, 0.36, 0.38, 1)
for i, rot in enumerate(((50, 0, 30), (60, 0, 160), (30, 0, -100))):
    ld = bpy.data.lights.new(f's{i}', 'SUN'); ld.energy = (3.0, 1.5, 1.0)[i]
    lo = bpy.data.objects.new(f's{i}', ld); sc.collection.objects.link(lo); lo.rotation_euler = [math.radians(a) for a in rot]
sc.render.resolution_x, sc.render.resolution_y = 520, 620
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
cam.data.ortho_scale = H * 1.45
cam.location = (4.0, -4.0, H * 0.5); cam.rotation_euler = (math.radians(90), 0, math.radians(45))
WEAP = {'Attack1H': sword, 'Attack2H': axe}
SHOTS = {'Idle': [0, 45], 'Walk': [0, 9, 18, 27], 'Run': [0, 5, 11, 16], 'Attack1H': [0, 10, 13, 17, 24, 36],
         'Attack2H': [0, 16, 23, 28, 38], 'CastOffense': [0, 12, 20, 28, 36], 'CastHeal': [0, 16, 30, 46], 'Hit': [0, 3, 7, 12],
         'Death': [0, 16, 26, 38, 60]}
for name, frames in SHOTS.items():
    rig.animation_data.action = BAKED[name]
    for o in (sword, axe):
        o.hide_render = WEAP.get(name) is not o
    for f in frames:
        sc.frame_set(f)
        sc.render.filepath = str(OUT / f'{name}_{f:02d}.png'); bpy.ops.render.render(write_still=True)
# finger close-ups
cam.data.ortho_scale = 0.5 * s
for name, f, side in (('Attack1H', 17, 'Right'), ('CastOffense', 28, 'Left'), ('Attack2H', 28, 'Left')):
    rig.animation_data.action = BAKED[name]
    for o in (sword, axe):
        o.hide_render = WEAP.get(name) is not o
    sc.frame_set(f)
    hp = rig.matrix_world @ rig.pose.bones[f'{side}Hand'].tail
    cam.location = hp + Vector((2.0, -2.0, 0.0)); cam.rotation_euler = (math.radians(90), 0, math.radians(45))
    cam.data.clip_start = 2.83 - 0.3 * s; cam.data.clip_end = 2.83 + 0.6 * s     # cut away the body in front of the hand
    sc.render.filepath = str(OUT / f'hand_{name}_{side}.png'); bpy.ops.render.render(write_still=True)
cam.data.ortho_scale = H * 1.45; cam.data.clip_start = 0.1; cam.data.clip_end = 100

# ------------------------------------------------------------------ 9. save + FBX
rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.matrix_basis = Matrix()
sc.frame_set(0)
for o in (sword, axe):
    o.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'orc_m_anim.blend'))
body.name = body.data.name = 'SK_OrcMaleAnim_LOD0'
select_only(rig, body, sword, axe, active=rig)
FBX.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(FBX), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y', bake_space_transform=False,
                         add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=True,
                         armature_nodetype='NULL', mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=True,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False)
sys.path.insert(0, str(Path(__file__).resolve().parent)); from fbx_scrub import scrub_fbx; scrub_fbx(FBX)
REP['bones'] = len(rig.data.bones)
REP['status'] = 'METHOD TEST (not production): authored keys on a local IK control rig, baked to FK'
(OUT / 'anim_test.json').write_text(json.dumps(REP, indent=1), encoding='utf-8')
print('ANIM_OK', json.dumps({k: REP[k] for k in ('finger_bend_deg', 'fingers', 'ik', 'bones')}))

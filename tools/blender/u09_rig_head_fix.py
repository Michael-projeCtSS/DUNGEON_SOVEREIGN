"""U09 CP023 · head joint repair of Meshy/Mixamo rigs in Blender (GD review CP022, P0-3).

blender -b --factory-startup -P tools/blender/u09_rig_head_fix.py -- <in.fbx> <out.fbx> move <dz_m>
    Moves the head joint (mixamorig:Head) up by dz metres to the skull base; the neck tail follows, the head's children and
    every vertex weight stay as they are. For rigs whose head joint sits on the neck joint (LDR-DWARF, CRE-ICE-CONSTRUCT):
    the head then turns around the skull base instead of the chest / beard.
blender -b --factory-startup -P tools/blender/u09_rig_head_fix.py -- <in.fbx> <out.fbx> twin
    Two-headed characters (LDR-OGRE): adds HeadL_twin / HeadR_twin (children of the humanoid Head) at the base of each head and moves
    the head weights above the shoulder hump onto them, split by side with a soft midline. Runtime: DungeonSovereign.Characters.MultiHeadRig.
Prints a JSON line with the joint positions before/after. The input file is never modified.
"""
import bpy
import json
import sys

import mathutils

argv = sys.argv[sys.argv.index('--') + 1:]
src, dst, mode = argv[0], argv[1], argv[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
mesh = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
HEAD, NECK = 'mixamorig:Head', 'mixamorig:Neck'
info = dict(src=src.replace('\\', '/').split('/')[-1], mode=mode)


def smooth(a, b, x):
    if b == a:
        return 1.0 if x >= b else 0.0
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


bpy.context.view_layer.objects.active = arm
mw = arm.matrix_world
inv = mw.inverted()
hb = arm.data.bones[HEAD]
head_w = mw @ hb.head_local
info['head_before'] = [round(c, 4) for c in head_w]

if mode == 'move':
    dz = float(argv[3])
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    h = eb[HEAD]
    kids = {c.name: (c.head.copy(), c.tail.copy()) for c in h.children}
    delta = inv.to_3x3() @ mathutils.Vector((0, 0, dz))
    h.head = h.head + delta
    if h.parent and h.parent.name == NECK:
        h.parent.tail = h.head.copy()
    for c in h.children:                       # children keep their positions (HeadTop_End, headfront)
        c.use_connect = False
        c.head, c.tail = kids[c.name]
    bpy.ops.object.mode_set(mode='OBJECT')
    info['head_after'] = [round(c, 4) for c in mw @ arm.data.bones[HEAD].head_local]

elif mode == 'twin':
    vg = mesh.vertex_groups.get(HEAD)
    if vg is None:
        raise SystemExit('no Head vertex group')
    mmw = mesh.matrix_world
    pts = []
    for v in mesh.data.vertices:
        w = next((g.weight for g in v.groups if g.group == vg.index), 0.0)
        if w > 0.0:
            pts.append((v.index, mmw @ v.co, w))
    hz = head_w.z
    bases = {}
    for side, sgn in (('L', -1), ('R', 1)):
        cl = [p for i, p, w in pts if w > 0.6 and p.z > hz + 0.05 and (p.x - head_w.x) * sgn > 0.04]
        if len(cl) < 50:
            raise SystemExit(f'head cluster {side} too small ({len(cl)})')
        zs = sorted(p.z for p in cl)
        cx = sum(p.x for p in cl) / len(cl)
        cy = sum(p.y for p in cl) / len(cl)
        bases[side] = mathutils.Vector((cx, cy, zs[len(zs) // 10]))
    info['heads'] = {k: [round(c, 4) for c in v] for k, v in bases.items()}
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    for side, b in bases.items():
        nb = eb.new(f'HeadL_twin' if side == 'L' else 'HeadR_twin')
        nb.head = inv @ b
        nb.tail = inv @ (b + mathutils.Vector((0, 0, 0.15)))
        nb.parent = eb[HEAD]
        nb.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    gL = mesh.vertex_groups.new(name='HeadL_twin')
    gR = mesh.vertex_groups.new(name='HeadR_twin')
    zlo = hz + 0.02
    moved = 0
    for i, p, w in pts:
        zb = min(bases['L'].z, bases['R'].z)
        hf = smooth(zlo, zb + 0.04, p.z)
        if hf <= 0:
            continue
        s = smooth(head_w.x - 0.04, head_w.x + 0.04, p.x)      # 0 = left head (negative x), 1 = right head
        wl, wr = w * hf * (1 - s), w * hf * s
        vg.add([i], w * (1 - hf), 'REPLACE')
        if wl > 1e-4:
            gL.add([i], wl, 'REPLACE')
        if wr > 1e-4:
            gR.add([i], wr, 'REPLACE')
        moved += 1
    info['verts_moved'] = moved
else:
    raise SystemExit('mode: move | twin')

bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_armature_deform_only=False, path_mode='STRIP')
info['out'] = dst.replace('\\', '/').split('/')[-1]
print('HEADFIX ' + json.dumps(info))

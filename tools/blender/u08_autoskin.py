"""U08I · skin a complete dressed character (a TRELLIS.2 mesh drawn over a race base body) to that body's Humanoid skeleton,
so the existing U03F clips can be tested on dressed characters before the new animation library arrives.

1. import the rigged base body, take its first-frame pose (the A-pose the hero references were drawn over) as the rest pose;
2. import the hero, scale it to the body height, feet centred like the body;
3. transfer vertex-group weights from the posed body surface (nearest face, interpolated), armature modifier on the hero;
4. export armature + hero (no animation; Unity retargets the Humanoid clips of the body).
Limits: one-piece meshes (capes, skirts) take the weights of the nearest leg; fingers follow the body hands only roughly.

usage: blender -b --factory-startup --python u08_autoskin.py -- <body SK.fbx> <hero SK.fbx> <out.fbx>
"""
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
body_p, hero_p, out_p = (Path(a).resolve() for a in argv[:3])
out_p.parent.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(body_p))
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
bodies = [o for o in bpy.context.scene.objects if o.type == 'MESH']
sc = bpy.context.scene
# Rest = first frame of the Idle clip (neutral stance). The importer leaves Attack active, whose first frame bends a knee on
# some bodies (HumanMale), which bound straight mesh legs to a bent skeleton.
idle = next((a for a in bpy.data.actions if a.name.startswith('Armature') and a.name.endswith('|Idle')), None)
if idle and arm.animation_data:
    arm.animation_data.action = idle
sc.frame_set(int(arm.animation_data.action.frame_range[0]) if arm.animation_data and arm.animation_data.action else 1)
bpy.context.view_layer.update()

# Body: bake the current pose into a plain weight-source mesh (evaluated copy keeps the vertex groups).
src = max(bodies, key=lambda o: len(o.data.vertices))
dg = bpy.context.evaluated_depsgraph_get()
me = bpy.data.meshes.new_from_object(src.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
wsrc = bpy.data.objects.new('WeightSource', me)
wsrc.matrix_world = src.matrix_world.copy()
sc.collection.objects.link(wsrc)
for g in src.vertex_groups:
    wsrc.vertex_groups.new(name=g.name)
for v_src, v_dst in zip(src.data.vertices, me.vertices):
    for ge in v_src.groups:
        wsrc.vertex_groups[src.vertex_groups[ge.group].name].add([v_dst.index], ge.weight, 'REPLACE')
for o in bodies:
    bpy.data.objects.remove(o, do_unlink=True)

# Current pose becomes the rest pose; animations are not exported.
arm.animation_data_clear()
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')

pts = [wsrc.matrix_world @ v.co for v in me.vertices]
blo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
bhi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
feet = [p for p in pts if p.z < blo.z + 0.03 * (bhi.z - blo.z)]
bfx, bfy = sum(p.x for p in feet) / len(feet), sum(p.y for p in feet) / len(feet)

before = set(bpy.context.scene.objects)
bpy.ops.import_scene.fbx(filepath=str(hero_p))
hero = next(o for o in set(bpy.context.scene.objects) - before if o.type == 'MESH')
for o in set(bpy.context.scene.objects) - before - {hero}:
    if o.type != 'MESH' and o is not hero.parent:
        pass
hero.parent = None
bpy.context.view_layer.update()
W = hero.matrix_world.copy()
for v in hero.data.vertices:
    v.co = W @ v.co
hero.matrix_world = Matrix.Identity(4)
hp = [v.co for v in hero.data.vertices]
hlo = Vector((min(p.x for p in hp), min(p.y for p in hp), min(p.z for p in hp)))
hhi = Vector((max(p.x for p in hp), max(p.y for p in hp), max(p.z for p in hp)))
hfeet = [p for p in hp if p.z < hlo.z + 0.03 * (hhi.z - hlo.z)]
hfx, hfy = sum(p.x for p in hfeet) / len(hfeet), sum(p.y for p in hfeet) / len(hfeet)
if '--keep-height' in argv:
    # The hero keeps its own height (an elf on a human skeleton): the skeleton and weight source are scaled to it instead.
    k = (hhi.z - hlo.z) / (bhi.z - blo.z)
    for o in (arm, wsrc):
        o.matrix_world = Matrix.Scale(k, 4) @ o.matrix_world
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    blo, bhi, bfx, bfy = blo * k, bhi * k, bfx * k, bfy * k
s = (bhi.z - blo.z) / (hhi.z - hlo.z)
for v in hero.data.vertices:
    v.co = Vector(((v.co.x - hfx) * s + bfx, (v.co.y - hfy) * s + bfy, (v.co.z - hlo.z) * s + blo.z))
hero.data.update()

if '--fit-legs' in argv:
    # The U03F bind pose stands with feet 0.26-0.39 x height apart (RACE_AUDIT_U08); the dressed meshes stand narrower.
    # Rotate each thigh about the hip in the frontal plane so the ankle sits over the hero's foot on that side, keep the foot
    # level, bake that into the weight source and make it the rest pose. Then weights and joints agree with the mesh.
    import math
    H = bhi.z - blo.z
    low = [v.co for v in hero.data.vertices if v.co.z < blo.z + 0.05 * H]
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='POSE')
    M = arm.matrix_world; Mi = M.inverted()
    pick = lambda key, side: next(pb for pb in arm.pose.bones if pb.name.lower() == (side + key).lower())
    fit = {}
    for side, sgn in (('Left', 1), ('Right', -1)):
        th, ft = pick('UpLeg', side), pick('Foot', side)
        hip, ank = M @ th.head, M @ ft.head
        sidepts = [p for p in low if (p.x - bfx) * sgn > 0.01]
        goal = abs(sum(p.x for p in sidepts) / len(sidepts) - bfx)
        goal = max(goal, abs(hip.x - bfx) * 0.9)
        dz = hip.z - ank.z
        ang = math.atan2(abs(ank.x - bfx) - abs(hip.x - bfx), dz) - math.atan2(goal - abs(hip.x - bfx), dz)
        Rw = Matrix.Translation(hip) @ Matrix.Rotation(sgn * ang, 4, 'Y') @ Matrix.Translation(-hip)
        th.matrix = Mi @ Rw @ M @ th.matrix
        bpy.context.view_layer.update()
        fh = M @ ft.head
        Rf = Matrix.Translation(fh) @ Matrix.Rotation(-sgn * ang, 4, 'Y') @ Matrix.Translation(-fh)
        ft.matrix = Mi @ Rf @ M @ ft.matrix
        bpy.context.view_layer.update()
        fit[side] = (round(abs(ank.x - bfx), 3), round(abs((M @ ft.head).x - bfx), 3), round(math.degrees(ang), 1))
    bpy.ops.object.mode_set(mode='OBJECT')
    am0 = wsrc.modifiers.new('Armature', 'ARMATURE'); am0.object = arm
    bpy.context.view_layer.objects.active = wsrc
    bpy.ops.object.modifier_apply(modifier=am0.name)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    print('FITLEGS ankle |x| before/after, degrees', fit)

for g in wsrc.vertex_groups:
    hero.vertex_groups.new(name=g.name)
dt = hero.modifiers.new('WeightsFromBody', 'DATA_TRANSFER')
dt.object = wsrc
dt.use_vert_data = True
dt.data_types_verts = {'VGROUP_WEIGHTS'}
dt.vert_mapping = 'POLYINTERP_NEAREST'
dt.layers_vgroup_select_src = 'ALL'
dt.layers_vgroup_select_dst = 'NAME'
bpy.context.view_layer.objects.active = hero
bpy.ops.object.modifier_apply(modifier=dt.name)
if '--skirt' in argv:
    # Long robes: cloth that hangs away from the legs follows the hips (blended towards the nearer thigh) instead of the
    # nearest shin/foot, so the panel between the legs does not stretch when a leg moves.
    from mathutils.geometry import intersect_point_line
    H = bhi.z - blo.z
    M = arm.matrix_world
    seg = {}
    for side in ('Left', 'Right'):
        a, k, f = (M @ arm.data.bones[side + n].head_local for n in ('UpLeg', 'Leg', 'Foot'))
        seg[side] = ((a, k), (k, f))
    hip_z = (M @ arm.data.bones['Hips'].head_local).z
    ank_z = (M @ arm.data.bones['LeftFoot'].head_local).z
    r = 0.045 * H
    gi = {g.name: g.index for g in hero.vertex_groups}
    def dist(p, s):
        c, t = intersect_point_line(p, *s)
        t = min(max(t, 0.0), 1.0)
        return (p - (s[0] + (s[1] - s[0]) * t)).length
    moved = 0
    for v in hero.data.vertices:
        p = v.co
        if not (ank_z < p.z < hip_z):
            continue
        d = min(dist(p, s) for side in seg for s in seg[side])
        t = min(max((d - r) / r, 0.0), 1.0)
        if t <= 0:
            continue
        sx = min(max((p.x - bfx) / (0.12 * H), -1.0), 1.0)
        target = {'Hips': 0.5, 'LeftUpLeg': 0.25 * (1 + sx), 'RightUpLeg': 0.25 * (1 - sx)}
        old = {hero.vertex_groups[g.group].name: g.weight for g in v.groups}
        new = {n: (1 - t) * old.get(n, 0.0) + t * target.get(n, 0.0) for n in set(old) | set(target)}
        for n, w in new.items():
            if w > 1e-4:
                hero.vertex_groups[gi[n]].add([v.index], w, 'REPLACE')
            elif n in old:
                hero.vertex_groups[gi[n]].remove([v.index])
        moved += 1
    print('SKIRT reweighted', moved)
am = hero.modifiers.new('Armature', 'ARMATURE')
am.object = arm
hero.parent = arm
hero.matrix_parent_inverse = arm.matrix_world.inverted()
bpy.data.objects.remove(wsrc, do_unlink=True)
for o in list(bpy.context.scene.objects):
    if o not in (arm, hero) and o.parent is None and o.type != 'ARMATURE':
        bpy.data.objects.remove(o, do_unlink=True)

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True); hero.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out_p), use_selection=True, axis_forward='Z', axis_up='Y', add_leaf_bones=False, bake_anim=False,
                         mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False, apply_scale_options='FBX_SCALE_ALL')
print('AUTOSKIN', hero.name, len(hero.data.vertices), 'groups', len(hero.vertex_groups), 'scale', round(s, 3), 'height', round(bhi.z - blo.z, 3))

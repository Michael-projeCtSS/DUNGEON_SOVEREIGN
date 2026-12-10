"""U09 · GLOBAL CHARACTER EQUIPMENT STANDARD · equipment geometry audit (Blender, read-only on the sources).

For every rigged character FBX (Meshy mixamo rigs and local rigs) it measures whether rigid equipment behaves like
metal under animation:
  head   head-region vertices (above the neck joint): share skinned 100 % to the head chain (rigid) vs blended with
         the neck / spine (the helmet bends with the neck); edge strain of the head region with the head turned and
         pitched (40 deg yaw, 25 deg pitch, 15 deg neck) -> a rigid helmet shows ~0 strain above the jaw line
  crown  same strain restricted to the upper head (above the head joint + 35 % of the head length): helmet / crown
  shoulder edge strain around each shoulder joint with the upper arm lowered 50 deg and raised 40 deg
           (pauldron plates that stretch like rubber)
  islands loose parts; parts mostly in the head region = headgear already separate
Writes <out>/<ID>/{rest_front,rest_q3,head_strain,shoulder_strain}.png and <out>/equipment_audit.json.

blender -b --factory-startup --python tools/blender/u09_equipment_audit.py -- <out dir> <fbx> [<fbx> ...]
"""
import bpy, bmesh, sys, os, json, math
from mathutils import Vector, Matrix, Quaternion

argv = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(argv[0]); FILES = argv[1:]
os.makedirs(OUT, exist_ok=True)

HEAD_CHAIN = ('head', 'headtop_end', 'headfront', 'headtop', 'jaw', 'eye')
STRAIN_BAD = 0.03


def bone(arm, key):
    for b in arm.data.bones:
        n = b.name.lower().split(':')[-1]
        if n == key: return b
    return None


def is_head_group(name):
    n = name.lower().split(':')[-1]
    return any(n.startswith(h) for h in HEAD_CHAIN)


def world_verts(obj, dg):
    ev = obj.evaluated_get(dg); me = ev.to_mesh()
    mw = obj.matrix_world
    pts = [mw @ v.co for v in me.vertices]
    ev.to_mesh_clear(); return pts


def rot_about(pb, arm, axis_world, ang):
    """Rotate a pose bone about a world axis through its head (armature space)."""
    mw = arm.matrix_world; inv = mw.inverted()
    head_w = mw @ pb.head
    ax = (inv.to_3x3() @ axis_world).normalized()
    hp = inv @ head_w
    R = Matrix.Translation(hp) @ Quaternion(ax, ang).to_matrix().to_4x4() @ Matrix.Translation(-hp)
    pb.matrix = R @ pb.matrix
    bpy.context.view_layer.update()


def strain(edges, a, b, sel):
    out = []
    for (i, j) in edges:
        if i in sel and j in sel:
            l0 = (a[i] - a[j]).length
            if l0 < 1e-6: continue
            out.append(abs((b[i] - b[j]).length / l0 - 1.0))
    out.sort()
    if not out: return {'edges': 0, 'p95': 0, 'max': 0, 'bad_share': 0}
    return {'edges': len(out), 'p95': round(out[int(len(out) * 0.95)], 4), 'max': round(out[-1], 4),
            'bad_share': round(sum(1 for s in out if s > STRAIN_BAD) / len(out), 4)}


def vert_strain(edges, a, b, n):
    vs = [0.0] * n
    for (i, j) in edges:
        l0 = (a[i] - a[j]).length
        if l0 < 1e-6: continue
        s = abs((b[i] - b[j]).length / l0 - 1.0)
        if s > vs[i]: vs[i] = s
        if s > vs[j]: vs[j] = s
    return vs


def set_colors(me, vals, scale):
    if 'audit' in me.color_attributes: me.color_attributes.remove(me.color_attributes['audit'])
    ca = me.color_attributes.new('audit', 'FLOAT_COLOR', 'POINT')
    for i, v in enumerate(vals):
        t = max(0.0, min(1.0, v / scale))
        ca.data[i].color = (t, 0.25 * (1 - t), 1 - t, 1)
    me.color_attributes.active_color = ca


def cam_render(path, target, direction, dist, color_type, res=640):
    sc = bpy.context.scene
    cam = bpy.data.objects.get('AuditCam')
    if cam is None:
        cam = bpy.data.objects.new('AuditCam', bpy.data.cameras.new('AuditCam')); sc.collection.objects.link(cam)
    cam.data.lens = 70
    loc = target + direction.normalized() * dist
    cam.location = loc
    cam.rotation_euler = (target - loc).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = color_type; sh.show_specular_highlight = False
    sc.render.resolution_x = res; sc.render.resolution_y = res
    sc.render.filepath = path; sc.render.image_settings.file_format = 'PNG'
    bpy.ops.render.render(write_still=True)


def audit(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    aid = os.path.splitext(os.path.basename(path))[0]
    od = os.path.join(OUT, aid); os.makedirs(od, exist_ok=True)
    arms = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and any(m.type == 'ARMATURE' for m in o.modifiers)]
    if not arms or not meshes: return {'id': aid, 'error': 'no armature / skinned mesh'}
    arm = arms[0]
    hb, nb = bone(arm, 'head'), bone(arm, 'neck')
    if hb is None or nb is None: return {'id': aid, 'error': 'no head / neck bone'}
    mw = arm.matrix_world
    head_j, neck_j, head_t = mw @ hb.head_local, mw @ nb.head_local, mw @ hb.tail_local
    head_len = max((head_t - head_j).length, 0.05)
    dg = bpy.context.evaluated_depsgraph_get()
    res = {'id': aid, 'meshes': len(meshes)}
    allv = 0; zmin = 1e9; zmax = -1e9
    for o in meshes:
        for v in world_verts(o, dg): zmin = min(zmin, v.z); zmax = max(zmax, v.z)
        allv += len(o.data.vertices)
    H = zmax - zmin; res['height_m'] = round(H, 3); res['verts'] = allv
    # the largest skinned mesh is the body (Meshy: one mesh)
    body = max(meshes, key=lambda o: len(o.data.vertices)); me = body.data
    rest = world_verts(body, dg)
    jaw_z = head_j.z - 0.10 * head_len
    up_z = head_j.z + 0.35 * head_len
    R = max(0.55 * H * 0.12, 0.18)
    axis = Vector((head_j.x, head_j.y, 0))
    head_sel = {i for i, p in enumerate(rest) if p.z > jaw_z and (Vector((p.x, p.y, 0)) - axis).length < R * 1.6}
    crown_sel = {i for i in head_sel if rest[i].z > up_z}
    # weights: share of the head chain
    gi = {g.index: g.name for g in body.vertex_groups}
    rigid = mixed = 0
    for i in head_sel:
        ws = [(gi.get(g.group, ''), g.weight) for g in me.vertices[i].groups if g.weight > 1e-4]
        tot = sum(w for _, w in ws) or 1.0
        hw = sum(w for n, w in ws if is_head_group(n)) / tot
        if hw >= 0.98: rigid += 1
        else: mixed += 1
    res['head_verts'] = len(head_sel); res['crown_verts'] = len(crown_sel)
    res['head_rigid_share'] = round(rigid / max(1, len(head_sel)), 4)
    # islands
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    seen = set(); islands = []
    for v in bm.verts:
        if v.index in seen: continue
        stack = [v]; comp = []
        seen.add(v.index)
        while stack:
            x = stack.pop(); comp.append(x.index)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen: seen.add(y.index); stack.append(y)
        islands.append(comp)
    edges = [(e.verts[0].index, e.verts[1].index) for e in bm.edges]; bm.free()
    big = [c for c in islands if len(c) >= 200]
    head_islands = [c for c in big if sum(1 for i in c if i in head_sel) > 0.7 * len(c) and len(c) < 0.5 * len(rest)]
    res['islands'] = len(islands); res['islands_200'] = len(big); res['head_islands'] = len(head_islands)
    # share of the crown covered by loose head-only parts (a helmet that is already its own shell)
    sep = set(i for c in head_islands for i in c)
    res['crown_separate_share'] = round(sum(1 for i in crown_sel if i in sep) / max(1, len(crown_sel)), 4)
    # ---- head turn test
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='POSE')
    pbh, pbn = arm.pose.bones[hb.name], arm.pose.bones[nb.name]
    rot_about(pbn, arm, Vector((0, 0, 1)), math.radians(15))
    rot_about(pbh, arm, Vector((0, 0, 1)), math.radians(40))
    rot_about(pbh, arm, Vector((1, 0, 0)), math.radians(25))
    dg = bpy.context.evaluated_depsgraph_get(); posed = world_verts(body, dg)
    res['head_strain'] = strain(edges, rest, posed, head_sel)
    res['crown_strain'] = strain(edges, rest, posed, crown_sel)
    vs = vert_strain([e for e in edges if e[0] in head_sel or e[1] in head_sel], rest, posed, len(rest))
    bpy.ops.object.mode_set(mode='OBJECT')
    hc = Vector((head_j.x, head_j.y, head_j.z + 0.45 * head_len))
    set_colors(me, vs, 0.10)
    cam_render(os.path.join(od, 'head_strain.png'), hc, Vector((0.6, -1, 0.15)), head_len * 7.5, 'VERTEX')
    # ---- shoulders: lower and raise both upper arms
    for o in (pbh, pbn): o.matrix_basis = Matrix.Identity(4)
    bpy.ops.object.mode_set(mode='POSE')
    sh = {}
    for side, sgn in (('left', 1), ('right', -1)):
        ab = bone(arm, side + 'arm')
        if ab is None: continue
        j = mw @ ab.head_local
        sel = {i for i, p in enumerate(rest) if (p - j).length < 0.20 * H / 1.8 and p.z > j.z - 0.06 * H / 1.8}
        pb = arm.pose.bones[ab.name]
        out = []
        for ang in (-50, 40):
            pb.matrix_basis = Matrix.Identity(4); bpy.context.view_layer.update()
            # rotate about the forward axis (-Y in Blender after the FBX import): arm down / up
            rot_about(pb, arm, Vector((0, 1, 0)), math.radians(ang * sgn))
            dg = bpy.context.evaluated_depsgraph_get(); p2 = world_verts(body, dg)
            out.append(strain(edges, rest, p2, sel))
            if ang == -50 and side == 'left':
                vs2 = vert_strain([e for e in edges if e[0] in sel or e[1] in sel], rest, p2, len(rest))
        pb.matrix_basis = Matrix.Identity(4)
        sh[side] = {'verts': len(sel), 'down50': out[0], 'up40': out[1]}
    res['shoulder_strain'] = sh
    bpy.ops.object.mode_set(mode='OBJECT')
    lj = mw @ bone(arm, 'leftarm').head_local if bone(arm, 'leftarm') else hc
    set_colors(me, vs2, 0.10)
    bpy.ops.object.mode_set(mode='POSE')
    pbl = arm.pose.bones[bone(arm, 'leftarm').name]; rot_about(pbl, arm, Vector((0, 1, 0)), math.radians(-50))
    bpy.ops.object.mode_set(mode='OBJECT')
    cam_render(os.path.join(od, 'shoulder_strain.png'), lj, Vector((1, -1, 0.4)), 0.55 * H, 'VERTEX')
    bpy.ops.object.mode_set(mode='POSE'); pbl.matrix_basis = Matrix.Identity(4); bpy.ops.object.mode_set(mode='OBJECT')
    # ---- rest renders with texture
    cam_render(os.path.join(od, 'rest_front.png'), hc, Vector((0, -1, 0.05)), head_len * 7.5, 'TEXTURE')
    cam_render(os.path.join(od, 'rest_q3.png'), hc, Vector((-0.8, -0.7, 0.1)), head_len * 7.5, 'TEXTURE')
    # ---- verdicts (thresholds documented in docs/CHARACTER_GEOMETRY_STANDARD.md, section EQ)
    cs, hs = res['crown_strain'], res['head_strain']
    res['head_verdict'] = ('SEPARATE_SHELL' if res['crown_separate_share'] > 0.6 else
                           'RIGID_FUSED' if cs['p95'] < 0.01 and res['head_rigid_share'] > 0.6 else 'DEFORMING_FUSED')
    worst = max((v[k]['p95'] for v in sh.values() for k in ('down50', 'up40')), default=0)
    res['shoulder_p95_max'] = round(worst, 4)
    return res


results = []
for f in FILES:
    try:
        r = audit(f)
    except Exception as e:  # keep going: one broken file must not stop the audit
        r = {'id': os.path.splitext(os.path.basename(f))[0], 'error': repr(e)}
    print('AUDIT', json.dumps(r))
    results.append(r)
with open(os.path.join(OUT, 'equipment_audit.json'), 'w', encoding='utf-8') as fh:
    json.dump(results, fh, indent=1)
print('DONE', len(results))

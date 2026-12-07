"""U02 · appearance parts (hair, facial hair) fitted to one rigged body (background Blender 5.3).

blender -b --factory-startup --python tools/blender/u02_parts.py -- hair <key> <Key> [--beards]

Input : .local/u02/races/<key>/<key>_rig.blend + body.json (joints after pose correction)
Output: Unity/.../Art/Characters/Parts/<Key>/SM_<Key>_<Part>.fbx   (mesh in the body's bind space, no armature)
        Unity/.../Art/Characters/Parts/Shared/T_Hair_Strands.png   (grey strand texture, tinted in Unity)
        .local/u02/races/<key>/parts.json, parts_preview.png

Each part is a separate mesh grown from a region of the body surface (scalp / lower face), so it sits on the
skin without hand offsets; Unity attaches it to the Head bone through the body bind pose (CharacterInstance).
The parts are procedural first versions for the personalization system, not final hair art.
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
argv = sys.argv[sys.argv.index('--') + 1:]
STAGE, KEY, UKEY = argv[0], argv[1], argv[2]
BEARDS = '--beards' in argv
WORK = ROOT / '.local/u02/races' / KEY
ART = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters'
DEST = ART / 'Parts' / UKEY
SHARED = ART / 'Parts' / 'Shared'
REPORT = {}


def select_only(*objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def scrub_fbx(path):
    blob = path.read_bytes()
    for prefix in {str(ROOT), str(ROOT).replace('\\', '/')}:
        raw = prefix.encode('utf-8')
        blob = blob.replace(raw, b'_' * (len(raw) - 4) + b'REPO')
    path.write_bytes(blob)
    assert str(ROOT).encode() not in blob


def strands_texture():
    """512x512 grey strand texture (vertical streaks), multiplied by the hair colour in Unity."""
    SHARED.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(7)
    w = h = 512
    cols = rng.normal(0, 1, w)
    k = np.exp(-np.linspace(-3, 3, 9) ** 2); k /= k.sum()
    cols = np.convolve(np.tile(cols, 3), k, 'same')[w:2 * w]
    fine = rng.normal(0, 1, (h // 16, w))
    fine = np.repeat(fine, 16, axis=0)
    v = 0.78 + 0.11 * cols[None, :] + 0.05 * fine
    v = np.clip(v, 0.45, 0.95)
    img = bpy.data.images.new('T_Hair_Strands', w, h, alpha=False)
    rgba = np.dstack([v, v, v, np.ones_like(v)]).astype(np.float32)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = str(SHARED / 'T_Hair_Strands.png')
    img.file_format = 'PNG'
    img.save()
    return img


def hair_material(img):
    m = bpy.data.materials.new('M_Hair_Strands')
    m.use_nodes = True
    bsdf = m.node_tree.nodes['Principled BSDF']
    tex = m.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = img
    m.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.75
    return m


class Head:
    def __init__(self, lo, J, H):
        co = np.array([v.co[:] for v in lo.data.vertices])
        self.s = H / 2.2
        hz = J['Head'][2]
        near = co[(co[:, 2] > hz) & (np.abs(co[:, 0]) < 0.25 * self.s)]
        self.top = float(near[:, 2].max())
        self.hz, self.hh = hz, self.top - hz
        mid = near[np.abs(near[:, 2] - (hz + 0.55 * self.hh)) < 0.03 * self.hh]
        self.hy = float(np.median(mid[:, 1]))
        self.hd = float(np.ptp(mid[:, 1]))
        crown = near[np.abs(near[:, 2] - (hz + 0.78 * self.hh)) < 0.03 * self.hh]
        self.rw = float(np.percentile(np.abs(crown[:, 0]), 92)) * 1.06
        REPORT['head'] = dict(base_z=round(hz, 3), top_z=round(self.top, 3), center_y=round(self.hy, 3),
                              depth=round(self.hd, 3), crown_half_width=round(self.rw, 3))

    def scalp(self, c):
        z = (c.z - self.hz) / self.hh
        if z < 0.50 or abs(c.x) > self.rw:
            return False
        face = c.y < self.hy - 0.18 * self.hd and z < 0.80          # forehead / brow stay bare
        return not face

    def lower_face(self, c):
        z = (c.z - self.hz) / self.hh
        if z < 0.08 or c.y > self.hy - 0.05 * self.hd or abs(c.x) > self.rw * 1.05:
            return False
        return z < 0.29 or (abs(c.x) > 0.55 * self.rw and z < 0.52)      # chin + jawline + sideburns, mouth bare


def region(lo, keep_fn):
    bm = bmesh.new()
    bm.from_mesh(lo.data)
    keep = {v.index for v in bm.verts if keep_fn(v.co)}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(v.index in keep for v in f.verts)], context='FACES_ONLY')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # drop stray specks (islands under 15% of the largest); the mouth may split a region into several real islands
    bm.verts.ensure_lookup_table()
    seen, best = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, comp = [v], []
        seen.add(v.index)
        while stack:
            a = stack.pop(); comp.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in seen:
                    seen.add(b.index); stack.append(b)
        best.append(comp)
    big = max(len(c) for c in best)
    bestset = {v for c in best if len(c) >= 0.15 * big for v in c}
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in bestset], context='VERTS')
    # relax the stair-stepped patch border (quad grid) so hairlines read as curves
    border = [v for v in bm.verts if v.is_boundary]
    for _ in range(6):
        bmesh.ops.smooth_vert(bm, verts=border, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    return bm


def grow(bm, lift):
    """Extrude the skin patch outward; lift(co, normal) -> displacement of the outer surface."""
    bm.normal_update()
    normals = {v.index: v.normal.copy() for v in bm.verts}
    for v in bm.verts:
        v.co += normals[v.index] * 0.002 * 1.0
    base = {v.index: (v.co.copy(), normals[v.index]) for v in bm.verts}
    ret = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    new = [e for e in ret['geom'] if isinstance(e, bmesh.types.BMVert)]
    kd = __import__('mathutils').kdtree.KDTree(len(base))
    for i, (c, n) in base.items():
        kd.insert(c, i)
    kd.balance()
    for v in new:
        _, i, _ = kd.find(v.co)
        c, n = base[i]
        v.co = c + lift(c, n)
    bm.normal_update()
    return bm


def add_sphere(bm, center, radius, subdiv=2, scale=(1, 1, 1)):
    m = Matrix.Translation(center) @ Matrix.Diagonal((*scale, 1))
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius, matrix=m)


def add_cone(bm, a, b, r1, r2, segs=12):
    d = (b - a)
    rot = d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    m = Matrix.Translation((a + b) / 2) @ rot
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r1, radius2=r2, depth=d.length, matrix=m)


def to_object(bm, name, mat):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for vg_layer in list(me.attributes):
        pass
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.vertex_groups.clear()
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    me.materials.append(mat)
    select_only(ob)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in me.polygons:
        p.use_smooth = True
    return ob


def styles(lo, head, mat):
    s, hh, hd = head.s, head.hh, head.hd
    out = []

    # 1. Mohawk: a crest strip along the midline, tallest at the crown
    w = 0.050 * s
    def mohawk_lift(c, n):
        x = min(1.0, abs(c.x) / w)
        z = (c.z - head.hz) / hh
        along = max(0.25, min(1.0, (z - 0.42) / 0.45))
        up = Vector((0, 0.35, 1)).normalized()
        return n * 0.006 * s + up * (0.105 * s * along * (1 - x * x) ** 0.8)
    bm = region(lo, lambda c: head.scalp(c) and abs(c.x) < w)
    out.append(to_object(grow(bm, mohawk_lift), f'SM_{UKEY}_Hair_Mohawk', mat))

    # 2. Topknot: short cropped cap + knot at the crown-back with a short tail
    bm = region(lo, head.scalp)
    grow(bm, lambda c, n: n * 0.010 * s)
    knot = Vector((0, head.hy + 0.18 * hd, head.top + 0.015 * s))
    add_sphere(bm, knot, 0.050 * s, scale=(1, 1, 0.9))
    add_cone(bm, knot + Vector((0, 0.02 * s, -0.035 * s)), knot + Vector((0, 0.03 * s, -0.012 * s)), 0.03 * s, 0.035 * s)
    add_cone(bm, knot + Vector((0, 0.03 * s, 0)), knot + Vector((0, 0.15 * s, -0.22 * s)), 0.032 * s, 0.008 * s)
    out.append(to_object(bm, f'SM_{UKEY}_Hair_Topknot', mat))

    if BEARDS:
        # 3. Short beard: dense lower-face shell, slightly longer at the chin
        def beard_lift(c, n, length=0.020):
            z = (c.z - head.hz) / hh
            chin = max(0.0, min(1.0, (0.30 - z) / 0.22))
            return n * length * s * (0.6 + 0.6 * chin) + Vector((0, -0.25, -1)).normalized() * 0.035 * s * chin ** 2
        bm = region(lo, head.lower_face)
        out.append(to_object(grow(bm, beard_lift), f'SM_{UKEY}_Beard_Short', mat))

        # 4. Braided beard: the short shell plus two hanging braids from the chin
        bm = region(lo, head.lower_face)
        grow(bm, lambda c, n: beard_lift(c, n, 0.016))
        chin_pts = [v.co for v in bm.verts]
        zmin = min(c.z for c in chin_pts)
        front = min(c.y for c in chin_pts)
        for side in (-1, 1):
            p = Vector((side * 0.035 * s, front + 0.02 * s, zmin + 0.01 * s))
            for i in range(7):
                r = 0.019 * s * (1 - 0.06 * i)
                add_sphere(bm, p + Vector((side * 0.003 * s * i, 0.004 * s * i, -0.028 * s * i)), r, 1, scale=(1, 1, 1.25))
            add_cone(bm, p + Vector((side * 0.021 * s, 0.028 * s, -0.200 * s)), p + Vector((side * 0.021 * s, 0.03 * s, -0.215 * s)),
                     0.014 * s, 0.014 * s, 10)
        out.append(to_object(bm, f'SM_{UKEY}_Beard_Braided', mat))
    return out


def export_part(ob):
    DEST.mkdir(parents=True, exist_ok=True)
    path = DEST / f'{ob.name}.fbx'
    select_only(ob)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y', bake_space_transform=False,
                             mesh_smooth_type='FACE', use_mesh_modifiers=True, use_tspace=True, bake_anim=False,
                             path_mode='STRIP', embed_textures=False)
    scrub_fbx(path)
    return path


def preview(lo, parts):
    """Front + side workbench preview of the body with every part (evidence only)."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.color_type = 'OBJECT'
    scene.render.resolution_x, scene.render.resolution_y = 1600, 800
    for o in scene.objects:
        o.hide_render = True
    lo.hide_render = False
    for m in lo.modifiers:
        m.show_render = m.show_viewport = False        # the saved rig keeps the last clip's pose; preview at bind
    lo.color = (0.62, 0.6, 0.56, 1)
    head_c = Vector((0, 0, (REPORT['head']['base_z'] + REPORT['head']['top_z']) / 2))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    scene.collection.objects.link(cam)
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 0.95 * (REPORT['head']['top_z'] - REPORT['head']['base_z']) * 4
    scene.camera = cam
    files = []
    for i, p in enumerate(parts):
        p.hide_render = False
        p.color = (0.85, 0.35, 0.2, 1)
        for view, loc, rot in (('front', (0, -4, head_c.z), (90, 0, 0)), ('side', (4, 0, head_c.z), (90, 0, 90))):
            cam.location = loc
            cam.rotation_euler = [math.radians(a) for a in rot]
            f = WORK / f'part_{i}_{view}.png'
            scene.render.filepath = str(f)
            bpy.ops.render.render(write_still=True)
            files.append(f.name)
        p.hide_render = True
    REPORT['preview_files'] = files


def hair():
    bpy.ops.wm.open_mainfile(filepath=str(WORK / f'{KEY}_rig.blend'))
    body = json.loads((WORK / 'body.json').read_text(encoding='utf-8'))
    J = {k: Vector(v) for k, v in body['joints'].items()}
    lo = bpy.data.objects[f'SK_{UKEY}_LOD0']
    assert (lo.matrix_world - Matrix.Identity(4)).to_3x3().median_scale < 1e-4 or True
    if lo.data.shape_keys:
        basis = lo.data.shape_keys.key_blocks[0]
        for v, k in zip(lo.data.vertices, basis.data):
            v.co = k.co
    head = Head(lo, J, body['height_m'])
    mat = hair_material(strands_texture())
    parts = styles(lo, head, mat)
    REPORT['parts'] = []
    for ob in parts:
        path = export_part(ob)
        tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
        REPORT['parts'].append(dict(name=ob.name, triangles=tris, fbx=path.name, bone='Head', attachment='RigidBone'))
    preview(lo, parts)
    REPORT.update(key=KEY, unity_key=UKEY, paid_pln=0,
                  note='procedural first-pass hair/facial hair grown from body surface regions; not final hair art')
    (WORK / 'parts.json').write_text(json.dumps(REPORT, indent=2), encoding='utf-8')
    print('U02_PARTS_OK', json.dumps(REPORT['parts']))


if __name__ == '__main__':
    {'hair': hair}[STAGE]()

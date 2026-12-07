"""U02 · fit generated equipment meshes to one rigged body (background Blender 5.3).

blender -b --factory-startup --python tools/blender/u02_items.py -- <key> <Key>

Input : .local/u02/items/<ID>/raw.glb (Pixal3D from the isolated item reference reports/U02/items/<ID>.png)
        .local/u02/races/<key>/<key>_rig.blend + body.json
Output: Unity/.../Art/Characters/Equipment/<ID>/SM_<ID>_<Key>[_R].fbx + T_<ID>_BaseColor.png / _MetallicSmoothness.png
        .local/u02/items/fit_<Key>.json, fit_<Key>_front.png / _side.png (evidence)

Every item stays a separate model. Rigid items are exported in the body's bind space without an armature and
attached to one bone in Unity; the chest piece gets weights transferred from the body and is exported with the
skeleton (Skinned). Items are decimated generator meshes (props), not retopologised.
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[2]
argv = sys.argv[sys.argv.index('--') + 1:]
KEY, UKEY = argv[0], argv[1]
WORK = ROOT / '.local/u02/races' / KEY
ITEMS = ROOT / '.local/u02/items'
ART = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Equipment'
REPORT = {'items': []}

# id: (kind, target tris)
SPEC = {
    'EQ-H2-CHEST-T1': ('chest', 5000),
    'EQ-H2-CHEST': ('chest', 6000),
    'EQ-H2-HELM': ('helm', 3500),
    'EQ-H2-SHOULDER': ('pauldron', 3000),
    'EQ-W1-AXE': ('axe', 2500),
    'EQ-W1-SHIELD': ('shield', 3000),
}


def select_only(*objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def co_of(o):
    a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)


def set_co(o, a):
    o.data.vertices.foreach_set('co', a.ravel()); o.data.update()


def scrub_fbx(path):
    blob = path.read_bytes()
    for prefix in {str(ROOT), str(ROOT).replace('\\', '/')}:
        raw = prefix.encode('utf-8')
        blob = blob.replace(raw, b'_' * (len(raw) - 4) + b'REPO')
    path.write_bytes(blob)
    assert str(ROOT).encode() not in blob


def load_item(item_id, tris):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(ITEMS / item_id / 'raw.glb'))
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    ob = max(meshes, key=lambda o: len(o.data.polygons))
    for o in new:
        if o is not ob:
            bpy.data.objects.remove(o, do_unlink=True)
    ob.parent = None
    ob.data.transform(ob.matrix_world); ob.matrix_world = Matrix.Identity(4)
    select_only(ob)
    cur = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if cur > tris:
        d = ob.modifiers.new('dec', 'DECIMATE'); d.ratio = tris / cur
        bpy.ops.object.modifier_apply(modifier=d.name)
    a = co_of(ob)
    a -= (a.max(0) + a.min(0)) / 2
    set_co(ob, a)
    ob.name = item_id
    return ob, cur


def textures(ob, item_id, dest):
    """glTF base colour + metallicRoughness -> Unity BaseColor and MetallicSmoothness (R metal, G AO=1, A smooth)."""
    mat = ob.active_material
    out = {}
    if mat is None or not mat.use_nodes:
        return out
    bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    def img_for(socket):
        links = bsdf.inputs[socket].links if bsdf else []
        node = links[0].from_node if links else None
        while node is not None and node.type != 'TEX_IMAGE':
            ins = [i for i in node.inputs if i.is_linked]
            node = ins[0].links[0].from_node if ins else None
        return node.image if node else None
    base = img_for('Base Color')
    if base is not None:
        base.filepath_raw = str(dest / f'T_{item_id}_BaseColor.png'); base.file_format = 'PNG'; base.save()
        out['base'] = base.size[:]
    mr = img_for('Metallic') or img_for('Roughness')
    if mr is not None:
        w, h = mr.size
        px = np.array(mr.pixels[:], dtype=np.float32).reshape(h, w, 4)
        ms = np.dstack([px[..., 2], np.ones((h, w)), np.zeros((h, w)), np.clip(1 - px[..., 1], 0, 0.75)]).astype(np.float32)
        img = bpy.data.images.new(f'T_{item_id}_MS', w, h, alpha=True)
        img.colorspace_settings.name = 'Non-Color'
        img.pixels.foreach_set(ms.ravel())
        img.filepath_raw = str(dest / f'T_{item_id}_MetallicSmoothness.png'); img.file_format = 'PNG'; img.save()
        out['metallic_mean'] = round(float(px[..., 2].mean()), 3)
        out['roughness_mean'] = round(float(px[..., 1].mean()), 3)
    return out


class Body:
    def __init__(self, lo, J, H):
        self.lo, self.J, self.H, self.s = lo, J, H, H / 2.2
        self.co = co_of(lo)
        bm = bmesh.new(); bm.from_mesh(lo.data); bm.normal_update()
        self.tree = BVHTree.FromBMesh(bm); bm.free()
        lm = json.loads((WORK / 'body.json').read_text(encoding='utf-8'))['landmarks']
        self.torso_w, self.crotch, self.thick = lm['torso_half_width'], lm['crotch_z'], lm['arm_thickness']

    def push_out(self, ob, offset, iters=2):
        """Move item vertices that lie inside / too close to the skin out along the surface normal."""
        a = co_of(ob)
        moved = 0
        for _ in range(iters):
            for i, p in enumerate(a):
                loc, n, _, dist = self.tree.find_nearest(Vector(p))
                if loc is None:
                    continue
                d = Vector(p) - loc
                side = d.dot(n)
                if side < offset:
                    a[i] = np.array(loc + n * offset); moved += 1
        set_co(ob, a)
        return moved


def fit_chest(ob, B):
    a = co_of(ob)
    m = (B.co[:, 2] > B.crotch + 0.04 * B.s) & (B.co[:, 2] < B.J['Neck'][2] + 0.02 * B.s) & (np.abs(B.co[:, 0]) < B.torso_w * 1.05)
    t = B.co[m]
    lo_, hi_ = t.min(0), t.max(0)
    # sleeves of the generated piece are cut at the torso side so the arms stay free
    w_item = np.ptp(a[:, 0])
    keep_x = 0.36 * w_item
    sx = 2 * B.torso_w * 1.12 / (2 * keep_x)
    sy = np.ptp(t[:, 1]) * 1.18 / np.ptp(a[:, 1])
    sz = (hi_[2] - lo_[2]) * 1.05 / np.ptp(a[:, 2])
    a = a * [sx, sy, sz]
    a += [0, (lo_[1] + hi_[1]) / 2 - (a[:, 1].max() + a[:, 1].min()) / 2, lo_[2] - a[:, 2].min()]
    set_co(ob, a)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if abs(v.co.x) > B.torso_w * 1.12], context='VERTS')
    bm.to_mesh(ob.data); bm.free()
    return B.push_out(ob, 0.018 * B.s)


def fit_helm(ob, B):
    a = co_of(ob)
    hz = B.J['Head'][2]
    near = B.co[(B.co[:, 2] > hz) & (np.abs(B.co[:, 0]) < 0.25 * B.s)]
    top = near[:, 2].max(); hh = top - hz
    crown = near[np.abs(near[:, 2] - (hz + 0.7 * hh)) < 0.03 * hh]
    head_w = np.percentile(np.abs(crown[:, 0]), 95) * 2
    mid = near[np.abs(near[:, 2] - (hz + 0.55 * hh)) < 0.03 * hh]
    # generated helmet: dome width measured at 60 % of its height (horns excluded)
    zr = (a[:, 2] - a[:, 2].min()) / np.ptp(a[:, 2])
    dome = a[np.abs(zr - 0.6) < 0.05]
    k = head_w * 1.22 / np.ptp(dome[:, 0])
    a *= k
    a += [0, np.median(mid[:, 1]) - np.median(a[:, 1]), top + 0.03 * B.s - np.percentile(a[:, 2], 97)]
    set_co(ob, a)
    return B.push_out(ob, 0.012 * B.s)


def fit_pauldron(ob, B):
    """The reference shows a whole upper harness; the left shoulder plate is cut out and used as one pauldron."""
    a = co_of(ob)
    w, h = np.ptp(a[:, 0]), np.ptp(a[:, 2])
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.x < 0.12 * w or v.co.z < a[:, 2].max() - 0.42 * h], context='VERTS')
    bm.to_mesh(ob.data); bm.free()
    a = co_of(ob)
    a -= (a.max(0) + a.min(0)) / 2
    k = B.thick * 1.9 / max(np.ptp(a[:, 0]), np.ptp(a[:, 1]))
    a *= k
    S = np.array(B.J['LeftArm'])
    a += S + [0.15 * B.thick, 0, 0.42 * B.thick]
    set_co(ob, a)
    return B.push_out(ob, 0.014 * B.s)


def fit_axe(ob, B):
    a = co_of(ob)
    a *= 0.78 * B.s / np.ptp(a[:, 2])
    top = a[:, 2] > a[:, 2].max() - 0.3 * np.ptp(a[:, 2])
    blade_x = np.sign(a[top, 0].mean() or 1)
    grip = np.array([0, 0, a[:, 2].min() + 0.22 * np.ptp(a[:, 2])])
    a -= grip
    R = Matrix.Rotation(math.radians(90), 3, 'X')                           # haft forward (-Y), head ahead of the fist
    R = Matrix.Rotation(math.radians(90 * blade_x), 3, 'Y') @ R                # blade edge down, out of the forearm
    a = np.array([R @ Vector(p) for p in a])
    hand = (np.array(B.J['RightHand']) + np.array(B.J['RightHandEnd'])) / 2
    a += hand + [0, 0, -0.01 * B.s]
    set_co(ob, a)
    return 0


def fit_shield(ob, B):
    a = co_of(ob)
    a *= 0.72 * B.s / max(np.ptp(a[:, 0]), np.ptp(a[:, 2]))
    a = np.array([Matrix.Rotation(math.radians(-90), 3, 'X') @ Vector(p) for p in a])   # face -Y -> +Z (back of forearm)
    a[:, 2] -= a[:, 2].min()
    fa = (np.array(B.J['LeftForeArm']) + np.array(B.J['LeftHand'])) / 2
    a += fa + [0, 0, 0.42 * B.thick]
    set_co(ob, a)
    return 0


FIT = dict(chest=fit_chest, helm=fit_helm, pauldron=fit_pauldron, axe=fit_axe, shield=fit_shield)


def export(objs, path, rig=None):
    select_only(*objs, *( [rig] if rig else []))
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'ARMATURE', 'MESH'} if rig else {'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y',
                             bake_space_transform=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
                             use_armature_deform_only=True, armature_nodetype='NULL', mesh_smooth_type='FACE',
                             use_mesh_modifiers=False, use_tspace=True, bake_anim=False, path_mode='STRIP', embed_textures=False)
    scrub_fbx(path)


def main():
    bpy.ops.wm.open_mainfile(filepath=str(WORK / f'{KEY}_rig.blend'))
    body = json.loads((WORK / 'body.json').read_text(encoding='utf-8'))
    J = {k: Vector(v) for k, v in body['joints'].items()}
    rig = bpy.data.objects['Armature']
    lo = bpy.data.objects[f'SK_{UKEY}_LOD0']
    for pb in rig.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    if rig.animation_data:
        rig.animation_data.action = None
    if lo.data.shape_keys:
        for v, k in zip(lo.data.vertices, lo.data.shape_keys.key_blocks[0].data):
            v.co = k.co
    B = Body(lo, J, body['height_m'])
    fitted = []
    for item_id, (kind, tris) in SPEC.items():
        if not (ITEMS / item_id / 'raw.glb').exists():
            REPORT['items'].append(dict(id=item_id, status='missing raw.glb')); continue
        dest = ART / item_id; dest.mkdir(parents=True, exist_ok=True)
        ob, src_tris = load_item(item_id, tris)
        tex = textures(ob, item_id, dest)
        moved = FIT[kind](ob, B)
        for p in ob.data.polygons:
            p.use_smooth = True
        row = dict(id=item_id, kind=kind, source_triangles=src_tris,
                   triangles=sum(len(p.vertices) - 2 for p in ob.data.polygons), pushed_vertices=int(moved), textures=tex)
        if kind == 'chest':
            ob.name = f'SM_{item_id}_{UKEY}'
            select_only(ob)
            dt = ob.modifiers.new('w', 'DATA_TRANSFER'); dt.object = lo
            dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
            bpy.ops.object.datalayout_transfer(modifier=dt.name)
            bpy.ops.object.modifier_apply(modifier=dt.name)
            ob.parent = rig
            am = ob.modifiers.new('Armature', 'ARMATURE'); am.object = rig
            export([ob], dest / f'{ob.name}.fbx', rig)
            row.update(attachment='Skinned', fbx=f'{ob.name}.fbx', weights='transferred from body LOD0 (nearest face)')
        else:
            ob.name = f'SM_{item_id}_{UKEY}'
            export([ob], dest / f'{ob.name}.fbx')
            row.update(attachment='RigidBone', fbx=f'{ob.name}.fbx')
            if kind == 'pauldron':
                r = ob.copy(); r.data = ob.data.copy(); r.name = f'SM_{item_id}_{UKEY}_R'
                bpy.context.scene.collection.objects.link(r)
                r.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); r.data.flip_normals()
                export([r], dest / f'{r.name}.fbx')
                row['mirrored_fbx'] = f'{r.name}.fbx'; fitted.append(r)
        fitted.append(ob)
        REPORT['items'].append(row)
    evidence(lo, fitted)
    (ITEMS / f'fit_{UKEY}.json').write_text(json.dumps(REPORT, indent=2), encoding='utf-8')
    print('U02_ITEMS_OK', json.dumps([(r['id'], r.get('attachment'), r.get('triangles')) for r in REPORT['items']]))


def evidence(lo, objs):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x, scene.render.resolution_y = 1000, 1100
    for m in lo.modifiers:
        m.show_render = m.show_viewport = False
    for o in scene.objects:
        o.hide_render = o not in objs and o is not lo
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam)
    cam.data.type = 'ORTHO'
    H = max(v.co.z for v in lo.data.vertices)
    cam.data.ortho_scale = H * 1.25
    scene.camera = cam
    for view, loc, rot in (('front', (0, -6, H / 2), (90, 0, 0)), ('side', (6, 0, H / 2), (90, 0, 90))):
        cam.location = loc; cam.rotation_euler = [math.radians(x) for x in rot]
        scene.render.filepath = str(ITEMS / f'fit_{UKEY}_{view}.png')
        bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()

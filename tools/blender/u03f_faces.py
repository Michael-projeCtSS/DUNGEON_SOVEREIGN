"""U03F · do the procedural face variants change facial anatomy locally or just deform the whole head?

blender -b <rig.blend> --python tools/blender/u03f_faces.py -- <Key> <out_dir>

For every Face_* shape key on SK_<Key>_LOD0: displacement per vertex vs Basis, split into head regions (vertices above
the Neck joint; regions by position relative to the head's bounding box: upper/brow, mid/nose+cheeks, lower/jaw+chin,
back of the skull, ears = lateral outliers) and the body below the neck. Reports max and mean displacement in mm,
share of head vertices moved by more than 1 mm and the share of the total displacement that lands in the target
region of the shape (locality). Renders the head front + 3/4 for Standard and each variant at weight 1.0.
"""
import bpy, json, math, sys
from pathlib import Path
import numpy as np

argv = sys.argv[sys.argv.index('--') + 1:]
KEY, OUT = argv[0], Path(argv[1]); OUT.mkdir(parents=True, exist_ok=True)
sc = bpy.context.scene
rig = bpy.data.objects['Armature']; rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.matrix_basis.identity()
body = bpy.data.objects[f'SK_{KEY}_LOD0']
keys = body.data.shape_keys
assert keys is not None, 'no shape keys'
basis = np.array([v.co[:] for v in keys.key_blocks['Basis'].data])
neck = float((rig.matrix_world @ rig.data.bones['Neck'].head_local).z)
head = basis[:, 2] > neck
hp = basis[head]
x0, x1 = np.percentile(hp[:, 0], [3, 97]); y0, y1 = np.percentile(hp[:, 1], [2, 98]); z0, z1 = hp[:, 2].min(), hp[:, 2].max()
wx = 0.5 * (x1 - x0); hz = z1 - z0; dy = y1 - y0
reg = np.full(len(basis), 'body', dtype=object)
yn = (basis[:, 1] - y0) / max(dy, 1e-6); zn = (basis[:, 2] - z0) / max(hz, 1e-6)
for i in np.where(head)[0]:
    if abs(basis[i, 0]) > 0.75 * wx + abs(0.5 * (x0 + x1)):
        reg[i] = 'ears/side'
    elif yn[i] > 0.6:
        reg[i] = 'back of skull'
    elif zn[i] > 0.62:
        reg[i] = 'brow/upper'
    elif zn[i] > 0.38:
        reg[i] = 'mid (nose, cheeks)'
    else:
        reg[i] = 'lower (jaw, chin)'
TARGET = {'Face_JawWide': 'lower (jaw, chin)', 'Face_ChinStrong': 'lower (jaw, chin)', 'Face_BrowHeavy': 'brow/upper',
          'Face_NoseBroad': 'mid (nose, cheeks)', 'Face_CheekGaunt': 'mid (nose, cheeks)'}
names = [k.name for k in keys.key_blocks if k.name.startswith('Face_')]
rep = dict(key=KEY, neck_z=round(neck, 3), head_vertices=int(head.sum()), head_height_m=round(float(hz), 3), shapes={})
for n in names:
    d = np.linalg.norm(np.array([v.co[:] for v in keys.key_blocks[n].data]) - basis, axis=1)
    tot = d.sum() or 1.0
    per = {}
    for r in ('brow/upper', 'mid (nose, cheeks)', 'lower (jaw, chin)', 'back of skull', 'ears/side', 'body'):
        m = reg == r
        if m.any():
            per[r] = dict(max_mm=round(float(d[m].max() * 1000), 1), share_of_total=round(float(d[m].sum() / tot), 3))
    rep['shapes'][n] = dict(max_mm=round(float(d.max() * 1000), 1),
                            max_rel_head=round(float(d.max() / hz), 3),
                            head_moved_gt1mm=round(float((d[head] > 0.001).mean()), 3),
                            target=TARGET.get(n), locality=round(float(d[reg == TARGET.get(n)].sum() / tot), 3) if TARGET.get(n) else None,
                            regions=per)
# renders
for o in sc.objects:
    o.hide_render = o is not body
sc.render.engine = 'BLENDER_EEVEE'; sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg is None:
    bg = w.node_tree.nodes.new('ShaderNodeBackground'); wo = w.node_tree.nodes.new('ShaderNodeOutputWorld'); w.node_tree.links.new(bg.outputs[0], wo.inputs[0])
bg.inputs[0].default_value = (0.35, 0.35, 0.37, 1)
for i, rot in enumerate(((50, 0, 30), (60, 0, 160), (30, 0, -100))):
    ld = bpy.data.lights.new(f's{i}', 'SUN'); ld.energy = (3.0, 1.5, 1.0)[i]
    lo = bpy.data.objects.new(f's{i}', ld); sc.collection.objects.link(lo); lo.rotation_euler = [math.radians(a) for a in rot]
sc.render.resolution_x = sc.render.resolution_y = 420
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
cx = float(0.5 * (x0 + x1)); cz = float(z0 + 0.5 * hz); s = float(max(hz, 2 * wx) * 1.35)
for k in keys.key_blocks:
    k.value = 0.0
for n in ['Standard'] + names:
    for k in keys.key_blocks:
        k.value = 1.0 if k.name == n else 0.0
    for view, (loc, rz) in {'front': ((cx, -6, cz), 0), 'q34': ((cx + 4.2, -4.2, cz), 45)}.items():
        cam.location = loc; cam.rotation_euler = (math.radians(90), 0, math.radians(rz)); cam.data.ortho_scale = s
        sc.render.filepath = str(OUT / f'{KEY}_{n}_{view}.png'); bpy.ops.render.render(write_still=True)
(OUT / f'{KEY}_faces.json').write_text(json.dumps(rep, indent=1), encoding='utf-8')
print('FACES_OK', json.dumps({n: (v['max_mm'], v['locality'], v['head_moved_gt1mm']) for n, v in rep['shapes'].items()}))

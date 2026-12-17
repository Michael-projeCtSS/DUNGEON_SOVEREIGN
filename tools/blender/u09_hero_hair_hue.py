"""CP056 hero hair split by albedo hue (Kesh: blue-black hair fused with a purple-black hood in one Meshy mesh).

u09_hero_hair.py separates red/brown hair by an RGB rule; Kesh's hair and hood are both near black, but the bake keeps
their hue apart (hair ~0.5-0.7 blue, hood/cowl ~0.8-1.0 purple). Faces above cfg hair_hue.zmin with value < vmax and hue
inside [h0, h1] are hair; a majority filter over edge neighbours (2 passes) and an island-area threshold remove stray
texels; the bulk is then grown through dark low-saturation neighbours that touch >= 2 hair faces (shadowed strand sides).

Result (same contract as u09_hero_hair.py):
 - SK_<P>_HAIR: copy of the hair faces lifted hair_hue.lift along the vertex normals, own object, same UVs/material,
   weights copied, Armature modifier -> a separate, swappable mesh;
 - the body keeps the painted scalp under it (no holes); its hair faces get material slot 1 (<mat>_SCALP, same texture)
   so the hood and the scalp are separate topology regions for later work.
A classification preview (hair red, hood blue, rest grey) is rendered next to the output.

blender -b --factory-startup --python tools/blender/u09_hero_hair_hue.py -- <in.blend> <out.blend> <albedo png> <cfg json>
"""
import bpy, bmesh, sys, os, json, colorsys, numpy as np
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
src, dst, alb, cfgp = a
CFG = json.load(open(cfgp, encoding='utf-8')); P = CFG['prefix']; HR = CFG['hair_hue']
bpy.ops.wm.open_mainfile(filepath=src)
body = bpy.data.objects[CFG['head']]; mw = body.matrix_world
img = bpy.data.images.load(alb); W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
bm = bmesh.new(); bm.from_mesh(body.data); bm.faces.ensure_lookup_table(); uvl = bm.loops.layers.uv.active

def hsv(f):
    # mean of the corner texels and the centre (thin strands straddle two colours)
    pts = [l[uvl].uv for l in f.loops] + [sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)]
    rgb = np.mean([px[min(H - 1, int(u.y * H)), min(W - 1, int(u.x * W)), :3] for u in pts], axis=0)
    return colorsys.rgb_to_hsv(*[float(c) for c in rgb])
cls = {}
for f in bm.faces:
    c = mw @ f.calc_center_median()
    if c.z < HR['zmin']: continue
    h, s, v = hsv(f)
    if v < HR['vmax'] and HR['h0'] <= h <= HR['h1']: cls[f] = 'hair'
    elif v < HR['vmax'] and (h >= HR['hood_h0'] or h <= HR['hood_h1']): cls[f] = 'hood'
hair = {f for f, k in cls.items() if k == 'hair'}
for _ in range(2):              # majority filter over edge neighbours
    nxt = set()
    for f in set(hair) | {n for f in hair for e in f.edges for n in e.link_faces}:
        nb = [n for e in f.edges for n in e.link_faces if n is not f]
        k = sum(1 for n in nb if n in hair)
        if (f in hair and k >= 1) or (f not in hair and cls.get(f) != 'hood' and k >= 2 and f in cls): nxt.add(f)
    hair = nxt
# islands: drop the small ones (stray texels on the face / cowl)
left = set(hair); islands = []
while left:
    st = [left.pop()]; g = {st[0]}
    while st:
        f = st.pop()
        for e in f.edges:
            for n in e.link_faces:
                if n in left: left.discard(n); g.add(n); st.append(n)
    islands.append(g)
keep = [g for g in islands if sum(f.calc_area() for f in g) >= HR.get('min_island', 4e-5)]
hair = set().union(*keep) if keep else set()
# grow through dark, unsaturated neighbours (shadowed strand sides) that touch >= 2 hair faces
for _ in range(HR.get('grow', 3)):
    add = set()
    for f in hair:
        for e in f.edges:
            for n in e.link_faces:
                if n in hair or n in add or cls.get(n) == 'hood' or (mw @ n.calc_center_median()).z < HR['zmin']: continue
                h, s, v = hsv(n)
                if v < HR['vmax'] * 0.7 and s < 0.35 and sum(1 for e2 in n.edges for m in e2.link_faces if m is not n and m in hair) >= 2: add.add(n)
    if not add: break
    hair |= add
rep = {'hair_faces': len(hair), 'hood_faces': sum(1 for k in cls.values() if k == 'hood'), 'islands': len(islands), 'islands_kept': len(keep),
       'hair_area_cm2': round(sum(f.calc_area() for f in hair) * 1e4, 1)}

# --- hair object -------------------------------------------------------------------------------------------------------
hb = bmesh.new(); vmap = {}
dfm_src = bm.verts.layers.deform.active; dfm = hb.verts.layers.deform.verify(); huv = hb.loops.layers.uv.new('UVMap')
bm.normal_update()
for f in hair:
    vs = []
    for v in f.verts:
        if v not in vmap:
            nv = hb.verts.new(v.co + v.normal * HR['lift'])
            if dfm_src: nv[dfm] = v[dfm_src]
            vmap[v] = nv
        vs.append(vmap[v])
    try:
        nf = hb.faces.new(vs); nf.smooth = True
        for l, ol in zip(nf.loops, f.loops): l[huv].uv = ol[uvl].uv
    except ValueError: pass
hme = bpy.data.meshes.new(f'SK_{P}_HAIR'); hb.to_mesh(hme); hb.free()
ho = bpy.data.objects.new(f'SK_{P}_HAIR', hme); bpy.context.scene.collection.objects.link(ho)
for vg in body.vertex_groups: ho.vertex_groups.new(name=vg.name)
for m in body.data.materials: hme.materials.append(m)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
ho.parent = arm; ho.matrix_parent_inverse = body.matrix_parent_inverse.copy(); ho.matrix_world = body.matrix_world
ho.modifiers.new('Armature', 'ARMATURE').object = arm
rep['hair_verts'] = len(hme.vertices)

# --- body: scalp material slot ------------------------------------------------------------------------------------------
base = body.data.materials[0]
scalp = base.copy(); scalp.name = base.name + '_SCALP'; body.data.materials.append(scalp)
si = len(body.data.materials) - 1
bm.faces.index_update(); hood_idx = {f.index for f, k in cls.items() if k == 'hood'}
for f in hair: f.material_index = si
bm.to_mesh(body.data); bm.free(); body.data.update()
bpy.ops.wm.save_as_mainfile(filepath=dst)

# --- classification preview ---------------------------------------------------------------------------------------------
sc = bpy.context.scene; sc.render.engine = 'BLENDER_WORKBENCH'; sc.render.resolution_x = sc.render.resolution_y = 520
sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'
ho.hide_render = True
cm = body.data.color_attributes.new('cls', 'BYTE_COLOR', 'CORNER')
hair_idx = {p.index for p in body.data.polygons if p.material_index == si}
for p in body.data.polygons:
    col = (0.85, 0.15, 0.1, 1) if p.index in hair_idx else (0.2, 0.35, 0.9, 1) if p.index in hood_idx else (0.6, 0.6, 0.6, 1)
    for li in p.loop_indices: cm.data[li].color = col
body.data.color_attributes.active_color = cm
cam = bpy.data.cameras.new('c'); cam.lens = 70; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
tgt = Vector((0, 0, CFG['zc'] - 0.02))
for name, off in {'front': (0, -1.0, 0.1), 'side': (1.0, 0, 0.1), 'back': (0, 1.0, 0.15), 'q34': (-0.7, -0.7, 0.15)}.items():
    co.location = tgt + Vector(off); co.rotation_euler = (tgt - co.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(os.path.dirname(dst), f'hair_cls_{name}.png'); bpy.ops.render.render(write_still=True)
json.dump(rep, open(os.path.join(os.path.dirname(dst), 'hair_report.json'), 'w'), indent=1)
print('HAIR', json.dumps(rep))

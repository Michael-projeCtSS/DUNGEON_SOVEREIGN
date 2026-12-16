"""Hero face texture clean-up after the eye pass (CP049): the painted eyes stay in the albedo; where the new lids do not
cover them (outer corners), white sclera texels showed as shards. Inside the UV area of the head faces within RADIUS of
the eye centres, bright unsaturated texels (painted sclera / catch lights) are replaced by the surrounding skin
(iterative masked blur inpainting). blender -b --factory-startup --python tools/blender/u09_hero_face_tex.py --
<face .blend> <albedo png> <out png> <cfg json>"""
import bpy, sys, os, json, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
blend, src, outp, cfgp = a
CFG = json.load(open(cfgp, encoding='utf-8'))
bpy.ops.wm.open_mainfile(filepath=blend)
head = bpy.data.objects[CFG['head']]
img = bpy.data.images.load(src); W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); im = px.reshape(H, W, 4).copy()
R = CFG.get('tex_clean_r', 0.03)
eyes = [Vector((CFG['eyes'][k], CFG['cy'], CFG['zc'])) for k in ('L', 'R')]
me = head.data; uvl = me.uv_layers.active.data; mw = head.matrix_world
area = np.zeros((H, W), bool)
me.calc_loop_triangles()
for t in me.loop_triangles:
    c = mw @ Vector(sum((me.vertices[i].co for i in t.vertices), Vector()) / 3)
    if c.y > CFG['cy'] or min((c - e).length for e in eyes) > R: continue
    P = np.array([uvl[l].uv[:] for l in t.loops]) * [W, H]
    x0, y0 = np.floor(P.min(0)).astype(int); x1, y1 = np.ceil(P.max(0)).astype(int)
    x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, W - 1), min(y1, H - 1)
    if x1 < x0 or y1 < y0: continue
    X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
    (ax, ay), (bx, by), (cx, cy) = P; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(den) < 1e-9: continue
    w1 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / den; w2 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / den
    area[y0:y1 + 1, x0:x1 + 1] |= (w1 >= -.05) & (w2 >= -.05) & (1 - w1 - w2 >= -.05)
rgb = im[..., :3]; mx = rgb.max(-1); mn = rgb.min(-1)
bad = area & (mx > CFG.get('tex_white', 0.55)) & ((mx - mn) < 0.16)
# grow the mask by 2 px (anti-aliased edges of the painted white)
for _ in range(2):
    g = bad.copy(); g[1:] |= bad[:-1]; g[:-1] |= bad[1:]; g[:, 1:] |= bad[:, :-1]; g[:, :-1] |= bad[:, 1:]; bad = g & area
known = ~bad
acc = rgb * known[..., None]; wgt = known.astype(np.float32)
def box(x, r):
    for ax_ in (0, 1):
        c = np.cumsum(np.pad(x, [(r + 1, r) if i == ax_ else (0, 0) for i in range(x.ndim)], mode='edge'), axis=ax_)
        x = (np.take(c, range(2 * r + 1, c.shape[ax_]), axis=ax_) - np.take(c, range(0, c.shape[ax_] - 2 * r - 1), axis=ax_)) / (2 * r + 1)
    return x
fill = rgb.copy(); r = 2
for it in range(12):
    s_ = box(acc, r); w_ = box(wgt, r)
    est = s_ / np.maximum(w_, 1e-6)[..., None]
    upd = bad & (w_ > 1e-3)
    fill[upd] = est[upd]
    r = min(r * 2, 64)
rgb[bad] = fill[bad]
im[..., :3] = rgb
o = bpy.data.images.new('clean', W, H, alpha=True); o.pixels.foreach_set(im.ravel()); o.filepath_raw = outp; o.file_format = 'PNG'; o.save()
print('FACETEX cleaned texels', int(bad.sum()), 'area', int(area.sum()))

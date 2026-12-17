"""CP056 warm skin grade for a hero albedo (Alda: the pale pink-grey skin, hue ~0.04 sat ~0.3, reads lilac under the
game's cool ambient). Only skin texels change:
  region  - UV area of the body faces above cfg skin_warm.zmin (head, ears, neck) and of the extra spheres (x, y, z, r);
  colour  - hue <= h_max or >= h_wrap, saturation s_min..s_max (red hair is more saturated, the cream robe has hue ~0.12),
            value >= v_min;
the mask is feathered (box blur, `feather` px) and the grade is: RGB * gain, then saturation * sat_gain.
Writes <out png> and a before/after swatch json.

blender -b --factory-startup --python tools/blender/u09_hero_skin_warm.py -- <body .blend> <albedo png> <out png> <cfg json>
"""
import bpy, bmesh, sys, os, json, numpy as np
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
blend, src, outp, cfgp = a
CFG = json.load(open(cfgp, encoding='utf-8')); SW = CFG['skin_warm']
bpy.ops.wm.open_mainfile(filepath=blend)
body = bpy.data.objects[CFG['head']]; mw = body.matrix_world
img = bpy.data.images.load(src); W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); im = px.reshape(H, W, 4).copy()
rgb = im[..., :3]

region = np.zeros((H, W), bool)
bm = bmesh.new(); bm.from_mesh(body.data); uvl = bm.loops.layers.uv.active
extra = [(Vector(e[:3]), e[3]) for e in SW.get('spheres', [])]
for f in bm.faces:
    c = mw @ f.calc_center_median()
    if not (c.z > SW['zmin'] or any((c - p).length < r for p, r in extra)): continue
    P = np.array([l[uvl].uv[:] for l in f.loops]) * [W, H]
    for t in range(1, len(P) - 1):                      # fan triangulation of the face in UV space
        T = P[[0, t, t + 1]]
        x0, y0 = np.floor(T.min(0)).astype(int); x1, y1 = np.ceil(T.max(0)).astype(int)
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, W - 1), min(y1, H - 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        (ax, ay), (bx, by), (cx, cy) = T; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9: continue
        w1 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / den; w2 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / den
        region[y0:y1 + 1, x0:x1 + 1] |= (w1 >= -.02) & (w2 >= -.02) & (1 - w1 - w2 >= -.02)
bm.free()

mx = rgb.max(-1); mn = rgb.min(-1); v = mx; s = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
r_, g_, b_ = rgb[..., 0], rgb[..., 1], rgb[..., 2]
d = np.maximum(mx - mn, 1e-6)
h = np.where(mx == r_, ((g_ - b_) / d) % 6, np.where(mx == g_, (b_ - r_) / d + 2, (r_ - g_) / d + 4)) / 6.0
skin = region & ((h <= SW['h_max']) | (h >= SW['h_wrap'])) & (s >= SW['s_min']) & (s <= SW['s_max']) & (v >= SW['v_min'])

def box(x, r):
    for ax_ in (0, 1):
        c = np.cumsum(np.pad(x, [(r + 1, r) if i == ax_ else (0, 0) for i in range(x.ndim)], mode='edge'), axis=ax_)
        x = (np.take(c, range(2 * r + 1, c.shape[ax_]), axis=ax_) - np.take(c, range(0, c.shape[ax_] - 2 * r - 1), axis=ax_)) / (2 * r + 1)
    return x
m = box(skin.astype(np.float32), SW.get('feather', 3)) * region          # never bleeds outside the head/neck UV area
graded = rgb * np.array(SW['gain'], np.float32)
lum = graded @ np.array([0.299, 0.587, 0.114], np.float32)
graded = np.clip(lum[..., None] + (graded - lum[..., None]) * SW['sat_gain'], 0, 1)
before = rgb[skin].mean(0) if skin.any() else np.zeros(3)
rgb[...] = rgb * (1 - m[..., None]) + graded * m[..., None]
after = rgb[skin].mean(0) if skin.any() else np.zeros(3)
im[..., :3] = rgb
o = bpy.data.images.new('warm', W, H, alpha=True); o.pixels.foreach_set(im.ravel()); o.filepath_raw = outp; o.file_format = 'PNG'; o.save()
rep = {'region_texels': int(region.sum()), 'skin_texels': int(skin.sum()), 'mean_rgb_before': [round(float(x), 3) for x in before],
       'mean_rgb_after': [round(float(x), 3) for x in after], 'grade': {k: SW[k] for k in ('gain', 'sat_gain')}}
json.dump(rep, open(os.path.splitext(outp)[0] + '_report.json', 'w'), indent=1)
print('SKINWARM', json.dumps(rep))

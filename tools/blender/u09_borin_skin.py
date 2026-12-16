"""Borin v3 · warm skin texture set (headless Blender for numpy; no new geometry). The TANK-B head albedo is pink-grey and
its Unity material renders with smoothness 1 (grey glossy plastic). Output, for the reconstruction only:
  T_BORIN_SKIN_BaseColor.png  - skin-hued pixels (pink/grey; not cloth, not hair) recoloured to a warm weathered tan
                                 (luminance kept), low-frequency redness (blood flow) + pore-scale value noise
  T_BORIN_SKIN_MetallicSmoothness.png - metallic 0, smoothness ~0.30 skin / 0.18 hair and cloth (URP _Smoothness 1)
blender -b --factory-startup --python tools/blender/u09_borin_skin.py -- <T_HERO_TANK_B_BODY_BaseColor.png> <out dir>"""
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; src, out = a[0], a[1]; os.makedirs(out, exist_ok=True)
BLEND = a[2] if len(a) > 2 else None   # face .blend: skin = UV area of SK_BORIN_HEAD_B minus the beard UV area
img = bpy.data.images.load(src); W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); im = px.reshape(H, W, 4)[..., :3].copy()   # sRGB values
def box(x, r):
    if r < 1: return x
    for ax in (0, 1):
        c = np.cumsum(np.pad(x, [(r + 1, r) if i == ax else (0, 0) for i in range(x.ndim)], mode='edge'), axis=ax)
        x = (np.take(c, range(2 * r + 1, c.shape[ax]), axis=ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), axis=ax)) / (2 * r + 1)
    return x
def blur(x, r): return box(box(box(x, r), r), r)
r_, g_, b_ = im[..., 0], im[..., 1], im[..., 2]
lum = 0.299 * r_ + 0.587 * g_ + 0.114 * b_
def raster(obj, size):
    m = np.zeros((size, size), np.float32); me = obj.data; uv = me.uv_layers.active.data
    me.calc_loop_triangles()
    for t in me.loop_triangles:
        P = np.array([uv[l].uv[:] for l in t.loops], np.float32) * size
        x0, y0 = np.floor(P.min(0)).astype(int); x1, y1 = np.ceil(P.max(0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, size - 1), min(y1, size - 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        (ax, ay), (bx, by), (cx, cy) = P; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9: continue
        w1 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / den; w2 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / den
        ins = (w1 >= -.02) & (w2 >= -.02) & (1 - w1 - w2 >= -.02)
        m[y0:y1 + 1, x0:x1 + 1] = np.maximum(m[y0:y1 + 1, x0:x1 + 1], ins)
    return m
if BLEND:
    with bpy.data.libraries.load(BLEND) as (src_, dst_): dst_.objects = [n for n in src_.objects if n in ('SK_BORIN_HEAD_B', 'SK_BORIN_BEARD_B')]
    S = 512; head_m = raster(bpy.data.objects['SK_BORIN_HEAD_B'], S) - raster(bpy.data.objects['SK_BORIN_BEARD_B'], S)
    area = np.kron(np.clip(head_m, 0, 1), np.ones((H // S, W // S), np.float32))
else:
    area = np.clip((r_ - g_ - 0.025) / 0.04, 0, 1)
skin = area * np.clip((lum - 0.24) / 0.08, 0, 1) * np.clip((0.88 - lum) / 0.06, 0, 1)   # not brows/painted hair, not highlights
print('SKIN area', round(float(area.mean()), 3))
skin = blur(skin, 2)
rng = np.random.default_rng(7)
def noise(scale, rad):
    n = rng.random((H // scale + 1, W // scale + 1)).astype(np.float32)
    n = np.kron(n, np.ones((scale, scale), np.float32))[:H, :W]; n = blur(n, rad)
    return (n - n.mean()) / (n.std() + 1e-6)
low = noise(64, 24); pores = noise(2, 1)
warm = np.array([1.00, 0.74, 0.58], np.float32); red = np.array([1.00, 0.62, 0.52], np.float32)
tone = warm + (red - warm) * np.clip(0.35 + 0.25 * low, 0, 1)[..., None]
skin_col = np.clip(lum[..., None] * 1.2 * tone * (1 + 0.035 * pores[..., None]), 0, 1)
res = im * (1 - skin[..., None]) + skin_col * skin[..., None]
def save(arr4, name, colorspace):
    o = bpy.data.images.new(name, W, H, alpha=True); o.colorspace_settings.name = colorspace
    o.pixels.foreach_set(arr4.astype(np.float32).ravel()); o.filepath_raw = os.path.join(out, name + '.png'); o.file_format = 'PNG'; o.save()
save(np.dstack([res, np.ones((H, W), np.float32)]), 'T_BORIN_SKIN_BaseColor', 'sRGB')
sm = np.clip(0.18 + 0.12 * skin + 0.02 * pores * skin, 0, 1)
save(np.dstack([np.zeros((H, W, 3), np.float32), sm]), 'T_BORIN_SKIN_MetallicSmoothness', 'Non-Color')
print('SKIN coverage', round(float(skin.mean()), 3))

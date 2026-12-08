"""U03 FINAL · fit the generator camera for the projection bake (ComfyUI embedded python: numpy, scipy, PIL).

python tools/local_ai/u03f_fit.py <mesh.npz> <mask.png> <out.json>
mesh.npz (from u03f_project.py --dump): world vertices V (n,3) and triangles F (m,3). Pinhole camera on -Y looking +Y:
    u = cu + f * x / (D + y),   v = cv - f * z / (D + y)
Initial values from the bounding boxes (D = 20 m, near-orthographic), then Nelder-Mead on 1 - IoU between the rasterised
front silhouette and the reference figure mask (half resolution), D bounded to [1.5, 60] m. Writes cu, cv, f, D, IoU.
"""
import json, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.optimize import minimize

d = np.load(sys.argv[1]); V, F = d['V'], d['F']
mask = np.asarray(Image.open(sys.argv[2]).convert('L')) > 128
H, W = mask.shape
k = 0.5
small = np.asarray(Image.fromarray(mask).resize((int(W * k), int(H * k)), Image.NEAREST))
ys, xs = np.nonzero(mask)
lo, hi = V.min(0), V.max(0)


def proj(p):
    cu, cv, f, D = p
    z = D + V[:, 1]
    return cu + f * V[:, 0] / z, cv - f * V[:, 2] / z


def sil(p):
    u, v = proj(p)
    im = Image.new('L', small.shape[::-1], 0)
    dr = ImageDraw.Draw(im)
    pts = np.stack([u * k, v * k], 1)
    for t in F:
        dr.polygon([tuple(pts[t[0]]), tuple(pts[t[1]]), tuple(pts[t[2]])], fill=255)
    return np.asarray(im) > 0


def loss(p):
    if not (1.5 <= p[3] <= 60):
        return 2.0
    s = sil(p)
    return 1 - (s & small).sum() / max(1, (s | small).sum())


D0 = 20.0
f0 = (ys.max() - ys.min()) / (hi[2] - lo[2]) * D0
cu0 = (xs.min() + xs.max()) / 2 - f0 * (lo[0] + hi[0]) / 2 / D0
cv0 = (ys.min() + ys.max()) / 2 + f0 * (lo[2] + hi[2]) / 2 / D0
p0 = np.array([cu0, cv0, f0, D0])
best = None
for Dstart in (3.0, 8.0, 20.0):
    s0 = p0.copy(); s0[3] = Dstart; s0[2] = f0 * Dstart / D0
    r = minimize(loss, s0, method='Nelder-Mead', options=dict(maxiter=400, xatol=0.05, fatol=1e-5,
                 initial_simplex=[s0, s0 + [6, 0, 0, 0], s0 + [0, 6, 0, 0], s0 * [1, 1, 1.03, 1], s0 * [1, 1, 1, 1.4]]))
    if best is None or r.fun < best.fun:
        best = r
cu, cv, f, D = best.x
rep = dict(cu=float(cu), cv=float(cv), f=float(f), D=float(D), iou=round(1 - float(best.fun), 4),
           iou_init=round(1 - float(loss(p0)), 4))
open(sys.argv[3], 'w').write(json.dumps(rep, indent=1))
print('FIT', rep)

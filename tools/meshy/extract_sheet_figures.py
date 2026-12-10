"""Extract single character views (front / back) from GD 2x2 T-pose reference sheets.

Each sheet holds four panels; every panel shows one character as a large front view
and a smaller back view on a smooth grey gradient, with a caption bar at the bottom.
The script fits the background per panel (robust quadratic), segments figures,
keeps the two largest components (front = larger), paints everything else with the
fitted background and writes upscaled crops for image-to-3D.

Run with an interpreter that has numpy + scipy + PIL, e.g. the ComfyUI embedded python:
  python extract_sheet_figures.py <sheet.png> <out_dir> <ID_TL> <ID_TR> <ID_BL> <ID_BR>
Use '-' for an empty panel.
"""
import json, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi


def fit_bg(a, mask):
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w]
    x = xx[mask].astype(np.float64) / w
    y = yy[mask].astype(np.float64) / h
    A = np.stack([np.ones_like(x), x, y, x * x, y * y, x * y], 1)
    X = np.stack([np.ones(h * w), (xx / w).ravel(), (yy / h).ravel(), ((xx / w) ** 2).ravel(),
                  ((yy / h) ** 2).ravel(), ((xx / w) * (yy / h)).ravel()], 1)
    bg = np.zeros_like(a)
    for c in range(3):
        coef, *_ = np.linalg.lstsq(A, a[..., c][mask], rcond=None)
        bg[..., c] = (X @ coef).reshape(h, w)
    return bg


def segment(panel):
    a = panel.astype(np.float64)
    h, w, _ = a.shape
    mask = np.ones((h, w), bool)
    for _ in range(4):
        bg = fit_bg(a, mask)
        d = np.abs(a - bg).sum(2)
        mask = d < 14
    sat = a.max(2) - a.min(2)
    fg = (d > 22) | (sat > 28)
    fg = ndi.binary_opening(fg, iterations=1)
    fg = ndi.binary_closing(fg, iterations=3)
    fg = ndi.binary_fill_holes(fg)
    lab, n = ndi.label(fg)
    sizes = ndi.sum(fg, lab, range(1, n + 1))
    order = np.argsort(sizes)[::-1]
    comps = [(int(i + 1), float(sizes[i])) for i in order[:6]]
    return bg, lab, comps


def crop_save(panel, bg, lab, keep, path, scale=2, margin=0.06, size_to=None):
    m = np.isin(lab, keep)
    m = ndi.binary_dilation(m, iterations=2)
    ys, xs = np.where(m)
    y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
    out = np.where(m[..., None], panel.astype(np.float64), bg)
    hh, ww = y1 - y0, x1 - x0
    side = int(max(hh, ww) * (1 + 2 * margin))
    cy, cx = (y0 + y1) // 2, (x0 + x1) // 2
    canvas = np.empty((side, side, 3))
    canvas[:] = np.median(bg.reshape(-1, 3), 0)
    sy0, sx0 = cy - side // 2, cx - side // 2
    ty0, tx0 = max(0, sy0), max(0, sx0)
    ty1, tx1 = min(out.shape[0], sy0 + side), min(out.shape[1], sx0 + side)
    canvas[ty0 - sy0:ty1 - sy0, tx0 - sx0:tx1 - sx0] = out[ty0:ty1, tx0:tx1]
    # outside the panel, keep the neutral fill (no other figures)
    im = Image.fromarray(np.clip(canvas, 0, 255).astype(np.uint8))
    target = size_to or side * scale
    im = im.resize((target, target), Image.LANCZOS)
    im.save(path)
    return {"bbox": [int(x0), int(y0), int(x1), int(y1)], "side": side, "out": target}


def main():
    sheet, out_dir, ids = sys.argv[1], sys.argv[2], sys.argv[3:7]
    os.makedirs(out_dir, exist_ok=True)
    im = np.array(Image.open(sheet).convert("RGB"))
    H, W, _ = im.shape
    # panel layout for 1448x1086 sheets; captions start ~88% of panel height
    pw, ph = W // 2, H // 2
    report = {}
    for k, pid in enumerate(ids):
        if pid == "-":
            continue
        px, py = (k % 2) * pw, (k // 2) * ph
        panel = im[py + 12:py + int(ph * 0.82), px + 14:px + pw - 10]
        bg, lab, comps = segment(panel)
        big = [c for c in comps if c[1] > 2000]
        # front = largest; back = largest component whose centroid is right of the front's
        front = big[0][0]
        cxf = ndi.center_of_mass(lab == front)[1]
        back = None
        for cid, s in big[1:]:
            if ndi.center_of_mass(lab == cid)[1] > cxf + 60:
                back = cid
                break
        # small detached parts (crown tips, tusks) near the front bbox belong to front
        keepf = [front] + [cid for cid, s in comps[1:] if cid != back and s > 30
                           and abs(ndi.center_of_mass(lab == cid)[1] - cxf) < 120]
        r = {"front": crop_save(panel, bg, lab, keepf, os.path.join(out_dir, f"{pid}_FRONT.png"), size_to=1024)}
        if back:
            r["back"] = crop_save(panel, bg, lab, [back], os.path.join(out_dir, f"{pid}_BACK.png"), size_to=1024)
        r["components"] = comps
        report[pid] = r
    print(json.dumps(report))


if __name__ == "__main__":
    main()

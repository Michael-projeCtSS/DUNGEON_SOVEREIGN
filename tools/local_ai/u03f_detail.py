"""U03 FINAL · detail meter for references and renders (ComfyUI embedded python: PIL, numpy, scipy).

python tools/local_ai/u03f_detail.py <png> [<png> ...] [--json out.json]
For every image: figure mask (pixels differing from the corner backdrop), crop to the figure, resize to 1024 px height,
then report the figure height in source pixels and the high-frequency energy inside the figure:
  hf = mean |I - gaussian(I, 1.5)| on luminance (0-255), i.e. fine detail that survives at the same on-screen size.
Same metric, same normalisation for every stage, so stages of one character can be compared directly.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage


def measure(path):
    im = np.asarray(Image.open(path).convert('RGB')).astype(float)
    corners = np.concatenate([im[:8, :8].reshape(-1, 3), im[:8, -8:].reshape(-1, 3), im[-8:, :8].reshape(-1, 3), im[-8:, -8:].reshape(-1, 3)])
    bg = np.median(corners, 0)
    mask = np.abs(im - bg).max(2) > 18
    mask = ndimage.binary_opening(mask, iterations=2)
    lab, n = ndimage.label(mask)
    if n == 0:
        return dict(file=str(path), figure_px=0, hf=0.0)
    sizes = ndimage.sum(mask, lab, range(1, n + 1))
    keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > 0.02 * sizes.max()])
    ys, xs = np.nonzero(keep)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    fig_h = int(y1 - y0)
    s = 1024 / fig_h
    crop = Image.fromarray(im[y0:y1, x0:x1].astype(np.uint8)).resize((max(1, int((x1 - x0) * s)), 1024), Image.Resampling.LANCZOS)
    m = Image.fromarray((keep[y0:y1, x0:x1] * 255).astype(np.uint8)).resize(crop.size, Image.Resampling.NEAREST)
    lum = np.asarray(crop.convert('L')).astype(float)
    m = ndimage.binary_erosion(np.asarray(m) > 128, iterations=4)
    hf = np.abs(lum - ndimage.gaussian_filter(lum, 1.5))[m].mean()
    return dict(file=str(path), figure_px=fig_h, hf=round(float(hf), 2))


if __name__ == '__main__':
    args = sys.argv[1:]
    out = None
    if '--json' in args:
        i = args.index('--json'); out = args[i + 1]; args = args[:i] + args[i + 2:]
    rows = [measure(a) for a in args]
    for r in rows:
        print(f"{r['hf']:7.2f}  fig {r['figure_px']:5d}px  {Path(r['file']).as_posix()}")
    if out:
        Path(out).write_text(json.dumps(rows, indent=1), encoding='utf-8')

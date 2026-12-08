"""U07A · apply the approved DS2 deviations to FLUX images by a deterministic colour edit (no generation).

FLUX Schnell img2img keeps C's red tabard and gold cord at every strength that still preserves the identity, so the
approved changes are applied as a recolour: red/maroon cloth -> midnight navy, gold/yellow cord and trim -> silver.
Pixels outside those hue ranges are untouched. Output: <name>_RC.png next to the source, plus a mask preview.

python tools/art/u07_ds_recolor.py reports/U07/concepts/ds_ref/DS3-FINAL_s2.png [...]
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def recolor(path: Path):
    im = Image.open(path).convert('RGB')
    hsv = np.asarray(im.convert('HSV')).astype(np.float32)
    h, s, v = hsv[..., 0] * 360 / 255, hsv[..., 1] / 255, hsv[..., 2] / 255
    red = ((h < 18) | (h > 300)) & (s > 0.30) & (v > 0.06)
    gold = (h >= 28) & (h <= 62) & (s > 0.30) & (v > 0.10)
    out = hsv.copy()
    out[..., 0] = np.where(red, 222 * 255 / 360, out[..., 0])
    out[..., 1] = np.where(red, np.clip(s * 0.70, 0, 1) * 255, np.where(gold, s * 0.10 * 255, out[..., 1]))
    out[..., 2] = np.where(red, v * 0.55 * 255, np.where(gold, np.clip(v * 0.95, 0, 1) * 255, out[..., 2]))
    res = Image.fromarray(out.astype(np.uint8), 'HSV').convert('RGB')
    dst = path.with_name(path.stem + '_RC.png'); res.save(dst)
    mask = np.zeros((*red.shape, 3), np.uint8); mask[red] = (220, 40, 40); mask[gold] = (230, 200, 40)
    Image.fromarray(mask).save(path.with_name(path.stem + '_RCmask.png'))
    print(dst.name, f'red {red.mean() * 100:.1f}%  gold {gold.mean() * 100:.1f}%')


if __name__ == '__main__':
    for a in sys.argv[1:]:
        recolor(Path(a))

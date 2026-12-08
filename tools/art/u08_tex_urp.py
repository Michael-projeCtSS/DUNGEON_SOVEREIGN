"""U08 · TRELLIS/Pixal3D glTF textures -> URP Lit maps with material separation.

The generator packs occlusion (R), a CONSTANT roughness (G) and metallic (B). A single roughness on the whole model is why
U02-U07 metal looked like plastic. Here smoothness is rebuilt per material zone:
  metal (B high): smoothness 0.62 +- edge wear and micro scratches derived from the albedo high-pass;
  cloth/leather (B low): smoothness 0.18-0.30 from albedo luminance.
Run with a python that has numpy + PIL:
  python u08_tex_urp.py <base.png> <orm.png> <normal.png> <out_dir> <Name> [--metal_smooth 0.62] [--cloth_smooth 0.22]
Writes T_<Name>_BaseColor.png, T_<Name>_MetallicSmoothness.png (R metal, A smoothness), T_<Name>_Occlusion.png, T_<Name>_Normal.png.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

a = sys.argv[1:]
base, orm, nrm, out, name = Image.open(a[0]).convert('RGB'), Image.open(a[1]).convert('RGB'), Image.open(a[2]).convert('RGB'), Path(a[3]), a[4]
opt = {a[i][2:]: float(a[i + 1]) for i in range(5, len(a) - 1, 2)}
MS, CS = opt.get('metal_smooth', 0.52), opt.get('cloth_smooth', 0.22)
EMIT = opt.get('emit', 1.0)
out.mkdir(parents=True, exist_ok=True)

b = np.asarray(base, dtype=np.float32) / 255
o = np.asarray(orm, dtype=np.float32) / 255
lum = b @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
metal = np.clip((o[..., 2] - 0.35) / 0.3, 0, 1)
blur = np.asarray(Image.fromarray((lum * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), dtype=np.float32) / 255
hp = np.clip((lum - blur) * 4, -1, 1)                   # bright scratches / edges -> polished, dark pits -> rougher
metal_s = np.clip(MS + 0.25 * hp + 0.10 * (lum - 0.25), 0.25, 0.9)
cloth_s = np.clip(CS + 0.15 * (lum - 0.2), 0.08, 0.4)
smooth = metal * metal_s + (1 - metal) * cloth_s
ms = np.dstack([metal, metal, metal, smooth])
Image.fromarray((ms * 255).astype(np.uint8), 'RGBA').save(out / f'T_{name}_MetallicSmoothness.png')
occ = o[..., 0]
Image.fromarray((np.dstack([occ, occ, occ]) * 255).astype(np.uint8)).save(out / f'T_{name}_Occlusion.png')
base.save(out / f'T_{name}_BaseColor.png')
# emission: saturated bright ice-blue pixels (eyes, crystals, runes) of the painted albedo
hsv = np.asarray(base.convert('HSV'), dtype=np.float32) / 255
hue, sat, val = hsv[..., 0] * 360, hsv[..., 1], hsv[..., 2]
glow = np.clip((sat - 0.45) / 0.25, 0, 1) * np.clip((val - 0.55) / 0.2, 0, 1) * ((hue > 175) & (hue < 215))
glow = np.asarray(Image.fromarray((glow * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), dtype=np.float32) / 255
em = b * glow[..., None] * EMIT
Image.fromarray((np.clip(em, 0, 1) * 255).astype(np.uint8)).save(out / f'T_{name}_Emission.png')
print('emissive fraction', round(float((glow > 0.3).mean()), 4))
nrm.save(out / f'T_{name}_Normal.png')
print('metal fraction', round(float(metal.mean()), 3), 'smoothness mean', round(float(smooth.mean()), 3))

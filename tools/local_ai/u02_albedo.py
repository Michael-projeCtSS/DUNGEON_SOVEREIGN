"""U02 · albedo calibration, generator-artefact repair and skin tone variants (texture swaps, not models).

<ComfyUI python> tools/local_ai/u02_albedo.py <UnityKey> <race_key> <skin_hue_min> <skin_hue_max> [repair bands...]
  repair band: name:hmin:hmax:smin   e.g. teal:150:215:0.15 red:340:28:0.35  (hue degrees, wraps around 360)
Input : Bodies/<Key>/T_<Key>_BaseColor_Raw.png (Cycles bake) and .local/u02/races/<race_key>/input.png (neutral front)
Output: T_<Key>_BaseColor.png (calibrated + repaired), T_<Key>_BaseColor_Clay.png, _Ash.png, .local/.../albedo.json
Calibration: soft-knee lightness gain toward the painted front (85 % of the gap, gain <= 2.2), hue kept, mild saturation.
Repair: texels in the listed hue bands (back colours the generator invented, glove colour) take the skin hue.
"""
import json
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
key, race, smin_h, smax_h = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
bands = [b.split(':') for b in sys.argv[5:]]
folder = ROOT / f'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Bodies/{key}'
work = ROOT / '.local/u02/races' / race
src = Image.open(folder / f'T_{key}_BaseColor_Raw.png').convert('RGBA')
rgba = np.asarray(src, dtype=np.float32) / 255
rgb, alpha = rgba[..., :3], rgba[..., 3]
valid = alpha > 0.5
W = np.array([0.2126, 0.7152, 0.0722])


def hsv(img):
    return np.asarray(Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).convert('HSV'), dtype=np.float32) / 255


def from_hsv(h):
    return np.asarray(Image.fromarray((np.clip(h, 0, 1) * 255).astype(np.uint8), 'HSV').convert('RGB'), dtype=np.float32) / 255


def stats(pix):
    lum = pix @ W
    mx, mn = pix.max(-1), pix.min(-1)
    sat = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
    return float(lum.mean()), float(sat.mean())


def in_band(h_deg, lo, hi):
    return (h_deg >= lo) & (h_deg <= hi) if lo <= hi else (h_deg >= lo) | (h_deg <= hi)


ref = np.asarray(Image.open(work / 'input.png').convert('RGB'), dtype=np.float32) / 255
bg = np.median(np.concatenate([ref[:12, :12].reshape(-1, 3), ref[:12, -12:].reshape(-1, 3)]), 0)
fg = ref.reshape(-1, 3)[np.linalg.norm(ref.reshape(-1, 3) - bg, axis=1) > 0.16]
l_ref, s_ref = stats(fg)
l_raw, s_raw = stats(rgb[valid])

# 1. repair invented colours -> skin hue (value kept, saturation pulled to the skin median)
H = hsv(rgb)
hdeg = H[..., 0] * 360
skin = valid & in_band(hdeg, smin_h, smax_h) & (H[..., 1] > 0.18)
skin_h, skin_s = np.median(H[..., 0][skin]), np.median(H[..., 1][skin])
# the painted front decides the skin hue: shift baked skin texels onto the concept's median skin hue
RH = hsv(ref.reshape(1, -1, 3)).reshape(-1, 3)
rmask = (np.linalg.norm(ref.reshape(-1, 3) - bg, axis=1) > 0.16) & in_band(RH[:, 0] * 360, smin_h, smax_h) & (RH[:, 1] > 0.18)
ref_h, ref_s = float(np.median(RH[rmask, 0])), float(np.median(RH[rmask, 1]))
H[..., 0] = np.where(skin, (H[..., 0] + (ref_h - skin_h)) % 1.0, H[..., 0])
H[..., 1] = np.where(skin, np.clip(H[..., 1] * (ref_s / max(skin_s, 1e-3)), 0, 1), H[..., 1])
tex_skin_h = skin_h
skin_h, skin_s = ref_h, ref_s
repaired = {}
for name, lo, hi, sat_min in bands:
    m = valid & in_band(hdeg, float(lo), float(hi)) & (H[..., 1] > float(sat_min))
    m = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)), dtype=np.float32) / 255 > 0.5
    H[..., 0][m] = skin_h
    H[..., 1][m] = skin_s * 0.95
    repaired[name] = round(float(m[valid].mean()), 4)
rep = from_hsv(H)

# 2. soft-knee lightness gain (hue kept): L' = gL / (1 + (g-1)L)
g_full = np.clip(l_ref / max(l_raw, 1e-3), 1.0, 3.0)
g = float(np.clip(1 + 0.85 * (g_full - 1), 1.0, 2.2))
lum = np.maximum(rep @ W, 1e-4)[..., None]
lum2 = g * lum / (1 + (g - 1) * lum)
out = np.clip(rep * (lum2 / lum), 0, 1)
over = out.max(-1, keepdims=True)
out = np.where(over > 0.98, out / over * 0.98, out)          # no channel clipping -> no hue shift to yellow
s_scale = float(np.clip(1 + 0.6 * (s_ref / max(stats(out[valid])[1], 1e-3) - 1), 0.85, 1.25))
l = (out @ W)[..., None]
out = np.clip(l + (out - l) * s_scale, 0, 1)
out = np.where(valid[..., None], out, rgb)
l_new, s_new = stats(out[valid])


def save(img, name):
    Image.fromarray(np.concatenate([(img * 255).astype(np.uint8), (alpha[..., None] * 255).astype(np.uint8)], -1), 'RGBA').save(folder / name)


save(out, f'T_{key}_BaseColor.png')
# 3. tones: rotate only the skin texels around the measured skin hue
Hc = hsv(out)
hc = Hc[..., 0] * 360
mask = (valid & in_band(hc, smin_h, smax_h) & (Hc[..., 1] > 0.15)).astype(np.float32)
mask = np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)), dtype=np.float32) / 255
tones = {}
for name, hue, ss, vs in (('Clay', 22, 0.8, 0.95), ('Ash', 210, 0.25, 1.08)):
    T = Hc.copy()
    T[..., 0] = ((hc - skin_h * 360 + hue) % 360) / 360
    T[..., 1] = np.clip(Hc[..., 1] * ss, 0, 1)
    T[..., 2] = np.clip(Hc[..., 2] * vs, 0, 1)
    t = from_hsv(T)
    save(out * (1 - mask[..., None]) + t * mask[..., None], f'T_{key}_BaseColor_{name}.png')
    tones[name] = dict(hue=hue, saturation=ss, value=vs)
rec = dict(key=key, reference=dict(lum=round(l_ref, 3), sat=round(s_ref, 3)), raw=dict(lum=round(l_raw, 3), sat=round(s_raw, 3)),
           corrected=dict(lum=round(l_new, 3), sat=round(s_new, 3)), gain=round(g, 3), saturation_scale=round(s_scale, 3),
           skin_hue_deg=round(float(skin_h * 360), 1), baked_skin_hue_deg=round(float(tex_skin_h * 360), 1), skin_share=round(float(skin[valid].mean()), 3), repaired_share=repaired, tones=tones)
(work / 'albedo.json').write_text(json.dumps(rec, indent=2), encoding='utf-8')
print(json.dumps(rec))

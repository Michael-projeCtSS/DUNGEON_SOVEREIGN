"""U03 · skin/fur mask and palette tones for one base (material parameters, not new models or repainted atlases).

python u03_skin.py <unity_body_dir> <Key> <race> <reference.png>

The generator albedo stays untouched. Output in <unity_body_dir>:
  T_<Key>_SkinMask.png   RGBA, alpha = soft skin/fur mask (URP Lit _DetailMask reads alpha)
  T_<Key>_Tone<i>.png    4x4 sRGB detail-albedo swatch per palette entry (URP Lit multiplies x2 in sRGB terms, i.e.
                         albedo_lin * detail_lin * 4.59 in linear projects); masked by the skin mask only
  u03_skin.json          sampled skin colour, mask coverage, tone ratios
Skin colour is sampled from the reference's chest/belly; the mask is a soft Lab distance to that colour, so dark
cloth, eyes, teeth, nails and claws (far in Lab) keep their own colour.
"""
import json
import sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PALETTES = ROOT / '.local/u03/pack_v2/DS_RACE_REFERENCE_PACK_V2/05_PALETY/palettes.json'
DOUBLE = 4.59479380   # unity_ColorSpaceDouble in linear projects


def to_lin(c):
    c = np.asarray(c, float)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(np.asarray(c, float), 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def lab(rgb):
    lin = to_lin(rgb)
    m = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = lin @ m.T / np.array([0.9505, 1.0, 1.089])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def skin_sample(ref):
    """Median colour of the torso centre of the reference figure (chest to belly, inside the silhouette)."""
    a = np.asarray(Image.open(ref).convert('RGB')).astype(float) / 255
    bg = np.median(np.concatenate([a[:8].reshape(-1, 3), a[-8:].reshape(-1, 3)]), 0)
    fg = np.abs(a - bg).sum(2) > 0.12
    ys, xs = np.nonzero(fg)
    y0, y1 = ys.min(), ys.max()
    cx = int(np.median(xs))
    h = y1 - y0
    patch = a[y0 + int(0.27 * h):y0 + int(0.40 * h), cx - int(0.03 * h):cx + int(0.03 * h)].reshape(-1, 3)
    return np.median(patch, 0)


def main(body_dir, key, race, ref, preview=None):
    body_dir = Path(body_dir)
    albedo = np.asarray(Image.open(body_dir / f'T_{key}_BaseColor.png').convert('RGB')).astype(float) / 255
    skin = skin_sample(ref)
    # the atlas renders darker than the painted reference: re-centre on the atlas pixels nearest to the sample
    L = lab(albedo)
    d0 = np.linalg.norm(L - lab(skin[None, None])[0, 0], axis=-1)
    near = albedo[d0 < np.percentile(d0, 25)]
    centre = np.median(near, 0)
    d = np.linalg.norm(L - lab(centre[None, None])[0, 0], axis=-1)
    # chroma and hue matter more than lightness (shading is painted into the albedo)
    dl = np.abs(L[..., 0] - lab(centre[None, None])[0, 0, 0])
    dc = np.linalg.norm(L[..., 1:] - lab(centre[None, None])[0, 0, 1:], axis=-1)
    score = dc + 0.35 * dl
    mask = np.clip((22.0 - score) / 10.0, 0, 1)
    used = (Image.open(body_dir / f'T_{key}_BaseColor.png').convert('RGBA'))
    alpha = np.asarray(used)[..., 3] > 0
    m8 = (mask * 255).astype(np.uint8)
    Image.fromarray(np.dstack([m8, m8, m8, m8])).save(body_dir / f'T_{key}_SkinMask.png')
    pal = json.loads(PALETTES.read_text(encoding='utf-8'))['skin_or_fur'][race]
    base_lin = to_lin(centre)
    tones = []
    for i, hx in enumerate(pal):
        tgt = np.array([int(hx[k:k + 2], 16) for k in (1, 3, 5)]) / 255
        ratio = to_lin(tgt) / np.maximum(base_lin, 1e-4)
        det = to_srgb(np.clip(ratio / DOUBLE, 0, 1))
        sw = np.tile((det * 255 + 0.5).astype(np.uint8), (4, 4, 1))
        Image.fromarray(sw).save(body_dir / f'T_{key}_Tone{i}.png')
        tones.append(dict(index=i, srgb=hx, ratio_linear=[round(float(r), 3) for r in ratio],
                          clipped=bool((ratio > DOUBLE).any())))
    rec = dict(key=key, race=race, reference_skin_srgb=[round(float(c), 3) for c in skin],
               atlas_skin_srgb=[round(float(c), 3) for c in centre], mask_coverage=round(float(mask[alpha].mean()), 3),
               method='soft Lab distance (chroma + 0.35 lightness) to the sampled skin colour', tones=tones)
    (body_dir / 'u03_skin.json').write_text(json.dumps(rec, indent=1), encoding='utf-8')
    if preview:   # what URP computes: albedo_lin * lerp(1, ratio, mask)
        cells = [Image.fromarray((albedo * 255).astype(np.uint8)).resize((256, 256))]
        cells.append(Image.fromarray(m8).convert('RGB').resize((256, 256)))
        alin = to_lin(albedo)
        for t in tones:
            r = np.array(t['ratio_linear'])
            out = to_srgb(alin * (1 + (r - 1) * mask[..., None]))
            cells.append(Image.fromarray((out * 255).astype(np.uint8)).resize((256, 256)))
        sheet = Image.new('RGB', (256 * len(cells), 256))
        for i, c in enumerate(cells):
            sheet.paste(c, (256 * i, 0))
        Path(preview).parent.mkdir(parents=True, exist_ok=True)
        sheet.save(preview)
    print('SKIN_OK', json.dumps(rec)[:300])


if __name__ == '__main__':
    a = sys.argv[1:]
    pv = a[a.index('--preview') + 1] if '--preview' in a else None
    main(a[0], a[1], a[2], a[3], pv)

"""U09 · Death Sovereign MESHY material pass v2 (owner note: armour far too silver).

python tools/art/u09_dsm_textures.py <meshy Death_Sovereign dir> <out dir>

Body (Meshy rig textures, 4K): plates -> dark royal steel with a navy tint, silver filigree kept bright and slightly
cool; metallic 0.85 on plates / 1.0 on ornaments; smoothness lowered on plates (satin, no mirror sheen) and kept on
ornaments; ice emission mask from the blue elements already painted by Meshy (eyes, gem) -> T_DSM_Body_Emission.
Cape (HP, 4K): base colour untouched (navy cloth + silver embroidery), metallic from Meshy, cloth smoothness x0.7.
Blade (HP, 4K): base colour untouched, emission from the bright cyan runes / ice edges.
v3 (GD review of CP19, `--v3`): cape cloth -> deep navy (more saturated, darker) with the silver embroidery kept, cloth metallic 0
and matte (it read grey-blue from metallic sheen); fewer reflections: body plates metallic 0.78 / smoothness x0.45, ornaments
smoothness x0.85, blade smoothness x0.75. Outputs keep the v2 names (the Unity copies are replaced; v2 stays in tex_v2).
Only PIL (no numpy): channel point maps and composites. Inputs are never overwritten.
"""
import sys
from pathlib import Path
from PIL import Image, ImageChops

src, out = Path(sys.argv[1]), Path(sys.argv[2])
V3 = '--v3' in sys.argv
out.mkdir(parents=True, exist_ok=True)


def smooth(lo, hi):
    def f(v):
        t = min(1.0, max(0.0, (v - lo) / (hi - lo)))
        return int(255 * t * t * (3 - 2 * t))
    return f


def scale(img_l, k):
    return img_l.point(lambda v: min(255, int(v * k)))


def blue_mask(rgb, min_b=110, min_diff=35):
    r, g, b = rgb.split()
    diff = ImageChops.subtract(b, r)                      # b - r (clamped at 0)
    m1 = diff.point(lambda v: 255 if v >= min_diff else int(255 * v / min_diff) if v > min_diff * 0.5 else 0)
    m2 = b.point(lambda v: 255 if v >= min_b else 0)
    return ImageChops.multiply(m1, m2)


def emission(mask, color, k=1.0):
    return Image.merge('RGB', [mask.point(lambda v, c=c: min(255, int(v * c * k))) for c in color])


# ---------------- body
tb = src / 'tex_body'
base = Image.open(tb / 'T_DSM_Body_BaseColor.png').convert('RGB')
ms = Image.open(tb / 'T_DSM_Body_MetallicSmoothness.png').convert('RGBA')
L = base.convert('L')
orn = L.point(smooth(92, 150))                            # bright silver filigree / edges
plate = Image.merge('RGB', [L.point(lambda v, k=k: min(255, int(255 * (v / 255) ** 1.12 * k))) for k in (0.50, 0.58, 0.82)])
silver = Image.merge('RGB', [scale(L, k) for k in (0.97, 1.0, 1.05)])
base2 = Image.composite(silver, plate, orn)
ice = blue_mask(base)
base2 = Image.composite(base, base2, ice)                 # keep Meshy's painted ice-blue details as they are
base2.save(out / 'T_DSM_Body_BaseColor_v2.png')
_, _, _, sm = ms.split()
metal = Image.composite(Image.new('L', L.size, 255), Image.new('L', L.size, 200 if V3 else 217), orn)
smooth2 = Image.composite(scale(sm, 0.85 if V3 else 1.08), scale(sm, 0.45 if V3 else 0.62), orn)
Image.merge('RGBA', (metal, metal, metal, smooth2)).save(out / 'T_DSM_Body_MetallicSmoothness_v2.png')
emission(ice, (0.45, 0.82, 1.0)).save(out / 'T_DSM_Body_Emission.png')

# ---------------- cape (HP)
hc = src / 'hp' / 'CAPE'
stem = 'Meshy_AI_DeathSovereignCape_20261209_image-to-3d-texture'
cb = Image.open(hc / f'{stem}.png').convert('RGB')
Image.open(hc / f'{stem}_normal.png').convert('RGB').save(out / 'T_DSM_Cape_Normal.png')
cm = Image.open(hc / f'{stem}_metallic.png').convert('L')
cr = Image.open(hc / f'{stem}_roughness.png').convert('L').resize(cm.size)
if V3:
    cl = cb.convert('L')
    emb = cl.point(smooth(70, 120)).resize(cb.size)              # silver embroidery (bright, nearly neutral)
    navy = Image.merge('RGB', [cl.point(lambda v, k=k: min(255, int(v * k))) for k in (0.42, 0.62, 1.45)])
    silver = Image.merge('RGB', [scale(cl, k) for k in (0.95, 0.98, 1.04)])
    Image.composite(silver, navy, emb).save(out / 'T_DSM_Cape_BaseColor.png')
    cm2 = Image.composite(cm, Image.new('L', cm.size, 0), emb.resize(cm.size))
    cs = Image.composite(cr.point(lambda v: int((255 - v) * 0.8)), cr.point(lambda v: int((255 - v) * 0.3)), emb.resize(cr.size))
    Image.merge('RGBA', (cm2, cm2, cm2, cs)).save(out / 'T_DSM_Cape_MetallicSmoothness.png')
else:
    cb.save(out / 'T_DSM_Cape_BaseColor.png')
    cs = cr.point(lambda v: int((255 - v) * 0.7))
    Image.merge('RGBA', (cm, cm, cm, cs)).save(out / 'T_DSM_Cape_MetallicSmoothness.png')

# ---------------- blade (HP)
hb = src / 'hp' / 'BLADE'
stem = next(hb.glob('*Blade_Greatsword*_metallic.png')).name.replace('_metallic.png', '')   # Meshy download name (kept local only)
bb = Image.open(hb / f'{stem}.png').convert('RGB')
bb.save(out / 'T_DSM_Blade_BaseColor.png')
Image.open(hb / f'{stem}_normal.png').convert('RGB').save(out / 'T_DSM_Blade_Normal.png')
bm = Image.open(hb / f'{stem}_metallic.png').convert('L')
br = Image.open(hb / f'{stem}_roughness.png').convert('L').resize(bm.size)
Image.merge('RGBA', (bm, bm, bm, br.point(lambda v: int((255 - v) * (0.75 if V3 else 1.0))))).save(out / 'T_DSM_Blade_MetallicSmoothness.png')
rune = ImageChops.multiply(blue_mask(bb, min_b=200, min_diff=60), bb.convert('L').point(smooth(170, 235)))
emission(rune, (0.5, 0.88, 1.0)).save(out / 'T_DSM_Blade_Emission.png')

for f in sorted(out.glob('T_DSM_*.png')):
    print(f.name, Image.open(f).size)

"""U09 · DSN · palette variant B of a generated body texture (deterministic colour edit, no generation).

Owner direction for Death Sovereign: dark palette, silver ornaments. The TRELLIS texture paints the pauldrons and helm a pale
grey-blue and some studs/edges brown-gold. Variant B: pale plates -> dark blued steel (lower value, less saturation) and a more
metallic, smoother surface in the URP metallic-smoothness map, so the engine lights them as steel; brown/gold detail -> silver.
Eyes (saturated cyan) and dark plates are untouched. The original stays as variant A; the owner chooses.

python tools/art/u09_dsn_palette.py <BaseColor.png> <MetallicSmoothness.png>
writes <BaseColor>_PB.png, <MetallicSmoothness>_PB.png, <BaseColor>_PBmask.png
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops

bc_p, ms_p = Path(sys.argv[1]), Path(sys.argv[2])
rgb = Image.open(bc_p).convert('RGB')
h, s, v = rgb.convert('HSV').split()
thr = lambda ch, f: ch.point(lambda x: 255 if f(x) else 0)
pale = ImageChops.multiply(thr(s, lambda x: x < 72), thr(v, lambda x: x > 125))
gold = ImageChops.multiply(ImageChops.multiply(thr(h, lambda x: 10 <= x <= 40), thr(s, lambda x: x > 76)), thr(v, lambda x: x > 40))
# blued steel: value 0.49..0.98 -> 0.30..0.55, saturation x0.6
v2 = Image.composite(v.point(lambda x: int(77 + (x - 125) * 0.5)), v, pale)
s2 = Image.composite(s.point(lambda x: int(x * 0.6)), s, pale)
# silver ornaments: desaturated, brighter
v2 = Image.composite(v.point(lambda x: min(255, int(x * 1.5 + 40))), v2, gold)
s2 = Image.composite(s.point(lambda x: int(x * 0.1)), s2, gold)
out = Image.merge('HSV', (h, s2, v2)).convert('RGB')
out.save(bc_p.with_name(bc_p.stem + '_PB.png'), optimize=True)
ms = Image.open(ms_p).convert('RGBA')
r, g, b, a = ms.split()
r = Image.composite(Image.new('L', ms.size, 230), r, pale)
a = Image.composite(Image.new('L', ms.size, 165), a, pale)
r = Image.composite(Image.new('L', ms.size, 255), r, gold)
a = Image.composite(Image.new('L', ms.size, 190), a, gold)
Image.merge('RGBA', (r, g, b, a)).save(ms_p.with_name(ms_p.stem + '_PB.png'), optimize=True)
mask = Image.merge('RGB', (gold, pale, Image.new('L', ms.size, 0)))
mask.save(bc_p.with_name(bc_p.stem + '_PBmask.png'))
n = ms.size[0] * ms.size[1]
print('PALETTE_B pale %.1f%%  gold %.1f%%' % (sum(pale.histogram()[255:]) / n * 100, sum(gold.histogram()[255:]) / n * 100))

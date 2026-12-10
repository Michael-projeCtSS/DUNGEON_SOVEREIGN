"""U09 · Meshy PBR -> URP Lit MetallicSmoothness (R metallic, A smoothness = 1 - roughness). PIL only.

python tools/art/u09_meshy_ms.py orm <orm.png> <out.png>                (glTF ORM: G roughness, B metallic)
python tools/art/u09_meshy_ms.py split <metallic.png> <roughness.png> <out.png>
"""
import sys
from PIL import Image, ImageChops

a = sys.argv[1:]
if a[0] == 'orm':
    _, g, b = Image.open(a[1]).convert('RGB').split(); out = a[2]
else:
    b = Image.open(a[1]).convert('L'); g = Image.open(a[2]).convert('L').resize(b.size); out = a[3]
smooth = ImageChops.invert(g)
Image.merge('RGBA', (b, b, b, smooth)).save(out)
print('wrote', out, b.size)

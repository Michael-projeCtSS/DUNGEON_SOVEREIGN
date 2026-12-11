# flat grey studio background -> alpha (flood fill from the border, colour distance), no numpy
import sys
from PIL import Image, ImageFilter, ImageDraw
src, dst = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGB')
w, h = im.size
small = im.resize((w // 2, h // 2))
sw, sh = small.size
px = small.load()
bg = [px[2, 2], px[sw - 3, 2], px[2, sh - 3], px[sw - 3, sh - 3]]
br = sum(c[0] for c in bg) / 4; bgc = sum(c[1] for c in bg) / 4; bb = sum(c[2] for c in bg) / 4
def isbg(c): return abs(c[0] - br) + abs(c[1] - bgc) + abs(c[2] - bb) < 34 and max(c) - min(c) < 16
mask = Image.new('L', (sw, sh), 255); mp = mask.load()
stack = [(x, y) for x in range(sw) for y in (0, sh - 1)] + [(x, y) for y in range(sh) for x in (0, sw - 1)]
seen = bytearray(sw * sh)
while stack:
    x, y = stack.pop()
    i = y * sw + x
    if seen[i]: continue
    seen[i] = 1
    if not isbg(px[x, y]): continue
    mp[x, y] = 0
    if x > 0: stack.append((x - 1, y))
    if x < sw - 1: stack.append((x + 1, y))
    if y > 0: stack.append((x, y - 1))
    if y < sh - 1: stack.append((x, y + 1))
mask = mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1)).resize((w, h))
out = im.convert('RGBA'); out.putalpha(mask); out.save(dst)
print(dst, sum(1 for v in mask.getdata() if v > 128) / (w * h))

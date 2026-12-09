"""U09 DSN: contact sheet of generated reference sheets.  python tools/local_ai/u09_dsn_contact.py <glob> <out.png> [cols] [w]"""
import glob, sys
from PIL import Image, ImageDraw
fs = sorted(glob.glob(sys.argv[1])); cols = int(sys.argv[3]) if len(sys.argv) > 3 else 2; W = int(sys.argv[4]) if len(sys.argv) > 4 else 888
ims = [Image.open(f).convert('RGB') for f in fs]
H = int(W * ims[0].height / ims[0].width)
s = Image.new('RGB', (W * cols, H * ((len(fs) + cols - 1) // cols)))
for i, (f, im) in enumerate(zip(fs, ims)):
    im = im.resize((W, H)); ImageDraw.Draw(im).text((8, 8), f.replace('\\', '/').split('/')[-1], fill=(255, 255, 0))
    s.paste(im, ((i % cols) * W, (i // cols) * H))
s.save(sys.argv[2]); print(sys.argv[2], len(fs))

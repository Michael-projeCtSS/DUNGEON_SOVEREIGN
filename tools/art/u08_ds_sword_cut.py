"""U08C · cut the greatsword out of the accepted DS3 master (it lies entirely in front of the figure) onto a neutral background,
as the image-to-3D input for a separate sword asset. Polygon in master pixel coordinates (1248x1752), drawn by the executor.
Run with a python that has PIL: python u08_ds_sword_cut.py -> .local/u08/work/DS-SWORD_cut.png (+ _overlay.png)"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'reports/U07/concepts/ds_ref/DS3-FINAL_s2_RC.png'
POLY = [(62, 1662), (110, 1575), (285, 1345), (420, 1185), (560, 1070), (575, 1008), (700, 890), (800, 818), (880, 858), (995, 805), (1092, 712), (1112, 750), (1012, 832), (932, 900), (908, 958), (1000, 1035), (995, 1092), (935, 1105), (925, 1152), (855, 1205), (725, 1295), (565, 1395), (425, 1485), (255, 1585), (150, 1658)]
im = Image.open(SRC).convert('RGB')
mask = Image.new('L', im.size, 0)
ImageDraw.Draw(mask).polygon(POLY, fill=255)
mask = mask.filter(ImageFilter.GaussianBlur(1.5))
bg = Image.new('RGB', im.size, (128, 128, 128))
cut = Image.composite(im, bg, mask)
box = mask.getbbox()
pad = 60
cut = cut.crop((box[0] - pad, box[1] - pad, box[2] + pad, box[3] + pad))
out = ROOT / '.local/u08/work'
out.mkdir(parents=True, exist_ok=True)
cut.save(out / 'DS-SWORD_cut.png')
ov = im.copy(); ImageDraw.Draw(ov).polygon(POLY, outline=(255, 0, 0), width=3)
ov.crop((0, 600, 1248, 1700)).save(out / 'DS-SWORD_overlay.png')
print(cut.size)
# inpainting mask for DS-NOSWORD: the sword region grown by ~14 px so no blade edge survives
big = Image.new('L', im.size, 0)
ImageDraw.Draw(big).polygon(POLY, fill=255)
# the sword knot (rope loop) hanging from the pommel goes with the sword
ImageDraw.Draw(big).polygon([(1035, 700), (1215, 690), (1215, 1100), (990, 1110), (1000, 1050), (1040, 960)], fill=255)
big.filter(ImageFilter.MaxFilter(29)).save(out / 'DS-SWORD_mask.png')

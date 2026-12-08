"""Contact sheet of review renders: python u08_sheet.py <dir> [names...] -> <dir>/sheet.png (run with a python that has PIL)."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw
d = Path(sys.argv[1]); names = sys.argv[2:] or ['front', 'side', 'back', 'q34', 'clay_q34', 'wire_q34']
ims = [Image.open(d / f'{n}.png').convert('RGB') for n in names if (d / f'{n}.png').exists()]
w, h = ims[0].size; cols = 3
sheet = Image.new('RGB', (w * cols, h * ((len(ims) + cols - 1) // cols)), (20, 22, 26))
for k, im in enumerate(ims):
    sheet.paste(im.resize((w, h)), ((k % cols) * w, (k // cols) * h))
    ImageDraw.Draw(sheet).text(((k % cols) * w + 12, (k // cols) * h + 10), names[k], fill=(230, 230, 230))
sheet.resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(d / 'sheet.png')
print(d / 'sheet.png')

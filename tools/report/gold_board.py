"""ONE GAME - ONE VISUAL QUALITY STANDARD · Visual Gold Standard board: the best existing assets per category, rendered
by U09CharStudio (same light, same cameras). python tools/report/gold_board.py <gold studio> <audit studio> <out.jpg>"""
import sys, os
from PIL import Image, ImageDraw, ImageFont
g, a, out = sys.argv[1:4]
F = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 19); FS = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 15); FT = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
cells = [
    ('Twarz krasnoluda', 'LDR-DWARF (Meshy)', os.path.join(g, 'dwarf/face.png')),
    ('Twarz człowieka', 'LDR-HUMAN (Meshy)', os.path.join(g, 'human/face.png')),
    ('Twarz elfa', 'LDR-HELF (Meshy)', os.path.join(g, 'helf/face.png')),
    ('Twarz orka', 'LDR-ORC (Meshy)', os.path.join(g, 'orc/face.png')),
    ('Twarz trolla', 'LDR-TROLL (Meshy) · sprawdzić dystans od IP', os.path.join(g, 'troll/face.png')),
    ('Skóra (tekstura)', 'LDR-DWARF – ciepła, matowa, pory (zbliżenie)', os.path.join(g, 'dwarf/face.png') + '#crop'),
    ('Zbroja', 'LDR-DWARF – płyty, nity, ornament', os.path.join(g, 'dwarf/q45.png')),
    ('Metal', 'LDR-HUMAN – napierśnik, złocenia', os.path.join(g, 'human/q45.png')),
    ('Broń', 'ARM-HAMMER (Meshy)', os.path.join(g, 'hammer/q45.png')),
    ('Przeciwnik', 'CRE-ARMORED-ELITE (czaszka, ciemny metal)', os.path.join(g, 'elite/front.png')),
    ('Boss', 'Death Sovereign v4 (nieużywany)', os.path.join(a, 'king_DSv4/q45.png')),
    ('Boss (w grze)', 'DSM – Król Śmierci', os.path.join(a, 'king_DSM/q45.png')),
]
cell = 330; cols = 4; rows = (len(cells) + cols - 1) // cols
b = Image.new('RGB', (cols * (cell + 10) + 10, 110 + rows * (cell + 62)), (16, 17, 22)); d = ImageDraw.Draw(b)
d.text((14, 12), 'VISUAL GOLD STANDARD · najlepsze istniejące assety (U09-CP047)', font=FT, fill=(235, 222, 190))
d.text((14, 56), 'Unity URP, to samo studio (U09CharStudio). Referencja poziomu wykonania – nie tożsamości postaci. Wybór roboczy Claude, do oceny właściciela.', font=FS, fill=(165, 168, 178))
for i, (cat, src, p) in enumerate(cells):
    x = 10 + (i % cols) * (cell + 10); y = 100 + (i // cols) * (cell + 62)
    crop = p.endswith('#crop'); p = p.replace('#crop', '')
    if os.path.exists(p):
        im = Image.open(p).convert('RGB')
        if crop: w, h = im.size; im = im.crop((int(w * .3), int(h * .38), int(w * .75), int(h * .83)))
        b.paste(im.resize((cell, cell), Image.LANCZOS), (x, y))
    d.text((x + 2, y + cell + 6), cat, font=F, fill=(230, 200, 120)); d.text((x + 2, y + cell + 32), src, font=FS, fill=(190, 190, 195))
b.save(out, quality=90); print(out, b.size)

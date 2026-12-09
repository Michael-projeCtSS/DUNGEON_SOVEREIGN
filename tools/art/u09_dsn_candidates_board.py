"""U09 · DSN · comparison board of the 3D body candidates (Character Factory V2, step GEOMETRY GATE -> choice).

python tools/art/u09_dsn_candidates_board.py <verdicts.json> <out.png>
verdicts.json: [{"id": "DSN-C-TR-D8", "method": "...", "verdict": "PASS · LEADING", "notes": "..."}, ...]
Reads .local/u09/dsn/mesh/<id>/gate/{gate.json, still_*.png}; one row per candidate.
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ver = json.loads(Path(sys.argv[1]).read_text(encoding='utf-8'))
out = Path(sys.argv[2])
TILES = [('still_tex_front', 'tekstura przód'), ('still_solid_front', 'bryła przód'), ('still_solid_back', 'bryła tył'),
         ('still_solid_left', 'bryła bok'), ('still_solid_boots_side', 'buty bok'), ('still_solid_hand_L', 'dłoń L')]
TW, TH, INFO = 260, 300, 520
F = ImageFont.truetype('arial.ttf', 20)
FS = ImageFont.truetype('arial.ttf', 15)
board = Image.new('RGB', (INFO + TW * len(TILES), 50 + TH * len(ver)), (16, 16, 18))
d = ImageDraw.Draw(board)
d.text((10, 12), 'U09 · Death Sovereign NEW · kandydaci 3D ciała (bez peleryny i broni) · bramka geometrii', fill=(240, 220, 160), font=F)
for i, (_, lab) in enumerate(TILES):
    d.text((INFO + i * TW + 6, 30), lab, fill=(170, 170, 170), font=FS)
for r, v in enumerate(ver):
    g = Path('.local/u09/dsn/mesh') / v['id'] / 'gate'
    m = json.loads((g / 'gate.json').read_text(encoding='utf-8'))
    y = 50 + r * TH
    col = (120, 220, 140) if v['verdict'].startswith('PASS') else (240, 190, 90) if v['verdict'].startswith('PARTIAL') else (235, 110, 110)
    fp = m.get('ground_footprint', {}).get('left', {})
    lines = [v['id'], v['method'], v['verdict'],
             f"składowe {m['components']} · krawędzie brzegowe {m['boundary_edges']} · non-manifold {m.get('nonmanifold_edges', '?')}",
             f"ręce/tułów rozdzielone {m['arm_torso_separation_rows'] * 100:.0f}% wierszy · nogi {m['leg_separation_rows'] * 100:.0f}%",
             f"krocze {m['crotch_height_ratio']:.3f} H · stopa {fp.get('length', 0):.2f} × {fp.get('width', 0):.2f} m",
             f"za nogami: łydka {m['back_depth_behind_legs_m']['calf']:.2f} m, kolano {m['back_depth_behind_legs_m']['knee']:.2f} m"]
    d.text((10, y + 8), lines[0], fill=(255, 255, 255), font=F)
    d.text((10, y + 34), lines[1], fill=(170, 170, 170), font=FS)
    d.text((10, y + 56), lines[2], fill=col, font=F)
    for k, t in enumerate(lines[3:]):
        d.text((10, y + 86 + k * 20), t, fill=(200, 200, 200), font=FS)
    words, line, yy = v['notes'].split(), '', y + 174
    for w in words:
        if d.textlength(line + ' ' + w, font=FS) > INFO - 20:
            d.text((10, yy), line, fill=(225, 225, 225), font=FS)
            line, yy = w, yy + 19
        else:
            line = (line + ' ' + w).strip()
    d.text((10, yy), line, fill=(225, 225, 225), font=FS)
    for i, (f, _) in enumerate(TILES):
        p = g / f'{f}.png'
        if p.exists():
            im = Image.open(p).convert('RGB')
            w, h = im.size
            s = min(TW / w, TH / h)
            im = im.resize((int(w * s), int(h * s)))
            board.paste(im, (INFO + i * TW + (TW - im.width) // 2, y + (TH - im.height) // 2))
    d.line((0, y, board.width, y), fill=(60, 60, 60))
out.parent.mkdir(parents=True, exist_ok=True)
board.save(out)
print('CANDIDATES_BOARD', out, board.size)

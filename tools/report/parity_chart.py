"""CP033 evidence: Death King first-attempt win rate on the simplified (S) and the detailed (D) level, 120 paired seeds,
for three states: CP032 code, CP033 default (arena keep-out fix, simplified model unchanged) and the CP033 candidate
simplified rules (PD-009). Inputs: reports/U09/data/parity_diag_cp033_{before,parity_false,parity_true}.json.
Output: reports/U09/review/cp033/CP033_PARITY_DEATH_KING.jpg
"""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "reports/U09/data"
OUT = ROOT / "reports/U09/review/cp033/CP033_PARITY_DEATH_KING.jpg"
STATES = [("parity_diag_cp033_before.json", "CP032 (kod przed zmianami)"),
          ("parity_diag_cp033_parity_false.json", "CP033 domyślnie (AI areny poprawione, model uproszczony bez zmian)"),
          ("parity_diag_cp033_parity_true.json", "CP033 kandydat PD-009 (reguły parzystości włączone)")]
S_COL, D_COL = (232, 170, 70), (90, 160, 235)


def font(size):
    for name in ("segoeui.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def main():
    W, rowH = 1500, 300
    img = Image.new("RGB", (W, 120 + rowH * len(STATES) + 60), (16, 18, 24))
    d = ImageDraw.Draw(img)
    d.text((24, 18), "U09-CP033 · Król Śmierci: zwycięstwa w pierwszej próbie, poziom uproszczony (S) vs szczegółowy (D), 120 sparowanych seedów",
           fill=(230, 230, 236), font=font(22))
    d.text((24, 52), "N10 = Normal ilvl 10, H15 = Heroic ilvl 15, M17/M20/M23 = Mythic przy ekwipunku 17/20/23 (nie Mythic+); umiejętność 0,6",
           fill=(150, 152, 165), font=font(16))
    d.rectangle([W - 330, 80, W - 314, 96], fill=S_COL); d.text((W - 306, 77), "uproszczony (S)", fill=(220, 220, 228), font=font(16))
    d.rectangle([W - 170, 80, W - 154, 96], fill=D_COL); d.text((W - 146, 77), "szczegółowy (D)", fill=(220, 220, 228), font=font(16))
    for i, (fname, label) in enumerate(STATES):
        cells = json.load(open(DATA / fname, encoding="utf-8"))["cells"]
        y0 = 120 + i * rowH
        d.text((24, y0), label, fill=(240, 240, 245), font=font(20))
        base = y0 + rowH - 50
        top = y0 + 40
        d.line([(60, base), (W - 30, base)], fill=(80, 84, 96))
        for pct in (25, 50, 75, 100):
            yy = base - (base - top) * pct / 100
            d.line([(60, yy), (W - 30, yy)], fill=(40, 43, 52))
            d.text((24, yy - 9), f"{pct}%", fill=(110, 114, 126), font=font(13))
        gw = (W - 120) / len(cells)
        for j, c in enumerate(cells):
            s, dd = c["simplified"]["win"], c["detailed"]["win"]
            x = 80 + j * gw
            for k, (v, col) in enumerate(((s, S_COL), (dd, D_COL))):
                bx = x + gw * 0.18 + k * gw * 0.3
                d.rectangle([bx, base - (base - top) * v, bx + gw * 0.26, base], fill=col)
                d.text((bx + 4, base - (base - top) * v - 22), f"{v:.0%}", fill=(230, 230, 236), font=font(16))
            gap = abs(s - dd)
            d.text((x + gw * 0.2, base + 8), f"{c['cell']}   różnica {gap * 100:.0f} pp", fill=(235, 110, 110) if gap > 0.15 else (150, 220, 150), font=font(16))
    d.text((24, img.height - 40), "Źródło: tools/unity/u09/U09ParityDiag.cs → reports/U09/data/parity_diag_cp033_*.json (symulacja; 1 ilvl ≈ 18–38 pp przy tym bossie)",
           fill=(130, 132, 145), font=font(15))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    img.save(OUT, quality=90)
    print(OUT)


if __name__ == "__main__":
    main()

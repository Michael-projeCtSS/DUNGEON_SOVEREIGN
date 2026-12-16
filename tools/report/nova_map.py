"""CP033 evidence board: where the healer, hunter and mage stand around the Death King while the Death Nova is open,
before (pre-CP033 positioning) and after the keep-out fix. Input: reports/U09/data/nova_map_cp033.csv from
tools/unity/u09/U09NovaMap.cs. Output: a JPEG board (default reports/U09/review/cp033/CP033_NOVA_POSITIONS_BEFORE_AFTER.jpg).
Usage: python tools/report/nova_map.py [csv] [out.jpg]
"""
import csv
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
SRC = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "reports/U09/data/nova_map_cp033.csv"
OUT = Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / "reports/U09/review/cp033/CP033_NOVA_POSITIONS_BEFORE_AFTER.jpg"
NOVA = 8.5
SPAN = 20.0          # metres from the boss shown in each direction
PANEL = 760
COLORS = {"Healer": (245, 214, 90), "Ranged": (110, 200, 120), "Caster": (110, 170, 245)}
NAMES = {"Healer": "kapłan (healer)", "Ranged": "łowca", "Caster": "mag"}


def font(size):
    for name in ("segoeui.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def panel(rows, title):
    img = Image.new("RGB", (PANEL, PANEL + 120), (18, 20, 26))
    d = ImageDraw.Draw(img, "RGBA")
    s = PANEL / (2 * SPAN)
    cx, cy = PANEL / 2, 60 + PANEL / 2

    def P(x, y):
        return cx + x * s, cy - y * s

    for r in range(5, int(SPAN) + 1, 5):
        d.ellipse([cx - r * s, cy - r * s, cx + r * s, cy + r * s], outline=(60, 64, 76), width=1)
        d.text((cx + r * s * 0.707 + 4, cy - r * s * 0.707 - 14), f"{r} m", fill=(110, 114, 126), font=font(14))
    d.ellipse([cx - NOVA * s, cy - NOVA * s, cx + NOVA * s, cy + NOVA * s], fill=(200, 40, 60, 45), outline=(235, 70, 90), width=3)
    d.text((cx - 70, cy - NOVA * s - 24), "Nowa śmierci 8,5 m", fill=(235, 110, 120), font=font(16))
    for role in ("Caster", "Ranged", "Healer"):
        for r in rows:
            if r["role"] != role:
                continue
            x, y = float(r["x"]), float(r["y"])
            if abs(x) > SPAN or abs(y) > SPAN:
                continue
            px, py = P(x, y)
            c = COLORS[role]
            rad = 3 if r["nova_cast"] == "0" else 5
            d.ellipse([px - rad, py - rad, px + rad, py + rad], fill=c + (120,))
    d.polygon([P(0, 1.4), P(-0.9, -0.8), P(0.9, -0.8)], fill=(230, 230, 235))
    d.text((cx + 12, cy - 8), "Król Śmierci (przód ↑)", fill=(230, 230, 235), font=font(14))
    def share(sub):
        inside = sum(1 for r in sub if math.hypot(float(r["x"]), float(r["y"])) < NOVA + 0.45)
        return inside / max(1, len(sub)), len(sub)

    walk = share([r for r in rows if r["role"] == "Healer" and r["nova_cast"] == "0"])
    cast = share([r for r in rows if r["role"] == "Healer" and r["nova_cast"] == "1"])
    d.text((20, 14), title, fill=(240, 240, 245), font=font(24))
    d.text((20, PANEL + 62), f"Kapłan w zasięgu Nowej: {walk[0]:.1%} czasu (próbki co 0,5 s, n={walk[1]})", fill=(245, 214, 90), font=font(20))
    d.text((20, PANEL + 90), f"w trakcie rzucania Nowej: {cast[0]:.1%} (każdy krok 0,1 s, n={cast[1]})", fill=(245, 214, 90), font=font(18))
    return img


def main():
    rows = list(csv.DictReader(open(SRC, encoding="utf-8")))
    before = panel([r for r in rows if r["mode"] == "before"], "PRZED (pozycjonowanie z CP032)")
    after = panel([r for r in rows if r["mode"] == "after"], "PO (CP033: poza zasięgiem Nowej)")
    board = Image.new("RGB", (PANEL * 2 + 30, PANEL + 220), (12, 13, 17))
    board.paste(before, (0, 70))
    board.paste(after, (PANEL + 30, 70))
    d = ImageDraw.Draw(board)
    d.text((20, 18), "U09-CP033 · Król Śmierci, Mythic ilvl 20, poziom szczegółowy (arena), te same seedy · pozycje względem bossa po otwarciu Nowej, tank żyje",
           fill=(220, 220, 228), font=font(20))
    x = 20
    for role in ("Healer", "Ranged", "Caster"):
        d.ellipse([x, PANEL + 196, x + 14, PANEL + 210], fill=COLORS[role])
        d.text((x + 20, PANEL + 192), NAMES[role], fill=(220, 220, 228), font=font(18))
        x += 200
    d.text((x + 10, PANEL + 192), "duże kropki = w trakcie rzucania Nowej · dane: reports/U09/data/nova_map_cp033.csv (symulacja, nie zrzut ekranu)",
           fill=(150, 150, 160), font=font(15))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    board.save(OUT, quality=90)
    print(OUT)


if __name__ == "__main__":
    main()

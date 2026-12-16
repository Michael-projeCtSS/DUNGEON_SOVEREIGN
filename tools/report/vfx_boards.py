"""CP035 evidence boards from one frozen frame of a real Death King fight (tools/unity/u09/U09Cp035Vfx.cs output):
  CP035_TELEGRAPH_OUTLINE_BEFORE_AFTER.jpg - Death Nova telegraph without / with the CP035 outline (same camera, same frame)
  CP035_FAITH_WARD_VARIANTS_ABC.jpg       - Pancerz wiary A / B / C on the tank (crop around the tank), for the owner's choice

    python tools/report/vfx_boards.py <frozen_dir> <out_dir>
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


def font(size):
    for name in ("segoeui.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def header(img, title, sub):
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, img.width, 92], fill=(16, 18, 24))
    d.text((22, 12), title, fill=(235, 235, 240), font=font(24))
    d.text((22, 52), sub, fill=(150, 152, 165), font=font(16))
    return d


def main(src, out):
    src, out = Path(src), Path(out)
    out.mkdir(parents=True, exist_ok=True)
    f = json.load(open(src / "frame.json", encoding="utf-8"))
    # telegraph before/after
    a, b = Image.open(src / "telegraph_before.jpg"), Image.open(src / "telegraph_after.jpg")
    W = 1920
    board = Image.new("RGB", (W, 92 + 540 + 44), (16, 18, 24))
    board.paste(a.resize((960, 540)), (0, 92)); board.paste(b.resize((960, 540)), (960, 92))
    d = header(board, "U09-CP035 · Telegraf Nowej śmierci – przed / po (ta sama klatka i kamera)",
               f"Prawdziwa walka z Królem Śmierci, {f['t']:.1f} s, cast w {f['area_k']:.0%}, promień {f['area_radius']} m; gra zatrzymana na czas renderu. HUD poza kadrem kamery.")
    d.text((20, 92 + 540 + 10), "PRZED: miękka krawędź dysku (krycie 0,22)", fill=(220, 150, 80), font=font(18))
    d.text((980, 92 + 540 + 10), "PO: ostry kontur 0,16 m na promieniu, pulsuje w ostatnich 25% castu", fill=(90, 170, 240), font=font(18))
    board.save(out / "CP035_TELEGRAPH_OUTLINE_BEFORE_AFTER.jpg", quality=90)
    # ward variants: crop around the tank (clamped to the frame), 2x
    tx, ty = f["tank_px"]
    cw, ch = 420, 420
    x0 = max(0, min(1920 - cw, int(tx) - cw // 2)); y0 = max(0, min(1080 - ch, int(ty) - ch // 2))
    names = {"A": "A · Osłona (CP032, krycie 0,12)", "B": "B · Pieczęć na ziemi + smugi światła", "C": "C · Krążące tarcze + pierścień"}
    tile = 600
    board = Image.new("RGB", (tile * 3, 92 + tile + 80), (16, 18, 24))
    for i, k in enumerate("ABC"):
        im = Image.open(src / f"ward_{k}.jpg").crop((x0, y0, x0 + cw, y0 + ch)).resize((tile, tile))
        board.paste(im, (i * tile, 92))
    d = header(board, "U09-CP035 · Pancerz wiary – warianty A / B / C (do wyboru przez właściciela)",
               f"Ta sama klatka prawdziwej walki ({f['t']:.1f} s), ta sama kamera, 1,2 s z 5 s działania, tank: {f['tank']}. Domyślnie A do decyzji; ACCEPT_ART nadaje tylko właściciel.")
    for i, k in enumerate("ABC"):
        d.text((i * tile + 16, 92 + tile + 12), names[k], fill=(235, 220, 170), font=font(20))
    d.text((16, 92 + tile + 46), "Uwaga: tank stoi przy prawej krawędzi kadru – kadrowanie kamery to zadanie CP036.", fill=(140, 144, 156), font=font(15))
    board.save(out / "CP035_FAITH_WARD_VARIANTS_ABC.jpg", quality=90)
    print(out)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(__doc__)
        sys.exit(2)
    main(*sys.argv[1:])

"""CP037 evidence: room-by-room lighting of the necropolis in the real game (Play Mode walk, game camera without HUD,
tools/unity/u09/U09RoomWalk.cs). Rooms touched by the light pass are shown as the SAME frame rendered with the pre-CP037
values (<nn>_before.png) and as built (<nn>.png); the other rooms once. Numbers: luminance and the ambience layers.

    python tools/report/room_light_board.py <walk_dir> <out.jpg>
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


def main(wdir, out):
    wdir = Path(wdir)
    rows = json.load(open(wdir / "rooms.json", encoding="utf-8"))
    vis = sorted([r for r in rows if r.get("visited")], key=lambda r: r["i"])
    missing = [r["room"] for r in rows if not r.get("visited")]
    tw, th = 560, 315
    rowh = th + 44
    img = Image.new("RGB", (tw * 2 + 420, 130 + rowh * len(vis)), (16, 18, 24))
    d = ImageDraw.Draw(img)
    d.text((16, 12), "U09-CP037 · Światło sala po sali – kamera gry w Play Mode, bez HUD; ten sam kadr przed / po przeglądzie", fill=(235, 235, 240), font=font(21))
    d.text((16, 46), "Czerń = piksele o jasności < 0,03 (część to otchłań i pustka poza bryłą sali), przepalenie > 0,97. Sale bez zmian: jeden kadr.", fill=(150, 152, 165), font=font(15))
    d.text((16, 70), "Nie zarejestrowane w tym przebiegu: " + (", ".join(missing) or "—"), fill=(150, 152, 165), font=font(15))
    d.text((16, 98), "PRZED (wartości sprzed CP037)", fill=(220, 150, 80), font=font(17)); d.text((tw + 28, 98), "PO", fill=(90, 170, 240), font=font(17))
    y = 126
    for r in vis:
        after = Image.open(wdir / f"{r['i']:02d}.png").convert("RGB").resize((tw, th))
        b = r.get("before")
        if b:
            img.paste(Image.open(wdir / f"{r['i']:02d}_before.png").convert("RGB").resize((tw, th)), (10, y))
        else:
            d.rectangle((10, y, 10 + tw, y + th), outline=(60, 60, 70)); d.text((30, y + th // 2 - 10), "bez zmian światła w tej sali", fill=(140, 140, 150), font=font(16))
        img.paste(after, (tw + 22, y))
        d.text((16, y + th + 6), r["room"] + ("  · walka" if r.get("fight") else ""), fill=(235, 220, 170), font=font(19))
        tx = tw * 2 + 40
        f = lambda m: f"śr. {m['mean']:.3f} · czerń {m['crushed']:.0%} · przep. {m['clipped']:.1%}"
        if b: d.text((tx, y + 6), "przed: " + f(b), fill=(220, 150, 80), font=font(15))
        d.text((tx, y + 30), "po: " + f(r), fill=(90, 170, 240), font=font(15))
        amb = (r.get("ambience") or {})
        d.text((tx, y + 66), f"ambient: {amb.get('playing', 0)} warstwy grają", fill=(190, 190, 200), font=font(15))
        for j, (k, g) in enumerate(sorted((amb.get("gains") or {}).items(), key=lambda kv: -kv[1])[:4]):
            d.text((tx + 12, y + 92 + j * 22), f"{k.replace('amb.necropolis.', '')}  {g:.2f}", fill=(170, 200, 170), font=font(14))
        y += rowh
    img.save(out, quality=86)
    print(out)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(__doc__); sys.exit(2)
    main(*sys.argv[1:])

"""CP036 evidence: camera framing before (CP032) / after (CP036 framing V2) in the same Death King fight at 1x -
screenshots with the HUD at the same fight seconds and the probe numbers (tools/unity/u09/U09CamProbe.cs).

    python tools/report/camera_board.py <before_dir> <after_dir> <out.jpg>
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


def main(bdir, adir, out):
    bdir, adir = Path(bdir), Path(adir)
    B = json.load(open(bdir / "camera_probe.json", encoding="utf-8"))
    A = json.load(open(adir / "camera_probe.json", encoding="utf-8"))
    times = [p.stem for p in sorted(bdir.glob("t*.png")) if (adir / p.name).exists()]
    tw, th = 640, 360
    H = 100 + len(times) * (th + 10) + 250
    img = Image.new("RGB", (tw * 2 + 30, H), (16, 18, 24))
    d = ImageDraw.Draw(img)
    d.text((16, 12), "U09-CP036 · Kadrowanie kamery w walce – przed (CP032) / po (CP036), ta sama walka 1×, te same sekundy", fill=(235, 235, 240), font=font(21))
    d.text((16, 46), "Zrzuty z HUD. Bezpieczny obszar: x 0,06–0,94, y 0,27 (pasek HUD) – 0,86 (ramka bossa); liczeni tylko żywi bohaterowie.", fill=(150, 152, 165), font=font(15))
    d.text((16, 72), "PRZED", fill=(220, 150, 80), font=font(18)); d.text((tw + 30, 72), "PO", fill=(90, 170, 240), font=font(18))
    y = 100
    for t in times:
        img.paste(Image.open(bdir / f"{t}.png").convert("RGB").resize((tw, th)), (10, y))
        img.paste(Image.open(adir / f"{t}.png").convert("RGB").resize((tw, th)), (tw + 20, y))
        d.text((16, y + 6), f"{int(t[1:])} s", fill=(255, 255, 255), font=font(18))
        y += th + 10
    rows = [("klatki z bohaterem poza obszarem (tolerancja 0,02)", "clear_any_outside"),
            ("  pod paskiem HUD", "clear_under_hud"), ("  nad ramką bossa", "clear_over_boss_frame"), ("  przy bocznej krawędzi", "clear_side"),
            ("poza ekranem", "off_screen"), ("drużyna wyższa niż pas (nie mieści się)", "party_taller_than_band")]
    y += 6
    d.text((16, y), "Pomiar (wszystkie klatki walki do 125 s)", fill=(220, 220, 228), font=font(17)); y += 32
    for name, k in rows:
        d.text((16, y), name, fill=(190, 190, 200), font=font(15))
        d.text((620, y), f"{B.get(k, 0):.1%}", fill=(220, 150, 80), font=font(15))
        d.text((760, y), f"{A.get(k, 0):.1%}", fill=(90, 170, 240), font=font(15))
        y += 26
    d.text((16, y + 4), f"oddalenie kamery V2: średnio ×{A['zoom_mean']:.2f}, maks. ×{A['zoom_max']:.2f} (wraca do ×1, gdy drużyna mieści się z zapasem)", fill=(150, 152, 165), font=font(15))
    img.save(out, quality=88)
    print(out)


if __name__ == "__main__":
    if len(sys.argv) != 4:
        print(__doc__)
        sys.exit(2)
    main(*sys.argv[1:])

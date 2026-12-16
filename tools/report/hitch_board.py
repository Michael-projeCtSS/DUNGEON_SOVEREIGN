"""CP042 evidence (ISS-007): BEFORE/AFTER board of the Windows build walk - frame-time series per run (max frame in each
0.25 s window), 25/50 ms lines, the King-fight portrait A/B (cloth on/off) and the summary numbers.

    python tools/report/hitch_board.py <out.jpg> <portrait_ab.png> <label>=<perf_json>:<res> ...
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


COLORS = [(232, 96, 80), (110, 210, 140), (110, 170, 240), (230, 200, 90)]


def main(out, ab, *runs):
    W, ph = 1800, 300
    series = []
    for r in runs:
        label, rest = r.split("=", 1)
        path, res = rest.rsplit(":", 1)
        w = json.load(open(path, encoding="utf-8"))["walks"][res]
        series.append((label, res, w))
    abimg = Image.open(ab).convert("RGB")
    abimg.thumbnail((W - 40, 420))
    H = 90 + abimg.height + 40 + len(series) * (ph + 50) + 60
    img = Image.new("RGB", (W, H), (16, 18, 24))
    d = ImageDraw.Draw(img)
    f1, f2, f3 = font(30), font(18), font(15)
    d.text((20, 18), "CP042 · ISS-007 · przycięcia klatek w buildzie Windows: BEFORE / AFTER", fill=(240, 230, 210), font=f1)
    d.text((20, 58), "Przyczyna: portret Króla Śmierci klonował pelerynę PhysX Cloth (ClothScene.Update 48–65 ms w 1. klatce walki). Poprawka: PortraitStudio.Strip usuwa Cloth z klonu portretu.",
           fill=(190, 190, 200), font=f3)
    y = 90
    img.paste(abimg, (20, y)); y += abimg.height + 10
    d.text((20, y), "Portret Króla: lewa = BEFORE (z Cloth), prawa = AFTER (bez Cloth) · różnica ≈2.3/255 na kanał (faza animacji idle)", fill=(170, 170, 180), font=f3)
    y += 30
    tmax = max(s[2]["series"][-1][0] for s in series)
    for i, (label, res, w) in enumerate(series):
        x0, x1, y0, y1 = 70, W - 30, y + 30, y + ph
        d.text((20, y), f"{label} · {res} · {w['overall']['fps']:.0f} fps · 1% {w['overall']['fps_1pct_low']:.0f} · 0.1% {w['overall']['fps_01pct_low']:.0f} · max {w['overall']['ft_max_ms']:.1f} ms · >25 ms: {w['overall']['frames_over_25ms']} · >50 ms: {w['overall']['frames_over_50ms']}",
               fill=COLORS[i % 4], font=f2)
        d.rectangle([x0, y0, x1, y1], outline=(60, 64, 74))
        vmax = 80.0
        Y = lambda v: y1 - min(v, vmax) / vmax * (y1 - y0)
        X = lambda t: x0 + t / tmax * (x1 - x0)
        for lv, col in ((25, (120, 110, 60)), (50, (140, 60, 60))):
            d.line([x0, Y(lv), x1, Y(lv)], fill=col)
            d.text((x0 - 50, Y(lv) - 9), f"{lv} ms", fill=col, font=f3)
        pts = [(X(p[0]), Y(p[1])) for p in w["series"]]
        d.line(pts, fill=COLORS[i % 4], width=1)
        for h in w.get("hitches", []):
            t = h.get("t", 0); ms = h.get("ms", 0)
            d.ellipse([X(t) - 4, Y(ms) - 4, X(t) + 4, Y(ms) + 4], outline=(255, 255, 255))
            if ms > 40:
                d.text((X(t) + 6, Y(ms) - 8), f"{ms:.0f} ms {h.get('room', '')}", fill=(230, 230, 230), font=f3)
        for k in range(0, int(tmax) + 1, 60):
            d.text((X(k) - 10, y1 + 4), f"{k}s", fill=(130, 130, 140), font=f3)
        y += ph + 50
    for j, line in enumerate(["Pozostałe pojedyncze piki (Gfx.WaitForPresentOnGfxThread / DXGI) są losowe między przebiegami; pik startowy 5–8 s (Plac nekropolii) bez zmian – osobny problem.",
                              "Średnie FPS AFTER 1440p niższe przy równoległym obciążeniu maszyny (Codex/Blender aktywne) – spadek równomierny we wszystkich salach, nie lokalny; AFTER2 = powtórka."]):
        d.text((20, y + 4 + j * 22), line, fill=(170, 170, 180), font=f3)
    img.save(out, quality=90)
    print(out, img.size)


if __name__ == "__main__":
    main(*sys.argv[1:])

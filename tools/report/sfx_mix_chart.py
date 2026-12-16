"""CP034 evidence: combat mix before/after from tools/audio/sfx_mix_audit.py results of ONE recorded fight
(V1 = shadow core with the CP032 mix, V2 = live mix). Panels: readability of every headline cue (its energy over its first
400 ms against everything else, dB), energy share per category, key numbers. Measurement only - listening is the owner's.

    python tools/report/sfx_mix_chart.py <audit_v1.json> <audit_v2.json> <out.jpg>
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CATS = ["zamachy", "trafienia", "kroki", "stwory/upadki", "zaklęcia", "boss/ostrzeżenia", "voice"]
COLS = {"zamachy": (196, 120, 70), "trafienia": (214, 160, 80), "kroki": (120, 110, 100), "stwory/upadki": (150, 130, 170),
        "zaklęcia": (90, 160, 235), "boss/ostrzeżenia": (235, 90, 90), "voice": (120, 210, 150)}
NAMES = {"voice": "głos"}


def font(size):
    for name in ("segoeui.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def main(a_path, b_path, out):
    A = json.load(open(a_path, encoding="utf-8"))
    B = json.load(open(b_path, encoding="utf-8"))
    W, H = 1600, 820
    img = Image.new("RGB", (W, H), (16, 18, 24))
    d = ImageDraw.Draw(img)
    d.text((24, 16), "U09-CP034 · Miks walki przed/po – ta sama walka (Król Śmierci 1×), V1 = miks CP032 (rdzeń‑cień), V2 = miks CP034",
           fill=(232, 232, 238), font=font(22))
    d.text((24, 48), "Pomiar z osi czasu dźwięków odtworzonych przez grę (tools/audio/sfx_mix_audit.py). Odsłuch: NOT RUN – ocenia właściciel.",
           fill=(150, 152, 165), font=font(16))
    # panel 1: readability dots
    x0, x1, y0, y1 = 90, 1000, 110, 600
    d.text((24, 84), "Czytelność sygnałów kluczowych (telegrafy, przerwania, śmierć bossa, głos): energia sygnału vs reszta miksu, pierwsze 400 ms",
           fill=(220, 220, 228), font=font(16))
    lo, hi = -16, 22
    ty = lambda v: y1 - (max(lo, min(hi, v)) - lo) / (hi - lo) * (y1 - y0)
    for v in range(lo, hi + 1, 4):
        d.line([(x0, ty(v)), (x1, ty(v))], fill=(36, 39, 48))
        d.text((x0 - 50, ty(v) - 9), f"{v:+d} dB", fill=(110, 114, 126), font=font(13))
    d.line([(x0, ty(0)), (x1, ty(0))], fill=(200, 80, 80), width=2)
    d.text((x0 + 6, ty(0) + 2), "0 dB = zamaskowany", fill=(220, 110, 110), font=font(14))
    d.line([(x0, ty(6)), (x1, ty(6))], fill=(90, 170, 110), width=1)
    d.text((x0 + 6, ty(6) - 20), "+6 dB = wyraźny", fill=(120, 200, 140), font=font(14))
    for col, (R, label, c) in enumerate(((A, "V1 (CP032)", (220, 150, 80)), (B, "V2 (CP034)", (90, 170, 240)))):
        cx = x0 + (x1 - x0) * (0.27 + 0.46 * col)
        cues = R["readability"]["cues"]
        for i, q in enumerate(cues):
            jx = ((i * 37) % 23 - 11) * 6
            v = q["sbr_db"]
            r = 7 if q["key"] != "voice" else 9
            fillc = c if q["key"] != "voice" else (120, 210, 150)
            d.ellipse([cx + jx - r, ty(v) - r, cx + jx + r, ty(v) + r], fill=fillc)
        rd = R["readability"]
        med = rd["median_sbr_db"]
        d.line([(cx - 90, ty(med)), (cx + 90, ty(med))], fill=(240, 240, 245), width=3)
        d.text((cx - 95, y1 + 12), f"{label}", fill=c, font=font(20))
        d.text((cx - 95, y1 + 40), f"mediana {med:+.1f} dB · zamaskowane {rd['masked_below_0db']}/{rd['headline_cues']}",
               fill=(225, 225, 232), font=font(16))
    d.text((x0, y1 + 74), "● zielone = kwestie głosowe, pozostałe = dźwięki ostrzegawcze bossa / przerwania / śmierć bossa", fill=(140, 144, 156), font=font(14))
    # panel 2: energy share
    px = 1060
    d.text((px, 84), "Udział energii miksu wg kategorii", fill=(220, 220, 228), font=font(16))
    for row, (R, label) in enumerate(((A, "V1"), (B, "V2"))):
        y = 130 + row * 90
        d.text((px, y), label, fill=(225, 225, 232), font=font(18))
        bx, bw = px + 50, 470
        cur = bx
        for c in CATS:
            share = R["categories"].get(c, {}).get("energy_share", 0)
            w = bw * share
            d.rectangle([cur, y, cur + w, y + 34], fill=COLS[c])
            if w > 44:
                d.text((cur + 4, y + 7), f"{share:.0%}", fill=(16, 18, 24), font=font(15))
            cur += w
    ly = 320
    for i, c in enumerate(CATS):
        d.rectangle([px + (i % 2) * 260, ly + (i // 2) * 28, px + (i % 2) * 260 + 16, ly + (i // 2) * 28 + 16], fill=COLS[c])
        d.text((px + (i % 2) * 260 + 24, ly + (i // 2) * 28 - 3), NAMES.get(c, c), fill=(200, 200, 210), font=font(15))
    # panel 3: numbers
    ny = 460
    d.text((px, ny), "Liczby (cała walka)", fill=(220, 220, 228), font=font(16))
    rows = [("dźwięki / s", lambda R: f"{R['cues_per_s']:.2f}"),
            ("polifonia śr. / p95 / maks.", lambda R: f"{R['polyphony']['mean']:.1f} / {R['polyphony']['p95']} / {R['polyphony']['max']}"),
            ("szczyt przed limiterem", lambda R: f"{R['level']['peak_dbfs']:+.1f} dBFS"),
            ("próbki > −1 dBFS", lambda R: f"{R['level']['share_over_minus1_dbfs']:.3%}"),
            ("RMS 400 ms mediana", lambda R: f"{R['level']['rms400_median_dbfs']:.1f} dBFS")]
    d.text((px + 260, ny + 30), "V1", fill=(220, 150, 80), font=font(16))
    d.text((px + 400, ny + 30), "V2", fill=(90, 170, 240), font=font(16))
    for i, (name, f) in enumerate(rows):
        y = ny + 60 + i * 30
        d.text((px, y), name, fill=(190, 190, 200), font=font(15))
        d.text((px + 260, y), f(A), fill=(235, 235, 240), font=font(15))
        d.text((px + 400, y), f(B), fill=(235, 235, 240), font=font(15))
    d.text((24, H - 60), "V2: kroki −6 dB, trafienia i zamachy drużyny −4 dB, blok −2 dB, czary drużyny −2 dB, ostrzeżenia +3 dB; broń/stwory/kroki ściszane o 8 dB pod ostrzeżeniem bossa",
           fill=(140, 144, 156), font=font(15))
    d.text((24, H - 36), "i o 6 dB pod kwestią głosową (atak 30 ms, puszczenie 250 ms); ten sam klucz w jednym ticku symulacji najwyżej 2× (drugi 25 ms później). Głośność RMS bez ważenia K (nie LUFS).",
           fill=(140, 144, 156), font=font(15))
    Path(out).parent.mkdir(parents=True, exist_ok=True)
    img.save(out, quality=90)
    print(out)


if __name__ == "__main__":
    if len(sys.argv) != 4:
        print(__doc__)
        sys.exit(2)
    main(*sys.argv[1:])

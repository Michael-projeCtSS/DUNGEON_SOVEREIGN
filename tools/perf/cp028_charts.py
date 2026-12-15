"""CP028 report charts (static PNG, light surface): balance heatmap, lord season, build performance.

Data: reports/U09/data/{balance_matrix,lord_season,perf_build}_cp028.json → reports/U09/media/cp028_*.png
Palette: dataviz reference instance (sequential blue ramp; categorical slots 1–2), text in text inks, not series colours.
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / 'reports' / 'U09' / 'data'
OUT = ROOT / 'reports' / 'U09' / 'review' / 'cp028'
SURF, INK, INK2, GRID = '#ffffff', '#191919', '#666666', '#e6e6e6'
S1, S2 = '#257de0', '#f47230'
RAMP = ['#cce3fd', '#b6d5f8', '#9dc8f7', '#84b9f3', '#6aabf1', '#519ced', '#338ced', '#257de0', '#2370cd', '#1b64be', '#1757ac', '#0f4a96', '#0e3d7e']
FONT = 'C:/Windows/Fonts/segoeui.ttf'
FONTB = 'C:/Windows/Fonts/segoeuib.ttf'


def f(size, bold=False):
    try:
        return ImageFont.truetype(FONTB if bold else FONT, size)
    except OSError:
        return ImageFont.load_default()


def hex2rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def lum(h):
    r, g, b = [c / 255 for c in hex2rgb(h)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in (r, g, b)]
    return 0.2126 * lin[0] + 0.7152 * lin[1] + 0.0722 * lin[2]


def text(d, xy, s, size=26, fill=INK, bold=False, anchor='la'):
    d.text(xy, s, font=f(size, bold), fill=fill, anchor=anchor)


def heatmap():
    m = json.loads((DATA / 'balance_matrix_cp028.json').read_text(encoding='utf-8'))
    cells = {(c['difficulty'], c['ilvl'], c['skill'], c['knowledge']): c for c in m['cells']}
    rows = [('Normal', 10), ('Normal', 14), ('Heroic', 14), ('Heroic', 18), ('Mythic', 18), ('Mythic', 22)]
    cols = [(s, k) for s in ('Nowicjusz', 'Regularny', 'Weteran') for k in (0.0, 0.8)]
    W, H = 2200, 1240
    im = Image.new('RGB', (W, H), SURF); d = ImageDraw.Draw(im)
    text(d, (70, 50), 'Szansa pokonania lochu zależy od ekwipunku, umiejętności i wiedzy — nie od jednego progu', 40, bold=True)
    text(d, (70, 108), f'Odsetek przejść (bossowie pokonani) · {m["seeds"]} ziaren na komórkę · CP028 U09Balance.Matrix · poziom uproszczony', 26, INK2)
    x0, y0, cw, ch = 420, 300, 290, 140
    for j, (s, k) in enumerate(cols):
        cx = x0 + j * cw + cw / 2
        if k == 0.0:
            text(d, (cx + cw / 2, y0 - 92), s, 28, bold=True, anchor='mm')
        text(d, (cx, y0 - 40), 'bez wiedzy' if k == 0 else 'zna bossów (0,8)', 24, INK2, anchor='mm')
    for i, (diff, il) in enumerate(rows):
        cy = y0 + i * ch + ch / 2
        text(d, (x0 - 30, cy - 16), diff, 30, bold=True, anchor='rm')
        text(d, (x0 - 30, cy + 20), f'ekwipunek ilvl {il}', 24, INK2, anchor='rm')
        for j, (s, k) in enumerate(cols):
            c = cells.get((diff, il, s, k))
            v = c['clear'] if c else None
            x, y = x0 + j * cw, y0 + i * ch
            if v is None:
                d.rectangle([x + 2, y + 2, x + cw - 2, y + ch - 2], fill=GRID)
                continue
            col = RAMP[min(len(RAMP) - 1, int(round(v * (len(RAMP) - 1))))]
            d.rounded_rectangle([x + 2, y + 2, x + cw - 2, y + ch - 2], 6, fill=col)
            ink = '#ffffff' if lum(col) < 0.28 else INK
            text(d, (x + cw / 2, y + ch / 2 - 12), f'{v * 100:.0f}%', 40, ink, True, 'mm')
            text(d, (x + cw / 2, y + ch / 2 + 30), f'wipe {c["wipes"]:.1f}', 22, ink, anchor='mm')
    # legend: ramp
    lx, ly = x0, y0 + len(rows) * ch + 50
    text(d, (lx, ly), 'Skala: 0%', 24, INK2)
    for i, c in enumerate(RAMP):
        d.rectangle([lx + 130 + i * 44, ly + 2, lx + 130 + i * 44 + 42, ly + 30], fill=c)
    text(d, (lx + 130 + len(RAMP) * 44 + 12, ly), '100%', 24, INK2)
    text(d, (lx, ly + 60), 'Każdy poziom trudności ma realne progi: niedostateczny ekwipunek = porażka, wiedza o mechanikach bossów i doświadczenie gracza przesuwają szanse.', 24, INK2)
    OUT.mkdir(parents=True, exist_ok=True)
    im.save(OUT / 'cp028_balance_matrix.png')


def hbars(d, x0, y0, w, labels, vals, color, fmt, title, sub, lw=360):
    text(d, (x0, y0), title, 30, bold=True)
    text(d, (x0, y0 + 42), sub, 22, INK2)
    lo, hi = min(0, min(vals)), max(vals)
    span = hi - lo or 1
    bx, bw, top = x0 + lw, w - lw - 120, y0 + 100
    zero = bx + (0 - lo) / span * bw
    for i, (l, v) in enumerate(zip(labels, vals)):
        y = top + i * 74
        text(d, (bx - 20, y + 22), l, 24, anchor='rm')
        a, b = sorted([zero, bx + (v - lo) / span * bw])
        d.rounded_rectangle([a, y + 6, max(b, a + 2), y + 40], 4, fill=color)
        text(d, (max(b, zero) + 12, y + 22), fmt(v), 24, INK, True, 'lm')
    d.line([zero, top - 6, zero, top + len(labels) * 74 - 20], fill=INK2, width=2)


def season():
    s = json.loads((DATA / 'lord_season_cp028.json').read_text(encoding='utf-8'))
    P = s['presets']
    labels = [p['name'].split(' (')[0] for p in P]
    W, H = 2200, 880
    im = Image.new('RGB', (W, H), SURF); d = ImageDraw.Draw(im)
    text(d, (70, 50), 'Ekonomia władcy: opłaca się atrakcyjne wyzwanie — nie bierność ani rzeź', 40, bold=True)
    text(d, (70, 108), f'Sezon {s["days"]} dni · {s["population"]} bohaterów · 3 konkurencyjne lochy · średnia z {s["seeds"]} ziaren · CP028 U09Balance.Season', 26, INK2)
    hbars(d, 70, 200, 1060, labels, [p['souls'] for p in P], S1, lambda v: f'{v:.0f}', 'Dusze na koniec sezonu', 'start 300 · przychód (esencja, polegli) − utrzymanie − koszt łupu')
    hbars(d, 1140, 200, 1060, labels, [p['reputation'] for p in P], S1, lambda v: f'{v:.0f}', 'Reputacja lochu (0–100)', 'rośnie, gdy drużyny wygrywają po walce, spada przy rzezi i skąpstwie', lw=300)
    y = 200 + 100 + len(P) * 74 + 40
    text(d, (70, y), 'Wizyty drużyn w lochu gracza (udział w rynku 3 lochów): ' + ' · '.join(f'{l} {p["visits"]:.0f} ({p["share"] * 100:.0f}%)' for l, p in zip(labels, P)), 24, INK2)
    im.save(OUT / 'cp028_lord_season.png')


def perf():
    p = DATA / 'perf_build_cp028.json'
    if not p.exists():
        return
    r = json.loads(p.read_text(encoding='utf-8'))
    runs = [(int(k), v['phases']['gameplay']) for k, v in r['runs'].items() if 'phases' in v]
    if 'long_session' in r and 'phases' in r['long_session']:
        runs.append(('40 · 10 min', r['long_session']['phases']['gameplay']))
    W, H = 2200, 1100
    im = Image.new('RGB', (W, H), SURF); d = ImageDraw.Draw(im)
    any_run = next(iter(r['runs'].values()))
    text(d, (70, 50), 'Build Windows: nekropolia z walką przestrzenną — klatki na sekundę', 40, bold=True)
    text(d, (70, 108), f'{any_run.get("resolution")} okno · {any_run.get("gpu")} · {any_run.get("cpu")} · build development · kamera rozgrywki (22 m)', 26, INK2)
    mx = max(v['fps'] for _, v in runs) * 1.1
    x0, base, bh = 200, 900, 680
    for g in range(0, int(mx) + 1, 100):
        y = base - g / mx * bh
        d.line([x0, y, W - 100, y], fill=GRID, width=1)
        text(d, (x0 - 16, y), str(g), 22, INK2, anchor='rm')
    gw = (W - 100 - x0) / len(runs)
    for i, (k, v) in enumerate(runs):
        gx = x0 + i * gw + gw / 2
        for j, (key, col) in enumerate((('fps', S1), ('fps_1pct_low', S2))):
            bx = gx - 110 + j * 114
            y = base - v[key] / mx * bh
            d.rounded_rectangle([bx, y, bx + 106, base], 4, fill=col)
            text(d, (bx + 53, y - 8), f'{v[key]:.0f}', 24, INK, True, 'mb')
        text(d, (gx, base + 34), f'{k} bohaterów' if isinstance(k, int) else k, 26, INK, True, 'mm')
        text(d, (gx, base + 70), f'{v["draw_calls"]:.0f} draw · {v["triangles"] / 1e6:.1f} M tri · GPU {v["gpu_ms"]:.1f} ms', 21, INK2, anchor='mm')
    d.rectangle([x0, 170, x0 + 28, 198], fill=S1); text(d, (x0 + 40, 184), 'średnio FPS', 24, anchor='lm')
    d.rectangle([x0 + 260, 170, x0 + 288, 198], fill=S2); text(d, (x0 + 300, 184), '1% low FPS', 24, anchor='lm')
    im.save(OUT / 'cp028_perf_build.png')


if __name__ == '__main__':
    heatmap(); season(); perf()
    print('ok')

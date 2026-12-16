"""VIS-04 (U09): the Dungeon Sovereign UI kit - 9-slice frames, buttons in eight states, bars, boss frame, minimap rings,
tooltip, separators - for three faction themes on one shared shape language.

Run with the ComfyUI embedded Python (numpy + scipy):
    C:/AI/ComfyUI_windows_portable/python_embeded/python.exe tools/ui/vis_frames.py

Inputs: tileable surfaces generated locally by tools/local_ai/vis_ui_icons.py (FLUX schnell, Apache-2.0) in
art/source/ui/vis/raw/materials; a procedural noise surface is used when a material is missing.
Output: Assets/DungeonSovereign/Resources/UI/V2/<faction>/*.png and kit.json (slice borders that the USS must use).
Original art: shapes are drawn here (chamfered plates, rivets, bone clasps, rune notches); no copied ornaments.
Status: TECHNICAL ART / ART REVIEW REQUIRED (owner picks direction, PD-003).
"""
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
MAT = ROOT / 'art' / 'source' / 'ui' / 'vis' / 'raw' / 'materials'
OUT = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign' / 'Resources' / 'UI' / 'V2'

# faction themes: surface materials and palette (rim metal, plate, ornament, accent, glow)
FACTIONS = {
    'crypt': dict(plate='mat_black_stone', rim='mat_dark_iron', orn='mat_bone', plate_tint=(46, 49, 58), rim_tint=(78, 84, 96),
                  orn_tint=(206, 196, 168), accent=(118, 214, 232), warn=(226, 162, 64), crit=(214, 58, 52), sel=(118, 214, 232)),
    'kingdoms': dict(plate='mat_light_stone', rim='mat_steel', orn='mat_steel', plate_tint=(58, 62, 74), rim_tint=(120, 132, 160),
                     orn_tint=(196, 160, 82), accent=(226, 190, 96), warn=(226, 162, 64), crit=(214, 58, 52), sel=(110, 150, 230)),
    'tribes': dict(plate='mat_wood', rim='mat_dark_iron', orn='mat_bone', plate_tint=(70, 50, 36), rim_tint=(92, 84, 78),
                   orn_tint=(214, 200, 170), accent=(222, 120, 54), warn=(226, 162, 64), crit=(214, 58, 52), sel=(232, 150, 70)),
}


# FLUX variant per material (A unless listed; mat_bone A has a white background)
MAT_PICK = {'mat_bone': 'B'}


# ------------------------------------------------------------------ surfaces
def surface(name, size, tint, seed=0, contrast=0.55):
    """Tileable material (FLUX) greyscale-graded to the tint; procedural noise when missing. Returns float RGB 0..1."""
    w, h = size
    p = MAT / f'{name}_{MAT_PICK.get(name, "A")}.png'
    if p.is_file():
        im = Image.open(p).convert('L')
        tile = np.asarray(im, dtype=np.float32) / 255.0
        # mirror-tile: FLUX surfaces are not seamless, mirrored repeats hide the seams on wide pieces (console)
        tile = np.block([[tile, tile[:, ::-1]], [tile[::-1], tile[::-1, ::-1]]])
        reps = (math.ceil(h / tile.shape[0]) + 1, math.ceil(w / tile.shape[1]) + 1)
        big = np.tile(tile, reps)
        oy, ox = (seed * 97) % tile.shape[0], (seed * 61) % tile.shape[1]
        g = big[oy:oy + h, ox:ox + w]
    else:
        rng = np.random.default_rng(seed)
        g = ndimage.zoom(rng.random((h // 8 + 2, w // 8 + 2)), 8, order=3)[:h, :w] * 0.7 + rng.random((h, w)) * 0.3
    g = (g - g.mean()) / (g.std() + 1e-6)
    g = 0.5 + np.clip(g * 0.18 * contrast * 2, -0.5, 0.5)
    t = np.array(tint, dtype=np.float32) / 255.0
    return np.clip(g[..., None] * 2.0 * t[None, None, :], 0, 1)


def chamfer_mask(w, h, inset, cut):
    """Plate silhouette: rectangle inset by `inset` with chamfered (cut) corners."""
    im = Image.new('L', (w, h), 0)
    x0, y0, x1, y1 = inset, inset, w - 1 - inset, h - 1 - inset
    ImageDraw.Draw(im).polygon([(x0 + cut, y0), (x1 - cut, y0), (x1, y0 + cut), (x1, y1 - cut), (x1 - cut, y1), (x0 + cut, y1),
                                (x0, y1 - cut), (x0, y0 + cut)], fill=255)
    return np.asarray(im, dtype=np.float32) / 255.0


def bevel(mask, width, light=(-0.6, -0.8), strength=1.0):
    """Bevel shading of a mask: height = distance to the edge (capped at width); lambert with a top-left light."""
    d = ndimage.distance_transform_edt(mask > 0.5)
    hgt = np.clip(d / max(1, width), 0, 1)
    hgt = np.sin(hgt * math.pi / 2)
    gy, gx = np.gradient(ndimage.gaussian_filter(hgt, 0.8))
    lx, ly = light
    shade = -(gx * lx + gy * ly) * width * 0.9 * strength
    return np.clip(shade, -1, 1)


def compose(*layers, size):
    """Alpha-over of (rgb float HxWx3, alpha float HxW) layers bottom to top -> PIL RGBA."""
    h, w = size[1], size[0]
    rgb = np.zeros((h, w, 3), np.float32)
    a = np.zeros((h, w), np.float32)
    for c, al in layers:
        rgb = c * al[..., None] + rgb * (1 - al[..., None])
        a = al + a * (1 - al)
    out = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
    return Image.fromarray((out * 255).astype(np.uint8), 'RGBA')


def shade_rgb(rgb, shade, hi=0.55, lo=0.65):
    s = shade[..., None]
    return np.clip(np.where(s > 0, rgb + (1 - rgb) * s * hi, rgb * (1 + s * lo)), 0, 1)


def rivets(w, h, pts, r, tint):
    im = Image.new('L', (w, h), 0)
    dr = ImageDraw.Draw(im)
    for x, y in pts:
        dr.ellipse((x - r, y - r, x + r, y + r), fill=255)
    m = np.asarray(im, np.float32) / 255.0
    sh = bevel(m, r, strength=1.6)
    col = shade_rgb(np.ones((h, w, 3), np.float32) * (np.array(tint, np.float32) / 255.0), sh, hi=0.8, lo=0.8)
    return col, m


def glow(mask, radius, color, amount):
    g = ndimage.gaussian_filter(mask, radius)
    g = np.clip(g * amount, 0, 1)
    return np.ones(mask.shape + (3,), np.float32) * (np.array(color, np.float32) / 255.0), g


# ------------------------------------------------------------------ pieces
def plate(f, w, h, rim, cut, inset=2, studs=True, orn=True, seed=1, interior_alpha=0.94):
    """Panel: dark iron rim (bevelled) around a stone/wood plate, rivets, bone corner clasps."""
    outer = chamfer_mask(w, h, inset, cut)
    inner = chamfer_mask(w, h, inset + rim, max(2, cut - rim // 2))
    rim_m = np.clip(outer - inner, 0, 1)
    plate_rgb = surface(f['plate'], (w, h), f['plate_tint'], seed)
    plate_rgb = shade_rgb(plate_rgb, bevel(inner, 6, strength=0.6) * 0.5 - 0.15 * (1 - ndimage.distance_transform_edt(inner > 0.5).clip(0, 18) / 18))
    rim_rgb = shade_rgb(surface(f['rim'], (w, h), f['rim_tint'], seed + 3, contrast=0.8), bevel(outer, rim * 0.6, strength=1.3) + 0.0)
    layers = [(plate_rgb, inner * interior_alpha), (rim_rgb, rim_m)]
    # inner dark groove between rim and plate
    groove = np.clip(chamfer_mask(w, h, inset + rim - 1, max(2, cut - rim // 2)) - chamfer_mask(w, h, inset + rim + 1, max(2, cut - rim // 2)), 0, 1)
    layers.append((np.zeros((h, w, 3), np.float32), groove * 0.7))
    if studs:
        r = max(2, rim // 3)
        pts = [(inset + rim // 2 + cut // 2 + r, inset + rim // 2), (w - 1 - inset - rim // 2 - cut // 2 - r, inset + rim // 2),
               (inset + rim // 2 + cut // 2 + r, h - 1 - inset - rim // 2), (w - 1 - inset - rim // 2 - cut // 2 - r, h - 1 - inset - rim // 2)]
        layers.append(rivets(w, h, pts, r, tuple(min(255, int(c * 1.5)) for c in f['rim_tint'])))
    if orn:
        layers.append(clasps(f, w, h, cut + inset, seed, outer))
    return compose(*layers, size=(w, h))


def clasps(f, w, h, s, seed, outer):
    """Bone corner clasps: a claw cap over each chamfer, clipped to the frame silhouette (never outside it)."""
    im = Image.new('L', (w, h), 0)
    dr = ImageDraw.Draw(im)
    k = int(s * 1.25)
    for (cx, cy, sx, sy) in [(0, 0, 1, 1), (w - 1, 0, -1, 1), (0, h - 1, 1, -1), (w - 1, h - 1, -1, -1)]:
        poly = [(cx, cy), (cx + sx * k, cy), (cx + sx * int(k * 0.55), cy + sy * int(k * 0.25)), (cx + sx * int(k * 0.25), cy + sy * int(k * 0.55)),
                (cx, cy + sy * k)]
        dr.polygon(poly, fill=255)
    m = np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0
    m = m * ndimage.grey_dilation(outer, size=(3, 3))
    col = shade_rgb(surface(f['orn'], (w, h), f['orn_tint'], seed + 7, contrast=0.6), bevel(m, max(3, s // 3), strength=1.4), hi=0.4, lo=0.7)
    return col, m


def button(f, state, size=128):
    """Square command button bezel in one of eight states."""
    w = h = size
    base = plate(f, w, h, rim=12, cut=14, studs=False, orn=False, seed=11, interior_alpha=0.0)
    arr = np.asarray(base, np.float32) / 255.0
    rgb, a = arr[..., :3], arr[..., 3]
    inner = chamfer_mask(w, h, 14, 8)
    layers = [(rgb, a)]
    if state == 'hover':
        layers.append(glow(np.clip(a - inner, 0, 1), 3, f['accent'], 0.42))
        rgb2 = np.clip(rgb * 1.2, 0, 1); layers[0] = (rgb2, a)
    elif state == 'pressed':
        layers[0] = (np.clip(rgb * 0.65, 0, 1), a)
        layers.append((np.zeros((h, w, 3), np.float32), inner * 0.35))
    elif state == 'selected':
        ring = np.clip(chamfer_mask(w, h, 12, 9) - chamfer_mask(w, h, 16, 7), 0, 1)
        layers.append(glow(ring, 2.5, f['sel'], 2.2)); layers.append((np.ones((h, w, 3), np.float32) * np.array(f['sel'], np.float32) / 255, ring))
    elif state == 'disabled':
        g = rgb.mean(axis=2, keepdims=True); layers[0] = (np.clip(g * 0.55 + rgb * 0.1, 0, 1), a)
        layers.append((np.zeros((h, w, 3), np.float32), inner * 0.55))
    elif state == 'cooldown':
        layers[0] = (np.clip(rgb * 0.8, 0, 1), a)
    elif state in ('warning', 'critical'):
        c = f['warn'] if state == 'warning' else f['crit']
        ring = np.clip(a - inner, 0, 1)
        layers.append(glow(ring, 4, c, 0.7 if state == 'critical' else 0.45))
        tinted = np.clip(rgb * 0.8 + (np.array(c, np.float32) / 255) * 0.32, 0, 1); layers[0] = (np.where(ring[..., None] > 0, tinted, rgb), a)
    return compose(*layers, size=(w, h))


def portrait_frame(f, size=256, round_=False):
    w = h = size
    if round_:
        yy, xx = np.mgrid[0:h, 0:w]
        r = np.hypot(xx - w / 2 + 0.5, yy - h / 2 + 0.5)
        outer = (r < w / 2 - 2).astype(np.float32); inner = (r < w / 2 - 24).astype(np.float32)
        rim_m = np.clip(outer - inner, 0, 1)
        rim_rgb = shade_rgb(surface(f['rim'], (w, h), f['rim_tint'], 5, 0.8), bevel(outer, 14, strength=1.3))
        orn = np.zeros((h, w), np.float32)
        img = Image.new('L', (w, h), 0); d = ImageDraw.Draw(img)
        for ang in (-90, 30, 150):
            cx, cy = w / 2 + math.cos(math.radians(ang)) * (w / 2 - 13), h / 2 + math.sin(math.radians(ang)) * (h / 2 - 13)
            d.polygon([(cx, cy - 15), (cx + 10, cy), (cx, cy + 15), (cx - 10, cy)], fill=255)
        orn = np.asarray(img, np.float32) / 255
        orn_rgb = shade_rgb(surface(f['orn'], (w, h), f['orn_tint'], 9), bevel(orn, 5, strength=1.5), hi=0.4)
        return compose((rim_rgb, rim_m), (np.zeros((h, w, 3), np.float32), np.clip(ndimage.gaussian_filter(inner, 4) - inner, 0, 1) * 0.0),
                       (orn_rgb, orn), size=(w, h))
    return plate(f, w, h, rim=22, cut=26, seed=21, interior_alpha=0.0)


def bar_frame(f, w=256, h=36):
    outer = chamfer_mask(w, h, 1, 8)
    inner = chamfer_mask(w, h, 6, 5)
    rim = np.clip(outer - inner, 0, 1)
    rgb = shade_rgb(surface(f['rim'], (w, h), f['rim_tint'], 31, 0.8), bevel(outer, 4, strength=1.2))
    return compose((rgb, rim), size=(w, h))


def bar_fill(color, w=256, h=36, gloss=True):
    c = np.array(color, np.float32) / 255
    y = np.linspace(0, 1, h)[:, None]
    prof = 0.72 + 0.45 * np.exp(-((y - 0.28) ** 2) / 0.02) - 0.25 * y
    rgb = np.clip(np.ones((h, w, 3)) * c[None, None, :] * prof[..., None], 0, 1)
    rng = np.random.default_rng(5)
    rgb = np.clip(rgb * (0.94 + 0.06 * ndimage.gaussian_filter(rng.random((h, w)), 1.2)[..., None] * 2 - 0.06), 0, 1)
    return compose((rgb.astype(np.float32), np.ones((h, w), np.float32)), size=(w, h))


def boss_frame(f, w=1024, h=112):
    base = plate(f, w, h, rim=14, cut=30, seed=41, interior_alpha=0.92)
    arr = np.asarray(base, np.float32) / 255
    # central crest notch (round socket at the top for the boss emblem)
    yy, xx = np.mgrid[0:h, 0:w]
    r = np.hypot(xx - w / 2, yy - h * 0.5)
    sock = (r < h * 0.5).astype(np.float32)
    ring = np.clip(sock - (r < h * 0.5 - 12).astype(np.float32), 0, 1)
    rim_rgb = shade_rgb(surface(f['rim'], (w, h), f['rim_tint'], 43, 0.9), bevel(sock, 8, strength=1.4))
    orn_rgb = shade_rgb(surface(f['orn'], (w, h), f['orn_tint'], 44), bevel(ring, 5, strength=1.4), hi=0.4)
    # CP043 VIS: the round crest socket sat in the 9-slice centre and stretched across the boss bar - the boss emblem is the
    # live portrait beside the frame, so the plate stays plain
    return base


def separator(f, w=512, h=14):
    m = np.zeros((h, w), np.float32)
    img = Image.new('L', (w, h), 0); d = ImageDraw.Draw(img)
    d.polygon([(0, h // 2), (w // 2 - 10, h // 2 - 2), (w // 2, 0), (w // 2 + 10, h // 2 - 2), (w - 1, h // 2), (w // 2 + 10, h // 2 + 2), (w // 2, h - 1),
               (w // 2 - 10, h // 2 + 2)], fill=255)
    m = np.asarray(img, np.float32) / 255
    rgb = shade_rgb(surface(f['orn'], (w, h), f['orn_tint'], 51), bevel(m, 3, strength=1.2), hi=0.4)
    fade = np.clip(np.minimum(np.linspace(0, 4, w), np.linspace(4, 0, w)), 0, 1)[None, :]
    return compose((rgb, m * fade), size=(w, h))


def corner(f, s=96):
    img = Image.new('L', (s, s), 0); d = ImageDraw.Draw(img)
    d.polygon([(0, 0), (s - 1, 0), (s - 1, 10), (22, 14), (14, 22), (10, s - 1), (0, s - 1)], fill=255)
    d.ellipse((6, 6, 30, 30), fill=255)
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(0.5)), np.float32) / 255
    rgb = shade_rgb(surface(f['orn'], (s, s), f['orn_tint'], 61), bevel(m, 5, strength=1.5), hi=0.4)
    return compose((rgb, m), size=(s, s))


COLORS = {
    'crypt': dict(title=(232, 226, 210), text=(214, 210, 200), muted=(150, 152, 162), accent=(118, 214, 232)),
    'kingdoms': dict(title=(242, 228, 192), text=(222, 218, 208), muted=(162, 162, 172), accent=(226, 190, 96)),
    'tribes': dict(title=(240, 222, 192), text=(224, 212, 198), muted=(172, 152, 132), accent=(222, 120, 54)),
}


def kit_uss(kit):
    """SovHud_Kit.uss: per-faction textures (9-slice borders from kit.json) and colour variables."""
    b = kit['borders']
    def sl(v):
        l, t, r, bo = (v, v, v, v) if isinstance(v, int) else v
        return f'-unity-slice-left: {l}; -unity-slice-top: {t}; -unity-slice-right: {r}; -unity-slice-bottom: {bo};'
    rgb = lambda c: f'rgb({c[0]},{c[1]},{c[2]})'
    L = ['/* GENERATED by tools/ui/vis_frames.py - do not edit by hand. VIS-04 faction kit (textures + colours). */']
    for f in FACTIONS:
        c = COLORS[f]; px = f'.faction-{f}'; res = lambda n: f'resource("UI/V2/{f}/{n}")'
        L.append(f'{px} {{ --title: {rgb(c["title"])}; --text: {rgb(c["text"])}; --muted: {rgb(c["muted"])}; --accent: {rgb(c["accent"])}; }}')
        L.append(f'{px} .sov-panel {{ background-image: {res("panel")}; {sl(b["panel"])} }}')
        L.append(f'{px} .sov-console {{ background-image: {res("console")}; {sl(44)} }}')
        L.append(f'{px} .sov-panel-thin, {px} .sov-hero {{ background-image: {res("panel_thin")}; {sl(b["panel_thin"])} }}')
        L.append(f'{px} .sov-corner {{ background-image: {res("corner")}; }}')
        L.append(f'{px} .sov-sep {{ background-image: {res("separator")}; -unity-background-scale-mode: stretch-to-fill; }}')
        L.append(f'{px} .sov-bar__frame {{ background-image: {res("bar_frame")}; {sl(b["bar"])} }}')
        L.append(f'{px} .sov-portrait__frame {{ background-image: {res("portrait")}; {sl(b["portrait"])} }}')
        L.append(f'{px} .sov-portrait--round .sov-portrait__frame {{ background-image: {res("portrait_round")}; {sl(0)} -unity-background-scale-mode: stretch-to-fill; }}')
        L.append(f'{px} .sov-minimap__frame {{ background-image: {res("minimap_ring")}; -unity-background-scale-mode: stretch-to-fill; }}')
        L.append(f'{px} .sov-boss__col {{ background-image: {res("boss")}; {sl(b["boss"])} }}')
        L.append(f'{px} .sov-btn {{ background-image: {res("btn_normal")}; {sl(b["button"])} }}')
        for st in ['cooldown', 'selected', 'hover', 'pressed', 'warning', 'critical', 'disabled']:
            L.append(f'{px} .sov-btn.is-{st} {{ background-image: {res("btn_" + st)}; }}')
        L.append(f'{px} .sov-btn--seal {{ background-image: {res("portrait_round")}; {sl(0)} -unity-background-scale-mode: stretch-to-fill; }}')
        for st, tint in [('hover', c['accent']), ('selected', c['accent']), ('warning', (226, 162, 64)), ('critical', (214, 58, 52)), ('disabled', (90, 90, 96))]:
            L.append(f'{px} .sov-btn--seal.is-{st} {{ background-image: {res("portrait_round")}; -unity-background-image-tint-color: {rgb(tint)}; }}')
        L.append(f'{px} .sov-hero.is-selected {{ background-image: {res("btn_selected")}; {sl(b["button"])} }}')
        L.append(f'{px} .sov-hero.is-critical {{ background-image: {res("btn_critical")}; {sl(b["button"])} }}')
        L.append(f'{px} .sov-hero.is-warning {{ background-image: {res("btn_warning")}; {sl(b["button"])} }}')
    return '\n'.join(L) + '\n'


def main():
    kit = {'borders': {'panel': 40, 'panel_thin': 18, 'button': 24, 'portrait': 30, 'bar': [10, 8, 10, 8], 'boss': [64, 40, 64, 40], 'tooltip': 20},
           'states': ['normal', 'hover', 'pressed', 'selected', 'disabled', 'cooldown', 'warning', 'critical'], 'factions': list(FACTIONS)}
    fills = {'hp': (64, 168, 72), 'hp_foe': (178, 52, 44), 'hp_boss': (150, 28, 30), 'mana': (52, 104, 214), 'rage': (196, 44, 36),
             'energy': (222, 196, 64), 'focus': (196, 128, 54), 'cast': (214, 176, 96), 'cast_locked': (128, 132, 140), 'will': (110, 206, 226),
             'rep': (150, 104, 196), 'xp': (130, 80, 190)}
    for name, f in FACTIONS.items():
        d = OUT / name
        d.mkdir(parents=True, exist_ok=True)
        plate(f, 256, 256, rim=16, cut=20, seed=1).save(d / 'panel.png')
        plate(f, 128, 128, rim=7, cut=9, studs=False, orn=False, seed=2, interior_alpha=0.80).save(d / 'panel_thin.png')
        plate(f, 128, 128, rim=5, cut=6, studs=False, orn=False, seed=3, interior_alpha=0.96).save(d / 'tooltip.png')
        for st in kit['states']:
            button(f, st).save(d / f'btn_{st}.png')
        portrait_frame(f).save(d / 'portrait.png')
        portrait_frame(f, round_=True).save(d / 'portrait_round.png')
        portrait_frame(f, 512, round_=True).save(d / 'minimap_ring.png')
        bar_frame(f).save(d / 'bar_frame.png')
        boss_frame(f).save(d / 'boss.png')
        separator(f).save(d / 'separator.png')
        corner(f).save(d / 'corner.png')
        plate(f, 512, 256, rim=18, cut=28, seed=9).save(d / 'console.png')
        print(name, 'ok')
    fd = OUT / 'fills'
    fd.mkdir(parents=True, exist_ok=True)
    for k, c in fills.items():
        bar_fill(c).save(fd / f'{k}.png')
    (OUT / 'kit.json').write_text(json.dumps(kit, indent=1), encoding='utf-8')
    (OUT / 'SovHud_Kit.uss').write_text(kit_uss(kit), encoding='utf-8')
    print('kit ->', OUT)


if __name__ == '__main__':
    main()

"""CP030 UI-02/UI-06: procedural 9-slice frame textures for the three HUD theme directions.

Writes Unity/.../Resources/UI/Themes/<A|B|C>/{panel,portrait,bar,console}.png.
Original procedural art (no external assets, no copied ornaments); status TECHNICAL PLACEHOLDER /
ART REVIEW REQUIRED - the owner picks the direction (PD-003) before hand-painted production frames.
Border sizes must match the -unity-slice-* values in DsHud_Theme<X>.uss.

    python tools/ui/gen_hud_frames.py
"""
import math
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "Unity", "DUNGEON SOVEREIGN", "Assets",
                    "DungeonSovereign", "Resources", "UI", "Themes")


def noise(size, seed, amp, base):
    rnd = random.Random(seed)
    w, h = size
    small = Image.new("L", (max(1, w // 6), max(1, h // 6)))
    small.putdata([max(0, min(255, base + rnd.randint(-amp, amp))) for _ in range(small.width * small.height)])
    fine = Image.new("L", size)
    fine.putdata([max(0, min(255, rnd.randint(-amp // 2, amp // 2) + 128)) for _ in range(w * h)])
    coarse = small.resize(size, Image.BICUBIC)
    return Image.blend(coarse, fine, 0.25)


def tint(gray, dark, light):
    """Map a grayscale image to a two-colour ramp (RGB tuples)."""
    lut = [tuple(int(dark[c] + (light[c] - dark[c]) * i / 255) for c in range(3)) for i in range(256)]
    rgb = Image.new("RGB", gray.size)
    rgb.putdata([lut[v] for v in gray.getdata()])
    return rgb


def frame_mask(size, border, radius=0):
    w, h = size
    m = Image.new("L", size, 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=255)
    d.rounded_rectangle([border, border, w - 1 - border, h - 1 - border], radius=max(0, radius - border // 2), fill=0)
    return m


def bevel(img, mask, strength=60):
    """Light from the top-left, shade bottom-right inside the mask."""
    hi = mask.filter(ImageFilter.GaussianBlur(1.2))
    off_a = Image.new("L", mask.size, 0); off_a.paste(hi, (1, 1))
    off_b = Image.new("L", mask.size, 0); off_b.paste(hi, (-1, -1))
    light = Image.eval(Image.composite(Image.new("L", mask.size, 0), hi, off_a), lambda v: min(255, v * strength // 100))
    dark = Image.eval(Image.composite(Image.new("L", mask.size, 0), hi, off_b), lambda v: min(255, v * strength // 100))
    out = Image.composite(Image.new("RGB", mask.size, (255, 240, 210)), img, light)
    out = Image.composite(Image.new("RGB", mask.size, (0, 0, 0)), out, dark)
    return out


def interior(size, rgba):
    return Image.new("RGBA", size, rgba)


def diamond(d, cx, cy, r, fill, outline=None):
    d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=fill, outline=outline)


def rivet(img, cx, cy, r, metal_dark, metal_light):
    d = ImageDraw.Draw(img)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=metal_dark + (255,))
    d.ellipse([cx - r + 1, cy - r + 1, cx + r - 2, cy + r - 2], fill=metal_light + (255,))
    d.ellipse([cx - r + 2, cy - r + 2, cx + r - 3, cy + r - 3], fill=tuple((a + b) // 2 for a, b in zip(metal_dark, metal_light)) + (255,))


# ---------------------------------------------------------------- theme A: carved stone + bronze
def stone_panel(size, border, seed, inner=(14, 13, 12, 214)):
    w, h = size
    g = noise(size, seed, 46, 118)
    stone = tint(g, (38, 36, 34), (138, 130, 118))
    mask = frame_mask(size, border, radius=6)
    stone = bevel(stone, mask, 70)
    out = interior(size, inner)
    out.paste(stone, (0, 0), mask)
    d = ImageDraw.Draw(out)
    # bronze inlay line inside the stone band
    b2 = border - 5
    d.rounded_rectangle([b2, b2, w - 1 - b2, h - 1 - b2], radius=3, outline=(176, 128, 62, 255), width=2)
    d.rounded_rectangle([b2 + 2, b2 + 2, w - 3 - b2, h - 3 - b2], radius=2, outline=(70, 46, 20, 200), width=1)
    # chiselled corner diamonds
    for cx, cy in [(border // 2, border // 2), (w - 1 - border // 2, border // 2), (border // 2, h - 1 - border // 2), (w - 1 - border // 2, h - 1 - border // 2)]:
        diamond(d, cx, cy, border // 3 + 1, (196, 150, 80, 255), (60, 40, 18, 255))
        diamond(d, cx, cy, border // 6, (90, 60, 26, 255))
    return out


def stone_console(size, border, seed):
    w, h = size
    out = stone_panel(size, border, seed, inner=(18, 16, 15, 232))
    d = ImageDraw.Draw(out)
    # carved groove along the top edge
    d.line([(border + 6, border + 3), (w - border - 7, border + 3)], fill=(0, 0, 0, 120), width=2)
    return out


# ---------------------------------------------------------------- theme B: gilded cards
def gold_panel(size, border, seed, inner=(10, 9, 14, 200)):
    w, h = size
    g = noise(size, seed, 30, 150)
    gold = tint(g, (92, 62, 22), (238, 198, 112))
    mask = frame_mask(size, border, radius=10)
    gold = bevel(gold, mask, 85)
    out = interior(size, inner)
    out.paste(gold, (0, 0), mask)
    d = ImageDraw.Draw(out)
    d.rounded_rectangle([3, 3, w - 4, h - 4], radius=8, outline=(255, 232, 170, 200), width=1)
    d.rounded_rectangle([border - 2, border - 2, w - border + 1, h - border + 1], radius=5, outline=(48, 30, 10, 255), width=2)
    # filigree corners: small scroll arcs + gem
    for sx, sy in [(1, 1), (-1, 1), (1, -1), (-1, -1)]:
        cx = border if sx > 0 else w - 1 - border
        cy = border if sy > 0 else h - 1 - border
        for k in range(2):
            r = 6 + k * 5
            box = [cx - r, cy - r, cx + r, cy + r]
            start = {(1, 1): 180, (-1, 1): 270, (1, -1): 90, (-1, -1): 0}[(sx, sy)]
            d.arc(box, start, start + 90, fill=(255, 226, 150, 255), width=2)
        gx, gy = cx - sx * border // 2, cy - sy * border // 2
        d.ellipse([gx - 4, gy - 4, gx + 4, gy + 4], fill=(120, 24, 30, 255), outline=(255, 220, 150, 255))
        d.ellipse([gx - 2, gy - 3, gx, gy - 1], fill=(255, 160, 160, 255))
    return out


# ---------------------------------------------------------------- theme C: iron rail
def iron_panel(size, border, seed, inner=(12, 14, 17, 210)):
    w, h = size
    g = noise(size, seed, 38, 110)
    iron = tint(g, (30, 32, 36), (122, 126, 132))
    mask = frame_mask(size, border, radius=2)
    iron = bevel(iron, mask, 60)
    out = interior(size, inner)
    out.paste(iron, (0, 0), mask)
    d = ImageDraw.Draw(out)
    d.rectangle([border - 2, border - 2, w - border + 1, h - border + 1], outline=(8, 8, 10, 255), width=2)
    # rust streaks
    rnd = random.Random(seed)
    for _ in range(max(2, w // 40)):
        x = rnd.randint(border, w - border)
        d.line([(x, 1), (x + rnd.randint(-2, 2), border - 2)], fill=(120, 60, 30, 90), width=1)
    for cx, cy in [(border // 2, border // 2), (w - 1 - border // 2, border // 2), (border // 2, h - 1 - border // 2), (w - 1 - border // 2, h - 1 - border // 2)]:
        rivet(out, cx, cy, max(3, border // 3), (40, 42, 46), (170, 174, 180))
    return out


def ring_portrait(size, border, metal_dark, metal_light, seed, square=False, gem=None):
    """Portrait frame with a transparent centre (the live RenderTexture shows through)."""
    w, h = size
    g = noise(size, seed, 34, 140)
    metal = tint(g, metal_dark, metal_light)
    mask = Image.new("L", size, 0)
    d = ImageDraw.Draw(mask)
    if square:
        d.rounded_rectangle([0, 0, w - 1, h - 1], radius=8, fill=255)
        d.rounded_rectangle([border, border, w - 1 - border, h - 1 - border], radius=4, fill=0)
    else:
        d.ellipse([0, 0, w - 1, h - 1], fill=255)
        d.ellipse([border, border, w - 1 - border, h - 1 - border], fill=0)
    metal = bevel(metal, mask, 80)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(metal, (0, 0), mask)
    dd = ImageDraw.Draw(out)
    if square:
        dd.rounded_rectangle([border - 2, border - 2, w - border + 1, h - border + 1], radius=4, outline=(0, 0, 0, 230), width=2)
    else:
        dd.ellipse([border - 2, border - 2, w - border + 1, h - border + 1], outline=(0, 0, 0, 230), width=2)
    if gem:
        cx = w // 2
        dd.polygon([(cx, h - 2), (cx + 9, h - border // 2 - 2), (cx, h - border - 4), (cx - 9, h - border // 2 - 2)], fill=gem + (255,), outline=(20, 12, 6, 255))
    return out


def bar_frame(size, border, dark, light, seed):
    w, h = size
    g = noise(size, seed, 24, 130)
    m = tint(g, dark, light)
    mask = frame_mask(size, border, radius=3)
    m = bevel(m, mask, 70)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(m, (0, 0), mask)
    return out


def save(img, theme, name):
    d = os.path.join(ROOT, theme)
    os.makedirs(d, exist_ok=True)
    p = os.path.join(d, name + ".png")
    img.save(p, optimize=True)
    return p


def main():
    out = []
    # A · Konsola (stone + bronze)
    out.append(save(stone_panel((128, 128), 20, 11), "A", "panel"))
    out.append(save(stone_console((256, 128), 24, 12), "A", "console"))
    out.append(save(ring_portrait((128, 128), 14, (70, 46, 20), (214, 160, 86), 13, square=False, gem=(170, 40, 34)), "A", "portrait"))
    out.append(save(bar_frame((64, 24), 4, (50, 34, 16), (196, 146, 76), 14), "A", "bar"))
    # B · Złocone karty (gilded)
    out.append(save(gold_panel((128, 128), 18, 21), "B", "panel"))
    out.append(save(gold_panel((256, 128), 18, 22, inner=(10, 9, 14, 0)), "B", "console"))
    out.append(save(ring_portrait((128, 128), 12, (96, 64, 22), (250, 214, 130), 23, square=True, gem=(36, 90, 150)), "B", "portrait"))
    out.append(save(bar_frame((64, 24), 4, (90, 60, 20), (246, 210, 128), 24), "B", "bar"))
    # C · Żelazna szyna (iron + rivets)
    out.append(save(iron_panel((128, 128), 14, 31), "C", "panel"))
    out.append(save(iron_panel((256, 64), 12, 32, inner=(12, 14, 17, 236)), "C", "console"))
    out.append(save(ring_portrait((128, 128), 10, (34, 36, 40), (160, 166, 172), 33, square=True), "C", "portrait"))
    out.append(save(bar_frame((64, 24), 3, (28, 30, 34), (140, 146, 152), 34), "C", "bar"))
    for p in out:
        print(os.path.relpath(p, os.path.join(os.path.dirname(__file__), "..", "..")).replace("\\", "/"))
    return 0


if __name__ == "__main__":
    sys.exit(main())

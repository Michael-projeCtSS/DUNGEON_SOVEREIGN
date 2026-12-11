"""CP026 (GD CP025 §3): armour material breakup without new generation.

Meshy part maps give metal and leather one flat, high smoothness (0.6-0.74), so the plates read as mirrors and the
leather as plastic. This rebuilds the smoothness (alpha of T_*_MetallicSmoothness.png) from data the part already has:

  metal  : 0.32 base + polished edges/ornaments (normal-map gradient) - dirt in cavities (base colour darker than
           its surroundings), clamped 0.10..0.62
  other  : leather/cloth min(source, 0.30), duller in cavities

Parts without a metallic map (helmet, pauldron) get an ESTIMATED metal mask from the base colour (unsaturated steel,
warm saturated brass). Originals are kept once as *_orig.png and every run starts from them (idempotent).

usage: python tools/art/u09_metal_wear.py <dir> <ID prefix, e.g. T_HERO_TANK_C_> [--report out.json]
"""
import json
import os
import sys

from PIL import Image, ImageChops, ImageFilter, ImageOps, ImageStat


def edges(normal):
    r, g, _ = normal.convert("RGB").split()
    e = ImageChops.lighter(r.filter(ImageFilter.FIND_EDGES), g.filter(ImageFilter.FIND_EDGES))
    e = e.filter(ImageFilter.GaussianBlur(1.5))
    return ImageOps.autocontrast(e, cutoff=1)


def cavity(base):
    lum = ImageOps.grayscale(base.convert("RGB"))
    blur = lum.filter(ImageFilter.GaussianBlur(10))
    d = ImageChops.subtract(blur, lum)                         # darker than the neighbourhood
    return ImageOps.autocontrast(d.filter(ImageFilter.GaussianBlur(1)), cutoff=1)


def metal_estimate(base):
    h, s, v = base.convert("RGB").convert("HSV").split()
    bright = v.point(lambda x: 255 if x > 70 else 0)
    steel = ImageChops.multiply(s.point(lambda x: min(255, max(0, (90 - x) * 4))), bright)
    brass = ImageChops.multiply(ImageChops.multiply(h.point(lambda x: 255 if 18 < x < 45 else 0), s.point(lambda x: 255 if x > 110 else 0)),
                                v.point(lambda x: 255 if x > 120 else 0))
    return ImageChops.lighter(steel, brass).filter(ImageFilter.GaussianBlur(1.5))


def process(folder, prefix, tag):
    ms_path = os.path.join(folder, f"{prefix}{tag}_MetallicSmoothness.png")
    orig = ms_path.replace(".png", "_orig.png")
    base = Image.open(os.path.join(folder, f"{prefix}{tag}_BaseColor.png")).convert("RGB")
    size = base.size
    n_path = os.path.join(folder, f"{prefix}{tag}_Normal.png")
    normal = Image.open(n_path).convert("RGB").resize(size) if os.path.exists(n_path) else None
    marker = orig + ".estimated"
    if os.path.exists(ms_path) and not os.path.exists(orig):
        Image.open(ms_path).save(orig)
    if not os.path.exists(orig):                     # no metallic map from the source: estimate one, keep it as the source
        m = metal_estimate(base)
        Image.merge("RGBA", (m, m, m, Image.new("L", size, 90))).save(orig)
        open(marker, "w").close()
    estimated = os.path.exists(marker)
    src = Image.open(orig).convert("RGBA").resize(size)
    metal, _, _, smooth = src.split()
    e = edges(normal) if normal else Image.new("L", size, 0)
    c = cavity(base)
    const = lambda v: Image.new("L", size, v)
    new_metal = ImageChops.subtract(ImageChops.add(const(82), e.point(lambda v: int(v * 0.28))), c.point(lambda v: int(v * 0.18)))
    new_metal = new_metal.point(lambda v: min(158, max(26, v)))
    new_other = ImageChops.subtract(ImageChops.darker(smooth, const(76)), c.point(lambda v: int(v * 0.09)))
    alpha = Image.composite(new_metal, new_other, metal)
    out = Image.merge("RGBA", (metal, metal, metal, alpha))
    out.save(ms_path)
    mask = metal.point(lambda v: 255 if v > 127 else 0)
    def mean(img, m=None):
        st = ImageStat.Stat(img, m) if m is None or ImageStat.Stat(m).mean[0] > 0 else None
        return round(st.mean[0] / 255, 3) if st else None
    before = smooth if not estimated else None
    return {
        "part": tag, "estimated_metal_mask": estimated,
        "metal_fraction": round(ImageStat.Stat(mask).mean[0] / 255, 3),
        "smoothness_metal_before": mean(before, mask) if before else None,
        "smoothness_metal_after": mean(alpha, mask),
        "smoothness_other_before": mean(before, ImageOps.invert(mask)) if before else None,
        "smoothness_other_after": mean(alpha, ImageOps.invert(mask)),
    }


def main():
    folder, prefix = sys.argv[1], sys.argv[2]
    report = sys.argv[sys.argv.index("--report") + 1] if "--report" in sys.argv else None
    tags = sorted({f[len(prefix):].rsplit("_", 1)[0] for f in os.listdir(folder) if f.startswith(prefix) and f.endswith("_BaseColor.png")})
    skip = {"BODY", "HAIR", "BEARD"}
    rows = [process(folder, prefix, t) for t in tags if t not in skip]
    for r in rows:
        print(r)
    if report:
        with open(report, "w", encoding="utf-8") as fh:
            json.dump({"tool": "tools/art/u09_metal_wear.py", "parts": rows}, fh, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()

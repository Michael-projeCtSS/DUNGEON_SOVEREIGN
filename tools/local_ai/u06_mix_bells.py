"""U06 · owner's MIX for the Death Sovereign: base DS-B-HALO_s2 (glacier cathedral king) + the cracked bronze bell of DS-A.

Paint-over, because FLUX Schnell cannot inpaint small new objects: a rough bronze bell is drawn as a blockout (hanging from
the glaive, and as the belt clasp), the 512 px crop around them is upscaled 2x and refined by img2img at low denoise, then
pasted back only inside a feathered mask around the bells. Every pixel outside that mask is the original concept.
python tools/local_ai/u06_mix_bells.py
"""
import shutil
import time
from pathlib import Path
from uuid import uuid4
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from asset_factory import COMFY, ROOT, exclusive, graph, submit
from gpu_guard import wait_for

D = ROOT / 'reports/U06/concepts'
BASE = D / 'ds/DS-B-HALO_s2_R_C.png'
CROP = (220, 480, 732, 992)                      # full-res box holding both bell spots
PROMPT = ('Close-up of a colossal undead lich king in dark navy plate armour with white fur collar and a long icy beard, '
          'holding a glaive; a cracked dark bronze funeral bell hangs on a short iron chain from the glaive shaft, its crack '
          'glowing cold cyan; his belt clasp is a small cracked bronze funeral bell in gold filigree. Stylized hand-painted '
          'heroic dark fantasy MMORPG concept art, crisp highlights on metal, painterly brushwork.')


def shaded_bell(img, cx, top, w, h):
    """Bell with a horizontal bronze gradient (dark edges, bright left-centre band) composited through its silhouette."""
    sil = Image.new('L', img.size, 0)
    bell(ImageDraw.Draw(sil), cx, top, w, h, crack=False, mono=True)
    grad = Image.new('RGB', img.size)
    gd = ImageDraw.Draw(grad)
    for x in range(int(cx - w * 0.55), int(cx + w * 0.55) + 1):
        t = (x - (cx - w * 0.2)) / (w * 0.7)
        v = max(0.0, 1 - abs(t)) ** 1.5
        gd.line([(x, 0), (x, img.height)], fill=(int(40 + 150 * v), int(26 + 100 * v), int(14 + 52 * v)))
    img.paste(grad, (0, 0), sil.filter(ImageFilter.GaussianBlur(1)))
    d = ImageDraw.Draw(img)
    d.ellipse((cx - w * 0.42, top + h * 0.87, cx + w * 0.42, top + h * 0.97), fill=(20, 70, 82))
    d.line([(cx + w * 0.05, top + h * 0.2), (cx + w * 0.12, top + h * 0.45), (cx + w * 0.04, top + h * 0.6),
            (cx + w * 0.16, top + h * 0.88)], fill=(140, 245, 255), width=max(2, int(w * 0.035)))
    d.ellipse((cx - w * 0.1, top, cx + w * 0.1, top + h * 0.16), outline=(90, 80, 70), width=max(2, int(w * 0.05)))


def bell(d, cx, top, w, h, crack=True, mono=False):
    """Bronze funeral bell blockout: crown loop, shoulder, flaring waist, rim; dark-to-light bronze, cyan crack."""
    pts = [(cx - w * 0.18, top + h * 0.12), (cx + w * 0.18, top + h * 0.12), (cx + w * 0.30, top + h * 0.45),
           (cx + w * 0.50, top + h * 0.92), (cx - w * 0.50, top + h * 0.92), (cx - w * 0.30, top + h * 0.45)]
    if mono:
        d.polygon(pts, fill=255); d.ellipse((cx - w * 0.5, top + h * 0.84, cx + w * 0.5, top + h * 1.0), fill=255)
        return
    d.polygon(pts, fill=(96, 62, 30))
    d.polygon([(cx - w * 0.12, top + h * 0.15), (cx - w * 0.02, top + h * 0.15), (cx - w * 0.16, top + h * 0.88),
               (cx - w * 0.36, top + h * 0.88)], fill=(170, 120, 62))          # highlight band
    d.ellipse((cx - w * 0.5, top + h * 0.84, cx + w * 0.5, top + h * 1.0), fill=(58, 36, 18))
    d.ellipse((cx - w * 0.42, top + h * 0.87, cx + w * 0.42, top + h * 0.97), fill=(20, 60, 70))
    d.ellipse((cx - w * 0.1, top, cx + w * 0.1, top + h * 0.16), outline=(80, 70, 60), width=max(2, int(w * 0.05)))
    if crack:
        d.line([(cx + w * 0.05, top + h * 0.2), (cx + w * 0.12, top + h * 0.45), (cx + w * 0.04, top + h * 0.6),
                (cx + w * 0.16, top + h * 0.88)], fill=(120, 240, 255), width=max(2, int(w * 0.04)))


def run(seeds=((0.62, 811), (0.66, 812), (0.7, 813), (0.74, 814))):
    src = Image.open(BASE).convert('RGB')
    crop = src.crop(CROP)
    block = crop.copy()
    d = ImageDraw.Draw(block)
    # glaive bell (full res ~ x 300-455, y 560-790): chain from the shaft at x~295
    gx, gy = 378 - CROP[0], 600 - CROP[1]
    d.line([(296 - CROP[0], 575 - CROP[1]), (gx, gy)], fill=(70, 70, 76), width=6)
    shaded_bell(block, gx, gy, 120, 165)
    # belt clasp bell over the skull clasp (full res ~ x 590-700, y 800-905)
    shaded_bell(block, 620 - CROP[0], 790 - CROP[1], 96, 106)
    m = Image.new('L', crop.size, 0)
    md = ImageDraw.Draw(m)
    md.rectangle((gx - 85, 565 - CROP[1], gx + 85, gy + 190), fill=255)
    md.rectangle((620 - CROP[0] - 64, 780 - CROP[1], 620 - CROP[0] + 64, 790 - CROP[1] + 118), fill=255)
    m = m.filter(ImageFilter.GaussianBlur(9))
    out_dir = D / 'ds_mix'
    out_dir.mkdir(exist_ok=True)
    big = block.resize((1024, 1024), Image.LANCZOS)
    for k, (dn, seed) in enumerate(seeds):
        tag = uuid4().hex[:8]
        big.save(COMFY / 'input' / f'u06bell_{tag}.png')
        wf = graph('flux_concept_api.json')
        wf['2']['inputs']['text'] = PROMPT
        del wf['4']
        wf['20'] = {'class_type': 'LoadImage', 'inputs': {'image': f'u06bell_{tag}.png'}}
        wf['22'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['20', 0], 'vae': ['1', 2]}}
        wf['5']['inputs'].update(latent_image=['22', 0], denoise=dn, steps=4, seed=seed)
        prefix = f'DS_factory/U06/mixbell_{tag}'
        wf['7']['inputs']['filename_prefix'] = prefix
        wait_for(1.5, 3.0, tag=f'mix bell {k}')
        files = submit(wf, prefix, 600, out_dir / '.last.json')
        ref = Image.open(next(f for f in files if f.suffix == '.png')).convert('RGB').resize(crop.size, Image.LANCZOS)
        merged = src.copy()
        merged.paste(Image.composite(ref, crop, m), CROP[:2])
        out = out_dir / f'DS-MIX_p{k}_d{int(dn * 100)}.png'
        merged.save(out)
        changed = ImageChops.difference(src, merged).convert('L').point(lambda v: 255 if v > 6 else 0).getbbox()
        print(out.name, 'changed bbox', changed, flush=True)
    (out_dir / '.last.json').unlink(missing_ok=True)
    block.save(out_dir / '_blockout_crop.png')


if __name__ == '__main__':
    for f in list((D / 'ds_mix').glob('DS-MIX_b*.png')) + list((D / 'ds_mix').glob('DS-MIX_p*.png')):
        f.unlink()
    with exclusive():
        run()

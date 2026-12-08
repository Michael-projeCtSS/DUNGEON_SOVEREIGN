"""U03 FINAL · clean single-figure references (2D only, local ComfyUI, 0 zl).

python tools/local_ai/u03f_refs.py board --base troll_m --board 1 --box 0,95,315,710
python tools/local_ai/u03f_refs.py inpaint --base orc_m --src <png> --mask "e:.5,.14,.065,.075;-e:.5,.155,.035,.035;r:.15,.26,.24,.35" --take 1
python tools/local_ai/u03f_refs.py i2i --base troll_m --src <png rel to ROOT> --denoise 0.45 --seeds 3 --take 1 [--steps 8]

board: crops the FRONT figure of an owner reference board (text, other views, close-ups and legend stay out), mattes it
       with BiRefNet, composites it on flat grey on a portrait canvas -> .local/u03f/refs/<base>/board_front.png
inpaint: detail-preserving neutralisation. The source is scaled 2x (lanczos, to a multiple of 16); masked pixels are
       prefilled from their side of the silhouette, FLUX img2img renders the whole prefilled image for coherent context,
       and only the masked region of that render is composited back (feathered): every pixel outside the mask is the
       original reference pixel (no global re-render, no loss of detail or identity outside the edit).
       Mask shapes in source-normalised coordinates: e:cx,cy,rx,ry (ellipse), r:x0,y0,x1,y1 (rectangle); a leading '-'
       subtracts the shape. -> .local/u03f/refs/<base>/inp_t<take>_s<k>.png and inp_t<take>_mask.png
i2i:   FLUX Schnell img2img with the master prompt + the race/sex anatomy text -> .local/u03f/refs/<base>/i2i_t<take>_s<k>.png
FLUX Schnell runs at CFG 1: the owner's negative prompt cannot be applied as a negative conditioning; its content is
covered by explicit positive wording and by the GATE A review. The brand name from the owner's master prompt is not
sent to the generator (original interpretations, no imitation of a specific game's characters).
"""
import argparse
import shutil
import sys
from pathlib import Path
from uuid import uuid4

sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

from asset_factory import COMFY, ROOT, exclusive
from u03_factory import GREY, digest, flux, ledger_add, matte, seconds

LOCAL = ROOT / '.local/u03f'
TSRC = None    # optional x0,y0,x1,y1 patch tiled into figure holes
COVER = 0.97   # texture transplant: share of the shifted hole that must land on known figure pixels
NOPREFILL = False   # --noprefill: sampler input = composed original pixels (blend pass)

MASTER = ('high-quality original heroic fantasy MMORPG playable character base, stylized fantasy anatomy with an '
          'exceptionally recognizable racial silhouette, expressive adult facial features, detailed sculpted facial '
          'structure, clearly defined hands, anatomically consistent feet, detailed skin texture, rich but controlled '
          'surface detail, natural material variation, professional character art, clean neutral symmetrical A-pose, '
          'full body visible from head to toes, arms separated from the torso, straight elbows, relaxed open hands, '
          'clearly separated fingers, neutral facial expression, clean flat grey studio background, soft uniform '
          'lighting, front view, single character, no accessories, no equipment, no jewelry, no armor, no tattoos, '
          'no text, minimal plain neutral undergarment')

RACE = {
    'orc_m': 'adult male orc, olive green skin, massive heavy muscular build, very broad shoulders, thick neck, heavy square '
             'jaw with two lower tusks, heavy brow ridge, pointed ears, large hands with five thick separated fingers, bald '
             'head, no beard, plain dark loincloth',
    'troll_m': 'adult male jungle troll, very tall lean wiry body, slightly hunched back, extremely long arms and very long '
               'forearms, huge long hands with only three thick long fingers including the thumb, large feet with two big toes, '
               'two large curved tusks growing up from the lower jaw, long hooked nose, very long pointed ears swept outward '
               'and back, high strong cheekbones, bald head, mottled teal blue skin with darker spots, pores and wrinkles, '
               'plain dark loincloth',
    'troll_f': 'adult female jungle troll woman, very tall lean athletic feminine body, slightly hunched, extremely long arms '
               'and very long forearms, long hands with only three long fingers including the thumb, large feet with two big '
               'toes, two curved tusks growing up from the lower jaw, long nose, very long pointed ears swept back, strong '
               'cheekbones, fierce predatory troll face, bald head, mottled teal blue skin with darker spots, plain dark '
               'chest band and briefs',
    'minotaur_m': 'adult male bull-folk, huge massive broad body, enormous chest, heavy shoulders and thick neck, wide bovine head '
                  'with a big broad bovine muzzle and nostrils, cattle ears, large naturally curved horns, short brown fur over '
                  'the whole body with natural growth direction, lighter longer fur tufts on shoulders forearms and lower legs, '
                  'cloven hooves, big hands with thick fingers, short natural fur on the head without long mane, no beard, '
                  'plain dark loincloth, tail with a tuft',
    'minotaur_f': 'adult female bull-folk woman of the same race, strong massive athletic feminine body, broad shoulders, wide '
                  'bovine head with a broad bovine muzzle and nostrils, cattle ears, curved horns, short brown fur over the whole '
                  'body, lighter fur pattern, longer fur tufts on forearms and lower legs, cloven hooves, big strong hands, short '
                  'natural fur on the head, no long hair, no braids, plain dark chest band and briefs, tail with a tuft',
    'werewolf_f': 'adult female werewolf, anthropomorphic wolf beast woman, full wolf head with a long wolf muzzle, black nose, '
                  'tall wolf ears, sharp fangs, thick grey fur covering the entire body including chest and belly, athletic '
                  'predatory feminine build, clawed hands with five fingers, digitigrade wolf legs with clawed paws, no human '
                  'face, plain dark chest band and briefs',
    'werewolf_m': 'adult male werewolf, anthropomorphic wolf beast, full wolf head with a long wolf muzzle, tall wolf ears, '
                  'sharp fangs, thick grey fur covering the entire body including the chest and belly, powerful athletic '
                  'build, clawed hands with five fingers, digitigrade wolf legs with clawed paws, plain dark loincloth',
    'ogre_m': 'adult male ogre, monumental huge heavy body, big head, wide heavy underbite jaw with two lower tusks, broad '
              'flat nose, small deep-set eyes, heavy brow, thick neck, enormous round belly with strong muscle under natural '
              'body fat, very thick arms and forearms, huge hands with five thick separated fingers, short thick legs, big '
              'feet with five toes, tan grey-pink weathered skin with warts and creases, bald head, no beard, plain dark loincloth',
    'ogre_f': 'adult female ogre woman, huge very massive heavy body, big head, wide heavy jaw with two small lower tusks, '
              'broad flat nose, small eyes, thick neck, wide torso, mix of strong muscle and natural body fat, round belly, '
              'very thick forearms, huge hands with five separated fingers, big feet, tan grey-pink skin, bald head, '
              'plain dark chest band and briefs',
}


def board(base, n, box):
    src = Image.open(LOCAL / 'owner_refs' / f'{n}.png').convert('RGB').crop(box)
    big = src.resize((src.width * 3, src.height * 3), Image.Resampling.LANCZOS)
    m = np.asarray(matte(big, base)) > 128
    lab, k = ndimage.label(m)
    sizes = ndimage.sum(m, lab, range(1, k + 1))
    m = lab == int(np.argmax(sizes)) + 1
    ys, xs = np.nonzero(m)
    b = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    mask = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)).crop(b)
    fig = Image.composite(big.crop(b), Image.new('RGB', mask.size, GREY), mask)
    H = int(fig.height / 0.92); W = max(int(H * 0.75), int(fig.width / 0.9))
    canvas = Image.new('RGB', (W, H), GREY)
    canvas.paste(fig, ((W - fig.width) // 2, (H - fig.height) // 2))
    out = LOCAL / 'refs' / base / 'board_front.png'
    out.parent.mkdir(parents=True, exist_ok=True)
    canvas.resize((768, 1024), Image.Resampling.LANCZOS).save(out)
    print(out.relative_to(ROOT).as_posix(), fig.size)


def i2i(base, src, denoise, seeds, take, steps, extra=''):
    out = LOCAL / 'refs' / base
    out.mkdir(parents=True, exist_ok=True)
    prompt = RACE[base] + ', ' + MASTER + (', ' + extra if extra else '')
    im = Image.open(ROOT / src).convert('RGB')
    s = 1024 / max(im.size)
    size = (int(im.width * s) // 16 * 16, int(im.height * s) // 16 * 16)
    token = f'DS_U03F_{base}_{uuid4().hex[:8]}.png'
    im.save(COMFY / 'input' / token)
    for k in range(seeds):
        seed = 970000 + take * 1000 + k * 17 + sum(map(ord, base))
        png, job = flux(prompt, seed, size, f'DS_factory/U03F/{base}_{uuid4().hex[:8]}', out / 'last-job.json',
                        image=token, denoise=denoise, steps=steps)
        dest = out / f'i2i_t{take}_s{k}.png'
        shutil.copyfile(png, dest)
        ledger_add(out / 'refs.json', dict(base=base, file=dest.name, source=src, denoise=denoise, seed=seed, steps=steps,
                                           size=list(size), prompt=prompt, model='flux1-schnell-fp8.safetensors',
                                           seconds=seconds(job), sha256=digest(dest), paid_pln=0))
        print(base, dest.name, seconds(job), 's', flush=True)
    (out / 'last-job.json').unlink(missing_ok=True)


def t2i(base, seeds, take, steps, extra='', size=(1024, 1536)):
    """Text-to-image for a base with no usable high-resolution reference (no source image, FLUX Schnell, local)."""
    out = LOCAL / 'refs' / base
    out.mkdir(parents=True, exist_ok=True)
    prompt = RACE[base] + ', ' + MASTER + (', ' + extra if extra else '')
    for k in range(seeds):
        seed = 980000 + take * 1000 + k * 17 + sum(map(ord, base))
        png, job = flux(prompt, seed, size, f'DS_factory/U03F/{base}_{uuid4().hex[:8]}', out / 'last-job.json', steps=steps)
        dest = out / f't2i_t{take}_s{k}.png'
        shutil.copyfile(png, dest)
        ledger_add(out / 'refs.json', dict(base=base, file=dest.name, source=None, method='t2i', seed=seed, steps=steps,
                                           size=list(size), prompt=prompt, model='flux1-schnell-fp8.safetensors',
                                           seconds=seconds(job), sha256=digest(dest), paid_pln=0))
        print(base, dest.name, seconds(job), 's', flush=True)
    (out / 'last-job.json').unlink(missing_ok=True)


def _shape(d, kind, v, w, h, fill):
    if kind == 'e':
        d.ellipse([(v[0] - v[2]) * w, (v[1] - v[3]) * h, (v[0] + v[2]) * w, (v[1] + v[3]) * h], fill=fill)
    else:
        d.rectangle([v[0] * w, v[1] * h, v[2] * w, v[3] * h], fill=fill)


def prefill(im, mask, spec, base):
    """Masked pixels get a smooth fill from their own side of the silhouette: figure pixels from known figure pixels,
    backdrop pixels from known backdrop (BiRefNet matte, adjusted by be:/br: = force backdrop, fe:/fr: = force figure,
    applied in order), then the cloth shapes c:x0,y0,x1,y1 are painted. FLUX then refines a plausible bald / bare
    layout instead of inventing content (FLUX Schnell is not an inpainting model)."""
    from PIL import ImageDraw
    w, h = im.size
    fig = (np.asarray(matte(im, base)) > 128)
    fm = Image.fromarray((fig * 255).astype(np.uint8))
    d = ImageDraw.Draw(fm)
    for item in filter(None, spec.split(';')):
        kind, vals = item.lstrip('-').split(':')
        if kind[0] in 'bf' and len(kind) == 2:
            _shape(d, kind[1], [float(t) for t in vals.split(',')], w, h, 0 if kind[0] == 'b' else 255)
    fig = np.asarray(fm) > 128
    a = np.asarray(im).astype(float)
    hole = np.asarray(mask) >= 128
    out = a.copy()
    for region in (fig, ~fig):
        known = (region & ~hole).astype(float)
        todo = region & hole
        for sigma in (2, 4, 8, 16, 32, 64):
            num = np.stack([ndimage.gaussian_filter(a[..., c] * known, sigma) for c in range(3)], -1)
            den = ndimage.gaussian_filter(known, sigma)[..., None]
            ok = (den[..., 0] > 0.02) & todo
            out[ok] = (num / np.maximum(den, 1e-6))[ok]
            todo &= ~ok
    # texture transplant: every figure hole component receives the high-frequency layer of the nearest fully known
    # figure patch of the same shape (shift search on a ring of offsets), so the fill carries real skin micro-detail
    hf = a - np.stack([ndimage.gaussian_filter(a[..., c], 3) for c in range(3)], -1)
    holes, n = ndimage.label(fig & hole)
    known_fig = fig & ~hole
    for i in range(1, n + 1):
        ys, xs = np.nonzero(holes == i)
        best = None
        for r in range(8, 400, 8):
            for ang in np.linspace(0, 2 * np.pi, 24, endpoint=False):
                dy, dx = int(round(r * np.sin(ang))), int(round(r * np.cos(ang)))
                yy, xx = ys + dy, xs + dx
                if yy.min() < 0 or xx.min() < 0 or yy.max() >= h or xx.max() >= w:
                    continue
                cover = known_fig[yy, xx].mean()
                if cover > COVER:
                    best = (yy, xx); break
            if best:
                break
        if TSRC:   # explicit texture source: tile the high-frequency layer of this patch (and its colour) over the hole
            x0, y0, x1, y1 = int(TSRC[0] * w), int(TSRC[1] * h), int(TSRC[2] * w), int(TSRC[3] * h)
            out[ys, xs] = a[y0:y1, x0:x1][(ys - ys.min()) % (y1 - y0), (xs - xs.min()) % (x1 - x0)]
            continue
        if best:
            out[ys, xs] += hf[best[0], best[1]]
    filled = Image.fromarray(out.clip(0, 255).astype(np.uint8))
    d = ImageDraw.Draw(filled)
    for item in filter(None, spec.split(';')):
        kind, vals = item.lstrip('-').split(':')
        if kind == 'c':
            _shape(d, 'r', [float(t) for t in vals.split(',')], w, h, (74, 56, 44))
    return filled


def mask_from(spec, size):
    from PIL import ImageDraw
    w, h = size
    m = Image.new('L', size, 0)
    d = ImageDraw.Draw(m)
    for item in filter(None, spec.split(';')):
        if item.split(':')[0] in ('c', 'be', 'br', 'fe', 'fr'):
            continue
        neg = item.startswith('-')
        kind, vals = item.lstrip('-').split(':')
        v = [float(t) for t in vals.split(',')]
        if kind == 'e':
            box = [(v[0] - v[2]) * w, (v[1] - v[3]) * h, (v[0] + v[2]) * w, (v[1] + v[3]) * h]
            d.ellipse(box, fill=0 if neg else 255)
        else:
            d.rectangle([v[0] * w, v[1] * h, v[2] * w, v[3] * h], fill=0 if neg else 255)
    return m


def inpaint(base, src, spec, seeds, take, steps, denoise, extra='', scale=2.0):
    from asset_factory import graph, submit, validate
    from u03_factory import nodes_for
    out = LOCAL / 'refs' / base
    out.mkdir(parents=True, exist_ok=True)
    im = Image.open(ROOT / src).convert('RGB')
    size = (int(im.width * scale) // 16 * 16, int(im.height * scale) // 16 * 16)
    im = im.resize(size, Image.Resampling.LANCZOS)
    hard = mask_from(spec, size)
    hard_d = hard.filter(ImageFilter.MaxFilter(9))                       # sampler gets a slightly grown mask
    soft = hard.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(4))   # composite seam
    tok = uuid4().hex[:8]
    pre = im.copy() if NOPREFILL else prefill(im, hard_d, spec, base)   # --noprefill: blend pass over composed pixels
    pre.save(out / f'inp_t{take}_prefill.png')
    pre.save(COMFY / 'input' / f'DS_U03F_inp_{base}_{tok}.png')
    hard_d.convert('RGB').save(COMFY / 'input' / f'DS_U03F_inpm_{base}_{tok}.png')
    preview = Image.composite(Image.new('RGB', size, (255, 0, 160)), im, hard.point(lambda v: v // 2))
    preview.save(out / f'inp_t{take}_mask.png')
    prompt = RACE[base] + ', ' + MASTER + (', ' + extra if extra else '')
    for k in range(seeds):
        seed = 990000 + take * 1000 + k * 17 + sum(map(ord, base))
        run = graph('flux_concept_api.json')
        run['2']['inputs']['text'] = prompt
        del run['4']
        run['10'] = {'class_type': 'LoadImage', 'inputs': {'image': f'DS_U03F_inp_{base}_{tok}.png'}}
        run['12'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['10', 0], 'vae': ['1', 2]}}
        run['5']['inputs'].update(seed=seed, steps=steps, denoise=denoise, latent_image=['12', 0])
        prefix = f'DS_factory/U03F/inp_{base}_{uuid4().hex[:8]}'
        run['7']['inputs']['filename_prefix'] = prefix
        validate(run, nodes_for(run))
        files = submit(run, prefix, 600, out / 'last-job.json')
        gen = Image.open(next(f for f in files if f.suffix == '.png')).convert('RGB').resize(size, Image.Resampling.LANCZOS)
        dest = out / f'inp_t{take}_s{k}.png'
        Image.composite(gen, im, soft).save(dest)
        from asset_factory import read
        job = read(out / 'last-job.json')
        ledger_add(out / 'refs.json', dict(base=base, file=dest.name, method='silhouette-aware prefill + whole-image img2img + masked composite over original pixels',
                                           source=src, mask=spec, denoise=denoise, seed=seed, steps=steps, size=list(size),
                                           prompt=prompt, model='flux1-schnell-fp8.safetensors', seconds=seconds(job),
                                           sha256=digest(dest), paid_pln=0))
        print(base, dest.name, seconds(job), 's', flush=True)
    (out / 'last-job.json').unlink(missing_ok=True)


def pose(base, src, pivot, line, deg, hand, take, cut=''):
    """2D A-pose: arms hanging against the body fuse with the thighs in the generated mesh (no clean skinning), so the
    original arm pixels are moved, not re-rendered: arm = the connected part of the figure below the armpit that holds
    the hand seed, plus the shoulder cap outside the line shoulder-top -> armpit; it is rotated outward by deg about
    the shoulder joint and the vacated area becomes backdrop. Both sides take explicit source-normalised points:
    --pivot "xL,yL xR,yR" --line "xL1,yL1 xL2,yL2 | xR1,yR1 xR2,yR2" --hand "xL,yL xR,yR".
    Optional --cut "x1,y1 x2,y2 ... | ..." separates a hand touching the thigh along that polyline (hand on the outer
    side). -> refs/<base>/pose_t<take>.png"""
    im = Image.open(ROOT / src).convert('RGB')
    pad = int(0.25 * im.width)
    W, H = im.width + 2 * pad, im.height
    canvas = Image.new('RGB', (W, H), GREY); canvas.paste(im, (pad, 0))
    fig = np.asarray(matte(canvas, base)) > 128
    P = lambda q: (float(q.split(',')[0]) * im.width + pad, float(q.split(',')[1]) * H)
    pivots = [P(q) for q in pivot.split()]
    lines = [[P(q) for q in part.split()] for part in line.split('|')]
    hands = [P(q) for q in hand.split()]
    cuts = [[P(q) for q in part.split()] for part in cut.split('|')] if cut else [None, None]
    yy, xx = np.mgrid[0:H, 0:W]
    out = canvas.copy()
    layers = []
    for k, sgn in ((0, 1), (1, -1)):                 # k=0 screen-left arm (outer = smaller x), k=1 screen-right
        (x1, y1), (x2, y2) = lines[k]
        f = fig.copy()
        if cuts[k]:
            cx_ = np.array([q[0] for q in cuts[k]]); cy_ = np.array([q[1] for q in cuts[k]])
            b = np.interp(yy, cy_, cx_)
            band = (yy >= cy_.min()) & (yy <= cy_.max()) & (np.abs(xx - b) < 1.5)
            f &= ~band                                   # one-pixel-wide cut between hand and thigh
        below = f & (yy > y2)
        lab, _ = ndimage.label(below)
        hid = lab[int(hands[k][1]), int(hands[k][0])]
        if hid == 0:
            sys.exit(f'hand seed {k} is not on the figure')
        arm = lab == hid
        xl = np.interp(yy, [y1, y2], [x1, x2])
        cap = fig & (yy >= y1) & (yy <= y2) & ((xx < xl) if sgn == 1 else (xx > xl))
        below_arm = arm.copy()
        arm |= cap
        if arm.sum() > 0.25 * fig.sum():
            sys.exit(f'arm {k} region too large ({arm.sum()} px): it is connected to the body below the armpit; add --cut')
        m = Image.fromarray((arm * 255).astype(np.uint8))
        rgba = canvas.copy(); rgba.putalpha(m.filter(ImageFilter.GaussianBlur(1)))
        # clear only the part below the armpit: the original shoulder cap stays and fills the wedge under the rotated arm
        out.paste(Image.new('RGB', (W, H), GREY), (0, 0), Image.fromarray((below_arm * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7)))
        layers.append(rgba.rotate(-deg * sgn, resample=Image.Resampling.BICUBIC, center=pivots[k]))
    for l in layers:
        out.paste(l, (0, 0), l)
    dest = LOCAL / 'refs' / base / f'pose_t{take}.png'
    out.save(dest)
    ledger_add(LOCAL / 'refs' / base / 'refs.json', dict(base=base, file=dest.name, method='2D arm rotation of original pixels',
                                                         source=src, pivot=pivot, line=line, hand=hand, cut=cut, deg=deg, paid_pln=0))
    print(dest.relative_to(ROOT).as_posix(), out.size)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('cmd', choices=['board', 'i2i', 'inpaint', 'mask', 'pose', 't2i'])
    p.add_argument('--base', required=True)
    p.add_argument('--board', type=int)
    p.add_argument('--box')
    p.add_argument('--src')
    p.add_argument('--denoise', type=float, default=0.45)
    p.add_argument('--seeds', type=int, default=3)
    p.add_argument('--take', type=int, default=1)
    p.add_argument('--steps', type=int, default=8)
    p.add_argument('--extra', default='')
    p.add_argument('--mask', default='')
    p.add_argument('--scale', type=float, default=2.0)
    p.add_argument('--out')
    p.add_argument('--cover', type=float, default=0.97)
    p.add_argument('--tsrc', default='')
    p.add_argument('--noprefill', action='store_true')
    p.add_argument('--pivot', default='')
    p.add_argument('--line', default='')
    p.add_argument('--deg', type=float, default=25.0)
    p.add_argument('--hand', default='')
    p.add_argument('--cut', default='')
    a = p.parse_args()
    COVER = a.cover
    NOPREFILL = a.noprefill
    TSRC = [float(v) for v in a.tsrc.split(',')] if a.tsrc else None
    with exclusive():
        if a.cmd == 'board':
            board(a.base, a.board, tuple(int(v) for v in a.box.split(',')))
        elif a.cmd == 'mask':   # figure mask (BiRefNet) of a reference, for the projection bake
            im = Image.open(ROOT / a.src).convert('RGB')
            matte(im, a.base).point(lambda v: 255 if v > 128 else 0).save(ROOT / a.out)
            print(a.out)
        elif a.cmd == 'pose':
            pose(a.base, a.src, a.pivot, a.line, a.deg, a.hand, a.take, a.cut)
        elif a.cmd == 'inpaint':
            inpaint(a.base, a.src, a.mask, a.seeds, a.take, a.steps, a.denoise, a.extra, a.scale)
        elif a.cmd == 't2i':
            t2i(a.base, a.seeds, a.take, a.steps, a.extra)
        else:
            i2i(a.base, a.src, a.denoise, a.seeds, a.take, a.steps, a.extra)

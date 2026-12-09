"""U09 · Death Sovereign NEW (DSN) · clean body references (Character Factory V2: CONCEPT -> CLEAN BODY REFERENCE).

Owner + GD, 09.12.2026: DS-BODY-V4 and DS-CAPE-V4 REJECT_ART; a new body is generated from scratch with the retained identity of
the DS3 concept (crown-helm with spear spike and horn spikes, glowing ice-blue eyes, enormous rounded pauldrons with concentric
reliefs, silver ornament, near-black blued steel, disc belt, clawed gauntlets and sabatons, towering royal figure), but WITHOUT
cloak, sword, shield, hanging cloth, chains between limbs, base, effects or surroundings, in an A-pose with separated limbs.

Local FLUX.1 Schnell fp8 in ComfyUI (no paid API), one heavy job through gpu_guard.heavy_job.
Consistency: the six views are generated in ONE image (sheet) over the 3 x 2 mannequin guide from tools/blender/u09_dsn_guide.py;
the 3D input (front / three-quarter) is a crop of that same sheet, upscaled and refined at low denoise, so it stays the same design.

python tools/local_ai/u09_dsn_refs.py sheet [--denoise 0.82 0.88] [--seeds 3]  -> .local/u09/dsn/refs/DSN-SHEET_d<dd>_s<k>.png
python tools/local_ai/u09_dsn_refs.py crop <sheet.png> [front q_front]        -> .local/u09/dsn/refs/<sheet>_<view>.png (x2, refined)
Ledger: reports/U09/data/dsn_refs.json
"""
import argparse
import os
import shutil
import sys
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4

from PIL import Image

os.environ.setdefault('DS_SPRINT', 'U09')
sys.path.insert(0, str(Path(__file__).resolve().parent))
import gpu_guard  # noqa: E402
from asset_factory import ROOT, read, submit, write  # noqa: E402
from u08_refs import free_models, i2i_graph  # noqa: E402

DSN = ROOT / '.local/u09/dsn'
GUIDE = DSN / 'guide/guide_sheet.png'
GUIDE_C = DSN / 'guide_c/guide_sheet.png'   # coloured guide (--color 1)
GUIDE_B = DSN / 'guide_b/guide_sheet.png'   # coloured + inflated (--color 1 --inflate 0.03)
GUIDE_D = DSN / 'guide_d/guide_sheet.png'   # identity carriers in dark steel (--tone dark)
GUIDE_W = DSN / 'guide_w/guide_sheet.png'   # guide_d with the arms abducted (--arms 20): arms clear of the torso
GUIDE_I = DSN / 'guide_i/guide_sheet.png'   # + identity carriers (--blocks 2): silver pauldrons with spikes, crown-helm
OUT = DSN / 'refs'
LEDGER = ROOT / 'reports/U09/data/dsn_refs.json'
SW, SH = 1776, 1536          # sheet size (multiples of 16), 3 x 2 cells of 592 x 768
CELLS = ['front', 'q_front', 'left', 'back', 'q_back', 'right']   # side of the figure seen (guide fixed 09.12.2026)

# Kept short: the FLUX text encoder truncates long prompts. Positive phrasing only (Schnell has no negative prompt; naming an
# unwanted object tends to draw it).
CORE = ('Orthan, an original undead sovereign king in monumental closed plate armour: a tall one-piece crown-helm with a central '
        'spear-tipped spike and four curved horn spikes, a closed visor with a narrow slit and two glowing ice-blue eyes; enormous '
        'rounded pauldrons with concentric circular reliefs, silver spiral ornament and short black spikes; a sculpted breastplate '
        'and a designed back plate with silver filigree; near-black blued steel with polished silver edges, worn; a belt of round '
        'steel discs; plate cuisses on the thighs, round knee cops, greaves and pointed clawed sabatons, both legs fully armoured; clawed '
        'plate gauntlets with five separate fingers; very broad shoulders, towering royal proportions')
SHEET = ('Character turnaround model sheet: the same armoured king shown six times at the same scale, two rows of three. Top row '
         'front view, three-quarter front view, left side profile; bottom row back view, three-quarter back view, right side profile. '
         'Identical armour in all views, the same neutral A-pose: straight arms angled down away from the body, open empty hands, '
         'legs apart, feet flat on one ground line. ')
VIEW = {'front': 'Full body front view of ', 'q_front': 'Full body three-quarter front view of ', 'left': 'Full body left side profile view of ',
        'back': 'Full body back view of ', 'q_back': 'Full body three-quarter back view of ', 'right': 'Full body right side profile view of '}
POSE = (' He stands in a neutral A-pose, straight arms angled down away from the body, open empty hands with fingers apart, legs '
        'apart, feet flat on the ground.')
STYLE = (' All armour is rigid fitted plate. Flat even studio light, plain flat medium grey background, nothing else in the image. '
         'Dark fantasy game character concept art, stylized realism, crisp painted detail, cold palette of black, steel, silver '
         'and ice blue.')
# v2 (after the I8 sheets read as a toy render: shiny balloon pauldrons, teal helm, maroon chest): grim realistic metal
STYLE2 = (' All armour is rigid fitted plate of near-black blued steel, every edge trimmed with engraved polished silver, the pauldrons '
          'and chest covered in deep engraved concentric rings and silver spiral filigree, scratched and battle-worn. Grim, menacing, '
          'regal. Flat even studio light, plain flat medium grey background, nothing else in the image. Dark fantasy game character '
          'concept art, realistic metal materials, highly detailed, cold palette of black, steel, silver and ice blue only.')


def ledger_add(rec):
    data = read(LEDGER) if LEDGER.exists() else []
    data = [r for r in data if r['id'] != rec['id']] + [rec]
    write(LEDGER, data)


STEPS = 4


def run_i2i(jobs, tag):
    """jobs: list of (out_path, src_png, prompt, seed, denoise). With 4 Schnell steps the denoise acts in coarse jumps
    (0.78 keeps the mannequin, 0.82 drops the layout); --steps 8 gives a finer control."""
    todo = [j for j in jobs if not j[0].exists()]
    if not todo:
        print('nothing to do')
        return
    with gpu_guard.heavy_job('flux', tag, min_commit_gb=3.0, min_vram_gb=6.0,
                             meta=dict(model='flux1-schnell-fp8', images=len(todo))) as job:
        for out, src, prompt, seed, denoise in todo:
            wf = i2i_graph(src, prompt, seed, denoise)
            wf['5']['inputs']['steps'] = STEPS
            prefix = f'DS_factory/U09/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            t0 = time.time()
            files = submit(wf, prefix, 1500, ROOT / 'reports/U09/data/last-job.json')
            png = next(f for f in files if f.suffix == '.png')
            shutil.copyfile(png, out)
            ledger_add(dict(id=out.stem, model='flux1-schnell-fp8.safetensors', steps=STEPS, seed=seed, denoise=denoise, prompt=prompt,
                            source=str(Path(src).relative_to(ROOT)).replace(chr(92), '/'), sha256=sha256(out.read_bytes()).hexdigest(),
                            seconds=round(time.time() - t0, 1), paid_pln=0, status='ART REVIEW REQUIRED'))
            print(out.name, round(time.time() - t0, 1), 's', flush=True)
        job['meta']['done'] = len(todo)
    (ROOT / 'reports/U09/data/last-job.json').unlink(missing_ok=True)
    free_models()


def sheet(a):
    OUT.mkdir(parents=True, exist_ok=True)
    base = {5: GUIDE_W, 4: GUIDE_D, 3: GUIDE_I, 2: GUIDE_B, 1: GUIDE_C}.get(a.color, GUIDE)
    g = base.parent / 'guide_sheet_flux.png'
    Image.open(base if not a.src else a.src).convert('RGB').resize((SW, SH), Image.LANCZOS).save(g)
    jobs = []
    for d in a.denoise:
        for k in range(a.seeds):
            jobs.append((OUT / f'DSN-SHEET{a.tag}_d{int(round(d * 100))}_s{k}.png', g, SHEET + CORE + '.' + (STYLE2 if a.style == 2 else STYLE),
                         909000 + int(d * 100) * 31 + k * 137, d))
    run_i2i(jobs, 'u09_dsn_sheet')


def crop(a):
    src = Path(a.sheet)
    im = Image.open(src).convert('RGB').resize((SW, SH), Image.LANCZOS)
    cw, ch = SW // 3, SH // 2
    jobs = []
    for v in a.views:
        i = CELLS.index(v)
        c = im.crop(((i % 3) * cw, (i // 3) * ch, (i % 3 + 1) * cw, (i // 3 + 1) * ch))
        # x2 Lanczos, then pad to a 3:4 canvas of the same grey so the figure keeps a margin
        c = c.resize((cw * 2, ch * 2), Image.LANCZOS)
        W, H = cw * 2, ch * 2
        bg = Image.new('RGB', (W, H), c.getpixel((4, 4)))
        bg.paste(c, ((W - c.width) // 2, (H - c.height) // 2))
        up = OUT / f'{src.stem}_{v}_up.png'
        bg.save(up)
        # one seed for all views of a sheet: the refine adds surface detail at a low denoise, the design stays the sheet's
        jobs.append((OUT / f'{src.stem}_{v}.png', up, VIEW[v] + CORE + '.' + POSE + (STYLE2 if a.style == 2 else STYLE), 919000, a.refine))
    run_i2i(jobs, 'u09_dsn_crop')


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    sp = ap.add_subparsers(dest='cmd', required=True)
    s = sp.add_parser('sheet')
    s.add_argument('--denoise', type=float, nargs='+', default=[0.82, 0.88])
    s.add_argument('--seeds', type=int, default=3)
    s.add_argument('--tag', default='')
    s.add_argument('--color', type=int, default=0)
    s.add_argument('--style', type=int, default=1)
    s.add_argument('--src', default='', help='refine pass: an earlier sheet instead of the guide')
    c = sp.add_parser('crop')
    c.add_argument('sheet')
    c.add_argument('views', nargs='*', default=CELLS)
    c.add_argument('--style', type=int, default=2)
    c.add_argument('--refine', type=float, default=0.32)
    ap.add_argument('--steps', type=int, default=4)
    a = ap.parse_args()
    STEPS = a.steps
    {'sheet': sheet, 'crop': crop}[a.cmd](a)

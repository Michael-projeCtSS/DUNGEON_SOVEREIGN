"""U09 · Death Sovereign BASE (DSB) · reference images over the 3D guide (GD hard reset 10.12.2026).

Guide: tools/blender/u09_dsb_guide.py renders the DS V4 body (cape deleted, tabard between the legs deleted, wide A-pose, legs
apart) with its own textures. That keeps the approved DS3 identity at full bulk, which DSN v1 lost on a thin mannequin guide.
FLUX.1 Schnell img2img (local, 8 steps) redraws it at a moderate denoise: designed back plate, plate tassets on each thigh instead
of a tabard, separate armoured legs and boots, no cloth.

Honest limit: TRELLIS.2 reconstructs from ONE image, so the 3D input is the front at full resolution (front mode), not a crop of a
sheet. The six-view sheet (sheet mode) is generated in one image over the six guide renders of the same 3D model: it documents the
design from all sides and feeds Pixal3D multi-view and the texture re-projection.

python tools/local_ai/u09_dsb_refs.py front [--denoise 0.55 0.62 0.70] [--seeds 2] [--guide c]   (uses front_hi_clean.png when present:
       the V4 fist replaced by the mirrored open hand, the cord between the knees painted out)
python tools/local_ai/u09_dsb_refs.py sheet [--denoise 0.60 0.68] [--seeds 2] [--guide b]
-> .local/u09/dsb/refs/DSB-F<tag>_d<dd>_s<k>.png / DSB-S<tag>_d<dd>_s<k>.png ; ledger reports/U09/data/dsb_refs.json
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

DSB = ROOT / '.local/u09/dsb'
OUT = DSB / 'refs'
LEDGER = ROOT / 'reports/U09/data/dsb_refs.json'
SW, SH = 1776, 1536

# short and positive (the Schnell text encoder truncates; naming an unwanted object tends to draw it)
CORE = ('Orthan, an original undead sovereign king in monumental closed plate armour: a tall crown-helm with a central spear-tipped '
        'spike and curved horn spikes, a closed visor with two glowing ice-blue eyes; enormous rounded pauldrons with concentric '
        'engraved reliefs, silver spiral ornament and rows of short black spikes; a massive sculpted breastplate; a belt of round steel '
        'discs; segmented plate tassets over each thigh; round knee cops, heavy greaves and massive clawed armoured boots; heavy '
        'clawed plate gauntlets with five fingers; near-black blued steel with polished silver edges; towering, broad, heavy, regal')
FRONT = 'Full body front view of '
POSE = (' He stands in a wide A-pose, straight arms angled down and away from the body, empty open hands, both legs apart with a clear '
        'gap between them, feet flat on the ground.')
SHEET = ('Character turnaround model sheet: the same armoured king shown six times at the same scale, two rows of three. Top row front '
         'view, three-quarter front view, left side profile; bottom row back view, three-quarter back view, right side profile with '
         'a fully armoured designed back plate. Identical armour in all views, the same wide A-pose, legs apart. ')
STYLE = (' All armour is rigid fitted plate, every edge trimmed with engraved polished silver, battle-worn. Grim, menacing, regal. '
         'Flat even studio light, plain flat medium grey background, nothing else in the image. Dark fantasy game character concept '
         'art, realistic metal materials, highly detailed, cold palette of black, steel, silver and ice blue only.')
STEPS = 8


def ledger_add(rec):
    data = read(LEDGER) if LEDGER.exists() else []
    write(LEDGER, [r for r in data if r['id'] != rec['id']] + [rec])


def run_i2i(jobs, tag):
    todo = [j for j in jobs if not j[0].exists()]
    if not todo:
        print('nothing to do')
        return
    with gpu_guard.heavy_job('flux', tag, min_commit_gb=3.0, min_vram_gb=6.0, meta=dict(model='flux1-schnell-fp8', images=len(todo))) as job:
        for out, src, prompt, seed, denoise in todo:
            wf = i2i_graph(src, prompt, seed, denoise)
            wf['5']['inputs']['steps'] = STEPS
            prefix = f'DS_factory/U09/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            t0 = time.time()
            files = submit(wf, prefix, 1500, ROOT / 'reports/U09/data/last-job.json')
            shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
            ledger_add(dict(id=out.stem, model='flux1-schnell-fp8.safetensors', steps=STEPS, seed=seed, denoise=denoise, prompt=prompt,
                            source=str(Path(src).relative_to(ROOT)).replace(chr(92), '/'), sha256=sha256(out.read_bytes()).hexdigest(),
                            seconds=round(time.time() - t0, 1), paid_pln=0, status='ART REVIEW REQUIRED'))
            print(out.name, round(time.time() - t0, 1), 's', flush=True)
        job['meta']['done'] = len(todo)
    (ROOT / 'reports/U09/data/last-job.json').unlink(missing_ok=True)
    free_models()


def main(a):
    OUT.mkdir(parents=True, exist_ok=True)
    g = DSB / f'guide_{a.guide}'
    if a.cmd == 'front':
        src = g / ('front_hi_clean.png' if (g / 'front_hi_clean.png').exists() else 'front_hi.png')
        prompt, kind = FRONT + CORE + '.' + POSE + STYLE, 'F'
    else:
        src = g / 'guide_sheet_flux.png'
        Image.open(g / 'guide_sheet.png').convert('RGB').resize((SW, SH), Image.LANCZOS).save(src)
        prompt, kind = SHEET + CORE + '.' + STYLE, 'S'
    jobs = [(OUT / f'DSB-{kind}{a.guide}{a.tag}_d{int(round(d * 100))}_s{k}.png', src, prompt, 929000 + int(d * 100) * 31 + k * 137, d)
            for d in a.denoise for k in range(a.seeds)]
    run_i2i(jobs, f'u09_dsb_{a.cmd}')


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('cmd', choices=['front', 'sheet'])
    ap.add_argument('--denoise', type=float, nargs='+', default=[0.55, 0.62, 0.70])
    ap.add_argument('--seeds', type=int, default=2)
    ap.add_argument('--guide', default='b')
    ap.add_argument('--tag', default='')
    ap.add_argument('--steps', type=int, default=8)
    a = ap.parse_args()
    STEPS = a.steps
    main(a)

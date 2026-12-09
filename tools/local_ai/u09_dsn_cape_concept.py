"""U09 · Death Sovereign NEW · cape concept art (owner + GD, 09.12.2026, section 6: the cape is a separate asset with its own design).

Required by the owner: a royal cut; dark navy, graphite or deep violet; silver borders; characteristic ornament; subtle runes;
natural folds; proper fastenings at the shoulders; controlled tattering of the hem; heavy, noble fabric. The concept is the art
reference; the mesh is built for Cloth later (procedural / Blender), fitted to the NEW body only after the body is finished.

Local FLUX.1 Schnell fp8 (no paid API), text-to-image with the U06 hires pass, one heavy job through gpu_guard.
python tools/local_ai/u09_dsn_cape_concept.py [--seeds 2]   -> .local/u09/dsn/cape/DSN-CAPE_<colour>_<view>_s<k>.png
Ledger: reports/U09/data/dsn_refs.json (same ledger as the body references)
"""
import argparse
import os
import shutil
import sys
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4

os.environ.setdefault('DS_SPRINT', 'U09')
sys.path.insert(0, str(Path(__file__).resolve().parent))
import gpu_guard  # noqa: E402
from asset_factory import ROOT, submit  # noqa: E402
from u06_factory import hires_graph  # noqa: E402
from u08_refs import free_models  # noqa: E402
from u09_dsn_refs import LEDGER, ledger_add  # noqa: E402

OUT = ROOT / '.local/u09/dsn/cape'
COLOURS = {'navy': 'deep midnight navy blue', 'graphite': 'dark graphite grey', 'violet': 'deep royal violet'}
CAPE = ('A royal floor-length cloak of heavy noble {c} wool velvet for an undead sovereign king, a regal cut wider at the hem, '
        'broad embroidered border of polished silver thread along every edge, a large silver crown and frost-star emblem embroidered '
        'in the middle of the back, a band of subtle faint ice-blue runes inside the border, deep natural vertical folds, the lower hem '
        'torn into a few long controlled tatters, two ornate silver shoulder clasps shaped like crowned skulls joined by a short '
        'silver chain across the collar, a stiff standing collar lined with dark fur.')
VIEWS = {'back': 'Back view: the cloak is worn by a plain matte grey featureless display mannequin standing straight, the whole cloak '
                 'visible from collar to hem. ',
         'front': 'Three-quarter front view: the cloak hangs from the shoulders of a plain matte grey featureless display mannequin, '
                  'opened at the front to show the shoulder clasps, the collar and the {c} lining. '}
STYLE = (' Costume design sheet, dark fantasy game concept art, realistic heavy fabric, crisp painted detail, flat even studio light, '
         'plain flat medium grey background, nothing else in the image.')


def main(a):
    OUT.mkdir(parents=True, exist_ok=True)
    jobs = []
    for ci, (cn, cd) in enumerate(COLOURS.items()):
        for view, vp in VIEWS.items():
            for k in range(a.seeds):
                jobs.append((OUT / f'DSN-CAPE_{cn}_{view}_s{k}.png', vp.format(c=cd) + CAPE.format(c=cd) + STYLE,
                             930000 + ci * 101 + k * 13))
    todo = [j for j in jobs if not j[0].exists()]
    if not todo:
        print('nothing to do')
        return
    with gpu_guard.heavy_job('flux', 'u09_dsn_cape', min_commit_gb=3.0, min_vram_gb=6.0,
                             meta=dict(model='flux1-schnell-fp8', images=len(todo))) as job:
        for out, prompt, seed in todo:
            wf = hires_graph(prompt, 896, 1344, seed, denoise=0.4, pixel=True)
            prefix = f'DS_factory/U09/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            t0 = time.time()
            files = submit(wf, prefix, 1500, ROOT / 'reports/U09/data/last-job.json')
            shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
            ledger_add(dict(id=out.stem, model='flux1-schnell-fp8.safetensors', mode='t2i+hires', seed=seed, prompt=prompt,
                            sha256=sha256(out.read_bytes()).hexdigest(), seconds=round(time.time() - t0, 1), paid_pln=0,
                            status='ART REVIEW REQUIRED'))
            print(out.name, round(time.time() - t0, 1), 's', flush=True)
        job['meta']['done'] = len(todo)
    (ROOT / 'reports/U09/data/last-job.json').unlink(missing_ok=True)
    free_models()


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('--seeds', type=int, default=2)
    main(p.parse_args())

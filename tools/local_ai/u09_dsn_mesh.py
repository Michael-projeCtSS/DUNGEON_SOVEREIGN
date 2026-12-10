"""U09 · Death Sovereign NEW (DSN) · image-to-3D candidates (Character Factory V2: BODY GENERATION). Paid API cost: 0.

Owner + GD, 09.12.2026: compare several controlled candidates from local generators; do not take the first that finishes.
Methods available locally (ComfyUI, no paid nodes):
  mv      Pixal3D with Pixal3DMultiViewConditioning: front, left, back and right views of ONE sheet (tools/local_ai/u09_dsn_refs.py),
          so the back of the armour comes from the designed back view, not from a guess;
  pixal   Pixal3D from the front view only (FOV from MoGe, as in U08);
  trellis TRELLIS.2 from the front view only (as DS v0/v1 in U08).
Graph, decoded MASTER export and per-asset budgets: tools/local_ai/u08_mesh.py (build). One heavy job through gpu_guard.

python tools/local_ai/u09_dsn_mesh.py --id DSN-A --sheet <sheet stem> --method mv|pixal|trellis [--fov 20] [--seed 42] [--views-from refined|sheet]
       [--image <front png>] [--out <root>]   (DSB: full-resolution front, e.g. --out .local/u09/dsb/mesh)
Outputs .local/u09/dsn/mesh/<ID>/{front.png,left.png,back.png,right.png,master.glb,game.glb,generation.json}
"""
import argparse
import json
import os
import shutil
import sys
from pathlib import Path
from uuid import uuid4

from PIL import Image

os.environ.setdefault('DS_SPRINT', 'U09')  # gpu_guard defaults to U08
sys.path.insert(0, str(Path(__file__).resolve().parent))
from asset_factory import COMFY, ROOT, read, submit, validate, write  # noqa: E402
from gpu_guard import heavy_job  # noqa: E402
from u08_mesh import build, digest, free_models, nodes_for, seconds  # noqa: E402

REFS = ROOT / '.local/u09/dsn/refs'
OUT = ROOT / '.local/u09/dsn/mesh'
CELLS = ['front', 'q_front', 'left', 'back', 'q_back', 'right']
SW, SH = 1776, 1536


def view(sheet, v, source):
    """The refined x2 crop when it exists (same design, more surface detail), else the raw sheet cell."""
    p = REFS / f'{sheet}_{v}.png'
    if source == 'refined' and p.exists():
        return Image.open(p).convert('RGB')
    im = Image.open(REFS / f'{sheet}.png').convert('RGB').resize((SW, SH), Image.LANCZOS)
    i = CELLS.index(v)
    cw, ch = SW // 3, SH // 2
    return im.crop(((i % 3) * cw, (i // 3) * ch, (i % 3 + 1) * cw, (i // 3 + 1) * ch))


def upload(img, tag):
    name = f'DSN_{tag}_{uuid4().hex[:8]}.png'
    img.save(COMFY / 'input' / name)
    return name


def main(a):
    work = (Path(a.out) if a.out else OUT) / a.id
    if (work / 'generation.json').exists() and not a.force:
        print('skip (done)', work)
        return
    work.mkdir(parents=True, exist_ok=True)
    views = ['front', 'left', 'back', 'right'] if a.method == 'mv' else ['front']
    tokens = {}
    for v in views:
        img = Image.open(a.image).convert('RGB') if a.image and v == 'front' else view(a.sheet, v, a.views_from)
        img.save(work / f'{v}.png')
        tokens[v] = upload(img, v)
    prefix = f'DS_factory/U09/{a.id}_{uuid4().hex[:8]}'
    run = build(tokens['front'], prefix, 'trellis' if a.method == 'trellis' else 'pixal', a.faces, a.tex, a.upsample, a.seed,
                a.remesh, a.smooth)
    if a.method == 'mv':
        mv = {'class_type': 'Pixal3DMultiViewConditioning', 'inputs': {'clip_vision_model': ['15', 0], 'fov': a.fov}}
        for v in views:
            run[f'7{v}0'] = {'class_type': 'LoadImage', 'inputs': {'image': tokens[v]}}
            run[f'7{v}1'] = {'class_type': 'RemoveBackground', 'inputs': {'bg_removal_model': ['193', 0], 'image': [f'7{v}0', 0]}}
            run[f'7{v}2'] = {'class_type': 'ImageCropToMask', 'inputs': {'width': 1024, 'height': 1024, 'pad_factor': 1.1, 'grow_mask': 0,
                                                                         'background': '#000000', 'images': [f'7{v}0', 0],
                                                                         'masks': [f'7{v}1', 0]}}
            run[f'7{v}3'] = {'class_type': 'SaveImage', 'inputs': {'images': [f'7{v}2', 0], 'filename_prefix': f'{prefix}_cond_{v}'}}
            mv['inputs'][v] = [f'7{v}2', 0]
        run['298'] = mv
        for n in ('55', '56', '242'):
            run.pop(n, None)
    validate(run, nodes_for(run))
    kind = 'trellis' if a.method == 'trellis' else 'pixal3d'
    with heavy_job(kind, f'u09_{a.id}', min_ram_gb=3.0, min_commit_gb=8.0, min_vram_gb=10.0, timeout=3600):
        files = submit(run, prefix, 3600, work / 'job.json')
    for f in files:
        if f.suffix == '.glb':
            shutil.copyfile(f, work / ('master.glb' if '_master' in f.name else 'game.glb'))
        elif '_cond_' in f.name and f.suffix == '.png':
            shutil.copyfile(f, work / ('cond_' + f.name.split('_cond_')[1].split('_')[0] + '.png'))
    job = read(work / 'job.json')
    rec = dict(id=a.id, sheet=a.sheet, method=a.method, views=views, views_from=a.views_from, fov=a.fov if a.method == 'mv' else 'MoGe',
               model='trellis_2_int8_convrot' if a.method == 'trellis' else 'pixal3d_int8_convrot', upsample=a.upsample, seed=a.seed,
               game_faces=a.faces, texture=a.tex, remesh=a.remesh, smooth_iters=a.smooth, seconds=seconds(job),
               prompt_id=job['prompt_id'], paid_pln=0,
               inputs={v: digest(work / f'{v}.png') for v in views},
               files={p.name: dict(bytes=p.stat().st_size, sha256=digest(p)) for p in work.glob('*.glb')})
    write(work / 'generation.json', rec)
    free_models()
    print('DSN_MESH_DONE', json.dumps(rec)[:400], flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('--id', required=True)
    p.add_argument('--sheet', default='')
    p.add_argument('--image', default='', help='DSB (10.12.2026): a full-resolution front image instead of a sheet crop')
    p.add_argument('--out', default='', help='output root (default .local/u09/dsn/mesh)')
    p.add_argument('--method', default='mv', choices=['mv', 'pixal', 'trellis'])
    p.add_argument('--views-from', default='refined', choices=['refined', 'sheet'])
    p.add_argument('--fov', type=float, default=20.0)
    p.add_argument('--faces', type=int, default=200000)
    p.add_argument('--tex', type=int, default=4096)
    p.add_argument('--upsample', type=int, default=1536)
    p.add_argument('--remesh', type=int, default=1024)
    p.add_argument('--smooth', type=int, default=2)
    p.add_argument('--seed', type=int, default=42)
    p.add_argument('--force', action='store_true')
    main(p.parse_args())

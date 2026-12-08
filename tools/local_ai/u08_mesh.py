"""U08 · image-to-3D benchmark driver (local ComfyUI: TRELLIS.2 / Pixal3D). Paid API cost: 0.

Fixes the quality losses found in the U02-U07 workflow (pixal3d_chest_api.json defaults):
  * the decoded high-resolution shape (node 92) was never saved -> now exported as the MASTER mesh;
  * upsample stage 1024 -> 1536 (TRELLIS.2 maximum);
  * voxel remesh at 768 with 20 smoothing passes erased edges -> 1024, 2 passes (game mesh only);
  * game mesh decimated to 30k faces with a 1024 atlas -> per-asset budget (default 200k, 4096 atlas);
  * normal/AO maps were baked from the smoothed remesh -> baked from the raw decoded shape.

python tools/local_ai/u08_mesh.py run --id DS-BODY --src <png> [--cond trellis|pixal] [--faces 200000] [--tex 4096]
       [--upsample 1536] [--seed 42] [--tag a]
Outputs .local/u08/mesh/<ID>_<tag>/{input.png,master.glb,game.glb,generation.json}
"""
import argparse
import json
import shutil
import sys
from hashlib import sha256
from pathlib import Path
from uuid import uuid4

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from asset_factory import COMFY, ROOT, graph, input_set, read, request, submit, validate, write  # noqa: E402
from gpu_guard import heavy_job  # noqa: E402

OUT = ROOT / '.local' / 'u08' / 'mesh'


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def seconds(job):
    events = dict(job['history']['status']['messages'])
    return (events['execution_success']['timestamp'] - events['execution_start']['timestamp']) / 1000


def nodes_for(run):
    found = {}
    for kind in sorted({n['class_type'] for n in run.values()}):
        found.update(request('/object_info/' + kind))
    return found


def build(token, prefix, cond, faces, tex, upsample, seed, remesh, smooth):
    run = graph('pixal3d_chest_api.json')
    input_set(run, '122', 'image', token, 'LoadImage')
    input_set(run, '322', 'filename_prefix', prefix + '_game')
    input_set(run, '316', 'value', cond == 'trellis')
    input_set(run, '94', 'target_resolution', upsample)
    input_set(run, '288', 'value', tex)
    for node in ('261', '233', '224'):
        input_set(run, node, 'resolution', tex)
    input_set(run, '186', 'target_face_count', faces)
    input_set(run, '241', 'resolution', remesh)
    input_set(run, '241', 'smooth_iters', smooth)
    for node in ('3', '12', '18', '23'):
        input_set(run, node, 'seed', seed + int(node))
    run['224']['inputs']['high_poly'] = ['92', 0]
    run['233']['inputs']['high_poly'] = ['92', 0]
    # MASTER: the decoded shape before any remesh/decimation, with voxel colours painted on the vertices
    run['900'] = {'class_type': 'PaintMesh', 'inputs': {'mesh': ['92', 0], 'voxel_colors': ['93', 0]}}
    run['901'] = {'class_type': 'MeshToFile3D', 'inputs': {'mesh': ['900', 0]}}
    run['902'] = {'class_type': 'Save3DAdvanced', 'inputs': {'filename_prefix': prefix + '_master', 'viewport_state': '',
                                                             'width': 1024, 'height': 1024, 'model_3d': ['901', 0]}}
    for preview in ('246', '323'):
        run.pop(preview, None)
    return run


def run_one(a):
    src = (ROOT / a.src).resolve()
    work = OUT / f'{a.id}_{a.tag}'
    if (work / 'generation.json').exists() and not a.force:
        print('skip (done)', work)
        return
    work.mkdir(parents=True, exist_ok=True)
    Image.open(src).convert('RGB').save(work / 'input.png')
    token = f'DS_U08_{a.id}_{uuid4().hex[:8]}.png'
    shutil.copyfile(work / 'input.png', COMFY / 'input' / token)
    prefix = f'DS_factory/U08/{a.id}_{a.tag}_{uuid4().hex[:8]}'
    run = build(token, prefix, a.cond, a.faces, a.tex, a.upsample, a.seed, a.remesh, a.smooth)
    validate(run, nodes_for(run))
    with heavy_job('trellis' if a.cond == 'trellis' else 'pixal3d', f'u08_{a.id}_{a.tag}', min_ram_gb=3.0, min_commit_gb=8.0,
                   min_vram_gb=10.0, timeout=3600):
        files = submit(run, prefix, 3600, work / 'job.json')
    for f in files:
        if f.suffix == '.glb':
            shutil.copyfile(f, work / ('master.glb' if '_master' in f.name else 'game.glb'))
    job = read(work / 'job.json')
    rec = dict(id=a.id, tag=a.tag, source=str(src.relative_to(ROOT)).replace('\\', '/'), input_sha256=digest(work / 'input.png'),
               conditioning=a.cond, model='trellis_2_int8_convrot' if a.cond == 'trellis' else 'pixal3d_int8_convrot',
               upsample=a.upsample, seed=a.seed, game_faces=a.faces, texture=a.tex, remesh=a.remesh, smooth_iters=a.smooth,
               seconds=seconds(job), prompt_id=job['prompt_id'], paid_pln=0,
               files={p.name: dict(bytes=p.stat().st_size, sha256=digest(p)) for p in work.glob('*.glb')})
    write(work / 'generation.json', rec)
    free_models()
    print(json.dumps(rec, indent=1), flush=True)


def free_models():
    """Unload this job's models from ComfyUI (VRAM and RAM) so the next heavy job starts clean. Only called when our job ended."""
    import urllib.request
    try:
        urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:8188/free', data=b'{"unload_models":true,"free_memory":true}',
                                                      headers={'Content-Type': 'application/json'}), timeout=30).read()
    except OSError as e:
        print('free_models:', e)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('mode', choices=['run'])
    p.add_argument('--id', required=True)
    p.add_argument('--src', required=True)
    p.add_argument('--cond', default='trellis', choices=['trellis', 'pixal'])
    p.add_argument('--faces', type=int, default=200000)
    p.add_argument('--tex', type=int, default=4096)
    p.add_argument('--upsample', type=int, default=1536)
    p.add_argument('--remesh', type=int, default=1024)
    p.add_argument('--smooth', type=int, default=2)
    p.add_argument('--seed', type=int, default=42)
    p.add_argument('--tag', default='a')
    p.add_argument('--force', action='store_true')
    run_one(p.parse_args())

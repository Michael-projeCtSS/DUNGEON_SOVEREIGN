"""U09 · resumable TRELLIS.2 queue runner: runs exactly ONE next unfinished monument per call (foreground-friendly, < 10 min),
so an interruption never loses more than the model in flight and nothing finished is redone.

Safety: before the job the free commit memory is checked; when short, the pipeline's own ComfyUI models are unloaded (/free)
and the check is retried (3 x 30 s); if memory is still short the job is deferred (exit 75) - no quality reduction, no other
process is touched. The heavy job itself runs inside gpu_guard.heavy_job (u08_mesh.py). Checkpoint ledger:
reports/U09/data/mesh_queue_b.jsonl (start, end, rc, seconds, memory before/after, attempt).

python tools/local_ai/u09_mesh_next.py            -> runs the next job; prints NEXT_DONE <id> / QUEUE_EMPTY / DEFERRED
python tools/local_ai/u09_mesh_next.py --status   -> lists done / pending
"""
import json
import subprocess
import sys
import time
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/local_ai'))
import gpu_guard  # noqa: E402

R = '.local/u09/refs'
QUEUE = [  # id, reference (isolated v2/v3 or clean v1), faces, texture
    ('GD2-GUARDIAN', 'GD2-GUARDIAN_v3_s0', 150000, 4096), ('GD2-THRONE', 'GD2-THRONE_v2_s1', 150000, 4096),
    ('GD4-SOULCRYSTAL', 'GD4-SOULCRYSTAL_v2_s0', 100000, 4096), ('GD1-KINGSTATUE', 'GD1-KINGSTATUE_v2_s0', 150000, 4096),
    ('GD2-COLUMN', 'GD2-COLUMN_v3_s1', 120000, 4096), ('GD4-ALTAR', 'GD4-ALTAR_v2_s1', 120000, 4096),
    ('GD1-CROWNBRAZIER', 'GD1-CROWNBRAZIER_v2_s0', 80000, 2048), ('GD3-SOULBRAZIER', 'GD3-SOULBRAZIER_s0', 80000, 2048),
    ('GD4-GUARDIAN', 'GD4-GUARDIAN_s1', 150000, 4096), ('GD3-MOURNER', 'GD3-MOURNER_v2_s0', 150000, 4096),
    ('GD3-COLOSSUS', 'GD3-COLOSSUS_v2_s0', 150000, 4096),
]
TAG = 'u9b'
LEDGER = ROOT / 'reports/U09/data/mesh_queue_b.jsonl'
NEED_COMMIT_GB = 9.0


def done(i):
    return (ROOT / f'.local/u08/mesh/{i}_{TAG}/game.glb').exists()


def free_comfy():
    try:
        req = urllib.request.Request('http://127.0.0.1:8188/free', data=b'{"unload_models":true,"free_memory":true}',
                                     headers={'Content-Type': 'application/json'})
        urllib.request.urlopen(req, timeout=20).read()
    except Exception as e:  # ComfyUI down is not fatal for the check
        print('free failed', e)


def log(rec):
    LEDGER.parent.mkdir(parents=True, exist_ok=True)
    with LEDGER.open('a', encoding='utf-8') as f:
        f.write(json.dumps(rec, ensure_ascii=False) + '\n')


def main():
    if '--status' in sys.argv:
        for i, *_ in QUEUE:
            print(('DONE ' if done(i) else 'TODO ') + i)
        return 0
    todo = [q for q in QUEUE if not done(q[0])]
    if not todo:
        print('QUEUE_EMPTY'); return 0
    i, ref, faces, tex = todo[0]
    for attempt in range(4):
        snap = gpu_guard.snapshot(f'precheck:{i}')
        if snap.get('commit_free_gb', 0) >= NEED_COMMIT_GB:
            break
        print(f'memory short ({snap.get("commit_free_gb")} GB commit free), freeing pipeline models, attempt {attempt + 1}')
        free_comfy(); time.sleep(30)
    else:
        log(dict(id=i, event='deferred_low_memory', utc=datetime.now(timezone.utc).isoformat(), before=snap))
        print('DEFERRED', i); return 75
    t0 = time.time()
    rec = dict(id=i, ref=ref, faces=faces, tex=tex, tag=TAG, start_utc=datetime.now(timezone.utc).isoformat(), before=snap,
               attempt=1 + sum(1 for l in LEDGER.read_text(encoding='utf-8').splitlines() if f'"id": "{i}"' in l and 'end_utc' in l)
               if LEDGER.exists() else 1)
    log(dict(rec, event='start'))
    p = subprocess.run([sys.executable, 'tools/local_ai/u08_mesh.py', 'run', '--id', i, '--src', f'{R}/{ref}.png', '--faces', str(faces),
                        '--tex', str(tex), '--tag', TAG], cwd=ROOT, stdout=open(ROOT / f'.local/u09/mesh_{i}_b.log', 'w'), stderr=subprocess.STDOUT,
                       env={**__import__('os').environ, 'DS_SPRINT': 'U09'})
    free_comfy()
    rec.update(event='end', end_utc=datetime.now(timezone.utc).isoformat(), rc=p.returncode, seconds=round(time.time() - t0, 1),
               ok=done(i), after=gpu_guard.snapshot(f'post:{i}'))
    log(rec)
    print(('NEXT_DONE ' if rec['ok'] else 'NEXT_FAIL ') + i, rec['seconds'], 's rc', p.returncode)
    return 0 if rec['ok'] else 1


if __name__ == '__main__':
    sys.exit(main())

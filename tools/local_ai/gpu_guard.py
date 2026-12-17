"""GPU_RESOURCE_MANAGER for local generation (U06, extended in U07). The brief's GPU_RESOURCE_MANAGER is this module.

snapshot()   physical RAM, commit charge (GlobalMemoryStatusEx), VRAM, GPU load, temperature, power draw (nvidia-smi), free disk.
wait_for()   waits up to `timeout` s for enough headroom, else raises LowResources (never lowers asset quality by itself).
heavy_job()  context manager for ONE heavy GPU job at a time across processes (FLUX, TRELLIS, Pixal3D, Qwen3-TTS, Chatterbox,
             Blender Cycles): takes the cross-process lock .local/gpu_heavy.lock (stale locks of dead PIDs are cleared, live
             ones are waited for, never killed), waits for headroom, samples power every 2 s to integrate energy, and appends
             kind, seconds, peak VRAM, energy and outcome to reports/<sprint>/data/gpu_jobs.jsonl for COST_TRACKING.
Multi-agent (14.12.2026): the lock is machine-wide. heavy_job takes the shared lock PROJEKTY_AI/.ds_shared/gpu_heavy.lock AND
the legacy per-repo locks of every sibling working copy (DUNGEON_SOVEREIGN, DS_CF_U09), so an older copy of this module in the
other clone still sees the job. Other agents' locks are only waited for, never removed (stale = owner PID dead).
Sprint folder: env DS_SPRINT (default U08). Every snapshot also goes to reports/<sprint>/data/resources.jsonl.

python tools/local_ai/gpu_guard.py            -> prints one snapshot and logs it
"""
import ctypes
import json
import os
import shutil
import subprocess
import threading
import time
from contextlib import contextmanager
from datetime import datetime, timezone
from pathlib import Path

import sys as _sys; _sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools' / 'ops')); import studio_paths as SP  # noqa: E402 (CP059 studio layout)
ROOT = Path(__file__).resolve().parents[2]
SPRINT = os.environ.get('DS_SPRINT', 'U08')
DATA = ROOT / 'reports' / SPRINT / 'data'
LOG = DATA / 'resources.jsonl'
JOBS = DATA / 'gpu_jobs.jsonl'
LOCK = ROOT / '.local/gpu_heavy.lock'
SHARED_LOCK = SP.SHARED / 'gpu_heavy.lock'   # CP059: inside the main repo (was PROJEKTY_AI/.ds_shared)
SIBLINGS = (SP.MAIN_ROOT, SP.CF_CLONE, SP.OPS, SP.INTEGRATION, SP.AUDIO_FACTORY)   # every agent tree (CP059: under .worktrees)
LOCKS = [SHARED_LOCK] + sorted({n / '.local' / 'gpu_heavy.lock' for n in SIBLINGS if n.is_dir()} | {LOCK})


class LowResources(RuntimeError):
    pass


class _MEMSTAT(ctypes.Structure):
    _fields_ = [('dwLength', ctypes.c_ulong), ('dwMemoryLoad', ctypes.c_ulong), ('ullTotalPhys', ctypes.c_ulonglong),
                ('ullAvailPhys', ctypes.c_ulonglong), ('ullTotalPageFile', ctypes.c_ulonglong), ('ullAvailPageFile', ctypes.c_ulonglong),
                ('ullTotalVirtual', ctypes.c_ulonglong), ('ullAvailVirtual', ctypes.c_ulonglong), ('ullAvailExtendedVirtual', ctypes.c_ulonglong)]


def _gpu():
    out = subprocess.run(['nvidia-smi', '--query-gpu=name,memory.total,memory.used,utilization.gpu,temperature.gpu,power.draw',
                          '--format=csv,noheader,nounits'], capture_output=True, text=True, timeout=10).stdout.strip().split(', ')
    f = lambda v: float(v) if v not in ('[N/A]', 'N/A', '') else None
    return dict(gpu=out[0], vram_total_gb=round(float(out[1]) / 1024, 2), vram_used_gb=round(float(out[2]) / 1024, 2),
                vram_free_gb=round((float(out[1]) - float(out[2])) / 1024, 2), gpu_util=f(out[3]), gpu_temp_c=f(out[4]),
                power_w=f(out[5]) if len(out) > 5 else None)


def snapshot(tag='', log=True):
    m = _MEMSTAT(); m.dwLength = ctypes.sizeof(_MEMSTAT)
    ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
    gb = lambda b: round(b / 2**30, 2)
    s = dict(utc=datetime.now(timezone.utc).isoformat(timespec='seconds'), tag=tag,
             ram_total_gb=gb(m.ullTotalPhys), ram_free_gb=gb(m.ullAvailPhys),
             commit_limit_gb=gb(m.ullTotalPageFile), commit_free_gb=gb(m.ullAvailPageFile),
             disk_free_gb=gb(shutil.disk_usage(ROOT).free))
    try:
        s.update(_gpu())
    except Exception as e:                                      # no GPU info is recorded, not invented
        s['gpu_error'] = str(e)[:120]
    if log:
        LOG.parent.mkdir(parents=True, exist_ok=True)
        with LOG.open('a', encoding='utf-8') as f:
            f.write(json.dumps(s, ensure_ascii=False) + '\n')
    return s


def wait_for(min_ram_gb=1.5, min_commit_gb=3.0, min_vram_gb=0.0, timeout=120, tag='', min_disk_gb=10.0):
    t0 = time.time()
    while True:
        s = snapshot(tag)
        ok = (s['ram_free_gb'] >= min_ram_gb and s['commit_free_gb'] >= min_commit_gb and s['disk_free_gb'] >= min_disk_gb
              and s.get('vram_free_gb', 99) >= min_vram_gb)
        if ok:
            return s
        if time.time() - t0 > timeout:
            raise LowResources(f"{tag}: RAM {s['ram_free_gb']} GB, commit {s['commit_free_gb']} GB, VRAM {s.get('vram_free_gb')} GB, "
                               f"disk {s['disk_free_gb']} GB")
        time.sleep(10)


def _pid_alive(pid):
    h = ctypes.windll.kernel32.OpenProcess(0x1000, False, pid)        # PROCESS_QUERY_LIMITED_INFORMATION
    if not h:
        return False
    code = ctypes.c_ulong()
    ctypes.windll.kernel32.GetExitCodeProcess(h, ctypes.byref(code))
    ctypes.windll.kernel32.CloseHandle(h)
    return code.value == 259                                          # STILL_ACTIVE


def _try_one(path, payload):
    path.parent.mkdir(parents=True, exist_ok=True)
    while True:
        try:
            fd = os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            os.write(fd, payload); os.close(fd)
            return None
        except FileExistsError:
            try:
                held = json.loads(path.read_text(encoding='utf-8'))
            except (ValueError, OSError):
                held = {}
            if held.get('pid') and not _pid_alive(held['pid']):
                path.unlink(missing_ok=True)                          # owner process is gone: stale lock
                continue
            return held or {'lock': str(path)}


def _release(paths):
    for p in paths:
        try:
            if json.loads(p.read_text(encoding='utf-8')).get('pid') == os.getpid():
                p.unlink(missing_ok=True)                             # only our own lock files
        except (ValueError, OSError):
            pass


def _acquire(kind, tag, timeout):
    """All locks in a fixed order (no deadlock between copies); on any busy lock release ours and wait."""
    payload = json.dumps(dict(pid=os.getpid(), kind=kind, tag=tag, root=ROOT.name, utc=datetime.now(timezone.utc).isoformat())).encode()
    t0 = time.time()
    while True:
        taken, busy = [], None
        for p in LOCKS:
            busy = _try_one(p, payload)
            if busy is not None:
                break
            taken.append(p)
        if busy is None:
            return
        _release(taken)
        if time.time() - t0 > timeout:
            raise LowResources(f'GPU busy: {busy}')
        time.sleep(5)


def busy():
    """Who holds a heavy-job lock right now (any working copy), or None."""
    for p in LOCKS:
        try:
            held = json.loads(p.read_text(encoding='utf-8'))
            if held.get('pid') and _pid_alive(held['pid']):
                return held
        except (ValueError, OSError):
            pass
    return None


@contextmanager
def heavy_job(kind, tag='', min_ram_gb=1.5, min_commit_gb=3.0, min_vram_gb=0.0, timeout=1800, meta=None):
    """One heavy GPU job at a time; logs time, peak VRAM, mean power and integrated energy (Wh) of the whole GPU."""
    _acquire(kind, tag, timeout)
    samples, stop = [], threading.Event()

    def sampler():
        while not stop.is_set():
            try:
                g = _gpu(); samples.append((time.time(), g.get('power_w'), g['vram_used_gb'], g.get('gpu_temp_c')))
            except Exception:
                pass
            stop.wait(2.0)

    rec = dict(kind=kind, tag=tag, sprint=SPRINT, start_utc=datetime.now(timezone.utc).isoformat(timespec='seconds'), meta=meta or {})
    th = None
    try:
        rec['before'] = wait_for(min_ram_gb, min_commit_gb, min_vram_gb, timeout=min(timeout, 600), tag=f'{kind}:{tag}')
        t0 = time.time()
        th = threading.Thread(target=sampler, daemon=True); th.start()
        rec['outcome'] = 'error'
        yield rec
        rec['outcome'] = rec.get('outcome_override', 'ok')
    finally:
        stop.set()
        if th:
            th.join(5)
            rec['seconds'] = round(time.time() - t0, 1)
            pw = [(t, p) for t, p, _, _ in samples if p is not None]
            rec['energy_wh'] = round(sum((b[0] - a[0]) * (a[1] + b[1]) / 2 for a, b in zip(pw, pw[1:])) / 3600, 3) if len(pw) > 1 else None
            rec['power_mean_w'] = round(sum(p for _, p in pw) / len(pw), 1) if pw else None
            rec['vram_peak_gb'] = max((v for _, _, v, _ in samples), default=None)
            rec['temp_max_c'] = max((c for _, _, _, c in samples if c is not None), default=None)
            rec['energy_note'] = 'cała karta GPU (nvidia-smi power.draw), bez CPU/RAM/dysku'
        rec['end_utc'] = datetime.now(timezone.utc).isoformat(timespec='seconds')
        JOBS.parent.mkdir(parents=True, exist_ok=True)
        with JOBS.open('a', encoding='utf-8') as f:
            f.write(json.dumps(rec, ensure_ascii=False) + '\n')
        _release(LOCKS)


if __name__ == '__main__':
    import sys
    if sys.argv[1:2] == ['status']:                                      # who holds the machine-wide GPU lock (any agent)
        print(json.dumps(busy(), ensure_ascii=False))
    elif sys.argv[1:2] == ['hold']:
        # hold KIND TAG MINUTES - keep the shared GPU lock while an external tool renders (Mirli MCP, Blender UI, ComfyUI UI).
        # Run it in its own terminal, start the render, stop with Ctrl+C when done (or it releases after MINUTES).
        kind, tag = (sys.argv[2:3] or ['external'])[0], (sys.argv[3:4] or [''])[0]
        minutes = float((sys.argv[4:5] or ['30'])[0])
        with heavy_job(kind, tag, timeout=1800) as r:
            print(f'HELD gpu lock for {kind}:{tag} up to {minutes:g} min (Ctrl+C releases)', flush=True)
            try:
                time.sleep(minutes * 60)
            except KeyboardInterrupt:
                r['outcome_override'] = 'released_by_user'
        print('released')
    elif sys.argv[1:] == ['--selftest']:                                   # shared lock blocks a second holder, then releases
        with heavy_job('selftest', 'lock', timeout=5) as r:
            print('held', [str(p) for p in LOCKS if p.exists()], 'busy()', busy())
        print('after release', [str(p) for p in LOCKS if p.exists()])
    else:
        print(json.dumps(snapshot('manual'), ensure_ascii=False, indent=1))

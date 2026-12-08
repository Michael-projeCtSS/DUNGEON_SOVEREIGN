"""GPU / RAM guard for local generation (U06). Stands in for the GPU_RESOURCE_MANAGER named in the brief, which does not exist in the repo.

snapshot() reads physical RAM, commit charge (Windows GlobalMemoryStatusEx) and VRAM (nvidia-smi).
wait_for(min_ram_gb, min_commit_gb, min_vram_gb) waits up to `timeout` s for enough headroom, else raises LowResources.
Every check is appended to reports/U06/data/resources.jsonl so the report can show real measurements.

python tools/local_ai/gpu_guard.py            -> prints one snapshot and logs it
"""
import ctypes
import json
import subprocess
import time
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LOG = ROOT / 'reports/U06/data/resources.jsonl'


class LowResources(RuntimeError):
    pass


class _MEMSTAT(ctypes.Structure):
    _fields_ = [('dwLength', ctypes.c_ulong), ('dwMemoryLoad', ctypes.c_ulong), ('ullTotalPhys', ctypes.c_ulonglong),
                ('ullAvailPhys', ctypes.c_ulonglong), ('ullTotalPageFile', ctypes.c_ulonglong), ('ullAvailPageFile', ctypes.c_ulonglong),
                ('ullTotalVirtual', ctypes.c_ulonglong), ('ullAvailVirtual', ctypes.c_ulonglong), ('ullAvailExtendedVirtual', ctypes.c_ulonglong)]


def snapshot(tag=''):
    m = _MEMSTAT(); m.dwLength = ctypes.sizeof(_MEMSTAT)
    ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
    gb = lambda b: round(b / 2**30, 2)
    s = dict(utc=datetime.now(timezone.utc).isoformat(timespec='seconds'), tag=tag,
             ram_total_gb=gb(m.ullTotalPhys), ram_free_gb=gb(m.ullAvailPhys),
             commit_limit_gb=gb(m.ullTotalPageFile), commit_free_gb=gb(m.ullAvailPageFile))
    try:
        out = subprocess.run(['nvidia-smi', '--query-gpu=name,memory.total,memory.used,utilization.gpu,temperature.gpu',
                              '--format=csv,noheader,nounits'], capture_output=True, text=True, timeout=10).stdout.strip().split(', ')
        s.update(gpu=out[0], vram_total_gb=round(float(out[1]) / 1024, 2), vram_used_gb=round(float(out[2]) / 1024, 2),
                 vram_free_gb=round((float(out[1]) - float(out[2])) / 1024, 2), gpu_util=float(out[3]), gpu_temp_c=float(out[4]))
    except Exception as e:                                      # no GPU info is recorded, not invented
        s['gpu_error'] = str(e)[:120]
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open('a', encoding='utf-8') as f:
        f.write(json.dumps(s, ensure_ascii=False) + '\n')
    return s


def wait_for(min_ram_gb=1.5, min_commit_gb=3.0, min_vram_gb=0.0, timeout=120, tag=''):
    t0 = time.time()
    while True:
        s = snapshot(tag)
        ok = s['ram_free_gb'] >= min_ram_gb and s['commit_free_gb'] >= min_commit_gb and s.get('vram_free_gb', 99) >= min_vram_gb
        if ok:
            return s
        if time.time() - t0 > timeout:
            raise LowResources(f"{tag}: RAM {s['ram_free_gb']} GB, commit {s['commit_free_gb']} GB, VRAM {s.get('vram_free_gb')} GB")
        time.sleep(10)


if __name__ == '__main__':
    print(json.dumps(snapshot('manual'), ensure_ascii=False, indent=1))

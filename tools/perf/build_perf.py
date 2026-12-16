"""CP028 (CP029: --cp, --res): standalone Windows build of the necropolis + performance runs with 5/20/40 heroes (and a long session).

Runs under the machine-wide heavy-job lock (tools/local_ai/gpu_guard.py), so it never overlaps another agent's
render, local AI job or Unity build. For each run: starts the player with -dsPerf N at 1920x1080 windowed, samples
the GPU (nvidia-smi: utilisation, VRAM) and the process (working set, private bytes, CPU) every second, then merges
the harness JSON (frame times, CPU/GPU timings, draw calls, memory, AI cost) into reports/U09/data/perf_build_cp028.json.

python tools/perf/build_perf.py [--skip-build] [--seconds 60] [--long 600] [--heroes 5 20 40]
"""
import argparse
import json
import os
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools' / 'local_ai'))
os.environ.setdefault('DS_SPRINT', 'U09')
import gpu_guard  # noqa: E402

PROJECT = ROOT / 'Unity' / 'DUNGEON SOVEREIGN'
CP = 'cp028'
BUILD = ROOT / '.local' / 'builds' / 'U09_CP028'
EXE = BUILD / 'DungeonSovereign.exe'
OUT = ROOT / 'reports' / 'U09' / 'data' / 'perf_build_cp028.json'
RAW = ROOT / '.local' / 'perf_cp028'
RES = (1920, 1080)


def configure(cp, res):
    global CP, BUILD, EXE, OUT, RAW, RES
    CP = cp.lower()
    BUILD = ROOT / '.local' / 'builds' / f'U09_{CP.upper()}'
    EXE = BUILD / 'DungeonSovereign.exe'
    OUT = ROOT / 'reports' / 'U09' / 'data' / f'perf_build_{CP}.json'
    RAW = ROOT / '.local' / f'perf_{CP}'
    RES = tuple(int(x) for x in res.lower().split('x'))


def unity(*args, timeout=3600):
    r = subprocess.run(['unity', 'command', *args], cwd=PROJECT, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=timeout)
    return r.stdout + r.stderr


def gpu_sample():
    out = subprocess.run(['nvidia-smi', '--query-gpu=utilization.gpu,memory.used', '--format=csv,noheader,nounits'],
                         capture_output=True, text=True, timeout=10).stdout.strip().split(', ')
    return float(out[0]), float(out[1])


def proc_sample(pid):
    ps = ('$p = Get-Process -Id %d -ErrorAction SilentlyContinue; if ($p) { "{0} {1} {2}" -f $p.WorkingSet64, $p.PrivateMemorySize64, $p.TotalProcessorTime.TotalSeconds }' % pid)
    out = subprocess.run(['powershell', '-NoProfile', '-Command', ps], capture_output=True, text=True, timeout=15).stdout.split()
    return [float(x.replace(',', '.')) for x in out] if len(out) == 3 else None


def run(heroes, seconds):
    RAW.mkdir(parents=True, exist_ok=True)
    out = RAW / f'perf_{heroes}_{int(seconds)}_{RES[1]}p.json'
    out.unlink(missing_ok=True)
    gpu_idle = gpu_sample()
    p = subprocess.Popen([str(EXE), '-dsPerf', str(heroes), '-dsSeconds', str(seconds), '-dsOut', str(out),
                          '-screen-width', str(RES[0]), '-screen-height', str(RES[1]), '-screen-fullscreen', '0', '-logFile', str(RAW / f'player_{heroes}_{RES[1]}p.log')])
    samples, t0, cpu0 = [], time.time(), None
    while p.poll() is None:
        time.sleep(1.0)
        try:
            g = gpu_sample(); pr = proc_sample(p.pid)
        except Exception:
            continue
        if pr:
            if cpu0 is None:
                cpu0 = (time.time(), pr[2])
            samples.append(dict(t=round(time.time() - t0, 1), gpu_util=g[0], vram_mb=g[1], ws_mb=pr[0] / 2**20, private_mb=pr[1] / 2**20, cpu_s=pr[2]))
        if time.time() - t0 > seconds + 240:
            p.kill(); break
    res = json.loads(out.read_text(encoding='utf-8')) if out.exists() else {'error': 'no harness output'}
    if samples:
        meas = [s for s in samples if s['t'] > 15]                     # after loading and warm-up
        n = max(1, len(meas))
        span = (meas[-1]['t'] - meas[0]['t']) if len(meas) > 1 else 1
        res['external'] = dict(
            gpu_util_avg=round(sum(s['gpu_util'] for s in meas) / n, 1),
            vram_used_mb_max=round(max(s['vram_mb'] for s in meas), 0), vram_idle_mb=gpu_idle[1],
            vram_game_mb=round(max(s['vram_mb'] for s in meas) - gpu_idle[1], 0),
            working_set_mb_max=round(max(s['ws_mb'] for s in meas), 0), private_mb_start=round(meas[0]['private_mb'], 0),
            private_mb_end=round(meas[-1]['private_mb'], 0),
            cpu_cores_busy=round((meas[-1]['cpu_s'] - meas[0]['cpu_s']) / span, 2) if len(meas) > 1 else None,
            note='nvidia-smi (cała karta, VRAM gry = maks. podczas pomiaru − przed startem) i licznik procesu Windows')
        res['external_series'] = samples[::max(1, len(samples) // 120)]
    return res


SAMPLE = True
PROFILE = False
FULLSCREEN = '0'


def run_walk(seconds):
    """CP042: the real expedition (-dsWalk, WalkPerf.cs) with per-frame hitch attribution, plus the external samples."""
    RAW.mkdir(parents=True, exist_ok=True)
    out = RAW / f'walk_{RES[1]}p.json'
    out.unlink(missing_ok=True)
    gpu_idle = gpu_sample()
    extra = ['-dsProfile', str(RAW / f'profile_{RES[1]}p')] if PROFILE else []
    p = subprocess.Popen([str(EXE), '-dsWalk', '-dsSeconds', str(seconds), '-dsOut', str(out), *extra,
                          '-screen-width', str(RES[0]), '-screen-height', str(RES[1]), '-screen-fullscreen', FULLSCREEN, '-logFile', str(RAW / f'player_walk_{RES[1]}p.log')])
    samples, t0 = [], time.time()
    while p.poll() is None:
        time.sleep(1.0)
        if not SAMPLE:                       # CP042: nvidia-smi/PowerShell polling off (does the measurement itself cause hitches?)
            if time.time() - t0 > seconds + 240:
                p.kill(); break
            continue
        try:
            g = gpu_sample(); pr = proc_sample(p.pid)
        except Exception:
            continue
        if pr:
            samples.append(dict(t=round(time.time() - t0, 1), gpu_util=g[0], vram_mb=g[1], ws_mb=pr[0] / 2**20, private_mb=pr[1] / 2**20, cpu_s=pr[2]))
        if time.time() - t0 > seconds + 240:
            p.kill(); break
    res = json.loads(out.read_text(encoding='utf-8')) if out.exists() else {'error': 'no walk output'}
    meas = [s for s in samples if s['t'] > 10]
    if len(meas) > 1:
        span = meas[-1]['t'] - meas[0]['t']
        res['external'] = dict(gpu_util_avg=round(sum(s['gpu_util'] for s in meas) / len(meas), 1),
                               vram_game_mb=round(max(s['vram_mb'] for s in meas) - gpu_idle[1], 0),
                               working_set_mb_max=round(max(s['ws_mb'] for s in meas), 0),
                               private_mb_start=round(meas[0]['private_mb'], 0), private_mb_end=round(meas[-1]['private_mb'], 0),
                               cpu_cores_busy=round((meas[-1]['cpu_s'] - meas[0]['cpu_s']) / span, 2),
                               note='nvidia-smi (VRAM gry = maks. − przed startem) i licznik procesu Windows')
    return res


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--skip-build', action='store_true')
    ap.add_argument('--seconds', type=float, default=60)
    ap.add_argument('--long', type=float, default=0)
    ap.add_argument('--heroes', type=int, nargs='*', default=[5, 20, 40])
    ap.add_argument('--cp', default='cp028')
    ap.add_argument('--res', default='1920x1080', help='window size; several: 1920x1080,2560x1440')
    ap.add_argument('--walk', type=float, default=0, help='CP042: also play the real expedition (max seconds) per resolution')
    ap.add_argument('--no-sample', action='store_true', help='CP042: walk without nvidia-smi/process polling')
    ap.add_argument('--profile', action='store_true', help='CP042: binary profiler log around room changes and fight starts')
    ap.add_argument('--fullscreen', action='store_true', help='CP042: walk in fullscreen instead of a window')
    ap.add_argument('--tag', default='', help='CP042: suffix of the output file (e.g. before / after)')
    a = ap.parse_args()
    resolutions = a.res.split(',')
    global SAMPLE, FULLSCREEN, PROFILE
    PROFILE = a.profile
    SAMPLE = not a.no_sample; FULLSCREEN = '1' if a.fullscreen else '0'
    configure(a.cp, resolutions[0])
    global OUT
    if a.tag:
        OUT = OUT.with_name(OUT.stem + '_' + a.tag + OUT.suffix)
    with gpu_guard.heavy_job('unity-build-perf', f'{CP.upper()} Windows build + {"/".join(map(str, a.heroes))} @ {a.res}', timeout=5400) as rec:
        report = dict(generated=f'{CP.upper()} tools/perf/build_perf.py', build=str(EXE.relative_to(ROOT)).replace('\\', '/'), runs={})
        if not a.skip_build:
            t = time.time()
            log = unity('script', 'run', '--file', 'AgentScripts/U09Build.cs', '--entry', 'U09Build.Windows',
                        '--args', json.dumps([str(BUILD).replace('\\', '/'), True]), '--timeout', '3500', timeout=3600)
            report['build_log'] = [l.replace(str(ROOT).replace('\\', '/') + '/', '') for l in log.splitlines() if 'result' in l or 'error' in l.lower()][:6]   # no private paths
            report['build_s'] = round(time.time() - t)
            print('\n'.join(report['build_log']))
        if not EXE.exists():
            raise SystemExit('build missing')
        report['build_size_mb'] = round(sum(f.stat().st_size for f in BUILD.rglob('*') if f.is_file()) / 2**20)
        for res in resolutions:
            configure(a.cp, res)
            for h in a.heroes:
                key = str(h) if res == resolutions[0] else f'{h}@{RES[1]}p'
                print(f'run {key} heroes ...', flush=True)
                report['runs'][key] = run(h, a.seconds)
                report['runs'][key]['resolution'] = f'{RES[0]}x{RES[1]}'
                ph = report['runs'][key].get('phases', {}).get('gameplay', {})
                print(f"  {key}: {ph.get('fps')} fps, 1% {ph.get('fps_1pct_low')}, draw {ph.get('draw_calls')}", flush=True)
        if a.walk:
            report['walks'] = {}
            for res in resolutions:
                configure(a.cp, res)
                print(f'walk {RES[1]}p ...', flush=True)
                report['walks'][f'{RES[1]}p'] = run_walk(a.walk)
                o = report['walks'][f'{RES[1]}p'].get('overall', {})
                print(f"  walk {RES[1]}p: {o.get('fps')} fps, 1% {o.get('fps_1pct_low')}, 0.1% {o.get('fps_01pct_low')}, max {o.get('ft_max_ms')} ms, >50 ms {o.get('frames_over_50ms')}", flush=True)
        configure(a.cp, resolutions[0])
        if a.tag:
            OUT = OUT.with_name(OUT.stem + '_' + a.tag + OUT.suffix)
        prev = json.loads(OUT.read_text(encoding='utf-8')) if OUT.exists() else {}
        if not a.long and 'long_session' in prev:
            report['long_session'] = prev['long_session']
            report['long_session_note'] = 'z poprzedniego przebiegu tego samego dnia (harness przed poprawką median CPU/GPU: średnie, gpu_ms z odrzutami nieważny)'
        if a.long:
            print(f'long session {a.long}s ...', flush=True)
            report['long_session'] = run(40, a.long)
        rec['meta'] = dict(heroes=a.heroes, seconds=a.seconds, long=a.long, res=a.res)
    OUT.write_text(json.dumps(report, ensure_ascii=False, indent=1).replace('\n', '\r\n') + '\r\n', encoding='utf-8')
    print('→', OUT)


if __name__ == '__main__':
    main()

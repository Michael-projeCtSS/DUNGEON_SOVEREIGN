#!/usr/bin/env python3
"""Studio coordination (U09-CP059): resource locks and file claims for the departments (subagents) and the TD.

  run <unity|blender|gpu> <DEPT> [--wait S] -- <command...>   run a command while holding the resource lock
                                                             (one Unity operation and one heavy Blender job at a time;
                                                             waits while free RAM < --min-ram GB)
  hold <resource> <DEPT> <minutes>                           hold a lock from a shell (Ctrl+C or timeout releases it)
  claim <DEPT> <path|glob> [--task T]                        reserve files before editing (fails on overlap with
                                                             another department's claim; same dept = OK)
  release <DEPT> [path|glob|--all]                           drop claims
  status                                                     locks, claims, free RAM / VRAM

Departments: 3D, ANIM, GAMEPLAY, TD. State: .local/shared/ (machine-wide, inside the main repo).
Never removes another holder's live lock; a lock whose PID is gone is stale and is taken over.
"""
import argparse, fnmatch, json, os, subprocess, sys, time
from datetime import datetime, timezone
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import studio_paths as SP  # noqa: E402

SHARED = SP.SHARED
CLAIMS = SHARED / 'studio_claims.json'
DEPTS = ('3D', 'ANIM', 'GAMEPLAY', 'TD')
RES = ('unity', 'blender', 'gpu')


def now():
    return datetime.now(timezone.utc).isoformat(timespec='seconds')


def pid_alive(pid):
    if not pid:
        return False
    if os.name == 'nt':
        r = subprocess.run(['tasklist', '/FI', f'PID eq {pid}', '/NH'], capture_output=True, text=True)
        return str(pid) in r.stdout
    try:
        os.kill(pid, 0)
        return True
    except OSError:
        return False


def free_ram_gb():
    try:
        if os.name == 'nt':
            import ctypes

            class M(ctypes.Structure):
                _fields_ = [('l', ctypes.c_ulong), ('load', ctypes.c_ulong), ('tot', ctypes.c_ulonglong), ('avail', ctypes.c_ulonglong),
                            ('tp', ctypes.c_ulonglong), ('ap', ctypes.c_ulonglong), ('tv', ctypes.c_ulonglong), ('av', ctypes.c_ulonglong),
                            ('x', ctypes.c_ulonglong)]
            m = M(); m.l = ctypes.sizeof(M)
            ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
            return m.avail / 2**30
    except Exception:
        pass
    return float('nan')


def vram():
    try:
        r = subprocess.run(['nvidia-smi', '--query-gpu=memory.used,memory.total', '--format=csv,noheader,nounits'],
                           capture_output=True, text=True, timeout=10)
        u, t = [int(x) for x in r.stdout.split(',')[:2]]
        return f'{u}/{t} MiB'
    except Exception:
        return 'NOT AVAILABLE'


def lockfile(res):
    return SHARED / f'studio_{res}.lock'


def acquire(res, dept, tag, wait, min_ram):
    SHARED.mkdir(parents=True, exist_ok=True)
    lf, t0, said = lockfile(res), time.time(), False
    while True:
        if free_ram_gb() >= min_ram or res == 'unity':   # the Unity editor is already resident; its operations add little
            try:
                fd = os.open(lf, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
                os.write(fd, json.dumps(dict(res=res, dept=dept, tag=tag, pid=os.getpid(), utc=now())).encode())
                os.close(fd)
                return True
            except FileExistsError:
                try:
                    h = json.loads(lf.read_text(encoding='utf-8'))
                except Exception:
                    h = {}
                if not pid_alive(h.get('pid')):
                    lf.unlink(missing_ok=True)
                    continue
                if not said:
                    print(f'[studio_lock] {res} held by {h.get("dept")} ({h.get("tag")}) since {h.get("utc")}; waiting', file=sys.stderr)
                    said = True
        elif not said:
            print(f'[studio_lock] free RAM {free_ram_gb():.1f} GB < {min_ram} GB; waiting', file=sys.stderr)
            said = True
        if time.time() - t0 > wait:
            return False
        time.sleep(5)


def release_lock(res):
    lf = lockfile(res)
    try:
        if json.loads(lf.read_text(encoding='utf-8')).get('pid') == os.getpid():
            lf.unlink()
    except Exception:
        pass


def cmd_run(a):
    if not a.command:
        sys.exit('nothing to run (use -- <command>)')
    if not acquire(a.res, a.dept, ' '.join(a.command)[:80], a.wait, a.min_ram):
        sys.exit(f'[studio_lock] {a.res} busy for {a.wait}s - task stays queued, try later')
    try:
        return subprocess.run(a.command if len(a.command) > 1 else a.command[0], shell=len(a.command) == 1).returncode
    finally:
        release_lock(a.res)


def cmd_hold(a):
    if not acquire(a.res, a.dept, 'hold', a.wait, a.min_ram):
        sys.exit('busy')
    print(f'holding {a.res} for {a.minutes} min (Ctrl+C releases)')
    try:
        time.sleep(a.minutes * 60)
    except KeyboardInterrupt:
        pass
    finally:
        release_lock(a.res)


def load_claims():
    try:
        return json.loads(CLAIMS.read_text(encoding='utf-8'))
    except Exception:
        return []


def save_claims(c):
    SHARED.mkdir(parents=True, exist_ok=True)
    tmp = CLAIMS.with_suffix(f'.{os.getpid()}.tmp')
    tmp.write_text(json.dumps(c, ensure_ascii=False, indent=1), encoding='utf-8')
    os.replace(tmp, CLAIMS)


def overlap(a, b):
    a, b = a.replace('\\', '/').rstrip('/'), b.replace('\\', '/').rstrip('/')
    return a == b or fnmatch.fnmatch(a, b) or fnmatch.fnmatch(b, a) or a.startswith(b + '/') or b.startswith(a + '/')


def cmd_claim(a):
    c = load_claims()
    clash = [x for x in c if x['dept'] != a.dept and overlap(x['path'], a.path)]
    if clash:
        for x in clash:
            print(f"CLAIMED by {x['dept']} ({x.get('task')}): {x['path']} since {x['utc']}")
        return 2
    if not any(x['dept'] == a.dept and x['path'] == a.path for x in c):
        c.append(dict(dept=a.dept, path=a.path, task=a.task, utc=now()))
        save_claims(c)
    print(f'claimed {a.path} for {a.dept}')
    return 0


def cmd_release(a):
    c = load_claims()
    keep = [x for x in c if not (x['dept'] == a.dept and (a.all or a.path is None or x['path'] == a.path))]
    save_claims(keep)
    print(f'released {len(c) - len(keep)} claim(s) of {a.dept}')
    return 0


def cmd_status(a):
    print(f'free RAM {free_ram_gb():.1f} GB | VRAM {vram()}')
    for r in RES:
        lf = lockfile(r)
        if lf.exists():
            h = json.loads(lf.read_text(encoding='utf-8') or '{}')
            print(f"lock {r}: {h.get('dept')} {h.get('tag')} pid {h.get('pid')} {'alive' if pid_alive(h.get('pid')) else 'STALE'}")
        else:
            print(f'lock {r}: free')
    for x in load_claims():
        print(f"claim {x['dept']:<8} {x.get('task') or '-':<10} {x['path']}")
    return 0


if __name__ == '__main__':
    argv = sys.argv[1:]
    cmd = []
    if '--' in argv:
        i = argv.index('--')
        argv, cmd = argv[:i], argv[i + 1:]
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sp = ap.add_subparsers(dest='cmd', required=True)
    for name in ('run', 'hold'):
        s = sp.add_parser(name)
        s.add_argument('res', choices=RES)
        s.add_argument('dept', choices=DEPTS)
        if name == 'hold':
            s.add_argument('minutes', type=float)
        s.add_argument('--wait', type=float, default=3600)
        s.add_argument('--min-ram', type=float, default=3.0)
    s = sp.add_parser('claim'); s.add_argument('dept', choices=DEPTS); s.add_argument('path'); s.add_argument('--task')
    s = sp.add_parser('release'); s.add_argument('dept', choices=DEPTS); s.add_argument('path', nargs='?'); s.add_argument('--all', action='store_true')
    sp.add_parser('status')
    a = ap.parse_args(argv)
    a.command = cmd
    sys.exit(dict(run=cmd_run, hold=cmd_hold, claim=cmd_claim, release=cmd_release, status=cmd_status)[a.cmd](a))

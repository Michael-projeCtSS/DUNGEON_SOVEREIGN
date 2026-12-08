"""U03 FINAL · F2 orchestrator: one base at a time, resumable stages, memory log, staging before Unity.

python tools/local_ai/u03f_run.py build <base> <ref.png> [--tag F2]      run every stage not yet checkpointed
python tools/local_ai/u03f_run.py promote <base> [--tag F2]              after QA review: archive the Unity version, copy staged
python tools/local_ai/u03f_run.py archive <base> <tag>                   rebuild an older tag's export into .local/u03f/archive

Stages (checkpoint .local/u03/bases/<base>/<tag>/f2_state.json; a stage whose outputs exist and are newer than its
inputs is skipped, so an interrupted run never repeats a finished generation):
  mesh   Pixal3D 30k from the reference (recovers a finished ComfyUI job from job.json instead of re-submitting)
  proj   BiRefNet mask, IoU camera fit, front projection bake 2048
  clean  optional: delete a generator artefact inside given boxes, close the hole; 'r:xmax,zmin,zmax,iters' entries
         flatten a crest of spikes along the spine (tools/blender/u03f_clean.py)
  topo   hand/thigh separation check on the generated mesh, before rigging (tools/local_ai/u03f_topo.py)
  keep   rig, 7 clips, weights, face variants, skin mask, tones, FBX -> .local/u03f/stage/<tag>/<Key> (never Unity)
  qa     matte/clay audit renders (front, back, side, face, hand, shoulder), clip frames, weights, review sheet
  anim   clip recordings (GIF) of the textured rig
After every stage that used ComfyUI the models are unloaded (POST /free). Each stage records its time, the lowest free
RAM and highest GPU memory seen while it ran (sampled every 2 s). Exits non-zero on a failed stage; the state keeps it.
"""
import argparse
import ctypes
import json
import shutil
import subprocess
import sys
import threading
import time
import urllib.request
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PY = r'C:\AI\ComfyUI_windows_portable\python_embeded\python.exe'
BLENDER = r'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
COMFY_OUT = Path(r'C:\AI\ComfyUI_windows_portable\ComfyUI\output')
UNITY_ART = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/U03F'
STAGE = ROOT / '.local/u03f/stage'
ARCHIVE = ROOT / '.local/u03f/archive'
QA = ROOT / '.local/u03f/qa'


class MemStat(ctypes.Structure):
    _fields_ = [('dwLength', ctypes.c_ulong), ('dwMemoryLoad', ctypes.c_ulong), ('ullTotalPhys', ctypes.c_ulonglong),
                ('ullAvailPhys', ctypes.c_ulonglong), ('ullTotalPageFile', ctypes.c_ulonglong),
                ('ullAvailPageFile', ctypes.c_ulonglong), ('ullTotalVirtual', ctypes.c_ulonglong),
                ('ullAvailVirtual', ctypes.c_ulonglong), ('ullAvailExtendedVirtual', ctypes.c_ulonglong)]


def ram_free_mb():
    m = MemStat(); m.dwLength = ctypes.sizeof(MemStat)
    ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
    return int(m.ullAvailPhys / 2**20)


def vram_used_mb():
    try:
        out = subprocess.run(['nvidia-smi', '--query-gpu=memory.used', '--format=csv,noheader,nounits'],
                             capture_output=True, text=True, timeout=10).stdout
        return int(out.strip().splitlines()[0])
    except Exception:
        return -1


class Sampler:
    def __init__(self):
        self.ram_min, self.vram_max, self._stop = ram_free_mb(), vram_used_mb(), threading.Event()
        self.t = threading.Thread(target=self.loop, daemon=True)

    def loop(self):
        while not self._stop.wait(2.0):
            self.ram_min = min(self.ram_min, ram_free_mb())
            self.vram_max = max(self.vram_max, vram_used_mb())

    def __enter__(self):
        self.t.start(); return self

    def __exit__(self, *a):
        self._stop.set(); self.t.join()


def comfy_free():
    try:
        req = urllib.request.Request('http://127.0.0.1:8188/free', data=json.dumps(
            dict(unload_models=True, free_memory=True)).encode(), headers={'Content-Type': 'application/json'})
        urllib.request.urlopen(req, timeout=30).read()
        time.sleep(3)
        return True
    except Exception as e:
        print('comfy_free failed:', e, flush=True)
        return False


def run(cmd, log, ok_marker=None, cwd=ROOT):
    p = subprocess.run([str(c) for c in cmd], capture_output=True, text=True, encoding='utf-8', errors='replace', cwd=cwd)
    out = p.stdout + p.stderr
    with open(log, 'a', encoding='utf-8') as f:
        f.write(f'\n$ {" ".join(map(str, cmd))[:400]}\n{out[-6000:]}\n')
    bad = p.returncode != 0 or 'Traceback' in out or (ok_marker and ok_marker not in out)
    lines = [l for l in out.splitlines() if any(k in l for k in ('_OK', 'FAILED', 'Error', 'PRODUCE', 'iou', 'TOPO'))]
    for l in lines[-6:]:
        print('   ', l[:220], flush=True)
    if bad:
        raise RuntimeError(f'{Path(str(cmd[1 if str(cmd[0]).endswith("exe") else 0])).name} failed (see {log.name})')
    return out


def rel(p):
    return Path(p).resolve().relative_to(ROOT).as_posix()


def key_of(base):
    sys.path.insert(0, str(ROOT / 'tools/local_ai'))
    from u03_produce import RACES, split
    race, sex = split(base)
    return RACES[race][0] + ('Male' if sex == 'm' else 'Female')


def newer(out, *inputs):
    return out.exists() and all(out.stat().st_mtime >= i.stat().st_mtime for i in inputs if i.exists())


def build(base, ref, tag, only=None, cut=None):
    key = key_of(base)
    raw_dir = ROOT / f'.local/u03/bases/{base}/{tag}_raw'
    work = ROOT / f'.local/u03/bases/{base}/{tag}'
    work.mkdir(parents=True, exist_ok=True); raw_dir.mkdir(parents=True, exist_ok=True)
    state_p = work / 'f2_state.json'
    state = json.loads(state_p.read_text(encoding='utf-8')) if state_p.exists() else dict(base=base, key=key, tag=tag, stages={})
    if ref and (ROOT / ref).exists():
        state['ref'] = Path(ref).as_posix()
    ref = state.get('ref', ref)
    log = work / 'f2_log.txt'
    stage_dir = STAGE / tag / key
    qa = QA / base
    refp = ROOT / ref

    def done(name, **extra):
        state['stages'][name] = dict(done=True, at=datetime.now().isoformat(timespec='seconds'), **extra)
        state_p.write_text(json.dumps(state, indent=1, ensure_ascii=False), encoding='utf-8')

    def stage(name, skip, fn, comfy=False):
        if only and name not in only:
            return
        if skip and state['stages'].get(name, {}).get('done'):
            print(f'[{base}] {name}: checkpoint ok, skipped', flush=True); return
        if skip:
            print(f'[{base}] {name}: outputs present and current, checkpointed without re-running', flush=True)
            done(name, reused=True); return
        print(f'[{base}] {name}: running (free RAM {ram_free_mb()} MB, GPU {vram_used_mb()} MB)', flush=True)
        t0 = time.time()
        with Sampler() as s:
            try:
                extra = fn() or {}
            except Exception as e:
                state['stages'][name] = dict(done=False, error=str(e)[:400], at=datetime.now().isoformat(timespec='seconds'))
                state_p.write_text(json.dumps(state, indent=1, ensure_ascii=False), encoding='utf-8')
                if comfy:
                    comfy_free()
                print(f'[{base}] {name}: FAILED {e}', flush=True)
                sys.exit(2)
        freed = comfy_free() if comfy else None
        done(name, seconds=round(time.time() - t0, 1), ram_min_free_mb=s.ram_min, vram_max_mb=s.vram_max,
             comfy_freed=freed, ram_free_after_mb=ram_free_mb(), vram_after_mb=vram_used_mb(), **extra)
        print(f'[{base}] {name}: done {time.time() - t0:.0f} s, min free RAM {s.ram_min} MB, max GPU {s.vram_max} MB', flush=True)

    # ---- mesh
    def mesh():
        job = raw_dir / 'job.json'
        if job.exists():      # interrupted run: the ComfyUI job may have finished after the client died
            prefix = json.loads(job.read_text(encoding='utf-8'))['prefix']
            hits = sorted(COMFY_OUT.glob(prefix + '*.glb'))
            if hits:
                shutil.copyfile(hits[-1], raw_dir / 'raw.glb')
                if not (raw_dir / 'input.png').exists():
                    shutil.copyfile(refp, raw_dir / 'input.png')
                rec = dict(base=base, tag=f'{tag}_raw', workflow='pixal3d_chest_api.json', model='pixal3d_int8_convrot.safetensors',
                           source=Path(ref).as_posix(), recovered_from=hits[-1].name, prompt_id=json.loads(job.read_text())['prompt_id'],
                           target_faces=30000, texture=1024, paid_pln=0)
                (raw_dir / 'generation.json').write_text(json.dumps(rec, indent=1), encoding='utf-8')
                job.unlink()
                print('    recovered finished ComfyUI job', hits[-1].name, flush=True)
                return dict(recovered=hits[-1].name)
        run([PY, 'u03_factory.py', 'mesh', '--base', base, '--src', refp, '--tag', f'{tag}_raw'], log, cwd=ROOT / 'tools/local_ai')
        shutil.copyfile(refp, raw_dir / 'input.png')
    stage('mesh', newer(raw_dir / 'raw.glb', refp) and (raw_dir / 'generation.json').exists(), mesh, comfy=True)

    # ---- projection
    def proj():
        shutil.copyfile(refp, work / 'input.png')
        if (raw_dir / 'generation.json').exists():
            shutil.copyfile(raw_dir / 'generation.json', work / 'generation.json')
        run([PY, 'tools/local_ai/u03f_refs.py', 'mask', '--base', base, '--src', work / 'input.png', '--out', work / 'mask.png'], log)
        comfy_free()
        P = 'tools/blender/u03f_project.py'
        run([BLENDER, '-b', '--factory-startup', '--python', P, '--', raw_dir / 'raw.glb', work / 'input.png', work / 'mask.png',
             work / 'raw.glb', '--dump', work / 'mesh.npz'], log, 'DUMP_OK')
        run([PY, 'tools/local_ai/u03f_fit.py', work / 'mesh.npz', work / 'mask.png', work / 'cam.json'], log)
        run([BLENDER, '-b', '--factory-startup', '--python', P, '--', raw_dir / 'raw.glb', work / 'input.png', work / 'mask.png',
             work / 'raw.glb', '--cam', work / 'cam.json', '--tex', '2048'], log, 'PROJECT_OK')
        (work / 'mesh.npz').unlink(missing_ok=True)
        return dict(iou=json.loads((work / 'cam.json').read_text())['iou'])
    stage('proj', newer(work / 'raw.glb', raw_dir / 'raw.glb', refp) and (work / 'cam.json').exists(), proj, comfy=True)

    # ---- artefact removal (optional, per base: --cut "xmax,ymin,ymax,zmin,zmax;..." in figure-height units)
    if cut is not None:
        state['cut'] = cut
    boxes = [b for b in (state.get('cut') or '').split(';') if b.strip()]
    if boxes:
        def clean():
            if not (work / 'raw_proj.glb').exists() or not newer(work / 'raw_proj.glb', work / 'raw.json'):
                shutil.copyfile(work / 'raw.glb', work / 'raw_proj.glb')       # projected mesh before cleaning
            cmd = [BLENDER, '-b', '--factory-startup', '--python', 'tools/blender/u03f_clean.py', '--', work / 'raw_proj.glb',
                   work / 'raw_clean.glb']
            for b in boxes:
                cmd += ['--ridge', b[2:]] if b.startswith('r:') else ['--box', b]
            run(cmd, log, 'CLEAN_OK')
            shutil.copyfile(work / 'raw_clean.glb', work / 'raw.glb')
            (work / 'raw_clean.glb').unlink()
            r = json.loads((work / 'raw_clean.json').read_text())
            return dict(boxes=boxes, faces_deleted=r['faces_deleted'], holes_filled=r['holes_filled'])
        cj = work / 'raw_clean.json'
        prev = json.loads(cj.read_text()) if cj.exists() else {}
        same = cj.exists() and [','.join(f'{v:g}' for v in b) for b in prev.get('boxes', [])] +             ['r:' + ','.join(f'{v:g}' for v in b) for b in prev.get('ridges', [])] ==             sorted([','.join(f'{float(v):g}' for v in b.split(',')) for b in boxes if not b.startswith('r:')]) +             ['r:' + ','.join(f'{float(v):g}' for v in b[2:].split(',')) for b in boxes if b.startswith('r:')]
        stage('clean', same and (work / 'raw_proj.glb').exists() and newer(cj, work / 'raw_proj.glb'), clean)

    # ---- topology check before rigging
    def topo():
        run([BLENDER, '-b', '--factory-startup', '--python', 'tools/blender/u03f_project.py', '--', work / 'raw.glb',
             work / 'input.png', work / 'mask.png', work / 'tmp.glb', '--dump', work / 'topo.npz'], log, 'DUMP_OK')
        out = run([PY, 'tools/local_ai/u03f_topo.py', work / 'topo.npz', work / 'topo.json'], log, 'TOPO')
        (work / 'topo.npz').unlink(missing_ok=True)
        t = json.loads((work / 'topo.json').read_text())
        return dict(hands_separate=t['hands_separate'], min_gap_m=t.get('min_hand_leg_gap'))
    stage('topo', newer(work / 'topo.json', work / 'raw.glb'), topo)

    # ---- keep stage into staging (Unity untouched)
    def keep():
        stage_dir.parent.mkdir(parents=True, exist_ok=True)
        out = run([PY, 'tools/local_ai/u03_produce.py', base, '--tag', tag, '--art', rel(STAGE / tag), '--ref', rel(work / 'input.png'),
                   '--status', 'REVISE: ocena właściciela (U03F F2)'], log, 'PRODUCE_OK')
        k = json.loads((work / 'keep.json').read_text(encoding='utf-8'))
        return dict(clips=len(k.get('clips', [])) if isinstance(k.get('clips'), list) else k.get('clips'),
                    bones=k.get('bones'), separation=k.get('hanging_hand_separation'))
    fbx = stage_dir / f'SK_{key}.fbx'
    rig_src = ROOT / 'tools/blender/u02_character.py'   # rig code change -> keep reruns
    stage('keep', newer(fbx, work / 'raw.glb', rig_src) and newer(work / 'keep.json', work / 'raw.glb', rig_src), keep)

    # ---- QA renders and sheet
    def qa_fn():
        qa.mkdir(parents=True, exist_ok=True)
        for c, label in (('--matte', f'U03_{base}'), ('--clay', f'U03_{base}_clay')):
            run([BLENDER, '-b', '--factory-startup', '--python', 'tools/blender/u02_audit_render.py', '--', qa, label, work / 'raw.glb', c],
                log, 'AUDIT_OK')
        run([BLENDER, '-b', work / f'{base}_rig.blend', '--python', 'tools/blender/u02_deform_sheet.py', '--', qa / 'deform', key],
            log, 'DEFORM_OK')
        D = qa / 'deform'
        run([PY, 'tools/local_ai/u03_sheet.py', qa / f'sheet_{base}.png', '360', work / 'input.png', qa / f'U03_{base}_front.png',
             qa / f'U03_{base}_back.png', qa / f'U03_{base}_clay_side.png', qa / f'U03_{base}_face.png', qa / f'U03_{base}_hand.png',
             qa / f'U03_{base}_clay_shoulder.png', qa / f'U03_{base}_clay_hand.png'] +
            [D / f'deform_{key}_{c}_{v}.png' for c, v in (('Idle', 'front'), ('Walk', 'side'), ('Run', 'side'), ('Attack', 'front'),
                                                          ('Attack', 'side'), ('Cast', 'front'), ('Hit', 'front'), ('Death', 'side'))] +
            [D / f'weights_{key}_LeftArm.png', D / f'weights_{key}_LeftUpLeg.png'], log)
    stage('qa', newer(qa / f'sheet_{base}.png', work / 'keep.json'), qa_fn)

    # ---- clip recordings
    def anim():
        run([BLENDER, '-b', work / f'{base}_rig.blend', '--python', 'tools/blender/u03f_anim.py', '--', qa / 'anim', key], log, 'ANIM_FRAMES_OK')
        run([PY, 'tools/local_ai/u03f_gif.py', qa / 'anim', key], log, 'GIF_OK')
        return dict(gifs=sorted(p.name for p in (qa / 'anim').glob('*.gif')))
    stage('anim', newer(qa / 'anim' / f'{key}_Attack_front.gif', work / 'keep.json'), anim)
    print(f'BUILD_DONE {base} {key} {tag}', flush=True)


def promote(base, tag):
    key = key_of(base)
    work = ROOT / f'.local/u03/bases/{base}/{tag}'
    state_p = work / 'f2_state.json'
    state = json.loads(state_p.read_text(encoding='utf-8'))
    src, dst = STAGE / tag / key, UNITY_ART / key
    if not (src / f'SK_{key}.fbx').exists():
        sys.exit('nothing staged')
    if dst.exists():
        prev = json.loads((dst / 'u03f_version.json').read_text(encoding='utf-8')).get('tag', 'prev') if (dst / 'u03f_version.json').exists() else 'prev'
        arc = ARCHIVE / key / f'{prev}_{datetime.now():%Y%m%d_%H%M%S}'
        arc.mkdir(parents=True, exist_ok=True)
        for f in dst.iterdir():
            if f.suffix != '.meta':
                shutil.copy2(f, arc / f.name)
        print('archived', dst.name, '->', arc.relative_to(ROOT).as_posix())
    dst.mkdir(parents=True, exist_ok=True)
    for f in src.iterdir():
        shutil.copy2(f, dst / f.name)       # same file names: the existing .meta files (GUIDs) keep prefabs linked
    (dst / 'u03f_version.json').write_text(json.dumps(dict(base=base, key=key, tag=tag, promoted=datetime.now().isoformat(timespec='seconds'),
                                                           approved=False), indent=1), encoding='utf-8')
    state['promoted'] = datetime.now().isoformat(timespec='seconds')
    state_p.write_text(json.dumps(state, indent=1, ensure_ascii=False), encoding='utf-8')
    print('PROMOTE_OK', base, key, tag)


def archive(base, tag):
    """Re-export an older tag (kept raw.glb + rig inputs) into the archive, e.g. a version overwritten without staging."""
    key = key_of(base)
    work = ROOT / f'.local/u03/bases/{base}/{tag}'
    dest = ARCHIVE / key / f'{tag}_rebuilt'
    log = work / 'f2_log.txt'
    run([PY, 'tools/local_ai/u03_produce.py', base, '--tag', tag, '--art', rel(dest.parent), '--ref', rel(work / 'input.png'),
         '--status', f'archiwum {tag}'], log, 'PRODUCE_OK')
    built = dest.parent / key
    if built.exists():
        if dest.exists():
            shutil.rmtree(dest)
        built.rename(dest)
    print('ARCHIVE_OK', dest.relative_to(ROOT).as_posix())


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('cmd', choices=['build', 'promote', 'archive'])
    ap.add_argument('base')
    ap.add_argument('ref', nargs='?')
    ap.add_argument('--tag', default='F2')
    ap.add_argument('--only', default='')
    ap.add_argument('--cut', default=None, help='artefact boxes for u03f_clean.py, ; separated')
    a = ap.parse_args()
    if a.cmd == 'build':
        build(a.base, a.ref, a.tag, set(a.only.split(',')) if a.only else None, a.cut)
    elif a.cmd == 'promote':
        promote(a.base, a.tag)
    else:
        archive(a.base, a.ref or a.tag)

"""Animation Factory · source scan (U09). Runs inside Blender headless:

    blender -b --factory-startup --python tools/anim_factory/scan_fbx.py -- <root dir> <out.jsonl>

For every .fbx under <root> (recursively): imports it into an empty scene and writes one JSON line per action with
the armature (bone count, naming family, hips height), the action (frames, fps, length), root motion (horizontal and
vertical displacement of the root-most moving bone between the first and last frame), a loop score (pose distance
between the first and last frame), mesh presence and a motion fingerprint (rounded local rotations of key bones at
8 sample times) used to find duplicates across packs. Read-only on the sources.
"""
import hashlib
import json
import math
import sys
import traceback
from pathlib import Path

import bpy

argv = sys.argv[sys.argv.index('--') + 1:]
ROOT, OUT = Path(argv[0]), Path(argv[1])
files = sorted(p for p in ROOT.rglob('*') if p.suffix.lower() == '.fbx')
done = set()
if OUT.exists():
    for line in OUT.read_text(encoding='utf-8').splitlines():
        try:
            done.add(json.loads(line)['file'])
        except Exception:
            pass

KEY = ('hips', 'spine', 'head', 'upperarm', 'forearm', 'thigh', 'upleg', 'calf', 'leg', 'foot', 'hand', 'arm')


def family(names):
    s = ' '.join(names).lower()
    if 'mixamorig' in s:
        return 'mixamo'
    if 'def-' in s or 'org-' in s:
        return 'rigify'
    if any(n.lower() in ('upperarm.l', 'upperarm_l', 'upperarm.r') for n in names) or 'thigh_l' in s:
        return 'quaternius_universal' if 'root' in s else 'ue_like'
    return 'other'


def norm(n):
    return n.split(':')[-1].lower().replace('.', '_')


def key_bones(arm):
    out = []
    for b in arm.pose.bones:
        n = norm(b.name)
        if any(k in n for k in KEY) and 'twist' not in n and 'ik' not in n:
            out.append(b)
    return out[:24]


def pose_vec(arm, bones):
    v = []
    for b in bones:
        q = b.matrix_basis.to_quaternion()
        if q.w < 0:
            q = -q
        v += [q.w, q.x, q.y, q.z]
    return v


def root_bone(arm):
    for b in arm.pose.bones:
        if b.parent is None:
            return b
    return None


def hips_bone(arm):
    for b in arm.pose.bones:
        if 'hips' in norm(b.name) or norm(b.name) in ('pelvis',):
            return b
    return root_bone(arm)


with OUT.open('a', encoding='utf-8') as fo:
    for f in files:
        rel = str(f.relative_to(ROOT)).replace('\\', '/')
        if rel in done:
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sc = bpy.context.scene
        sc.render.fps, sc.render.fps_base = 24, 1.0
        rec = {'file': rel}
        try:
            bpy.ops.import_scene.fbx(filepath=str(f), use_anim=True, automatic_bone_orientation=False)
            fps = sc.render.fps / sc.render.fps_base
            arms = [o for o in sc.objects if o.type == 'ARMATURE']
            meshes = [o for o in sc.objects if o.type == 'MESH']
            rec.update(fps_scene=round(fps, 3), meshes=len(meshes), mesh_verts=sum(len(m.data.vertices) for m in meshes))
            if not arms:
                rec.update(error='no armature'); fo.write(json.dumps(rec) + '\n'); continue
            arm = max(arms, key=lambda a: len(a.data.bones))
            names = [b.name for b in arm.data.bones]
            rec.update(armature=arm.name, bones=len(names), family=family(names), bone_names=names[:80],
                       scale=round(arm.scale.x, 5))
            actions = list(bpy.data.actions)
            if not actions:
                rec.update(error='no action'); fo.write(json.dumps(rec) + '\n'); continue
            arm.animation_data_create()
            hb = hips_bone(arm); rb = root_bone(arm); kb = key_bones(arm)
            for act in actions:
                r = dict(rec)
                ad = arm.animation_data
                ad.action = act
                if hasattr(ad, 'action_slot') and getattr(act, 'slots', None):
                    try:
                        ad.action_slot = act.slots[0]
                    except Exception:
                        pass
                f0, f1 = act.frame_range
                f0, f1 = int(round(f0)), int(round(f1))
                n = max(1, f1 - f0)

                def at(fr):
                    sc.frame_set(fr)
                    bpy.context.view_layer.update()
                    mw = arm.matrix_world
                    hp = mw @ hb.head if hb else None
                    rp = mw @ rb.head if rb else None
                    return hp, rp, pose_vec(arm, kb)

                h0, r0, p0 = at(f0)
                h1, r1, p1 = at(f1)
                samples = [at(int(round(f0 + n * k / 7)))[2] for k in range(8)]
                fp = hashlib.sha1(json.dumps([[round(x, 1) for x in s] for s in samples]).encode()).hexdigest()[:16]
                loopd = math.sqrt(sum((a - b) ** 2 for a, b in zip(p0, p1)) / max(1, len(p0)))
                hips = []
                for k in range(8):
                    hp, _, _ = at(int(round(f0 + n * k / 7)))
                    hips.append(hp)
                mv = (h1 - h0) if (h0 is not None and h1 is not None) else None
                rmv = (r1 - r0) if (r0 is not None and r1 is not None) else None
                r.update(action=act.name, frame_start=f0, frame_end=f1, frames=n + 1,
                         length_s=round(n / fps, 3) if fps else None, curves=len(getattr(act, 'fcurves', []) or []),
                         hips_disp_xy=round(math.hypot(mv.x, mv.y), 3) if mv is not None else None,
                         hips_disp_z=round(mv.z, 3) if mv is not None else None,
                         root_disp_xy=round(math.hypot(rmv.x, rmv.y), 3) if rmv is not None else None,
                         hips_height=round(sum(p.z for p in hips) / len(hips), 3) if hips and hips[0] is not None else None,
                         loop_err=round(loopd, 4), fingerprint=fp)
                fo.write(json.dumps(r) + '\n')
            fo.flush()
        except Exception as e:
            rec.update(error=f'{type(e).__name__}: {e}', trace=traceback.format_exc()[-400:])
            fo.write(json.dumps(rec) + '\n'); fo.flush()
print('SCAN DONE', len(files))

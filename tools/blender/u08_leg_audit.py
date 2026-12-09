"""U08E · leg-stance audit of skinned bodies: is the wide stance in the bind pose (skeleton + mesh) or only in the source art?

For every FBX given: angle of each thigh bone from vertical (rest pose), hip width, ankle width and the ratio of ankle to hip
spacing; foot spacing in the mesh (lowest 4% of vertices, left/right clusters). Prints one JSON line per body.
usage: blender -b --factory-startup --python u08_leg_audit.py -- <out.json> <SK_a.fbx> [<SK_b.fbx> ...]
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
out, files = Path(argv[0]).resolve(), [Path(a).resolve() for a in argv[1:]]
rows = []
for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(f))
    arm = next((o for o in bpy.context.scene.objects if o.type == 'ARMATURE'), None)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    r = dict(file=f.name)
    if arm:
        bones = {b.name.lower(): b for b in arm.data.bones}

        def find(*keys):
            for n, b in bones.items():
                if all(k in n for k in keys):
                    return b
            return None
        M = arm.matrix_world
        for side, keys in (('L', ('thigh', 'l')), ('R', ('thigh', 'r'))):
            b = find(*keys) or find('upperleg', side.lower()) or find('upleg', side.lower())
            if b is None:
                continue
            h, t = M @ b.head_local, M @ b.tail_local
            d = (t - h).normalized()
            r[f'thigh_{side}_deg_from_vertical'] = round(math.degrees(math.acos(max(-1, min(1, -d.z)))), 1)
            r[f'hip_{side}'] = [round(h.x, 3), round(h.z, 3)]
            foot = find('foot', side.lower()) or find('ankle', side.lower())
            if foot:
                r[f'ankle_{side}'] = [round((M @ foot.head_local).x, 3), round((M @ foot.head_local).z, 3)]
        if 'hip_L' in r and 'hip_R' in r and 'ankle_L' in r and 'ankle_R' in r:
            hw = abs(r['hip_L'][0] - r['hip_R'][0]); aw = abs(r['ankle_L'][0] - r['ankle_R'][0])
            r['hip_width'] = round(hw, 3); r['ankle_width'] = round(aw, 3); r['ankle_to_hip'] = round(aw / max(hw, 1e-6), 2)
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    if pts:
        z0, z1 = min(p.z for p in pts), max(p.z for p in pts)
        low = [p for p in pts if p.z < z0 + 0.04 * (z1 - z0)]
        xs = sorted(p.x for p in low)
        left = [x for x in xs if x > 0]; right = [x for x in xs if x <= 0]
        r['height'] = round(z1 - z0, 3)
        if left and right:
            r['feet_centre_spacing'] = round(sum(left) / len(left) - sum(right) / len(right), 3)
            r['feet_spacing_over_height'] = round(r['feet_centre_spacing'] / (z1 - z0), 3)
    rows.append(r)
    print('LEG', json.dumps(r))
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(json.dumps(rows, indent=1), encoding='utf-8')

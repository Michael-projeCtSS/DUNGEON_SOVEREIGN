"""U03 FINAL · hand/thigh separation check on a generated mesh, before rigging (ComfyUI embedded python).
Vertices are welded by position (GLB seams) before the test.

python tools/local_ai/u03f_topo.py <mesh.npz> <out.json>     (mesh.npz from tools/blender/u03f_project.py --dump)

Hands that touch the thighs in the reference become one surface in the generated mesh; no weight method can then
separate them (ribbons when the arm rises). Test: take the faces whose vertices all lie below the crotch level and
label their connected components over shared vertices. Legs reach the floor; a hand is a separate component that
does not. Pass = two floor-reaching leg components and, if the hands reach below the crotch, one separate hand
component on each side. Also reports the smallest 3D gap between each hand and the nearest leg vertex.
Crotch level = highest height below which the mesh still splits into two floor-reaching leg components.
"""
import json
import sys

import numpy as np
from scipy import sparse
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree

d = np.load(sys.argv[1])
V, F = d['V'], d['F']
# GLB splits vertices along UV seams: weld by position first, otherwise every UV island is its own component
_pairs = cKDTree(V).query_pairs(1e-5 * np.ptp(V, 0).max(), output_type='ndarray')
_, _rep = connected_components(sparse.coo_matrix((np.ones(len(_pairs)), (_pairs[:, 0], _pairs[:, 1])), shape=(len(V), len(V))),
                               directed=False)
_keep, _inv = np.unique(_rep, return_index=True)[1], np.unique(_rep, return_inverse=True)[1]
V, F = V[_keep], _inv[F]
z0, z1 = V[:, 2].min(), V[:, 2].max()
H = z1 - z0
zn = (V[:, 2] - z0) / H
x = V[:, 0] - np.median(V[:, 0])

# crotch: the highest level below which the mesh still splits into two floor-reaching leg components (a loincloth
# hanging between the legs is not joined to them, so it does not fool this test the way a centre-column scan did)
def floor_parts(level):
    fb = F[np.all(zn[F] < level, axis=1)]
    r = np.concatenate([fb[:, 0], fb[:, 1], fb[:, 2]]); c = np.concatenate([fb[:, 1], fb[:, 2], fb[:, 0]])
    _, lb = connected_components(sparse.coo_matrix((np.ones(len(r)), (r, c)), shape=(len(V), len(V))), directed=False)
    u = np.zeros(len(V), bool); u[fb.ravel()] = True
    big = [k for k in np.unique(lb[u]) if ((lb == k) & u).sum() > 0.03 * len(V) and zn[(lb == k) & u].min() < 0.06]
    return len(big)
crotch = 0.30
for lv in np.arange(0.30, 0.70, 0.01):
    if floor_parts(lv) >= 2:
        crotch = float(lv)
    else:
        break
below = np.all(zn[F] < crotch, axis=1)
Fb = F[below]
n = len(V)
rows = np.concatenate([Fb[:, 0], Fb[:, 1], Fb[:, 2]])
cols = np.concatenate([Fb[:, 1], Fb[:, 2], Fb[:, 0]])
A = sparse.coo_matrix((np.ones(len(rows)), (rows, cols)), shape=(n, n))
ncomp, lab = connected_components(A, directed=False)
used = np.zeros(n, bool); used[Fb.ravel()] = True
comps = []
for c in np.unique(lab[used]):
    m = (lab == c) & used
    if m.sum() < 0.002 * n:
        continue
    comps.append(dict(id=int(c), verts=int(m.sum()), z_min=round(float(zn[m].min()), 3), z_max=round(float(zn[m].max()), 3),
                      x_mean=round(float(x[m].mean() / H), 3), reaches_floor=bool(zn[m].min() < 0.06)))
legs = [c for c in comps if c['reaches_floor']]
hands = [c for c in comps if not c['reaches_floor'] and abs(c['x_mean']) > 0.06 and c['z_max'] > crotch - 0.03]
gaps = {}
if legs:
    leg_pts = V[np.isin(lab, [c['id'] for c in legs]) & used]
    tree = cKDTree(leg_pts)
    for c in hands:
        hp = V[(lab == c['id']) & used]
        gaps[str(c['id'])] = round(float(tree.query(hp)[0].min()), 4)
sides = {np.sign(c['x_mean']) for c in hands}
# hands that end above the crotch are separate by construction; hanging hands must be their own components
lateral = [c for c in comps if not c['reaches_floor'] and abs(c['x_mean']) > 0.06]
legs_ok = len(legs) == 2
hands_ok = (len(sides) == 2) if lateral else True
res = dict(height=round(float(H), 4), crotch=round(crotch, 3), components=comps, legs=len(legs), hands=len(hands),
           hand_sides=sorted(int(s) for s in sides), min_hand_leg_gap=min(gaps.values()) if gaps else None, gaps=gaps,
           hands_separate=bool(legs_ok and hands_ok),
           note='legs = floor-reaching components below the crotch; hands = separate lateral components')
open(sys.argv[2], 'w').write(json.dumps(res, indent=1))
print('TOPO', 'PASS' if res['hands_separate'] else 'FAIL', f"legs={len(legs)} hands={len(hands)} sides={res['hand_sides']}",
      f"crotch={crotch:.2f}H gap={res['min_hand_leg_gap']}")

"""U03 FINAL · back-profile histogram of a mesh dump (find generator artefacts such as tail strands before cleaning).

python tools/local_ai/u03f_profile.py <mesh.npz> [--x 0.15] [--z0 0.3] [--z1 0.75]
Rows = height bands (fraction of H), columns = y from -0.2H (front) to +0.32H (back) in 0.01H steps;
'#' > 8 vertices, '+' some, '.' none. A detached run of marks behind the body is an artefact candidate.
"""
import sys
import numpy as np
from scipy import sparse
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree

a = sys.argv
d = np.load(a[1]); V = d['V']
xw = float(a[a.index('--x') + 1]) if '--x' in a else 0.15
z0 = float(a[a.index('--z0') + 1]) if '--z0' in a else 0.3
z1 = float(a[a.index('--z1') + 1]) if '--z1' in a else 0.75
f0 = V[:, 2].min(); H = np.ptp(V[:, 2]); zn = (V[:, 2] - f0) / H
x = (V[:, 0] - np.median(V[:, 0])) / H; y = V[:, 1] / H
for b in np.arange(z0, z1, 0.02):
    m = (zn >= b) & (zn < b + 0.02) & (np.abs(x) < xw)
    h, _ = np.histogram(y[m], bins=np.arange(-0.2, 0.33, 0.01))
    print('%.2f' % b, ''.join('#' if c > 8 else ('+' if c > 0 else '.') for c in h))
print('     y: -0.20 (front) ... +0.32 (back), step 0.01 H')

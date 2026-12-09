"""U09 · Death Sovereign cape rework, executed inside tools/blender/u09_ds_rig.py (exec with its globals) when the
rig script gets --cape <out_dir> --cape-tex <T_DeathSovereign_v0_BaseColor.png>.

The TRELLIS body has the cape fused into one shell with the back and the legs, so skin weights alone cannot let it
move like cloth. This module:
  1. FINDS the cape surface: rays cast inward toward the body axis on a (theta, z) grid around the back, against the
     torso/hip/leg faces only (arms, head excluded). A hit counts as cape when it hangs clear of the legs, lies behind
     the back plane or has the cape's warm colour; the hem per column is where the cape run ends.
  2. BUILDS a new, independent cape: a clean grid sheet over the smoothed hits (+1.5 cm), UV = grid, with its own
     base-colour texture sampled from the original texture at the ray hits (holes filled from neighbours), so the
     style and the painted folds of the original are kept. The source model file is never modified.
  3. CLOSES the body: vertices of the old cape shell are pulled inward onto the torso/leg capsules (no holes, no
     open back), re-weighted to those bones, and their UVs moved onto a dark armour texel (hidden under the cape).
  4. RIGS the cape: 7 chains x 5 bones (Cape_C<c>_<k>) under Spine2; weights interpolate between neighbouring chains
     and along the chain, the top rows blend into Spine2 so the cape is pinned under the pauldrons.
In Unity the chains are driven at runtime by DungeonSovereign.Characters.CapeSpring (verlet springs + body capsules).

V3 (--cape-v3 1, owner REJECT_ART of v2 "glued cape"): the v2 sheet was laid 1.6 cm over the body surface, so its rest shape
WAS the back-and-legs contour and the cloth could only follow the body. V3 builds a free-hanging drape instead: narrower
wrap (+-82 deg), radius never decreasing downward (the cloth falls from the widest point, it does not tuck between the
legs) with a gentle flare, hem 12 cm above the floor, 9 x 8 bones. The body closure also deletes the stretched web of the
old shell that was spanning between the legs (the dark block seen from the front).
"""
import colorsys
import math

import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

CAPE_OUT = Path(opt['cape']).resolve()
CAPE_OUT.mkdir(parents=True, exist_ok=True)
TEX = bpy.data.images.load(str(Path(opt['cape-tex']).resolve()))
TW, TH = TEX.size
TPX = np.array(TEX.pixels[:], dtype=np.float32).reshape(TH, TW, TEX.channels)[:, :, :3]

me = ds.data
V4 = opt.get('cape-v4') == '1'
V3 = opt.get('cape-v3') == '1' or V4
CV = 'v4' if V4 else 'v3' if V3 else 'v2'
NAMES = [g.name for g in ds.vertex_groups]
gidx = {n: i for i, n in enumerate(NAMES)}


def dom(v):
    return NAMES[max(v.groups, key=lambda g: g.weight).group] if v.groups else ''


# 0. RELEASE the hanging cloth remnant from the arms. The TRELLIS skin binds the cloth that falls from the arms down to
#    the shins (about 2,500 verts below the fists) to the arm bones, so a raised arm lifts it as a long flap. These verts
#    are blended to the hips / thighs / shins of their side like a skirt. The release factor depends on the distance from
#    the wrist and the height under the fist, and it is smoothed over the mesh (Laplacian), so there is no hard weight
#    boundary (the hard side-cape reassignment tore the geometry into streaks: failed_side_cape_rule.png).
ARMISH = [i for i, n in enumerate(NAMES) if any(k in n for k in ('Arm', 'Hand', 'Shoulder'))]
ARMSET = set(ARMISH)
HANDS = {'Left': J('LeftHand'), 'Right': J('RightHand')}
SEGS = {side: [('Hips', J('Hips'), J('Spine')), (side + 'UpLeg', J(side + 'UpLeg'), J(side + 'Leg')),
               (side + 'Leg', J(side + 'Leg'), J(side + 'Foot'))] for side in ('Left', 'Right')}


def _segd(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (p - (a + ab * t)).length


def _sstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


NV = len(me.vertices)
rel = np.zeros(NV, np.float32)
for v in me.vertices:
    aw = sum(g.weight for g in v.groups if g.group in ARMSET)
    if aw < 0.05:
        continue
    p = v.co
    dh = min((p - h).length for h in HANDS.values())
    under = min(h.z for h in HANDS.values()) - p.z
    rel[v.index] = _sstep(0.16, 0.34, dh) * _sstep(0.06, 0.26, under)
nbr = [[] for _ in range(NV)]
for e in me.edges:
    a, b = e.vertices
    nbr[a].append(b); nbr[b].append(a)
for _ in range(8):                                   # smooth the factor across the surface (no seams)
    nxt = rel.copy()
    acc = np.zeros(NV, np.float32); cnt = np.zeros(NV, np.float32)
    for i, ns in enumerate(nbr):
        if ns:
            acc[i] = rel[ns].sum(); cnt[i] = len(ns)
    has = cnt > 0
    nxt[has] = 0.5 * rel[has] + 0.5 * acc[has] / cnt[has]
    rel = nxt
released = 0
for v in me.vertices:
    f = float(rel[v.index])
    old = {g.group: g.weight for g in v.groups}
    aw = sum(w for gi_, w in old.items() if gi_ in ARMSET)
    if f < 0.02 or aw < 0.02:
        continue
    side = 'Left' if v.co.x > 0 else 'Right'
    ds_ = [(n, _segd(v.co, a, b)) for n, a, b in SEGS[side]]
    inv = [(n, 1.0 / max(d, 0.05) ** 2) for n, d in ds_]
    tot = sum(w for _, w in inv)
    move = aw * f                                    # weight taken from the arm chain
    new = {gi_: (w * (1 - f) if gi_ in ARMSET else w) for gi_, w in old.items()}
    for n, w in inv:
        if n in gidx:
            new[gidx[n]] = new.get(gidx[n], 0.0) + move * w / tot
    s_ = sum(new.values()) or 1.0
    for gi_, w in new.items():
        if w / s_ < 0.005:
            ds.vertex_groups[gi_].remove([v.index])
        else:
            ds.vertex_groups[gi_].add([v.index], w / s_, 'REPLACE')
    released += 1
print('CAPE released arm cloth verts', released)


BODY = {'Hips', 'Spine', 'Spine1', 'Spine2', 'LeftUpLeg', 'RightUpLeg', 'LeftLeg', 'RightLeg'}
ARMLIKE = ('Shoulder', 'Arm', 'Hand', 'Head', 'Neck')
vdom = [dom(v) for v in me.vertices]
keep_face = [p.index for p in me.polygons if not any(any(a in vdom[i] for a in ARMLIKE) for i in p.vertices)]
verts = [v.co.copy() for v in me.vertices]
polys = [list(me.polygons[i].vertices) for i in keep_face]
bvh = BVHTree.FromPolygons(verts, polys)
uvl = me.uv_layers.active.data

AXIS_Y = J('Spine1').y
Z_TOP = J('Neck').z - 0.16
Z_BOT = 0.12 if V3 else 0.04
TMAX = math.radians(82 if V3 else 104)
NT, NZ = 44, 56
legseg = [(J(s + a), J(s + b), r) for s in ('Left', 'Right') for a, b, r in (('UpLeg', 'Leg', 0.20), ('Leg', 'Foot', 0.17))]


def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (p - (a + ab * t)).length


def tex_at(face_local, p):
    """Base colour of the original at point p on kept face index face_local (barycentric over its first triangle fan)."""
    poly = me.polygons[keep_face[face_local]]
    li = list(poly.loop_indices)
    vs = [verts[i] for i in poly.vertices]
    best = None
    for k in range(1, len(vs) - 1):
        a, b, c = vs[0], vs[k], vs[k + 1]
        v0, v1, v2 = b - a, c - a, p - a
        d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
        den = d00 * d11 - d01 * d01
        if abs(den) < 1e-14:
            continue
        w1 = (d11 * d20 - d01 * d21) / den
        w2 = (d00 * d21 - d01 * d20) / den
        w0 = 1 - w1 - w2
        err = -min(w0, w1, w2)
        if best is None or err < best[0]:
            best = (err, w0, w1, w2, k)
    _, w0, w1, w2, k = best
    uv = uvl[li[0]].uv * w0 + uvl[li[k]].uv * w1 + uvl[li[k + 1]].uv * w2
    x = min(TW - 1, max(0, int(uv.x * TW)))
    y = min(TH - 1, max(0, int(uv.y * TH)))
    return TPX[y, x]


def warm(rgb):
    h, s, _ = colorsys.rgb_to_hsv(*[float(c) for c in rgb])
    return (h * 360 >= 280 or h * 360 < 40) and s > 0.12


def cast(theta, z):
    d = Vector((math.sin(theta), math.cos(theta), 0.0))
    o = Vector((0.0, AXIS_Y, z)) + d * 2.5
    hit = bvh.ray_cast(o, -d, 3.0)
    return hit  # (location, normal, index, distance)


back_y = J('Spine1').y + 0.30
grid = [[None] * NT for _ in range(NZ)]
capef = np.zeros((NZ, NT), bool)
for i in range(NZ):
    z = Z_TOP - (Z_TOP - Z_BOT) * i / (NZ - 1)
    for j in range(NT):
        th = -TMAX + 2 * TMAX * j / (NT - 1)
        loc, nrm, fi, dist = cast(th, z)
        if loc is None:
            continue
        clear = min(seg_dist(loc, a, b) - r for a, b, r in legseg)
        is_cape = loc.y > back_y or clear > 0.06 or warm(tex_at(fi, loc)) or z > J('Hips').z
        grid[i][j] = (loc, nrm, fi)
        capef[i, j] = is_cape
# hem per column: first run of 2 non-cape rows going down
hem = np.full(NT, NZ - 1)
for j in range(NT):
    for i in range(NZ - 2):
        if not capef[i, j] and not capef[i + 1, j]:
            hem[j] = max(i - 1, 4)
            break
hem = np.round(np.convolve(np.pad(hem.astype(float), 2, mode='edge'), np.ones(5) / 5, mode='valid')).astype(int)
# radius field (distance from the axis) smoothed; missing cells take the column above
R = np.zeros((NZ, NT))
for j in range(NT):
    last = 0.4
    for i in range(NZ):
        g = grid[i][j]
        if g is not None:
            last = math.hypot(g[0].x, g[0].y - AXIS_Y)
        R[i, j] = last


def blur(a, s):
    k = np.exp(-0.5 * (np.arange(-3, 4) / s) ** 2)
    k /= k.sum()
    a = np.apply_along_axis(lambda r: np.convolve(np.pad(r, 3, mode='edge'), k, mode='valid'), 1, a)
    return np.apply_along_axis(lambda c: np.convolve(np.pad(c, 3, mode='edge'), k, mode='valid'), 0, a)


if V3:
    # free drape: clearance over the body, radius non-decreasing downward (falls from the widest point), flare below the hips
    R = blur(R, 1.2) + 0.035
    hips_i = int((Z_TOP - J('Hips').z) / (Z_TOP - Z_BOT) * (NZ - 1))
    for i in range(1, NZ):
        R[i] = np.maximum(R[i], R[i - 1]) + (0.0028 if i > hips_i else 0.0)
    R = blur(R, 1.0)
else:
    R = blur(R, 0.9) + 0.016
    # a cape hangs: below the hips it must not get closer to the axis than the row above minus a little (no tucking under)
    for i in range(1, NZ):
        R[i] = np.maximum(R[i], R[i - 1] - 0.012)


def P(i, j):
    z = Z_TOP - (Z_TOP - Z_BOT) * i / (NZ - 1)
    th = -TMAX + 2 * TMAX * j / (NT - 1)
    return Vector((R[i, j] * math.sin(th), AXIS_Y + R[i, j] * math.cos(th), z))


# ---- cape texture: original colour sampled at the ray hit for each texel
TS = 1024
img = np.zeros((TS, TS, 3), np.float32)
have = np.zeros((TS, TS), bool)
for ty in range(TS):
    a = (1 - (ty + 0.5) / TS) * (NZ - 1)          # grid row
    z = Z_TOP - (Z_TOP - Z_BOT) * a / (NZ - 1)
    for tx in range(TS):
        b = (tx + 0.5) / TS * (NT - 1)
        th = -TMAX + 2 * TMAX * b / (NT - 1)
        loc, nrm, fi, dist = cast(th, z)
        if loc is None:
            continue
        img[ty, tx] = tex_at(fi, loc)
        have[ty, tx] = True
# fill holes by repeated neighbour averaging
for _ in range(40):
    if have.all():
        break
    acc = np.zeros_like(img)
    cnt = np.zeros((TS, TS))
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        acc += np.roll(np.roll(img * have[..., None], dy, 0), dx, 1)
        cnt += np.roll(np.roll(have, dy, 0), dx, 1)
    new = (~have) & (cnt > 0)
    img[new] = acc[new] / cnt[new][:, None]
    have |= new

# ---- cape mask in the (theta, z) texel domain: warm cloth hue, plus dark texels surrounded by cloth; cleaned up,
#      largest region through the centre of the back, holes filled. Becomes the alpha (tattered hem and side edges).
import colorsys as _cs
hsv = np.array([_cs.rgb_to_hsv(*px) for px in img.reshape(-1, 3)]).reshape(TS, TS, 3)
H_, S_, V_ = hsv[..., 0] * 360, hsv[..., 1], hsv[..., 2]
warmm = (((H_ >= 280) | (H_ < 40)) & (S_ > 0.10)) | ((H_ >= 250) & (S_ > 0.22) & (V_ < 0.35))


def box(a, r):
    out = np.zeros(a.shape, np.float32)
    for dy in range(-r, r + 1):
        out += np.roll(a.astype(np.float32), dy, 0)
    tmp = out.copy(); out[:] = 0
    for dx in range(-r, r + 1):
        out += np.roll(tmp, dx, 1)
    return out / (2 * r + 1) ** 2


m = warmm | ((V_ < 0.10) & (box(warmm, 6) > 0.3))
m = box(m, 4) > 0.5                       # close small gaps / remove speckle
m = box(m, 3) > 0.35
# largest component through the centre column (flood fill on a 4-neighbourhood)
seed = (TS // 2, TS // 2)
if not m[seed]:
    ys_, xs_ = np.where(m); k = np.argmin((ys_ - seed[0]) ** 2 + (xs_ - seed[1]) ** 2); seed = (ys_[k], xs_[k])
reach = np.zeros_like(m); reach[seed] = True
while True:
    grow = reach.copy()
    grow[1:] |= reach[:-1]; grow[:-1] |= reach[1:]; grow[:, 1:] |= reach[:, :-1]; grow[:, :-1] |= reach[:, 1:]
    grow &= m
    if (grow == reach).all():
        break
    reach = grow
m = reach
# fill holes: background = what the border reaches through non-mask
bg = np.zeros_like(m); bg[0, :] = bg[-1, :] = bg[:, 0] = bg[:, -1] = True; bg &= ~m
while True:
    grow = bg.copy()
    grow[1:] |= bg[:-1]; grow[:-1] |= bg[1:]; grow[:, 1:] |= bg[:, :-1]; grow[:, :-1] |= bg[:, 1:]
    grow &= ~m
    if (grow == bg).all():
        break
    bg = grow
m = ~bg
CLOTH = m.copy()                          # texels whose original colour is the cape cloth
# solid cloth shape (no rips in the middle): the outline is a flared cape in (theta, z) - half width from ~55 deg under
# the pauldrons to ~100 deg at the hem (the colour of the upper back is ambiguous dark armour/cloth, so the side edges
# are geometric); only the hem line comes from the cloth colour (lowest cloth texel per column, smoothed), which keeps
# the tattered outline of the original.
yy, xx = np.mgrid[0:TS, 0:TS]
tz = 1 - yy / (TS - 1)                                   # 0 at the top row of the sheet, 1 at the bottom
half = np.radians(55) + (np.radians(100) - np.radians(55)) * tz ** 0.8
theta_px = -TMAX + 2 * TMAX * xx / (TS - 1)
hem_t = np.zeros(TS, int)
for tx in range(TS):
    col = np.where(m[:, tx])[0]
    hem_t[tx] = col.min() if len(col) else 0
hem_t = np.convolve(np.pad(hem_t.astype(float), 4, mode='edge'), np.ones(9) / 9, mode='valid').astype(int)
hem_t = np.minimum(hem_t, int(TS * (0.10 if V3 else 0.35)))               # the hem never rises above 65 % of the height
solid = (np.abs(theta_px) <= half) & (yy >= hem_t[xx])
m = solid
alpha = np.clip(box(m, 2), 0, 1)
CAPE_MASK = m
# every texel that is not cloth in the original (armour hit at the sides, outside the outline) takes the nearest cloth
# colour: no armour texture stretched onto the cape edge
# armour texels (saturated steel blue, bright silver) inside the outline are repainted; dark cloth folds stay original
armour = (((H_ >= 185) & (H_ < 255) & (S_ > 0.22) & (V_ > 0.16)) | ((V_ > 0.30) & (S_ < 0.36) & ((H_ >= 170) & (H_ < 260))))
armour = box(armour, 2) > 0.3
keep = m & ~armour
# broad cloth colour: normalised blur of the cloth texels at growing radii (fills any distance without streaks)
wsum = np.zeros((TS, TS)); csum = np.zeros_like(img)
for rad_ in (8, 24, 64, 160):
    wk = box(keep, rad_) + 1e-6
    ck = np.stack([box(img[..., c] * keep, rad_) for c in range(3)], -1)
    take = (wsum < 0.5) & (wk > 0.02)
    csum[take] = ck[take] / wk[take][:, None]
    wsum[take] = 1.0
csum[wsum < 0.5] = np.median(img[keep], axis=0)
# fabric grain: low-amplitude noise stretched along the fall of the cloth (vertical), so fills do not read as flat paint
rng = np.random.default_rng(7)
grain = rng.normal(0, 1, (TS, TS)).astype(np.float32)
for _ in range(12):
    grain = (np.roll(grain, 1, 0) + grain + np.roll(grain, -1, 0)) / 3
grain = box(grain, 1)
grain = 1 + 0.07 * grain / (grain.std() + 1e-6)
fill = m & ~keep
img[fill] = np.clip(csum[fill] * grain[fill][:, None], 0, 1)
# soften the seam between original and filled cloth
edge = (box(keep, 3) > 0.05) & (box(keep, 3) < 0.95)
blurred = np.stack([box(img[..., c], 2) for c in range(3)], -1)
img[edge] = blurred[edge]

def in_mask(i, j, grow=0.0):
    """grid cell (row i, column j) -> mask texel; grow > 0 tests a dilated mask (in texels)"""
    ty = int((1 - i / (NZ - 1)) * (TS - 1)); tx = int(j / (NT - 1) * (TS - 1))
    if grow:
        r = int(grow)
        return CAPE_MASK[max(0, ty - r):ty + r + 1, max(0, tx - r):tx + r + 1].any()
    return CAPE_MASK[ty, tx]

# ---- cape mesh
bm = bmesh.new()
uvly = bm.loops.layers.uv.new('UVMap')
vg = {}
for i in range(NZ):
    for j in range(NT):
        if in_mask(i, j, grow=TS / NT * 1.5):
            vg[i, j] = bm.verts.new(P(i, j))
for i in range(NZ - 1):
    for j in range(NT - 1):
        q = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
        if all(k in vg for k in q):
            f = bm.faces.new([vg[k] for k in q])
            for l, (a, b) in zip(f.loops, q):
                l[uvly].uv = (b / (NT - 1), 1 - a / (NZ - 1))
if V3:
    # drop small disconnected islands of the sheet (stray quads kept by the dilated mask: scraps on the floor)
    seen, islands = set(), []
    for f0 in bm.faces:
        if f0 in seen:
            continue
        stack, comp = [f0], []
        seen.add(f0)
        while stack:
            f = stack.pop(); comp.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g); stack.append(g)
        islands.append(comp)
    big = max(len(c) for c in islands)
    small = [f for c in islands if len(c) < 0.05 * big for f in c]
    bmesh.ops.delete(bm, geom=small, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    vg = {k: v for k, v in vg.items() if v.is_valid}
    print('CAPE V3 islands', len(islands), 'small faces removed', len(small))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
# outward normals (away from the axis)
c0 = Vector((0, AXIS_Y, 1.2))
flip = sum(1 for f in bm.faces if f.normal.dot(f.calc_center_median() - Vector((0, AXIS_Y, f.calc_center_median().z))) < 0)
if flip > len(bm.faces) / 2:
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
cape_me = bpy.data.meshes.new('DS_Cape')
bm.to_mesh(cape_me)
bm.free()
cape = bpy.data.objects.new('DS_Cape', cape_me)
sc.collection.objects.link(cape)
for p in cape_me.polygons:
    p.use_smooth = True

out_img = bpy.data.images.new(f'T_DS_Cape_{CV}_BaseColor', TS, TS, alpha=True)
rgba = np.concatenate([img, alpha[..., None].astype(np.float32)], axis=2)
out_img.pixels = rgba.ravel()
out_img.filepath_raw = str(CAPE_OUT / f'T_DS_Cape_{CV}_BaseColor.png')
out_img.file_format = 'PNG'
out_img.save()

# ---- body: pull the old cape shell onto the torso/leg capsules, re-weight, dark UV
BODYSEG = [('Hips', J('Hips'), J('Spine'), 0.30), ('Spine', J('Spine'), J('Spine1'), 0.30), ('Spine1', J('Spine1'), J('Spine2'), 0.31),
           ('LeftUpLeg', J('LeftUpLeg'), J('LeftLeg'), 0.19), ('RightUpLeg', J('RightUpLeg'), J('RightLeg'), 0.19),
           ('LeftLeg', J('LeftLeg'), J('LeftFoot'), 0.15), ('RightLeg', J('RightLeg'), J('RightFoot'), 0.15)]


def nearest_body(p):
    best = None
    for n, a, b, r in BODYSEG:
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
        c = a + ab * t
        d = (p - c).length - r
        if best is None or d < best[0]:
            best = (d, n, c, r)
    return best


# darkest large region of the original texture: the mean UV of the 2 % darkest texels near the armour hue
lum = TPX.mean(axis=2)
ys, xs = np.where(lum < np.percentile(lum, 2))
dark_uv = Vector(((xs.mean() + 0.5) / TW, (ys.mean() + 0.5) / TH))

moved = set()
moved_to, orig_co = {}, {}
th_lim = TMAX
for v in me.vertices:
    p = v.co
    if not ((0.0 if V3 else Z_BOT + 0.02) < p.z < Z_TOP - 0.04) or any(a in vdom[v.index] for a in ARMLIKE):
        continue
    th = math.atan2(p.x, p.y - AXIS_Y)
    if abs(th) > th_lim:
        continue
    gi_ = (Z_TOP - p.z) / (Z_TOP - Z_BOT) * (NZ - 1); gj_ = (th + TMAX) / (2 * TMAX) * (NT - 1)
    if not in_mask(min(NZ - 1, max(0, gi_)), min(NT - 1, max(0, gj_)), grow=24):
        continue
    d, n, c, r = nearest_body(p)
    out = p - c
    if d < 0.03 or out.length < 1e-6 or out.normalized().y < -0.10:
        continue
    orig_co[v.index] = p.copy()
    v.co = c + out.normalized() * (r + 0.005)
    moved_to[v.index] = n
    for g in list(v.groups):
        ds.vertex_groups[g.group].remove([v.index])
    ds.vertex_groups[n].add([v.index], 1.0, 'REPLACE')
    moved.add(v.index)
for p in me.polygons:
    if any(i in moved for i in p.vertices):
        for li in p.loop_indices:
            uvl[li].uv = dark_uv
print('CAPE body verts pulled in', len(moved), 'dark uv', tuple(round(x, 3) for x in dark_uv))
if V3:
    # the old shell between the legs, once pulled onto both leg capsules, becomes a stretched web (dark block from the
    # front): delete faces that join the two legs or were stretched > 2.5x; vertices stay (indices unchanged)
    def side(n):
        return 'L' if n.startswith('Left') else 'R' if n.startswith('Right') else None
    bm_ = bmesh.new(); bm_.from_mesh(me); bm_.verts.ensure_lookup_table()
    kill = []
    for f in bm_.faces:
        ids = [v.index for v in f.verts]
        if not any(i in moved for i in ids):
            continue
        sides = {side(moved_to[i]) for i in ids if i in moved_to} - {None}
        before = max((orig_co.get(a.index, a.co) - orig_co.get(b.index, b.co)).length for a, b in
                     [(f.verts[k], f.verts[(k + 1) % len(f.verts)]) for k in range(len(f.verts))])
        after = max(e.calc_length() for e in f.edges)
        mixed = any(v.index not in moved for v in f.verts)
        if len(sides) > 1 or after > (1.6 if mixed else 2.5) * max(before, 1e-4):
            kill.append(f)
    bmesh.ops.delete(bm_, geom=kill, context='FACES_ONLY')
    bm_.to_mesh(me); bm_.free(); me.update()
    uvl = me.uv_layers.active.data
    print('CAPE V3 web faces deleted', len(kill))

    # U09 continuation: remnants near the floor that hang on the HIPS (a gilded ornament behind the right heel and
    # loose shards of the old shell). Skinned to the pelvis, they float and slide with the hips while the feet are
    # planted. Removed: (a) islands entirely below 0.6 m, smaller than 5 % of the main shell and mostly on the Hips, (b) faces whose
    # vertices are all below 0.45 m, behind the heels (+Y, the model faces -Y) and dominated by Hips.
    bm_ = bmesh.new(); bm_.from_mesh(me); bm_.verts.ensure_lookup_table(); bm_.faces.ensure_lookup_table()
    seen, isl = set(), []
    for f0 in bm_.faces:
        if f0.index in seen:
            continue
        comp, stack = [], [f0]; seen.add(f0.index)
        while stack:
            f = stack.pop(); comp.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in seen:
                        seen.add(g.index); stack.append(g)
        isl.append(comp)
    big = max(len(c) for c in isl)
    # the feet and claws are islands too (failed attempt: size + height alone deleted the feet): only islands whose
    # vertices are mostly skinned to the Hips qualify
    def on_hips(c):
        vs = {v.index for f in c for v in f.verts}
        return sum(1 for i in vs if vdom[i] == 'Hips') > 0.6 * len(vs)
    rem = [c for c in isl if len(c) < 0.05 * big and max(v.co.z for f in c for v in f.verts) < 0.6 and on_hips(c)]
    kill = [f for c in rem for f in c]
    n_isl = len(rem)
    ks = set(kill)
    heel = [f for f in bm_.faces if f not in ks and all(v.co.z < 0.45 and v.co.y > 0.34 and vdom[v.index] == 'Hips' for v in f.verts)]
    bmesh.ops.delete(bm_, geom=kill + heel, context='FACES_ONLY')
    bm_.to_mesh(me); bm_.free(); me.update()
    uvl = me.uv_layers.active.data
    print('CAPE V3 floor remnants deleted: islands', n_isl, 'faces', len(kill), '+ heel faces on Hips', len(heel), 'of', len(isl), 'islands')

if V4:
    # U09 V4 (owner: DS-CAPE-V3-B REJECT_ART; test A without any cape still showed cloth glued to the limbs): the BODY
    # keeps fabric of the image-to-3D original that the new cape never replaced. Audit every face, then delete:
    #   arm_cloth   - the cloth that hung from the arms past the fists (released to hips/thighs/shins in step 0: it
    #                 follows the legs, so it reads as fabric glued to the legs; while an arm rises it stretches);
    #   warm_cloth  - faces with the cape's warm fabric colour anywhere below the neck (side flaps, scraps);
    #   floor_shell - pulled-in old shell that collapsed onto the ankle ends of the leg capsules (curved planks on
    #                 the floor);
    # never touching faces that have any vertex on the feet, toes, hands, fingers, head or neck.
    import json as _json
    PROTECT = ('Foot', 'Toe', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky', 'Head', 'Neck')
    #   hanging     - a sheet below the fists, farther than 0.40 m from the leg and pelvis axes (armour hugs the legs)
    HAND_Z = min(h.z for h in HANDS.values())
    HANG_AX = [(J('Hips'), J('Spine'))] + [(J(sd + a), J(sd + b)) for sd in ('Left', 'Right') for a, b in (('UpLeg', 'Leg'), ('Leg', 'Foot'))]

    def _hang(p_):
        best_ = None
        for a_, b_ in HANG_AX:
            ab_ = b_ - a_; t_ = max(0.0, min(1.0, (p_ - a_).dot(ab_) / ab_.length_squared)); c_ = a_ + ab_ * t_
            if best_ is None or (p_ - c_).length < best_[0]:
                best_ = ((p_ - c_).length, c_)
        d_, c_ = best_
        return d_ > 0.40 and (p_ - c_).normalized().y > -0.35          # never in front of a leg (knee plates)
    LEG_AX = [(sd, J(sd + a), J(sd + b)) for sd in ('Left', 'Right') for a, b in (('UpLeg', 'Leg'), ('Leg', 'Foot'))]

    def _side_flap(p_):
        #   side_flap - tattered panel hanging on the outer side of a leg (>0.30 m from its axis, pointing outward)
        best_ = None
        for sd_, a_, b_ in LEG_AX:
            ab_ = b_ - a_; t_ = max(0.0, min(1.0, (p_ - a_).dot(ab_) / ab_.length_squared)); o_ = p_ - (a_ + ab_ * t_)
            if best_ is None or o_.length < best_[0]:
                best_ = (o_.length, o_, sd_)
        d_, o_, sd_ = best_
        out_x = o_.x if sd_ == 'Left' else -o_.x                         # DS left side is +X
        return d_ > 0.30 and out_x > 0.55 * d_
    #   pulled_shell - the old cape shell that V2/V3 pulled onto the torso/leg capsules with a dark UV: it read as dark
    #                  fabric glued to the back of the legs (test A); removed and rebuilt below as armour
    bm_ = bmesh.new(); bm_.from_mesh(me); bm_.verts.ensure_lookup_table(); bm_.faces.ensure_lookup_table()
    uvb = bm_.loops.layers.uv.active
    cls_count = {}; kill = []; audit = []
    dup = {}
    for f in bm_.faces:
        ids = [v.index for v in f.verts]
        c = f.calc_center_median()
        key = (round(c.x, 3), round(c.y, 3), round(c.z, 3))
        dup[key] = dup.get(key, 0) + 1
        if any(any(k in vdom[i] for k in PROTECT) for i in ids):
            cl = 'protected'
        elif min(float(rel[i]) for i in ids) > 0.15:
            cl = 'arm_cloth'
        elif all(i in moved for i in ids) and max(orig_co[i].z for i in ids) < 0.40:
            cl = 'floor_shell'
        elif sum(i in moved for i in ids) * 2 >= len(ids):
            cl = 'pulled_shell'
        elif all(0.05 < me.vertices[i].co.z < HAND_Z - 0.05 and _hang(me.vertices[i].co) for i in ids):
            cl = 'hanging'
        elif all(0.02 < me.vertices[i].co.z < J('Hips').z - 0.10 and _side_flap(me.vertices[i].co) for i in ids):
            cl = 'side_flap'
        else:
            col = np.zeros(3, np.float32)
            for l in f.loops:
                uv = l[uvb].uv
                col += TPX[min(TH - 1, max(0, int(uv.y * TH))), min(TW - 1, max(0, int(uv.x * TW)))]
            col /= len(f.loops)
            cl = 'warm_cloth' if (c.z < Z_TOP and not any(i in moved for i in ids) and warm(col)) else 'keep'
        cls_count[cl] = cls_count.get(cl, 0) + 1
        if cl in ('arm_cloth', 'warm_cloth', 'floor_shell', 'hanging', 'pulled_shell', 'side_flap'):
            kill.append(f)
        if f.index % 2 == 0:
            audit.append([round(c.x, 3), round(c.y, 3), round(c.z, 3), cl, vdom[ids[0]]])
    n_dup = sum(n - 1 for n in dup.values() if n > 1)
    # bones that drive the deleted fabric (why it looked glued)
    drive = {}
    for f in kill:
        for v in f.verts:
            drive[vdom[v.index]] = drive.get(vdom[v.index], 0) + 1
    bmesh.ops.delete(bm_, geom=kill, context='FACES_ONLY')
    bm_.to_mesh(me); bm_.free(); me.update()
    uvl = me.uv_layers.active.data
    (CAPE_OUT / 'body_audit_v4.json').write_text(_json.dumps({
        'classes': cls_count, 'deleted_faces': len(kill), 'duplicate_face_centres': n_dup,
        'deleted_fabric_dominant_bones': dict(sorted(drive.items(), key=lambda kv: -kv[1])[:20]),
        'faces_sampled': audit}), encoding='utf-8')
    print('CAPE V4 body audit', cls_count, 'deleted', len(kill), 'duplicate centres', n_dup)

    # ---- local reconstruction: the back of each leg segment and of the pelvis/waist is the mirror of the front armour of
    #      the same segment (same UV, same weights), its radius clamped to the median front radius (no knee plate behind)
    bm_ = bmesh.new(); bm_.from_mesh(me); bm_.verts.ensure_lookup_table(); bm_.faces.ensure_lookup_table()
    uvb = bm_.loops.layers.uv.active; dfl = bm_.verts.layers.deform.verify()
    kept_polys = [[v.index for v in f.verts] for f in bm_.faces]
    bvh_keep = BVHTree.FromPolygons([v.co for v in bm_.verts], kept_polys)
    REC = [(sd + 'UpLeg', J(sd + 'UpLeg'), J(sd + 'Leg'), {sd + 'UpLeg'}) for sd in ('Left', 'Right')] + \
          [(sd + 'Leg', J(sd + 'Leg'), J(sd + 'Foot'), {sd + 'Leg'}) for sd in ('Left', 'Right')] + \
          [('Hips', J('Hips') - Vector((0, 0, 0.05)), J('Spine1'), {'Hips', 'Spine', 'Spine1'})]
    # plain steel patch of the original texture: armour hue, low local variation (for the reconstructed back plates)
    _hsv = np.array([colorsys.rgb_to_hsv(*px) for px in TPX[::4, ::4].reshape(-1, 3)]).reshape(TH // 4 + (TH % 4 > 0), TW // 4 + (TW % 4 > 0), 3)
    _st = ((_hsv[..., 0] * 360 > 195) & (_hsv[..., 0] * 360 < 235) & (_hsv[..., 1] > 0.25) & (_hsv[..., 1] < 0.65) & (_hsv[..., 2] > 0.16) & (_hsv[..., 2] < 0.34)).astype(np.float32)
    _sc = box(_st, 6)
    _yy, _xx = np.unravel_index(np.argmax(_sc), _sc.shape)
    STEEL_UV = ((_xx * 4 + 2) / TW, (_yy * 4 + 2) / TH)
    print('CAPE V4 steel uv', STEEL_UV, 'coverage', float(_sc.max()))
    X_ = Vector((1, 0, 0)); added = 0; rec_log = {}; new_verts = []
    for name_, a_, b_, bones_ in REC:
        ax_ = (b_ - a_).normalized(); n_ = ax_.cross(X_).normalized()
        if n_.y < 0: n_ = -n_                                            # +Y = behind
        def off(p_):
            t_ = max(0.0, min(1.0, (p_ - a_).dot(b_ - a_) / (b_ - a_).length_squared)); c_ = a_ + (b_ - a_) * t_
            return c_, p_ - c_
        zlo = J('Hips').z - 0.05 if name_ == 'Hips' else -1
        src = [f for f in bm_.faces if all(vdom[v.index] in bones_ for v in f.verts)
               and all(off(v.co)[1].dot(n_) < -0.01 for v in f.verts) and all(v.co.z > zlo for v in f.verts)]
        if not src:
            continue
        rads = sorted((off(v.co)[1] - ax_ * off(v.co)[1].dot(ax_)).length for f in src for v in f.verts)
        rmax = rads[len(rads) // 2] * 1.12
        vmap = {}; n0 = 0
        for f in src:
            cs_ = []
            for v in f.verts:
                if v.index not in vmap:
                    c_, o_ = off(v.co)
                    o2 = o_ - 2 * o_.dot(n_) * n_
                    rad_ = o2 - ax_ * o2.dot(ax_)
                    if rad_.length > rmax:
                        o2 = ax_ * o2.dot(ax_) + rad_.normalized() * rmax
                    vmap[v.index] = c_ + o2
                cs_.append(vmap[v.index])
            ctr_ = sum(cs_, Vector()) / len(cs_)
            loc_, _, _, dd_ = bvh_keep.find_nearest(ctr_)
            if loc_ is not None and dd_ < 0.03:
                continue                                                  # real geometry already there
            nv = []
            for v in reversed(f.verts):
                nvv = bm_.verts.new(vmap[v.index] if isinstance(vmap[v.index], Vector) else vmap[v.index])
                for gk, gw in v[dfl].items():
                    nvv[dfl][gk] = gw
                nv.append((nvv, v)); new_verts.append(nvv)
            try:
                nf = bm_.faces.new([x for x, _ in nv])
            except ValueError:
                continue
            for l, (_, v0) in zip(nf.loops, nv):
                l0 = next(L for L in f.loops if L.vert == v0); l[uvb].uv = l0[uvb].uv
            for _, v0 in nv:
                vdom.append(vdom[v0.index])
            n0 += 1
        # continuous back plate under the mirrored detail (fills the gaps): half cylinder behind the axis, radius from the
        # front armour of the segment (ray at the mirrored angle), plain steel UV patch, weights only on this segment
        bvh_src = BVHTree.FromPolygons([v.co.copy() for v in bm_.verts], [[v.index for v in f.verts] for f in src])
        e1 = (X_ - ax_ * X_.dot(ax_)).normalized(); e2 = n_
        NCp, NRp = 17, 14
        par = {'LeftUpLeg': 'Hips', 'RightUpLeg': 'Hips', 'LeftLeg': 'LeftUpLeg', 'RightLeg': 'RightUpLeg', 'Hips': 'Hips'}[name_]
        chi = {'LeftUpLeg': 'LeftLeg', 'RightUpLeg': 'RightLeg', 'LeftLeg': 'LeftFoot', 'RightLeg': 'RightFoot', 'Hips': 'Spine1'}[name_]
        own = {'Hips': 'Spine'}.get(name_, name_)
        L_ = (b_ - a_).length; rad_g = np.zeros((NRp, NCp))
        for r_ in range(NRp):
            for c_ in range(NCp):
                t_ = 0.02 + 0.96 * r_ / (NRp - 1); ph = math.pi * c_ / (NCp - 1)
                dfront = e1 * math.cos(ph) - e2 * math.sin(ph)           # mirrored (front) direction
                cpt = a_ + (b_ - a_) * t_
                hit = bvh_src.ray_cast(cpt + dfront * 1.2, -dfront, 1.2)
                rad_g[r_, c_] = (hit[0] - cpt).length if hit[0] is not None else np.nan
        med = np.nanmedian(rad_g) if np.isfinite(rad_g).any() else rmax
        rad_g = np.where(np.isfinite(rad_g), np.minimum(rad_g, rmax), med)
        rad_g = blur(rad_g, 1.2) - 0.012
        pv = {}
        for r_ in range(NRp):
            for c_ in range(NCp):
                t_ = 0.02 + 0.96 * r_ / (NRp - 1); ph = math.pi * c_ / (NCp - 1)
                dback = e1 * math.cos(ph) + e2 * math.sin(ph)
                vv = bm_.verts.new(a_ + (b_ - a_) * t_ + dback * float(rad_g[r_, c_]))
                wpar = max(0.0, 1 - t_ / 0.18); wchi = max(0.0, (t_ - 0.82) / 0.18)
                ws = {own: 1 - wpar - wchi}
                if wpar: ws[par] = ws.get(par, 0) + wpar
                if wchi: ws[chi] = ws.get(chi, 0) + wchi
                if name_ == 'Hips':
                    ws = {'Hips': max(0.0, 1 - t_ * 1.6), 'Spine': min(t_ * 1.6, 2 - t_ * 1.6) if t_ < 1.25 else 0.0, 'Spine1': max(0.0, t_ * 1.6 - 1)}
                tot = sum(w for w in ws.values() if w > 0)
                for gn, w in ws.items():
                    if w > 0 and gn in gidx:
                        vv[dfl][gidx[gn]] = w / tot
                pv[r_, c_] = vv; vdom.append(max(ws, key=ws.get))
        for r_ in range(NRp - 1):
            for c_ in range(NCp - 1):
                q = [pv[r_, c_], pv[r_ + 1, c_], pv[r_ + 1, c_ + 1], pv[r_, c_ + 1]]
                ctr_ = sum((v.co for v in q), Vector()) / 4
                nf = bm_.faces.new(q)
                if nf.normal.dot(ctr_ - (a_ + ax_ * (ctr_ - a_).dot(ax_))) < 0:
                    nf.normal_flip()
                for l, (rr, cc) in zip(nf.loops, [(r_, c_), (r_ + 1, c_), (r_ + 1, c_ + 1), (r_, c_ + 1)]):
                    l[uvb].uv = (STEEL_UV[0] + (cc / (NCp - 1) - 0.5) * 0.03, STEEL_UV[1] + (rr / (NRp - 1) - 0.5) * 0.03)
                n0 += 1
        rec_log[name_] = n0; added += n0
    bmesh.ops.remove_doubles(bm_, verts=[v for v in new_verts if v.is_valid], dist=0.0005)
    # small loose islands without protected vertices (scraps left between deleted regions)
    FEETJ0 = [J(n) for n in ('LeftFoot', 'RightFoot', 'LeftToeBase', 'RightToeBase') if n in NAMES]
    bm_.faces.ensure_lookup_table(); seen = set(); scraps = []
    for f0 in bm_.faces:
        if f0 in seen: continue
        st = [f0]; comp = []; seen.add(f0)
        while st:
            f = st.pop(); comp.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen: seen.add(g); st.append(g)
        low = all(v.co.z < HAND_Z for f in comp for v in f.verts)
        if max(v.co.z for f in comp for v in f.verts) < 0.6 and \
                max(min((v.co - fj).length for fj in FEETJ0) for f in comp for v in f.verts) > 0.45:
            scraps += comp                                                 # spike / plank sticking out of a boot
            continue
        if low and len(comp) < 60:
            scraps += comp
            continue
        cc_ = sum((f.calc_center_median() for f in comp), Vector()) / len(comp)
        dl, ol = min(((_segd(cc_, a_, b_), cc_ - (a_ + (b_ - a_) * max(0.0, min(1.0, (cc_ - a_).dot(b_ - a_) / (b_ - a_).length_squared))))
                      for _, a_, b_ in LEG_AX), key=lambda x: x[0])
        if cc_.z < HAND_Z and dl > 0.32:
            front = ol.normalized().y < -0.7 and abs(ol.x) < 0.25                               # knee plates stick out in front: keep
            if False: print('CAPE V4 far island', len(comp), 'low', low, 'centre', tuple(round(x, 2) for x in cc_), 'dist', round(dl, 2), 'front', front)
            if low and not front and len(comp) < 3000:                     # loose sliver away from the legs (floor planks)
                scraps += comp
    bm_.verts.index_update()
    FEETJ = [J(n) for n in ('LeftFoot', 'RightFoot', 'LeftToeBase', 'RightToeBase') if n in NAMES]
    NONFOOT = tuple(k for k in PROTECT if k not in ('Foot', 'Toe'))
    def _keep_island(fs):
        if any(v.index < len(vdom) and any(k in vdom[v.index] for k in NONFOOT) for f in fs for v in f.verts):
            return True
        c_ = sum((f.calc_center_median() for f in fs), Vector()) / len(fs)
        far_ = max(min((v.co - fj).length for fj in FEETJ) for f in fs for v in f.verts)
        return min((c_ - fj).length for fj in FEETJ) < 0.30 and far_ < 0.45   # a real foot part, not a plank weighted to the foot
    # scraps were appended island by island: regroup by connectivity to judge each island once
    left_ = set(scraps); kept_back = []
    while left_:
        f0 = left_.pop(); st = [f0]; comp = [f0]
        while st:
            f = st.pop()
            for e in f.edges:
                for g in e.link_faces:
                    if g in left_: left_.discard(g); st.append(g); comp.append(g)
        if _keep_island(comp): kept_back += comp
    kb = set(kept_back)
    scraps = [f for f in scraps if f not in kb]
    bmesh.ops.delete(bm_, geom=scraps, context='FACES_ONLY')
    bm_.to_mesh(me); bm_.free(); me.update()
    vdom = [dom(v) for v in me.vertices]
    print('CAPE V4 reconstruction faces', added, rec_log, 'scrap faces removed', len(scraps))

    # ---- cape V4: new sheet. Shape: clearance over the CLEANED body (torso and legs, no arms), a free drape that never
    #      narrows going down and flares below the hips. Texture: procedural fabric (nothing sampled from the original).
    ARML = ('Shoulder', 'Arm', 'Hand', 'Head', 'Neck', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky')
    bpolys = [list(p.vertices) for p in me.polygons if not any(any(k in vdom[i] for k in ARML) for i in p.vertices)]
    bvh4 = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], bpolys)
    Z_TOP = J('Neck').z - 0.05                                            # V4: the cape starts at the collar, under the pauldrons
    R4 = np.zeros((NZ, NT))
    for j in range(NT):
        last = 0.45
        for i in range(NZ):
            z = Z_TOP - (Z_TOP - Z_BOT) * i / (NZ - 1); th = -TMAX + 2 * TMAX * j / (NT - 1)
            d = Vector((math.sin(th), math.cos(th), 0.0)); o = Vector((0.0, AXIS_Y, z)) + d * 2.5
            hit = bvh4.ray_cast(o, -d, 3.0)
            if hit[0] is not None:
                last = math.hypot(hit[0].x, hit[0].y - AXIS_Y)
            R4[i, j] = last
    R4 = np.maximum(blur(R4, 1.6), R4) + 0.07                            # never closer than 7 cm to any armour bump
    hips_i = int((Z_TOP - J('Hips').z) / (Z_TOP - Z_BOT) * (NZ - 1))
    for i in range(1, NZ):
        R4[i] = np.maximum(R4[i], R4[i - 1]) + (0.0035 if i > hips_i else 0.0)
    R4 = blur(R4, 1.2)
    R = R4
    rng4 = np.random.default_rng(41)

    def noise1(n, octaves):
        out_ = np.zeros(n)
        for k, amp in octaves:
            pts_ = rng4.random(k + 3)
            out_ += amp * np.interp(np.linspace(0, k, n), np.arange(k + 3), pts_)
        return out_
    yy, xx = np.mgrid[0:TS, 0:TS]
    tz = 1 - yy / (TS - 1)
    zpx = Z_TOP - (Z_TOP - Z_BOT) * tz
    theta_px = -TMAX + 2 * TMAX * xx / (TS - 1)
    half = np.radians(56) + (np.radians(82) - np.radians(56)) * tz ** 0.75 + np.radians(2.5) * (noise1(TS, [(9, 1.0)])[yy] - 0.5) * tz
    tat = noise1(TS, [(7, 0.55), (23, 0.30), (61, 0.15)])
    tat = np.clip((tat - tat.min()) / (np.ptp(tat) + 1e-6), 0, 1) ** 1.6
    notch = np.zeros(TS)
    for c_ in rng4.choice(TS, 9, replace=False):
        w_ = rng4.integers(6, 18); notch[max(0, c_ - w_):c_ + w_] += np.hanning(len(notch[max(0, c_ - w_):c_ + w_])) * rng4.uniform(0.12, 0.30)
    hem_z = Z_BOT + 0.02 + 0.16 * tat + notch
    mask4 = (np.abs(theta_px) <= half) & (zpx >= hem_z[xx])
    # fabric: deep crimson-black wool, vertical fold tone, fine weave, worn and dusty toward the hem, dim steel trim
    base = np.array([0.070, 0.026, 0.036], np.float32)
    folds = np.sin(theta_px * 11 + 2.2 * noise1(TS, [(5, 1.0)])[xx]) * 0.5 + 0.5
    weave = rng4.normal(0, 1, (TS, TS)).astype(np.float32)
    for _ in range(3): weave = (np.roll(weave, 1, 0) + weave + np.roll(weave, -1, 0)) / 3
    weave = 1 + 0.05 * weave / (weave.std() + 1e-6)
    img4 = base[None, None, :] * (0.82 + 0.30 * folds)[..., None] * weave[..., None]
    dust = np.clip(1 - (zpx - hem_z[xx]) / 0.35, 0, 1)[..., None]
    img4 = img4 * (1 - 0.45 * dust) + np.array([0.085, 0.078, 0.080], np.float32) * 0.45 * dust
    edge_m = np.abs(np.abs(theta_px) - half) * np.maximum(R4.mean(), 0.4)       # metres from the side edge
    trim = ((edge_m > 0.035) & (edge_m < 0.055)) | ((zpx - Z_TOP > -0.07) & (zpx - Z_TOP < -0.05))
    img4[trim] = np.array([0.16, 0.175, 0.20], np.float32)
    img4 = np.clip(img4, 0, 1)
    alpha4 = np.clip(box(mask4, 1), 0, 1)
    CAPE_MASK = mask4
    out_img.pixels = np.concatenate([img4, alpha4[..., None].astype(np.float32)], axis=2).ravel()
    out_img.save()
    bpy.data.objects.remove(cape, do_unlink=True)
    bm = bmesh.new(); uvly = bm.loops.layers.uv.new('UVMap'); vg = {}
    for i in range(NZ):
        for j in range(NT):
            if in_mask(i, j, grow=TS / NT * 1.5):
                vg[i, j] = bm.verts.new(P(i, j))
    for i in range(NZ - 1):
        for j in range(NT - 1):
            q = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
            if all(k in vg for k in q):
                f = bm.faces.new([vg[k] for k in q])
                for l, (a, b) in zip(f.loops, q):
                    l[uvly].uv = (b / (NT - 1), 1 - a / (NZ - 1))
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    vg = {k: v for k, v in vg.items() if v.is_valid}
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    flip = sum(1 for f in bm.faces if f.normal.dot(f.calc_center_median() - Vector((0, AXIS_Y, f.calc_center_median().z))) < 0)
    if flip > len(bm.faces) / 2:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    cape_me = bpy.data.meshes.new('DS_Cape'); bm.to_mesh(cape_me); bm.free()
    cape = bpy.data.objects.new('DS_Cape', cape_me); sc.collection.objects.link(cape)
    for p_ in cape_me.polygons:
        p_.use_smooth = True
    print('CAPE V4 new sheet verts', len(cape_me.vertices), 'faces', len(cape_me.polygons), 'R top/hem', round(float(R4[0].mean()), 3), round(float(R4[-1].mean()), 3))

# ---- cape bones: 7 chains x 5 bones under Spine2, along the sheet
NC, NS = (9, 8) if V3 else (7, 5)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
chains = []
for c in range(NC):
    jf = (NT - 1) * (0.06 + 0.88 * c / (NC - 1))
    j0 = int(round(jf))
    rows = [i for i in range(NZ) if (i, j0) in vg]
    h = max(rows) if rows else hem[j0]
    top = min(rows) if rows else 0
    names = []
    parent = eb['Spine2']
    for k in range(NS):
        ia = int(round(top + (h - top) * k / NS))
        ib = int(round(top + (h - top) * (k + 1) / NS))
        b = eb.new(f'Cape_C{c}_{k}')
        b.head = P(ia, j0) - Vector((0, 0.02, 0)) * 0 + (Vector((0, AXIS_Y, P(ia, j0).z)) - P(ia, j0)).normalized() * 0.04
        b.tail = P(ib, j0) + (Vector((0, AXIS_Y, P(ib, j0).z)) - P(ib, j0)).normalized() * 0.04
        b.parent = parent
        b.use_connect = k > 0
        b.use_deform = True
        names.append((b.name, ia, ib, top))
        parent = b
    chains.append((jf, names))
bpy.ops.object.mode_set(mode='OBJECT')

# weights: neighbouring chains by column, along the chain by row; top rows blend into Spine2
for n in ['Spine2'] + [b[0] for _, ch in chains for b in ch]:
    if n not in cape.vertex_groups:
        cape.vertex_groups.new(name=n)
col_of = {}
for (i, j), _ in sorted(vg.items()):
    pass
cape_vi = 0
order = [(i, j) for i in range(NZ) for j in range(NT) if (i, j) in vg]
for vi, (i, j) in enumerate(order):
    jfs = [jf for jf, _ in chains]
    if j <= jfs[0]:
        pair = [(0, 1.0)]
    elif j >= jfs[-1]:
        pair = [(NC - 1, 1.0)]
    else:
        c = max(k for k in range(NC) if jfs[k] <= j)
        f = (j - jfs[c]) / (jfs[c + 1] - jfs[c])
        pair = [(c, 1 - f), (c + 1, f)]
    wsum = {}
    for c, wc in pair:
        _, names = chains[c]
        total, top_ = names[-1][2], names[0][3]
        u = min(max(i - top_, 0) / max(total - top_, 1) * NS, NS - 1e-3)
        k = int(u)
        f = u - k
        if k == 0:
            pin = max(0.0, 1 - u / 0.6)                 # top 12 % of the length stays on the chest
            wsum['Spine2'] = wsum.get('Spine2', 0) + wc * pin
            wsum[names[0][0]] = wsum.get(names[0][0], 0) + wc * (1 - pin)
        else:
            wp = max(0.0, (0.3 - f) / 0.6)
            wsum[names[k - 1][0]] = wsum.get(names[k - 1][0], 0) + wc * wp
            wsum[names[k][0]] = wsum.get(names[k][0], 0) + wc * (1 - wp)
    s = sum(wsum.values())
    for n, w in wsum.items():
        if w > 1e-4:
            cape.vertex_groups[n].add([vi], w / s, 'REPLACE')
cape.parent = arm
mod = cape.modifiers.new('Armature', 'ARMATURE')
mod.object = arm
mat = bpy.data.materials.new(f'M_DS_Cape_{CV}')
cape.data.materials.append(mat)
print('CAPE sheet verts', len(cape_me.vertices), 'faces', len(cape_me.polygons), 'hem rows', int(hem.min()), int(hem.max()),
      'chains', NC, 'x', NS, 'texture', str(CAPE_OUT / f'T_DS_Cape_{CV}_BaseColor.png'))
CAPE_OBJ = cape

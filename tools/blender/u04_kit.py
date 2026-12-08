"""U04 · crypt modular kit (Blender 5.3, background): chunky bevelled masonry + props, baked painterly texture per asset.

blender -b --factory-startup --python tools/blender/u04_kit.py -- <ID,ID|all> [--force] [--res 2048]
Writes per asset:
  Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/Crypt/<ID>/SM_<ID>.fbx, T_<ID>_BaseColor.png,
  T_<ID>_Normal.png, kit.json (footprint, category, parts, sockets, reference)
  .local/u04/blend/<ID>.blend (editable source, local only)
Standard (docs/ENVIRONMENT.md): metres, grid 2 m, Blender Z-up / room side -Y -> Unity Y-up / +Z, wall height 5 m,
wall thickness 0.7 m centred on the cell edge, pivots at floor level (floors: cell centre, walls: edge midpoint,
corners and pilasters: grid vertex, wall props: mounting point on the wall face).
"""
import os
import bpy
import bmesh
import json
import math
import random
import sys
import time
from pathlib import Path
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from fbx_scrub import scrub_fbx  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
UNITY = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/Crypt'
BLEND = ROOT / '.local/u04/blend'
TEX = ROOT / '.local/u04/tex'
CELL, WALL_H, WALL_T = 2.0, 5.0, 0.7
COURSES = [0.0, 0.46, 0.98, 1.52, 2.02, 2.56, 3.08, 3.62, 4.14, 4.70]   # shared by every wall so seams line up

# --- materials -------------------------------------------------------------------------------------------------
# name: (linear base colour, detail texture, tile metres, detail strength, edge highlight, ao strength, moss, emissive)
MATS = {
    'stone': ((0.190, 0.225, 0.235), 'stone', 1.6, 0.90, 0.32, 0.75, 0.35, False),
    'flag': ((0.205, 0.222, 0.218), 'flag', 1.3, 0.90, 0.28, 0.80, 0.25, False),
    'mortar': ((0.035, 0.040, 0.040), None, 1, 0, 0.0, 0.3, 0.0, False),
    'wood': ((0.215, 0.108, 0.046), 'wood', 0.9, 0.95, 0.30, 0.70, 0.0, False),
    'iron': ((0.042, 0.049, 0.062), 'metal', 0.7, 0.80, 0.60, 0.60, 0.0, False),
    'gold': ((0.520, 0.340, 0.080), 'metal', 0.5, 0.45, 0.60, 0.55, 0.0, False),
    'cloth': ((0.360, 0.030, 0.024), 'cloth', 0.45, 0.70, 0.20, 0.65, 0.0, False),
    'bone': ((0.540, 0.490, 0.370), 'stone', 0.5, 0.40, 0.40, 0.75, 0.0, False),
    'wax': ((0.600, 0.540, 0.380), None, 1, 0, 0.25, 0.4, 0.0, False),
    'void': ((0.004, 0.004, 0.005), None, 1, 0, 0.0, 0.0, 0.0, False),
    'Flame': ((1.000, 0.480, 0.090), None, 1, 0, 0, 0, 0, True),
    'Ember': ((0.900, 0.220, 0.040), None, 1, 0, 0, 0, 0, True),
    'Crystal': ((0.080, 0.700, 0.640), None, 1, 0, 0, 0, 0, True),
    'Rune': ((0.120, 0.850, 0.760), None, 1, 0, 0, 0, 0, True),
}


def detail_image(name):
    key = f'detail_{name}'
    if key not in bpy.data.images:
        img = bpy.data.images.load(str(TEX / f'{key}.png'))
        img.name = key
        img.colorspace_settings.name = 'Non-Color'
    return bpy.data.images[key]


def make_material(name):
    base, det, tile, dstr, edge, ao, moss, emis = MATS[name]
    m = bpy.data.materials.new(f'U04_{name}' if emis else name)
    m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    N.clear()
    out = N.new('ShaderNodeOutputMaterial')
    emit = N.new('ShaderNodeEmission'); emit.name = 'BakeEmit'
    bsdf = N.new('ShaderNodeBsdfPrincipled'); bsdf.name = 'BakeBsdf'
    geo = N.new('ShaderNodeNewGeometry')

    def rgb(c):
        n = N.new('ShaderNodeRGB'); n.outputs[0].default_value = (*c, 1); return n.outputs[0]

    def mix(a, b, fac, mode='MIX'):
        n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = mode; n.clamp_result = True
        if isinstance(fac, float): n.inputs['Factor'].default_value = fac
        else: L.new(fac, n.inputs['Factor'])
        L.new(a, n.inputs[6]); L.new(b, n.inputs[7]); return n.outputs[2]       # RGBA sockets (names repeat per type)

    def math_(op, a, b=None, c=None):
        n = N.new('ShaderNodeMath'); n.operation = op
        for i, v in enumerate((a, b, c)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]

    col = rgb(base)
    height = None
    if det:
        tc = N.new('ShaderNodeTexCoord'); mp = N.new('ShaderNodeMapping')
        mp.inputs['Scale'].default_value = (1 / tile, 1 / tile, 1 / tile)
        L.new(tc.outputs['Object'], mp.inputs['Vector'])
        img = N.new('ShaderNodeTexImage'); img.image = detail_image(det); img.projection = 'BOX'; img.projection_blend = 0.3
        img.interpolation = 'Cubic'
        L.new(mp.outputs['Vector'], img.inputs['Vector'])
        height = img.outputs['Color']
        sep = N.new('ShaderNodeRGBToBW'); L.new(img.outputs['Color'], sep.inputs[0])
        k = math_('MULTIPLY_ADD', sep.outputs[0], 2 * dstr, 1 - dstr)          # detail around 1.0
        kc = N.new('ShaderNodeCombineColor'); [L.new(k, kc.inputs[i]) for i in range(3)]
        col = mix(col, kc.outputs[0], 1.0, 'MULTIPLY')
    if not emis:
        rnd = math_('MULTIPLY_ADD', geo.outputs['Random Per Island'], 0.40, 0.80)  # per-stone value variation
        rc = N.new('ShaderNodeCombineColor'); [L.new(rnd, rc.inputs[i]) for i in range(3)]
        col = mix(col, rc.outputs[0], 1.0, 'MULTIPLY')
        hue = N.new('ShaderNodeHueSaturation'); L.new(col, hue.inputs['Color'])
        L.new(math_('MULTIPLY_ADD', geo.outputs['Random Per Island'], 0.05, 0.475), hue.inputs['Hue'])
        col = hue.outputs['Color']
        if moss > 0:                                                    # green-grey bloom on upward faces and low parts
            nz = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], nz.inputs[0])
            noise = N.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 1.4
            tc2 = N.new('ShaderNodeTexCoord'); L.new(tc2.outputs['Object'], noise.inputs['Vector'])
            m1 = math_('GREATER_THAN', noise.outputs['Fac'], 0.56)
            mm = math_('MULTIPLY', math_('MULTIPLY', m1, math_('MAXIMUM', nz.outputs['Z'], 0.25)), moss)
            col = mix(col, rgb((0.060, 0.085, 0.040)), mm)
        aon = N.new('ShaderNodeAmbientOcclusion'); aon.inputs['Distance'].default_value = 0.28; aon.only_local = True
        aof = math_('MULTIPLY_ADD', aon.outputs['AO'], ao, 1 - ao)
        ac = N.new('ShaderNodeCombineColor'); [L.new(aof, ac.inputs[i]) for i in range(3)]
        col = mix(col, ac.outputs[0], 1.0, 'MULTIPLY')
        bev = N.new('ShaderNodeBevel'); bev.inputs['Radius'].default_value = 0.035; bev.samples = 8
        dot = N.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
        L.new(bev.outputs['Normal'], dot.inputs[0]); L.new(geo.outputs['Normal'], dot.inputs[1])
        e = math_('MINIMUM', math_('MULTIPLY', math_('SUBTRACT', 1.0, dot.outputs['Value']), 5.0), 1.0)
        hl = rgb(tuple(min(1, c * 2.4 + 0.05) for c in base))
        col = mix(col, hl, math_('MULTIPLY', e, edge))
        tz = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], tz.inputs[0])
        lift = math_('MULTIPLY_ADD', math_('MAXIMUM', tz.outputs['Z'], 0.0), 0.18, 1.0)  # painted top light
        lc = N.new('ShaderNodeCombineColor'); [L.new(lift, lc.inputs[i]) for i in range(3)]
        col = mix(col, lc.outputs[0], 1.0, 'MULTIPLY')
        nb = N.new('ShaderNodeBevel'); nb.inputs['Radius'].default_value = 0.03; nb.samples = 8
        nrm = nb.outputs['Normal']
        if height is not None:
            bump = N.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = 0.35; bump.inputs['Distance'].default_value = 0.02
            hb = N.new('ShaderNodeRGBToBW'); L.new(height, hb.inputs[0]); L.new(hb.outputs[0], bump.inputs['Height'])
            L.new(nrm, bump.inputs['Normal']); nrm = bump.outputs['Normal']
        L.new(nrm, bsdf.inputs['Normal'])
    L.new(col, emit.inputs['Color'])
    L.new(emit.outputs[0], out.inputs['Surface'])
    m['emissive'] = emis
    return m


# --- geometry builder -------------------------------------------------------------------------------------------
class Kit:
    def __init__(self, aid, seed):
        self.id = aid
        self.rng = random.Random(seed)
        self.bms = {}
        self.mats = []
        self.sockets = []

    def bm(self, part):
        if part not in self.bms:
            self.bms[part] = bmesh.new()
        return self.bms[part]

    def mi(self, name):
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def _finish(self, bm, verts, mat, bev, seg):
        vs = list(verts)
        if bev > 0:
            edges = list({e for v in verts for e in v.link_edges})
            res = bmesh.ops.bevel(bm, geom=edges, offset=bev, offset_type='OFFSET', segments=seg, profile=0.5,
                                  affect='EDGES', clamp_overlap=True)
            vs = [v for v in vs if v.is_valid] + list(res['verts'])   # bevel replaces the original faces
        faces = {f for v in vs for f in v.link_faces}
        idx = self.mi(mat)
        for f in faces:
            if f.is_valid:
                f.material_index = idx

    def box(self, c, s, mat, bev=0.04, rz=0.0, rx=0.0, ry=0.0, part='Main', seg=2):
        bm = self.bm(part)
        M = (Matrix.Translation(Vector(c)) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(ry), 4, 'Y')
             @ Matrix.Rotation(math.radians(rx), 4, 'X') @ Matrix.Diagonal((*s, 1)))
        verts = bmesh.ops.create_cube(bm, size=1.0, matrix=M)['verts']
        self._finish(bm, verts, mat, min(bev, 0.45 * min(s)), seg)

    def cyl(self, c, r1, r2, h, mat, seg=8, bev=0.02, rot=None, part='Main', bseg=1):
        bm = self.bm(part)
        R = rot if rot is not None else Matrix.Identity(4)
        M = Matrix.Translation(Vector(c)) @ R @ Matrix.Translation((0, 0, h / 2))
        verts = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r1, radius2=r2, depth=h, matrix=M)['verts']
        self._finish(bm, verts, mat, min(bev, 0.3 * min(r1 or r2, h)) if bev else 0, bseg)

    def ico(self, c, s, mat, sub=1, part='Main', jitter=0.0, rot=None):
        bm = self.bm(part)
        R = rot if rot is not None else Matrix.Identity(4)
        M = Matrix.Translation(Vector(c)) @ R @ Matrix.Diagonal((*s, 1))
        verts = bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0, matrix=M)['verts']
        for v in verts:
            if jitter:
                v.co += Vector((self.rng.uniform(-1, 1), self.rng.uniform(-1, 1), self.rng.uniform(-1, 1))) * jitter
        self._finish(bm, verts, mat, 0, 1)

    def hull(self, pts, mat, bev=0.03, part='Main', seg=2):
        bm = self.bm(part)
        verts = [bm.verts.new(p) for p in pts]
        res = bmesh.ops.convex_hull(bm, input=verts)
        allv = [v for v in res['geom'] if isinstance(v, bmesh.types.BMVert)] + [v for v in verts if v.is_valid]
        for v in res.get('geom_interior', []) + res.get('geom_unused', []):
            if isinstance(v, bmesh.types.BMVert) and v.is_valid and not v.link_faces:
                bm.verts.remove(v)
        allv = [v for v in allv if v.is_valid and v.link_faces]
        self._finish(bm, allv, mat, bev, seg)

    def lathe(self, c, prof, mat, seg=16, part='Main', rot=None, cap=True):
        """prof: [(r, z)] bottom->top; returns a closed solid of revolution."""
        bm = self.bm(part)
        R = rot if rot is not None else Matrix.Identity(4)
        M = Matrix.Translation(Vector(c)) @ R
        rings = []
        for r, z in prof:
            rings.append([bm.verts.new(M @ Vector((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z))) for i in range(seg)])
        for a, b in zip(rings, rings[1:]):
            for i in range(seg):
                bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
        if cap:
            bm.faces.new(list(reversed(rings[0]))); bm.faces.new(rings[-1])
        self._finish(bm, [v for r in rings for v in r], mat, 0, 1)

    def socket(self, kind, pos, **kw):
        self.sockets.append(dict(kind=kind, pos=list(pos), **kw))


# --- masonry helpers ---------------------------------------------------------------------------------------------
def courses_between(z0, z1):
    zs = [z for z in COURSES if z0 - 1e-6 <= z <= z1 + 1e-6]
    if not zs or zs[0] > z0 + 1e-6: zs = [z0] + zs
    if zs[-1] < z1 - 1e-6: zs = zs + [z1]
    return list(zip(zs, zs[1:]))


def run_blocks(k, x0, x1, za, zb, y0, y1, mat='stone', gap=0.028, lmin=0.55, lmax=1.15, row=0):
    """One course of blocks along X between x0..x1 (exact ends), Y thickness y0..y1."""
    if x1 - x0 < 0.05: return
    xs = [x0]
    x = x0 + (k.rng.uniform(0.25, 0.7) if row % 2 else k.rng.uniform(lmin, lmax))
    while x < x1 - 0.3:
        xs.append(x); x += k.rng.uniform(lmin, lmax)
    xs.append(x1)
    for a, b in zip(xs, xs[1:]):
        jy = k.rng.uniform(-0.012, 0.018)
        jz = k.rng.uniform(-0.006, 0.006)
        k.box(((a + b) / 2, (y0 + y1) / 2 - jy, (za + zb) / 2 + jz), (b - a - gap, (y1 - y0) + 2 * abs(jy), zb - za - gap), mat,
              bev=k.rng.uniform(0.035, 0.06), rz=k.rng.uniform(-0.8, 0.8))


def arch_fn(a, zs, Rk=1.5, sill=None):
    """Pointed arch opening, half width a, springing zs. Returns (w(z), apex, R, cx)."""
    R = Rk * a; cx = R - a; h = math.sqrt(R * R - cx * cx)

    def w(z):
        if sill is not None and z < sill: return None
        if z <= zs: return a
        if z >= zs + h: return None
        return math.sqrt(max(R * R - (z - zs) ** 2, 0)) - cx
    return w, zs + h, R, cx


def masonry(k, x0, x1, z0, z1, y0, y1, opening=None, frame=0.5, mat='stone', ox=0.0):
    """Wall courses; opening = (w, apex) centred at ox; blocks stop inside the frame zone (hidden by thicker frame)."""
    for r, (za, zb) in enumerate(courses_between(z0, z1)):
        if opening:
            w, apex = opening
            wz = [w(z) for z in (za + 0.01, (za + zb) / 2, zb - 0.01)]
            if any(v is not None for v in wz):
                top = w(min(zb, apex - 1e-3))
                top = top if top is not None else 0.0
                cut = max(top, 0.0) + 0.6 * frame
                run_blocks(k, x0, ox - cut, za, zb, y0, y1, mat, row=r)
                run_blocks(k, ox + cut, x1, za, zb, y0, y1, mat, row=r + 1)
                continue
        run_blocks(k, x0, x1, za, zb, y0, y1, mat, row=r)


def arch_frame(k, a, zs, Rk, f, y0, y1, mat='stone', ox=0.0, n=6, key=True, sill=None, jamb=True):
    """Jamb stones (quoins) below springing + voussoirs + keystone."""
    R = Rk * a; cx = R - a; tmax = math.acos(cx / R)
    zb = sill if sill is not None else 0.0
    if jamb:
        for side in (-1, 1):
            for r, (za, zc) in enumerate(courses_between(zb, zs)):
                wid = f * (1.0 if (r + (side > 0)) % 2 else 0.75)
                xc = ox + side * (a + wid / 2)
                k.box((xc, (y0 + y1) / 2, (za + zc) / 2), (wid - 0.02, y1 - y0, zc - za - 0.02), mat, bev=0.05)
    for side in (-1, 1):
        for i in range(n):
            t0 = tmax * i / n; t1 = tmax * (i + 1) / n
            pts = []
            for t in (t0, t1):
                for rr in (R, R + f):
                    x = cx - rr * math.cos(t)
                    pts += [(ox + side * x, y, zs + rr * math.sin(t)) for y in (y0, y1)]
            sh = 0.012
            c = Vector(sum((Vector(p) for p in pts), Vector()) / len(pts))
            pts = [tuple(c + (Vector(p) - c) * (1 - sh * 2)) for p in pts]
            k.hull(pts, mat, bev=0.035)
    if key:
        h = zs + math.sqrt(R * R - cx * cx)
        k.box((ox, (y0 + y1) / 2 - 0.03, h + f * 0.45), (0.55, y1 - y0 + 0.06, f * 1.25), mat, bev=0.05)


def flagstones(k, x0, x1, y0, y1, ztop=0.0, depth=0.22, mat='flag', crack=0.0, skip=None):
    k.box(((x0 + x1) / 2, (y0 + y1) / 2, ztop - 0.03 - 0.10), (x1 - x0, y1 - y0, 0.2), 'mortar', bev=0)
    y = y0
    while y < y1 - 1e-3:
        dy = min(k.rng.uniform(0.42, 0.78), y1 - y)
        if y1 - (y + dy) < 0.25: dy = y1 - y
        x = x0
        while x < x1 - 1e-3:
            dx = min(k.rng.uniform(0.38, 0.85), x1 - x)
            if x1 - (x + dx) < 0.22: dx = x1 - x
            cxy = (x + dx / 2, y + dy / 2)
            if skip and skip(*cxy):
                x += dx; continue
            zt = ztop + k.rng.uniform(-0.018, 0.008)
            if crack and k.rng.random() < crack:                    # cracked stone: two halves, one sunk
                h = dx / 2
                for j, sz in ((0, 0), (1, -0.02)):
                    k.box((x + h * j + h / 2, cxy[1], zt - depth / 2 + sz), (h - 0.035, dy - 0.03, depth), mat,
                          bev=0.03, rz=k.rng.uniform(-3, 3), rx=k.rng.uniform(-1.5, 1.5))
            else:
                k.box((cxy[0], cxy[1], zt - depth / 2), (dx - 0.03, dy - 0.03, depth), mat, bev=k.rng.uniform(0.025, 0.045),
                      rz=k.rng.uniform(-1.2, 1.2), rx=k.rng.uniform(-0.6, 0.6))
            x += dx
        y += dy


def cornice(k, x0, x1, z, y0, y1, h=0.3, mat='stone'):
    x = x0
    while x < x1 - 1e-3:
        dx = min(k.rng.uniform(0.7, 1.1), x1 - x)
        if x1 - (x + dx) < 0.3: dx = x1 - x
        k.box((x + dx / 2, (y0 + y1) / 2, z + h / 2), (dx - 0.025, y1 - y0, h), mat, bev=0.06)
        x += dx


def wall_body(k, x0, x1, opening=None, frame=0.5, ox=0.0):
    t = WALL_T / 2
    k.box(((x0 + x1) / 2, 0, WALL_H / 2), (x1 - x0 - 0.04, WALL_T - 0.08, WALL_H - 0.1), 'mortar', bev=0)   # joint backing
    masonry(k, x0, x1, 0.0, COURSES[1], -t - 0.08, t + 0.08, opening, frame, ox=ox)                       # plinth course
    masonry(k, x0, x1, COURSES[1], COURSES[-1], -t, t, opening, frame, ox=ox)
    cornice(k, x0, x1, COURSES[-1], -t - 0.12, t + 0.12)


# --- assets --------------------------------------------------------------------------------------------------------
def floor_tile(k, variant):
    crack = {'A': 0.0, 'B': 0.06, 'C': 0.3}[variant]
    flagstones(k, -1, 1, -1, 1, crack=crack)
    if variant == 'C':                                               # a missing stone shows the dark bed
        k.box((0.35, -0.3, -0.12), (0.5, 0.45, 0.02), 'void', bev=0)
    return dict(category='floor', footprint=[1, 1], pivot='cell centre, top at 0')


def floor_grate(k):
    flagstones(k, -1, 1, -1, 1, skip=lambda x, y: abs(x) < 0.62 and abs(y) < 0.62)
    for s in (-1, 1):
        k.box((0, s * 0.56, -0.08), (1.24, 0.14, 0.18), 'stone', bev=0.04)
        k.box((s * 0.56, 0, -0.08), (0.14, 0.98, 0.18), 'stone', bev=0.04)
    for i in range(7):
        v = -0.42 + i * 0.14
        k.box((v, 0, -0.04), (0.05, 0.98, 0.06), 'iron', bev=0.012)
        k.box((0, v, -0.055), (0.98, 0.05, 0.05), 'iron', bev=0.012)
    k.box((0, 0, -0.55), (1.0, 1.0, 0.05), 'void', bev=0)
    for s in (-1, 1):
        k.box((s * 0.5, 0, -0.33), (0.04, 1.0, 0.45), 'mortar', bev=0); k.box((0, s * 0.5, -0.33), (1.0, 0.04, 0.45), 'mortar', bev=0)
    return dict(category='floor', footprint=[1, 1], pivot='cell centre, top at 0')


def floor_raised(k):
    flagstones(k, -1, 1, -1, 1, ztop=1.2)
    for s in (-1, 1):
        for r, (za, zb) in enumerate(courses_between(0, 1.0)):
            run_blocks(k, -1, 1, za, zb, s * 1.0 - 0.18 if s > 0 else -1.0, s * 1.0 if s > 0 else -1.0 + 0.18, row=r)
    k.box((0, 0, 0.5), (1.96, 1.96, 0.98), 'mortar', bev=0)
    for sx in (-1, 1):
        for r, (za, zb) in enumerate(courses_between(0, 1.0)):
            ys = [-1.0]; y = -1.0 + k.rng.uniform(0.4, 0.9)
            while y < 0.7: ys.append(y); y += k.rng.uniform(0.55, 1.0)
            ys.append(1.0)
            for a, b in zip(ys, ys[1:]):
                k.box((sx * 0.91, (a + b) / 2, (za + zb) / 2), (0.18, b - a - 0.028, zb - za - 0.028), 'stone', bev=0.045)
    return dict(category='floor', footprint=[1, 1], pivot='cell centre, floor level 0, top at 1.2')


def wall(k, variant):
    wall_body(k, -1, 1)
    if variant == 'B':                                               # a protruding string course and a cracked block
        cornice(k, -1, 1, 2.02, -WALL_T / 2 - 0.06, WALL_T / 2 + 0.06, h=0.16)
    return dict(category='wall', footprint=[1, 0], pivot='edge midpoint, floor level; room side +Z')


def wall_niche(k):
    t = WALL_T / 2
    a, zs, sill = 0.6, 2.05, 0.75
    w, apex, R, cx = arch_fn(a, zs, 1.5, sill)
    k.box((0, 0.12, WALL_H / 2), (1.96, 0.42, WALL_H - 0.1), 'mortar', bev=0)
    masonry(k, -1, 1, 0.0, COURSES[1], -t - 0.08, t + 0.08)
    masonry(k, -1, 1, COURSES[1], COURSES[-1], -t, -t + 0.48, (w, apex), 0.42)      # front leaf with niche
    masonry(k, -1, 1, COURSES[1], COURSES[-1], -t + 0.5, t)                            # back leaf
    arch_frame(k, a, zs, 1.5, 0.42, -t - 0.06, -t + 0.5, sill=sill, n=5)
    cornice(k, -1, 1, COURSES[-1], -t - 0.12, t + 0.12)
    k.box((0, -t + 0.18, sill - 0.06), (1.4, 0.62, 0.12), 'stone', bev=0.04)       # shelf
    k.box((0, -t + 0.49, (sill + apex) / 2), (1.3, 0.04, apex - sill), 'void', bev=0)
    for i in range(7):                                                                # stacked long bones
        z = sill + 0.05 + (i // 3) * 0.08
        x = -0.38 + (i % 3) * 0.06 + k.rng.uniform(-0.03, 0.03)
        rot = Matrix.Rotation(math.radians(90), 4, 'Y') @ Matrix.Rotation(math.radians(k.rng.uniform(-8, 8)), 4, 'X')
        k.cyl((x - 0.25, -t + 0.25 + k.rng.uniform(-0.06, 0.06), z), 0.028, 0.028, 0.5, 'bone', seg=6, bev=0, rot=rot)
    for j, x in enumerate((0.05, 0.32)):
        skull(k, (x, -t + 0.26, sill + 0.13), 0.13, k.rng.uniform(-20, 20))
    return dict(category='wall', footprint=[1, 0], pivot='edge midpoint, floor level; room side +Z')


def skull(k, c, s, yaw=0.0, mat='bone'):
    R = Matrix.Rotation(math.radians(yaw), 4, 'Z')
    k.ico(c, (s * 0.82, s, s * 0.85), mat, sub=2, rot=R)
    jaw = Vector(c) + R @ Vector((0, -s * 0.55, -s * 0.62))
    k.box(tuple(jaw), (s * 0.95, s * 0.6, s * 0.42), mat, bev=s * 0.15, rz=yaw)
    for sx in (-1, 1):
        e = Vector(c) + R @ Vector((sx * s * 0.34, -s * 0.72, -s * 0.05))
        k.ico(tuple(e), (s * 0.2, s * 0.14, s * 0.22), 'void', sub=1, rot=R)
    n = Vector(c) + R @ Vector((0, -s * 0.84, -s * 0.36))
    k.ico(tuple(n), (s * 0.09, s * 0.07, s * 0.12), 'void', sub=1, rot=R)


def wall_ruin(k):
    t = WALL_T / 2
    prof = lambda x: 1.3 + 1.6 * (0.5 + 0.5 * math.sin(x * 2.1 + 0.7)) + 0.4 * math.sin(x * 7.3)
    for r, (za, zb) in enumerate(courses_between(0, COURSES[-1])):
        xs = [-1.0]; x = -1.0 + k.rng.uniform(0.3, 0.8)
        while x < 0.7: xs.append(x); x += k.rng.uniform(0.55, 1.1)
        xs.append(1.0)
        for a, b in zip(xs, xs[1:]):
            if zb > prof((a + b) / 2): continue
            thick = (t + 0.08) if r == 0 else t
            k.box(((a + b) / 2, k.rng.uniform(-0.03, 0.03), (za + zb) / 2), (b - a - 0.03, 2 * thick, zb - za - 0.03), 'stone',
                  bev=k.rng.uniform(0.04, 0.08), rz=k.rng.uniform(-2, 2))
    k.box((0, 0, 0.6), (1.94, WALL_T - 0.1, 1.15), 'mortar', bev=0)
    for i in range(22):                                                               # rubble at the foot
        s = k.rng.uniform(0.18, 0.5)
        k.box((k.rng.uniform(-1.1, 1.1), -k.rng.uniform(0.4, 1.5) * (1 if i % 3 else -0.6), s * 0.35),
              (s, s * k.rng.uniform(0.6, 1.0), s * 0.7), 'stone', bev=0.05, rz=k.rng.uniform(0, 90),
              rx=k.rng.uniform(-25, 25), ry=k.rng.uniform(-25, 25))
    rot = Matrix.Rotation(math.radians(90), 4, 'Y') @ Matrix.Rotation(math.radians(22.5), 4, 'Z')
    k.cyl((-0.2, -1.2, 0.42), 0.42, 0.42, 0.75, 'stone', seg=8, bev=0.05, rot=Matrix.Rotation(math.radians(-15), 4, 'Z') @ rot)
    return dict(category='wall', footprint=[1, 0], pivot='edge midpoint, floor level; room side +Z')


def corner(k, end=False):
    s = 0.95 if not end else 0.9
    hgt = WALL_H + (0.25 if not end else 0.0)
    k.box((0, 0, hgt / 2), (s - 0.06, s - 0.06, hgt - 0.1), 'mortar', bev=0)
    for r, (za, zb) in enumerate(courses_between(0, COURSES[-1])):
        if r % 2:
            k.box((0, 0, (za + zb) / 2), (s, s, zb - za - 0.03), 'stone', bev=0.06, rz=k.rng.uniform(-1, 1))
        else:
            for sx in (-1, 1):
                k.box((sx * s / 4, 0, (za + zb) / 2), (s / 2 - 0.03, s, zb - za - 0.03), 'stone', bev=0.05)
    k.box((0, 0, COURSES[-1] + 0.17), (s + 0.26, s + 0.26, 0.34), 'stone', bev=0.07)
    if not end:
        k.box((0, 0, COURSES[-1] + 0.45), (s + 0.05, s + 0.05, 0.22), 'stone', bev=0.06)
    k.box((0, 0, 0.12), (s + 0.2, s + 0.2, 0.24), 'stone', bev=0.05)
    return dict(category='corner' if not end else 'pilaster', footprint=[0, 0], pivot='grid vertex, floor level')


def column(k):
    k.box((0, 0, 0.2), (1.5, 1.5, 0.4), 'stone', bev=0.07)
    k.box((0, 0, 0.52), (1.22, 1.22, 0.24), 'stone', bev=0.06)
    z = 0.64
    for i in range(6):
        h = 0.68
        k.cyl((0, 0, z), 0.5, 0.48, h - 0.03, 'stone', seg=8, bev=0.05,
              rot=Matrix.Rotation(math.radians(22.5 + k.rng.uniform(-3, 3)), 4, 'Z'))
        z += h
    k.cyl((0, 0, z), 0.5, 0.72, 0.42, 'stone', seg=8, bev=0.05, rot=Matrix.Rotation(math.radians(22.5), 4, 'Z'))
    k.box((0, 0, z + 0.42 + 0.14), (1.55, 1.55, 0.28), 'stone', bev=0.07)
    k.box((0, 0, z + 0.25), (1.12, 1.12, 0.12), 'stone', bev=0.03)
    return dict(category='column', footprint=[1, 1], pivot='base centre, floor level', height=round(z + 0.7, 2))


def arch(k):
    a, zs, f = 1.6, 2.9, 0.55
    for s in (-1, 1):
        x = s * (a + 0.42)
        k.box((x, 0, 0.15), (1.0, 1.0, 0.3), 'stone', bev=0.06)
        for r, (za, zb) in enumerate(courses_between(0.3, zs)):
            k.box((x, 0, (za + zb) / 2), (0.84, 0.84, zb - za - 0.03), 'stone', bev=0.06, rz=k.rng.uniform(-1, 1))
        k.box((x, 0, zs + 0.08), (0.98, 0.98, 0.18), 'stone', bev=0.05)
    arch_frame(k, a, zs + 0.17, 1.5, f, -0.4, 0.4, jamb=False, n=7)
    return dict(category='arch', footprint=[2, 0], pivot='span centre, floor level; spans 2 cell edges')


PASS = dict(a=1.5, zs=2.3, Rk=1.5, f=0.55)


def passage(k):
    t = WALL_T / 2
    w, apex, R, cx = arch_fn(PASS['a'], PASS['zs'], PASS['Rk'])
    k.box((-1.6, 0, WALL_H / 2), (0.76, WALL_T - 0.08, WALL_H - 0.1), 'mortar', bev=0)
    k.box((1.6, 0, WALL_H / 2), (0.76, WALL_T - 0.08, WALL_H - 0.1), 'mortar', bev=0)
    masonry(k, -2, 2, 0.0, COURSES[1], -t - 0.08, t + 0.08, (w, apex), PASS['f'])
    masonry(k, -2, 2, COURSES[1], COURSES[-1], -t, t, (w, apex), PASS['f'])
    arch_frame(k, PASS['a'], PASS['zs'], PASS['Rk'], PASS['f'], -t - 0.07, t + 0.07)
    cornice(k, -2, 2, COURSES[-1], -t - 0.12, t + 0.12)
    flagstones(k, -1.5, 1.5, -t, t, ztop=0.0)                                     # threshold
    return dict(category='passage', footprint=[2, 0], pivot='edge pair centre, floor level; opening 3.0 x 4.4 m')


def door(k):
    a, zs, Rk = PASS['a'], PASS['zs'], PASS['Rk']
    w, apex, R, cx = arch_fn(a, zs, Rk)
    n = 5
    for side, part in ((-1, 'DoorL'), (1, 'DoorR')):
        pw = a / n
        for i in range(n):
            xc = side * (pw * (i + 0.5))
            xa, xb = xc - pw / 2 + 0.009, xc + pw / 2 - 0.009                     # plank top follows the arch
            zt = lambda x: zs + math.sqrt(max(R * R - (abs(x) + cx) ** 2, 0)) - 0.05
            k.hull([(x, y, z) for x in (xa, xb) for y in (-0.06, 0.06) for z in (0.02, zt(x))], 'wood', bev=0.015, part=part)
        for zz in (0.45, 1.25, 2.05):
            k.box((side * a / 2, -0.075, zz), (a - 0.12, 0.03, 0.12), 'iron', bev=0.01, part=part)
            for j in range(5):
                k.box((side * (0.12 + j * (a - 0.24) / 4), -0.095, zz), (0.045, 0.03, 0.045), 'iron', bev=0.012, part=part)
        ring = Matrix.Rotation(math.radians(90), 4, 'X')
        k.lathe((side * 0.28, -0.12, 1.15), [(0.09, -0.012), (0.11, 0), (0.09, 0.012)], 'iron', seg=12, part=part, rot=ring)
        k.box((side * 0.28, -0.085, 1.27), (0.12, 0.03, 0.12), 'iron', bev=0.015, part=part)
    for side in (-1, 1):                                                       # hinge pintles on the jambs (static frame)
        for zz in (0.45, 1.25, 2.05):
            k.box((side * (a + 0.04), -0.02, zz), (0.1, 0.1, 0.16), 'iron', bev=0.015)
    return dict(category='door', footprint=[2, 0], pivot='passage centre; leaves hinge at x = +/-1.5 m', fits='PASSAGE',
                parts={'DoorL': [-a, 0, 0], 'DoorR': [a, 0, 0]})


def gate(k):
    a, zs, Rk = PASS['a'], PASS['zs'], PASS['Rk']
    w, apex, R, cx = arch_fn(a, zs, Rk)
    x = -a + 0.12
    while x <= a - 0.1:
        top = 0
        for zz in [zs + j * 0.02 for j in range(int((apex - zs) / 0.02) + 1)]:
            if w(zz) is not None and w(zz) >= abs(x) + 0.05: top = zz
        top = max(top, zs) - 0.05
        k.box((x, 0, top / 2 + 0.2), (0.06, 0.06, top - 0.2), 'iron', bev=0.012, part='Gate')
        k.cyl((x, 0, 0.0), 0.0001, 0.045, 0.2, 'iron', seg=4, bev=0, part='Gate', rot=Matrix.Rotation(math.pi, 4, 'X') @ Matrix.Translation((0, 0, -0.2)))
        x += 0.27
    for zz in (0.55, 1.35, 2.15, 2.9):
        hw = w(zz) or 0.3
        k.box((0, -0.045, zz), (2 * hw - 0.12, 0.05, 0.09), 'iron', bev=0.015, part='Gate')
    for side in (-1, 1):                                                       # guide rails in the jambs (static)
        k.box((side * (a + 0.03), 0, zs / 2 + 0.1), (0.08, 0.14, zs + 0.2), 'iron', bev=0.015)
    return dict(category='gate', footprint=[2, 0], pivot='passage centre; slides up', fits='PASSAGE', parts={'Gate': [0, 0, 0]})


def portal(k):
    t = WALL_T / 2 + 0.1
    a, zs, Rk, f = 1.7, 2.6, 1.5, 0.5
    w, apex, R, cx = arch_fn(a, zs, Rk)
    H = 6.2
    th = 2 * t - 0.08                                                                 # joint backing around the opening
    for sx in (-1, 1):
        k.box((sx * (a + 2.95) / 2, 0, H / 2), (2.95 - a - 0.04, th, H - 0.1), 'mortar', bev=0)
    k.box((0, 0, (apex + 0.05 + H - 0.1) / 2), (2 * a + 0.1, th, H - 0.15 - apex), 'mortar', bev=0)
    zz = zs
    while zz < apex - 0.05:                                                           # spandrels above the curve
        zn = min(zz + 0.3, apex)
        x0 = w(zz) if w(zz) is not None else 0.0
        for sx in (-1, 1):
            k.box((sx * (x0 + 0.04 + a + 0.06) / 2, 0, (zz + zn) / 2), (a + 0.02 - x0, th, zn - zz), 'mortar', bev=0)
        zz = zn
    courses = COURSES + [5.24, 5.78]
    for r, (za, zb) in enumerate(zip(courses, courses[1:])):
        top = w(min(zb, apex - 1e-3))
        if any(w(z) is not None for z in (za + 0.01, zb - 0.01)):
            cut = (top or 0) + 0.6 * f * 2
            run_blocks(k, -3, -cut, za, zb, -t, t, row=r); run_blocks(k, cut, 3, za, zb, -t, t, row=r + 1)
        else:
            run_blocks(k, -3, 3, za, zb, -t, t, row=r)
    arch_frame(k, a, zs, Rk, f, -t - 0.06, t + 0.06, n=7, key=False)
    arch_frame(k, a + f, zs, (Rk * a) / (a + f) + 0.0, f, -t - 0.16, t - 0.2, n=8, jamb=True, key=False)
    hk = zs + math.sqrt((Rk * a) ** 2 - (Rk * a - a) ** 2)
    k.box((0, -t - 0.1, hk + 0.55), (0.75, 0.5, 1.0), 'stone', bev=0.07)
    skull(k, (0, -t - 0.42, hk + 0.62), 0.27)
    for s in (-1, 1):                                                                  # pilasters
        x = s * 2.55
        k.box((x, -t - 0.12, 0.25), (1.0, 0.6, 0.5), 'stone', bev=0.06)
        for r, (za, zb) in enumerate(zip(courses, courses[1:])):
            if za < 0.4: continue
            k.box((x, -t - 0.1, (za + zb) / 2), (0.8, 0.45, zb - za - 0.03), 'stone', bev=0.06)
        k.box((x, -t - 0.12, H - 0.15), (1.0, 0.6, 0.3), 'stone', bev=0.06)
    cornice(k, -3.1, 3.1, H - 0.4, -t - 0.25, t + 0.15, h=0.4)
    for i, x in enumerate((-1.2, 0, 1.2)):                                            # stepped crest
        k.box((x, 0, H + 0.2 + (0.25 if i == 1 else 0)), (0.9, 0.8, 0.4 + (0.5 if i == 1 else 0)), 'stone', bev=0.06)
    flagstones(k, -a, a, -t, t, ztop=0.0)
    return dict(category='portal', footprint=[3, 0], pivot='edge triple centre, floor level; opening 3.4 x 5.0 m')


def stairs(k):
    n, rise, W = 6, 0.2, 2.0
    run = 4.0 / n
    for i in range(n):
        y_front = 2.0 - i * run                                                       # ascends toward -Y (Unity +Z)
        zt = rise * (i + 1)
        k.box((0, (y_front - 0.04 - 2.0) / 2, (zt - 0.04) / 2), (3.0, y_front - 0.04 + 2.0, zt - 0.04), 'mortar', bev=0)
        y0, y1 = -2.0, y_front
        xs = [-1.5]; x = -1.5 + k.rng.uniform(0.6, 1.1)
        while x < 1.1: xs.append(x); x += k.rng.uniform(0.7, 1.2)
        xs.append(1.5)
        for a, b in zip(xs, xs[1:]):
            k.box(((a + b) / 2, y_front - run / 2 - 0.0, zt - 0.1), (b - a - 0.03, run + 0.02, 0.2 - 0.02), 'flag', bev=0.05,
                  rz=k.rng.uniform(-0.7, 0.7))
    for s in (-1, 1):                                                                 # cheek walls with stepped caps
        x = s * 1.75
        for i in range(n):
            y_front = 2.0 - i * run
            zt = rise * (i + 1) + 0.45
            k.box((x, y_front - run / 2, zt / 2), (0.5, run - 0.025, zt), 'stone', bev=0.05)
            k.box((x, y_front - run / 2, zt + 0.08), (0.6, run + 0.02, 0.16), 'stone', bev=0.05)
    return dict(category='stairs', footprint=[2, 2], pivot='footprint centre, floor level; rises 1.2 m toward +Z')


def sector(k, r0, r1, a0, a1, z0, z1, mat, bev=0.04, shrink=0.015):
    pts = []
    for r in (r0 + shrink, r1 - shrink):
        for a in (a0 + shrink / max(r, 0.3), a1 - shrink / max(r, 0.3)):
            for z in (z0, z1):
                pts.append((r * math.cos(a), r * math.sin(a), z))
    k.hull(pts, mat, bev=bev)


def dais(k):
    oct_r = lambda ap: ap / math.cos(math.pi / 8)
    tiers = [(4.0, 0.0, 0.2), (3.4, 0.2, 0.4), (2.8, 0.4, 0.62)]
    for ap, z0, z1 in tiers:
        r1 = oct_r(ap)
        for i in range(8):
            a0 = -math.pi / 8 + i * math.pi / 4; a1 = a0 + math.pi / 4
            for j in range(3):
                b0 = a0 + j * (a1 - a0) / 3; b1 = b0 + (a1 - a0) / 3
                sector(k, r1 - 0.62, r1, b0, b1, z0 + 0.005, z1, 'stone', bev=0.05)
        k.cyl((0, 0, z0), oct_r(ap - 0.55), oct_r(ap - 0.55), z1 - z0 - 0.02, 'mortar', seg=8, bev=0,
              rot=Matrix.Rotation(math.pi / 8, 4, 'Z'))
    ztop = 0.62
    rings = [(0.0, 0.85, 4), (0.85, 1.7, 8), (1.7, 2.35, 12)]
    for r0, r1, n in rings:
        for i in range(n):
            a0 = 2 * math.pi * i / n + k.rng.uniform(-0.03, 0.03); a1 = 2 * math.pi * (i + 1) / n
            sector(k, max(r0, 0.0001), r1, a0, a1, ztop - 0.12, ztop + k.rng.uniform(-0.01, 0.01), 'flag', bev=0.035)
    for i in range(48):                                                               # rune ring
        a0 = 2 * math.pi * i / 48; a1 = a0 + 2 * math.pi / 48 * 0.8
        sector(k, 1.72, 1.82, a0, a1, ztop - 0.02, ztop + 0.012, 'Rune', bev=0, shrink=0.0)
    for i in range(12):
        a = 2 * math.pi * i / 12
        k.box((2.05 * math.cos(a), 2.05 * math.sin(a), ztop + 0.006), (0.14, 0.05, 0.02), 'Rune', bev=0, rz=math.degrees(a) + 90)
        k.box((2.05 * math.cos(a), 2.05 * math.sin(a), ztop + 0.006), (0.05, 0.12, 0.02), 'Rune', bev=0, rz=math.degrees(a) + 90 + 35)
    k.socket('LightArcane', (0, 0, 1.3), range=9, intensity=2.5)
    return dict(category='dais', footprint=[4, 4], pivot='centre, floor level; top at 0.62 m, 8.66 m across')


def torch(k):
    k.box((0, -0.03, 0), (0.16, 0.06, 0.34), 'iron', bev=0.015)
    for i, (y, z, rx) in enumerate(((-0.12, 0.0, 0), (-0.24, 0.04, 25), (-0.33, 0.12, 55))):
        k.box((0, y, z), (0.045, 0.14, 0.045), 'iron', bev=0.01, rx=rx)
    k.lathe((0, -0.37, 0.16), [(0.06, 0), (0.085, 0.05), (0.09, 0.09)], 'iron', seg=10, cap=True)
    rot = Matrix.Rotation(math.radians(-14), 4, 'X')
    k.cyl((0, -0.37, 0.0), 0.034, 0.04, 0.55, 'wood', seg=8, bev=0, rot=rot)
    k.cyl((0, -0.37 - 0.11, 0.44), 0.058, 0.064, 0.14, 'cloth', seg=8, bev=0, rot=rot)
    flame(k, (0, -0.37 - 0.15, 0.62), 0.11)
    k.socket('LightWarm', (0, -0.55, 0.78), range=7.5, intensity=3.2)
    return dict(category='wallprop', footprint=[0, 0], pivot='mounting point on the wall face; out of the wall = +Z')


def flame(k, c, s):
    for i, (dx, dy, sc) in enumerate(((0, 0, 1.0), (0.4, 0.2, 0.65), (-0.35, -0.15, 0.7))):
        cc = (c[0] + dx * s, c[1] + dy * s, c[2] + s * 0.6 * sc)
        k.ico(cc, (s * 0.55 * sc, s * 0.55 * sc, s * 1.5 * sc), 'Flame', sub=2, jitter=s * 0.06)


def brazier(k):
    for i in range(3):
        a = 2 * math.pi * i / 3
        R = Matrix.Rotation(a, 4, 'Z')
        p0 = R @ Vector((0.42, 0, 0.0)); p1 = R @ Vector((0.22, 0, 0.62))
        mid = (p0 + p1) / 2; d = p1 - p0
        k.box(tuple(mid + Vector((0, 0, 0.0))), (0.07, 0.07, d.length), 'iron', bev=0.015,
              rz=math.degrees(a), ry=-math.degrees(math.atan2(d.length and (p1 - p0).to_2d().length, d.z)))
        k.box(tuple(p0 + Vector((0, 0, 0.03))), (0.16, 0.12, 0.06), 'iron', bev=0.02, rz=math.degrees(a))
    k.lathe((0, 0, 0.55), [(0.12, 0), (0.3, 0.06), (0.46, 0.18), (0.54, 0.3), (0.56, 0.36), (0.5, 0.36), (0.42, 0.22), (0.1, 0.12)],
            'iron', seg=16, cap=False)
    k.lathe((0, 0, 0.88), [(0.53, -0.03), (0.6, 0), (0.6, 0.04), (0.53, 0.05)], 'iron', seg=16)
    for i in range(14):
        a = k.rng.uniform(0, 2 * math.pi); r = k.rng.uniform(0, 0.34)
        k.box((r * math.cos(a), r * math.sin(a), 0.82 + k.rng.uniform(0, 0.06)), (0.13, 0.1, 0.08), 'Ember', bev=0.02,
              rz=k.rng.uniform(0, 90), rx=k.rng.uniform(-20, 20))
    flame(k, (0, 0, 0.86), 0.26)
    k.socket('LightWarm', (0, 0, 1.4), range=9, intensity=4.0)
    return dict(category='prop', footprint=[0, 0], pivot='base centre, floor level')


def chest(k):
    W, D, H = 1.15, 0.72, 0.52
    for i in range(4):
        z = 0.06 + i * (H - 0.06) / 4
        k.box((0, 0, z + (H - 0.06) / 8), (W, D, (H - 0.06) / 4 - 0.015), 'wood', bev=0.02)
    k.box((0, 0, 0.03), (W + 0.04, D + 0.04, 0.06), 'wood', bev=0.02)
    hinge = (0, D / 2, H)
    for i in range(7):                                                                 # rounded lid planks
        a0 = math.pi * i / 7; a1 = math.pi * (i + 1) / 7
        am = (a0 + a1) / 2
        y = -math.cos(am) * D / 2; z = H + math.sin(am) * 0.3
        k.box((0, y, z), (W, D * math.pi / 2 / 7 * 0.98 + 0.01, 0.06), 'wood', bev=0.015, rx=90 - math.degrees(am), part='Lid')
    for sx in (-1, 1):                                                                 # lid end caps
        arc = [(-math.cos(math.pi * i / 10) * (D / 2 + 0.01), H + math.sin(math.pi * i / 10) * 0.31) for i in range(11)]
        k.hull([(sx * (W / 2 - dx), y, z) for dx in (0.0, 0.05) for y, z in arc], 'wood', bev=0.012, part='Lid')
    for x in (-W / 2 + 0.16, W / 2 - 0.16):                                            # iron bands body + lid
        k.box((x, -D / 2 - 0.012, H / 2), (0.1, 0.03, H), 'iron', bev=0.01)
        k.box((x, D / 2 + 0.012, H / 2), (0.1, 0.03, H), 'iron', bev=0.01)
        for i in range(8):
            a = math.pi * (i + 0.5) / 8
            k.box((x, -math.cos(a) * (D / 2 + 0.02), H + math.sin(a) * 0.32), (0.1, D * math.pi / 2 / 8 + 0.02, 0.025), 'iron', bev=0.008,
                  rx=90 - math.degrees(a), part='Lid')
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.box((sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), 0.12), (0.09, 0.09, 0.22), 'iron', bev=0.015)
    k.box((0, -D / 2 - 0.03, H - 0.06), (0.2, 0.04, 0.24), 'iron', bev=0.02)
    k.box((0, -D / 2 - 0.05, H - 0.09), (0.04, 0.01, 0.07), 'void', bev=0)
    for x in (-W / 2 + 0.16, W / 2 - 0.16):
        for z in (0.1, 0.3):
            k.box((x, -D / 2 - 0.03, z), (0.035, 0.02, 0.035), 'iron', bev=0.01)
    return dict(category='prop', footprint=[0, 0], pivot='base centre, floor level; lid hinge at the back edge',
                parts={'Lid': list(hinge)})


def barrel(k):
    Hh, n = 1.0, 16
    r = lambda z: 0.33 + 0.06 * math.sin(math.pi * z / Hh)
    for i in range(n):
        a0 = 2 * math.pi * i / n + 0.008; a1 = 2 * math.pi * (i + 1) / n - 0.008
        pts = []
        for z in [Hh * j / 6 for j in range(7)]:
            for a in (a0, a1):
                for rr in (r(z), r(z) - 0.035):
                    pts.append((rr * math.cos(a), rr * math.sin(a), z))
        bm = k.bm('Main')
        rows = []
        for j in range(7):
            z = Hh * j / 6
            rows.append([bm.verts.new((rr * math.cos(a), rr * math.sin(a), z)) for a in (a0, a1) for rr in (r(z), r(z) - 0.035)])
        for p, q in zip(rows, rows[1:]):
            for (u, v) in ((0, 1), (1, 3), (3, 2), (2, 0)):
                bm.faces.new((p[u], p[v], q[v], q[u]))
        bm.faces.new((rows[0][0], rows[0][1], rows[0][3], rows[0][2])); bm.faces.new((rows[-1][0], rows[-1][2], rows[-1][3], rows[-1][1]))
        k._finish(bm, [v for row in rows for v in row], 'wood', 0, 1)
    for z in (0.12, 0.38, Hh - 0.38, Hh - 0.12):
        rr = r(z) + 0.01
        k.lathe((0, 0, z - 0.035), [(rr - 0.02, 0), (rr + 0.012, 0), (rr + 0.012, 0.07), (rr - 0.02, 0.07)], 'iron', seg=24)
    for j in range(4):
        k.box((-0.21 + j * 0.14, 0, Hh - 0.05), (0.13, 2 * r(Hh) - 0.12, 0.05), 'wood', bev=0.012)
    return dict(category='prop', footprint=[0, 0], pivot='base centre, floor level')


def banner(k):
    rot = Matrix.Rotation(math.radians(90), 4, 'Y')
    k.cyl((-0.68, -0.06, 0.0), 0.025, 0.025, 1.36, 'iron', seg=8, bev=0, rot=rot)
    for s in (-1, 1):
        k.ico((s * 0.72, -0.06, 0.0), (0.05, 0.05, 0.05), 'gold', sub=1)
        k.box((s * 0.55, -0.03, 0.06), (0.04, 0.06, 0.14), 'iron', bev=0.01)
    bm = k.bm('Main')
    W, Hh, nx, nz = 1.0, 2.6, 10, 26
    grid = []
    for j in range(nz + 1):
        row = []
        for i in range(nx + 1):
            x = -W / 2 + W * i / nx
            v = j / nz
            z = -0.06 - Hh * v
            if j == nz: z += 0.42 * (1 - abs(x) / (W / 2))                            # swallow tail
            y = -0.08 - 0.035 * math.sin(x * 9.0 + v * 2.0) * (0.3 + v) - 0.06 * v
            row.append((x, y, z))
        grid.append(row)
    vf = [[bm.verts.new(p) for p in row] for row in grid]
    vb = [[bm.verts.new((p[0], p[1] + 0.018, p[2])) for p in row] for row in grid]
    for j in range(nz):
        for i in range(nx):
            bm.faces.new((vf[j][i], vf[j + 1][i], vf[j + 1][i + 1], vf[j][i + 1]))
            bm.faces.new((vb[j][i], vb[j][i + 1], vb[j + 1][i + 1], vb[j + 1][i]))
    for j in range(nz):
        for i in (0, nx):
            bm.faces.new((vf[j][i], vb[j][i], vb[j + 1][i], vf[j + 1][i]))
    for i in range(nx):
        bm.faces.new((vf[0][i], vf[0][i + 1], vb[0][i + 1], vb[0][i])); bm.faces.new((vf[nz][i], vb[nz][i], vb[nz][i + 1], vf[nz][i + 1]))
    k._finish(bm, [v for r in vf + vb for v in r], 'cloth', 0, 1)
    for j in range(0, nz, 2):                                                          # gold trim strips along both edges
        for i, x in ((0, -W / 2 + 0.04), (nx, W / 2 - 0.04)):
            p = Vector(grid[j][i]); q = Vector(grid[j + 2][i] if j + 2 <= nz else grid[nz][i])
            m = (p + q) / 2
            k.box((x, m.y - 0.012, m.z), (0.07, 0.012, (p - q).length * 0.98), 'gold', bev=0.004)
    k.box((0, -0.11, -0.16), (W - 0.04, 0.02, 0.08), 'gold', bev=0.006)
    bell = [(0.0, 0.0), (0.17, 0.0), (0.16, 0.04), (0.12, 0.12), (0.1, 0.26), (0.06, 0.32), (0.0, 0.33)]
    k.lathe((0, -0.16, -1.25), [(r, z) for r, z in bell], 'gold', seg=12, rot=Matrix.Diagonal((1, 0.25, 1, 1)))
    k.ico((0, -0.16, -1.27), (0.045, 0.02, 0.045), 'gold', sub=1)
    k.lathe((0, -0.16, -0.9), [(0.0, 0), (0.035, 0.0), (0.035, 0.03), (0, 0.03)], 'gold', seg=8)
    return dict(category='wallprop', footprint=[0, 0], pivot='rod centre at the wall face; hangs down; original bell sigil')


def crystal(k):
    for i in range(5):
        s = k.rng.uniform(0.25, 0.45)
        k.ico((k.rng.uniform(-0.35, 0.35), k.rng.uniform(-0.35, 0.35), s * 0.35), (s, s * 0.9, s * 0.6), 'stone', sub=1,
              jitter=s * 0.12)
    spec = [(0, 0, 1.25, 0.16, 0), (0.22, 0.1, 0.85, 0.11, 24), (-0.2, 0.12, 0.95, 0.12, -22), (0.05, -0.24, 0.7, 0.1, 30),
            (-0.12, -0.18, 0.55, 0.08, -35), (0.3, -0.15, 0.5, 0.075, 40), (-0.32, -0.05, 0.6, 0.09, -42)]
    for x, y, h, r, tilt in spec:
        R = Matrix.Rotation(math.radians(k.rng.uniform(0, 60)), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X' if x == 0 else 'Y')
        base = Vector((x, y, 0.1))
        k.cyl(tuple(base), r, r * 1.05, h, 'Crystal', seg=6, bev=0, rot=R)
        tip = base + R @ Vector((0, 0, h))
        k.cyl(tuple(tip), r * 1.05, 0.0001, r * 1.6, 'Crystal', seg=6, bev=0, rot=R)
    k.socket('LightArcane', (0, 0, 0.9), range=6, intensity=2.2)
    return dict(category='prop', footprint=[0, 0], pivot='base centre, floor level')


def sarcophagus(k):
    k.box((0, 0, 0.13), (2.7, 1.4, 0.26), 'stone', bev=0.06)
    k.box((0, 0, 0.36), (2.5, 1.22, 0.2), 'stone', bev=0.05)
    k.box((0, 0, 0.82), (2.2, 0.98, 0.72), 'stone', bev=0.06)
    for s in (-1, 1):                                                                   # recessed side panels: raised frames
        for xc in (-0.62, 0, 0.62):
            k.box((xc, s * 0.5, 0.82), (0.5, 0.04, 0.48), 'stone', bev=0.02)
            k.box((xc, s * 0.505, 0.82), (0.16, 0.04, 0.16), 'stone', bev=0.03, ry=45)
        k.box((s * 1.12, 0, 0.82), (0.05, 0.62, 0.48), 'stone', bev=0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.box((sx * 1.08, sy * 0.47, 0.82), (0.16, 0.16, 0.76), 'stone', bev=0.04)
    k.box((0, 0, 1.3), (2.42, 1.12, 0.24), 'stone', bev=0.08, part='Lid')
    k.box((0, 0, 1.47), (2.05, 0.6, 0.12), 'stone', bev=0.05, part='Lid')
    k.box((0, 0, 1.57), (1.5, 0.22, 0.09), 'stone', bev=0.04, part='Lid')
    k.box((0.55, 0, 1.6), (0.26, 0.26, 0.08), 'stone', bev=0.03, rz=45, part='Lid')
    return dict(category='prop', footprint=[1, 1], pivot='base centre, floor level', parts={'Lid': [0, 0, 1.18]})


def altar(k):
    for r, (za, zb) in enumerate(courses_between(0, 0.98)):
        for s in (-1, 1):
            run_blocks(k, -0.85, 0.85, za, zb, s * 0.45 - 0.07, s * 0.45 + 0.07, row=r + (s > 0))
        for s in (-1, 1):
            k.box((s * 0.85, 0, (za + zb) / 2), (0.16, 0.86, zb - za - 0.03), 'stone', bev=0.04)
    k.box((0, 0, 0.5), (1.6, 0.8, 0.96), 'mortar', bev=0)
    k.box((0, 0, 1.08), (2.1, 1.22, 0.2), 'stone', bev=0.07)
    k.box((0, -0.53, 0.55), (0.6, 0.06, 0.6), 'void', bev=0)
    w, apex, R, cx = arch_fn(0.3, 0.55, 1.5)
    arch_frame(k, 0.3, 0.55, 1.5, 0.16, -0.6, -0.48, n=4, sill=0.2)
    k.box((0, -0.62, 0.62), (0.12, 0.02, 0.2), 'Rune', bev=0)
    k.lathe((0, 0, 1.18), [(0.1, 0), (0.28, 0.08), (0.3, 0.14), (0.24, 0.14), (0.1, 0.06)], 'stone', seg=14)
    for i, (x, y, h) in enumerate(((-0.8, -0.35, 0.28), (-0.68, -0.4, 0.18), (0.78, -0.3, 0.32), (0.86, 0.25, 0.2), (-0.82, 0.3, 0.22))):
        k.cyl((x, y, 1.18), 0.05, 0.045, h, 'wax', seg=8, bev=0)
        k.ico((x, y, 1.18 + h + 0.05), (0.025, 0.025, 0.06), 'Flame', sub=1)
    k.socket('LightWarm', (0, -0.3, 1.7), range=5, intensity=1.6)
    return dict(category='prop', footprint=[1, 1], pivot='base centre, floor level')


def plaque(k):
    k.box((0, -0.08, 0), (1.0, 0.16, 1.4), 'stone', bev=0.06)
    k.box((0, -0.17, 0), (0.8, 0.04, 1.2), 'stone', bev=0.02)
    bell = [(0.0, 0.0), (0.32, 0.0), (0.3, 0.08), (0.22, 0.24), (0.19, 0.5), (0.11, 0.62), (0.0, 0.64)]
    k.lathe((0, -0.2, -0.38), bell, 'stone', seg=14, rot=Matrix.Diagonal((1, 0.18, 1, 1)))
    k.box((0, -0.2, 0.42), (0.6, 0.06, 0.08), 'stone', bev=0.02)
    for sx in (-1, 1):                                                                   # iron corner clamps and bolts
        for sz in (-1, 1):
            k.box((sx * 0.47, -0.12, sz * 0.67), (0.16, 0.12, 0.16), 'iron', bev=0.02)
            k.cyl((sx * 0.47, -0.17, sz * 0.67), 0.035, 0.035, 0.03, 'iron', seg=8, bev=0.008,
                  rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    return dict(category='wallprop', footprint=[0, 0], pivot='mounting point on the wall face (plaque centre)')


def trap_spike(k):
    flagstones(k, -1, 1, -1, 1, skip=lambda x, y: abs(x) < 0.66 and abs(y) < 0.66)
    k.box((0, 0, -0.06), (1.28, 1.28, 0.12), 'iron', bev=0.03)
    for i in range(4):
        for j in range(4):
            x, y = -0.45 + i * 0.3, -0.45 + j * 0.3
            k.cyl((x, y, -0.005), 0.06, 0.06, 0.012, 'void', seg=8, bev=0)
            k.cyl((x, y, -0.25), 0.045, 0.0001, 0.62, 'iron', seg=6, bev=0, part='Spikes')
    return dict(category='trap', footprint=[1, 1], pivot='cell centre, top at 0; spikes part rises 0.4 m',
                parts={'Spikes': [0, 0, 0]})


def trap_rune(k):
    flagstones(k, -1, 1, -1, 1, skip=lambda x, y: x * x + y * y < 0.9 ** 2)
    k.cyl((0, 0, -0.2), 0.9, 0.9, 0.2, 'stone', seg=24, bev=0.04)
    for i in range(40):
        a0 = 2 * math.pi * i / 40; a1 = a0 + 2 * math.pi / 40 * 0.75
        sector(k, 0.66, 0.74, a0, a1, -0.02, 0.006, 'Rune', bev=0, shrink=0)
    for i in range(8):
        a = 2 * math.pi * i / 8 + 0.2
        k.box((0.5 * math.cos(a), 0.5 * math.sin(a), 0.003), (0.09, 0.025, 0.012), 'Rune', bev=0, rz=math.degrees(a))
        k.box((0.5 * math.cos(a), 0.5 * math.sin(a), 0.003), (0.025, 0.09, 0.012), 'Rune', bev=0, rz=math.degrees(a) + 30)
    for i in range(3):
        a0 = 2 * math.pi * i / 3 + math.pi / 2; a1 = a0 + 2 * math.pi / 3
        p0 = Vector((0.36 * math.cos(a0), 0.36 * math.sin(a0), 0)); p1 = Vector((0.36 * math.cos(a1), 0.36 * math.sin(a1), 0))
        m = (p0 + p1) / 2; d = p1 - p0
        k.box((m.x, m.y, 0.003), (d.length, 0.03, 0.012), 'Rune', bev=0, rz=math.degrees(math.atan2(d.y, d.x)))
    k.socket('LightArcane', (0, 0, 0.6), range=4, intensity=1.5)
    return dict(category='trap', footprint=[1, 1], pivot='cell centre, top at 0')


def rubble(k):
    for i in range(16):
        s = k.rng.uniform(0.18, 0.55)
        r = k.rng.uniform(0, 1.0); a = k.rng.uniform(0, 2 * math.pi)
        k.box((r * math.cos(a), r * math.sin(a), s * 0.3 + (0.15 if r < 0.4 else 0)), (s, s * k.rng.uniform(0.6, 1), s * 0.65), 'stone',
              bev=0.05, rz=k.rng.uniform(0, 90), rx=k.rng.uniform(-30, 30), ry=k.rng.uniform(-30, 30))
    k.cyl((0.2, 0.3, 0.0), 0.42, 0.42, 0.7, 'stone', seg=8, bev=0.05,
          rot=Matrix.Rotation(math.radians(35), 4, 'Z') @ Matrix.Rotation(math.radians(90), 4, 'Y'))
    return dict(category='prop', footprint=[1, 1], pivot='centre, floor level')


ASSETS = {
    'FLOOR_A': (lambda k: floor_tile(k, 'A'), 'ARC-FLOOR', 1024), 'FLOOR_B': (lambda k: floor_tile(k, 'B'), 'ARC-FLOOR', 1024),
    'FLOOR_C': (lambda k: floor_tile(k, 'C'), 'ARC-FLOOR', 1024), 'FLOOR_GRATE': (floor_grate, 'PRP-GRATE', 1024),
    'FLOOR_RAISED': (floor_raised, 'ARC-FLOOR', 1024),
    'WALL_A': (lambda k: wall(k, 'A'), 'ARC-WALL', 2048), 'WALL_B': (lambda k: wall(k, 'B'), 'ARC-WALL', 2048),
    'WALL_NICHE': (wall_niche, 'PRP-NICHE', 2048), 'WALL_RUIN': (wall_ruin, 'ARC-RUIN', 2048),
    'CORNER': (lambda k: corner(k), 'ARC-CORNER', 1024), 'PILASTER': (lambda k: corner(k, True), 'ARC-END', 1024),
    'COLUMN': (column, 'ARC-COLUMN', 1024), 'ARCH': (arch, 'ARC-ARCH', 2048), 'PASSAGE': (passage, 'ARC-PASSAGE', 2048),
    'PORTAL': (portal, 'ARC-PORTAL', 2048), 'DOOR': (door, 'ARC-DOOR', 1024), 'GATE': (gate, 'ARC-GATE', 1024),
    'STAIRS': (stairs, 'ARC-STAIRS', 2048), 'DAIS': (dais, 'ARC-DAIS', 2048),
    'TORCH': (torch, 'PRP-TORCH', 512), 'BRAZIER': (brazier, 'PRP-BRAZIER', 1024), 'CHEST': (chest, 'PRP-CHEST', 1024),
    'BARREL': (barrel, 'PRP-BARREL', 1024), 'BANNER': (banner, 'PRP-BANNER', 1024), 'CRYSTAL': (crystal, 'PRP-CRYSTAL', 1024),
    'SARCOPHAGUS': (sarcophagus, 'PRP-SARCOPHAGUS', 1024), 'ALTAR': (altar, 'PRP-ALTAR', 1024), 'PLAQUE': (plaque, 'PRP-PLAQUE', 1024),
    'TRAP_SPIKE': (trap_spike, 'PRP-TRAP-SPIKE', 1024), 'TRAP_RUNE': (trap_rune, 'PRP-TRAP-RUNE', 1024), 'RUBBLE': (rubble, 'ARC-RUIN', 1024),
}


# --- scene, bake, export ----------------------------------------------------------------------------------------------
def gpu():
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA'):
        try:
            prefs.compute_device_type = kind; prefs.get_devices()
            if any(d.type == kind for d in prefs.devices):
                for d in prefs.devices: d.use = d.type == kind
                return kind
        except TypeError:
            continue
    return 'CPU'


FLAT = {'mortar': 0.08, 'void': 0.05, 'wax': 0.4}


def shrink_flat_islands(ob, mats):
    """Uniform materials (joint backing, voids, glow) need almost no texels: scale their UV faces before packing."""
    me = ob.data
    bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    names = [m.name for m in me.materials]
    for f in bm.faces:
        nm = names[f.material_index]
        k = FLAT.get(nm, 0.25 if nm.startswith('U04_') else None)
        if k is None: continue
        c = sum((l[uv].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
        for l in f.loops: l[uv].uv = c + (l[uv].uv - c) * k
    bm.to_mesh(me); bm.free()


def drop_hidden_bottoms(ob):
    """Down-facing faces on the ground and under flagstones are never visible: remove them (no wasted texels)."""
    me = ob.data
    bm = bmesh.new(); bm.from_mesh(me)
    names = [m.name for m in me.materials]
    dead = [f for f in bm.faces if f.normal.z < -0.95 and (f.calc_center_median().z < 0.02 or names[f.material_index] in ('flag', 'mortar'))]
    bmesh.ops.delete(bm, geom=dead, context='FACES_ONLY')
    bm.to_mesh(me); bm.free()


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    dev = gpu(); sc.cycles.device = 'GPU' if dev != 'CPU' else 'CPU'
    sc.cycles.samples = 24
    sc.render.bake.margin = 6
    return dev


def build(aid, res, force):
    fn, ref, default_res = ASSETS[aid]
    res = res or default_res
    out = UNITY / aid
    if (out / f'SM_{aid}.fbx').exists() and not force:
        print('SKIP', aid); return None
    t0 = time.time()
    dev = reset()
    k = Kit(aid, seed=sum(map(ord, aid)) * 7919)
    meta = fn(k)
    mats = {n: make_material(n) for n in k.mats}
    objs = {}
    for part, bm in k.bms.items():
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        me = bpy.data.meshes.new(f'SM_{aid}' if part == 'Main' else f'SM_{aid}_{part}')
        bm.to_mesh(me); bm.free()
        for n in k.mats: me.materials.append(mats[n])
        ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
        objs[part] = ob
    # one UV atlas for all parts: join, unwrap, bake, then split back by part
    for part, ob in objs.items():
        at = ob.data.attributes.new('part', 'INT', 'FACE')
        pid = list(objs).index(part)
        at.data.foreach_set('value', [pid] * len(ob.data.polygons))
    bpy.ops.object.select_all(action='DESELECT')
    main = objs['Main']
    for ob in objs.values(): ob.select_set(True)
    bpy.context.view_layer.objects.active = main
    if len(objs) > 1: bpy.ops.object.join()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=0.0005)
    bpy.ops.object.mode_set(mode='OBJECT')
    drop_hidden_bottoms(main)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.002, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    shrink_flat_islands(main, mats)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
    if os.environ.get('U04_PROBE'): return main                          # debugging hook: stop before baking
    alb = bpy.data.images.new(f'T_{aid}_BaseColor', res, res, alpha=False)
    nrm = bpy.data.images.new(f'T_{aid}_Normal', res, res, alpha=False); nrm.colorspace_settings.name = 'Non-Color'
    for m in mats.values():
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.name = 'BakeTarget'; n.image = alb
        m.node_tree.nodes.active = n
    bpy.ops.object.bake(type='EMIT', margin=6, use_clear=True)
    for m in mats.values():
        nt = m.node_tree
        nt.nodes['BakeTarget'].image = nrm
        if not m['emissive']:
            nt.links.new(nt.nodes['BakeBsdf'].outputs[0], nt.nodes['Material Output'].inputs['Surface'])
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', margin=6, use_clear=True)
    out.mkdir(parents=True, exist_ok=True)
    for img in (alb, nrm):
        img.filepath_raw = str(out / f'{img.name}.png'); img.file_format = 'PNG'; img.save()
    # collapse non-emissive slots into the baked material; emissive slots keep shared names (U04_Flame, ...)
    me = main.data
    baked = bpy.data.materials.new(f'M_{aid}')
    keep = [baked] + [m for m in me.materials if m['emissive']]
    remap = [0 if not m['emissive'] else keep.index(m) for m in me.materials]
    idx = [0] * len(me.polygons); me.polygons.foreach_get('material_index', idx)
    me.materials.clear()
    for m in keep: me.materials.append(m)
    me.polygons.foreach_set('material_index', [remap[i] for i in idx])
    # split parts back into separate objects with hinge pivots
    names = list(objs)
    parts_meta = meta.get('parts', {})
    for pid, part in enumerate(names):
        if part == 'Main': continue
        bpy.ops.object.select_all(action='DESELECT'); main.select_set(True); bpy.context.view_layer.objects.active = main
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
        vals = [0] * len(main.data.polygons); main.data.attributes['part'].data.foreach_get('value', vals)
        for p, v in zip(main.data.polygons, vals): p.select = v == pid
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='SELECTED'); bpy.ops.object.mode_set(mode='OBJECT')
        sep = [o for o in bpy.context.selected_objects if o != main][0]
        sep.name = sep.data.name = f'SM_{aid}_{part}'
        pv = Vector(parts_meta.get(part, [0, 0, 0]))
        sep.data.transform(Matrix.Translation(-pv)); sep.location = pv
    for s_i, s in enumerate(k.sockets):
        e = bpy.data.objects.new(f"SOCKET_{s['kind']}_{s_i}", None); e.location = s['pos']
        bpy.context.scene.collection.objects.link(e)
    for ob in bpy.context.scene.objects:
        if ob.type == 'MESH' and 'part' in ob.data.attributes: ob.data.attributes.remove(ob.data.attributes['part'])
    bpy.ops.object.select_all(action='SELECT')
    fbx = out / f'SM_{aid}.fbx'
    bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'MESH', 'EMPTY'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode='STRIP', embed_textures=False)
    scrub_fbx(fbx)
    BLEND.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND / f'{aid}.blend'), compress=True)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')
    meta.update(id=f'U04-CRYPT-{aid}', asset=aid, ref=ref, texture=res, tris=tris, sockets=k.sockets,
                materials=[m.name for m in keep], parts=meta.get('parts', {}), seconds=round(time.time() - t0, 1), device=dev,
                approved=False, source='tools/blender/u04_kit.py (procedural, local, 0 PLN)')
    (out / 'kit.json').write_text(json.dumps(meta, indent=1), encoding='utf-8')
    print('BUILT', aid, tris, 'tris', meta['seconds'], 's', flush=True)
    return meta


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    ids = argv[0] if argv else 'all'
    force = '--force' in argv
    res = int(argv[argv.index('--res') + 1]) if '--res' in argv else None
    ids = list(ASSETS) if ids == 'all' else ids.split(',')
    for aid in ids:
        build(aid, res, force)


if __name__ == '__main__':
    main()

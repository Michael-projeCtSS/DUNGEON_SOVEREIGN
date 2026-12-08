"""U07D · throne hall kit of the Death Sovereign (Blender 5.3, background), built on the U04 kit library.

Concept: ENV-THRONE_s1 (U06, accepted as concept): arena floor with brazier rows, a monumental staircase over several levels,
side terraces with colossal seated statues, a gothic throne screen with a niche and rose window, cold light from above,
frost. Changes from the concept: the cross on the top is replaced by the cracked Ash Bell (original lore, no religious
symbol); warm fire only at the entrance, cold ice-blue fire near the throne (palette of the Death Sovereign).

Same standard as U04 (docs/ENVIRONMENT.md): 2 m grid, levels every 1.2 m, walls 0.7 m thick on cell edges, pivots at floor
level, room side -Y in Blender = +Z in Unity, kit.json per module. Tall walls are 10 m (U04 courses up to 4.70 m, then
continued), so tall and standard walls line up where they meet.

blender -b --factory-startup --python tools/blender/u07_throne_kit.py -- <ID,ID|all> [--force] [--res 2048]
Writes Unity/.../Art/Environment/Throne/<ID>/ (FBX, BaseColor, Normal, kit.json) and .local/u07/blend/<ID>.blend.
The Cycles bake runs inside gpu_guard.heavy_job('blender_cycles') so it never overlaps another heavy GPU job.
"""
import json
import math
import os
import sys
from pathlib import Path

import bmesh  # noqa: F401  (u04_kit needs Blender's modules)
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / 'local_ai'))
os.environ.setdefault('DS_SPRINT', 'U07')
import u04_kit as K  # noqa: E402
import gpu_guard  # noqa: E402

ROOT = HERE.parents[1]
K.UNITY = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/Throne'
K.BLEND = ROOT / '.local/u07/blend'
TALL_H = 10.0
TALL_COURSES = K.COURSES + [5.24, 5.78, 6.30, 6.84, 7.38, 7.92, 8.46, 9.00, 9.70]

# name: (linear base colour, detail texture, tile, detail strength, edge highlight, ao, frost, emissive)
K.MATS.update({
    'tstone': ((0.080, 0.094, 0.115), 'stone', 1.6, 0.85, 0.34, 0.78, 0.40, False),
    'tflag': ((0.066, 0.078, 0.094), 'flag', 1.4, 0.85, 0.30, 0.80, 0.30, False),
    'statue': ((0.120, 0.138, 0.158), 'stone', 1.0, 0.75, 0.40, 0.80, 0.50, False),
    'blacksteel': ((0.026, 0.030, 0.038), 'metal', 0.7, 0.70, 0.90, 0.60, 0.0, False),
    'silver': ((0.420, 0.440, 0.470), 'metal', 0.5, 0.40, 0.50, 0.50, 0.0, False),
    'navy': ((0.022, 0.036, 0.085), 'cloth', 0.45, 0.70, 0.20, 0.65, 0.0, False),
    'bronze': ((0.150, 0.100, 0.050), 'metal', 0.6, 0.60, 0.45, 0.65, 0.20, False),
    'IceRune': ((0.30, 0.72, 1.00), None, 1, 0, 0, 0, 0, True),
    'IceFlame': ((0.42, 0.80, 1.00), None, 1, 0, 0, 0, 0, True),
    'IceGlass': ((0.10, 0.26, 0.52), None, 1, 0, 0, 0, 0, True),
})
REMAP = {'stone': 'tstone', 'flag': 'tflag', 'iron': 'blacksteel', 'gold': 'silver', 'cloth': 'navy',
         'Flame': 'IceFlame', 'Ember': 'IceRune', 'Rune': 'IceRune', 'Crystal': 'IceRune'}
THRONE_MATS = {'tstone', 'tflag', 'statue', 'blacksteel', 'silver', 'navy', 'bronze', 'IceRune', 'IceFlame', 'IceGlass'}
K.FLAT.update({'U07_IceRune': 0.25, 'U07_IceFlame': 0.25, 'U07_IceGlass': 0.25})
_u04_make_material = K.make_material


def make_material(name):
    """U04 painterly material; throne materials get frost (pale blue-white on upward faces) instead of moss, and
    emissive throne materials are named U07_* so Unity maps them to shared cold-light materials."""
    base, det, tile, dstr, edge, ao, frost, emis = K.MATS[name]
    if name not in THRONE_MATS:
        return _u04_make_material(name)
    K.MATS[name] = (base, det, tile, dstr, edge, ao, 0.0, emis)            # build the U04 graph without moss
    m = _u04_make_material(name)
    K.MATS[name] = (base, det, tile, dstr, edge, ao, frost, emis)
    if emis:
        m.name = f'U07_{name}'
        return m
    if frost > 0:
        nt = m.node_tree; N = nt.nodes; L = nt.links
        emit = N['BakeEmit']
        src = emit.inputs['Color'].links[0].from_socket
        geo = N.new('ShaderNodeNewGeometry')
        nz = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], nz.inputs[0])
        noise = N.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 2.2; noise.inputs['Detail'].default_value = 6
        tc = N.new('ShaderNodeTexCoord'); L.new(tc.outputs['Object'], noise.inputs['Vector'])
        up = N.new('ShaderNodeMath'); up.operation = 'MAXIMUM'; L.new(nz.outputs['Z'], up.inputs[0]); up.inputs[1].default_value = 0.0
        thr = N.new('ShaderNodeMapRange'); L.new(noise.outputs['Fac'], thr.inputs['Value'])
        thr.inputs['From Min'].default_value = 0.48; thr.inputs['From Max'].default_value = 0.62
        f1 = N.new('ShaderNodeMath'); f1.operation = 'MULTIPLY'; L.new(thr.outputs['Result'], f1.inputs[0]); L.new(up.outputs[0], f1.inputs[1])
        f2 = N.new('ShaderNodeMath'); f2.operation = 'MULTIPLY'; L.new(f1.outputs[0], f2.inputs[0]); f2.inputs[1].default_value = frost
        mix = N.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.clamp_result = True
        L.new(f2.outputs[0], mix.inputs['Factor']); L.new(src, mix.inputs[6]); mix.inputs[7].default_value = (0.50, 0.58, 0.66, 1)
        L.new(mix.outputs[2], emit.inputs['Color'])
    return m


K.make_material = make_material


class ThroneKit(K.Kit):
    """U04 geometry with the throne palette: every U04 material name is remapped, warm sockets become cold ones."""
    warm_to_ice = True

    def mi(self, name):
        return super().mi(REMAP.get(name, name))

    def socket(self, kind, pos, **kw):
        if self.warm_to_ice and kind == 'LightWarm':
            kind = 'LightIce'
        if kind == 'LightArcane':
            kind = 'LightIce'
        super().socket(kind, pos, **kw)


K.Kit = ThroneKit


class tall:
    """Context: U04 masonry helpers use the 10 m course list."""
    def __enter__(self):
        self.prev = K.COURSES; K.COURSES = TALL_COURSES

    def __exit__(self, *a):
        K.COURSES = self.prev


# ---------------------------------------------------------------- floors and levels
def floor_t(k, crack=0.04):
    K.flagstones(k, -1, 1, -1, 1, crack=crack)
    return dict(category='floor', footprint=[1, 1], pivot='cell centre, top at 0')


def rune_ring(k):
    """3x3 cells: arena centre with an inlaid ring of ice runes and the cracked-bell sigil (boss phase marker)."""
    K.flagstones(k, -3, 3, -3, 3, crack=0.03, skip=lambda x, y: 2.15 < math.hypot(x, y) < 2.65)
    for i in range(40):                                                         # dark stone ring with rune inlays
        a0 = 2 * math.pi * i / 40; a1 = a0 + 2 * math.pi / 40
        K.sector(k, 2.15, 2.65, a0, a1, -0.22, -0.005, 'tstone', bev=0.03)
        if i % 2 == 0:
            K.sector(k, 2.30, 2.50, a0 + 0.02, a1 - 0.02, -0.02, 0.008, 'IceRune', bev=0, shrink=0.0)
    for i in range(48):
        a = 2 * math.pi * i / 48
        k.box((1.6 * math.cos(a), 1.6 * math.sin(a), 0.004), (0.12, 0.03, 0.012), 'IceRune', bev=0, rz=math.degrees(a) + 90)
    bell = [(0.0, 0.95), (0.18, 0.9), (0.32, 0.6), (0.42, 0.05), (0.62, -0.75), (-0.62, -0.75), (-0.42, 0.05), (-0.32, 0.6), (-0.18, 0.9)]
    for p, q in zip(bell, bell[1:] + bell[:1]):                                   # bell outline, rune lines
        m = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2); d = (q[0] - p[0], q[1] - p[1])
        k.box((m[0], m[1], 0.004), (math.hypot(*d) + 0.02, 0.04, 0.012), 'IceRune', bev=0, rz=math.degrees(math.atan2(d[1], d[0])))
    crack = [(0.05, 0.85), (-0.08, 0.4), (0.1, 0.0), (-0.05, -0.4), (0.08, -0.75)]
    for p, q in zip(crack, crack[1:]):
        m = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2); d = (q[0] - p[0], q[1] - p[1])
        k.box((m[0], m[1], 0.004), (math.hypot(*d) + 0.02, 0.05, 0.012), 'IceRune', bev=0, rz=math.degrees(math.atan2(d[1], d[0])))
    for a in range(4):
        k.socket('LightIce', (2.4 * math.cos(a * math.pi / 2 + math.pi / 4), 2.4 * math.sin(a * math.pi / 2 + math.pi / 4), 0.4),
                 range=5, intensity=1.2)
    return dict(category='floor', footprint=[3, 3], pivot='centre of 3x3 cells, top at 0', phase_marker=True)


def terrace(k):
    m = K.floor_raised(k)
    m['pivot'] = 'cell centre, floor level 0, top at 1.2; stack on another TERRACE for 2.4 and 3.6'
    return m


def balustrade(k):
    t = 0.22
    k.box((0, 0, 0.09), (2.0, 0.46, 0.18), 'tstone', bev=0.04)
    k.box((0, 0, 0.24), (1.96, 0.36, 0.12), 'tstone', bev=0.03)
    for i in range(6):
        x = -0.83 + i * 0.332
        k.lathe((x, 0, 0.3), [(0.07, 0), (0.1, 0.06), (0.055, 0.2), (0.09, 0.42), (0.11, 0.5), (0.06, 0.62), (0.08, 0.68)], 'tstone', seg=8)
    k.box((0, 0, 1.03), (2.04, 0.42, 0.14), 'tstone', bev=0.05)
    k.box((0, 0, 0.94), (1.98, 0.34, 0.06), 'blacksteel', bev=0.01)
    for s in (-1, 1):
        k.box((s * 0.98, 0, 0.55), (0.24, 0.42, 1.0), 'tstone', bev=0.04)
    _ = t
    return dict(category='wall', footprint=[1, 0], pivot='edge midpoint, floor level; 1.1 m high, blocks walking')


# ---------------------------------------------------------------- tall walls and piers
def wall_tall(k):
    t = K.WALL_T / 2
    with tall():
        k.box((0, 0, TALL_H / 2), (1.96, K.WALL_T - 0.08, TALL_H - 0.1), 'mortar', bev=0)
        K.masonry(k, -1, 1, 0.0, K.COURSES[1], -t - 0.08, t + 0.08)
        K.masonry(k, -1, 1, K.COURSES[1], TALL_COURSES[-1], -t, t)
        K.cornice(k, -1, 1, 4.70, -t - 0.08, t + 0.08, h=0.18)                  # string course at the U04 wall height
        K.cornice(k, -1, 1, TALL_COURSES[-1], -t - 0.14, t + 0.14)
    return dict(category='wall', footprint=[1, 0], pivot='edge midpoint, floor level; room side +Z', height=10.0)


def wall_tall_window(k):
    t = K.WALL_T / 2
    a, zs, sill = 0.85, 6.2, 3.0
    w, apex, R, cx = K.arch_fn(a, zs, 1.5, sill)
    with tall():
        k.box((0, 0.1, TALL_H / 2), (3.96, 0.4, TALL_H - 0.1), 'mortar', bev=0)
        K.masonry(k, -2, 2, 0.0, K.COURSES[1], -t - 0.08, t + 0.08)
        K.masonry(k, -2, 2, K.COURSES[1], TALL_COURSES[-1], -t, t, (w, apex), 0.5)
        K.arch_frame(k, a, zs, 1.5, 0.5, -t - 0.08, t + 0.08, sill=sill, n=7)
        K.cornice(k, -2, 2, 4.70, -t - 0.08, t + 0.08, h=0.18)
        K.cornice(k, -2, 2, TALL_COURSES[-1], -t - 0.14, t + 0.14)
    k.box((0, 0, sill - 0.08), (2.3, K.WALL_T + 0.3, 0.16), 'tstone', bev=0.04)
    k.box((0, 0.12, (sill + apex) / 2), (2 * a + 0.1, 0.04, apex - sill + 0.1), 'IceGlass', bev=0)
    k.box((0, 0.05, (sill + apex) / 2), (0.1, 0.14, apex - sill), 'blacksteel', bev=0.02)        # mullion
    for z in (4.2, 5.4):
        k.box((0, 0.05, z), (2 * a, 0.12, 0.08), 'blacksteel', bev=0.02)
    k.socket('LightIce', (0, -1.2, 4.6), range=8, intensity=1.6)
    return dict(category='wall', footprint=[2, 0], pivot='span centre, floor level; spans 2 cell edges', height=10.0)


def pier_tall(k, end=False):
    s = 1.0 if not end else 0.92
    with tall():
        k.box((0, 0, TALL_H / 2), (s - 0.06, s - 0.06, TALL_H - 0.1), 'mortar', bev=0)
        for r, (za, zb) in enumerate(K.courses_between(0, TALL_COURSES[-1])):
            if r % 2:
                k.box((0, 0, (za + zb) / 2), (s, s, zb - za - 0.03), 'tstone', bev=0.06, rz=k.rng.uniform(-1, 1))
            else:
                for sx in (-1, 1):
                    k.box((sx * s / 4, 0, (za + zb) / 2), (s / 2 - 0.03, s, zb - za - 0.03), 'tstone', bev=0.05)
    k.box((0, 0, 0.12), (s + 0.22, s + 0.22, 0.24), 'tstone', bev=0.05)
    k.box((0, 0, 4.79), (s + 0.16, s + 0.16, 0.18), 'tstone', bev=0.05)
    k.box((0, 0, TALL_COURSES[-1] + 0.17), (s + 0.28, s + 0.28, 0.34), 'tstone', bev=0.07)
    if not end:
        k.cyl((0, 0, TALL_COURSES[-1] + 0.34), 0.32, 0.0, 1.3, 'tstone', seg=4, bev=0.03,
              rot=Matrix.Rotation(math.pi / 4, 4, 'Z'))                                        # pinnacle
    return dict(category='corner' if not end else 'pilaster', footprint=[0, 0], pivot='grid vertex, floor level', height=10.0)


def column_colossal(k):
    k.box((0, 0, 0.25), (2.2, 2.2, 0.5), 'tstone', bev=0.08)
    k.lathe((0, 0, 0.5), [(0.95, 0), (0.98, 0.12), (0.86, 0.22), (0.9, 0.36), (0.78, 0.48)], 'tstone', seg=16)
    z = 0.98
    for i in range(10):
        h = 0.76
        k.cyl((0, 0, z), 0.72, 0.71, h - 0.03, 'tstone', seg=16, bev=0.04, rot=Matrix.Rotation(math.radians(k.rng.uniform(0, 20)), 4, 'Z'))
        if i in (2, 7):
            k.cyl((0, 0, z + h - 0.12), 0.76, 0.76, 0.16, 'blacksteel', seg=16, bev=0.02)
            for j in range(16):
                a = 2 * math.pi * j / 16
                k.box((0.765 * math.cos(a), 0.765 * math.sin(a), z + h - 0.04), (0.02, 0.07, 0.07), 'IceRune', bev=0, rz=math.degrees(a))
        z += h
    k.lathe((0, 0, z), [(0.72, 0), (0.95, 0.35), (1.1, 0.5), (1.1, 0.62)], 'tstone', seg=16)
    k.box((0, 0, z + 0.78), (2.4, 2.4, 0.32), 'tstone', bev=0.08)
    return dict(category='column', footprint=[1, 1], pivot='base centre, floor level', height=round(z + 0.94, 2))


# ---------------------------------------------------------------- throne, screen, bell, statue, props
def throne(k):
    """The throne on its own four-step dais (4 x 0.3 = 1.2 m, walkable for the party); seat for a 2.5 m tall ruler."""
    for i, (w, d) in enumerate(((6.0, 6.0), (5.4, 5.4), (4.8, 4.8), (4.2, 4.2))):
        z0, z1 = i * 0.3, (i + 1) * 0.3
        k.box((0, 0, (z0 + z1) / 2 - 0.01), (w - 0.04, d - 0.04, z1 - z0 - 0.02), 'mortar', bev=0)
        K.flagstones(k, -w / 2, w / 2, -d / 2, d / 2, ztop=z1, depth=0.2)
    zt = 1.2
    sy = 0.4                                                                             # seat centre (back toward +Y)
    k.box((0, sy, zt + 0.45), (1.9, 1.3, 0.9), 'tstone', bev=0.06)                        # seat block
    k.box((0, sy - 0.1, zt + 0.93), (1.7, 1.1, 0.08), 'navy', bev=0.03)                   # cushion drape
    k.box((0, sy - 0.66, zt + 0.5), (1.5, 0.06, 0.8), 'navy', bev=0.02)
    for s in (-1, 1):                                                                    # armrests with claw ends
        k.box((s * 1.05, sy, zt + 0.75), (0.32, 1.35, 1.5), 'tstone', bev=0.06)
        k.box((s * 1.05, sy - 0.55, zt + 1.55), (0.4, 0.5, 0.14), 'blacksteel', bev=0.03)
        for j in range(3):
            k.cyl((s * 1.05 + (j - 1) * 0.1, sy - 0.85, zt + 1.48), 0.045, 0.0, 0.32, 'blacksteel', seg=6, bev=0,
                  rot=Matrix.Rotation(math.radians(70), 4, 'X'))
    back_y = sy + 0.75
    k.box((0, back_y, zt + 2.4), (2.3, 0.45, 4.8), 'tstone', bev=0.06)                    # tall back
    k.box((0, back_y - 0.24, zt + 2.6), (1.5, 0.06, 3.6), 'blacksteel', bev=0.02)
    for z in (zt + 1.6, zt + 2.6, zt + 3.6):
        k.box((0, back_y - 0.28, z), (0.5, 0.04, 0.04), 'IceRune', bev=0)
    k.box((0, back_y - 0.28, zt + 2.6), (0.04, 0.04, 2.8), 'IceRune', bev=0)
    for i, (x, h) in enumerate(((0, 2.2), (-0.62, 1.5), (0.62, 1.5), (-1.12, 1.0), (1.12, 1.0))):  # crown spikes
        k.cyl((x, back_y, zt + 4.8), 0.2, 0.0, h, 'blacksteel', seg=4, bev=0.02, rot=Matrix.Rotation(math.pi / 4, 4, 'Z'))
    k.box((0, back_y, zt + 4.85), (2.5, 0.55, 0.22), 'silver', bev=0.04)
    k.socket('LightIce', (0, -1.6, zt + 2.2), range=7, intensity=1.4)
    return dict(category='dais', footprint=[3, 3], pivot='centre of 6x6 m dais, floor level; seat top at 2.13 m, faces -Z (toward the hall)',
                seat=[0, round(zt + 0.97, 2), -sy])


def throne_screen(k):
    """14 m gothic backdrop behind the throne: central pointed niche with rose window, two towers, Ash Bell finial."""
    t = 0.9
    a, zs = 2.6, 7.0
    w, apex, R, cx = K.arch_fn(a, zs, 1.4, 0.0)
    with tall():
        K.COURSES = TALL_COURSES + [10.24, 10.78, 11.30, 11.84, 12.40]
        k.box((0, 0.25, 6.2), (13.9, 0.5, 12.3), 'mortar', bev=0)
        K.masonry(k, -7, 7, 0.0, 0.46, -t - 0.1, t)
        K.masonry(k, -7, 7, 0.46, 12.40, -t, t, (w, apex), 0.7)
        K.arch_frame(k, a, zs, 1.4, 0.7, -t - 0.1, t, n=9)
        K.cornice(k, -7, 7, 12.40, -t - 0.15, t + 0.15, h=0.35)
    k.box((0, 0.55, apex / 2), (2 * a + 0.2, 0.2, apex), 'tstone', bev=0.03)             # niche back
    k.box((0, 0.4, 9.2), (3.6, 0.06, 3.6), 'IceGlass', bev=0)                            # rose window disc (square backing)
    for i in range(12):                                                                    # radial tracery
        aa = 2 * math.pi * i / 12
        k.box((0.9 * math.cos(aa), 0.33, 9.2 + 0.9 * math.sin(aa)), (1.8, 0.1, 0.09), 'blacksteel', bev=0.01, ry=-math.degrees(aa))
    k.lathe((0, 0.33, 9.2), [(1.7, -0.06), (1.85, -0.06), (1.85, 0.06), (1.7, 0.06)], 'blacksteel', seg=24,
            rot=Matrix.Rotation(math.pi / 2, 4, 'X'))
    k.lathe((0, 0.33, 9.2), [(0.32, -0.08), (0.42, -0.08), (0.42, 0.08), (0.32, 0.08)], 'blacksteel', seg=16,
            rot=Matrix.Rotation(math.pi / 2, 4, 'X'))
    for s in (-1, 1):                                                                      # towers
        x = s * 5.6
        for r in range(9):
            z = r * 1.45
            k.cyl((x, -0.6, z), 1.15, 1.15, 1.4, 'tstone', seg=8, bev=0.05, rot=Matrix.Rotation(math.pi / 8, 4, 'Z'))
        k.cyl((x, -0.6, 13.05), 1.3, 1.3, 0.3, 'tstone', seg=8, bev=0.05, rot=Matrix.Rotation(math.pi / 8, 4, 'Z'))
        k.cyl((x, -0.6, 13.35), 0.9, 0.0, 3.2, 'blacksteel', seg=8, bev=0.03, rot=Matrix.Rotation(math.pi / 8, 4, 'Z'))
        for j in range(4):
            aa = math.pi / 4 + j * math.pi / 2
            k.cyl((x + 1.05 * math.cos(aa), -0.6 + 1.05 * math.sin(aa), 13.35), 0.16, 0.0, 1.2, 'blacksteel', seg=4, bev=0)
        for z in (3.0, 6.0, 9.0):
            k.box((x, -1.78, z), (0.35, 0.06, 1.1), 'IceGlass', bev=0)
    k.lathe((0, -0.2, 12.75), [(0.0, 0.0), (0.7, 0.0), (0.62, 0.3), (0.45, 0.9), (0.3, 1.3), (0.12, 1.45), (0.0, 1.5)], 'bronze', seg=16)
    k.box((0.05, -0.75, 13.3), (0.05, 0.04, 0.9), 'IceRune', bev=0, ry=12)                 # crack of the bell finial
    k.socket('LightIce', (0, -2.5, 9.0), range=12, intensity=2.2)
    return dict(category='wall', footprint=[7, 0], pivot='centre of a 14 m edge (7 cell edges), floor level; room side +Z', height=16.6)


def ash_bell(k):
    """The cracked Ash Bell, 3 m, hanging from a yoke on chains; the crack leaks ice-blue soul light."""
    prof = [(0.0, 0.0), (1.45, 0.0), (1.5, 0.12), (1.38, 0.35), (1.15, 0.9), (1.0, 1.7), (0.95, 2.3), (0.85, 2.7), (0.55, 2.95), (0.0, 3.0)]
    k.lathe((0, 0, 0.0), prof, 'bronze', seg=32)
    for z, r in ((0.3, 1.42), (0.55, 1.33), (2.2, 0.98)):
        k.lathe((0, 0, z), [(r, 0), (r + 0.05, 0.02), (r + 0.05, 0.08), (r, 0.1)], 'bronze', seg=32)
    pts = [(0.0, 0.25), (0.08, 0.7), (-0.06, 1.2), (0.1, 1.7), (-0.02, 2.2), (0.06, 2.6)]
    for p, q in zip(pts, pts[1:]):                                                           # crack on the front face (-Y)
        zc = (p[1] + q[1]) / 2
        rr = 1.45 - 0.22 * zc
        k.box((((p[0] + q[0]) / 2), -rr + 0.02, zc), (0.06, 0.08, q[1] - p[1] + 0.06), 'IceRune', bev=0,
              ry=-math.degrees(math.atan2(q[0] - p[0], q[1] - p[1])))
    k.box((0, 0, 3.15), (0.5, 0.5, 0.35), 'bronze', bev=0.05)
    k.box((0, 0, 3.55), (3.6, 0.5, 0.45), 'blacksteel', bev=0.05)                            # yoke
    for s in (-1, 1):
        for i in range(8):
            z = 3.9 + i * 0.32
            k.lathe((s * 1.5, 0, z), [(0.1, 0), (0.14, 0.08), (0.14, 0.22), (0.1, 0.3)], 'blacksteel', seg=8,
                    rot=Matrix.Rotation(math.pi / 2 * (i % 2), 4, 'Z'))
    k.cyl((0, 0, 0.0), 0.18, 0.18, 1.0, 'bronze', seg=10, bev=0.02)                           # clapper
    k.ico((0, 0, -0.05), (0.32, 0.32, 0.32), 'bronze', sub=2)
    k.socket('LightIce', (0, -1.8, 1.4), range=8, intensity=1.8)
    return dict(category='prop', footprint=[2, 2], pivot='bell lip centre (hang it with its pivot at the wanted height); chains reach +6.4 m')


def statue_king(k):
    """Colossal seated king of Ostrevar (stylized), 4x4 m plinth, about 7.4 m tall, sword planted between the knees."""
    k.box((0, 0, 0.6), (3.8, 3.8, 1.2), 'tstone', bev=0.08)
    k.box((0, 0, 1.3), (3.4, 3.4, 0.2), 'tstone', bev=0.05)
    k.box((0, 0.7, 2.4), (2.6, 1.8, 2.0), 'statue', bev=0.1)                                 # stone chair
    k.box((0, 1.45, 4.2), (2.6, 0.4, 3.6), 'statue', bev=0.1)
    for s in (-1, 1):
        k.hull([(s * 0.25, -1.3, 1.4), (s * 1.05, -1.3, 1.4), (s * 0.3, -1.4, 3.4), (s * 1.0, -1.4, 3.4),
                (s * 0.3, 0.3, 3.5), (s * 1.05, 0.3, 3.5), (s * 0.3, -0.9, 1.4), (s * 1.05, -0.9, 1.4)], 'statue', bev=0.08)   # shins + thighs (robe)
        k.hull([(s * 0.6, 0.1, 3.4), (s * 1.3, 0.3, 3.4), (s * 0.7, 0.4, 5.6), (s * 1.35, 0.5, 5.4), (s * 0.4, 0.9, 5.7)], 'statue', bev=0.08)
        k.ico((s * 1.25, 0.45, 5.75), (0.55, 0.5, 0.42), 'statue', sub=2)                   # shoulder
        k.hull([(s * 1.3, 0.2, 5.6), (s * 1.0, -0.6, 4.4), (s * 0.35, -0.95, 4.6), (s * 0.5, -0.7, 5.0), (s * 1.4, 0.5, 5.2)], 'statue', bev=0.06)  # arm to pommel
    k.hull([(-0.8, -0.1, 3.4), (0.8, -0.1, 3.4), (-0.95, 0.9, 3.4), (0.95, 0.9, 3.4), (-0.9, 0.2, 5.9), (0.9, 0.2, 5.9), (0, 0.9, 6.0)], 'statue', bev=0.1)
    k.hull([(-0.55, -0.1, 5.7), (0.55, -0.1, 5.7), (-0.6, 0.8, 5.8), (0.6, 0.8, 5.8), (-0.45, 0.0, 6.7), (0.45, 0.0, 6.7), (0, 0.6, 7.1)], 'statue', bev=0.08)  # hood
    k.box((0, -0.12, 6.25), (0.6, 0.06, 0.45), 'void', bev=0.02)                              # shadowed face under the hood
    for i, (x, h) in enumerate(((0, 0.7), (-0.3, 0.45), (0.3, 0.45))):
        k.cyl((x, 0.25, 6.85), 0.1, 0.0, h, 'statue', seg=4, bev=0)
    k.box((0, -1.1, 2.6), (0.22, 0.08, 2.8), 'statue', bev=0.03)                               # sword blade, point on the plinth
    k.box((0, -1.1, 4.1), (0.9, 0.16, 0.16), 'statue', bev=0.03)                               # crossguard
    k.cyl((0, -1.1, 4.15), 0.07, 0.07, 0.45, 'statue', seg=6, bev=0)
    k.ico((0, -1.1, 4.65), (0.13, 0.13, 0.13), 'statue', sub=1)
    return dict(category='prop', footprint=[2, 2], pivot='plinth centre, floor level; faces -Z in Blender = +Z (toward the hall)', height=7.4)


def brazier_ice(k):
    m = K.brazier(k)
    m['note'] = 'cold ice-blue fire of the throne (U04 brazier geometry, throne palette)'
    return m


def brazier_tall(k):
    """Floor-standing ice brazier on a 1.6 m pillar: the throne rows."""
    k.box((0, 0, 0.12), (0.9, 0.9, 0.24), 'tstone', bev=0.04)
    k.cyl((0, 0, 0.24), 0.3, 0.24, 1.3, 'tstone', seg=8, bev=0.03)
    k.box((0, 0, 1.6), (0.75, 0.75, 0.12), 'blacksteel', bev=0.02)
    k.lathe((0, 0, 1.66), [(0.2, 0), (0.42, 0.08), (0.55, 0.26), (0.58, 0.34), (0.52, 0.34), (0.42, 0.18), (0.1, 0.1)], 'blacksteel', seg=16, cap=False)
    for i in range(10):
        a = k.rng.uniform(0, 2 * math.pi); r = k.rng.uniform(0, 0.3)
        k.box((r * math.cos(a), r * math.sin(a), 1.9), (0.12, 0.09, 0.07), 'IceRune', bev=0.02, rz=k.rng.uniform(0, 90))
    K.flame(k, (0, 0, 1.95), 0.28)
    k.socket('LightIce', (0, 0, 2.6), range=9, intensity=2.6)
    return dict(category='prop', footprint=[0, 0], pivot='base centre, floor level', height=2.8)


def banner_ash(k):
    m = K.banner(k)
    for i in range(3):                                                                      # cracked-bell crest in ice runes
        k.box((0, -0.06, 1.1 - i * 0.25), (0.06, 0.012, 0.18), 'IceRune', bev=0)
    return m


def stairs_grand(k):
    """5 x 2 cells: a 10 m wide flight rising 1.2 m over 4 m toward +Z (Unity), cheek walls with stepped caps."""
    n, rise = 6, 0.2
    run = 4.0 / n
    for i in range(n):
        y_front = 2.0 - i * run
        zt = rise * (i + 1)
        k.box((0, (y_front - 0.04 - 2.0) / 2, (zt - 0.04) / 2), (9.0, y_front - 0.04 + 2.0, zt - 0.04), 'mortar', bev=0)
        xs = [-4.5]; x = -4.5 + k.rng.uniform(0.6, 1.1)
        while x < 4.1: xs.append(x); x += k.rng.uniform(0.7, 1.3)
        xs.append(4.5)
        for a, b in zip(xs, xs[1:]):
            k.box(((a + b) / 2, y_front - run / 2, zt - 0.1), (b - a - 0.03, run + 0.02, 0.18), 'flag', bev=0.05, rz=k.rng.uniform(-0.7, 0.7))
        k.box((0, y_front - 0.03, zt - 0.19), (9.0, 0.04, 0.02), 'IceRune', bev=0) if i % 2 == 0 else None
    for s in (-1, 1):
        x = s * 4.75
        for i in range(n):
            y_front = 2.0 - i * run
            zt = rise * (i + 1) + 0.55
            k.box((x, y_front - run / 2, zt / 2), (0.5, run - 0.025, zt), 'stone', bev=0.05)
            k.box((x, y_front - run / 2, zt + 0.08), (0.62, run + 0.02, 0.16), 'stone', bev=0.05)
    return dict(category='stairs', footprint=[5, 2], pivot='footprint centre, floor level; rises 1.2 m toward +Z')


def wall_tall_top(k):
    """Masonry from 4.70 to 10 m only: sits on a U04 PASSAGE or PORTAL so a standard opening fits in a tall wall."""
    t = K.WALL_T / 2
    with tall():
        k.box((0, 0, 7.35), (1.96, K.WALL_T - 0.08, 5.2), 'mortar', bev=0)
        K.masonry(k, -1, 1, 5.0, TALL_COURSES[-1], -t, t)
        K.cornice(k, -1, 1, 4.70, -t - 0.08, t + 0.08, h=0.3)
        K.cornice(k, -1, 1, TALL_COURSES[-1], -t - 0.14, t + 0.14)
    return dict(category='wall', footprint=[1, 0], pivot='edge midpoint, floor level (geometry from 4.70 m up)', height=10.0)


# ---------------------------------------------------------------- U07E: gate, bridge, Ash Bell sanctuary
def gate_grand(k):
    """5 cell edges: the outer gate of the domain, 10 m wall with a 4.4 x 7.1 m pointed opening, flanking towers, portcullis."""
    t = K.WALL_T / 2
    a, zs, Rk, f = 2.2, 4.0, 1.5, 0.6
    w, apex, R, cx = K.arch_fn(a, zs, Rk)
    th = 2 * t - 0.08
    with tall():
        for sx in (-1, 1):
            k.box((sx * (a + 0.04 + 5) / 2, 0, TALL_H / 2), (5 - a - 0.04, th, TALL_H - 0.1), 'mortar', bev=0)
        k.box((0, 0, (apex + TALL_H) / 2), (2 * a + 0.1, th, TALL_H - apex - 0.1), 'mortar', bev=0)
        zz = zs
        while zz < apex - 0.05:
            zn = min(zz + 0.3, apex); x0 = w(zz) if w(zz) is not None else 0.0
            for sx in (-1, 1):
                k.box((sx * (x0 + 0.04 + a + 0.06) / 2, 0, (zz + zn) / 2), (a + 0.02 - x0, th, zn - zz), 'mortar', bev=0)
            zz = zn
        K.masonry(k, -5, 5, 0.0, TALL_COURSES[-1], -t, t, (w, apex), f)
        K.arch_frame(k, a, zs, Rk, f, -t - 0.08, t + 0.08, n=9)
        K.cornice(k, -5, 5, TALL_COURSES[-1], -t - 0.14, t + 0.14)
    for sx in (-1, 1):                                                          # towers, proud of both faces
        x = sx * 4.35
        k.box((x, 0.15, 5.6), (1.3, K.WALL_T + 1.2, 11.2), 'tstone', bev=0.08)
        for zc in (3.0, 6.5):
            k.box((x, -t - 0.47, zc), (0.12, 0.04, 1.2), 'IceRune', bev=0)     # arrow slits glowing toward the room side
        for i in range(3):
            k.box((x - 0.45 + i * 0.45, 0.15, 11.45), (0.3, K.WALL_T + 1.2, 0.5), 'tstone', bev=0.05)
        k.socket('LightIce', (x, -t - 1.0, 3.2), range=7, intensity=1.3)
    xs = [-a + 0.15 + i * 0.29 for i in range(int((2 * a - 0.3) / 0.29) + 1)]
    for x in xs:                                                               # portcullis (part Gate, slides up)
        top = max((z for z in [zs + j * 0.02 for j in range(int((apex - zs) / 0.02) + 1)] if (w(z) or 0) >= abs(x) + 0.05), default=zs) - 0.05
        k.box((x, 0, top / 2 + 0.15), (0.07, 0.07, top - 0.3), 'blacksteel', bev=0.012, part='Gate')
        k.cyl((x, 0, 0.0), 0.0001, 0.05, 0.25, 'blacksteel', seg=4, bev=0, part='Gate', rot=Matrix.Rotation(math.pi, 4, 'X') @ Matrix.Translation((0, 0, -0.25)))
    for zz in (0.7, 1.9, 3.1, 4.3, 5.5):
        hw = w(zz) or 0.4
        k.box((0, -0.05, zz), (2 * hw - 0.14, 0.05, 0.1), 'blacksteel', bev=0.015, part='Gate')
    K.flagstones(k, -a, a, -t, t, ztop=0.0)
    return dict(category='portal', footprint=[5, 0], pivot='centre of 5 cell edges, floor level; opening 4.4 x 7.1 m; room side +Z',
                parts={'Gate': [0, 0, 0]}, height=11.7)


def bridge_span(k):
    """3 x 2 cells: 6 m wide, 4 m long bridge deck, top at 0, 1 m slab, parapets 1.0 m on both sides; chain end to end along Z."""
    K.flagstones(k, -2.6, 2.6, -2, 2, crack=0.06)
    k.box((0, 0, -0.62), (5.96, 3.98, 0.8), 'tstone', bev=0.04)
    for sx in (-1, 1):
        x = sx * 2.82
        K.run_blocks(k, x - 0.22, x + 0.22, -1.0, 1.05, -2, 2, 'tstone')
        k.box((x, 0, -1.08), (0.6, 4.0, 0.16), 'tstone', bev=0.04)
        k.box((x, 0, 1.12), (0.56, 4.0, 0.14), 'tstone', bev=0.04)
        k.box((x - sx * 0.23, 0, 0.62), (0.02, 3.9, 0.05), 'IceRune', bev=0)
    for y in (-1.0, 1.0):                                                          # ribs under the slab
        k.box((0, y, -1.15), (5.4, 0.4, 0.3), 'tstone', bev=0.05)
    k.socket('LightIce', (2.4, 0, 1.6), range=5, intensity=0.9)
    return dict(category='floor', footprint=[3, 2], pivot='deck centre, top at 0; parapets on the long edges (x = +-2.8 m)')


def bridge_pier(k):
    """Pier under a bridge joint: from -1.3 m down to -16 m, tapering, with pointed cutwaters; the chasm hides its foot."""
    z_top, z_bot = -1.3, -16.0
    k.box((0, 0, z_top - 0.2), (5.6, 1.6, 0.4), 'tstone', bev=0.06)
    n = 12
    for i in range(n):
        z1 = z_top - 0.4 - i * (z_top - 0.4 - z_bot) / n; z0 = z1 - (z_top - 0.4 - z_bot) / n
        wdt = 4.6 + 0.12 * i
        k.box((0, 0, (z0 + z1) / 2), (wdt, 1.4 + 0.06 * i, z1 - z0 - 0.03), 'tstone', bev=0.06)
        for sy in (-1, 1):
            k.box((0, sy * (0.95 + 0.03 * i), (z0 + z1) / 2), (0.9, 0.9, z1 - z0 - 0.03), 'tstone', bev=0.06, rz=45)
    k.box((0, -0.72, -3.0), (0.06, 0.03, 2.4), 'IceRune', bev=0)
    return dict(category='prop', footprint=[3, 1], pivot='top centre at floor level of the deck it carries (geometry below -1.3 m)')


def altar_ash(k):
    """2 x 1 cells: the sanctuary altar, two steps, a block with the cracked-bell relief and two cold flame bowls."""
    k.box((0, 0, 0.1), (3.8, 1.9, 0.2), 'tstone', bev=0.05)
    k.box((0, 0.1, 0.3), (3.3, 1.5, 0.2), 'tstone', bev=0.05)
    k.box((0, 0.15, 0.85), (2.6, 1.1, 0.9), 'tstone', bev=0.06)
    k.box((0, 0.15, 1.36), (2.8, 1.25, 0.12), 'tstone', bev=0.04)
    bell = [(0.0, 0.42), (0.1, 0.38), (0.16, 0.2), (0.27, -0.25), (-0.27, -0.25), (-0.16, 0.2), (-0.1, 0.38)]
    for p, q in zip(bell, bell[1:] + bell[:1]):
        m = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2); d = (q[0] - p[0], q[1] - p[1])
        k.box((m[0], -0.41, 0.85 + m[1]), (math.hypot(*d) + 0.02, 0.03, 0.035), 'IceRune', bev=0, ry=-math.degrees(math.atan2(d[1], d[0])))
    for sx in (-1, 1):
        x = sx * 1.15
        k.lathe((x, 0.15, 1.42), [(0.08, 0), (0.05, 0.12), (0.18, 0.28), (0.2, 0.34), (0.16, 0.36)], 'blacksteel', seg=12)
        k.ico((x, 0.15, 1.86), (0.14, 0.14, 0.2), 'IceFlame', sub=1)
        k.socket('LightIce', (x, 0.15, 2.1), range=5, intensity=1.0)
    return dict(category='prop', footprint=[2, 1], pivot='base centre, floor level; front (relief) toward +Z')


def bell_frame(k):
    """3 x 1 cells: gothic gallows for the Ash Bell; hang ASH_BELL with its lip 1.0 m above the floor at the frame centre."""
    for sx in (-1, 1):
        x = sx * 2.55
        k.box((x, 0, 0.3), (1.0, 1.2, 0.6), 'tstone', bev=0.06)
        k.box((x, 0, 4.2), (0.62, 0.7, 7.4), 'tstone', bev=0.06)
        k.box((x, 0, 3.0), (0.66, 0.74, 0.12), 'blacksteel', bev=0.02)
        k.box((x - sx * 0.6, 0, 7.0), (1.4, 0.4, 0.3), 'tstone', bev=0.04, ry=sx * 35)       # braces
    k.box((0, 0, 8.1), (6.0, 0.8, 0.6), 'blacksteel', bev=0.05)
    k.box((0, 0, 8.55), (6.4, 0.9, 0.3), 'tstone', bev=0.05)
    return dict(category='prop', footprint=[3, 1], pivot='base centre, floor level; bell lip at 1.0 m under the beam centre')


ASSETS = {
    'FLOOR_T': (floor_t, 'ENV-THRONE_s1', 1024),
    'FLOOR_T_CRACK': (lambda k: floor_t(k, 0.3), 'ENV-THRONE_s1', 1024),
    'FLOOR_RUNE_RING': (rune_ring, 'ENV-THRONE_s1', 2048),
    'TERRACE': (terrace, 'ENV-THRONE_s1', 1024),
    'STAIRS_T': (K.stairs, 'ENV-THRONE_s1', 2048),
    'STAIRS_GRAND': (stairs_grand, 'ENV-THRONE_s1', 2048),
    'WALL_TALL_TOP': (wall_tall_top, 'ENV-THRONE_s1', 1024),
    'BALUSTRADE': (balustrade, 'ENV-THRONE_s1', 1024),
    'WALL_TALL': (wall_tall, 'ENV-THRONE_s1', 2048),
    'WALL_TALL_WINDOW': (wall_tall_window, 'ENV-THRONE_s1', 2048),
    'CORNER_TALL': (lambda k: pier_tall(k), 'ENV-THRONE_s1', 1024),
    'PILASTER_TALL': (lambda k: pier_tall(k, True), 'ENV-THRONE_s1', 1024),
    'COLUMN_COLOSSAL': (column_colossal, 'ENV-THRONE_s1', 2048),
    'THRONE': (throne, 'DS3-REF + ENV-THRONE_s1', 2048),
    'THRONE_SCREEN': (throne_screen, 'ENV-THRONE_s1', 4096),
    'ASH_BELL': (ash_bell, 'LEG-DS lore (Ash Bell)', 2048),
    'STATUE_KING': (statue_king, 'ENV-THRONE_s1', 2048),
    'BRAZIER_ICE': (brazier_ice, 'ENV-THRONE_s1', 1024),
    'BRAZIER_TALL': (brazier_tall, 'ENV-THRONE_s1', 1024),
    'BANNER_ASH': (banner_ash, 'ENV-THRONE_s1', 1024),
    'GATE_GRAND': (gate_grand, 'ENV-GATE_s1', 4096),
    'BRIDGE_SPAN': (bridge_span, 'ENV-BRIDGE_s1_C', 2048),
    'BRIDGE_PIER': (bridge_pier, 'ENV-BRIDGE_s1_C', 2048),
    'ALTAR_ASH': (altar_ash, 'ENV-BELL_s1', 2048),
    'BELL_FRAME': (bell_frame, 'ENV-BELL_s1', 2048),
}
K.ASSETS = ASSETS


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    ids = argv[0] if argv else 'all'
    force = '--force' in argv
    res = int(argv[argv.index('--res') + 1]) if '--res' in argv else None
    ids = list(ASSETS) if ids == 'all' else ids.split(',')
    if os.environ.get('U04_PROBE'):
        for aid in ids:
            K.build(aid, res, True)
        return
    with gpu_guard.heavy_job('blender_cycles', 'u07d_throne_kit_bake', min_commit_gb=3.0, meta=dict(assets=ids)) as job:
        built = []
        for aid in ids:
            meta = K.build(aid, res, force)
            if meta:
                meta['id'] = f'U07-THRONE-{aid}'
                meta['source'] = 'tools/blender/u07_throne_kit.py on the U04 kit library (procedural, local, 0 PLN)'
                (K.UNITY / aid / 'kit.json').write_text(json.dumps(meta, indent=1), encoding='utf-8')
                built.append(aid)
        job['meta']['built'] = built


if __name__ == '__main__':
    main()

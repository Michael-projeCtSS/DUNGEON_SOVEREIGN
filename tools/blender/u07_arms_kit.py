"""U07F · rigid equipment kit: weapons, shields, helms and pauldrons for the nine U07 sets (Blender 5.3, background).

Built on the U04 kit library (same bake: one UV atlas, Cycles EMIT/NORMAL bake to BaseColor + Normal, FBX in metres).
Why procedural and not image-to-3D: the U02 Pixal3D items were rejected for quality (blobby, unreadable silhouettes);
hard-surface props read best as clean, low-poly shapes with baked detail.

Conventions (docs/EQUIPMENT.md):
- weapons and wands: grip centre at the origin, blade/shaft along +Z in Blender (= +Y in Unity), edge plane XZ;
- shields: strap centre at the origin, face toward -Y (Blender) = +Z in Unity, i.e. away from the forearm;
- helms: origin at the Head bone (top of the neck), face toward -Y (Blender) = forward +Z in Unity;
- pauldrons: modelled for the right shoulder, origin at the UpperArm bone head, dome toward +X; the left one is mirrored.

blender -b --factory-startup --python tools/blender/u07_arms_kit.py -- <ID,ID|all> [--force]
Writes Unity/.../Art/Equipment/U07/<ID>/ (SM_<ID>.fbx, T_<ID>_BaseColor/Normal.png, kit.json) inside
gpu_guard.heavy_job('blender_cycles').
"""
import json
import math
import os
import sys
from pathlib import Path

import bmesh  # noqa: F401
from mathutils import Matrix

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / 'local_ai'))
os.environ.setdefault('DS_SPRINT', 'U07')
import u04_kit as K  # noqa: E402
import gpu_guard  # noqa: E402

ROOT = HERE.parents[1]
K.UNITY = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Equipment/U07'
K.BLEND = ROOT / '.local/u07/blend_arms'
K.drop_hidden_bottoms = lambda ob: None            # items have no hidden floor-side faces

# name: (linear base colour, detail texture, tile, detail strength, edge highlight, ao, frost, emissive)
K.MATS.update({
    'steel': ((0.300, 0.310, 0.330), 'metal', 0.35, 0.45, 0.70, 0.55, 0.0, False),
    'blacksteel': ((0.026, 0.030, 0.038), 'metal', 0.35, 0.70, 0.90, 0.60, 0.0, False),
    'gravesteel': ((0.060, 0.062, 0.058), 'metal', 0.35, 0.85, 0.55, 0.70, 0.0, False),
    'rust': ((0.150, 0.070, 0.030), 'metal', 0.30, 0.90, 0.35, 0.70, 0.0, False),
    'silver': ((0.420, 0.440, 0.470), 'metal', 0.30, 0.40, 0.50, 0.50, 0.0, False),
    'leather': ((0.085, 0.048, 0.028), 'cloth', 0.25, 0.80, 0.25, 0.65, 0.0, False),
    'navy': ((0.022, 0.036, 0.085), 'cloth', 0.30, 0.70, 0.20, 0.65, 0.0, False),
    'ivory': ((0.560, 0.520, 0.430), 'stone', 0.30, 0.35, 0.40, 0.70, 0.0, False),
    'IceRune': ((0.30, 0.72, 1.00), None, 1, 0, 0, 0, 0, True),
})
K.FLAT.update({'U04_IceRune': 0.25})


# ---------------------------------------------------------------- shared parts
def grip(k, z0, z1, r=0.016, mat='leather', metal='steel'):
    k.cyl((0, 0, z0), r, r, z1 - z0, mat, seg=10, bev=0.003)
    n = max(2, int((z1 - z0) / 0.03))
    for i in range(n):                                                    # leather wrap ridges
        k.cyl((0, 0, z0 + (i + 0.5) * (z1 - z0) / n - 0.004), r + 0.002, r + 0.002, 0.008, mat, seg=10, bev=0.001)
    for z in (z0, z1 - 0.012):
        k.cyl((0, 0, z), r + 0.004, r + 0.004, 0.012, metal, seg=10, bev=0.002)


def blade(k, z0, z1, w, t, mat, tip=0.07, taper=0.75, rune=None):
    """Diamond-section blade in the XZ plane, edges along X, from z0 to a point at z1 + tip."""
    pts = [(w, 0, z0), (-w, 0, z0), (0, t, z0), (0, -t, z0),
           (w * taper, 0, z1), (-w * taper, 0, z1), (0, t * 0.8, z1), (0, -t * 0.8, z1), (0, 0, z1 + tip)]
    k.hull(pts, mat, bev=0.0015)
    if rune:                                                               # fuller with an inlaid rune line
        for s in (-1, 1):
            k.box((0, s * (t * 0.62), (z0 + z1) / 2), (0.006, 0.002, (z1 - z0) * 0.8), rune, bev=0)


def pommel(k, z, r, mat):
    k.ico((0, 0, z), (r, r, r * 1.15), mat, sub=2)


# ---------------------------------------------------------------- weapons
def sword_1h(k, m):
    grip(k, -0.085, 0.085, metal=m['metal'])
    pommel(k, -0.11, 0.028, m['trim'])
    k.box((0, 0, 0.1), (0.21, 0.034, 0.026), m['trim'], bev=0.008)
    for s in (-1, 1):
        k.ico((s * 0.11, 0, 0.1), (0.018, 0.018, 0.018), m['trim'], sub=1)
    blade(k, 0.115, 0.84, 0.026, 0.0065, m['metal'], rune=m.get('rune'))
    return dict(kind='Sword', hand='OneHand', attach='HandRight', stow='HipLeft', length=1.03)


def greatsword(k, m):
    grip(k, -0.2, 0.16, r=0.018, metal=m['metal'])
    pommel(k, -0.235, 0.034, m['trim'])
    k.box((0, 0, 0.18), (0.36, 0.045, 0.034), m['trim'], bev=0.01)
    for s in (-1, 1):
        k.box((s * 0.2, 0, 0.21), (0.04, 0.04, 0.08), m['trim'], bev=0.01, ry=s * -25)
    k.box((0, 0, 0.25), (0.05, 0.016, 0.1), m['metal'], bev=0.004)        # ricasso
    blade(k, 0.3, 1.42, 0.036, 0.008, m['metal'], tip=0.1, taper=0.8, rune=m.get('rune'))
    return dict(kind='Greatsword', hand='TwoHand', attach='HandRight', stow='BackTwoHand', length=1.76)


def axe_1h(k, m):
    k.cyl((0, 0, -0.24), 0.017, 0.015, 0.72, 'wood', seg=10, bev=0.003)
    grip(k, -0.1, 0.08, r=0.019, metal=m['metal'])
    k.box((0, 0, 0.4), (0.07, 0.046, 0.11), m['metal'], bev=0.006)       # eye
    k.hull([(0.03, 0.012, 0.37), (0.03, -0.012, 0.37), (0.03, 0.012, 0.44), (0.03, -0.012, 0.44),
            (0.17, 0.003, 0.29), (0.17, -0.003, 0.29), (0.19, 0.003, 0.52), (0.19, -0.003, 0.52)], m['metal'], bev=0.002)
    k.hull([(-0.03, 0.01, 0.38), (-0.03, -0.01, 0.38), (-0.03, 0.01, 0.43), (-0.03, -0.01, 0.43), (-0.1, 0, 0.405)], m['metal'], bev=0.002)
    pommel(k, -0.255, 0.022, m['metal'])
    return dict(kind='Axe', hand='OneHand', attach='HandRight', stow='HipRight', length=0.75)


def mace_1h(k, m):
    k.cyl((0, 0, -0.2), 0.016, 0.018, 0.58, m['metal'], seg=10, bev=0.003)
    grip(k, -0.1, 0.08, r=0.019, metal=m['trim'])
    k.ico((0, 0, 0.44), (0.045, 0.045, 0.06), m['metal'], sub=2)
    for i in range(6):
        a = i * math.pi / 3
        k.box((0.05 * math.cos(a), 0.05 * math.sin(a), 0.44), (0.05, 0.012, 0.13), m['trim'], bev=0.004, rz=math.degrees(a))
    k.cyl((0, 0, 0.5), 0.012, 0.0, 0.05, m['trim'], seg=8, bev=0)
    pommel(k, -0.215, 0.024, m['trim'])
    return dict(kind='Mace', hand='OneHand', attach='HandRight', stow='HipRight', length=0.77)


def dagger(k, m):
    grip(k, -0.045, 0.045, r=0.013, metal=m['metal'])
    pommel(k, -0.06, 0.018, m['trim'])
    k.box((0, 0, 0.055), (0.085, 0.024, 0.016), m['trim'], bev=0.005)
    blade(k, 0.063, 0.27, 0.016, 0.004, m['metal'], tip=0.05, taper=0.6, rune=m.get('rune'))
    return dict(kind='Dagger', hand='OneHand', attach='HandRight', stow='HipRight', length=0.38)


def staff(k, m):
    k.cyl((0, 0, -0.95), 0.016, 0.022, 1.85, m['shaft'], seg=10, bev=0.003)
    grip(k, -0.09, 0.09, r=0.024, metal=m['trim'])
    for z in (-0.95, 0.55, 0.75):
        k.cyl((0, 0, z), 0.027, 0.027, 0.03, m['trim'], seg=10, bev=0.003)
    for i in range(4):                                                     # claws holding the focus
        a = i * math.pi / 2 + math.pi / 4
        k.box((0.04 * math.cos(a), 0.04 * math.sin(a), 0.98), (0.014, 0.014, 0.17), m['trim'], bev=0.003,
              rz=math.degrees(a), ry=-14 * math.cos(a), rx=14 * math.sin(a))
    k.ico((0, 0, 1.0), (0.05, 0.05, 0.075), m['focus'], sub=1)
    return dict(kind='Staff', hand='TwoHand', attach='HandRight', stow='BackDiagonal', length=2.0)


def wand(k, m):
    k.cyl((0, 0, -0.08), 0.011, 0.007, 0.32, m['shaft'], seg=8, bev=0.002)
    grip(k, -0.07, 0.04, r=0.013, metal=m['trim'])
    k.cyl((0, 0, 0.23), 0.014, 0.014, 0.02, m['trim'], seg=8, bev=0.002)
    k.ico((0, 0, 0.27), (0.017, 0.017, 0.03), m['focus'], sub=1)
    return dict(kind='Wand', hand='OneHand', attach='HandRight', stow='HipRight', length=0.38)


def bow(k, m):
    """Recurve bow in the XZ plane: belly toward +X (away from the archer), string at the back (-X)."""
    grip(k, -0.07, 0.07, r=0.02, metal=m['trim'])
    pts = []
    for i in range(13):
        u = i / 12
        z = 0.07 + u * 0.62
        x = 0.06 * math.sin(u * math.pi * 0.8) - 0.09 * max(0.0, u - 0.8) / 0.2
        pts.append((x, z))
    for s in (-1, 1):
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            w = 0.03 * (1 - 0.6 * (z0 - 0.07) / 0.62)
            ang = math.degrees(math.atan2(x1 - x0, z1 - z0))
            k.box(((x0 + x1) / 2, 0, s * (z0 + z1) / 2), (0.016, w, math.hypot(x1 - x0, z1 - z0) + 0.006), m['shaft'], bev=0.002, ry=s * ang)
    tipx = pts[-1][0]
    k.box(((tipx - 0.01) / 1, 0, 0), (0.003, 0.003, 1.36), 'leather', bev=0)          # string
    return dict(kind='Bow', hand='TwoHand', attach='HandLeft', stow='BackDiagonal', length=1.4)


def crossbow(k, m):
    k.box((0, 0, 0.1), (0.045, 0.05, 0.62), m['shaft'], bev=0.008)                     # stock along +Z
    k.box((0, 0.02, -0.18), (0.05, 0.08, 0.16), m['shaft'], bev=0.01, rx=12)
    k.box((0, -0.03, 0.02), (0.012, 0.03, 0.05), m['metal'], bev=0.002)                # trigger
    k.box((0, 0, 0.4), (0.03, 0.06, 0.04), m['metal'], bev=0.005)
    for s in (-1, 1):                                                                    # steel prod
        k.box((s * 0.16, 0.01, 0.41), (0.32, 0.016, 0.03), m['metal'], bev=0.004, ry=s * 8)
    k.box((0, 0.012, 0.36), (0.6, 0.003, 0.003), 'leather', bev=0)
    k.box((0, 0.03, 0.2), (0.012, 0.012, 0.36), m['trim'], bev=0.002)                  # bolt rail
    return dict(kind='Crossbow', hand='TwoHand', attach='HandRight', stow='BackDiagonal', length=0.72)


def shield_kite(k, m):
    face = [(0.0, 0.42), (0.23, 0.36), (0.26, 0.12), (0.17, -0.25), (0.0, -0.58), (-0.17, -0.25), (-0.26, 0.12), (-0.23, 0.36)]
    pts = [(x, y, z) for x, z in face for y in (-0.05, -0.075)]
    k.hull(pts, m['face'], bev=0.004)
    for (x0, z0), (x1, z1) in zip(face, face[1:] + face[:1]):                          # rim
        k.box(((x0 + x1) / 2, -0.065, (z0 + z1) / 2), (math.hypot(x1 - x0, z1 - z0) + 0.02, 0.04, 0.022), m['metal'], bev=0.005,
              ry=-math.degrees(math.atan2(z1 - z0, x1 - x0)))
    k.ico((0, -0.08, 0.05), (0.06, 0.03, 0.06), m['trim'], sub=2)                        # boss with a sun/star of rays
    for i in range(8):
        a = i * math.pi / 4
        k.box((0.1 * math.cos(a), -0.078, 0.05 + 0.1 * math.sin(a)), (0.1, 0.01, 0.016), m['trim'], bev=0.003, ry=-math.degrees(a))
    k.box((0, 0, 0.0), (0.05, 0.1, 0.04), 'leather', bev=0.005)                         # straps at the origin
    k.box((0, -0.03, 0.18), (0.05, 0.05, 0.04), 'leather', bev=0.005)
    return dict(kind='Shield', hand='OffHand', attach='ForearmLeft', stow='BackTwoHand', length=1.0)


def shield_round(k, m):
    rot = Matrix.Rotation(math.pi / 2, 4, 'X')
    k.cyl((0, -0.05, 0), 0.34, 0.34, 0.03, m['face'], seg=28, bev=0.004, rot=rot)
    for i in range(-3, 4):                                                               # planks
        k.box((i * 0.095, -0.081, 0), (0.004, 0.003, 0.6 * math.sqrt(max(0.05, 1 - (i * 0.095 / 0.34) ** 2))), 'leather', bev=0)
    k.lathe((0, -0.05, 0), [(0.33, 0), (0.355, 0.0), (0.36, 0.02), (0.355, 0.04), (0.33, 0.04)], m['metal'], seg=28, rot=rot)
    k.ico((0, -0.085, 0), (0.07, 0.035, 0.07), m['metal'], sub=2)
    k.box((0, 0, 0), (0.05, 0.09, 0.04), 'leather', bev=0.005)
    return dict(kind='Shield', hand='OffHand', attach='ForearmLeft', stow='BackTwoHand', length=0.72)


# ---------------------------------------------------------------- armour (rigid)
def helm(k, m, crest=False, horns=False):
    prof = [(0.0, 0.31), (0.06, 0.3), (0.1, 0.27), (0.122, 0.2), (0.128, 0.12), (0.126, 0.04), (0.118, -0.04)]
    k.lathe((0, 0.01, -0.04), [(r, z + 0.04) for r, z in reversed(prof)], m['metal'], seg=24)
    k.box((0, -0.126, 0.11), (0.17, 0.02, 0.016), 'void', bev=0.002)                      # eye slit
    k.box((0, -0.13, 0.03), (0.018, 0.02, 0.14), m['trim'], bev=0.003)                    # nasal / face bar
    for i in range(4):
        k.box((0.04 * (i - 1.5), -0.124, 0.0), (0.012, 0.016, 0.04), 'void', bev=0.001)   # breaths
    k.lathe((0, 0.01, 0.17), [(0.13, 0), (0.134, 0.01), (0.13, 0.02)], m['trim'], seg=24)  # brow band
    if crest:
        k.box((0, 0.01, 0.31), (0.02, 0.2, 0.05), m['trim'], bev=0.005)
    if horns:                                                                               # swept-back spikes, no skull motifs
        for s in (-1, 1):
            k.cyl((s * 0.11, 0.03, 0.2), 0.02, 0.0, 0.16, m['trim'], seg=8, bev=0,
                  rot=Matrix.Rotation(math.radians(s * -40), 4, 'Y') @ Matrix.Rotation(math.radians(30), 4, 'X'))
    if m.get('rune'):
        k.box((0, -0.129, 0.19), (0.07, 0.004, 0.008), m['rune'], bev=0)
    return dict(kind='Helm', hand='None', attach='Head', stow='None', length=0.34)


def pauldron(k, m):
    for i in range(3):                                                                      # lames overlapping downward
        z = 0.06 - i * 0.05
        k.lathe((0.03 + i * 0.006, 0, z), [(0.0, 0.07 - i * 0.008), (0.06, 0.06 - i * 0.006), (0.1, 0.03), (0.115, 0.0)],
                m['metal'], seg=18, rot=Matrix.Rotation(math.radians(-70), 4, 'Y'))
    k.lathe((0.04, 0, 0.06), [(0.116, 0), (0.12, 0.008), (0.116, 0.016)], m['trim'], seg=18, rot=Matrix.Rotation(math.radians(-70), 4, 'Y'))
    if m.get('rune'):
        k.box((0.1, 0, 0.1), (0.004, 0.06, 0.008), m['rune'], bev=0, ry=-20)
    return dict(kind='Pauldron', hand='None', attach='UpperArmRight', stow='None', length=0.24)


# ---------------------------------------------------------------- material sets
WAR = dict(metal='steel', trim='steel', face='wood')
DAWN = dict(metal='steel', trim='gold', face='ivory')
GRAVE = dict(metal='rust', trim='gravesteel', face='wood')
ELITE = dict(metal='blacksteel', trim='silver', face='navy', rune='IceRune')
NIGHT = dict(metal='blacksteel', trim='gravesteel', rune='IceRune')
ORRERY = dict(shaft='wood', trim='gold', focus='Crystal', metal='steel')
ASH = dict(shaft='ivory', trim='gravesteel', focus='IceRune', metal='gravesteel')
VIGIL = dict(shaft='ivory', trim='gold', focus='Crystal', metal='steel')
TRACK = dict(shaft='wood', trim='leather', metal='steel')

# id: (builder, material set, sets that use it)
ITEMS = {
    'SWORD_WARDEN': (sword_1h, WAR, ['warrior_bastion']),
    'SHIELD_BASTION': (shield_round, WAR, ['warrior_bastion']),
    'AXE_WARDEN': (axe_1h, WAR, ['warrior_bastion']),
    'HELM_BASTION': (lambda k, m: helm(k, m), WAR, ['warrior_bastion']),
    'PAULDRON_BASTION': (pauldron, WAR, ['warrior_bastion']),
    'MACE_DAWN': (mace_1h, DAWN, ['paladin_dawnward']),
    'SHIELD_DAWN': (shield_kite, DAWN, ['paladin_dawnward']),
    'HELM_DAWN': (lambda k, m: helm(k, m, crest=True), DAWN, ['paladin_dawnward']),
    'PAULDRON_DAWN': (pauldron, DAWN, ['paladin_dawnward']),
    'STAFF_ORRERY': (staff, ORRERY, ['mage_orrery']),
    'WAND_VIGIL': (wand, VIGIL, ['priest_vigil']),
    'BOW_TRACKER': (bow, TRACK, ['hunter_tracker']),
    'CROSSBOW_TRACKER': (crossbow, TRACK, ['hunter_tracker']),
    'DAGGER_NIGHTGLASS': (dagger, NIGHT, ['rogue_nightglass']),
    'SWORD_GRAVESTEEL': (sword_1h, GRAVE, ['undead_warrior_gravesteel']),
    'HELM_GRAVESTEEL': (lambda k, m: helm(k, m, horns=True), GRAVE, ['undead_warrior_gravesteel']),
    'STAFF_ASHVEIL': (staff, ASH, ['undead_mage_ashveil']),
    'GREATSWORD_ELITE': (greatsword, ELITE, ['sovereign_elite_guard']),
    'HELM_ELITE': (lambda k, m: helm(k, m, crest=True, horns=True), ELITE, ['sovereign_elite_guard']),
    'PAULDRON_ELITE': (pauldron, ELITE, ['sovereign_elite_guard']),
}
K.ASSETS = {aid: ((lambda f, m: (lambda k: dict(category='prop', footprint=[0, 0], pivot='grip / socket origin', **f(k, m))))(fn, mats),
                  'U07F set ' + ','.join(sets), 1024) for aid, (fn, mats, sets) in ITEMS.items()}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    ids = argv[0] if argv and not argv[0].startswith('--') else 'all'
    force = '--force' in argv
    ids = list(ITEMS) if ids == 'all' else ids.split(',')
    if os.environ.get('U04_PROBE'):
        for aid in ids:
            K.build(aid, None, True)
        return
    with gpu_guard.heavy_job('blender_cycles', 'u07f_arms_kit_bake', min_commit_gb=3.0, meta=dict(assets=ids)) as job:
        built = []
        for aid in ids:
            meta = K.build(aid, None, force)
            if meta:
                meta['id'] = f'U07-ARM-{aid}'
                meta['sets'] = ITEMS[aid][2]
                meta['source'] = 'tools/blender/u07_arms_kit.py on the U04 kit library (procedural, local, 0 PLN)'
                (K.UNITY / aid / 'kit.json').write_text(json.dumps(meta, indent=1), encoding='utf-8')
                built.append(aid)
        job['meta']['built'] = built


if __name__ == '__main__':
    main()

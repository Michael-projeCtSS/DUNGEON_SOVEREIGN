"""U09 · Death Sovereign greatsword v2: clean hard-surface rebuild of the sword from the approved DS3-FINAL concept.

The U08 sword (TRELLIS from a crop of the concept) has holes through the blade, torn edges and a stub grip that cannot
take two hands. This rebuilds only the sword, procedurally, following the concept's design language:
broad double-edged blade with semicircular edge notches and a dark central fuller, an ornate guard plate with three
round cut-outs, side hooks, rivets and three cyan ice crystals, a two-hand grip wrapped in blue cord, gold collars and
a ring pommel. The concept's pseudo-letters on the fuller are NOT reproduced (no fake text); the fuller carries
abstract carved rune strokes instead.

Conventions (as u08_weapon_align): blade axis Blender +Z (Unity +Y), flat side facing Blender -Y (Unity +Z),
origin = MAIN grip point (upper hand, just below the guard). Empties exported with the mesh:
  Grip_Main (origin), Grip_Off (second hand, lower on the grip), Tip, Guard, Pommel.

blender -b --factory-startup --python tools/blender/u09_ds_greatsword.py -- <out_dir> [--length 2.4]
Writes <out_dir>/SM_DS_Greatsword_v2.fbx, .blend and grips.json.
"""
import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:]
OUT = Path(argv[0]).resolve()
opt = {argv[i][2:]: argv[i + 1] for i in range(1, len(argv) - 1, 2) if argv[i].startswith('--')}
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scn = bpy.context.scene

# ------------------------------------------------------------------ dimensions (metres, DS is 3.0 m tall)
GRIP_LO, GRIP_HI = -0.40, 0.10          # two-hand grip
OFF = -0.24                              # second hand
GUARD_LO, GUARD_HI = 0.10, 0.44          # guard plate / ricasso
BLADE_LO, BLADE_HI = 0.40, 1.95          # blade (overlaps the guard top)
POMMEL = -0.47


def mat(name, rgb, metal, rough, emit=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*rgb, 1)
    b.inputs['Metallic'].default_value = metal
    b.inputs['Roughness'].default_value = rough
    if emit:
        b.inputs['Emission Color'].default_value = (*emit, 1)
        b.inputs['Emission Strength'].default_value = 3.0
    return m


M = {k: mat(*v) for k, v in {
    'steel': ('M_DSG_Steel', (0.50, 0.54, 0.60), 1.0, 0.36),
    'edge': ('M_DSG_Edge', (0.80, 0.84, 0.88), 1.0, 0.18),
    'dark': ('M_DSG_DarkSteel', (0.20, 0.23, 0.28), 1.0, 0.42),
    'fuller': ('M_DSG_Fuller', (0.27, 0.29, 0.24), 0.85, 0.45),
    'gold': ('M_DSG_Silver', (0.78, 0.80, 0.84), 1.0, 0.28),     # concept recolour: gold -> silver (U07 DS3 rule)
    'wrap': ('M_DSG_Wrap', (0.10, 0.27, 0.52), 0.0, 0.55),
    'ice': ('M_DSG_Ice', (0.25, 0.75, 0.95), 0.0, 0.08, (0.2, 0.7, 1.0)),
    'rune': ('M_DSG_Rune', (0.15, 0.45, 0.65), 0.0, 0.3, (0.25, 0.75, 1.0)),
}.items()}
SLOT = list(M)


def new_obj(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    scn.collection.objects.link(o)
    for k in SLOT:
        me.materials.append(M[k])
    return o


# ------------------------------------------------------------------ blade (lofted lenticular section, notches, fuller)
L = BLADE_HI - BLADE_LO
NOTCH = [(0.10, 1, 0.046, 0.042), (0.10, -1, 0.046, 0.042), (0.27, 1, 0.040, 0.036), (0.30, -1, 0.040, 0.036),
         (0.47, 1, 0.034, 0.030), (0.50, -1, 0.034, 0.030), (0.66, 1, 0.026, 0.022)]          # (s, side, radius, depth)


def half_width(s, side):
    if s < 0.80:
        w = 0.165 + 0.020 * math.sin(math.pi * min(s / 0.6, 1.0))   # slight leaf swell
    else:
        t = (1 - s) / 0.20
        w = 0.172 * (t ** 0.85)                                       # tapering point
    for sn, sd, r, d in NOTCH:
        if sd == side:
            dz = (s - sn) * L
            if abs(dz) < r:
                w -= d * math.sqrt(1 - (dz / r) ** 2)
    return max(w, 0.0)


def thickness(s):
    return 0.030 * (1 - 0.55 * s)


def section_y(u, s):
    """Half thickness at normalised width u in [-1, 1]: lenticular with a sharpened edge and a recessed fuller."""
    T = thickness(s)
    a = abs(u)
    h = T * 0.5 * (1 - a ** 1.6)
    if a > 0.78:
        h *= 1 - 0.55 * (a - 0.78) / 0.22                             # edge bevel
    if s < 0.80:
        fade = min(1.0, (0.80 - s) / 0.05) * min(1.0, s / 0.03 + 0.4)
        f = 1 - min(1.0, max(0.0, (a - 0.38) / 0.05))                # 1 inside the fuller
        h -= T * 0.16 * f * fade
    return h


NZ, NU = 260, 37
bm = bmesh.new()
rows_top, rows_bot = [], []
for i in range(NZ + 1):
    s = (i / NZ) ** 1.0
    z = BLADE_LO + s * L
    wl, wr = half_width(s, -1), half_width(s, 1)
    top, bot = [], []
    for j in range(NU):
        u = -1 + 2 * j / (NU - 1)
        x = u * (wr if u > 0 else wl)
        if i == NZ:
            x = 0.0
        h = section_y(u, s) if i < NZ else 0.0
        if j in (0, NU - 1) or i == NZ:
            v = bm.verts.new((x, 0, z))
            top.append(v)
            bot.append(v)
        else:
            top.append(bm.verts.new((x, -h, z)))   # -Y = front face (Unity +Z)
            bot.append(bm.verts.new((x, h, z)))
    rows_top.append(top)
    rows_bot.append(bot)


def quad(vs, slot):
    vs = [v for k, v in enumerate(vs) if v not in vs[:k]]
    if len(vs) >= 3:
        f = bm.faces.new(vs)
        f.material_index = slot
        f.smooth = True


for i in range(NZ):
    s = (i + 0.5) / NZ
    for j in range(NU - 1):
        u = -1 + 2 * (j + 0.5) / (NU - 1)
        slot = SLOT.index('fuller') if abs(u) < 0.40 and s < 0.80 else SLOT.index('edge') if abs(u) > 0.80 else SLOT.index('steel')
        quad([rows_top[i][j], rows_top[i][j + 1], rows_top[i + 1][j + 1], rows_top[i + 1][j]], slot)
        quad([rows_bot[i][j + 1], rows_bot[i][j], rows_bot[i + 1][j], rows_bot[i + 1][j + 1]], slot)
# close the base of the blade (hidden inside the guard)
base = rows_top[0][1:-1] + rows_bot[0][::-1][1:-1] + [rows_top[0][0]]
quad([rows_top[0][0]] + rows_top[0][1:] + rows_bot[0][::-1][1:-1], SLOT.index('steel'))
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
blade = new_obj('Blade', bm)

# rune strokes: thin raised emissive bars in the fuller, abstract (no letters)
bm = bmesh.new()
import random
rnd = random.Random(9)
s = 0.08
while s < 0.74:
    z = BLADE_LO + s * L
    T = thickness(s)
    for face in (-1, 1):
        y = face * (T * 0.5 - T * 0.16 + 0.0004)
        n = rnd.choice([1, 2, 2, 3])
        for k in range(n):
            ang = rnd.choice([0, 0, 35, -35, 90])
            ln = rnd.uniform(0.018, 0.034)
            cx = rnd.uniform(-0.022, 0.022)
            cz = z + rnd.uniform(-0.012, 0.012)
            r = Matrix.Rotation(math.radians(ang), 3, 'Y')
            pts = [Vector((-ln / 2, 0, -0.0028)), Vector((ln / 2, 0, -0.0028)), Vector((ln / 2, 0, 0.0028)), Vector((-ln / 2, 0, 0.0028))]
            vs = [bm.verts.new(Vector((cx, y, cz)) + r @ p) for p in pts]
            f = bm.faces.new(vs if face < 0 else vs[::-1])
            f.material_index = SLOT.index('rune')
    s += rnd.uniform(0.045, 0.07)
runes = new_obj('Runes', bm)

# ------------------------------------------------------------------ guard plate (2D outline, extruded, holes, bevel)
def outline():
    """Half outline (x >= 0) from bottom centre to top centre, mirrored. Quillon hook down, side hook up."""
    h = [(0.0, GUARD_LO - 0.02), (0.10, GUARD_LO - 0.02), (0.20, GUARD_LO - 0.06), (0.255, GUARD_LO - 0.12),   # quillon hook
         (0.245, GUARD_LO - 0.04), (0.21, GUARD_LO + 0.02), (0.17, GUARD_LO + 0.06), (0.175, 0.22),
         (0.215, 0.25), (0.245, 0.31), (0.235, 0.36), (0.200, 0.33), (0.180, 0.36),            # side hook
         (0.165, GUARD_HI - 0.02), (0.150, GUARD_HI + 0.02), (0.0, GUARD_HI + 0.06)]
    return h + [(-x, z) for x, z in reversed(h[1:-1])]


bm = bmesh.new()
vs = [bm.verts.new((x, 0, z)) for x, z in outline()]
f = bm.faces.new(vs)
ext = bmesh.ops.extrude_face_region(bm, geom=[f])
TH = 0.056
bmesh.ops.translate(bm, vec=(0, TH, 0), verts=[v for v in ext['geom'] if isinstance(v, bmesh.types.BMVert)])
bmesh.ops.translate(bm, vec=(0, -TH / 2, 0), verts=bm.verts)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for fc in bm.faces:
    fc.material_index = SLOT.index('dark')
guard = new_obj('Guard', bm)
cutters = []
for k, x in enumerate((-0.085, 0.0, 0.085)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.036 if k != 1 else 0.042, depth=0.3,
                                        location=(x, 0, 0.30 if k != 1 else 0.31), rotation=(math.pi / 2, 0, 0))
    cutters.append(bpy.context.active_object)
for c in cutters:
    md = guard.modifiers.new('hole', 'BOOLEAN')
    md.object, md.operation, md.solver = c, 'DIFFERENCE', 'EXACT'
bpy.context.view_layer.objects.active = guard
for md in list(guard.modifiers):
    bpy.ops.object.modifier_apply(modifier=md.name)
for c in cutters:
    bpy.data.objects.remove(c)
bv = guard.modifiers.new('bevel', 'BEVEL')
bv.width, bv.segments, bv.limit_method, bv.angle_limit = 0.006, 3, 'ANGLE', math.radians(35)
bpy.ops.object.modifier_apply(modifier='bevel')
for p in guard.data.polygons:
    p.use_smooth = True
guard.data.set_sharp_from_angle(angle=math.radians(40)) if hasattr(guard.data, 'set_sharp_from_angle') else None


# layered relief: a smaller inner plate on both faces and a ridge running into the blade (concept: stacked plates)
for face in (-1, 1):
    bm = bmesh.new()
    inner = [(x * 0.70, 0.27 + (z - 0.27) * 0.78) for x, z in outline()]
    vs = [bm.verts.new((x, face * TH / 2, z)) for x, z in inner]
    f = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    bmesh.ops.translate(bm, vec=(0, face * 0.010, 0), verts=[v for v in ext['geom'] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for fc in bm.faces:
        fc.material_index = SLOT.index('steel')
    o = new_obj('Plate', bm)
    for k, x in enumerate((-0.085, 0.0, 0.085)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=(0.036 if k != 1 else 0.042) + 0.004, depth=0.3,
                                            location=(x, 0, 0.30 if k != 1 else 0.31), rotation=(math.pi / 2, 0, 0))
        c = bpy.context.active_object
        md = o.modifiers.new('hole', 'BOOLEAN'); md.object, md.operation, md.solver = c, 'DIFFERENCE', 'EXACT'
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=md.name)
        bpy.data.objects.remove(c)
    bv = o.modifiers.new('bevel', 'BEVEL'); bv.width, bv.segments, bv.limit_method = 0.003, 2, 'ANGLE'
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier='bevel')
    guard_extra = o
    parts_pre = globals().setdefault('parts_pre', [])
    parts_pre.append(o)

# raised silver frame around the holes and a centre spine on both faces
parts = [blade, runes, guard] + parts_pre
for face in (-1, 1):
    for k, x in enumerate((-0.085, 0.0, 0.085)):
        bpy.ops.mesh.primitive_torus_add(major_radius=(0.036 if k != 1 else 0.042) + 0.006, minor_radius=0.007,
                                         major_segments=40, minor_segments=8, location=(x, face * TH / 2, 0.30 if k != 1 else 0.31),
                                         rotation=(math.pi / 2, 0, 0))
        parts.append(bpy.context.active_object)
    for x, z in [(-0.15, 0.17), (0.15, 0.17), (-0.12, 0.40), (0.12, 0.40), (0, 0.19), (-0.06, 0.40), (0.06, 0.40)]:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=0.013, location=(x, face * TH / 2, z))
        o = bpy.context.active_object
        o.scale = (1, 0.55, 1)
        parts.append(o)
for o in parts[3 + len(parts_pre):]:
    o.data.materials.clear()
    for k in SLOT:
        o.data.materials.append(M[k])
    for p in o.data.polygons:
        p.material_index = SLOT.index('gold')
        p.use_smooth = True

# ice crystals: three elongated bipyramids leaning out of the front face (concept: lower right of the guard)
for k, (x, z, ang, ln) in enumerate([(0.16, 0.16, 118, 0.24), (0.18, 0.23, 100, 0.19), (0.17, 0.30, 82, 0.14)]):
    bm = bmesh.new()
    r = 0.022 if k == 0 else 0.018
    ring = [bm.verts.new((r * math.cos(a), r * 0.6 * math.sin(a), 0)) for a in [i * math.pi / 3 for i in range(6)]]
    tip, root = bm.verts.new((0, 0, ln)), bm.verts.new((0, 0, -0.04))
    for i in range(6):
        a, b = ring[i], ring[(i + 1) % 6]
        bm.faces.new((a, b, tip))
        bm.faces.new((b, a, root))
    for fc in bm.faces:
        fc.material_index = SLOT.index('ice')
    o = new_obj(f'Ice{k}', bm)
    # root inside the guard edge, pointing outward (+X), tilted toward the viewer (-Y) as in the concept
    o.matrix_world = Matrix.Translation((x, -0.012, z)) @ Matrix.Rotation(math.radians(ang), 4, 'Y') @ Matrix.Rotation(math.radians(16), 4, 'X')
    parts.append(o)

# ------------------------------------------------------------------ grip, wrap, collars, pommel
GR = 0.033
bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=GR, depth=GRIP_HI - GRIP_LO, location=(0, 0, (GRIP_HI + GRIP_LO) / 2))
core = bpy.context.active_object
parts.append(core)


def helix(sign):
    cu = bpy.data.curves.new('wrap', 'CURVE')
    cu.dimensions, cu.bevel_depth, cu.bevel_resolution = '3D', 0.0078, 3
    sp = cu.splines.new('POLY')
    n = 420
    sp.points.add(n - 1)
    for i in range(n):
        t = i / (n - 1)
        z = GRIP_LO + 0.02 + t * (GRIP_HI - GRIP_LO - 0.04)
        a = sign * z / 0.045 * 2 * math.pi
        sp.points[i].co = (GR * math.cos(a), GR * math.sin(a), z, 1)
    o = bpy.data.objects.new('wrap', cu)
    scn.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.convert(target='MESH')
    return bpy.context.active_object


parts += [helix(1), helix(-1)]
for z, R in [(GRIP_HI - 0.005, 0.046), (GRIP_LO + 0.005, 0.044), (GRIP_LO - 0.03, 0.040)]:
    bpy.ops.mesh.primitive_torus_add(major_radius=R - 0.012, minor_radius=0.013, major_segments=40, minor_segments=12, location=(0, 0, z))
    parts.append(bpy.context.active_object)
bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=0.048, location=(0, 0, POMMEL))
pm = bpy.context.active_object
pm.scale = (1, 1, 0.8)
parts.append(pm)
bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.022, depth=0.06, location=(0, 0, POMMEL - 0.06), rotation=(math.pi, 0, 0))
parts.append(bpy.context.active_object)
bpy.ops.mesh.primitive_torus_add(major_radius=0.034, minor_radius=0.009, major_segments=36, minor_segments=10,
                                 location=(0, 0, POMMEL - 0.12), rotation=(math.pi / 2, 0, 0))
parts.append(bpy.context.active_object)
slots = {'core': 'wrap', 'wrap': 'wrap'}
for o in parts:
    if o.name in ('Blade', 'Runes', 'Guard') or o.name.startswith('Plate') or o.name.startswith('Ice') or o.name.startswith('Torus') and o.location.z > 0.2 \
            or o.name.startswith('Sphere') and o.location.z > 0.1:
        continue
    o.data.materials.clear()
    for k in SLOT:
        o.data.materials.append(M[k])
    key = 'wrap' if (o is core or o.name.startswith('wrap')) else 'gold'
    for p in o.data.polygons:
        p.material_index = SLOT.index(key)
        p.use_smooth = True

# ------------------------------------------------------------------ join, clean, UV, empties, export
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    o.select_set(True)
bpy.context.view_layer.objects.active = blade
bpy.ops.object.convert(target='MESH')
bpy.ops.object.join()
sword = bpy.context.active_object
sword.name = 'SM_DS_Greatsword_v2'
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
# drop unused slots
used = {p.material_index for p in sword.data.polygons}
for i in reversed(range(len(sword.data.materials))):
    if i not in used:
        sword.data.materials.pop(index=i)

# one object per material, named after it (the Unity character import ignores FBX material descriptions, so the
# Unity builder assigns materials by object name); all under one root at the main grip
root = bpy.data.objects.new('SM_DS_Greatsword_v2', None)
scn.collection.objects.link(root)
me_all = sword.data
tris_all = sum(len(p.vertices) - 2 for p in me_all.polygons)
lo = Vector((min(v.co.x for v in me_all.vertices), min(v.co.y for v in me_all.vertices), min(v.co.z for v in me_all.vertices)))
hi = Vector((max(v.co.x for v in me_all.vertices), max(v.co.y for v in me_all.vertices), max(v.co.z for v in me_all.vertices)))
nverts = len(me_all.vertices)
bpy.ops.object.select_all(action='DESELECT')
sword.select_set(True)
bpy.context.view_layer.objects.active = sword
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.separate(type='MATERIAL')
bpy.ops.object.mode_set(mode='OBJECT')
pieces = [o for o in scn.objects if o.type == 'MESH']
for o in pieces:
    o.name = 'DSG_' + o.active_material.name.replace('M_DSG_', '')
    o.data.name = o.name
    o.parent = root
empties = {'Grip_Main': (0, 0, 0), 'Grip_Off': (0, 0, OFF), 'Tip': (0, 0, BLADE_HI), 'Guard': (0, 0, GUARD_LO + 0.05), 'Pommel': (0, 0, POMMEL - 0.15)}
for n, p in empties.items():
    e = bpy.data.objects.new(n, None)
    e.empty_display_size = 0.05
    e.location = p
    scn.collection.objects.link(e)
    e.parent = root

info = dict(asset='SM_DS_Greatsword_v2', tris=tris_all, verts=nverts, size_m=[round(x, 3) for x in hi - lo],
            parts=sorted(o.name for o in pieces), grips={k: list(v) for k, v in empties.items()},
            axes='blade +Z Blender = +Y Unity; flat face -Y Blender = +Z Unity; origin = main grip',
            note='procedural rebuild from DS3-FINAL concept; no fake text (abstract rune strokes)')
(OUT / 'grips.json').write_text(json.dumps(info, indent=1), encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'SM_DS_Greatsword_v2.blend'))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(OUT / 'SM_DS_Greatsword_v2.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='Z', axis_up='Y',
                         mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
print('DSG', json.dumps(info))

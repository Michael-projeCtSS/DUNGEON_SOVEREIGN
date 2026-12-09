"""U09B · Necropolis Kit (NK): procedural gothic architecture shared by the four GD boards (Blender 5.x, background).

Controlled procedural modelling for repeated construction (U09 brief §7): pointed arches and moldings swept along real arch
curves, lathed piers and balusters, groin/rib vaults, walls with real boolean openings, stairs, balconies, buttresses, a tower
with spire, bridge deck / arch / pier, banners and chains. Sculpture, reliefs and unique monuments come from TRELLIS.2 instead.

Grid: bay 8 m, sub-grid 2 m, levels 1.2 m; walls 1.2 m thick; lower order 12 m, gallery +12 m, vault springing 24 m.
Front (decorated side) faces Blender -Y = Unity +Z. Pivot at floor level on the wall centre line. UVs are world-scale box
projection (TILE metres per texture repeat), so tiling materials line up across modules. Material slots by name:
NK_Stone, NK_Trim, NK_Floor, NK_Metal, NK_Gold, NK_Glass, NK_Cloth, NK_Flame.

blender -b --factory-startup --python tools/blender/u09_kit.py -- [ID,ID|all] [--preview]
Writes Unity/.../Art/Environment/NecroKit/SM_<ID>.fbx, kit.json (dims, tris, colliders) and .local/u09/kit/<ID>.blend.
"""
import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from fbx_scrub import scrub_fbx  # noqa: E402

ROOT = HERE.parents[1]
OUT = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/NecroKit'
BLEND = ROOT / '.local/u09/kit'
PREVIEW = ROOT / '.local/u09/kit_preview'
TILE = 4.0
MATS = ['NK_Stone', 'NK_Trim', 'NK_Floor', 'NK_Metal', 'NK_Gold', 'NK_Glass', 'NK_Cloth', 'NK_Flame', 'NK_FloorDark', 'NK_Ice', 'NK_Marble']


# ---------------------------------------------------------------- basics
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    base = {'NK_Stone': (0.42, 0.42, 0.44), 'NK_Trim': (0.5, 0.5, 0.52), 'NK_Floor': (0.33, 0.33, 0.35), 'NK_Metal': (0.08, 0.08, 0.09),
            'NK_Gold': (0.7, 0.52, 0.2), 'NK_Glass': (0.4, 0.7, 1.0), 'NK_Cloth': (0.35, 0.08, 0.2), 'NK_Flame': (1.0, 0.7, 0.3),
            'NK_FloorDark': (0.15, 0.16, 0.19), 'NK_Ice': (0.6, 0.85, 1.0), 'NK_Marble': (0.85, 0.84, 0.82)}[name]
    m.diffuse_color = (*base, 1)
    return m


class Builder:
    """Accumulates geometry in one bmesh with per-face material indices."""

    def __init__(self):
        self.bm = bmesh.new()

    def mat(self, name):
        return MATS.index(name)

    def poly(self, pts, m):
        vs = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(vs)
        f.material_index = self.mat(m)
        return f

    def box(self, c, s, m='NK_Stone', bevel=0.0):
        """Axis box, centre c, size s; optional chamfer made by insetting the outline (cheap bevel)."""
        cx, cy, cz = c; sx, sy, sz = (v / 2 for v in s)
        if bevel <= 0:
            v = [Vector((cx + dx * sx, cy + dy * sy, cz + dz * sz)) for dx in (-1, 1) for dy in (-1, 1) for dz in (-1, 1)]
            vs = [self.bm.verts.new(p) for p in v]
            for ids in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
                self.bm.faces.new([vs[i] for i in ids]).material_index = self.mat(m)
            return
        tmp = bmesh.new()
        bmesh.ops.create_cube(tmp, size=1.0)
        bmesh.ops.scale(tmp, vec=Vector(s), verts=tmp.verts)
        bmesh.ops.bevel(tmp, geom=list(tmp.edges), offset=bevel, segments=1, affect='EDGES', profile=0.5)
        bmesh.ops.translate(tmp, vec=Vector(c), verts=tmp.verts)
        self.merge(tmp, m)

    def merge(self, other, m):
        mi = self.mat(m)
        vmap = {v: self.bm.verts.new(v.co) for v in other.verts}
        for f in other.faces:
            try:
                nf = self.bm.faces.new([vmap[v] for v in f.verts])
                nf.material_index = mi
            except ValueError:
                pass
        other.free()

    def lathe(self, prof, seg, c=(0, 0, 0), m='NK_Stone', cap=True, sx=1.0, sy=1.0):
        """Solid of revolution from (r, z) profile (bottom to top), around a vertical axis through c."""
        rings = []
        for r, z in prof:
            ring = [self.bm.verts.new((c[0] + r * sx * math.cos(2 * math.pi * k / seg), c[1] + r * sy * math.sin(2 * math.pi * k / seg),
                                       c[2] + z)) for k in range(seg)]
            rings.append(ring)
        mi = self.mat(m)
        for a, b in zip(rings, rings[1:]):
            for k in range(seg):
                self.bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k])).material_index = mi
        if cap:
            self.bm.faces.new(list(reversed(rings[0]))).material_index = mi
            self.bm.faces.new(rings[-1]).material_index = mi

    def sweep(self, prof, path, m='NK_Trim', normal_ref=Vector((0, -1, 0)), closed_path=False, cap=True):
        """Sweep a closed 2D profile (u along the in-plane normal, v along normal_ref) along a 3D path."""
        n = len(path)
        frames = []
        for i in range(n):
            a = path[max(i - 1, 0)] if not closed_path else path[(i - 1) % n]
            b = path[min(i + 1, n - 1)] if not closed_path else path[(i + 1) % n]
            t = (b - a).normalized()
            u = t.cross(normal_ref).normalized()
            if u.length < 1e-6:
                u = Vector((1, 0, 0))
            w = u.cross(t).normalized()
            frames.append((u, w))
        rings = [[self.bm.verts.new(p + fu * pu + fw * pv) for pu, pv in prof] for p, (fu, fw) in zip(path, frames)]
        mi = self.mat(m)
        k = len(prof)
        pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed_path else [])
        for a, b in pairs:
            for j in range(k):
                self.bm.faces.new((a[j], a[(j + 1) % k], b[(j + 1) % k], b[j])).material_index = mi
        if cap and not closed_path:
            self.bm.faces.new(list(reversed(rings[0]))).material_index = mi
            self.bm.faces.new(rings[-1]).material_index = mi

    def obj(self, name):
        me = bpy.data.meshes.new(name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me)
        self.bm.free()
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        for n in MATS:
            me.materials.append(material(n))
        return ob


def pointed_arch(span, rise_k=1.0, seg=16, y=0.0, z0=0.0, x0=0.0):
    """Pointed (two-centred) arch centre line from the left springing to the right springing in the XZ plane at depth y.
    rise_k = radius / span (1.0 equilateral, lower = flatter, 0.5 = semicircle)."""
    r = max(span * rise_k, span / 2)
    cl = Vector((x0 - span / 2 + r, y, z0))                 # centre of the left arc
    ang_apex = math.acos(max(-1.0, min(1.0, (span / 2 - r) / r)))
    left = []
    for i in range(seg + 1):
        ang = math.pi - (i / seg) * (math.pi - ang_apex)
        left.append(cl + Vector((r * math.cos(ang), 0, r * math.sin(ang))))
    right = [Vector((2 * x0 - p.x, p.y, p.z)) for p in reversed(left[:-1])]
    return left + right


def arch_height(x, span, rise_k=1.0):
    """Height of the pointed arch intrados above springing at horizontal offset x from the arch centre."""
    r = max(span * rise_k, span / 2)
    cx = -span / 2 + r if x <= 0 else span / 2 - r
    dx = x - cx
    return math.sqrt(max(r * r - dx * dx, 0.0))


def molding(w=0.35, d=0.25):
    """Closed 2D molding profile (u outward from the wall, v across): ovolo + fillet + cavetto, around a small core."""
    return [(0, -w / 2), (d * 0.4, -w / 2), (d * 0.55, -w * 0.32), (d * 0.9, -w * 0.28), (d, -w * 0.1), (d, w * 0.1),
            (d * 0.9, w * 0.28), (d * 0.55, w * 0.32), (d * 0.4, w / 2), (0, w / 2)]


def rib_profile(w=0.45, d=0.55):
    """Gothic rib: pear/almond section hanging down from the vault."""
    return [(0, -w / 2), (-d * 0.35, -w / 2), (-d * 0.7, -w * 0.3), (-d, 0), (-d * 0.7, w * 0.3), (-d * 0.35, w / 2), (0, w / 2)]


# ---------------------------------------------------------------- finishing
def finish(ob, smooth_angle=35):
    me = ob.data
    for p in me.polygons:
        p.use_smooth = True
    try:
        me.set_sharp_from_angle(angle=math.radians(smooth_angle))
    except AttributeError:
        pass
    # world-scale box projection UV
    uv = me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        n = p.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if ax == 0:
                u, v = co.y, co.z
            elif ax == 1:
                u, v = co.x, co.z
            else:
                u, v = co.x, co.y
            uv.data[li].uv = (u / TILE, v / TILE)
    # remove unused material slots (keeps FBX clean), remember names for kit.json
    idx = [p.material_index for p in me.polygons]
    used = sorted(set(idx))
    remap = {old: new for new, old in enumerate(used)}
    names = [MATS[i] for i in used]
    me.materials.clear()                       # (clears the material_index attribute in Blender 5: reassign afterwards)
    for n in names:
        me.materials.append(material(n))
    for p, i in zip(me.polygons, idx):
        p.material_index = remap[i]
    return names


def boolean_cut(target, cutter_builder):
    cut = cutter_builder.obj('cutter')
    mod = target.modifiers.new('cut', 'BOOLEAN')
    mod.operation = 'DIFFERENCE'; mod.object = cut; mod.solver = 'EXACT'
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(cut, do_unlink=True)


def arch_prism(b, span, z_spring, height_k, depth, y=0.0, x0=0.0, seg=14, m='NK_Stone'):
    """Closed prism whose front face is a pointed-arch opening (rectangle below springing + arch above)."""
    left = pointed_arch(span, height_k, seg, 0, z_spring, x0)
    outline = [Vector((x0 - span / 2, 0, -0.01))] + left + [Vector((x0 + span / 2, 0, -0.01))]
    front = [b.bm.verts.new((p.x, y - depth / 2, p.z)) for p in outline]
    back = [b.bm.verts.new((p.x, y + depth / 2, p.z)) for p in outline]
    mi = b.mat(m)
    b.bm.faces.new(front).material_index = mi
    b.bm.faces.new(list(reversed(back))).material_index = mi
    k = len(outline)
    for i in range(k):
        b.bm.faces.new((front[i], back[i], back[(i + 1) % k], front[(i + 1) % k])).material_index = mi


# ---------------------------------------------------------------- modules
def pier(b, h, c=(0, 0, 0), core=0.9, shafts=8, base=True, capital=True):
    """Clustered gothic pier: square plinth, molded base, core + attached shafts, bell capital, octagonal abacus."""
    x, y, z = c
    if base:
        b.box((x, y, z + 0.35), (3.0, 3.0, 0.7), 'NK_Trim', bevel=0.06)
        b.lathe([(1.45, 0.7), (1.45, 0.85), (1.3, 0.95), (1.25, 1.1), (1.38, 1.2), (1.2, 1.35), (1.05, 1.45)], 24, (x, y, z), 'NK_Trim')
    z0 = z + (1.45 if base else 0)
    z1 = z + h - (2.2 if capital else 0)
    b.lathe([(core, z0 - z), (core, z1 - z)], 24, (x, y, z), 'NK_Stone', cap=False)
    for k in range(shafts):
        a = 2 * math.pi * (k + 0.5) / shafts
        b.lathe([(0.24, z0 - z), (0.24, z1 - z)], 10, (x + math.cos(a) * (core + 0.06), y + math.sin(a) * (core + 0.06), z), 'NK_Trim', cap=False)
    if capital:
        zc = z1 - z
        b.lathe([(1.0, zc), (1.12, zc + 0.18), (1.04, zc + 0.3), (1.15, zc + 0.9), (1.42, zc + 1.6), (1.5, zc + 1.7)], 24, (x, y, z), 'NK_Trim')
        b.lathe([(1.68, zc + 1.7), (1.68, zc + 2.2)], 8, (x, y, z), 'NK_Trim')
        for k in range(8):   # crocket leaves on the bell (simple bent blades)
            a = 2 * math.pi * k / 8
            d = Vector((math.cos(a), math.sin(a), 0))
            p0 = Vector((x, y, z + zc + 0.6)) + d * 1.08
            b.box(tuple(p0 + d * 0.22 + Vector((0, 0, 0.55))), (0.35 if abs(d.x) > 0.5 else 0.2, 0.35 if abs(d.y) > 0.5 else 0.2, 0.9), 'NK_Gold', bevel=0.05)


def m_pier(h):
    b = Builder(); pier(b, h)
    return b, dict(size=[3.0, 3.0, h], colliders=[dict(c=[0, 0, h / 2], s=[2.2, 2.2, h])])


def wall_body(b, w, h, t, m='NK_Stone'):
    b.box((0, 0, h / 2), (w, t, h), m)
    # plinth and string course along the front (-Y) and back
    for yy in (-t / 2, t / 2):
        sgn = -1 if yy < 0 else 1
        b.sweep([(u, v) for u, v in molding(0.6, 0.22)], [Vector((-w / 2, yy, 0.45)), Vector((w / 2, yy, 0.45))], 'NK_Trim',
                normal_ref=Vector((0, 0, 1)) * sgn)
        b.sweep([(u, v) for u, v in molding(0.45, 0.25)], [Vector((-w / 2, yy, h - 0.6)), Vector((w / 2, yy, h - 0.6))], 'NK_Trim',
                normal_ref=Vector((0, 0, 1)) * sgn)


def blind_arcade(b, w, h, y, n=2, depth=0.18, z0=1.2):
    """Raised molded pointed-arch frames on the wall face (shallow relief)."""
    span = w / n - 0.8
    for i in range(n):
        x0 = -w / 2 + (i + 0.5) * w / n
        spring = h * 0.62
        arch = pointed_arch(span, 1.0, 14, y, spring, x0)
        path = [Vector((x0 - span / 2, y, z0))] + arch + [Vector((x0 + span / 2, y, z0))]
        b.sweep(molding(0.32, depth), path, 'NK_Trim', normal_ref=Vector((0, -1, 0)))


def opening_layer(b, w, h, y0, y1, span, z_bot, z_spring, rise_k=1.0, seg=14, m='NK_Stone'):
    """Wall slab between depths y0<y1 with a pointed-arch opening (no booleans): jambs, sill block, arch spandrels, soffit."""
    yc, d = (y0 + y1) / 2, y1 - y0
    jw = (w - span) / 2
    b.box((-w / 2 + jw / 2, yc, h / 2), (jw, d, h), m)
    b.box((w / 2 - jw / 2, yc, h / 2), (jw, d, h), m)
    if z_bot > 0:
        b.box((0, yc, z_bot / 2), (span, d, z_bot), m)
    arch = pointed_arch(span, rise_k, seg, 0, z_spring, 0)
    mi = b.mat(m)
    for p0, p1 in zip(arch, arch[1:]):        # spandrel strips from the arch to the top edge, front + back + soffit
        f = [b.bm.verts.new((p0.x, y0, p0.z)), b.bm.verts.new((p1.x, y0, p1.z)), b.bm.verts.new((p1.x, y0, h)), b.bm.verts.new((p0.x, y0, h))]
        k = [b.bm.verts.new((p0.x, y1, p0.z)), b.bm.verts.new((p1.x, y1, p1.z)), b.bm.verts.new((p1.x, y1, h)), b.bm.verts.new((p0.x, y1, h))]
        b.bm.faces.new((f[0], f[3], f[2], f[1])).material_index = mi
        b.bm.faces.new((k[0], k[1], k[2], k[3])).material_index = mi
        b.bm.faces.new((f[0], f[1], k[1], k[0])).material_index = mi            # soffit (faces down into the opening)
        b.bm.faces.new((f[3], k[3], k[2], f[2])).material_index = mi
    # jamb faces between z_bot and springing are the inner faces of the jamb boxes (already there)


def wall_mouldings(b, w, h, t, front_only=False, gap=0.0):
    for yy in ((-t / 2,) if front_only else (-t / 2, t / 2)):
        sgn = -1 if yy < 0 else 1
        runs = [(-w / 2, w / 2)] if gap <= 0 else [(-w / 2, -gap / 2), (gap / 2, w / 2)]
        for x0, x1 in runs:
            b.sweep(molding(0.6, 0.22), [Vector((x0, yy, 0.45)), Vector((x1, yy, 0.45))], 'NK_Trim', normal_ref=Vector((0, 0, 1)) * sgn)
        b.sweep(molding(0.45, 0.25), [Vector((-w / 2, yy, h - 0.6)), Vector((w / 2, yy, h - 0.6))], 'NK_Trim', normal_ref=Vector((0, 0, 1)) * sgn)


def arch_frame(b, span, z_bot, z_spring, y, w=0.42, d=0.28, rise_k=1.0, sgn=-1):
    arch = pointed_arch(span, rise_k, 16, y, z_spring, 0)
    b.sweep(molding(w, d), [Vector((-span / 2, y, z_bot))] + arch + [Vector((span / 2, y, z_bot))], 'NK_Trim',
            normal_ref=Vector((0, sgn, 0)))


def m_wall(kind, w=8.0, h=12.0, t=1.2):
    b = Builder()
    cols = [dict(c=[0, 0, h / 2], s=[w, t, h])]
    if kind == 'solid':
        b.box((0, 0, h / 2), (w, t, h), 'NK_Stone')
        wall_mouldings(b, w, h, t)
        blind_arcade(b, w, h, -t / 2, 2)
    elif kind == 'niche':                    # 0.8 m deep niche from the front, back layer closes it
        nd = 0.8
        opening_layer(b, w, h, -t / 2, -t / 2 + nd, 3.6, 1.2, 7.0)
        b.box((0, -t / 2 + nd + (t - nd) / 2, h / 2), (w, t - nd, h), 'NK_Stone')
        wall_mouldings(b, w, h, t)
        arch_frame(b, 3.6 + 0.45, 1.2, 7.0, -t / 2)
        b.box((0, -t / 2 + nd / 2 - 0.15, 1.2 - 0.15), (4.4, nd + 0.6, 0.3), 'NK_Trim', bevel=0.05)   # sill / ledge
    elif kind == 'window':
        span, zb, zs = 3.6, 1.8, 7.6
        opening_layer(b, w, h, -t / 2, t / 2, span, zb, zs)
        wall_mouldings(b, w, h, t)
        for yy, sg in ((-t / 2, -1), (t / 2, 1)):
            arch_frame(b, span + 0.45, zb, zs, yy, sgn=sg)
        b.box((0, 0, zb + (zs - zb) / 2 + 1.6), (0.3, 0.45, (zs - zb) + 3.2), 'NK_Trim')            # mullion
        for sx in (-0.95, 0.95):                                                                     # lancet heads
            b.sweep(molding(0.2, 0.22), pointed_arch(1.6, 1.0, 10, 0, zs - 0.9, sx), 'NK_Trim', normal_ref=Vector((0, -1, 0)))
        ring = [Vector((math.cos(a) * 0.62, 0, zs + 1.35 + math.sin(a) * 0.62)) for a in [2 * math.pi * k / 20 for k in range(20)]]
        b.sweep(molding(0.18, 0.22), ring, 'NK_Trim', normal_ref=Vector((0, -1, 0)), closed_path=True)
        glass = pointed_arch(span, 1.0, 14, 0.05, zs, 0)
        vs = [b.bm.verts.new((-span / 2, 0.05, zb))] + [b.bm.verts.new(p) for p in glass] + [b.bm.verts.new((span / 2, 0.05, zb))]
        b.bm.faces.new(vs).material_index = b.mat('NK_Glass')
        b.box((0, -t / 2 - 0.2, zb - 0.1), (4.4, 0.7, 0.25), 'NK_Trim', bevel=0.04)
    else:                                     # arcade (open bay 5.8 m) / portal (5.6 m doorway)
        span, zs = (5.8, 5.4) if kind == 'arcade' else (5.6, 4.8)
        opening_layer(b, w, h, -t / 2, t / 2, span, 0.0, zs)
        wall_mouldings(b, w, h, t, gap=span + 1.0)
        for yy, sg in ((-t / 2, -1), (t / 2, 1)):
            arch_frame(b, span + 0.5, 0.0, zs, yy, w=0.5, d=0.32, sgn=sg)
        jw = (w - span) / 2
        cols = [dict(c=[-w / 2 + jw / 2, 0, h / 2], s=[jw, t, h]), dict(c=[w / 2 - jw / 2, 0, h / 2], s=[jw, t, h]),
                dict(c=[0, 0, h - max(h - zs - span * 0.87, 0.5) / 2], s=[span, t, max(h - zs - span * 0.87, 0.5)])]
    return b, dict(size=[w, t, h], colliders=cols)


def m_vault(span=8.0, spring=0.0, rise_k=0.75, n=16, thick=0.5):
    """Quadripartite groin vault: four exact barrel cells meeting on the diagonals (groins), diagonal and wall ribs, boss."""
    b = Builder()
    half = span / 2
    mi = b.mat('NK_Stone')
    rot = [Matrix.Rotation(a, 3, 'Z') for a in (0, math.pi / 2, math.pi, -math.pi / 2)]
    for R in rot:                                   # cell along the edge y = -half (then rotated); height depends on y only
        lo = [[None] * (n + 1) for _ in range(n + 1)]
        hi = [[None] * (n + 1) for _ in range(n + 1)]
        for j in range(n + 1):                      # j: from the wall (0) to the centre (n)
            v = j / n
            y = -half * (1 - v)
            z = spring + arch_height(y, span, rise_k)
            for i in range(n + 1):
                x = (2 * i / n - 1) * half * (1 - v)
                lo[j][i] = b.bm.verts.new(R @ Vector((x, y, z)))
                hi[j][i] = b.bm.verts.new(R @ Vector((x, y, z + thick)))
        for j in range(n):
            for i in range(n):
                if j + 1 == n and True:
                    pass
                b.bm.faces.new((lo[j][i], lo[j + 1][i], lo[j + 1][i + 1], lo[j][i + 1])).material_index = mi
                b.bm.faces.new((hi[j][i], hi[j][i + 1], hi[j + 1][i + 1], hi[j + 1][i])).material_index = mi
        for i in range(n):                          # skirt on the wall edge
            b.bm.faces.new((lo[0][i], lo[0][i + 1], hi[0][i + 1], hi[0][i])).material_index = mi
    apex = spring + arch_height(0, span, rise_k)
    for sgn in (1, -1):                             # diagonal ribs along the groins
        path = []
        for k in range(2 * n + 1):
            t = -half + span * k / (2 * n)
            path.append(Vector((t, t * sgn, spring + arch_height(-abs(t), span, rise_k))))
        b.sweep(rib_profile(0.42, 0.5), path, 'NK_Trim', normal_ref=Vector((1, -sgn, 0)).normalized())
    for axis in ('x', 'y'):                         # wall ribs
        for e in (-half, half):
            path = []
            for k in range(2 * n + 1):
                t = -half + span * k / (2 * n)
                hz = spring + arch_height(t, span, rise_k)
                path.append(Vector((t, e, hz)) if axis == 'x' else Vector((e, t, hz)))
            b.sweep(rib_profile(0.55, 0.55), path, 'NK_Trim', normal_ref=Vector((0, 1, 0)) if axis == 'x' else Vector((1, 0, 0)))
    b.lathe([(0.0, -0.9), (0.55, -0.75), (0.7, -0.45), (0.6, -0.15), (0.0, 0.0)], 16, (0, 0, apex), 'NK_Gold')   # boss
    return b, dict(size=[span, span, apex + thick], colliders=[])


def k_for_rise(span, rise):
    """rise_k (= radius / span) of the pointed arch with the given span and rise (>= semicircle)."""
    r = (rise * rise + span * span / 4) / span
    return max(r, span / 2) / span


def m_vault_rect(sx=24.0, sy=8.0, rise=11.0, n=16, thick=0.6):
    """Rectangular groin vault sx (x) by sy (y) with a common crown height: pointed barrels of different curvature meet on
    the groins (four cells bounded by the diagonals), diagonal and wall ribs follow the higher of the two barrels."""
    b = Builder()
    hx, hy = sx / 2, sy / 2
    kx, ky = k_for_rise(sx, rise), k_for_rise(sy, rise)
    mi = b.mat('NK_Stone')

    def cell(edge):
        lo = [[None] * (n + 1) for _ in range(n + 1)]
        hi = [[None] * (n + 1) for _ in range(n + 1)]
        for j in range(n + 1):
            v = j / n
            for i in range(n + 1):
                u = 2 * i / n - 1
                if edge in ('-y', '+y'):
                    y = (-hy if edge == '-y' else hy) * (1 - v); x = u * hx * (1 - v)
                    z = arch_height(y, sy, ky)
                else:
                    x = (-hx if edge == '-x' else hx) * (1 - v); y = u * hy * (1 - v)
                    z = arch_height(x, sx, kx)
                lo[j][i] = b.bm.verts.new((x, y, z)); hi[j][i] = b.bm.verts.new((x, y, z + thick))
        flip = edge in ('+y', '-x')
        for j in range(n):
            for i in range(n):
                q = (lo[j][i], lo[j + 1][i], lo[j + 1][i + 1], lo[j][i + 1])
                h = (hi[j][i], hi[j][i + 1], hi[j + 1][i + 1], hi[j + 1][i])
                b.bm.faces.new(q[::-1] if flip else q).material_index = mi
                b.bm.faces.new(h[::-1] if flip else h).material_index = mi
        for i in range(n):
            f = (lo[0][i], lo[0][i + 1], hi[0][i + 1], hi[0][i])
            b.bm.faces.new(f[::-1] if flip else f).material_index = mi
    for e in ('-y', '+y', '-x', '+x'):
        cell(e)
    for sg in (1, -1):
        path = []
        for k in range(2 * n + 1):
            t = -1 + 2 * k / (2 * n)
            x, y = t * hx, t * hy * sg
            path.append(Vector((x, y, max(arch_height(-abs(x), sx, kx), arch_height(-abs(y), sy, ky)))))
        b.sweep(rib_profile(0.45, 0.5), path, 'NK_Trim', normal_ref=Vector((hy * sg, -hx, 0)).normalized())
    for axis, span, k, e0 in (('x', sx, kx, hy), ('y', sy, ky, hx)):
        for e in (-e0, e0):
            path = []
            for q in range(2 * n + 1):
                t = -span / 2 + span * q / (2 * n)
                hz = arch_height(t, span, k)
                path.append(Vector((t, e, hz)) if axis == 'x' else Vector((e, t, hz)))
            b.sweep(rib_profile(0.55, 0.55), path, 'NK_Trim', normal_ref=Vector((0, 1, 0)) if axis == 'x' else Vector((1, 0, 0)))
    b.sweep(rib_profile(0.4, 0.4), [Vector((-hx, 0, rise)), Vector((hx, 0, rise))], 'NK_Trim', normal_ref=Vector((0, 1, 0)))   # ridge rib
    b.lathe([(0.0, -1.0), (0.7, -0.85), (0.85, -0.5), (0.7, -0.15), (0.0, 0.0)], 16, (0, 0, rise), 'NK_Gold')
    return b, dict(size=[sx, sy, rise + thick], colliders=[])


def m_ribdome(R=22.0, rise=14.0, n_ribs=16, rings=18, seg=64, thick=0.8, oculus=0.0):
    """Pointed (gothic) dome on a circular plan of radius R: shell + n meridian ribs + tierceron ring + boss (or oculus ring)."""
    b = Builder()
    k = k_for_rise(2 * R, rise)
    prof_in = []
    for i in range(rings + 1):
        t = i / rings
        r = R * (1 - t)
        if oculus and r < oculus:
            r = oculus
        prof_in.append((r, arch_height(-r, 2 * R, k)))
        if oculus and r == oculus:
            break
    prof_out = [(r + thick * 0.6, z + thick) for r, z in prof_in]
    # shell: inner surface faces down/in, outer up/out
    rings_in = [[b.bm.verts.new((r * math.cos(2 * math.pi * s / seg), r * math.sin(2 * math.pi * s / seg), z)) for s in range(seg)] for r, z in prof_in]
    rings_out = [[b.bm.verts.new((r * math.cos(2 * math.pi * s / seg), r * math.sin(2 * math.pi * s / seg), z)) for s in range(seg)] for r, z in prof_out]
    mi = b.mat('NK_Stone')
    for A, B_ in zip(rings_in, rings_in[1:]):
        for s in range(seg):
            b.bm.faces.new((A[s], B_[s], B_[(s + 1) % seg], A[(s + 1) % seg])).material_index = mi
    for A, B_ in zip(rings_out, rings_out[1:]):
        for s in range(seg):
            b.bm.faces.new((A[s], A[(s + 1) % seg], B_[(s + 1) % seg], B_[s])).material_index = mi
    for s in range(seg):
        b.bm.faces.new((rings_in[0][s], rings_in[0][(s + 1) % seg], rings_out[0][(s + 1) % seg], rings_out[0][s])).material_index = mi
        b.bm.faces.new((rings_in[-1][s], rings_out[-1][s], rings_out[-1][(s + 1) % seg], rings_in[-1][(s + 1) % seg])).material_index = mi
    if not oculus:
        b.bm.faces.new(list(reversed(rings_in[-1]))).material_index = mi
    for q in range(n_ribs):                                              # meridian ribs
        a = 2 * math.pi * q / n_ribs
        d = Vector((math.cos(a), math.sin(a), 0))
        path = [d * r + Vector((0, 0, z)) for r, z in prof_in]
        b.sweep(rib_profile(0.6, 0.6), path, 'NK_Trim', normal_ref=Vector((-d.y, d.x, 0)))
    for frac in (0.0, 0.5):                                              # springing ring + tierceron ring
        r, z = prof_in[int(frac * (len(prof_in) - 1))]
        ring = [Vector((r * math.cos(2 * math.pi * s / seg), r * math.sin(2 * math.pi * s / seg), z)) for s in range(seg)]
        b.sweep(molding(0.7, 0.45), ring, 'NK_Trim', normal_ref=Vector((0, 0, 1)), closed_path=True)
    if oculus:
        r, z = prof_in[-1]
        ring = [Vector((r * math.cos(2 * math.pi * s / seg), r * math.sin(2 * math.pi * s / seg), z)) for s in range(seg)]
        b.sweep(molding(1.0, 0.6), ring, 'NK_Gold', normal_ref=Vector((0, 0, 1)), closed_path=True)
    else:
        b.lathe([(0.0, -2.2), (1.6, -1.9), (2.0, -1.1), (1.6, -0.3), (0.0, 0.0)], 24, (0, 0, rise), 'NK_Gold')
    return b, dict(size=[2 * R, 2 * R, rise + thick], colliders=[])


def baluster(b, x, y, z, h=0.8):
    b.lathe([(0.07, 0), (0.12, 0.06), (0.09, 0.14), (0.16, 0.38), (0.08, 0.6), (0.1, 0.7), (0.07, h)], 8, (x, y, z), 'NK_Trim')


def balustrade(b, length, y=0.0, z=0.0, h=1.1, post_every=4.0):
    b.box((0, y, z + 0.1), (length, 0.5, 0.2), 'NK_Trim', bevel=0.03)
    rail = molding(0.5, 0.18)
    b.box((0, y, z + h - 0.08), (length, 0.42, 0.16), 'NK_Trim', bevel=0.03)
    b.sweep([(v, u) for u, v in rail], [Vector((-length / 2, y, z + h)), Vector((length / 2, y, z + h))], 'NK_Trim', normal_ref=Vector((0, 1, 0)))
    nb = int(length / 0.42)
    for k in range(nb):
        x = -length / 2 + (k + 0.5) * length / nb
        baluster(b, x, y, z + 0.2, h - 0.36)
    for k in range(int(length / post_every) + 1):
        x = -length / 2 + k * post_every
        b.box((x, y, z + h / 2 + 0.08), (0.55, 0.6, h + 0.16), 'NK_Trim', bevel=0.04)
        b.lathe([(0.2, 0), (0.24, 0.1), (0.12, 0.3), (0.0, 0.5)], 8, (x, y, z + h + 0.16), 'NK_Gold')


def m_balustrade(length=4.0):
    b = Builder(); balustrade(b, length)
    return b, dict(size=[length, 0.6, 1.6], colliders=[dict(c=[0, 0, 0.6], s=[length, 0.5, 1.2])])


def m_stairs(width=8.0, steps=16, riser=0.3, tread=0.7):
    """Straight flight rising along +Y (towards the back = Unity -Z), cheek walls with sloped coping."""
    b = Builder()
    run = steps * tread
    for k in range(steps):
        b.box((0, -run / 2 + (k + 0.5) * tread, (k + 0.5) * riser), (width, tread, riser * (k + 1) * 0 + riser), 'NK_Floor', bevel=0.03)
        b.box((0, -run / 2 + (k + 0.5) * tread, (k) * riser / 2), (width, tread, k * riser + 0.001), 'NK_Stone')
        b.box((0, -run / 2 + k * tread + 0.04, (k + 1) * riser - 0.02), (width, 0.1, 0.06), 'NK_Trim')        # nosing
    for sx in (-1, 1):
        x = sx * (width / 2 + 0.4)
        path = [Vector((x, -run / 2 - 0.4, 1.0)), Vector((x, run / 2, steps * riser + 1.0))]
        # cheek wall as a sloped prism
        vs = [Vector((x - 0.4, -run / 2 - 0.4, 0)), Vector((x + 0.4, -run / 2 - 0.4, 0)), Vector((x + 0.4, run / 2, 0)), Vector((x - 0.4, run / 2, 0)),
              Vector((x - 0.4, -run / 2 - 0.4, 1.0)), Vector((x + 0.4, -run / 2 - 0.4, 1.0)), Vector((x + 0.4, run / 2, steps * riser + 1.0)),
              Vector((x - 0.4, run / 2, steps * riser + 1.0))]
        bv = [b.bm.verts.new(v) for v in vs]
        mi = b.mat('NK_Stone')
        for ids in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (0, 4, 7, 3), (1, 2, 6, 5)):
            b.bm.faces.new([bv[i] for i in ids]).material_index = mi
        b.sweep(molding(0.95, 0.2), path, 'NK_Trim', normal_ref=Vector((1, 0, 0)))
        b.box((x, -run / 2 - 0.4, 0.75), (1.0, 1.0, 1.5), 'NK_Trim', bevel=0.05)    # newel
    return b, dict(size=[width + 1.6, run + 0.8, steps * riser + 1.0], rise=steps * riser, run=run,
                   colliders=[dict(c=[0, 0, steps * riser / 2], s=[width, run, steps * riser], ramp=True)])


def m_floor(w=8.0, d=8.0, t=0.4):
    b = Builder()
    b.box((0, 0, -t / 2), (w, d, t), 'NK_Floor')
    return b, dict(size=[w, d, t], colliders=[dict(c=[0, 0, -t / 2], s=[w, d, t])])


def m_gallery(w=8.0, d=4.0):
    """Balcony slab at walking level 0 with corbels underneath and a balustrade on the front (-Y) edge."""
    b = Builder()
    b.box((0, 0, -0.3), (w, d, 0.6), 'NK_Floor')
    b.sweep(molding(0.6, 0.3), [Vector((-w / 2, -d / 2, -0.45)), Vector((w / 2, -d / 2, -0.45))], 'NK_Trim', normal_ref=Vector((0, 0, 1)))
    for k in range(4):
        x = -w / 2 + (k + 0.5) * w / 4
        for i, (dy, dz, sy) in enumerate(((0.0, -0.9, 1.2), (-0.6, -0.75, 0.8), (-1.1, -0.65, 0.5))):
            b.box((x, -d / 2 + 1.2 + dy, dz), (0.6, sy, 0.3 + i * 0.05), 'NK_Trim', bevel=0.03)
    balustrade(b, w, -d / 2 + 0.3, 0.0)
    return b, dict(size=[w, d, 1.6], colliders=[dict(c=[0, 0, -0.3], s=[w, d, 0.6]), dict(c=[0, -d / 2 + 0.3, 0.6], s=[w, 0.5, 1.2])])


def m_buttress(h=24.0):
    b = Builder()
    steps = [(0, 9, 3.2, 4.0), (9, 17, 2.6, 3.0), (17, h - 3, 2.0, 2.2)]
    for z0, z1, w, d in steps:
        b.box((0, -d / 2, (z0 + z1) / 2), (w, d, z1 - z0), 'NK_Stone')
        b.box((0, -d / 2 - 0.1, z1 + 0.15), (w + 0.3, d + 0.2, 0.3), 'NK_Trim', bevel=0.05)
    b.lathe([(0.75, 0), (0.75, 1.0), (0.85, 1.2), (0.0, 3.0)], 8, (0, -1.1, h - 3), 'NK_Trim')       # pinnacle
    b.lathe([(0.16, 0), (0.0, 0.6)], 6, (0, -1.1, h), 'NK_Gold')
    return b, dict(size=[3.2, 4.0, h], colliders=[dict(c=[0, -2.0, 4.5], s=[3.2, 4.0, 9])])


def m_tower(r=4.0, h=28.0, spire=18.0):
    b = Builder()
    b.lathe([(r + 0.6, 0), (r + 0.6, 1.2), (r, 1.6), (r, h), (r + 0.5, h + 0.3), (r + 0.5, h + 0.9), (r * 0.82, h + 1.1)], 8, (0, 0, 0), 'NK_Stone')
    b.lathe([(r * 0.82, h + 1.1), (r * 0.12, h + 1.1 + spire), (0.0, h + 1.4 + spire)], 8, (0, 0, 0), 'NK_Metal')
    for k in range(8):   # corner pinnacles and blind lancets
        a = 2 * math.pi * (k + 0.5) / 8
        p = Vector((math.cos(a), math.sin(a), 0))
        b.lathe([(0.45, 0), (0.45, 2.0), (0.0, 4.5)], 6, tuple(p * (r + 0.1) + Vector((0, 0, h + 0.9))), 'NK_Trim')
        a2 = 2 * math.pi * k / 8
        q = Vector((math.cos(a2), math.sin(a2), 0)) * (r * math.cos(math.pi / 8) + 0.02)
        arch = pointed_arch(1.6, 1.0, 10, 0, h - 6, 0)
        rot = Matrix.Rotation(a2 + math.pi / 2, 3, 'Z')
        path = [rot @ Vector((-0.8, 0, h - 12)) + q] + [rot @ p2 + q for p2 in arch] + [rot @ Vector((0.8, 0, h - 12)) + q]
        b.sweep(molding(0.25, 0.2), path, 'NK_Trim', normal_ref=rot @ Vector((0, -1, 0)))
    b.lathe([(0.25, 0), (0.0, 1.5)], 6, (0, 0, h + 1.4 + spire), 'NK_Gold')
    return b, dict(size=[2 * r + 1.2, 2 * r + 1.2, h + spire + 3], colliders=[dict(c=[0, 0, h / 2], s=[2 * r, 2 * r, h])])


def m_bridge_deck(length=8.0, width=16.0, t=1.2):
    b = Builder()
    b.box((0, 0, -t / 2), (width, length, t), 'NK_Floor')
    for sx in (-1, 1):
        x = sx * (width / 2 - 0.4)
        b.box((x, 0, 0.55), (0.8, length, 1.1), 'NK_Stone')                 # parapet wall
        for k in range(2):                                                   # recessed relief frames (outer side)
            y = -length / 2 + (k + 0.5) * length / 2
            b.box((x + sx * 0.41, y, 0.55), (0.05, length / 2 - 0.6, 0.7), 'NK_Trim')
        b.sweep(molding(1.0, 0.2), [Vector((x, -length / 2, 1.1)), Vector((x, length / 2, 1.1))], 'NK_Trim', normal_ref=Vector((1, 0, 0)))
        b.box((x, -length / 2 + 0.45, 0.8), (1.1, 0.9, 1.6), 'NK_Trim', bevel=0.05)   # post
        b.sweep(molding(1.0, 0.35), [Vector((sx * width / 2, -length / 2, -t - 0.1)), Vector((sx * width / 2, length / 2, -t - 0.1))], 'NK_Trim',
                normal_ref=Vector((0, 0, sx)))
    return b, dict(size=[width, length, t + 1.6], colliders=[dict(c=[0, 0, -t / 2], s=[width, length, t]),
                                                             dict(c=[-(width / 2 - 0.4), 0, 0.55], s=[0.8, length, 1.1]),
                                                             dict(c=[(width / 2 - 0.4), 0, 0.55], s=[0.8, length, 1.1])])


def m_bridge_arch(span=16.0, width=14.0, below=1.2):
    """Arch barrel spanning between piers, its springing 'below+arch rise' under the deck; spandrel wall up to the deck."""
    b = Builder()
    rise = arch_height(0, span, 0.75)
    z_top = -below
    z_s = z_top - rise - 1.6
    seg = 18
    arch = pointed_arch(span, 0.75, seg, 0, z_s, 0)
    for yy in (-width / 2, width / 2):     # spandrel faces as solid slabs with arch cut
        pass
    sp = Builder()
    sp.box((0, 0, (z_top + z_s - 3) / 2), (span + 4, width, z_top - (z_s - 3)), 'NK_Stone')
    ob = sp.obj('spandrel')
    cut = Builder()
    pts = [Vector((-span / 2, 0, z_s - 3.5))] + arch + [Vector((span / 2, 0, z_s - 3.5))]
    front = [cut.bm.verts.new((p.x, -width, p.z)) for p in pts]
    back = [cut.bm.verts.new((p.x, width, p.z)) for p in pts]
    cut.bm.faces.new(front); cut.bm.faces.new(list(reversed(back)))
    for i in range(len(pts)):
        cut.bm.faces.new((front[i], back[i], back[(i + 1) % len(pts)], front[(i + 1) % len(pts)]))
    boolean_cut(ob, cut)
    d = Builder()
    for yy in (-width / 2, width / 2):     # voussoir ring (extrados molding + blocks)
        d.sweep(molding(1.2, 0.35), [Vector((-span / 2, yy, z_s - 3))] + pointed_arch(span, 0.75, seg, yy, z_s, 0) + [Vector((span / 2, yy, z_s - 3))],
                'NK_Trim', normal_ref=Vector((0, -1 if yy < 0 else 1, 0)))
    dob = d.obj('ring')
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); dob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.join()
    return ob, dict(size=[span + 4, width, -(z_s - 3)], colliders=[])


def m_bridge_pier(h=60.0, w=6.0, d=14.0):
    b = Builder()
    b.box((0, 0, -h / 2), (w, d, h), 'NK_Stone')
    for sy in (-1, 1):   # cutwaters / buttress noses
        vs = [Vector((-w / 2, sy * d / 2, -h)), Vector((w / 2, sy * d / 2, -h)), Vector((0, sy * (d / 2 + w * 0.6), -h)),
              Vector((-w / 2, sy * d / 2, -2)), Vector((w / 2, sy * d / 2, -2)), Vector((0, sy * (d / 2 + w * 0.6), -4))]
        bv = [b.bm.verts.new(v) for v in vs]
        mi = b.mat('NK_Stone')
        for ids in ((0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)):
            try:
                b.bm.faces.new([bv[i] for i in ids]).material_index = mi
            except ValueError:
                pass
    for z in range(-int(h) + 8, -1, 12):
        b.box((0, 0, z), (w + 0.5, d + 0.5, 0.5), 'NK_Trim', bevel=0.05)
    b.box((0, 0, -0.6), (w + 1.0, d + 1.0, 1.2), 'NK_Trim', bevel=0.08)        # capital under the deck
    return b, dict(size=[w + 1, d + w * 1.2, h], colliders=[])


def m_banner(w=3.0, h=9.0, nx=6, nz=18):
    """Cloth with a pole and a pointed swallow-tail bottom; UV 0..1 for the banner texture."""
    b = Builder()
    verts = [[None] * (nx + 1) for _ in range(nz + 1)]
    for j in range(nz + 1):
        for i in range(nx + 1):
            u = i / nx; v = j / nz
            x = -w / 2 + u * w
            z = -v * h
            if j == nz:
                z -= (1 - abs(u - 0.5) * 2) * 0.9 - 0.9   # point in the middle
            verts[j][i] = b.bm.verts.new((x, -0.05 * math.sin(u * math.pi * 2) * v, z))
    mi = b.mat('NK_Cloth')
    for j in range(nz):
        for i in range(nx):
            b.bm.faces.new((verts[j][i], verts[j][i + 1], verts[j + 1][i + 1], verts[j + 1][i])).material_index = mi
    b.box((0, 0, 0.05), (w + 0.6, 0.12, 0.12), 'NK_Metal', bevel=0.03)
    for sx in (-1, 1):
        b.lathe([(0.1, 0), (0.14, 0.12), (0.0, 0.3)], 8, (sx * (w / 2 + 0.3), 0, 0), 'NK_Gold')
    return b, dict(size=[w + 0.6, 0.2, h + 0.3], colliders=[], uv='banner')


def m_chain(length=20.0, sag=3.0, link=0.9):
    b = Builder()
    n = int(length / (link * 0.8))
    for k in range(n):
        t = k / (n - 1)
        x = -length / 2 + t * length
        z = -sag * (1 - (2 * t - 1) ** 2)
        # torus-ish link as two swept rings alternating orientation
        ring = [Vector((math.cos(a) * link * 0.5, 0, math.sin(a) * link * 0.3)) for a in [2 * math.pi * i / 12 for i in range(12)]]
        rot = Matrix.Rotation(math.pi / 2 if k % 2 else 0, 3, 'X')
        slope = math.atan2(-sag * (-4 * (2 * t - 1)) / length, 1)
        rz = Matrix.Rotation(slope, 3, 'Y')
        pts = [rz @ (rot @ p) + Vector((x, 0, z)) for p in ring]
        b.sweep([(0.07 * math.cos(a), 0.07 * math.sin(a)) for a in [2 * math.pi * i / 6 for i in range(6)]], pts, 'NK_Metal',
                normal_ref=(rz @ (rot @ Vector((0, 1, 0)))), closed_path=True)
    return b, dict(size=[length, link, sag + link], colliders=[])


def m_candles(n=9, seed=3):
    import random
    rnd = random.Random(seed)
    b = Builder()
    for k in range(n):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0, 0.45)
        x, y = math.cos(a) * r, math.sin(a) * r
        h = rnd.uniform(0.12, 0.55)
        b.lathe([(0.045, 0), (0.045, h), (0.035, h + 0.01)], 8, (x, y, 0), 'NK_Trim')
        b.lathe([(0.0, h + 0.01), (0.022, h + 0.05), (0.0, h + 0.12)], 6, (x, y, 0), 'NK_Flame')
    return b, dict(size=[1, 1, 0.7], colliders=[])


def flat_strip(b, pts, w, z, h, m, closed=False):
    """Raised inlay strip of width w following a polyline in the floor plane (top at z+h)."""
    prof = [(-w / 2, 0), (-w / 2, h), (w / 2, h), (w / 2, 0)]
    path = [Vector((p[0], p[1], z)) for p in pts]
    b.sweep([(u, v) for u, v in prof], path, m, normal_ref=Vector((0, 0, 1)), closed_path=closed, cap=not closed)


def m_floor_emblem(R=14.0):
    """Royal snowflake emblem of the Death Sovereign as real floor inlay: dark stone disc, gold rings, six-armed snowflake with
    ice-glass veins, crown-points on the outer ring. Pivot at floor level, sits 1 cm proud of the floor."""
    b = Builder()
    seg = 96
    disc = bmesh.new()                                   # closed thin cylinder (manifold, so normals recalc cleanly)
    bmesh.ops.create_cone(disc, cap_ends=True, cap_tris=True, segments=seg, radius1=R, radius2=R, depth=0.02,
                          matrix=Matrix.Translation((0, 0, 0.01)))
    b.merge(disc, 'NK_FloorDark')
    ring = lambda r: [(r * math.cos(2 * math.pi * k / seg), r * math.sin(2 * math.pi * k / seg)) for k in range(seg)]
    for r, w, m in ((R - 0.25, 0.35, 'NK_Gold'), (R - 1.3, 0.18, 'NK_Gold'), (R * 0.42, 0.22, 'NK_Gold'), (R * 0.12, 0.18, 'NK_Ice')):
        flat_strip(b, ring(r), w, 0.02, 0.025, m, closed=True)
    for k in range(6):                                     # snowflake arms with side branches
        a = math.pi / 6 + k * math.pi / 3
        d = Vector((math.cos(a), math.sin(a), 0)); n = Vector((-d.y, d.x, 0))
        flat_strip(b, [d * R * 0.13, d * (R - 1.5)], 0.32, 0.02, 0.03, 'NK_Gold')
        flat_strip(b, [d * R * 0.14, d * (R - 1.6)], 0.1, 0.02, 0.04, 'NK_Ice')
        for t, ln in ((0.38, 2.6), (0.6, 2.0), (0.78, 1.3)):
            c = d * (R * t)
            for sg in (1, -1):
                e = (d * 0.75 + n * sg * 0.66).normalized()
                flat_strip(b, [c, c + e * ln], 0.2, 0.02, 0.03, 'NK_Gold')
        tip = d * (R - 1.3)                                # crown point between the rings
        flat_strip(b, [tip - n * 0.6, tip + d * 0.9, tip + n * 0.6], 0.16, 0.02, 0.03, 'NK_Gold')
    for k in range(24):                                    # runic ticks between the outer rings
        a = 2 * math.pi * k / 24
        d = Vector((math.cos(a), math.sin(a), 0))
        flat_strip(b, [d * (R - 1.15), d * (R - 0.45)], 0.12 if k % 2 else 0.22, 0.02, 0.025, 'NK_Ice' if k % 4 == 0 else 'NK_Gold')
    return b, dict(size=[2 * R, 2 * R, 0.07], colliders=[])


def shard(b, base, axis, h, r, rnd, m='NK_Ice', sides=None, root=-0.12):
    """Irregular crystal: 4-7 sided prism with jittered rings, a slight belly and a slanted chisel tip (not a clean hex pencil)."""
    sides = sides or rnd.choice((4, 5, 5, 6, 7))
    R = axis.to_track_quat('Z', 'Y').to_matrix()
    lat = R @ Vector((1, 0, 0))
    ph = rnd.uniform(0, 6.28)
    jit = [rnd.uniform(0.78, 1.22) for _ in range(sides)]
    rings = []
    for f, rm in ((root, 0.92), (0.0, 1.0), (0.4, rnd.uniform(1.0, 1.12)), (0.72, rnd.uniform(0.82, 0.95)), (0.86, rnd.uniform(0.45, 0.62))):
        ring = []
        for s_ in range(sides):
            ang = ph + 2 * math.pi * s_ / sides + rnd.uniform(-0.12, 0.12)
            rr = r * rm * jit[s_] * rnd.uniform(0.94, 1.06)
            ring.append(b.bm.verts.new(base + R @ Vector((rr * math.cos(ang), rr * math.sin(ang), f * h))))
        rings.append(ring)
    tip = b.bm.verts.new(base + axis * h + lat * r * rnd.uniform(-0.45, 0.45))
    mi = b.mat(m)
    for A, B_ in zip(rings, rings[1:]):
        for s_ in range(sides):
            b.bm.faces.new((A[s_], A[(s_ + 1) % sides], B_[(s_ + 1) % sides], B_[s_])).material_index = mi
    for s_ in range(sides):
        b.bm.faces.new((rings[-1][s_], rings[-1][(s_ + 1) % sides], tip)).material_index = mi
    b.bm.faces.new(list(reversed(rings[0]))).material_index = mi


def rock(b, c, s, rnd, m='NK_Stone', subdiv=2):
    """Irregular boulder (jittered icosphere), used as the root that ice grows out of."""
    t = bmesh.new()
    bmesh.ops.create_icosphere(t, subdivisions=subdiv, radius=1.0)
    for v in t.verts:
        n = v.co.normalized()
        v.co = Vector((n.x * s[0], n.y * s[1], max(n.z, -0.25) * s[2])) * rnd.uniform(0.82, 1.12)
    bmesh.ops.translate(t, vec=Vector(c), verts=t.verts)
    b.merge(t, m)


def m_ice_cluster(n=9, seed=7, scale=1.0):
    """U09 v2 · magical ice growing from a frost-split stone root: a dominant leaning crystal, a ring of irregular secondary
    shards and a skirt of small chips; chisel tips and uneven facets (v1 hexagonal pencils read as artificial)."""
    import random
    rnd = random.Random(seed)
    b = Builder()
    rock(b, (0, 0, 0.05 * scale), (1.25 * scale, 1.0 * scale, 0.45 * scale), rnd)
    for k in range(n):
        main = k == 0
        h = (rnd.uniform(4.2, 5.0) if main else rnd.uniform(1.4, 3.4)) * scale
        r = h * (rnd.uniform(0.16, 0.2) if main else rnd.uniform(0.1, 0.16))
        a = rnd.uniform(0, 2 * math.pi) if not main else rnd.uniform(0, 1)
        tilt = rnd.uniform(0.08, 0.2) if main else rnd.uniform(0.25, 0.75)
        base = Vector((math.cos(a), math.sin(a), 0)) * (0 if main else rnd.uniform(0.25, 0.85) * scale) + Vector((0, 0, 0.1 * scale))
        axis = Vector((math.cos(a) * math.sin(tilt), math.sin(a) * math.sin(tilt), math.cos(tilt))).normalized()
        shard(b, base, axis, h, r, rnd)
    for k in range(n + 5):                                  # chips at the foot
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(0.9, 1.6) * scale
        h = rnd.uniform(0.3, 0.9) * scale
        axis = Vector((math.cos(a) * 0.6, math.sin(a) * 0.6, 0.8)).normalized()
        shard(b, Vector((math.cos(a) * d, math.sin(a) * d, -0.05)), axis, h, h * rnd.uniform(0.18, 0.3), rnd)
    return b, dict(size=[3.4 * scale, 3.4 * scale, 5.2 * scale], colliders=[dict(c=[0, 0, 1.2 * scale], s=[1.8 * scale, 1.8 * scale, 2.4 * scale])])


def m_icicles(L=8.0, seed=5):
    """Frost crust with hanging icicles along a ledge (gallery edge, balustrade, cornice). Pivot at the ledge top front edge,
    icicles hang down (-Z), crust spans x in [-L/2, L/2]."""
    import random
    rnd = random.Random(seed)
    b = Builder()
    b.box((0, 0.15, -0.12), (L, 0.5, 0.26), 'NK_Ice', bevel=0.05)
    x = -L / 2 + 0.1
    while x < L / 2 - 0.1:
        ln = rnd.choice((0.3, 0.5, 0.7, 0.9, 1.3, 1.9, 2.6)) * rnd.uniform(0.8, 1.2)
        r = 0.04 + ln * 0.05
        shard(b, Vector((x, rnd.uniform(0.0, 0.3), -0.2)), Vector((rnd.uniform(-0.05, 0.05), 0, -1)).normalized(), ln, r, rnd, sides=rnd.choice((4, 5, 6)), root=-0.02)
        x += rnd.uniform(0.12, 0.38)
    return b, dict(size=[L, 0.6, 3.0], colliders=[])


def spike(b, base, d, length, w, m):
    """Square pyramid spike from base along direction d."""
    d = d.normalized()
    u = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))).normalized(); v = d.cross(u)
    q = [b.bm.verts.new(base + (u * sx + v * sy) * w / 2) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    t = b.bm.verts.new(base + d * length)
    mi = b.mat(m)
    for i in range(4):
        b.bm.faces.new((q[i], q[(i + 1) % 4], t)).material_index = mi
    b.bm.faces.new(list(reversed(q))).material_index = mi


def m_crown_brazier():
    """GD1 crown brazier (procedural replacement for the TRELLIS attempt that fused the reference background): stone pedestal,
    dark-metal bowl, gold crown band with eight tall points and eight orbs, ice-glass gems. Fire VFX sits at +2.15 m."""
    b = Builder()
    b.box((0, 0, 0.15), (1.7, 1.7, 0.3), 'NK_Stone', bevel=0.04)
    b.box((0, 0, 0.36), (1.5, 1.5, 0.12), 'NK_Trim', bevel=0.03)
    b.box((0, 0, 0.92), (1.05, 1.05, 1.0), 'NK_Stone', bevel=0.05)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((sx * 0.5, sy * 0.5, 0.92), (0.16, 0.16, 1.0), 'NK_Trim', bevel=0.02)
    b.box((0, 0, 1.5), (1.4, 1.4, 0.16), 'NK_Trim', bevel=0.04)
    b.lathe([(0.25, 1.58), (0.42, 1.66), (0.78, 1.86), (0.98, 2.08), (1.0, 2.14), (0.9, 2.14), (0.7, 1.95), (0.3, 1.82), (0.0, 1.8)], 32, m='NK_Metal', cap=False)
    b.lathe([(1.0, 2.0), (1.06, 2.02), (1.06, 2.38), (1.0, 2.4), (0.95, 2.38), (0.95, 2.02)], 48, m='NK_Gold')
    for k in range(16):
        a = 2 * math.pi * k / 16
        d = Vector((math.cos(a), math.sin(a), 0))
        if k % 2 == 0:
            spike(b, d * 1.02 + Vector((0, 0, 2.38)), Vector((d.x * 0.18, d.y * 0.18, 1)), 0.62, 0.2, 'NK_Gold')
        else:
            b.lathe([(0.0, 0), (0.07, 0.04), (0.08, 0.09), (0.05, 0.15), (0.0, 0.17)], 8, tuple(d * 1.02 + Vector((0, 0, 2.38))), 'NK_Gold')
        b.box(tuple(d * 1.065 + Vector((0, 0, 2.2))), (0.1, 0.1, 0.12), 'NK_Glass')
    return b, dict(size=[1.7, 1.7, 3.0], colliders=[dict(c=[0, 0, 1.1], s=[1.5, 1.5, 2.2])])


def m_throne_screen(W=20.0, H=20.0):
    """GD2 throne screen: a fan of octagonal gothic spires behind the throne (centre tallest), an ice-glass back wall with stone
    mullions, and a gold spiked halo ring. Pivot at the dais floor, centre; the throne stands in front (-Y side)."""
    b = Builder()
    b.box((0, 0.9, 4.0), (W, 0.8, 8.0), 'NK_Trim', bevel=0.06)
    for i in range(-7, 8):                                   # ice-glass lancets in the back wall
        b.box((i * 1.25, 0.45, 4.6), (0.75, 0.12, 6.2), 'NK_Glass')
        b.box((i * 1.25 + 0.625, 0.42, 4.2), (0.18, 0.2, 7.6), 'NK_Stone')
    for i in range(-5, 6):
        x = i * (W / 11.0)
        h = H - abs(i) * 2.25 - (0.6 if i % 2 else 0)
        w = 1.2 - abs(i) * 0.06
        b.box((x, 0.2, h * 0.35), (w, w, h * 0.7), 'NK_Stone', bevel=0.05)
        b.box((x, 0.2, h * 0.7), (w * 1.25, w * 1.25, 0.28), 'NK_Gold', bevel=0.03)
        b.lathe([(w * 0.62, h * 0.7 + 0.14), (w * 0.62, h * 0.76), (w * 0.72, h * 0.77), (w * 0.3, h * 0.92), (0.02, h)], 8, (x, 0.2, 0), 'NK_Stone')
        for sx in (-1, 1):                                    # crockets climbing the spire
            for t in (0.8, 0.86):
                spike(b, Vector((x + sx * w * (0.62 - (t - 0.77) * 2.2), 0.2, h * t)), Vector((sx, 0, 0.8)), 0.35, 0.14, 'NK_Stone')
        spike(b, Vector((x, 0.2, h - 0.05)), Vector((0, 0, 1)), 0.9, 0.12, 'NK_Gold')
    zc, R = 13.0, 5.2                                         # halo above the throne back, in the XZ plane, in front of the spires
    ring = [Vector((R * math.cos(2 * math.pi * k / 72), -0.9, zc + R * math.sin(2 * math.pi * k / 72))) for k in range(72)]
    b.sweep([(-0.22, -0.12), (0.22, -0.12), (0.22, 0.12), (-0.22, 0.12)], ring, 'NK_Gold', normal_ref=Vector((0, 1, 0)), closed_path=True)
    ring2 = [Vector(((R - 0.55) * math.cos(2 * math.pi * k / 72), -0.9, zc + (R - 0.55) * math.sin(2 * math.pi * k / 72))) for k in range(72)]
    b.sweep([(-0.08, -0.06), (0.08, -0.06), (0.08, 0.06), (-0.08, 0.06)], ring2, 'NK_Gold', normal_ref=Vector((0, 1, 0)), closed_path=True)
    for k in range(20):
        a = 2 * math.pi * k / 20
        d = Vector((math.cos(a), 0, math.sin(a)))
        spike(b, Vector((0, -0.9, zc)) + d * (R + 0.15), d, 2.6 if k % 2 == 0 else 1.3, 0.34 if k % 2 == 0 else 0.22, 'NK_Gold')
    return b, dict(size=[W, 2.0, H + 1.0], colliders=[dict(c=[0, 0.9, 4.0], s=[W, 0.8, 8.0])])


MODULES = {
    'NK_Pier12': lambda: m_pier(12.0),
    'NK_Pier24': lambda: m_pier(24.0),
    'NK_WallSolid': lambda: m_wall('solid'),
    'NK_WallNiche': lambda: m_wall('niche'),
    'NK_WallWindow': lambda: m_wall('window'),
    'NK_WallArcade': lambda: m_wall('arcade'),
    'NK_WallPortal': lambda: m_wall('portal'),
    'NK_WallSolidTall': lambda: m_wall('solid', h=24.0),
    'NK_Vault8': lambda: m_vault(8.0),
    'NK_Vault16': lambda: m_vault(16.0, thick=0.8),
    'NK_Vault24x8': lambda: m_vault_rect(24.0, 8.0, 11.0),
    'NK_Vault8x8R': lambda: m_vault_rect(8.0, 8.0, 5.5),
    'NK_RibDome44': lambda: m_ribdome(22.0, 14.0, 16),
    'NK_RibDome44Oculus': lambda: m_ribdome(22.0, 14.0, 16, oculus=3.0),
    'NK_Balustrade4': lambda: m_balustrade(4.0),
    'NK_Stairs8': lambda: m_stairs(8.0, 16),
    'NK_Stairs16': lambda: m_stairs(16.0, 16),
    'NK_Floor8': lambda: m_floor(8.0, 8.0),
    'NK_Gallery8': lambda: m_gallery(8.0, 4.0),
    'NK_Buttress24': lambda: m_buttress(24.0),
    'NK_Tower': lambda: m_tower(),
    'NK_BridgeDeck8': lambda: m_bridge_deck(),
    'NK_BridgeArch16': lambda: m_bridge_arch(),
    'NK_BridgePier': lambda: m_bridge_pier(),
    'NK_Banner': lambda: m_banner(),
    'NK_Chain20': lambda: m_chain(),
    'NK_Candles': lambda: m_candles(),
    'NK_FloorEmblem': lambda: m_floor_emblem(),
    'NK_IceCluster': lambda: m_ice_cluster(),
    'NK_IceClusterL': lambda: m_ice_cluster(12, 11, 2.2),
    'NK_Icicles8': lambda: m_icicles(),
    'NK_CrownBrazier': lambda: m_crown_brazier(),
    'NK_ThroneScreen': lambda: m_throne_screen(),
}


def build(mid):
    reset()
    res = MODULES[mid]()
    built, info = res
    ob = built.obj(mid) if isinstance(built, Builder) else built
    ob.name = mid
    names = finish(ob)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    OUT.mkdir(parents=True, exist_ok=True); BLEND.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    fbx = OUT / f'SM_{mid}.fbx'
    bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='OFF', use_mesh_modifiers=True, use_tspace=True, add_leaf_bones=False, bake_anim=False,
                             path_mode='STRIP', embed_textures=False)
    scrub_fbx(fbx)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND / f'{mid}.blend'))
    info.update(id=mid, tris=tris, materials=names, fbx=f'SM_{mid}.fbx')
    return info


def preview(ids):
    """Workbench contact sheet of all modules (Blender render for review only; not a Unity result)."""
    reset()
    PREVIEW.mkdir(parents=True, exist_ok=True)
    for mid in ids:
        bpy.ops.wm.append(filepath=str(BLEND / f'{mid}.blend' / 'Object' / mid), directory=str(BLEND / f'{mid}.blend' / 'Object') + '/', filename=mid)
    scn = bpy.context.scene
    scn.render.engine = 'BLENDER_WORKBENCH'
    scn.display.shading.light = 'STUDIO'; scn.display.shading.color_type = 'MATERIAL'
    scn.display.shading.show_cavity = True; scn.display.shading.cavity_type = 'BOTH'
    scn.render.resolution_x = 900; scn.render.resolution_y = 900
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scn.collection.objects.link(cam); scn.camera = cam
    for ob in list(scn.objects):
        if ob.type != 'MESH':
            continue
        for o in scn.objects:
            if o.type == 'MESH':
                o.hide_render = o is not ob
        bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
        lo = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
        hi = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
        c = (lo + hi) / 2; rad = (hi - lo).length / 2
        d = Vector((0.75, -1.4, 0.55)).normalized()
        cam.location = c + d * rad * 2.4
        cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam.data.lens = 40
        scn.render.filepath = str(PREVIEW / f'{ob.name}.png')
        bpy.ops.render.render(write_still=True)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    ids = [a for a in argv if not a.startswith('--')]
    ids = list(MODULES) if not ids or ids == ['all'] else ids[0].split(',')
    info = {}
    kj = OUT / 'kit.json'
    if kj.exists():
        info = json.loads(kj.read_text(encoding='utf-8'))
    for mid in ids:
        try:
            info[mid] = build(mid)
            print('NK', mid, info[mid]['tris'], 'tris', flush=True)
        except Exception as e:  # keep the batch going, report the failure
            print('NK_FAIL', mid, repr(e), flush=True)
    kj.write_text(json.dumps(info, indent=1), encoding='utf-8')
    if '--preview' in argv:
        preview([m for m in ids if m in info])


main()

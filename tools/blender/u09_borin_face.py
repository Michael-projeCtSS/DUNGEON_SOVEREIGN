"""OPERATION CHARACTER RECONSTRUCTION · Borin face rig on the reconstruction candidate (after u09_borin_head.py).

blender -b --factory-startup --python tools/blender/u09_borin_face.py -- <BORIN_RECON_v1.blend> <out dir>

The TANK-B head has eyes painted on the skin and Meshy-placed eye bones 2.6 cm above them. This pass gives Borin real
eyes and lids with the method the Character Factory proved on the CF09 orc and troll (tools/blender/cf3_finish.py in
the Codex clone, read only), re-measured for this head instead of copying its coordinates:
 * eye centres measured on an orthographic front render of the painted eyes (.local/borin/ortho, 0.2 mm/px);
 * the painted aperture (ellipse) is cut out of the head, the hole's boundary becomes the lid rim;
 * separate eyeballs (UV spheres, own procedural iris texture) skinned 100 % to mixamorig:LeftEye/RightEye, whose rest
   positions are moved to the eye centres (gaze = eye bone rotation, Humanoid LeftEye/RightEye);
 * lid rings from the rim to the globe, skinned to Head, with skin UVs sampled just above/below the aperture;
 * shape key "Blink" (rings close on a lid line 1.5 mm below the eye centre) - read by PortraitStudio.CanBlink;
 * the TANK-B mixamorig:Jaw bone and weights (1181 head + 2579 beard vertices) are kept: mouth/jaw motion.
Outputs SK_BORIN_RECON_v2.fbx, BORIN_RECON_v2.blend, T_BORIN_EYE_Iris.png and face_report.json.
"""
import bpy, bmesh, sys, os, json, numpy as np
from math import atan2, cos, sin, pi, sqrt
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = a[0], a[1]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SRC)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
# CP049: generalised for other heroes - FACECFG (JSON file) overrides the Borin defaults below: head (object), prefix,
# zc, eyes {L,R: x}, ax, az, rad, cy, cutx, cutz, lid_up, lid_lo, tilt, iris_inner, iris_outer, mouth_z, chin_z, jaw_y,
# jaw_zmin, jaw_bone [x,y,z] (added under Head when the rig has none), beard (object or null), out_name
CFG = json.load(open(os.environ['FACECFG'], encoding='utf-8')) if os.environ.get('FACECFG') else {}
PFX = CFG.get('prefix', 'BORIN')
head = bpy.data.objects[CFG.get('head', 'SK_BORIN_HEAD_B')]
rep = {}
# --- measured on ortho_front.png (centre px 350 = x 0.004 / z 1.53, 5000 px per metre) --------------------------------
ZC = CFG.get('zc', 1.5248)
EYES = {'L': {'x': CFG.get('eyes', {}).get('L', 0.0335), 'bone': 'mixamorig:LeftEye'}, 'R': {'x': CFG.get('eyes', {}).get('R', -0.0350), 'bone': 'mixamorig:RightEye'}}
AX, AZ = CFG.get('ax', 0.0098), CFG.get('az', 0.0052)          # painted aperture half width / half height
RAD = CFG.get('rad', 0.0125)                     # eyeball radius (the aperture corners wrap around the globe, as on a real eye)
CY = CFG.get('cy', -0.0180)                      # eyeball centre depth (front of the globe at -0.0305, painted surface at ~-0.029)
CUTX, CUTZ = CFG.get('cutx', 1.32), CFG.get('cutz', 1.5)           # cut outside the painted white so the rim lies on lid skin / lash paint
LID_UP, LID_LO = CFG.get('lid_up', 0.80), CFG.get('lid_lo', 0.94)  # open lid edge, fraction of the painted aperture
TILT = CFG.get('tilt', 0.06)                     # outer corner slightly higher (dz per dx, mirrored)
# eye bones: the Meshy rigs of the other heroes have none -> created under Head (Humanoid LeftEye/RightEye)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
_eb = arm.data.edit_bones; _inv = arm.matrix_world.inverted()
for _n, _x in (('mixamorig:LeftEye', 0), ('mixamorig:RightEye', 0)):
    if _n not in _eb:
        _b = _eb.new(_n); _b.parent = _eb['mixamorig:Head']; _b.head = _inv @ Vector((0, CY, ZC)); _b.tail = _b.head + Vector((0, 0, 0.02))
if 'jaw_bone' in CFG and 'mixamorig:Jaw' not in _eb:
    _b = _eb.new('mixamorig:Jaw'); _b.parent = _eb['mixamorig:Head']; _b.head = _inv @ Vector(CFG['jaw_bone']); _b.tail = _b.head + _inv.to_3x3() @ Vector((0, -0.05, -0.02))
bpy.ops.object.mode_set(mode='OBJECT')
for _n in ('mixamorig:Head', 'mixamorig:Jaw'):
    if _n not in head.vertex_groups: head.vertex_groups.new(name=_n)
rep.update(zc=ZC, eyes={k: v['x'] for k, v in EYES.items()}, aperture=[AX, AZ], rad=RAD, cy=CY)

# --- 1. eye bones to the eye centres ------------------------------------------------------------------------------------
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
inv = arm.matrix_world.inverted()
for k, e in EYES.items():
    b = arm.data.edit_bones[e['bone']]
    off = b.tail - b.head
    old = arm.matrix_world @ b.head
    b.head = inv @ Vector((e['x'], CY, ZC)); b.tail = b.head + off
    rep['bone_moved_' + k] = [round(v, 4) for v in old]
bpy.ops.object.mode_set(mode='OBJECT')

# --- 2. iris texture (original procedural: hazel-brown dwarf iris) ------------------------------------------------------
N = 512
y, x = np.mgrid[0:N, 0:N].astype('f') / (N - 1) * 2 - 1
ang = np.arctan2(y, x); rho = np.hypot(x, y) / 0.46           # iris edge at rho = 1 (UV radius 0.23)
fib = np.sin(71 * ang + 0.8 * np.sin(19 * ang)) * 0.5 + 0.35 * np.cos(137 * ang + 2 * rho)
pix = np.ones((N, N, 3), 'f') * np.array([0.86, 0.83, 0.78])                     # sclera
pix *= (1 - 0.18 * np.clip((np.hypot(x, y) - 0.55) / 0.45, 0, 1) ** 2)[:, :, None]  # darker towards the lids
ir = (rho < 1.0)
inner = np.array(CFG.get('iris_inner', [0.66, 0.48, 0.20])); outer = np.array(CFG.get('iris_outer', [0.36, 0.22, 0.08]))   # brighter: Unity showed 0.42/0.20 as almost black
t = np.clip(rho, 0, 1)[:, :, None]
col = inner * (1 - t) + outer * t
col *= (0.85 + 0.25 * fib)[:, :, None]
pix[ir] = col[ir]
pix[(rho >= 0.97) & (rho < 1.06)] = [0.07, 0.05, 0.04]                         # limbal ring
pix[rho < 0.38] = [0.02, 0.015, 0.012]                                           # pupil
img = bpy.data.images.new(f'T_{PFX}_EYE_Iris', N, N, alpha=False)
rgba = np.ones((N, N, 4), 'f'); rgba[:, :, :3] = np.clip(pix, 0, 1)
img.pixels.foreach_set(rgba.ravel()); img.filepath_raw = os.path.join(OUT, f'T_{PFX}_EYE_Iris.png'); img.file_format = 'PNG'; img.save()
mat = bpy.data.materials.new(f'M_{PFX}_EYE'); mat.use_nodes = True
tn = mat.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = img
bsdf = mat.node_tree.nodes.get('Principled BSDF')
mat.node_tree.links.new(tn.outputs['Color'], bsdf.inputs['Base Color']); bsdf.inputs['Roughness'].default_value = 0.12

# --- 3. eyeballs ---------------------------------------------------------------------------------------------------------
for k, e in EYES.items():
    c = Vector((e['x'], CY, ZC))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=RAD, location=(0, 0, 0))
    eye = bpy.context.object; eye.name = f'SK_{PFX}_EYE_' + k
    for p in eye.data.polygons: p.use_smooth = True
    uv = eye.data.uv_layers.active
    for l in eye.data.loops:
        v = eye.data.vertices[l.vertex_index].co / RAD
        uv.data[l.index].uv = (0.5 + 0.499 * v.x, 0.5 + 0.499 * v.z) if v.y <= 0 else (0.02, 0.5)
    eye.data.transform(__import__('mathutils').Matrix.Translation(c)); eye.location = (0, 0, 0)
    eye.data.materials.append(mat)
    g = eye.vertex_groups.new(name=e['bone']); g.add(range(len(eye.data.vertices)), 1.0, 'REPLACE')
    eye.parent = arm; eye.matrix_parent_inverse = arm.matrix_world.inverted()
    m = eye.modifiers.new('Armature', 'ARMATURE'); m.object = arm
    e['obj'] = eye

# --- 4. sockets and lids on the head -------------------------------------------------------------------------------------
me = head.data
assert head.matrix_world == __import__('mathutils').Matrix.Identity(4) or True
mw = head.matrix_world; mwi = mw.inverted()
bm = bmesh.new(); bm.from_mesh(me)
uvl = bm.loops.layers.uv.active; dfm = bm.verts.layers.deform.verify()
hg = head.vertex_groups['mixamorig:Head'].index
W = lambda v: mw @ v.co
moves = []
# weld the Meshy triangle soup (split vertices on every seam -> faceted shading) and drop the stale custom normals
n0 = len(bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00005)
rep['head_weld'] = [n0, len(bm.verts)]
for k, e in EYES.items():
    # refine the eye area (Meshy faces are 3-6 mm here): subdivide twice, then triangulate, so the aperture cut is smooth
    xc0 = e['x']
    for _ in range(2):
        near = [f for f in bm.faces if (c := mw @ f.calc_center_median()).y < CY + 0.006 and abs(c.x - xc0) < AX * 1.9 and abs(c.z - ZC) < AZ * 2.6]
        eds = list({ed for f in near for ed in f.edges})
        bmesh.ops.subdivide_edges(bm, edges=eds, cuts=1, use_grid_fill=True)
        near = [f for f in bm.faces if (c := mw @ f.calc_center_median()).y < CY + 0.008 and abs(c.x - xc0) < AX * 2.4 and abs(c.z - ZC) < AZ * 3.2]
        bmesh.ops.triangulate(bm, faces=near)
for k, e in EYES.items():
    xc = e['x']; side = 1 if xc > 0 else -1
    def local(p):
        dx = p.x - xc
        return dx, p.z - ZC - side * dx * TILT
    def inside(p, sx=1.0, sz=1.0):
        u, w = local(p); return (u / (AX * sx)) ** 2 + (w / (AZ * sz)) ** 2 < 1
    def globe_y(x, z, margin):
        return CY - sqrt(max(0.0, RAD ** 2 - (x - xc) ** 2 - (z - ZC) ** 2)) - margin
    def ell(t, f):   # point of the (tilted) aperture ellipse at angle t, scaled by f (vertical by the lid fraction)
        lid = LID_UP if sin(t) > 0 else LID_LO
        u = cos(t) * AX * f; w = sin(t) * AZ * f * lid
        return xc + u, ZC + w + side * u * TILT
    region = {f for f in bm.faces if (c := mw @ f.calc_center_median()).y < CY and inside(c, CUTX, CUTZ)}
    assert region, 'no socket ' + k
    if CFG.get('region_skin_only'):
        # CP050 (Kesh): hair strands hanging in front of the eye are also inside the ellipse - keep only the skin sheet
        # connected to the face nearest the eye's front surface
        tgt = Vector((xc, CY - RAD, ZC))
        seed = min(region, key=lambda f: ((mw @ f.calc_center_median()) - tgt).length)
        comp = {seed}; st = [seed]
        while st:
            f = st.pop()
            for ed in f.edges:
                for n in ed.link_faces:
                    if n in region and n not in comp: comp.add(n); st.append(n)
        rep['region_dropped_' + k] = len(region) - len(comp); region = comp
    for _ in range(4):   # fill notches: faces with >= 2 edges on the region
        extra = {n for f in region for ed in f.edges for n in ed.link_faces if n not in region and sum(any(q in region for q in ed2.link_faces) for ed2 in n.edges) >= 2}
        if not extra: break
        region |= extra
    edges = {ed for f in region for ed in f.edges if any(n not in region for n in ed.link_faces)}
    keep_verts = [v for v in bm.verts if (W(v)).y < CY + CFG.get('keep_y', 0.004) and not inside(W(v), CUTX * 1.2, CUTZ * 1.3) and abs(W(v).x - xc) < CFG.get('keep_r', 0.022) and abs(W(v).z - ZC) < CFG.get('keep_r', 0.022)]
    def skin_uv(px, pz):
        best = min(keep_verts, key=lambda v: (W(v).x - px) ** 2 + (W(v).z - pz) ** 2)
        return best.link_loops[0][uvl].uv.copy()
    # lid skin: clean cheek skin under the eye (the texture paints a dark crease above it, which read as a brown lid)
    lower = skin_uv(xc, ZC - AZ * CUTZ - 0.004); upper = lower
    # CP048: lid UVs by a planar map fitted to the cheek skin (least squares uv ~ x, z over the cheek vertices), shifted so
    # the eye centre lands on the cheek: the lid keeps the skin's texel scale (v2 collapsed ring UVs to one point - the
    # radial streaks the GD saw in the blink)
    zc_cheek = ZC - AZ * CUTZ - CFG.get('lid_uv_dz', 0.006)   # Alda: lower, below the painted eye make-up
    pts = [(W(v).x, W(v).z, v.link_loops[0][uvl].uv) for v in keep_verts if v.link_loops and (W(v).x - xc) ** 2 + (W(v).z - zc_cheek) ** 2 < CFG.get('lid_uv_r', 0.009) ** 2 and W(v).z < ZC - AZ]
    # CP050: cheek points across a UV seam (Kesh) poison the fit - keep the island around the median UV
    mu = np.median(np.array([[u.x, u.y] for _, _, u in pts]), axis=0)
    isl = [t for t in pts if abs(t[2].x - mu[0]) < CFG.get('lid_uv_island', 1.0) and abs(t[2].y - mu[1]) < CFG.get('lid_uv_island', 1.0)]
    if len(isl) >= 3: pts = isl
    M = np.array([[x, z, 1.0] for x, z, _ in pts]); Uv = np.array([[u.x, u.y] for _, _, u in pts])
    fit, res_, *_ = np.linalg.lstsq(M, Uv, rcond=None)
    rep['lid_uv_fit_' + k] = {'n': len(pts), 'texel_per_mm': round(float(np.hypot(fit[0, 0], fit[0, 1])) * 2048 / 1000, 2)}
    def lid_uv(q):
        sc_ = CFG.get('lid_uv_scale', 1.0)   # CP050: <1 samples a smaller cheek patch (Kesh: a UV seam beside the outer corner)
        a_ = np.array([xc + sc_ * (q.x - xc), zc_cheek + sc_ * (q.z - ZC), 1.0]) @ fit
        return Vector((float(a_[0]), float(a_[1])))
    bmesh.ops.delete(bm, geom=list(region), context='FACES')
    chain = {}
    for ed in edges:
        if not ed.is_valid or not ed.link_loops: continue
        l = ed.link_loops[0]; chain[l.link_loop_next.vert] = l.vert
    start = next(iter(chain)); vs = [start]
    while chain.get(vs[-1]) is not None and chain[vs[-1]] != start and len(vs) <= len(chain): vs.append(chain[vs[-1]])
    assert len(vs) >= 8 and len(vs) == len(chain), ('loop', k, len(vs), len(chain))
    rep['rim_' + k] = len(vs)
    # fair the sawtooth rim left by the triangle cut (skin vertices on the rim move <= 1 mm)
    for _ in range(3):
        dst = [v.co * 0.5 + (vs[j - 1].co + vs[(j + 1) % len(vs)].co) * 0.25 for j, v in enumerate(vs)]
        for v, d in zip(vs, dst): v.co = d
    # angle of every rim vertex on the ellipse, made monotonic along the loop
    ang = []
    for v in vs:
        u, w = local(W(v)); ang.append(atan2(w / AZ, u / AX))
    sign = 1 if sum(((ang[(j + 1) % len(ang)] - ang[j] + pi) % (2 * pi)) - pi for j in range(len(ang))) > 0 else -1
    # rings: 0 = halfway rim -> lid, 1 = lid edge (outer face of the lid), 2 = lid margin on the globe, 3 = tucked behind
    lid_line = ZC - AZ * 0.32                     # upper lid travels ~3/4 of the way, as in a human blink
    prev = vs
    for ri in range(3):
        new = []
        for j, v in enumerate(vs):
            t = ang[j]
            if ri == 0:
                ex, ez = ell(t, (CUTX + 1.0) / 2); q = W(v).lerp(Vector((ex, globe_y(ex, ez, 0.0022), ez)), 0.55)
            elif ri == 1:
                ex, ez = ell(t, 1.0); q = Vector((ex, globe_y(ex, ez, 0.0016), ez))
            else:
                ex, ez = ell(t, 0.97); q = Vector((ex, globe_y(ex, ez, 0.0003), ez))
            nv = bm.verts.new(mwi @ q); nv[dfm][hg] = 1.0; new.append(nv)
            # closed: lid edge rings slide onto the lid line (upper lid down, lower lid up), wrapping the globe
            wgt = (0.55, 1.0, 1.0)[ri]
            cz = q.z * (1 - wgt) + lid_line * wgt
            cq = Vector((q.x, globe_y(q.x, cz, (0.0026, 0.0016, 0.0003)[ri]), cz))
            moves.append((nv, mwi @ cq))
        for j in range(len(vs)):
            a0, b0 = prev[j - 1], prev[j]
            f = bm.faces.new((a0, b0, new[j], new[j - 1])); f.smooth = True
            f.material_index = next((fl.face.material_index for fl in b0.link_loops if fl.face is not f), 0)
            for l in f.loops:
                src = None
                if ri == 0 and l.vert in (a0, b0):
                    src = next((ll[uvl].uv for ll in l.vert.link_loops if ll.face is not f), None)
                l[uvl].uv = lid_uv(W(l.vert))
        prev = new
    # rim skin vertices follow the blink a little (skin fold), the brow does not
    for j, v in enumerate(vs):
        p = W(v); cz = p.z * 0.85 + lid_line * 0.15
        moves.append((v, mwi @ Vector((p.x, p.y, cz))))
    pole = bm.verts.new(mwi @ Vector((xc, CY + RAD * 0.5, ZC))); pole[dfm][hg] = 1.0
    for j in range(len(prev)):
        f = bm.faces.new((prev[j - 1], prev[j], pole))
        for l in f.loops: l[uvl].uv = lid_uv(W(l.vert))
bm.verts.index_update()
upd = [(v.index, co) for v, co in moves]
bm.normal_update(); bm.to_mesh(me); bm.free(); me.update()
if me.has_custom_normals: bpy.context.view_layer.objects.active = head; bpy.ops.mesh.customdata_custom_splitnormals_clear()
for p in me.polygons: p.use_smooth = True
if not me.shape_keys: head.shape_key_add(name='Basis')
bk = head.shape_key_add(name='Blink', from_mix=False); bk.value = 0
for i, co in upd: bk.data[i].co = co
rep['blink_verts'] = len(upd)
rep['head_verts'] = len(me.vertices)

# --- 4b. jaw: weld the TRELLIS-style beard soup and give it one smooth Head->Jaw gradient (the TANK-B weights split the
#          beard into two hard islands, which tore it open at any jaw angle); the head keeps the TANK-B jaw weights
MOUTH_Z, CHIN_Z = CFG.get('mouth_z', 1.492), CFG.get('chin_z', 1.455)
JAW_Y, JAW_ZMIN = CFG.get('jaw_y', 0.03), CFG.get('jaw_zmin', 1.40)
def smooth(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
beard = bpy.data.objects.get(CFG.get('beard', 'SK_BORIN_BEARD_B') or '')
if beard:
  bmb = bmesh.new(); bmb.from_mesh(beard.data); nb = len(bmb.verts)
  bmesh.ops.remove_doubles(bmb, verts=bmb.verts, dist=0.0002)
  rep['beard_weld'] = [nb, len(bmb.verts)]
  bmb.to_mesh(beard.data); bmb.free(); beard.data.update()
  gH = beard.vertex_groups['mixamorig:Head']; gJ = beard.vertex_groups['mixamorig:Jaw']
  bw = beard.matrix_world
  for v in beard.data.vertices:
    p = bw @ v.co
    wj = smooth((MOUTH_Z - p.z) / (MOUTH_Z - CHIN_Z))
    gJ.add([v.index], wj, 'REPLACE'); gH.add([v.index], 1 - wj, 'REPLACE')
# head jaw weights: same gradient below the mouth line (front half only), keeping the skull rigid
hd = head.data; gHH = head.vertex_groups['mixamorig:Head']; gHJ = head.vertex_groups['mixamorig:Jaw']
jaw_n = 0
for v in hd.vertices:
    p = head.matrix_world @ v.co
    if p.z < MOUTH_Z + 0.004 and p.y < JAW_Y and p.z > JAW_ZMIN:
        wj = smooth((MOUTH_Z - p.z) / (MOUTH_Z - CHIN_Z)) * smooth((JAW_Y - p.y) / 0.03)
        others = sum(g.weight for g in v.groups if head.vertex_groups[g.group].name not in ('mixamorig:Head', 'mixamorig:Jaw'))
        if CFG.get('jaw_mode') == 'scale':   # Meshy auto-rig: chin skin shares Neck weight - scale every weight by (1-wj)
            if wj <= 0: continue
            for g in v.groups:
                if head.vertex_groups[g.group].name != 'mixamorig:Jaw': g.weight *= (1 - wj)
            gHJ.add([v.index], wj, 'REPLACE'); jaw_n += 1; continue
        if others > 0.05: continue          # neck / shoulder vertices keep their weights
        gHJ.add([v.index], wj, 'REPLACE'); gHH.add([v.index], 1 - wj, 'REPLACE'); jaw_n += 1
rep['head_jaw_reweighted'] = jaw_n

# --- 5. export ----------------------------------------------------------------------------------------------------------
bpy.ops.object.select_all(action='DESELECT')
objs = [arm] + [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(f'SK_{PFX}_')]
for o in objs: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, CFG.get('out_name', 'SK_BORIN_RECON_v2') + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, apply_unit_scale=True, apply_scale_options=CFG.get('fbx_scale', 'FBX_SCALE_NONE'),
                         axis_forward='-Z', axis_up='Y', use_tspace=True, path_mode='STRIP', use_mesh_modifiers=False, mesh_smooth_type='FACE')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, CFG.get('out_name', 'SK_BORIN_RECON_v2').replace('SK_', '') + '.blend'))
json.dump(rep, open(os.path.join(OUT, 'face_report.json'), 'w'), indent=1)
print('REPORT', json.dumps(rep))

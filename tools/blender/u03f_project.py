"""U03 FINAL · front projection detail bake: the reference image itself becomes the texture where the model faces it.

blender -b --factory-startup --python tools/blender/u03f_project.py -- <raw.glb> <ref.png> <mask.png> <out.glb> [--tex 2048]
        [--dump mesh.npz]  (only write world vertices/triangles for tools/local_ai/u03f_fit.py)
        [--cam cam.json]   (fitted pinhole camera instead of the bounding-box fit)

Pixal3D/TRELLIS texture the mesh from their own voxel colour field (1024 grid), so fine painted detail of the reference
(eyes, lips, pores, fur strokes, nails) is lost no matter the texture size. This step projects the reference onto the
generator mesh (pixel-aligned generator: front view, image x -> world +X, image y -> world -Z, fitted on the figure
bounding box of <mask.png>), weights it by visibility from the front (BVH ray test), facing ratio and the eroded figure
mask, and bakes  mix(voxel texture, reference, weight)  into a new base colour on the generator's own UVs (Cycles,
emission bake). Mesh, UVs, normal / ORM maps are unchanged; the result is written as a GLB the keep stage reads like
raw.glb. Writes <out>.json with the fit and coverage numbers. The reference's painted light stays in the texture
(hand-painted look); sides and back keep the generator colours.
"""
import bpy, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index('--') + 1:]
RAW, REF, MASK, OUT = (Path(a).resolve() for a in argv[:4])
TEX = int(argv[argv.index('--tex') + 1]) if '--tex' in argv else 2048
DUMP = argv[argv.index('--dump') + 1] if '--dump' in argv else None       # write mesh.npz for u03f_fit.py and stop
CAM = json.loads(Path(argv[argv.index('--cam') + 1]).read_text()) if '--cam' in argv else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(RAW))
obj = max((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
mw = obj.matrix_world.copy()
me = obj.data

# ---- fit: mesh front silhouette bbox -> figure bbox in the reference
co = np.array([mw @ v.co for v in me.vertices])
lo, hi = co.min(0), co.max(0)
m = np.asarray(bpy.data.images.load(str(MASK)).pixels[:], dtype=np.float32)
mimg = bpy.data.images[MASK.name]
W, H = mimg.size
mask = m.reshape(H, W, 4)[::-1, :, 0] > 0.5          # row 0 = top
ys, xs = np.nonzero(mask)
bx0, bx1, by0, by1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1


if DUMP:
    np.savez(DUMP, V=co, F=np.array([p.vertices[:] for p in me.polygons if len(p.vertices) == 3], dtype=np.int32))
    print('DUMP_OK', DUMP); sys.exit(0)


def to_px(p):
    if CAM:    # fitted pinhole camera (u03f_fit.py)
        z = CAM['D'] + p[1]
        return CAM['cu'] + CAM['f'] * p[0] / z, CAM['cv'] - CAM['f'] * p[2] / z
    u = bx0 + (p[0] - lo[0]) / (hi[0] - lo[0]) * (bx1 - bx0)
    v = by0 + (hi[2] - p[2]) / (hi[2] - lo[2]) * (by1 - by0)
    return u, v


# eroded mask: no projection right at the silhouette (matte fringe, grazing angles)
er = mask.copy()
for _ in range(4):
    er = er & np.roll(er, 1, 0) & np.roll(er, -1, 0) & np.roll(er, 1, 1) & np.roll(er, -1, 1)

# ---- per-vertex weight: visible from the front camera (-Y), facing ratio, inside eroded mask
bvh = BVHTree.FromPolygons([tuple(mw @ v.co) for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
me.calc_normals_split() if hasattr(me, 'calc_normals_split') else None
nrm = np.array([(mw.to_3x3() @ v.normal).normalized() for v in me.vertices])
eps = 0.002 * (hi[2] - lo[2])
wv = np.zeros(len(me.vertices))
for i, v in enumerate(me.vertices):
    p = Vector(co[i])
    face = -nrm[i][1]                                 # +1 when the normal points at the camera (-Y)
    if face <= 0.15:
        continue
    ray = Vector((0, -1, 0)) if not CAM else (Vector((0, -CAM['D'], 0)) - p).normalized()   # towards the camera
    hit = bvh.ray_cast(p + ray * eps, ray)
    if hit[0] is not None:
        continue
    u, vv = to_px(co[i])
    iu, iv = int(round(u)), int(round(vv))
    if not (0 <= iu < W and 0 <= iv < H) or not er[iv, iu]:
        continue
    wv[i] = min(1.0, (face - 0.15) / 0.45)
coverage = float((wv > 0.5).mean())

# ---- projected UV layer + weight colour attribute
src_uv = me.uv_layers.active.name
proj = me.uv_layers.new(name='proj')
attr = me.color_attributes.new(name='projw', type='FLOAT_COLOR', domain='POINT')
for i in range(len(me.vertices)):
    attr.data[i].color = (wv[i], wv[i], wv[i], 1.0)
for loop in me.loops:
    u, v = to_px(co[loop.vertex_index])
    proj.data[loop.index].uv = (u / W, 1.0 - v / H)
me.uv_layers.active = me.uv_layers[src_uv]

# ---- bake material: emission = mix(generator base colour, reference, weight)
mat = obj.active_material
nt = mat.node_tree
bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
base_link = bsdf.inputs['Base Color'].links[0]
gen_tex = base_link.from_node
ref_img = bpy.data.images.load(str(REF))
ref_img.colorspace_settings.name = 'sRGB'
t_ref = nt.nodes.new('ShaderNodeTexImage'); t_ref.image = ref_img; t_ref.interpolation = 'Cubic'
uvn = nt.nodes.new('ShaderNodeUVMap'); uvn.uv_map = 'proj'
nt.links.new(uvn.outputs['UV'], t_ref.inputs['Vector'])
attn = nt.nodes.new('ShaderNodeVertexColor'); attn.layer_name = 'projw'
mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
nt.links.new(attn.outputs['Color'], mix.inputs['Factor'])
nt.links.new(gen_tex.outputs['Color'], mix.inputs[6])
nt.links.new(t_ref.outputs['Color'], mix.inputs[7])
emit = nt.nodes.new('ShaderNodeEmission')
nt.links.new(mix.outputs[2], emit.inputs['Color'])
outn = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
old_surface = outn.inputs['Surface'].links[0].from_socket
nt.links.new(emit.outputs['Emission'], outn.inputs['Surface'])
bake = bpy.data.images.new('proj_basecolor', TEX, TEX, alpha=False)
bake.colorspace_settings.name = 'sRGB'
t_bake = nt.nodes.new('ShaderNodeTexImage'); t_bake.image = bake
for n in nt.nodes:
    n.select = False
t_bake.select = True; nt.nodes.active = t_bake

sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.samples = 4
sc.cycles.device = 'CPU'
sc.view_settings.view_transform = 'Standard'
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
sc.render.bake.margin = 8
bpy.ops.object.bake(type='EMIT', use_clear=True)

# ---- restore the PBR material with the baked base colour, export
nt.links.new(old_surface, outn.inputs['Surface'])
uvb = nt.nodes.new('ShaderNodeUVMap'); uvb.uv_map = src_uv
nt.links.new(uvb.outputs['UV'], t_bake.inputs['Vector'])
nt.links.new(t_bake.outputs['Color'], bsdf.inputs['Base Color'])
for n in (t_ref, uvn, attn, mix, emit):
    nt.nodes.remove(n)
me.uv_layers.remove(me.uv_layers['proj'])
me.color_attributes.remove(me.color_attributes['projw'])
OUT.parent.mkdir(parents=True, exist_ok=True)
png = OUT.with_name(OUT.stem + '_basecolor.png')
bake.filepath_raw = str(png); bake.file_format = 'PNG'; bake.save()
bpy.ops.export_scene.gltf(filepath=str(OUT), export_format='GLB', use_selection=False, export_image_format='AUTO')
rep = dict(raw=RAW.name, ref=REF.name, tex=TEX, camera=CAM, fit_bbox_px=[int(bx0), int(by0), int(bx1), int(by1)],
           mesh_bbox_m=[lo.tolist(), hi.tolist()], vertices=len(me.vertices), projected_vertex_share=round(coverage, 3))
OUT.with_suffix('.json').write_text(json.dumps(rep, indent=1), encoding='utf-8')
print('PROJECT_OK', json.dumps(rep))

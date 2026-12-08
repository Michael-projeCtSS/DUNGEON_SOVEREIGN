"""U03 FINAL · remove a generator artefact (e.g. a hallucinated tail strand) from a projected mesh, nothing else.

blender -b --factory-startup --python tools/blender/u03f_clean.py -- <in.glb> <out.glb> --box "xmax,ymin,ymax,zmin,zmax" [...]
Box in units of figure height H: |x - median x| < xmax, ymin < y < ymax (+Y = back, camera at -Y),
zmin < (z - floor) < zmax. Several --box arguments may be given. Faces with all vertices inside a box are deleted,
loose vertices dropped, and each opened boundary loop is closed with a fan whose UVs are the loop's mean UV (local
skin colour); the cap and --rings N (default 3) edge rings around it are Laplacian-smoothed so no flat stub remains. --ridge "xmax,zmin,zmax,iters" flattens a crest of spikes along the spine (back half of each slice only).
Every other vertex, UV and texture is untouched (no remesh, no re-bake). Writes <out>.json.
"""
import bpy, bmesh, json, sys
from pathlib import Path
import numpy as np

argv = sys.argv[sys.argv.index('--') + 1:]
IN, OUT = Path(argv[0]).resolve(), Path(argv[1]).resolve()
boxes = [tuple(float(v) for v in argv[i + 1].split(',')) for i, a in enumerate(argv) if a == '--box']
RINGS = int(argv[argv.index('--rings') + 1]) if '--rings' in argv else 3
ridges = [tuple(float(v) for v in argv[i + 1].split(',')) for i, a in enumerate(argv) if a == '--ridge']

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(IN))
obj = max((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: len(o.data.polygons))
mw = obj.matrix_world.copy()
me = obj.data
bm = bmesh.new(); bm.from_mesh(me)
bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
co = np.array([mw @ v.co for v in bm.verts])
H = np.ptp(co[:, 2]); z0 = co[:, 2].min(); xm = np.median(co[:, 0])
inside = np.zeros(len(co), bool)
for xmax, ymin, ymax, zmin, zmax in boxes:
    inside |= ((np.abs(co[:, 0] - xm) < xmax * H) & (co[:, 1] > ymin * H) & (co[:, 1] < ymax * H) &
               ((co[:, 2] - z0) > zmin * H) & ((co[:, 2] - z0) < zmax * H))
# seams split vertices in the GLB: weld them for the topology work, positions only (UVs stay per loop)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6 * H)
bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
co2 = np.array([mw @ v.co for v in bm.verts])
inside2 = np.zeros(len(co2), bool)
for xmax, ymin, ymax, zmin, zmax in boxes:
    inside2 |= ((np.abs(co2[:, 0] - xm) < xmax * H) & (co2[:, 1] > ymin * H) & (co2[:, 1] < ymax * H) &
                ((co2[:, 2] - z0) > zmin * H) & ((co2[:, 2] - z0) < zmax * H))
dead = [f for f in bm.faces if all(inside2[v.index] for v in f.verts)]
n_dead = len(dead)
bmesh.ops.delete(bm, geom=dead, context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
# close the opened loops (only boundary edges next to the cut region; the generator mesh has no other borders)
uv = bm.loops.layers.uv.active
bnd = [e for e in bm.edges if e.is_boundary]
filled = 0
smoothed = 0
if bnd:
    res = bmesh.ops.holes_fill(bm, edges=bnd, sides=0)
    for f in res['faces']:
        # fan-triangulate the cap, UV = mean UV of the neighbouring faces' loops at the rim
        rim = []
        for v in f.verts:
            for l in v.link_loops:
                if l.face is not f:
                    rim.append(l[uv].uv.copy())
        m = (sum((r.x for r in rim)) / len(rim), sum((r.y for r in rim)) / len(rim)) if rim else (0.5, 0.5)
        for l in f.loops:
            l[uv].uv = m
        filled += 1
    cap = {v for f in res['faces'] for v in f.verts}
    bmesh.ops.triangulate(bm, faces=res['faces'])
    # round off the cut stub: Laplacian smoothing of the cap and RINGS edge rings around it (local, no remesh)
    region = set(cap)
    for _ in range(RINGS):
        region |= {e.other_vert(v) for v in list(region) for e in v.link_edges}
    for _ in range(12):
        bmesh.ops.smooth_vert(bm, verts=list(region), factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    smoothed = len(region)
# --ridge "xmax,zmin,zmax,iters": flatten a hallucinated crest (hair spikes) along the spine: vertices within xmax*H of
# the midline, in the height band, on the back half of their 1 %-H slice; Laplacian-smoothed with 2 rings
ridge_n = 0
for xmax, zmin, zmax, iters in ridges:
    bm.verts.ensure_lookup_table()
    P = np.array([mw @ v.co for v in bm.verts])
    zz = (P[:, 2] - z0) / H
    sel = set()
    for b in np.arange(zmin, zmax, 0.01):
        band = (zz >= b) & (zz < b + 0.01)
        if not band.any():
            continue
        ymid = np.median(P[band, 1])
        idx = np.nonzero(band & (np.abs(P[:, 0] - xm) < xmax * H) & (P[:, 1] > ymid))[0]
        sel |= {bm.verts[i] for i in idx}
    reg = set(sel)
    for _ in range(2):
        reg |= {e.other_vert(v) for v in list(reg) for e in v.link_edges}
    for _ in range(int(iters)):
        bmesh.ops.smooth_vert(bm, verts=list(reg), factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    ridge_n += len(reg)
bm.to_mesh(me); bm.free()
me.update()
OUT.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.gltf(filepath=str(OUT), export_format='GLB', use_selection=False, export_image_format='AUTO')
rep = dict(input=IN.name, boxes=boxes, faces_deleted=n_dead, holes_filled=filled, smoothed_vertices=smoothed, rings=RINGS, ridges=ridges, ridge_vertices=ridge_n, vertices_after=len(me.vertices),
           faces_after=len(me.polygons), note='artefact removal only; remaining geometry, UVs and textures untouched')
OUT.with_suffix('.json').write_text(json.dumps(rep, indent=1), encoding='utf-8')
print('CLEAN_OK', json.dumps(rep))

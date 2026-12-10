"""U09 · Meshy rigged-FBX batch extraction (leaders / Crypt Lords / creatures).

blender -b --factory-startup --python tools/blender/u09_meshy_rig_extract.py -- <in dir with <ID>.fbx> <abs out dir> [ID ...]

For each <ID>.fbx (Meshy rig_model output, mixamo skeleton, embedded baked textures):
  * saves the embedded images as <out>/<ID>/T_<ID>_{BaseColor,Metallic,Normal,Roughness}.png
  * writes <out>/<ID>/info.json: tris, verts, bones, finger bones, actions, bbox (Z-up, metres)
No geometry is changed; the FBX itself is imported into Unity untouched (Unity ignores the walk action:
importAnimation=false in the builder).
"""
import bpy, sys, json
from pathlib import Path

argv = sys.argv[sys.argv.index('--') + 1:]
src, out = Path(argv[0]), Path(argv[1])
ids = argv[2:] or sorted(p.stem for p in src.glob('*.fbx'))
KEYS = {'basecolor': 'BaseColor', 'metallic': 'Metallic', 'normal': 'Normal', 'roughness': 'Roughness'}
res = {}
for ID in ids:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(src / f'{ID}.fbx'))
    d = out / ID; d.mkdir(parents=True, exist_ok=True)
    saved = []
    for img in bpy.data.images:
        key = next((v for k, v in KEYS.items() if k in img.name.lower().replace('_', '')), None)
        if not key or img.size[0] == 0: continue
        p = d / f'T_{ID}_{key}.png'
        img.filepath_raw = str(p); img.file_format = 'PNG'
        try: img.save()
        except Exception: img.save_render(str(p))
        saved.append([key, list(img.size)])
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
    lo = [min(v.co[i] for o in meshes for v in list(o.data.vertices)[::7]) for i in range(3)]
    hi = [max(v.co[i] for o in meshes for v in list(o.data.vertices)[::7]) for i in range(3)]
    bones = [b.name for b in arm.data.bones] if arm else []
    info = dict(id=ID, tris=tris, verts=sum(len(o.data.vertices) for o in meshes), meshes=len(meshes),
                bones=len(bones), finger_bones=sum(1 for b in bones if 'Hand' in b and any(f in b for f in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'))),
                actions=[a.name for a in bpy.data.actions], textures=saved, bbox_min=lo, bbox_max=hi)
    (d / 'info.json').write_text(json.dumps(info, indent=1))
    res[ID] = info
    print('EXTRACT', ID, tris, len(bones), info['finger_bones'], saved)
(out / '_extract.json').write_text(json.dumps(res, indent=1))
print('EXTRACT_DONE', len(res))

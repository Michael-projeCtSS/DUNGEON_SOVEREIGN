"""Audit one mesh in a separate Blender background process."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
WORK=ROOT/'.local/orc-pilot'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=str(WORK/'raw.glb'))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
before=[]
for o in meshes:
 o.data.calc_loop_triangles()
 before.append(dict(name=o.name,triangles=len(o.data.loop_triangles),vertices=len(o.data.vertices),materials=[m.name for m in o.data.materials if m],uv_layers=len(o.data.uv_layers)))
bounds=[o.matrix_world@Vector(v) for o in meshes for v in o.bound_box]
lo=Vector(tuple(min(v[i] for v in bounds) for i in range(3)))
hi=Vector(tuple(max(v[i] for v in bounds) for i in range(3)))
scale=2.2/(hi.z-lo.z)
for o in list(bpy.context.scene.objects):
 if o.type!='MESH':bpy.data.objects.remove(o,do_unlink=True)
for o in meshes:
 o.parent=None
 o.location-=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
 o.location*=scale;o.scale*=scale
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
for o in meshes:
 bpy.context.view_layer.objects.active=o
 bpy.context.scene.cursor.location=(0,0,0)
 bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
textures=[dict(name=i.name,width=i.size[0],height=i.size[1]) for i in bpy.data.images if i.size[0]>0 and i.type!='RENDER_RESULT']
dest=ROOT/'.local/orc-pilot/godot'
dest.mkdir(exist_ok=True)
bpy.ops.export_scene.gltf(filepath=str(dest/'orc.glb'),export_format='GLB',use_selection=True)
report=dict(meshes=before,triangles=sum(m['triangles'] for m in before),textures=textures,source_bounds=[list(lo),list(hi)],scale_factor=scale,height_m=2.2,pivot=[0,0,0],armatures=0,animation_ready=False,bytes=(dest/'orc.glb').stat().st_size)
(WORK/'blender.json').write_text(json.dumps(report,indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(WORK/'orc.blend'))

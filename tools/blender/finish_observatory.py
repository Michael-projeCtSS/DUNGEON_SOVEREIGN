"""Ground and size Pixal3D trials without overwriting the generation."""
import bpy
import json
import sys
import time
from pathlib import Path
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'assets/generated/s01a'
RAW=ROOT/'models3d/inbox/S01A'
OUT.mkdir(parents=True,exist_ok=True)
HEIGHT={'boss':3.12,'arch':3.45,'chest':.92,'tank':1.72,'healer':1.79,'ranger':1.67,'mage':1.86,'duelist':1.66}
def finish(asset):
    start=time.monotonic()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    src=RAW/(asset+'.glb')
    bpy.ops.import_scene.gltf(filepath=str(src))
    parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    mesh=bpy.context.object
    mesh.parent=None
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bbox=[Vector(p) for p in mesh.bound_box]
    lo=Vector([min(p[i] for p in bbox) for i in range(3)])
    hi=Vector([max(p[i] for p in bbox) for i in range(3)])
    dims=hi-lo
    factor=HEIGHT[asset]/dims.z
    scale=Vector((factor,factor,factor))
    if asset=='arch':scale=Vector((2.02/dims.x,.86/dims.y,factor))
    offset=Vector(((hi.x+lo.x)/2,(hi.y+lo.y)/2,lo.z))
    for v in mesh.data.vertices:v.co=(v.co-offset)*scale
    mesh.name='Observatory_'+asset
    mesh.data.calc_loop_triangles()
    before=len(mesh.data.loop_triangles)
    modifier=mesh.modifiers.new('Preserve UV silhouette','DECIMATE')
    modifier.ratio=.84 if asset!='arch' else .68
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    mesh.data.calc_loop_triangles()
    for poly in mesh.data.polygons:poly.use_smooth=True
    for m in mesh.data.materials:
        if not m or not m.node_tree:continue
        shader=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        for field,value in [('Metallic',.12),('Roughness',.76)]:
            if asset=='chest':continue
            socket=shader.inputs[field]
            for link in list(socket.links):m.node_tree.links.remove(link)
            socket.default_value=value
        for n in m.node_tree.nodes:
            if n.type=='NORMAL_MAP':n.inputs['Strength'].default_value=.68
    dest=OUT/(asset+'.glb')
    bpy.ops.export_scene.gltf(filepath=str(dest),export_format='GLB',use_selection=True)
    info={'id':asset,'input_bytes':src.stat().st_size,'input_triangles':before,'input_dimensions_blender':list(dims),
          'final_triangles':len(mesh.data.loop_triangles),'height_m':HEIGHT[asset],'uv_layers':len(mesh.data.uv_layers),
          'images':[(im.name,list(im.size)) for im in bpy.data.images if im.has_data],
          'bytes':dest.stat().st_size,'blender_seconds':round(time.monotonic()-start,3)}
    (ROOT/f'reports/SPRINT-01A/art/{asset}-finish.json').write_text(json.dumps(info,indent=2),encoding='utf-8')
for name in sys.argv[sys.argv.index('--')+1:]:finish(name)

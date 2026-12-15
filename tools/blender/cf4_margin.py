"""Sample the unmodified UV side of each eyelid seam as a circular edge profile."""
from pathlib import Path
import bpy, json, math
from mathutils import Vector
import bmesh

root=Path('.local/CF4').resolve()
for k,x,y in [('Troll',1322,4053),('Orc',4032,4032)]:
 bpy.ops.wm.open_mainfile(filepath=str(root/(k+'Studio.blend')))
 obj=max((a for a in bpy.context.scene.objects if a.type=='MESH'),key=lambda a:len(a.data.vertices))
 bm=bmesh.new();bm.from_mesh(obj.data)
 uv=bm.loops.layers.uv.active
 center=Vector((x,y))
 records=[]
 for face in bm.faces:
  for loop in face.loops:
   q=loop[uv].uv*4096-center
   if abs(q.length-31)>.05:continue
   if abs((loop.link_loop_next[uv].uv*4096-center).length-31)>.05:continue
   other=next(j for j in loop.edge.link_loops if j.face!=face)
   v=other.link_loop_next
   assert v.vert==loop.vert
   p=v[uv].uv
   records.append(dict(angle=math.atan2(q.y,q.x),u=p.x,v=p.y))
 print('STATS edge samples',k,len(records))
 assert len(records)>40
 (root/'Import'/k/'Margin.json').write_text(json.dumps(dict(samples=records)))
 bm.free()
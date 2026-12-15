import bpy,sys,numpy as np,math,json
from pathlib import Path
from mathutils import Vector,Matrix
from math import pi
R=Path.cwd()
p=R/'reports/U09-CF/review/cp003'
r=R/'.local/CF3'
k=sys.argv[-1]
H=2.2 if k=='Orc' else 2.4
def bounds(o):
 co=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('co',co)
 m=np.array(o.matrix_world)
 return co.reshape(-1,3)@m[:3,:3].T+m[:3,3]
def view(o,st,spot=0):
 s=bpy.context.scene
 s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=2;s.cycles.use_denoising=False
 s.view_settings.view_transform='Standard'
 c=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Cam',c);s.collection.objects.link(cam);s.camera=cam
 cam.rotation_euler=(pi/2,0,0);c.type='ORTHO'
 if not s.world:s.world=bpy.data.worlds.new("World")
 s.world.use_nodes=False;s.world.color=(.024,.033,.047)
 old=o.data.materials[0]
 bs=next(n for n in old.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 tex=bs.inputs['Base Color'].links[0].from_node.image
 mat=bpy.data.materials.new('Raw');mat.use_nodes=True
 t=mat.node_tree;t.nodes.clear()
 im=t.nodes.new('ShaderNodeTexImage');im.image=tex
 e=t.nodes.new('ShaderNodeEmission');t.links.new(im.outputs['Color'],e.inputs['Color'])
 t.links.new(e.outputs[0],t.nodes.new('ShaderNodeOutputMaterial').inputs[0]);o.data.materials[0]=mat
 for name,z,span in [(st,H-.165,.44)]+([(st+'Full',H*.5,H*1.07)] if st=='Source' else []):
  cam.location=(0,-6,z);c.ortho_scale=span*16/9
  s.render.resolution_x=2560 if span<1 else 1920;s.render.resolution_y=1440 if span<1 else 1080;s.render.resolution_percentage=100
  s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGB'
  s.render.filepath=str(p/(k+name+'.png'));bpy.ops.render.render(write_still=True)
 o.data.materials[0]=old
 bpy.data.objects.remove(cam,do_unlink=True)
def source():
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.gltf(filepath=str(r/(k+'PBR.glb')),merge_vertices=True)
 o=next(ob for ob in bpy.context.scene.objects if ob.type=='MESH')
 co=bounds(o);lo=co.min(0);hi=co.max(0)
 shift=Vector((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2]))
 o.matrix_world=Matrix.Scale(H/(hi[2]-lo[2]),4)@Matrix.Translation(shift)@o.matrix_world
 bpy.context.view_layer.update()
 print('STATS',k,lo,hi,len(co),len(o.data.polygons),flush=True)
 return o
if __name__=='__main__':view(source(),'Source')

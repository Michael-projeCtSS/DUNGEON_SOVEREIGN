"""Fitted, removable hair, diadem and eyes for the private HERO-MAGE bind pose."""
import bpy,json,math,random
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
random.seed(331)
root=Path.cwd()
out=root/'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/CFMesh/Court'
body=next(o for o in bpy.context.scene.objects if o.type=='MESH')
world=[body.matrix_world@v.co for v in body.data.vertices]
tree=BVHTree.FromPolygons(world,[p.vertices[:] for p in body.data.polygons],all_triangles=True)
def surface(x,z):
 hit=tree.ray_cast(Vector((x,-.4,z)),Vector((0,1,0)))[0]
 if hit is None:raise ValueError((x,z))
 return hit.y
def flush(name):
 global verts,faces,uv
 mesh=bpy.data.meshes.new(name)
 mesh.from_pydata(verts,[],faces);mesh.update()
 layer=mesh.uv_layers.new(name='Atlas')
 for l in mesh.loops:layer.data[l.index].uv=uv[l.vertex_index]
 for p in mesh.polygons:p.use_smooth=True
 o=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(o)
 for ob in bpy.context.selected_objects:ob.select_set(False)
 o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_tspace=True)
 if name=='Sunweave':
  m=o.modifiers.new('Far','DECIMATE');m.ratio=.143
  bpy.ops.export_scene.fbx(filepath=str(out/'SunweaveFar.fbx'),use_selection=True,object_types={'MESH'},bake_anim=False,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_tspace=True)
  o.modifiers.remove(m)
 fit[name]=dict(vertices=len(verts),triangles=len(faces)*2)
 verts=[];faces=[];uv=[]
verts=[];faces=[];uv=[];fit={}
def grid(n,m,fn):
 base=len(verts)
 for i in range(n+1):
  for j in range(m+1):
   p,u,v=fn(i/n,j/m)
   verts.append(tuple(p));uv.append((u,v))
   if i*j:
    a=base+(m+1)*i+j;faces.append((a-m-2,a-m-1,a,a-1))
def lock(points,width,thick,kind=0,steps=32,sides=12,axis=(1,0,0),tip=.025):
 ctrl=[Vector(x) for x in points];n=len(ctrl)-1
 def path(t):
  d=min(n-1,int(t*n));s=t*n-d
  a,b,c,e=[ctrl[min(n,max(0,d+k))] for k in (-1,0,1,2)]
  return .5*(2*b+(-a+c)*s+(2*a-5*b+4*c-e)*s**2+(-a+3*b-3*c+e)*s**3)
 u=Vector(axis);phase=random.uniform(0,.1)
 def sample(t,q):
  nonlocal u
  center=path(t)
  v=(path(min(t+.001,1))-path(max(t-.001,0))).normalized()
  z=v.cross(u).normalized();u=z.cross(v).normalized()
  a=q*2*pi
  size=tip+(1-tip)*sin(t*pi)**.55
  if kind==0:size*=1+.04*cos(5*a+2*t)+.02*sin(9*a-2*t)
  pos=center+size*(u*(width*cos(a))+z*(thick*sin(a)))
  return pos, .012+.976*q, [.02+.45*t+phase,.63+.10*t,.78+.07*t,.88+.05*t][kind]
 grid(steps,sides,sample)
# Crown hair, individual flowing curved locks anchored to measured scalp
for side in [-1,1]:
 for j in range(11):
  t=j/10
  x=side*(.004+.074*t)
  z=1.849-.025*t*t+.004*sin(pi*t)
  y=surface(x,z)
  lock([(x,y+.006,z-.001),(x+side*.013,y-.009,z+.012),(side*(.034+.060*t),-.083,1.906-.067*t*t),(side*(.042+.056*t),.002,1.914-.060*t*t),(side*(.032+.046*t),.073,1.872-.049*t),(side*.011,.099,1.854)],.015,.012,axis=(1,0,-side*t))
 for i in range(5):
  t=i/4
  lock([(side*.061,-.108,1.853+.012*t),(side*.088,-.086,1.795+.043*t),(side*.100,-.020,1.799+.037*t),(side*.085,.054,1.81+.031*t),(side*.036,.107,1.84+.035*t)],.012,.009,axis=(0,0,1))
 for j in range(4):
  t=j/3
  lock([(side*.005,-.140,1.839+t*.014),(side*.008,-.118,1.894+t*.007),(side*.013,-.052,1.912+t*.006),(side*.011,.037,1.906+t*.005),(side*.009,.091,1.865)],.012,.011,axis=(1,0,0))
 # Fine tapered temple strands
 for i in range(3):
  lock([(side*(.046+.007*i),-.125,1.857),(side*(.074+.006*i),-.120+.007*i,1.822),(side*(.083+.003*i),-.105+.004*i,1.771),(side*(.075+.002*i),-.112+.004*i,1.727),(side*(.067+.007*i),-.128,1.688+.014*i)],.008,.005,steps=26)
 # swept chignon
 for j in range(7):
  p=j*pi/7
  lock([(.018*side,.081,1.826),(.064*side*cos(p),.105,1.865+.061*side*sin(p)),(.050*side*cos(p+.9),.145,1.868+.045*side*sin(p+.9)),(.006*side,.163,1.87),(.003,.128,1.845)],.019,.016,axis=(1,0,0))
flush('Sunweave')
# Separate gold headpiece
for side in (-1,1):
 for j in range(2):
  lock([(0,-.161,1.816),(.032*side,-.160,1.826+j*.014),(.065*side,-.137,1.84+j*.013),(.093*side,-.093,1.846+j*.012),(.107*side,-.034,1.835+j*.013),(.092*side,.044,1.846)],.0038,.0032,1,axis=(0,0,1),tip=.36)
 for j in range(3):
  x=.019*j
  lock([(side*(.010+x),-.162+.010*j,1.821+.006*j),(side*(.020+x),-.167+.008*j,1.836+.007*j),(side*(.029+x),-.160+.007*j,1.858+.007*j)],.005,.0028,1,steps=14,axis=(1,0,0))
 lock([(0,-.166,1.800),(.012*side,-.166,1.821),(.002*side,-.159,1.848)],.0024,.0022,1,16,8,tip=.5)
lock([(0,-.165,1.803),(0,-.168,1.821),(0,-.163,1.843)],.009,.005,2,steps=8,sides=8)
flush('Meridian')
# Conforming cornea and hand-authored iris map. Corners follow the source eyelids.
for side in [-1,1]:
 def eye(t,q):
  a=2*t-1;b=2*q-1
  x=side*(.0345+.0128*a)
  z=1.7772+.0016*a+.00565*b*max(.0001,1-a*a)**.65
  y=surface(x,z)-.00065-.0021*(1-a*a)*(1-b*b)
  return (x,y,z),.5+side*.475*a,.965+.030*b*max(.0001,1-a*a)**.65
 grid(30,12,eye)
flush('Iris')
fit['head']=list(body.find_armature().matrix_world@body.find_armature().data.bones['mixamorig:Head'].head_local)
fit['eyes']=[[x,surface(x,1.7772),1.7772] for x in [-.0345,.0345]]
fit['hairline_z']=1.849
fit['material']='Sunweave 2048, atlas UV'
(root/'reports/U09-CF/review/cp002/fit.json').write_text(json.dumps(fit,indent=2))
# Procedural pigment and fine fibres, one atlas. Color computed directly at native resolution.
N=2048
x=(np.arange(N)+.5)/N
y=x[:,None]
base=np.zeros((N,N,4),dtype='float32')
for i,v in enumerate(x):
 f=x*2*pi+.32*sin(11*v)+.048*np.sin(21*x+v*22)
 val=.73+.092*np.cos(5*f)+.036*np.cos(13*f+4*v)+.047*np.cos(52*f+8*v)+.019*np.sin(172*f+1.1*v)
 col=np.array([.89,.776,.53])[None,:]*val[:,None]+np.array([.16,.155,.14])[None,:]*np.clip(val[:,None],0,1)**4
 if .60<v<.76:col=np.tile([.91,.54,.128],(N,1))
 if .76<=v<.87:col=np.tile([.025,.63,.64],(N,1))
 if v>.932:
  xx=(x-.50)/.475;yy=(v-.965)/.03
  d=np.sqrt((xx*2.15)**2+yy**2)
  col=np.tile([.57,.54,.49],(N,1))*max(.36,1-.34*yy)
  col[d<.96]=[.035,.059,.073]
  m=d<.81
  col[m]=np.array([.054,.4,.36])*(.75-.38*yy+.18*np.sin(36*np.arctan2(yy,xx[m])))[:,None]
  col[d<.40]=[.026,.025,.042]
  col[((xx+.16)*2.15)**2+(yy-.32)**2<.036]=[1,.98,.89]
 base[i,:,:3]=np.clip(col,0,1)**2.2;base[i,:,3]=1
im=bpy.data.images.new('Sunweave',width=N,height=N,float_buffer=True)
im.pixels.foreach_set(base.ravel());im.filepath_raw=str(out/'Sunweave.png');im.file_format='PNG';im.save()
for obj in bpy.context.scene.objects:
 if obj.type=='MESH' and obj!=body:
  mat=bpy.data.materials.new(obj.name+' Pigment')
  mat.use_nodes=True;mat.use_backface_culling=False
  node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=im
  mat.node_tree.links.new(node.outputs['Color'],next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'])
  obj.data.materials.append(mat)
  obj.parent=body.find_armature();obj.parent_type='BONE';obj.parent_bone='mixamorig:Head'
  bpy.context.view_layer.update();obj.matrix_world=__import__('mathutils').Matrix.Identity(4)
im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(root/'.local/CF2/MageCourt.blend'))
print(fit)
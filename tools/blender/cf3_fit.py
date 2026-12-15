"""Ray-fit the paired Ridgeguard vambraces in reference pose, metal assembled on one forearm per side."""
import sys
sys.path.insert(0,'tools/blender')
from cf3_reference import *
from math import sin,cos
bpy.ops.wm.open_mainfile(filepath=str(r/(k+'Bind.blend')))
o=next(a for a in bpy.context.scene.objects if a.type=='MESH')
arm=o.find_armature()
out=r/'Import'/k
N=2048
# Four swatches on one UV sheet. Hammered bronze, teal, shaded leather, inset stone.
a=np.empty((N,N,4),'f');a[:,:,3]=1
rng=np.random.default_rng(819)
Y,X=np.mgrid[0:N//4,0:N].astype('f')
for i,col in enumerate([(.22,.098,.054),(.15,.256,.289),(.89,.59,.22),(.17,.95,.77) if k=='Troll' else (1,.29,.034)]):
 t=rng.normal(size=Y.shape)*.035+np.cos(.025*X+np.sin(.02*Y))*.018+np.sin(.076*Y+.4*np.sin(.018*X))*.026
 t+=.11*np.sin(Y*.0062)+.052*np.sin(.014*X+Y*.005)
 t-=.21*(np.cos(Y*.108+X*.41+.14*np.sin(X))>.997)*(np.sin(X/30)>.5)
 a[i*512:(i+1)*512,:,:3]=np.array(col)*(1+t[:,:,None])
im=bpy.data.images.new('Ridgeguard',width=N,height=N,alpha=False);im.pixels.foreach_set(np.clip(a,0,1).ravel())
im.filepath_raw=str(out/'Ridge.png');im.file_format='PNG';im.save();im.pack()
mat=bpy.data.materials.new('Ridge');mat.use_nodes=True
tree=mat.node_tree;t=tree.nodes.new('ShaderNodeTexImage');t.image=im
tree.links.new(t.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
stats={}
for side in ('Left','Right'):
 def joint(id):return arm.matrix_world@arm.data.bones['mixamorig:'+side+id].head_local
 hand=joint('Hand');elbow=joint('ForeArm')
 d=hand-elbow;axis=d.normalized()
 u=Vector((0,-1,0));u=(u-u.dot(axis)*axis).normalized();v=axis.cross(u)
 def direction(theta):return u*cos(theta)+v*sin(theta)
 n=64
 def cast(s,theta):
  a=direction(theta);x=elbow+float(s)*d
  hit,pos,_,_=o.ray_cast(x+.25*a,-a,distance=.33)
  return (pos-x).dot(a) if hit else 0
 vals=np.array([[cast(s,j*2*pi/n) for j in range(n)] for s in np.linspace(.265,.895,19)])
 print('STATS fit',side,vals.min(),vals.max(),flush=True)
 assert vals.min()>.012
 # Smooth uneven sampling radially and retain skin clearance.
 radii=np.maximum.reduce([np.roll(vals,t,1) for t in [-2,-1,0,1,2]])
 radii=np.maximum(radii,np.maximum(radii.clip(.01)[np.maximum(0,np.arange(19)-1)],radii[np.minimum(18,np.arange(19)+1)]))
 def point(s,th,h):
  t=np.clip((s-.265)/.035,0,17.999);i=int(t);j=th*n/(2*pi)%n;l=int(j)
  q=(1-t+i)*radii[i]+(t-i)*radii[i+1]
  radius=q[l%n]*(1-j+l)+q[(l+1)%n]*(j-l)
  return elbow+d*s+direction(th)*(float(radius)+.0045+h)
 V=[];F=[];UV=[]
 def quad(ids,color,x,y,dx,dy):
  F.append(ids);UV.extend([(.01+.98*xx,(color+.04+.92*yy)*.25) for xx,yy in ((x,y),(x+dx,y),(x+dx,y+dy),(x,y+dy))])
 def shell(left,right,h,color,thick=.006):
  start=len(V)
  steps=32
  for j in range(steps):
   th=j*2*pi/steps
   l=left(th);u1=right(th)
   for s,off in [(l,h),(l,h+thick*.68),(l+.007,h+thick),(u1-.007,h+thick),(u1,h+thick*.68),(u1,h),(u1-.007,h-.0006),(l+.007,h-.0006)]:
    V.append(tuple(point(s,th,off)))
  for j in range(steps):
   for i in range(8):
    A=start+j*8;B=start+((j+1)%steps)*8
    quad([A+i,B+i,B+(i+1)%8,A+(i+1)%8],color,j/steps,i/8,1/steps,1/8)
 # Layer fitted short continuous bands to accommodate the changing radius.
 for i in range(13):
  s=.29+i*.042
  shell(lambda t:s,lambda t:s+.046,0,0,.005)
 for i in range(3):
  def line(t):return .32+i*.142+.052*(1-abs(cos(3*t)))
  shell(line,lambda t:line(t)+.138,.005+i*.001,1,.007)
  shell(line,lambda t:line(t)+.023,.012+i*.001,2,.0035)
 for s in [.29,.784]:
  shell(lambda t:s,lambda t:s+.044,.005,2,.01)
  shell(lambda t:s+.016,lambda t:s+.027,.015,0,.002)
 # A recessed lozenge with a raised stepped ferrule on the outward ridge.
 for sector in range(3):
  theta=sector*2*pi/3
  first=len(V)
  for width,h in [(1,.011),(1,.018),(.92,.023),(.72,.023),(.59,.017),(.52,.026),(.03,.036)]:
   for j in range(4):
    V.append(tuple(point(.553+width*.148*sin(j*pi/2),theta+width*.322*cos(j*pi/2),h)))
  for i in range(6):
   for j in range(4):
    a0=first+i*4+j;b=first+i*4+(j+1)%4
    quad([a0,b,b+4,a0+4],2 if i<4 else 3,j/4,i/6,.25,1/6)
  quad([first+24+i for i in range(4)],3,.44,.44,.12,.12)
 m=bpy.data.meshes.new(side+'Ridge');m.from_pydata(V,[],F);m.update()
 layer=m.uv_layers.new();layer.data.foreach_set('uv',np.asarray(UV,'f').ravel())
 m.materials.append(mat)
 obj=bpy.data.objects.new(m.name,m);bpy.context.scene.collection.objects.link(obj)
 bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
 bpy.ops.export_scene.fbx(filepath=str(out/(side+'Ridge.fbx')),use_selection=True,bake_anim=False,axis_forward='-Z',axis_up='Y',use_tspace=True,path_mode='STRIP')
 obj.parent=arm;obj.parent_type='BONE';obj.parent_bone='mixamorig:'+side+'ForeArm'
 bpy.context.view_layer.update();obj.matrix_world=Matrix.Identity(4)
 stats[side]=dict(tri=2*len(F),samples=vals.size,minimumRadius=float(vals.min()),maximumRadius=float(vals.max()))
(p/(k+'Fit.json')).write_text(json.dumps(stats,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(r/(k+'Fitting.blend')))

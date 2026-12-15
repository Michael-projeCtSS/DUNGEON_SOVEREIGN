"""Fitted socket rims, independent eyes, selective LODs, jaw and lids."""
import sys
sys.path.insert(0,'tools/blender')
from cf3_reference import *
import bmesh
from math import sin,cos,sqrt,atan2
bpy.ops.wm.open_mainfile(filepath=str(r/(k+'Bind.blend')))
o=next(a for a in bpy.context.scene.objects if a.type=='MESH')
arm=o.find_armature()
portrait='--portrait' in sys.argv
if portrait:
 r=Path('.local/CF4').resolve();p=Path('reports/U09-CF/review/cp004')
out=r/'Import'/k
out.mkdir(exist_ok=True,parents=True)
orc=k=='Orc'
stats=dict(id=k,height=H,bones=len(arm.data.bones),lod=[],unweighted=sum(sum(g.weight for g in v.groups)<.99 for v in o.data.vertices))
def select(obj):
 bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
def export(name):
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',axis_forward='-Z',axis_up='Y',use_tspace=True,path_mode='STRIP',use_mesh_modifiers=False)
if portrait and not orc:
 from cf4_hand import fingers
 fingers(o,arm,stats)
# Full UV sphere with its own pivot. The small pupil is baked in polar coordinates on the front hemisphere.
def iris():
 N=1024
 y,x=np.mgrid[0:N,0:N].astype('f')/(N-1)*2-1
 a=np.arctan2(y,x);rho=np.hypot(x,y)/(.397 if orc else .474)
 if portrait:rho*=.94
 lines=np.sin(81*a+.9*np.sin(23*a)+1.2*rho)+.6*np.cos(163*a-3*rho)+.5*np.sin(40*a+2*rho)
 f=np.clip(.91-.48*rho+.115*lines+.12*np.cos(rho*22),0,1)
 base=np.array([.88,.75,.56]) if orc else np.array([.81,.80,.69])
 if portrait:base*=.87
 pix=base*(1-.32*np.minimum(rho/3,1)[:,:,None]**2)
 hue=np.array([1.,.51,.09]) if orc else np.array([1.,.72,.27])
 if portrait:hue=np.array([.93,.44,.105]) if orc else np.array([.81,.58,.24])
 pix[rho<1]=[.12,.06,.025]
 hit=(rho<.908)&(rho>.43)
 pix[hit]=f[hit,None]*hue+[.21,.075,.016]
 pix[rho<=.43]=[.043,.021,.017]
 pix[((x+.088)**2+(y-.123)**2)<.0017]=[1,.965,.8]
 if portrait:
  pix[rho<=.49]=[.035,.018,.017]
  pix*=np.clip(.95-y[:,:,None]*.71,.32,1.0)
  pix[((x+.088)**2+(y-.123)**2)<.00094]=[1,.965,.8]
 im=bpy.data.images.new('Iris',width=N,height=N,alpha=False)
 rgba=np.ones((N,N,4),'f');rgba[:,:,:3]=np.clip(pix,0,1)
 im.pixels.foreach_set(rgba.ravel());im.filepath_raw=str(out/'Iris.png');im.file_format='PNG';im.save();im.pack()
 return im
tex=iris()
material=bpy.data.materials.new('Iris');material.use_nodes=True
tree=material.node_tree
t=tree.nodes.new('ShaderNodeTexImage');t.image=tex
tree.links.new(t.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
eyes=[]
zc=H-(.150 if orc else .157)
xc=.051 if orc else .049
rad=.024 if orc else .025
cy=-.0977 if orc else -.0005
for side in [-1,1]:
 center=(side*xc,cy,zc)
 bpy.ops.mesh.primitive_uv_sphere_add(segments=48,ring_count=32,radius=rad,location=center)
 eye=bpy.context.object;eye.name='Eye'+('L' if side>0 else 'R')
 for v in eye.data.polygons:v.use_smooth=True
 uv=eye.data.uv_layers.active
 for loop in eye.data.loops:
  v=eye.data.vertices[loop.vertex_index].co/rad
  uv.data[loop.index].uv=(.5+.499*v.x,.5+.499*v.z) if v.y<=0 else (.01,.01)
 eye.data.materials.append(material)
 eyes.append(eye)
 # Local origin in the file, placement stored independently for head sockets.
 eye.location=(0,0,0)
 if side==1:export('Eye')
 eye.location=center
 world=eye.matrix_world.copy();world.translation=Vector(center)
 eye.parent=arm;eye.parent_type='BONE';eye.parent_bone='mixamorig:Head'
 bpy.context.view_layer.update();eye.matrix_world=world
stats['eyes']=[xc,cy,zc,rad]
def sockets(obj,animate):
 m=obj.data
 bm=bmesh.new();bm.from_mesh(m)
 uv=bm.loops.layers.uv.active;deform=bm.verts.layers.deform.verify()
 hg=obj.vertex_groups['mixamorig:Head'].index
 moves=[]
 if portrait:
  cx,cz=(4032,4032) if orc else (1322,4053)
  a=np.empty(len(m.loops)*2,np.float32);m.uv_layers.active.data.foreach_get('uv',a)
  a=a.reshape((-1,3,2))*4096
  assert not np.any(np.all(a.min(1)<[cx+39,cz+39],1)&np.all(a.max(1)>[cx-39,cz-39],1))
  stats['atlas_patch']=[cx,cz,78]
 for side in (-1,1):
  x=xc*side
  def local(co):
   dx=co.x-x
   return dx,co.z-zc-side*dx*(.025 if orc else .133)
  def score(co):
   u,v=local(co)
   return (u/(.022 if orc else .026))**2+(v/(.0103 if orc else .0142))**2
  # Sample clean skin on the ridge, outside the painted iris. Interpolate within
  # the selected triangle so no eyelid quad crosses an atlas island boundary.
  patches=[]
  for dz in [-.019,.021]:
   if portrait:dz*=1.24
   sample=min((f for f in bm.faces if (c:=f.calc_center_median()).y<cy and abs(c.z-zc-dz)<.015 and abs(c.x-x)<.018 and len(f.loops)==3),key=lambda f:(f.calc_center_median().x-x)**2+(f.calc_center_median().z-zc-dz)**2)
   patches.append([l[uv].uv.copy() for l in sample.loops])
  if portrait:
   # Include the painted lash margin and fit the new lids to the globe.
   def score(co):
    u,v=local(co)
    return (u/(.024 if orc else .029))**2+(v/(.0122 if orc else .0175))**2
  region=[f for f in bm.faces if (c:=f.calc_center_median()).y<cy-.005 and abs(c.z-zc)<.028 and abs(c.x-x)<.035 and score(c)<1]
  assert region,'no socket'
  removed=set(region)
  # Fill single-triangle notches to avoid branched boundary loops.
  for _ in range(3):
   extra={n for f in removed for e in f.edges for n in e.link_faces if n not in removed and sum(any(u in removed for u in w.link_faces) for w in n.edges)>=2}
   if not extra:break
   removed.update(extra)
  edges={e for f in removed for e in f.edges if any(n not in removed for n in e.link_faces)}
  bmesh.ops.delete(bm,geom=list(removed),context='FACES')
  chain={}
  for e in edges:
   l=e.link_loops[0];chain[l.link_loop_next.vert]=l.vert
  start=next(iter(chain));vs=[start]
  while chain[vs[-1]]!=start and len(vs)<=len(chain):vs.append(chain[vs[-1]])
  assert len(vs)>=8 and len(vs)==len(chain),(len(vs),len(chain))
  # Evenly sampled lid arcs, joined directly to the skin, matching orientation at both corners.
  dx,dz=local(vs[0].co)
  initial=atan2(dz*2,dx)
  sign=1 if sum((v.co.x-x)*(vs[(i+1)%len(vs)].co.z-zc)-(v.co.z-zc)*(vs[(i+1)%len(vs)].co.x-x) for i,v in enumerate(vs))>0 else -1
  if portrait:
   # Align the inner loop to the whole socket, not one noisy boundary vertex.
   phases=[]
   for j,v in enumerate(vs):
    xx,zz=local(v.co)
    phases.append(atan2(zz*(1.97 if orc else 1.66),xx)-sign*j*2*pi/len(vs))
   initial=atan2(sum(sin(t) for t in phases),sum(cos(t) for t in phases))
   # Fair the sawtooth after cutting triangles. Keep the exterior UV boundary fixed.
   for _ in range(3):
    dst=[v.co*.52+(vs[j-1].co+vs[(j+1)%len(vs)].co)*.24 for j,v in enumerate(vs)]
    for v,d in zip(vs,dst):v.co=d
  prev=vs
  for ring,weight in enumerate([.25,.55,.84,1.,1.] if portrait else [.33,.68,.94,1.,1.]):
   new=[]
   for j,v in enumerate(vs):
    a=initial+sign*j*2*pi/len(vs)
    dx=cos(a)*(.0168 if orc else .0194)
    mid=side*dx*(.025 if orc else .133)
    dz=sin(a)*(.0060 if orc else .0091)*(1-.18*abs(cos(a)))+mid
    if portrait:
     mid+=.0006-.0013*(1-cos(a)**2)
     dz=mid+sin(a)*(.0065 if orc else .0082)*(1-.24*abs(cos(a)))
    yy=cy-sqrt(max(.00001,rad**2-dx*dx-dz*dz))
    point=v.co.lerp(Vector((x+dx,yy,zc+dz)),weight)
    if portrait:
     # Interpolate from a smoothed outer rim into a rounded inner fold.
     outer=sum((vs[(j+d)%len(vs)].co for d in (-2,-1,0,1,2)),Vector())/5
     point=outer.lerp(Vector((x+dx,yy,zc+dz)),weight)
    point.y-= [0,.0013,.0009,.00032,-.004][ring]
    if ring<4:
     point.y=min(point.y,cy-sqrt(max(0,rad**2-(point.x-x)**2-(point.z-zc)**2))-.00045)
    w=bm.verts.new(point);w[deform][hg]=1;new.append(w)
    closed=point.copy();closed.z=point.z*(1-weight)+(zc+mid-.001-.0001*sin(a))*weight
    closed.y=min(closed.y,cy-sqrt(max(0,rad**2-(point.x-x)**2-(closed.z-zc)**2))-.0014) if ring<4 else closed.y
    if portrait:
     line=zc+mid-.0012*(1-cos(a)**2)
     closed.z=point.z*(1-weight)+(line-.00048*sin(a))*weight
     # Sweep the lid forward so no linear blend intersects the cornea midway.
     if ring<4:closed.y=cy-sqrt(max(0,rad**2-(point.x-x)**2-(closed.z-zc)**2))-.00135
     if ring==0:closed.y=min(closed.y,point.y)
    moves.append((w,closed))
   for j in range(len(vs)):
    a,b=prev[j-1],prev[j];f=bm.faces.new((a,b,new[j],new[j-1]));f.smooth=True
    if portrait:
     # The local skin patch is baked into verified empty atlas space.
     for l,row,col in zip(f.loops,[ring,ring,ring+1,ring+1],[j-1,j,j,j-1]):
      theta=initial+sign*col*2*pi/len(vs)
      radius=(31,27,22,17,13,10)[row]
      l[uv].uv=((cx+radius*cos(theta))/4096,(cz+radius*sin(theta))/4096)
     continue
    # Keep UV inside the patch throughout the blink.
    A,B,C=patches[int((new[j].co.z+new[j-1].co.z)*.5>zc)]
    for l,row,col in zip(f.loops,[ring,ring,ring+1,ring+1],[j-1,j,j,j-1]):
     l[uv].uv=A+(B-A)*(.27+.18*cos(initial+sign*col*2*pi/len(vs)))+(C-A)*(.12+.08*row)
   prev=new
  # Return the underside of the lid behind the globe.
  pole=bm.verts.new((x,cy+rad*.67,zc));pole[deform][hg]=1
  for j in range(len(prev)):
   f=bm.faces.new((prev[j-1],prev[j],pole))
   for l,q in zip(f.loops,[(.01,.01),(.011,.01),(.0105,.011)]):l[uv].uv=q
  print('STATS socket',side,len(vs),flush=True)
 bm.verts.index_update();updates=[(v.index,co) for v,co in moves]
 bm.normal_update();bm.to_mesh(m);bm.free();m.update()
 if animate:
  obj.shape_key_add(name='Basis')
  key=obj.shape_key_add(name='Blink',from_mix=False);key.value=0
  for i,co in updates:key.data[i].co=co
  jaw=obj.shape_key_add(name='JawFlex',from_mix=False);jaw.value=0
  for v in m.vertices:
   x,y,z=v.co
   if abs(x)<.096 and H-.34<z<H-.245 and y<cy-.003:
    t=min(1.,(H-.245-z)/.044)*min(1.,(cy-.003-y)/.046)*min(1.,(.096-abs(x))/.032)
    jaw.data[v.index].co+=Vector((0,.002,-.009))*t
base=o.data
def active(obj):
 select(obj)
for i,ratio in [(1,.40),(2,.155),(0,1)]:
 select(o)
 if i:
  o.data=base.copy()
  dec=o.modifiers.new('Gameplay','DECIMATE');dec.ratio=ratio
  bpy.ops.object.modifier_move_to_index(modifier=dec.name,index=0)
  bpy.ops.object.modifier_apply(modifier=dec.name)
  bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4)
  bpy.ops.object.vertex_group_normalize_all(lock_active=False)
 sockets(o,i==0)
 m=o.data;m.calc_loop_triangles()
 stats['lod'].append(dict(heightBands=np.histogram(bounds(o)[:,2],bins=10)[0].tolist(),lod=i,tri=len(m.loop_triangles),verts=len(m.vertices),uv=len(m.uv_layers),over4=sum(sum(g.weight>.0001 for g in v.groups)>4 for v in m.vertices)))
 if portrait:
  lod=stats['lod'][-1]
  lod.update(unweighted=sum(sum(g.weight for g in v.groups)<.99 for v in m.vertices),
             badUV=sum(not (0<=u.uv.x<=1 and 0<=u.uv.y<=1) for u in m.uv_layers.active.data))
  assert lod['unweighted']==0 and lod['over4']==0
 print('STATS',stats['lod'][-1],flush=True)
 arm.select_set(True);export('Body'+str(i))
 if i:
  old=o.data;o.data=base;bpy.data.meshes.remove(old)
(p/(k+'Bind.json')).write_text(json.dumps(stats,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(r/(k+'Studio.blend')))
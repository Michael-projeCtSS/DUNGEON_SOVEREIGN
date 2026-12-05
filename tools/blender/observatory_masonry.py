"""Original layered masonry, cast bronze, pennants and astronomical instruments."""
import math
import sys
import time
from pathlib import Path
import bpy
sys.path.insert(0,str(Path(__file__).parent))
import generate_room_kit as kit
from generate_room_kit import box, cone, rock, rod, finish
kit.OUT=kit.ROOT/'assets/generated/s01a'
kit.OUT.mkdir(exist_ok=True,parents=True)
TAU=math.tau

def surface(name,vs,faces,mat,smooth=False):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vs,[],faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    for face in mesh.polygons:face.use_smooth=smooth
    return finish(obj,name,mat)

def lathe(name,xy,rings,mat,n=24):
    vs=[];fs=[]
    for z,r in rings:
        for i in range(n):
            a=TAU*i/n
            vs.append((xy[0]+r*math.cos(a),xy[1]+r*math.sin(a),z))
    for j in range(len(rings)-1):
        for i in range(n):
            k=j*n+i;b=j*n+(i+1)%n
            fs.append((k,b,b+n,k+n))
    fs.extend([tuple(reversed(range(n))),tuple(range(len(vs)-n,len(vs)))])
    return surface(name,vs,fs,mat,True)

def ring(name,at,r,t,mat,tilt=(0,0,0)):
    bpy.ops.mesh.primitive_torus_add(major_segments=40,minor_segments=6,location=at,rotation=tilt,major_radius=r,minor_radius=t)
    o=bpy.context.object
    for f in o.data.polygons:f.use_smooth=True
    return finish(o,name,mat)

def ribbon(name,points,widths,depth,mat):
    vs=[];fs=[]
    for i,(x,y,z) in enumerate(points):
        prev=points[max(0,i-1)];nxt=points[min(len(points)-1,i+1)]
        dx=nxt[0]-prev[0];dz=nxt[2]-prev[2];l=math.hypot(dx,dz) or 1
        wx=dz/l*widths[i]/2;wz=-dx/l*widths[i]/2
        vs.extend([(x-wx,y-depth/2,z-wz),(x+wx,y-depth/2,z+wz),(x+wx,y+depth/2,z+wz),(x-wx,y+depth/2,z-wz)])
    for i in range(len(points)-1):
        for k in range(4):fs.append((i*4+k,i*4+(k+1)%4,(i+1)*4+(k+1)%4,(i+1)*4+k))
    fs.extend([(3,2,1,0),tuple(range(len(vs)-4,len(vs)))])
    return surface(name,vs,fs,mat)

def wings(x,y,z,span):
    for side in (-1,1):
        pts=[(x,y,z),(x+side*.36*span,y,z+.09*span),(x+side*.72*span,y,z+.37*span),(x+side*span,y,z+.78*span)]
        ribbon('Chased wing',pts,[.06,.27*span,.19*span,.012],.085,'bronze')
        ribbon('Gilt ridge',[(a,b-.05,c) for a,b,c in pts],[.02,.04,.035,.01],.02,'gold')
    rock('Enamel eye',(x,y-.08,z+.08),(.10,.055,.15),'rune')

def wall():
    box('Socket',(0,0,.19),(2.0,.72,.38),'basalt',.07)
    for row in range(6):
        left=-1.0
        for width in ((.57,1.43) if row%2 else (1.33,.67)):
            box('Mortared slate',(left+width/2,0,.53+row*.43),(width-.016,.53,.425),['basalt','slate','ash'][(row+int(width*3))%3],.038)
            left+=width
    for x in [-.84,.84]:
        ribbon('Incurved moulding',[(x,0,.15),(x*.95,0,.8),(x*.88,0,1.7),(x*.78,0,2.38),(x*.52,0,2.89)],[.32,.27,.15,.19,.28],.75,'sand')
    box('Coping',(0,0,3.01),(2.01,.71,.22),'slate',.06)
    box('Bronze drip',(0,0,2.89),(2.0,.65,.065),'bronze')
    wings(0,-.32,1.86,.52)

def pillar():
    lathe('Octagonal drum',(0,0),[(0,.50),(.14,.55),(.39,.42),(.48,.46),(.57,.32),(2.34,.25),(2.60,.32),(2.70,.47),(2.85,.49),(3.04,.37),(3.13,.42)],'basalt',12)
    for z,r in [(.42,.42),(.62,.31),(2.58,.33),(2.85,.46),(3.10,.40)]:ring('Binding',(0,0,z),r,.039,'bronze')
    for s in [-1,1]:
        ribbon('Rising horn',[(s*.28,0,.3),(s*.30,0,1.5),(s*.38,0,2.5),(s*.57,0,3.43),(s*.46,0,3.70)],[.22,.13,.19,.15,.015],.30,'cap')
    wings(0,-.30,2.28,.34)

def entry():
    for s in [-1,1]:
        x=s*.86
        lathe('Gate jamb',(x,0),[(0,.31),(.28,.29),(.34,.24),(1.72,.17),(1.83,.24),(2.13,.20)],'slate',10)
        ribbon('Ogee archivolt',[(x,0,1.63),(s*.83,0,2.19),(s*.63,0,2.56),(s*.23,0,2.85),(0,0,3.02)],[.32,.30,.23,.22,.21],.45,'cap')
        for z,r in [(.31,.28),(1.72,.21),(2.02,.20)]:ring('Ferrule',(x,0,z),r,.035,'gold')
    wings(0,-.25,2.85,.51)
    box('Inlaid sill',(0,0,.026),(1.52,.62,.052),'bronze')

def beacon():
    lathe('Cast vessel',(0,0),[(0,.32),(.10,.40),(.18,.37),(.26,.22),(.40,.16),(.72,.12),(1.01,.16),(1.13,.28),(1.28,.41),(1.34,.42),(1.39,.36)],'bronze')
    for z,r in [(.13,.38),(.39,.16),(.84,.14),(1.32,.43)]:ring('Hammered gilt',(0,0,z),r,.032,'gold')
    for i in range(5):
        a=i*TAU/5
        pts=[(.18*math.cos(a),.18*math.sin(a),.78),(.34*math.cos(a),.34*math.sin(a),1.26),(.44*math.cos(a),.44*math.sin(a),1.54)]
        ribbon('Claw',pts,[.10,.12,.02],.085,'gold')
    for i in range(3):
        a=i*TAU/3
        o=lathe('Flame',(.09*math.cos(a),.09*math.sin(a)),[(1.34,.09),(1.48,.15),(1.64,.11),(1.82,.065),(1.96,.008)],'fire' if i==0 else 'ember',10)
        for v in o.data.vertices:
            h=v.co.z-1.34
            v.co.x+=math.sin(h*5+i)*h*.24;v.co.y+=h*h*.22
def dais():
    lathe('Celestial dais',(0,0),[(0,1.30),(.10,1.31),(.15,1.20),(.22,1.18),(.26,1.09),(.36,1.06),(.43,.98)],'basalt',32)
    for z,r in [(.12,1.24),(.22,1.16),(.425,.96)]:ring('Gilt bezel',(0,0,z),r,.031,'gold')
    for i in range(16):
        a=i*TAU/16
        o=box('Engraved index',(.86*math.cos(a),.86*math.sin(a),.435),(.18,.036,.014),'gold',.01)
        o.rotation_euler.z=a
def trap():
    lathe('Astrolabe socket',(0,0),[(0,.74),(.05,.70),(.09,.64)],'basalt',32)
    for r in [.30,.54,.67]:ring('Zodiac band',(0,0,.11),r,.027,'bronze')
    for i in range(8):
        a=i*TAU/8
        o=box('Luminous measure',(.42*math.cos(a),.42*math.sin(a),.106),(.22,.045,.02),'rune',.008)
        o.rotation_euler.z=a
    rock('Scrying glass',(0,0,.12),(.23,.23,.11),'rune')
def standard():
    rod('Crosspiece',(-.81,0,2.65),(.81,0,2.65),.058,'gold')
    vs=[];fs=[]
    for j in range(11):
        t=j/10
        for i in range(15):
            u=i/14;x=(u-.5)*1.44
            vs.append((x,-.12-.10*math.sin(u*math.pi*5+t)*(.4+t),2.64-t*(1.59+.47*(1-abs(u*2-1)))))
    for j in range(10):
        for i in range(14):
            k=j*15+i;fs.append((k,k+15,k+16,k+1))
    o=surface('Velvet folds',vs,fs,'cloth',True)
    mod=o.modifiers.new('Woven thickness','SOLIDIFY');mod.thickness=.025
    bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    wings(0,-.27,1.54,.48)
start=time.monotonic()
for name,fn in [('floor',lambda:box('Slate flag',(0,0,-.071),(1.997,1.997,.14),'paving',.012)),('wall',wall),('pillar',pillar),('entrance',entry),('torch',beacon),('dais',dais),('trap',trap),('standard',standard)]:
    kit.export(name,fn)
print('MASONRY_SECONDS',round(time.monotonic()-start,3))

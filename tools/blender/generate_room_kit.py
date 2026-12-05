"""Generate the eight original room modules and six scale figures in a fresh Blender process."""
import json
import math
import random
import time
from pathlib import Path
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets/generated/s01'
OUT.mkdir(parents=True, exist_ok=True)
rng = random.Random(1903)
palette = {
    'paving':'978775','ash':'655c60','mortar':'413d49','basalt':'525569','slate':'76747b',
    'sand':'aa7962','cap':'c09777','gold':'d29b46','bronze':'895536','wood':'71433a',
    'leather':'543938','cloth':'92394d','steel':'99b4c1','mail':'475572','ivory':'e9d8b0',
    'jade':'357f7e','rune':'34e7d2','fire':'ffb135','ember':'ff682c','violet':'7d558e',
    'face':'cb946e','ink':'2b2838','leaf':'54825c','blue':'496a9b'
}
mats = {}
def color(v):
    srgb=[int(v[i:i+2],16)/255 for i in (0,2,4)]
    return tuple(((c+.055)/1.055)**2.4 if c>.04045 else c/12.92 for c in srgb)+(1,)
for name,hex_value in palette.items():
    m=bpy.data.materials.new(name)
    if m.node_tree is None: m.use_nodes=True
    shader=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value=color(hex_value)
    shader.inputs['Roughness'].default_value=.76
    if name in ('gold','bronze','steel'):shader.inputs['Metallic'].default_value=.38
    if name in ('rune','fire','ember'):
        shader.inputs['Emission Color'].default_value=color(hex_value)
        shader.inputs['Emission Strength'].default_value=1.6
    mats[name]=m

def finish(o,name,mat):
    o.name=name
    o.data.materials.append(mats[mat])
    return o
def box(name,loc,size,mat,bevel=.035):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Chipped edges','BEVEL');mod.width=bevel;mod.segments=1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o,name,mat)
def cone(name,loc,r1,r2,h,mat,n=8):
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r2,depth=h,location=loc)
    return finish(bpy.context.object,name,mat)
def rock(name,loc,scale,mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=loc)
    o=bpy.context.object;o.scale=scale
    return finish(o,name,mat)
def rod(name,a,b,r,mat):
    axis=Vector(b)-Vector(a);o=cone(name,(Vector(a)+Vector(b))*.5,r,r,axis.length,mat)
    o.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
    return o
def band(name,x,y,z,width,h,mat):
    return box(name,(x,y,z),(width,width,h),mat)
def tile():
    box('Joint',(0,0,-.165),(1.99,1.99,.23),'mortar')
    slab=box('Slate flag',(0,0,-.057),(1.97,1.97,.115),'paving',.06)
    # Subtle facet variation along chipped bevels.
    slab.data.materials.append(mats['cap'])
    for face in slab.data.polygons:
        if .25<face.normal.z<.9 and rng.random()<.45:face.material_index=1
    for i in range(3):
        x=rng.uniform(-.72,.62);y=rng.uniform(-.7,.7)
        o=box('Mineral seam',(x,y,.002),(rng.uniform(.09,.30),.013,.003),'ash',0)
        o.rotation_euler.z=rng.uniform(-.8,.8)
def wall():
    box('Foot',(0,0,.12),(1.99,.54,.24),'mortar')
    for row in range(3):
        widths=(.59,1.37) if row%2 else (1.22,.74)
        x=-.985
        for width in widths:
            box('Ashlar',(x+width/2,0,.43+row*.43),(width,.46,.425),rng.choice(['basalt','sand','slate']),.045)
            x+=width+.018
    box('Cornice',(0,0,1.57),(1.99,.58,.19),'cap')
    box('Frieze',(0,-.298,1.56),(1.84,.025,.052),'bronze',.01)
def pillar():
    band('Plinth',0,0,.16,.76,.32,'cap')
    band('Column',0,0,1.06,.53,1.60,'basalt')
    for z in [.4,1.64,1.88]:band('Raised course',0,0,z,.67,.13,'sand')
    band('Abacus',0,0,2.01,.79,.18,'cap')
    box('Vertical inlay',(0,-.277,1.02),(.088,.035,.68),'gold')
def entrance():
    for x in [-.84,.84]:
        band('Foot',x,0,.12,.43,.24,'paving')
        band('Gate post',x,0,.57,.34,.86,'bronze')
        band('Collar',x,0,.92,.44,.12,'gold')
        rock('Gate crystal',(x,0,1.18),(.17,.17,.37),'rune')
    box('Threshold',(0,0,.025),(1.54,.48,.05),'gold')
    for x in [-.84,.84]:
        wing=box('Flared fin',(x,0,1.24),(.08,.38,.54),'gold')
        wing.rotation_euler.y=x*.27
def torch():
    cone('Foot',(0,0,.12),.34,.27,.24,'basalt')
    cone('Stem',(0,0,.60),.17,.105,.85,'bronze')
    cone('Bowl',(0,0,1.04),.19,.39,.27,'gold')
    for i in range(3):
        a=i*2.094
        o=rock('Amber flame',(.13*math.cos(a),.13*math.sin(a),1.37+i*.056),(.15,.16,.43),'ember' if i==0 else 'fire')
        o.rotation_euler.y=.25*math.cos(a)
def dais():
    for z,r,h,mat in [(.10,.99,.20,'basalt'),(.23,.89,.12,'gold'),(.33,.86,.12,'cloth'),(.415,.80,.06,'ash')]:
        cone('Stepped octagon',(0,0,z),r,r,h,mat)
    for i in range(8):
        a=i*math.pi/4
        rock('Inset',(.77*math.cos(a),.77*math.sin(a),.45),(.065,.065,.044),'rune')
def chest():
    box('Timber coffer',(0,0,.41),(1.27,.79,.75),'wood',.11)
    box('Lid',(0,0,.83),(1.32,.82,.24),'leather',.09)
    for x in [-.47,.47]:
        box('Brass binding',(x,0,.50),(.115,.84,.83),'gold',.045)
        box('Lid clasp',(x,0,.92),(.12,.79,.095),'gold',.02)
    box('Latch',(0,-.425,.62),(.20,.08,.28),'gold')
    rock('Seal',(0,-.49,.62),(.09,.045,.095),'rune')
def trap():
    cone('Plate',(0,0,.025),.69,.67,.05,'bronze',4)
    cone('Obsidian',(0,0,.067),.55,.55,.035,'ink',4)
    for i in range(4):
        a=i*math.pi/2
        rod('Sigil',(.13*math.cos(a),.13*math.sin(a),.095),(.41*math.cos(a+.48),.41*math.sin(a+.48),.095),.032,'rune')
    rock('Heart',(0,0,.11),(.14,.14,.10),'rune')

def standard():
    # A folded, swallow-tailed banner hung from a freestanding basalt arch.
    for x in [-.75,.75]:
        band('Foot',x,0,.20,.43,.4,'sand')
        band('Pier',x,0,1.33,.33,1.9,'basalt')
        band('Impost',x,0,2.29,.49,.21,'cap')
        rod('Arch stone',(x,0,2.29),(x*.33,0,2.79),.22,'sand')
    rock('Keystone',(0,0,2.79),(.34,.24,.31),'gold')
    rod('Crossbar',(-.76,-.22,2.22),(.76,-.22,2.22),.05,'gold')
    mesh=bpy.data.meshes.new('Woven folds')
    verts=[]
    for i in range(7):
        x=-.54+i*.18
        y=-.245-.08*(i%2)
        verts.extend([(x,y,2.19),(x,y,.83+.27*(1-abs(x)/.54))])
    mesh.from_pydata(verts,[],[(i*2,i*2+1,i*2+3,i*2+2) for i in range(6)])
    o=bpy.data.objects.new('Hanging',mesh)
    bpy.context.collection.objects.link(o)
    finish(o,'Woven folds','cloth')
    for side in [-1,1]:
        rod('Sigil',(.0,-.35,1.91),(side*.19,-.35,1.65),.027,'gold')
        rod('Sigil',(side*.19,-.35,1.65),(.0,-.35,1.39),.027,'gold')
    rock('Emblem',(0,-.37,1.65),(.07,.04,.12),'rune')

def person(role):
    boss=role=='boss'
    fabric={'boss':'cloth','tank':'blue','healer':'ivory','ranger':'leaf','mage':'violet','duelist':'cloth'}[role]
    cone('Footing',(0,0,.038),.33,.33,.075,'bronze' if boss else 'mail')
    for x in [-.125,.125]:
        box('Boot',(x,-.045,.16),(.18,.28,.28),'ink')
    cone('Mantle',(0,.04,.48),.32,.19,.54,fabric)
    rock('Chest',(0,0,.79),(.34,.21,.33),'mail' if role in ('boss','tank') else fabric)
    band('Belt',0,0,.60,.37,.09,'bronze')
    rock('Head',(0,-.02,1.12),(.195,.17,.22),'face')
    for x in [-.27,.27]:
        rock('Pauldron',(x,0,.91),(.185,.19,.15),'gold' if boss else fabric)
        rod('Sleeve',(x,0,.88),(x*1.28,-.12,.66),.095,'steel' if role=='tank' else fabric)
    if boss:
        cone('Crown',(0,0,1.26),.22,.245,.14,'gold')
        for x in [-.19,0,.19]:
            o=cone('Crown point',(x,0,1.42),.095,0,.32,'gold',5);o.rotation_euler.y=x*1.8
        rock('Shoulder spikes',(-.34,0,1.06),(.17,.16,.28),'ivory')
        rod('Sceptre',(.39,-.07,.2),(.39,-.07,1.47),.048,'gold')
        rock('Sceptre gem',(.39,-.07,1.53),(.13,.13,.22),'rune')
        for side in [-1,1]:
            rock('Layered pauldrons',(side*.33,0,.97),(.23,.24,.17),'bronze')
            horn=cone('Ivory horn',(side*.42,0,1.16),.10,.014,.39,'ivory',6)
            horn.rotation_euler.y=side*.50
        box('Visor',(0,-.17,1.14),(.24,.065,.060),'rune',.018)
    if role=='tank':
        o=cone('Kite shield',(-.29,-.21,.70),.31,.24,.13,'blue',6);o.rotation_euler.x=math.pi/2
        box('Shield stripe',(-.29,-.30,.72),(.095,.04,.48),'gold')
        cone('Helm',(0,0,1.25),.22,.14,.18,'steel')
        box('Blade',(.37,-.13,.97),(.09,.07,.63),'steel')
    if role=='healer':
        rock('Hood',(0,.04,1.23),(.23,.19,.22),'ivory')
        rod('Staff',(.36,-.10,.10),(.36,-.10,1.45),.048,'wood')
        rock('Sunstone',(.36,-.10,1.48),(.14,.09,.16),'fire')
        box('Star',(.36,-.10,1.48),(.39,.07,.065),'gold')
    if role=='ranger':
        cone('Hood',(0,0,1.30),.23,.03,.24,'leaf')
        a=(-.35,-.10,.30);b=(-.49,-.1,.78);c=(-.35,-.1,1.26)
        rod('Bow',a,b,.048,'gold');rod('Bow',b,c,.048,'gold');rod('String',a,c,.012,'ivory')
    if role=='mage':
        cone('Hat brim',(0,0,1.26),.30,.27,.06,'violet')
        cone('Hat',(0,0,1.46),.19,0,.36,'violet')
        rock('Orb',(.37,-.10,.91),(.14,.14,.14),'rune')
    if role=='duelist':
        rock('Hair',(0,.025,1.26),(.19,.16,.14),'ink')
        for x in [-.38,.38]:
            o=cone('Blade',(x,-.14,.86),.083,0,.48,'steel',4);o.rotation_euler.y=x*.75
def export(name,create):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    create()
    # Join at a grounded origin and retain material slots and normals.
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
    bpy.ops.object.join()
    obj=bpy.context.object
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    obj.name=name
    bpy.ops.export_scene.gltf(filepath=str(OUT/(name+'.glb')),export_format='GLB',use_selection=True)
if __name__=='__main__':
    start=time.monotonic()
    for name,fn in [('floor',tile),('wall',wall),('pillar',pillar),('entrance',entrance),('torch',torch),('dais',dais),('chest',chest),('trap',trap)]:
        export(name,fn)
    for role in ['boss','tank','healer','ranger','mage','duelist']:
        export(role,lambda:person(role))
    export('standard',standard)
    print('ROOM_KIT_SECONDS',round(time.monotonic()-start,3))

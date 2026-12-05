"""Spatial thumbnail for a three-quarter cutaway: adjacent occupied bays, gallery, circulation."""
import random
from PIL import Image,ImageDraw,ImageFilter
def thumbnail(family,size):
    colors={'A':['#463432','#a25233','#b18b5f','#623e32','#323c40','#c09248','#327079','#802e2b'],
            'B':['#252b37','#41465b','#727e82','#283543','#202937','#809195','#44857c','#284c55'],
            'C':['#345044','#9e8564','#bda575','#676e4c','#3e5345','#c1a665','#5a8b76','#644459']}[family]
    bg,rock,floor,side,shade,trim,water,cloth=colors
    w,h=size;im=Image.new('RGB',size,bg);d=ImageDraw.Draw(im);rng=random.Random(44)
    def pt(x,y,z=0):return (w*(.49+(x-y)*.037),h*(.035+(x+y)*.040-z*.067))
    def face(points,fill):d.polygon([pt(*p) for p in points],fill=fill)
    def box(x,y,dx,dy,z,base,top,left,right):
        face([(x,y+dy,base),(x+dx,y+dy,base),(x+dx,y+dy,z),(x,y+dy,z)],left)
        face([(x+dx,y,base),(x+dx,y+dy,base),(x+dx,y+dy,z),(x+dx,y,z)],right)
        face([(x,y,z),(x+dx,y,z),(x+dx,y+dy,z),(x,y+dy,z)],top)
    for i in range(125):
        x,y=rng.uniform(-7,23),rng.uniform(-7,25)
        box(x,y,2,2,rng.uniform(-1.5,.1),-2,rock,side,shade)
    box(1,1,13,10,.5,-1,floor,side,shade)
    box(6,10,3.8,9,.5,-1,floor,side,shade)
    box(8,-5,2.4,6,.45,-1,floor,side,shade)
    for x in [1,3,5,10,12]:
        box(x,.8,1.9,.75,3.5,.5,trim,rock,side)
        box(x,.8,.42,1.25,4,.5,trim,side,shade)
    for y in [2,4,6,8]:
        box(.6,y,.8,1.85,3.25,.5,trim,rock,side)
        box(.5,y,1.2,.38,3.7,.5,trim,side,shade)
    box(8,1.8,4,2.9,1.7,.5,floor,rock,shade)
    for s in range(4):box(8+s*.03,4.7+s*.4,2.6,.4,1.48-.24*s,.5,trim,rock,shade)
    if family=='A':
        box(2,2.3,1.8,5.6,.54,.5,water,water,shade)
        for y in [2.4,4.6,6.8]:box(2,y,.6,.35,1.35,.5,trim,side,shade)
        for y in [4.5,7.8]:box(10.9,y,2.7,.9,1.1,.5,trim,side,shade)
    elif family=='B':
        box(4.5,2,.75,7.8,.53,.5,water,water,shade)
        for y in [3,5,7.5]: box(1.7,y,2,1.1,1.3,.5,shade,rock,side)
        box(4,6.5,2,.8,.75,.5,trim,side,shade)
    else:
        for x,y in [(2,3),(3.8,7.5),(10,7.4)]:
            box(x,y,2.4,1,1,.5,water,rock,side)
            for _ in range(6):
                px,py=pt(x+rng.random()*2.2,y+rng.random(),1.1);d.ellipse((px-8,py-15,px+9,py+4),fill='#58713c')
    for x,y in [(8.7,3),(9.5,6.8),(7.5,8.2),(7.2,12)]:
        px,py=pt(x,y,1.7 if y==3 else .5);d.ellipse((px-5,py-18,px+5,py),fill=cloth)
    return im.filter(ImageFilter.GaussianBlur(2))

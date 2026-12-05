"""Paint a connected isometric floor plan before a low-strength local diffusion finish."""
import math
import random
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from art005_factory import ROOT, WORK, PROMPTS, exclusive, filtered_patch, photo, render

PLAN=[(-16,7,9,8),(-16,-7,9,8),(-4,-4,10,10),(-1,-17,13,9),(10,-1,8,9)]
WAYS=[(-12,0,3,8),(-12,1,13,3),(1,-10,3,8),(3,1,9,3)]
def scene():
    w,h=1536,1024;rng=random.Random(606)
    rock=ImageOps.fit(photo(ROOT/'reports/SPRINT-01A/art/stone.png'),(w,h))
    im=ImageOps.colorize(ImageOps.grayscale(rock),'#161c30','#564452',mid='#2e3143')
    d=ImageDraw.Draw(im)
    def iso(x,y,z=0):return (round(792+(x-y)*23),round(501+(x+y)*13-z*24))
    def face(pts,c,edge=None,width=1):
        p=[iso(*v) for v in pts];d.polygon(p,fill=c)
        if edge:d.line(p+[p[0]],fill=edge,width=width)
    for i in range(600):
        x=rng.uniform(-36,36);y=rng.uniform(-33,33);s=rng.uniform(.25,2.1);z=rng.uniform(.1,.8)
        face([(x,y,0),(x+s,y-.18,0),(x+s*.76,y+s,0),(x,y+s*.6,0)],rng.choice(['#2c3041','#282a39','#333445']))
        face([(x,y,0),(x+s*.55,y+s*.6,z),(x+s*.76,y+s,0)],'#3e3a49')
    cells={}
    for i,(x,y,a,b) in enumerate(PLAN+WAYS):
        for u in range(x,x+a):
            for v in range(y,y+b):
                cells.setdefault((u,v),min(i,5))
    colors=[(147,104,75),(130,84,66),(169,123,83),(121,110,101),(141,113,80),(133,105,82)]
    for x,y in sorted(cells,key=sum):
        idx=cells[x,y];col=colors[idx];k=rng.randrange(-11,12)
        col=tuple(n+k for n in col)
        face([(x,y,0),(x+1,y,0),(x+1,y+1,0),(x,y+1,0)],col,'#766253')
        if rng.random()<.30:
            d.line([iso(x+.18,y+.17),iso(x+.66,y+.13)],fill='#b29677',width=2)
    # Back walls rise above the floor; front parapets stay low. Shared door cells stay open.
    for x,y in sorted(cells,key=sum):
        for dx,dy in [(-1,0),(0,-1),(1,0),(0,1)]:
            if (x+dx,y+dy) in cells:continue
            u,v=(x+1,y) if dx==1 else (x,y+1) if dy==1 else (x,y)
            a,b=(u,v+1) if dx else (u+1,v)
            high=1.85 if dx+dy<0 else .30
            for row in range(3 if high>1 else 1):
                z0=row*high/3;z1=(row+1)*high/3 if high>1 else high
                tone=rng.choice(['#745752','#71524b','#77534e','#795a50']) if dx else rng.choice(['#56464b','#655151','#5b4748'])
                face([(u,v,z0),(a,b,z0),(a,b,z1),(u,v,z1)],tone,'#433c42')
            d.line([iso(u,v,high),iso(a,b,high)],fill='#b69573',width=4)
            if high>1 and (u+v)%3==0:
                face([(u-.17,v,0),(u+.24,v,0),(u+.24,v,high+.35),(u-.17,v,high+.35)],'#8b7061')
    def furnace(x,y,r):
        cx,cy=iso(x,y);d.ellipse((cx-r,cy-r*.4,cx+r,cy+r*.45),fill='#684640')
        d.rectangle((cx-r,cy-r*1.35,cx+r,cy),fill='#624746')
        d.ellipse((cx-r,cy-r*1.8,cx+r,cy-r*.93),fill='#c39569',outline='#e1b080',width=3)
        d.ellipse((cx-r*.62,cy-r*1.6,cx+r*.62,cy-r*1.12),fill='#ed8a38')
        d.ellipse((cx-r*.34,cy-r*1.52,cx+r*.34,cy-r*1.21),fill='#ffe3a2')
        d.arc((cx-r*.7,cy-r,cx+r*.1,cy+r*.2),180,352,fill='#ffac44',width=7)
    def bench(x,y,length=2):
        for a,b in [(0,0),(length,0),(0,.75),(length,.75)]:
            d.line([iso(x+a,y+b),iso(x+a,y+b,.63)],fill='#463537',width=5)
        face([(x,y,.67),(x+length,y,.67),(x+length,y+.8,.67),(x,y+.8,.67)],'#9b6543','#523d39',2)
    for x in [-14,-11]:furnace(x,-5,34)
    for x,y in [(-14,11),(-11,12),(12,4),(14,5),(15,2),(-2,-2)]:bench(x,y)
    # Command table and runner, visually distinct from the glowing furnace hall.
    face([(11,1,.04),(16,1,.04),(16,5,.04),(11,5,.04)],'#3d6765','#c6a066',3)
    bench(12,2,2.8)
    face([(12.4,2.13,.71),(14.3,2.13,.71),(14.3,2.68,.71),(12.4,2.68,.71)],'#ccb88a')
    # Stepped wheel plinth along the far wall of the boss chamber.
    for i in range(3):
        q=6-i*.6
        face([(2+i*.3,-15+i*.3,i*.3),(2+q,-15+i*.3,i*.3),(2+q,-12-i*.2,i*.3),(2+i*.3,-12-i*.2,i*.3)],'#978362','#584c4c',3)
    cx,cy=iso(5,-14,2);r=60
    for radius,col in [(r,'#453a40'),(r-5,'#c98e4c'),(r-12,'#395f61'),(r-20,'#202e3a')]:
        d.ellipse((cx-radius,cy-radius,cx+radius,cy+radius),fill=col)
    for i in range(8):
        t=i*math.tau/8
        d.line([(cx,cy),(cx+int(48*math.cos(t)),cy+int(48*math.sin(t)))],fill='#cc9b52',width=6)
    d.ellipse((cx-13,cy-13,cx+13,cy+13),fill='#ffd480')
    for x,y in [(-3,-3),(4,-3),(-14,8),(10,-13),(16,0)]:
        cx,cy=iso(x,y,1);d.line([(cx,cy+17),(cx,cy-40)],fill='#45383b',width=5)
        d.polygon([(cx,cy-39),(cx+20,cy-30),(cx+18,cy+8),(cx+11,cy+1),(cx+3,cy+6)],fill='#a74a3e')
    for x,y in [(-11,10),(-12,10),(-13,-3),(0,1),(1,1),(3,-12),(13,4)]:
        cx,cy=iso(x,y);d.ellipse((cx-7,cy-2,cx+7,cy+3),fill='#584842')
        d.polygon([(cx-3,cy),(cx-4,cy-11),(cx+1,cy-16),(cx+6,cy-9),(cx+4,cy)],fill='#443b40')
        d.ellipse((cx-2,cy-17,cx+4,cy-12),fill='#cfaa7b')
    filtered_patch(im,3,(277,331,456,443),(185,350,435,380),181)
    filtered_patch(im,1,(251,582,488,778),(870,263,440,290),128)
    return im

if __name__=='__main__':
    with exclusive():
        render('DUNGEON',scene(),620516,.65,['pięć osobnych posadzek + przejścia i wyposażenie w układzie świata','S01A: tekstura skały','W3: walor skał','W1: oświetlenie obrzeży'],revision='-R3')

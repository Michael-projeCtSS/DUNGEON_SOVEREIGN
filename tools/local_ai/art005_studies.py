"""Spatial guides for equipment, the bell regent and the linked chambers."""
import math
from PIL import Image, ImageDraw, ImageFilter, ImageOps
from art005_factory import SIZE, WORK, filtered_patch, ground, photo, render

IRON='#204556'
BRONZE='#b97c35'
GOLD='#ffcb6e'
DARK='#1a2539'

def wheel(draw,x,y,r):
    for radius,col in [(r,BRONZE),(r*.85,DARK),(r*.66,'#cc8430'),(r*.29,'#ffe491')]:
        draw.ellipse((x-radius,y-radius,x+radius,y+radius),fill=col)
    for i in range(5):
        a=i*math.tau/5
        draw.line((x+r*.34*math.cos(a),y+r*.34*math.sin(a),x+r*.72*math.cos(a+.43),y+r*.72*math.sin(a+.43)),fill=GOLD,width=max(2,round(r*.1)))

def metal(draw,points):
    draw.polygon(points,fill=IRON,outline=BRONZE,width=8)
    draw.line(points[:3],fill='#efd48d',width=4)

def gear():
    plate=ground((1440,960))
    d=ImageDraw.Draw(plate)
    for x,flip in [(157,1),(305,-1)]:
        def curve(pts):return [(x+u*flip,220+v) for u,v in pts]
        metal(d,curve([(-103,62),(-81,-72),(-132,-141),(-24,-104),(52,-42),(80,48),(43,91),(-61,118)]))
        wheel(d,x,239,37)
    metal(d,[(575,107),(642,81),(691,144),(751,145),(802,80),(868,111),(850,225),(815,330),(729,382),(616,334),(574,210)])
    wheel(d,720,226,58)
    for i in range(3):
        d.line([(620+i*5,273+i*19),(723,309+i*17),(821-i*6,271+i*17)],fill=BRONZE,width=8)
    metal(d,[(1046,165),(1134,185),(1222,165),(1350,147),(1324,272),(1247,352),(1177,306),(1084,333),(1058,239)])
    wheel(d,1187,223,46)
    for x in (154,305):
        metal(d,[(x-51,544),(x+50,527),(x+47,654),(x+73,716),(x+39,789),(x-34,774),(x-66,680)])
        wheel(d,x,649,29)
    for x in (638,786):
        metal(d,[(x-53,507),(x+56,492),(x+49,659),(x+79,755),(x+73,809),(x-67,806),(x-72,774),(x-39,671)])
        wheel(d,x,564,28)
    d.line([(1109,831),(1266,581)],fill='#64493f',width=30)
    d.line([(1108,830),(1264,578)],fill='#c38d51',width=9)
    metal(d,[(1130,550),(1176,478),(1355,542),(1386,610),(1337,675),(1165,621)])
    wheel(d,1266,569,49)
    filtered_patch(plate,6,(760,459,932,656),(563,100,308,258),204)
    filtered_patch(plate,1,(255,332,464,478),(51,111,340,235),175)
    return plate

def bell():
    plate=ImageOps.colorize(Image.radial_gradient('L').resize(SIZE),'#465264','#151a35')
    d=ImageDraw.Draw(plate)
    d.polygon([(174,931),(239,484),(312,283),(456,240),(559,262),(690,334),(752,499),(825,959),(639,1022),(461,1076),(303,1006)],fill='#362440')
    d.arc((170,74,786,568),154,387,fill='#775649',width=77)
    d.arc((170,74,786,568),192,340,fill='#b2946b',width=18)
    for x in [282,684]:
        metal(d,[(x-113,413),(x-79,298),(x-36,255),(x+51,268),(x+107,378),(x+115,441),(x,469)])
        d.arc((x-76,325,x+77,441),0,166,fill='#73b2ac',width=18)
    metal(d,[(354,400),(480,336),(624,400),(575,574),(501,640),(401,592)])
    d.ellipse((459,462,521,543),fill='#bfe35b')
    d.polygon([(428,232),(448,161),(515,148),(541,204),(531,251),(481,293),(440,269)],fill='#a5af9c')
    for x in (271,675):
        d.line([(x,443),(x-14,547),(x+6,715)],fill='#638079',width=47)
    d.line([(207,808),(314,564)],fill=BRONZE,width=21)
    filtered_patch(plate,5,(193,261,405,429),(140,261,272,195),205)
    filtered_patch(plate,6,(1029,436,1153,688),(365,378,263,225),205)
    return plate

def dungeon():
    size=(1536,1024)
    plate=ImageOps.colorize(Image.radial_gradient('L').resize(size),'#504558','#201e32')
    d=ImageDraw.Draw(plate)
    def iso(x,y,z=0):return (int(787+(x-y)*23),int(525+(x+y)*13-z*22))
    def tile(x,y,w,h,color):
        corners=[iso(x,y),iso(x+w,y),iso(x+w,y+h),iso(x,y+h)]
        d.polygon(corners,fill=color)
    def wall(a,b,height):
        x,y=a;u,v=b
        pts=[iso(x,y),iso(u,v),iso(u,v,height),iso(x,y,height)]
        d.polygon(pts,fill='#653f48');d.line(pts[2:4],fill='#c18d65',width=7)
    chambers=[(-16,7,9,8,'#a78061'),(-16,-7,9,8,'#ab7456'),(-4,-4,10,10,'#c39670'),
              (-1,-17,13,9,'#a67d67'),(10,-1,8,9,'#ae8664')]
    for x,y,w,h in [(-12,2,3,7),(-12,1,13,3),(0,-10,3,9),(3,1,11,3)]:
        tile(x-.4,y-.4,w+.8,h+.8,'#614a49');tile(x,y,w,h,'#bd956c')
    for x,y,w,h,c in chambers:
        tile(x,y,w,h,c)
        wall((x,y),(x+w,y),2.25);wall((x,y),(x,y+h),2.4)
        for k in range(1,int(w),2):
            d.line([iso(x+k,y),iso(x+k,y+h)],fill='#997662',width=2)
        for k in range(1,int(h),2):
            d.line([iso(x,y+k),iso(x+w,y+k)],fill='#997662',width=2)
        for k in [1,w-1]:
            px,py=iso(x+k,y+.7,1); d.ellipse((px-8,py-15,px+8,py+5),fill='#ffa643')
    px,py=iso(7,-14,2);wheel(d,px,py,42)
    for x in [-14,-10]:
        px,py=iso(x,-5,1.3);d.ellipse((px-29,py-26,px+24,py+12),fill='#cb672e',outline='#eeae47',width=7)
    for x in [12,15]:tile(x,2,1.5,3,'#6d5647')
    filtered_patch(plate,3,(310,327,567,437),(239,402,517,268),175)
    filtered_patch(plate,2,(1325,423,1620,647),(780,127,470,281),156)
    return plate

def study(stage):
    if stage=='equipment':
        render('GEAR',gear(),620505,.83,['własny układ 3 × 2 i pięciopłatowa piasta','W6: krawędzie metalu','W1: szerokie plamy światła'])
        render('BOSS',bell(),620504,.86,['własny łuk pękniętego dzwonu','W5: profil dużych i małych płaszczyzn','W6: światło na płycie'])
    elif stage=='dungeon':
        render('DUNGEON',dungeon(),620506,.77,['własny izometryczny plan pięciu pomieszczeń','W3: skały i belki','W2: podział planów'])
    else:
        from art005_warrior import warrior
        warrior()

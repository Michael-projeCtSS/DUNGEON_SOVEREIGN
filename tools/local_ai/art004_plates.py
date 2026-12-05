"""Lay out the reviewed original sketches. Owner reviews the plate or any named cell."""
import json
import math
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageOps
from art004_cast import ARMS, OBJECTS, PARTY, RACES, RESIDENTS, SLOTS
from art004_factory import PRIVATE, PUBLIC, TAKES, digest

NAMES={'A':'Warownia Czerwonego Jazu','B':'Kancelaria Zatopionych Przysiąg','C':'Tarasy Pierwszego Deszczu'}
ACCENT={'A':'#e8a878','B':'#8fc5bf','C':'#d5c887','X':'#d4c195'}
PAPER='#ede7db'
INK='#1e292b'
SUB='#4d5855'
STAGES=[('Common','Tunika polowa'),('Uncommon','Pikowany kaftan'),('Rare','Tabard medyka'),('Epic','Szaty mistrza'),('Legendary','Lekarz Przeprawy')]
MAT=['Kamień','Drewno','Metal','Tkanina','Magiczna powierzchnia']
SECTIONS={'ROOM':'Komnaty','OBJECTS':'Obiekty','CHARACTERS':'Postacie','RACES':'Rasy','ARMOR':'Pancerze','WEAPONS':'Uzbrojenie','PROGRESSION':'Progresja'}
BRIEFS={
 'A':['Korytarz dostaw','Plac odpraw','Galeria dowodzenia','Wciągarka i koło','Magazyn narzędzi'],
 'B':['Wejście przez śluzę','Nawa przesłuchań','Ława sędzi','Archiwum boczne','Kanał procesyjny'],
 'C':['Przejście akweduktu','Dziedziniec zbiornika','Galeria kustoszki','Szkółka nasion','Przelew dolny']}
CORRECTIONS=PRIVATE/'selection.json'
published=PUBLIC/'generacje.json'
REPLACEMENTS=(json.loads(CORRECTIONS.read_text(encoding='utf8')) if CORRECTIONS.exists()
              else json.loads(published.read_text(encoding='utf8'))['selection'] if published.exists() else {})
CATALOG=[]
DEST=PUBLIC/'concepts'
DEST.mkdir(parents=True,exist_ok=True)
def source(key):
    return TAKES/(REPLACEMENTS.get(key,key)+'.png')
def img(key):
    with Image.open(source(key)) as im:return im.convert('RGB')
def font(size,bold=False,display=False):
    filename='georgia.ttf' if display else ('segoeuib.ttf' if bold else 'segoeui.ttf')
    return ImageFont.truetype(filename,size)
def text(d,at,s,size,fill=INK,bold=False,display=False):
    d.text(at,s,font=font(size,bold,display),fill=fill,anchor='lt')
def foundation(title,sub,ident,f,w,h):
    im=Image.new('RGB',(w,h),PAPER);d=ImageDraw.Draw(im)
    d.rectangle((0,0,w,168),fill=INK)
    text(d,(44,20),ident+'   /   DUNGEON SOVEREIGN',19,ACCENT[f],True)
    text(d,(42,55),title,47,'#fbf2de',display=True)
    text(d,(44,122),sub,24,'#cbd2c8')
    return im,d
def fit_paste(board,im,rect):
    x,y,w,h=rect
    resized=ImageOps.contain(im,(w,h),Image.Resampling.LANCZOS)
    board.paste(resized,(x+(w-resized.width)//2,y+(h-resized.height)//2))
def finish(im,id,kind,f,items,keys):
    path=DEST/(id+'.webp');im.save(path,quality=94,method=6)
    CATALOG.append(dict(id=id,category=kind,family=f,title=NAMES.get(f,SECTIONS[kind]),media='concepts/'+path.name,
                        size=list(im.size),sha256=digest(path),elements=items,sources=[source(k).stem for k in keys]))
def features(key,label,description=''):
    return dict(id=key,label=label,description=description)
def sheet(kind,f,cards,cols,image_h,sub,groups=None,with_swatches=False):
    ident='ART-004-'+kind+('-'+f if f!='X' else '')
    cw=382;left=36;gap=10;row_h=image_h+99
    rows=math.ceil(len(cards)/cols)
    groups=groups or {}
    h=200+rows*row_h+len(groups)*44+32+(211 if with_swatches else 0)
    w=left*2+cols*cw+(cols-1)*gap
    plate,d=foundation(SECTIONS[kind]+'  /  '+NAMES[f] if f in NAMES else SECTIONS[kind],sub,ident,f,w,h)
    y=191;items=[];keys=[]
    for row in range(rows):
        if row in groups:
            text(d,(left,y+4),groups[row],25,INK,True);y+=44
        for col,card in enumerate(cards[row*cols:(row+1)*cols]):
            key,label,description=card;x=left+col*(cw+gap)
            val=img(key)
            fill=val.getpixel((4,4))
            d.rectangle((x,y,x+cw,y+image_h),fill=fill)
            if kind=='RACES' or (kind=='CHARACTERS' and row==1 and col==2):
                scale=[1.0,.90,.74,.96][col] if kind=='RACES' else .83
                if (kind=='RACES' and col==0) or kind=='CHARACTERS':
                    val=val.resize((round(val.width*1.12),val.height),Image.Resampling.LANCZOS)
                vh=round(image_h*scale)
                fit_paste(plate,val,(x,y+image_h-vh,cw,vh))
            else:
                fit_paste(plate,val,(x,y,cw,image_h))
            line=str(row*cols+col+1).zfill(2)+'   '+label
            fs=24
            while fs>15 and d.textlength(line,font=font(fs,True))>cw-4:fs-=1
            text(d,(x,y+image_h+10),line,fs,INK,True)
            text(d,(x,y+image_h+46),description,20,SUB)
            keys.append(key);items.append(features(key,label,description))
        y+=row_h
    if with_swatches:
        text(d,(left,y),'Materiały   /   wycinki z ilustracji rodziny',25,INK,True);y+=44
        for i,(key,crop) in enumerate(SWATCHES[f]):
            x=left+i*(cw+gap);original=img(key);iw,ih=original.size
            patch=original.crop(tuple(int(n*v) for n,v in zip(crop,[iw,ih,iw,ih])))
            plate.paste(ImageOps.fit(patch,(cw,82)),(x,y));text(d,(x,y+95),MAT[i],22)
            keys.append(key);items.append(features('MAT-'+f+'-'+str(i+1),MAT[i]))
    finish(plate,ident,kind,f,items,keys)
# UV rectangles for the five material excerpts, refined after visual review.
SWATCHES={f:[(f'OBJ-{f}-00',(.29,.40,.65,.56)),(f'OBJ-{f}-05',(.35,.38,.64,.54)),
                (f'ARM-{f}-02',(.38,.34,.62,.49)),(f'OBJ-{f}-09',(.42,.27,.68,.44)),
                (f'MAGIC-{f}',(.27,.40,.73,.60))] for f in NAMES}
SWATCHES['B'][1]=('OBJ-B-12',(.245,.831,.388,.856))

def cast_cards(f):
    cards=[(f'CAST-{f}-{i:02}',x[0],x[1]) for i,x in enumerate(RESIDENTS[f]+PARTY)]
    cards[7]=(cards[7][0],'Teren','Krasnolud · DPS wręcz')
    if f=='A':
        cards[0]=(cards[0][0],'Mistrz jazu','Ork · dowódca')
    if f=='C':
        cards[4]=(cards[4][0],'Strażniczka sklepienia','Człowiek · strzelczyni')
    return cards

def room(f):
    ident='ART-004-ROOM-'+f;key='PAINT-ROOM-'+f
    w,h=1930,1040;im,d=foundation(NAMES[f],'Układ użytkowy komnaty i jej połączenie z sąsiednimi przejściami',ident,f,w,h)
    art=img(key)
    if f=='B':art=art.crop((0,0,art.width,int(art.height*.91)))
    x,y,aw,ah=32,190,1260,820
    im.paste(ImageOps.fit(art,(aw,ah)),(x,y))
    ox=1330;oy=269
    text(d,(ox,200),'Plan funkcjonalny',33,INK,display=True)
    # Walkable silhouettes and adjacency. All coordinates are local to the inset plan.
    plans={
     'A':([(0,219),(91,219),(91,105),(202,105),(202,54),(363,54),(363,104),(491,104),(491,204),(424,204),(424,329),(266,329),(266,287),(144,287),(144,260),(0,260)],[(48,240),(247,182),(378,130),(154,144),(342,275)]),
     'B':([(30,309),(30,214),(84,214),(84,104),(154,104),(154,57),(279,57),(279,94),(467,94),(467,167),(403,167),(403,296),(329,296),(329,250),(140,250),(140,309)],[(67,265),(211,204),(362,125),(201,103),(357,234)]),
     'C':([(0,223),(90,223),(113,140),(204,89),(265,94),(301,51),(449,51),(449,117),(397,151),(432,205),(389,278),(305,311),(198,299),(139,258),(0,259)],[(55,242),(216,204),(365,90),(332,250),(155,170)])}
    poly,points=plans[f];fill={'A':'#be9874','B':'#96a7a5','C':'#a0af8c'}[f]
    pts=[(ox+u,oy+v) for u,v in poly];d.polygon(pts,fill=fill);d.line(pts+[pts[0]],fill=INK,width=7)
    d.line([(ox+u,oy+v) for u,v in points[:3]],fill='#fdf7df',width=9)
    for i,(u,v) in enumerate(points):
        px,py=ox+u,oy+v;d.ellipse((px-18,py-18,px+18,py+18),fill=INK)
        d.text((px,py),str(i+1),fill='white',font=font(20,True),anchor='mm')
    for i,label in enumerate(BRIEFS[f]):text(d,(ox,640+58*i),str(i+1).zfill(2)+'   '+label,25)
    text(d,(ox,960),'Schemat projektowy · bez ustalonej skali',20,SUB)
    finish(im,ident,'ROOM',f,[features('STREFA-'+str(i+1),s) for i,s in enumerate(BRIEFS[f])],[key])
def render():
    for f in NAMES:
        room(f)
        sheet('OBJECTS',f,[(f'OBJ-{f}-{i:02}',x[0],['Budulec','Architektura','Połączenie ścian','Podpora','Ciąg komunikacji','Zamknięcie','Zmiana poziomu','Przechowywanie','Oświetlenie','Znak kultury','Relief użytkowy','Mechanizm','Wyposażenie kultury','Miejsce pracy','Gospodarka'][i]) for i,x in enumerate(OBJECTS)],5,323,'Moduły przestrzeni, wyposażenie użytkowe i pięć próbek materiałów',with_swatches=True)
        sheet('CHARACTERS',f,cast_cards(f),5,498,'Mieszkańcy i przybysze · rasa, funkcja i przynależność',groups={0:'Mieszkańcy lochu',1:'Drużyna wyprawowa   /   1 tank, 1 healer, 3 DPS'})
        sheet('ARMOR',f,[(f'ARM-{f}-{i:02}',x[1],x[0]) for i,x in enumerate(SLOTS)],3,315,'Dziewięć wymiennych slotów pancerza · projekt jednego kompletu')
        sheet('WEAPONS',f,[(f'WPN-{f}-{i:02}',x[0],x[1]) for i,x in enumerate(ARMS[f])],5,465,'Broń, osłona, fokus i biżuteria · odrębne przedmioty')
    sheet('RACES','X',[(f'RACE-{i}',r[1],r[2]) for i,r in enumerate(RACES)],4,550,'Bazy anatomiczne · prosty strój, odsłonięte twarze i ręce')
    sheet('PROGRESSION','X',[(f'PROG-{i}',label,quality) for i,(quality,label) in enumerate(STAGES)],5,530,'Oren   /   ta sama postać, pięć stopni wykonania ekwipunku')
    (PRIVATE/'catalog.json').write_text(json.dumps(CATALOG,ensure_ascii=False,indent=2),encoding='utf8')
if __name__=='__main__':render()

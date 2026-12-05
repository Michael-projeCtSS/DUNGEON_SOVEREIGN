"""Assemble the six reviewed painted equipment groups and dress the same orc."""
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps
from art005_factory import SIZE, WORK, PROMPTS, digest, photo, render, write

def part(rect):
    img=photo(WORK/'GEAR-R2.png')
    box=tuple(round(v*img.width/560) for v in rect)
    tile=img.crop(box)
    # Isolate contiguous navy studio paper, retaining holes and blue metal inside the outline.
    binary=Image.new('L',tile.size)
    binary.putdata([0 if r < b*.71 and g < b*.95 and r < 100 else 255 for r,g,b in tile.getdata()])
    binary=binary.filter(ImageFilter.MedianFilter(3))
    bordered=ImageOps.expand(binary,1,fill=0)
    ImageDraw.floodfill(bordered,(0,0),128)
    mask=bordered.crop((1,1,tile.width+1,tile.height+1)).point(lambda p: 0 if p==128 else 255)
    mask=mask.filter(ImageFilter.GaussianBlur(.7))
    tile=tile.convert('RGBA');tile.putalpha(mask)
    return tile.crop(mask.getbbox())

def place(base,piece,center,extent,angle=0,mirror=False):
    if mirror:piece=ImageOps.mirror(piece)
    p=piece.resize(extent,Image.Resampling.LANCZOS)
    if angle:p=p.rotate(angle,Image.Resampling.BICUBIC,expand=True)
    pos=(int(center[0]-p.width/2),int(center[1]-p.height/2))
    base.paste(p,pos,p)
    return pos

def pieces():
    shoulder=part((329,38,438,153))
    chest=part((204,29,321,142))
    belt=part((226,144,326,232))
    glove=part((170,249,223,341))
    boot=part((284,249,355,340))
    # Rebuild a single long-handled maul from its existing hub and riveted end block.
    pommel=part((486,265,543,317))
    head=Image.new('RGBA',(252,155));d=ImageDraw.Draw(head)
    d.polygon([(8,39),(57,13),(204,20),(248,48),(240,132),(46,144),(11,113)],fill='#423a32',outline='#b78542',width=7)
    d.polygon([(10,39),(58,15),(199,23),(239,49),(177,55),(45,64)],fill='#a0804d')
    for x in (45,160):d.polygon([(x,57),(x+18,51),(x+16,133),(x,137)],fill='#32585d',outline='#e1b06b',width=3)
    hub=part((346,176,411,235))
    place(head,hub,(120,86),(87,87));place(head,pommel,(211,81),(63,79))
    hammer=Image.new('RGBA',(268,535));d=ImageDraw.Draw(hammer)
    d.rounded_rectangle((123,79,149,512),10,fill='#564035',outline='#a67c54',width=4)
    for y in range(188,493,16):d.line([(124,y+9),(147,y)],fill='#b08a5b',width=5)
    hammer.paste(head,(9,0),head)
    place(hammer,hub,(136,510),(31,31))
    return dict(shoulder=shoulder,chest=chest,belt=belt,glove=glove,boot=boot,hammer=hammer)

def equipment_sheet(parts):
    w,h=1560,1040
    base=ImageOps.colorize(Image.radial_gradient('L').resize((w,h)),'#344c51','#111e2a')
    draw=ImageDraw.Draw(base)
    gold='#ecc98e';white='#f3eee1'
    def font(n,face='segoeui.ttf'):return ImageFont.truetype(face,n)
    draw.text((53,28),'UZBROJENIE JAZU   /   ART-005',fill=gold,font=font(23,'segoeuib.ttf'))
    draw.text((50,64),'Regalia Łamacza Śluz',fill=white,font=font(55,'georgia.ttf'))
    names=['Naramienniki łopatkowe','Korpus z piastą','Pas z fartuchem','Karwasze płytowe','Buty przeprawowe','Młot wirnika']
    for i,(name,p) in enumerate(parts.items()):
        x=45+(i%3)*503;y=164+(i//3)*422
        draw.line((x,y,x+464,y),fill='#667171',width=2)
        if name in ('shoulder','glove','boot'):
            for j in (0,1):
                place(base,p,(x+143+181*j,y+167),(165,227 if name=='shoulder' else 243),-8+16*j,j==1)
        elif name=='hammer':
            place(base,p,(x+232,y+164),(148,305),-27)
        else:
            width,height=(260,278) if name=='chest' else (264,212)
            place(base,p,(x+234,y+171),(width,height))
        draw.text((x+5,y+322),f'0{i+1}',fill=gold,font=font(19,'segoeuib.ttf'))
        draw.text((x+48,y+317),names[i],fill=white,font=font(29,'georgia.ttf'))
    base.save(WORK/'GEAR-FINAL.png')

def warrior():
    parts=pieces();equipment_sheet(parts)
    base=photo(WORK/'ORC-R3.png')
    guide=base.copy()
    place(guide,parts['chest'],(484,416),(383,288))
    place(guide,parts['belt'],(487,653),(388,302))
    for j in (0,1):
        place(guide,parts['shoulder'],(221+513*j,298),(228,236),22-44*j,j==1)
        place(guide,parts['glove'],(193+569*j,487),(140,180),-15+30*j,j==1)
        place(guide,parts['boot'],(322+322*j,963),(210,224),1-2*j,j==0)
    place(guide,parts['hammer'],(141,701),(179,565),-15)
    # Preserve the final exposed face, crest, tusks and beard; allow redrawing armor and hands.
    mask=Image.new('L',SIZE,255);d=ImageDraw.Draw(mask)
    d.polygon([(358,107),(399,145),(418,105),(425,54),(470,28),(516,37),(543,96),(563,147),(615,106),(594,191),(576,221),(620,257),(586,294),(544,269),(529,330),(489,369),(451,346),(424,277),(397,297),(371,282),(377,235),(399,211)],fill=0)
    mask=mask.filter(ImageFilter.GaussianBlur(6))
    # Store only the underlying identity layer privately.
    PROMPTS['WARRIOR']+=' Epic painted character key art. Tilt the weight of the thick pauldrons, paint warm reflected bronze light under them and teal occlusion where they overlap the tabard. The original russet beard braid, jaw and swept crest identify the wearer. Entire body and boot soles in frame.'
    render('WARRIOR',guide,620503,.932,['ORC-R3: dokładna twarz','GEAR-R2: wybrane części pancerza i konstrukcja młota'],mask=mask)

if __name__=='__main__':
    from art005_factory import exclusive
    with exclusive():warrior()

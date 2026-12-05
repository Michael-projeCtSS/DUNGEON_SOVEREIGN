"""Fit the painted forge maul to the hand, and archive its matching isolated version."""
from PIL import Image,ImageDraw,ImageFilter,ImageOps
from art005_factory import WORK,photo
from art005_warrior import pieces,place,equipment_sheet
from art005_details import finish_boss

def fit():
    hammer=photo(WORK/'GEAR-MAUL.png')
    bg=Image.new('L',hammer.size)
    bg.putdata([0 if min(r,g,b)>154 and r-g<39 and g-b<38 else 255 for r,g,b in hammer.getdata()])
    pad=ImageOps.expand(bg,1,fill=0);ImageDraw.floodfill(pad,(0,0),128)
    mask=pad.crop((1,1,hammer.width+1,hammer.height+1)).point(lambda p:0 if p==128 else 255)
    hammer=hammer.convert('RGBA');hammer.putalpha(mask.filter(ImageFilter.GaussianBlur(.65)));hammer=hammer.crop(hammer.getbbox())
    parts=pieces();parts['hammer']=hammer
    equipment_sheet(parts)
    base=photo(WORK/'WARRIOR.png')
    # Restore the original studio ground underneath the old grip.
    p=base.load()
    for y in range(255):
        for x in range(315,630):
            r,g,b=p[x,y]
            if b>g*1.03 and r>g*1.035 and b>93:
                p[x,y]=p[283,y]
    empty=Image.new('RGB',(141,109))
    for y in range(empty.height):
        a,b=p[108,y+641],p[247,y+641]
        for x in range(empty.width):
            empty.putpixel((x,y),tuple(round(i+(j-i)*x/140) for i,j in zip(a,b)))
    m=Image.new('L',empty.size)
    ImageDraw.Draw(m).rounded_rectangle((5,5,134,103),radius=8,fill=255)
    base.paste(empty,(108,641),m.filter(ImageFilter.GaussianBlur(3)))
    dressed=base.copy()
    place(dressed,hammer,(192,670),(180,373),147)
    hand=Image.new('L',base.size)
    ImageDraw.Draw(hand).rectangle((70,400,289,647),fill=255)
    dressed.paste(base,(0,0),hand.filter(ImageFilter.GaussianBlur(2)))
    dressed.crop((0,0,960,1108)).save(WORK/'WARRIOR-FINAL.png')
    finish_boss()
if __name__=='__main__':fit()

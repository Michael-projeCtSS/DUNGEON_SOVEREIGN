"""Finish the calibration paintings with bounded edits on the same six canvases."""
from PIL import Image,ImageDraw,ImageFilter,ImageOps
from art005_factory import SIZE, WORK, PROMPTS, exclusive, photo, render
from art005_warrior import pieces, place

def warrior_finish():
    base=photo(WORK/'WARRIOR.png')
    # Remove stray purple studio paper around the preserved green face.
    pix=base.load()
    for y in range(260):
        for x in range(319,620):
            r,g,b=pix[x,y]
            if b>g*1.07 and r>g*1.04 and b>98:
                pix[x,y]=base.getpixel((285,y))
    layer=base.copy()
    place(layer,pieces()['hammer'],(157,652),(182,356),165)
    palm=Image.new('L',base.size)
    ImageDraw.Draw(palm).ellipse((128,473,225,607),fill=255)
    layer.paste(base,(0,0),palm.filter(ImageFilter.GaussianBlur(5)))
    # Crop the generator's pseudo-lettering on the empty lower studio margin.
    layer.crop((0,0,960,1108)).save(WORK/'WARRIOR-FINAL.png')

def regent():
    old=photo(WORK/'BOSS-R2.png')
    thumb=old.resize((458,550))
    bg=ImageOps.colorize(Image.radial_gradient('L').resize((458,550)),'#497980','#182238')
    d=ImageDraw.Draw(bg)
    # A bronze portal supported by two vertical columns has a structural reading from a distance.
    for x in (48,375):
        d.rectangle((x,110,x+33,366),fill='#554c45',outline='#978261',width=3)
        d.line((x+10,115,x+10,380),fill='#c0a376',width=4)
    for k,color in [(24,'#3a393e'),(16,'#9b7955'),(6,'#cfb28a')]:
        d.arc((52,33,405,294),180,360,fill=color,width=k)
    for x,y in [(98,72),(159,46),(229,35),(300,49),(358,77)]:
        d.line((x,y,x,y+41),fill='#a18d6a',width=3)
        d.polygon([(x-9,y+49),(x-5,y+41),(x+5,y+41),(x+10,y+51)],fill='#ccb089')
    mask=Image.new('L',thumb.size);md=ImageDraw.Draw(mask)
    contour=[(0,548),(0,357),(21,308),(43,300),(70,316),(100,266),(98,220),(118,254),(142,223),(166,211),(184,215),(190,193),(169,169),(152,147),(179,153),(193,163),(195,137),(204,118),(223,108),(249,106),(265,118),(271,148),(267,163),(303,145),(286,171),(269,184),(270,213),(289,219),(313,247),(328,213),(337,244),(336,264),(369,311),(394,314),(409,302),(438,316),(453,356),(458,548)]
    md.polygon(contour,fill=255);bg.paste(thumb,(0,0),mask.filter(ImageFilter.GaussianBlur(1)))
    base=ImageOps.colorize(Image.radial_gradient('L').resize(SIZE),'#365866','#151b29')
    p=bg.resize((668,802));base.paste(p,(146,48))
    draw=ImageDraw.Draw(base)
    draw.polygon([(242,804),(723,804),(771,1024),(684,1062),(565,1023),(513,1080),(399,1043),(302,1067),(188,1036)],fill='#232d43')
    for x in [313,377,556,641]:
        draw.polygon([(x,798),(x+39,802),(x+67,1030),(x-9,1057)],fill='#32425b')
    PROMPTS['BOSS']='Full figure painterly key art, an ancient undead Bell Regent in his archive. A physical vaulted doorway stands in the background on two carved straight pillars. Suspended small chimes hang from the lintel over the bare white-haired decomposed head. Silhouette of the ruler is massive through bell-shaped curved metal pauldrons and a flaring floor-length cloak, tapering wrists with two hands, solemn grey face, pitted bronze and aged blue-green plate over indigo silk. A unique hollow ceremonial bronze bell hangs over the chest with a single acid green illuminated clapper. A solemn dark fantasy creature, high quality illustrated heroic MMO dungeon boss, quiet dramatic three quarter lighting, cool shadows.'
    render('BOSS',base,620514,.87,['BOSS-R2: zachowana postać i dzwon','własna architektura arkady i płaszcz'],revision='-R3')

if __name__=='__main__':
    warrior_finish()
    with exclusive():regent()

"""Two local detail passes and the final two-dimensional paint fixes."""
from PIL import Image,ImageChops,ImageDraw,ImageFilter,ImageOps
from art005_factory import SIZE,ROOT,WORK,PROMPTS,exclusive,render,photo
from art005_lighting import local_light
from art005_warrior import pieces

def calibrate_details():
    img=photo(WORK/'UNDEAD-R2.png')
    for box in [(335,226,147,244),(484,244,125,225),(326,446,297,315)]:
        local_light(img,1,(990,606,1162,826),box,('#282139','#c4b5a5','#665b70'),133)
    PROMPTS['UNDEAD']='An adult revenant archivist shown in a neutral FULL BODY front view, plain torn short sleeveless tunic and loincloth, no equipment, bare pointed knees and bare feet. A lean grave-blue corpse with a long crooked neck thrust forward, tightly drawn sinews and sloping shoulders. Two elongated arms hang diagonally away from torso, empty long hands, two knees bent slightly. Detailed gaunt face, one dull amber eye in a sunken socket, cheekbones cut sharp like stone, greying hair, memorable crooked jaw and a subtle knowing grin. An expressive character study in painted heroic fantasy concept art, deep purplish ambient occlusion, warm oblique illumination across planar cheek, hand-painted anatomy and worn edges, large clear silhouette.'
    render('UNDEAD',img,620512,.935,['UNDEAD-R2: poprawna poza i dwie ręce','W1: oświetlenie szaty i płaszczyzn'],revision='-R3')
    src=pieces()['hammer']
    plate=Image.new('RGB',(480,752),'#c4bfb4')
    p=src.resize((258,546),Image.Resampling.LANCZOS)
    plate.paste(p,(111,96),p)
    local_light(plate,6,(800,411,966,539),(116,111,250,134),('#1c3440','#d3ac69','#69604c'),153)
    PROMPTS['GEAR']='Studio painting of ONE complete vertical fantasy forge maul, chunky bevelled head at the TOP, long straight narrow dark leather-wrapped handle reaching to the bottom. Amber glowing furnace turbine hub embedded in a broad blue green rectangular bronze hammerhead, thick gold bevels, three iron bands, bone-shaped curved bronze fins at its two ends. Epic MMORPG equipment. Oblique three-quarter volume of carved metal visible, painted scratches and highlights. Simple uniform pale beige background. Entire item isolated with generous margins, no text.'
    render('GEAR',plate,620545,.925,['GEAR-R2: piasta i konstrukcja młota','W6: odbicie z krawędzi płyty'],revision='-MAUL')

def finish_boss():
    dst=photo(WORK/'BOSS-R3.png')
    src=photo(WORK/'BOSS-R2.png')
    # Refit the selected skull study from the first close portrait onto the retained bell silhouette.
    pts=[(72,166),(93,145),(135,151),(174,140),(200,140),(214,174),(214,211),(200,239),(185,257),(178,293),(158,320),(127,327),(105,307),(97,272),(83,251),(72,223)]
    mask=Image.new('L',src.size)
    ImageDraw.Draw(mask).polygon([(345+x,165+y) for x,y in pts],fill=255)
    mask=mask.filter(ImageFilter.GaussianBlur(3))
    box=mask.getbbox();p=src.crop(box)
    p=Image.blend(p,ImageOps.colorize(ImageOps.grayscale(p),'#262136','#c6bdab',mid='#787786'),.32)
    width,height=116,142
    dst.paste(p.resize((width,height),Image.Resampling.LANCZOS),(345+85,165+85),mask.crop(box).resize((width,height),Image.Resampling.LANCZOS))
    dst.save(WORK/'BOSS-FINAL.png')
if __name__=='__main__':
    finish_boss()
    with exclusive():calibrate_details()

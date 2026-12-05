"""Rework the same subjects with volumetric guides and reference-patch lighting."""
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from art005_factory import WORK, REF, ROOT, SIZE, PROMPTS, exclusive, filtered_patch, photo, render
from art005_studies import gear, dungeon
import math

def feather(im, layer, rect, strength):
    x,y,w,h=rect
    m=Image.new('L',(w,h))
    ImageDraw.Draw(m).ellipse((2,2,w-3,h-3),fill=strength)
    im.paste(ImageOps.fit(layer,(w,h)),(x,y),m.filter(ImageFilter.GaussianBlur(min(w,h)*.085)))

def ref(n,rect):
    return photo(REF/f'{n}.png').crop(rect)

def local_light(im,n,rect,box,colors,strength):
    val=ImageOps.autocontrast(ImageOps.grayscale(ref(n,rect)),cutoff=1)
    layer=ImageOps.colorize(val,*colors)
    feather(im,layer,box,strength)

def lit_gear():
    plate=gear()
    # Six separate groups retain the same 3 by 2 spatial assignment as the flat guide.
    parts=[('PAIR-ARM-C-01',(21,53,388,297)),('FIX-ARM-C-02',(553,46,338,347)),
           ('FIX-ARM-A-05',(1000,111,375,243)),('ARM-A-03',(46,503,353,320)),
           ('ARM-C-07',(540,466,350,380)),('WPN-A-00',(1013,478,375,394))]
    for key,box in parts:
        source=photo(ROOT/'.local/art004/takes'/(key+'.png'))
        gray=ImageOps.autocontrast(ImageOps.grayscale(source),cutoff=2)
        colored=ImageOps.colorize(gray,'#111a35','#6f7980',mid='#406a68')
        feather(plate,colored,box,165)
    for x,y,w,h in [(69,110,302,236),(569,90,286,258),(1036,123,296,216),(105,543,258,245),(577,549,253,218),(1103,517,255,162)]:
        filtered_patch(plate,6,(854,420,1025,616),(x,y,w,h),245)
    return plate

def lit_boss():
    base=photo(WORK/'BOSS.png')
    # The artwork supplies small-scale value and edge structure only, with original silhouette/face.
    for box in [(115,246,251,281),(593,246,254,281),(353,362,260,271)]:
        local_light(base,6,(810,379,1023,583),box,('#13293a','#ddbb81','#37565c'),176)
    for box in [(219,560,178,457),(530,538,221,485)]:
        local_light(base,1,(1230,654,1438,972),box,('#191c34','#99807c','#49354c'),173)
    generated_head=photo(ROOT/'.local/art004/takes/FIX-RACE-3.png')
    feather(base,generated_head.crop((255,43,383,181)),(405,123,144,157),194)
    PROMPTS['BOSS']+=' Lavishly rendered dark fantasy book-cover painting, strong foreshortening and shadow under a tangibly THICK cast bell frame with a bell yoke, articulated plated fingers, deep folds, emphasize metal patina and brush-painted skin. No outline icon or diagram.'
    return base

def lit_dungeon():
    b=dungeon()
    old=photo(ROOT/'.local/art004/takes/PAINT-ROOM-A.png')
    for box in [(179,415,356,225),(496,283,278,236),(636,389,328,244),(903,236,353,226),(880,575,336,239)]:
        feather(b,old,box,138)
    return b

def lit_orc():
    base=photo(WORK/'ORC-R2.png')
    for box in [(259,198,154,144),(545,203,161,142),(203,347,125,164),(606,337,140,159),(357,280,112,124),(477,280,117,124)]:
        local_light(base,2,(186,167,339,386),box,('#27313c','#c3cb6f','#67813b'),146)
    filtered_patch(base,4,(208,516,314,629),(413,104,144,161),225)
    PROMPTS['ORC']+=' Illustrated fantasy bestiary painting, battered olive-jade skin with a weathered chin, an old cooper with an expressive asymmetrical face, massive trapezius, short thick fingers, thick oblique brush marks carve the shaped biceps. Sunset amber on his forehead, quiet violet backdrop. Anatomically painted knuckles and toes.'
    return base

def execute():
    render('DUNGEON',lit_dungeon(),620506,.945,['własny plan izometryczny','ART-004: detale warowni A','W2/W3: krawędzie wysokości i skały'],revision='-R2')
    render('BOSS',lit_boss(),620504,.966,['BOSS: własny łuk','ART-004: anatomia czaszki','W6: lokalny rozkład odbić','W1: załamania szat'],revision='-R2')
    render('GEAR',lit_gear(),620505,.947,['własny rytm piast i sześć gniazd','ART-004: materiał naramienników, pasa, pancerza, rękawic, butów i młota','W6: faktura i krawędzie światła'],revision='-R2')
    render('ORC',lit_orc(),620511,.915,['ORC-R2: anatomia','W2: przestrzenne światło na tułowiu i kończynach','W4: policzki i żuchwa'],revision='-R3')
if __name__=='__main__':
    with exclusive(): execute()

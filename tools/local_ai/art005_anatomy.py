"""Anatomy correction after examining the neutral body studies."""
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageOps
from art005_factory import ROOT, WORK, SIZE, PROMPTS, exclusive, filtered_patch, photo, render

def refine_bodies():
    orc=photo(WORK/'ORC.png')
    orc=ImageEnhance.Contrast(ImageOps.autocontrast(orc,cutoff=.8)).enhance(1.05)
    filtered_patch(orc,1,(414,551,652,782),(276,264,328,256),170)
    PROMPTS['ORC']+=' Strong sunlit planes across his forehead, deltoids and heavy forearms, violet bounce light under the jaw. Sculpt visible traps rising like two ramps into a thick short neck; enormous hands. Matte hand-painted ochre nicks and an old narrow brow scar.'
    render('ORC',orc,620511,.71,['ORC: pierwsza poza A','W1: lokalne krawędzie światłocienia'],revision='-R2')
    src=photo(ROOT/'.local/art004/takes/FIX-RACE-3.png').resize((640,864))
    # Segment the two arms from the existing anatomical concept. Rotate at each shoulder.
    src=ImageOps.colorize(ImageOps.grayscale(src),'#262136','#b7ab9a',mid='#796c82')
    enlarged=Image.new('RGB',(800,910),src.getpixel((0,0)))
    enlarged.paste(src,(80,20))
    for sign in (-1,1):
        mask=Image.new('L',src.size)
        points=[(69,174),(266,175),(264,258),(253,325),(251,370),(247,417),(245,541),(164,551),(160,250)]
        if sign==1:points=[(640-x,y) for x,y in points]
        ImageDraw.Draw(mask).polygon(points,fill=255)
        mask=mask.filter(ImageFilter.GaussianBlur(2))
        bg=Image.new('RGB',src.size,src.getpixel((2,2)))
        enlarged.paste(bg,(80,20),mask)
        layer=Image.new('RGBA',enlarged.size)
        arm=src.convert('RGBA');arm.putalpha(mask);layer.paste(arm,(80,20))
        anchor=((239 if sign==-1 else 401)+80,213)
        turned=layer.rotate(sign*17,Image.Resampling.BICUBIC,center=anchor)
        enlarged.paste(turned,mask=turned.getchannel('A'))
    enlarged=ImageOps.fit(enlarged,SIZE)
    filtered_patch(enlarged,4,(354,518,449,617),(425,99,114,135),230)
    PROMPTS['UNDEAD']='Full length solitary undead ferryman on a plain aubergine grey studio ground. Front view, A-pose. Exactly ONE pair of gaunt sleeveless arms, one empty hand on each side of the hips; bare feet, two thin arched shins. Mousetrap narrow shoulders, curved sternum, greatly elongated sinewy forearms, forebent neck, projecting cheekbones, hollow grey-violet undead face with a gold glint in one deep eye, a short white crest of hair. Patched sleeveless waistcoat hangs open in front and indigo knee wrap. His strong asymmetrical face is the focal point. Deliberate sharp violet cast shadows and warm ochre rimlight picked out with painted strokes. No UI, emblems or accessories.'
    render('UNDEAD',enlarged,620512,.78,['ART-004: FIX-RACE-3, dwie ręce obrócone w barkach','W4: struktura twarzy'],revision='-R2')

if __name__=='__main__':
    with exclusive():
        refine_bodies()

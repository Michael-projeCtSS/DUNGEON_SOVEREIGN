"""Matched-input calibration at a lower noise level and local skin/material finishing."""
from PIL import Image,ImageChops,ImageDraw,ImageFilter,ImageOps
from art005_factory import COMFY, WORK, PAINT, PROMPTS, exclusive, photo, read, render
from art005_lighting import local_light

def run_pair():
    data=read(WORK/'ORC-R3.json')
    # Preserve the selected original pose; drive muscle planes with localized light information.
    guide=photo(WORK/'ORC-R3.png')
    skin=('#364338','#b9ac73','#707a49')
    for box in [(270,236,108,93),(617,224,103,91),(182,399,90,116),(693,397,85,119)]:
        local_light(guide,2,(186,167,339,386),box,skin,99)
    PROMPTS['ORC']=data['prompt'].removesuffix(PAINT)
    reduced=guide.resize((18,14),Image.Resampling.BOX).resize(guide.size,Image.Resampling.BICUBIC)
    render('ORC',guide,data['seed'],.74,['ORC-R3: proporcja i poza','W2: lokalne płaszczyzny ramion'],revision='-STRUCT74')
    render('ORC',reduced,data['seed'],.74,['ORC-STRUCT74: identyczne wejście zredukowane do pola 18 × 14'],revision='-FIELD74')
    finish_orc()
    render_undead()

def finish_orc():
    # Retain soft transitions of the selected base and only a fraction of the sharp muscle-plane study.
    base=photo(WORK/'ORC-R3.png')
    mask=Image.new('L',base.size)
    d=ImageDraw.Draw(mask)
    for rect in [(217,203,410,364),(564,196,751,365),(153,344,281,517),(684,345,815,516),(356,372,624,512)]:
        d.ellipse(rect,fill=72)
    mask=mask.filter(ImageFilter.GaussianBlur(14))
    Image.composite(photo(WORK/'ORC-STRUCT74.png'),base,mask).save(WORK/'ORC-FINAL.png')
def render_undead():
    # Distinct bony face and exposed ribs, with real reference-driven soft light across planes.
    dead=photo(WORK/'UNDEAD-R3.png')
    local_light(dead,4,(354,518,449,617),(438,101,93,105),('#23363e','#b2b6ab','#6d7980'),119)
    local_light(dead,5,(287,333,449,460),(373,271,173,211),('#283748','#9cb0a9','#566776'),89)
    PROMPTS['UNDEAD']=read(WORK/'UNDEAD-R3.json')['prompt'].removesuffix(PAINT)
    render('UNDEAD',dead,620512,.68,['UNDEAD-R3: dwuramienna baza','W4: światło na twarzy','W5: rytm cienia pod żebrami'],revision='-R4')
if __name__=='__main__':
    with exclusive():run_pair()

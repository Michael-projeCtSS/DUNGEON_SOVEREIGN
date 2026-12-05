"""Private matched-seed diagnostic: replace the structured input by its 18×14 color field."""
from PIL import Image
from art005_factory import COMFY, WORK, PAINT, PROMPTS, exclusive, photo, read, render

if __name__=='__main__':
    data=read(WORK/'ORC-R3.json')
    guide=photo(COMFY/'input/DS_ART005_ORC-R3.png')
    reduced=guide.resize((18,14),Image.Resampling.BOX).resize(guide.size,Image.Resampling.BICUBIC)
    PROMPTS['ORC']=data['prompt'].removesuffix(PAINT)
    with exclusive():
        render('ORC',reduced,data['seed'],data['denoise'],['ORC-R3: to samo wejście zredukowane do pola 18 × 14'],revision='-TEST18')

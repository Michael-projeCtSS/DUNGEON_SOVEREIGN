"""Isolate the paired painted shoulder shells for the modular concept board."""
from PIL import Image,ImageDraw,ImageFilter,ImageOps
from art004_factory import TAKES,image,read,write,digest
MASKS={
 'A':[(33,66),(54,53),(83,39),(105,30),(112,29),(109,54),(121,83),(111,102),(90,115),(69,123),(50,110),(39,90)],
 'B':[(34,139),(39,111),(54,88),(72,74),(104,57),(110,60),(109,85),(118,111),(110,133),(85,148),(72,159),(66,172),(42,181),(29,173),(31,159),(36,149)],
 'C':[(86,151),(91,129),(98,113),(108,106),(117,98),(119,100),(124,125),(123,138),(109,146),(93,153)]}
def compose(f):
    key='ARM-'+f+'-01';src=TAKES/(key+'.png');im=image(src)
    polygon=[(int(x*im.width/317),int(y*im.height/300)) for x,y in MASKS[f]]
    mask=Image.new('L',im.size);ImageDraw.Draw(mask).polygon(polygon,fill=255)
    cut=im.convert('RGBA');cut.putalpha(mask.filter(ImageFilter.GaussianBlur(.7)));cut=cut.crop(cut.getbbox())
    cut=ImageOps.contain(cut,(257,252))
    # Place the same design on both sides; a separate fitting is required for each body.
    plate=Image.new('RGB',(592,560),'#d9d3c6')
    for index,part in enumerate([cut,ImageOps.mirror(cut)]):
        pos=(int(plate.width*(.27+.46*index)-part.width/2),int(plate.height*.46-part.height/2))
        plate.paste(part,pos,part)
    out=TAKES/('PAIR-'+key+'.png');plate.save(out)
    write(out.with_suffix('.json'),dict(cell=out.stem,family=f,kind='gear',refs=[key],size=plate.size,
          method='Maska wybranej płytki z koncepcyjnego napierśnika; druga strona jest lustrzanym odpowiednikiem. Bez dodatkowej generacji.',
          source_sha256=digest(out),outline_pixels=polygon))
if __name__=='__main__':
    for family in 'ABC':compose(family)

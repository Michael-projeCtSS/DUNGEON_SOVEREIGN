"""Final silhouette pass using the original guild uniform as the image anchor."""
from art004_factory import generate,image,TAKES,write,digest,exclusive
from art004_nave import nave
def tint_anchor(src,key):
    # Warm skin is shifted toward sage while dark metal, hair and maroon cloth retain their values.
    im=image(TAKES/(src+'.png'));hsv=im.convert('HSV');pix=hsv.load()
    for y in range(hsv.height):
        for x in range(hsv.width):
            h,s,v=pix[x,y]
            if 5<=h<=24 and 56<s<230 and v>54:
                pix[x,y]=(int(35+h*.55),int(s*.82),v)
    out=TAKES/(key+'.png');hsv.convert('RGB').save(out)
    write(out.with_suffix('.json'),dict(cell=key,kind='character',refs=[src],method='Studium zmiany lokalnej barwy skóry i ciepłych brązów przed powtórnym kodowaniem VAE.',source_sha256=digest(out)))
def run():
    desc=[
     'Full length portrait of a veteran male orc floodgate marshal with an intelligent broad heavy sage-green face, weathered brow, tiny lower fangs just at the lip and a grey mustache. Adult anatomy six and a half heads tall, long powerful legs. He wears a russet red command sash, a finely made dark iron brigandine, parchment survey rolls and a thick bronze key at his belt. One engineers hammer with a wooden grip in his right hand. Dignified measured stance and complete boots.',
     'Full length adult green orc carpenter, broad jaw, small lower teeth and thick black beard, wearing a brown short leather apron. One single ordinary heavy woodworkers mallet in his right hand. Muscular but anatomically balanced broad ribcage, long legs, thick boots, alert expression.',
     'Full length mature female orc soldier, strong sage green face, dark braided hair, short ivory lower fangs just at the mouth, intelligent expression, tall rectangular timber shield at her side and one short baton. Black iron lamellar armor with russet cloth and leather straps. Six and a half heads tall.',
     'Full length adult female orc fighter with sage green skin and a dark topknot, a scar above her right eyebrow, strong broad face and tiny ivory lower fangs. Wears practical dark steel and brown leather. Holds a SINGLE SHORT HAMMER in her right hand, grips a large tall shield in her left. Adult natural proportions, grounded stance.']
    for i,(id,prompt) in enumerate(zip(['00','01','02','05'],desc)):
        anchor='TINT-A-'+id;tint_anchor('CAST-A-'+id,anchor)
        generate('FINAL-CAST-A-'+id,'A','character',prompt,(640,864),90344+i,anchor,.74,True)
    for i,f in enumerate(['B','C']):
        extra={'B':'Chased pewter over black steel, dusty teal cloth.','C':'Verdigris bronze strips and plum cloth.'}[f]
        generate(f'FINAL-CAST-{f}-05',f,'character',desc[-1]+' '+extra,(640,864),90354+i,'FINAL-CAST-A-05',.68,True)
    for i,f in enumerate('ABC'):
        equip={'A':'walnut leather and weathered red sash','B':'blackened steel scale, dusty teal sash','C':'olive leather and plum woven overcoat'}[f]
        generate('FINAL-CAST-'+f+'-07',f,'character','Full length character portrait of a mature DWARVEN male fencing master, solid broad short adult frame, square head, a well-groomed RED BEARD and thick red eyebrows, knowing grin. Serious hand-painted heroic fantasy proportions. Short thick legs in heavy boots. Practical '+equip+', a single short broad saber held diagonally at his side. Amber light on cheek planes.',(640,864),94360+i,
                 'FINAL-CAST-A-07' if i else None,.76 if i else .92,True)
    generate('FINAL-CAST-B-00','B','character','Solemn undead high magistrate with pale skeletal face. Regal teal and charcoal robes, a high square mantle and broad layered pewter shoulder plates. An oversized bronze rectangular seal of office hangs from a chain above her sternum. Both EMPTY hands visible and resting at her sides. Clear dignified silhouette. Full figure, feet visible, no weapon.',(640,864),95386,'CAST-B-00',.77,True)
    generate('FINAL-RACE-0','A','race','Full body neutral FRONT view anatomy illustration. An adult woman with broad powerful orcish olive-green features, a wide jaw and strong straight nose, a narrow ivory tooth at the corner of the mouth. The face is calm and intelligent, compact black braided hair. Plain undyed sleeveless linen tunic belted at the waist, plain loose brown knee-length pants, empty bare hands slightly away from hips, two bare feet planted apart. She wears only plain clothes. Natural adult proportions.',(640,864),97159,'FINAL-CAST-A-02',.87,True)
if __name__=='__main__':
    with exclusive():
        nave()
        run()

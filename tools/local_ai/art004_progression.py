"""One fixed actor, garment-only repainting with preserved face, hands and stance."""
from PIL import Image,ImageDraw,ImageFilter,ImageOps
from art004_factory import PRIVATE,TAKES,COMFY,REF,RECIPE,generate,exclusive,graph,submit,read,write,digest,image,abstraction
LEVELS=[
 'A simple worn oat linen healer tunic, patched brown waist wrap and one small pouch, no ornaments.',
 'A fitted russet quilted gambeson, quilted elbow sleeves and a broad new leather satchel harness holding two clay medicine jars. Practical leather shin guards.',
 'A distinctive deep teal split travelling tabard with cream piping, short bronze shoulder cap, neat leather holsters with three blue medicinal vials. Pale bandage rolls and asymmetrical forearm wraps.',
 'A master field surgeon in elaborate layered burgundy cloth and interlocking bronze rib plates. Broad pleated shoulder mantle and a slim reagent case at his hip. Inset amber medical lenses.',
 'One-of-a-kind vestments of the Flood Physician: wide asymmetrical carved bronze collar with two cobalt glass water reservoirs, overlapping split ivory and oxblood mantles, richly carved spiral clasps and a full dark teal embroidered coat. Tiny amber lights on the belt. Human-sized wearable costume.'
]
def repaint(level):
    key=f'PROG-{level}';out=TAKES/(key+'.png')
    if out.exists():return
    base=image(TAKES/'RACE-1.png')
    if level==0:
        base.save(out)
        row=read(TAKES/'RACE-1.json')
        write(TAKES/(key+'.json'),dict(row,cell=key,kind='progression',method='Ponowne użycie tej samej postaci i bazowej odzieży',refs=['RACE-1']))
        return
    size=base.size
    mask=Image.new('L',(288,400));d=ImageDraw.Draw(mask)
    spread=[0,0,4,8,13][level]
    pts=[(96-spread,103),(118,95),(124,101),(134,111),(146,116),(151,102),(158,96),(183+spread,105),(192+spread,121),(193,145),(185,157),(179,171),(181,199),(184+spread,237),(194+spread,291),(184,330),(151,334),(143,271),(136,270),(132,328),(97,332),(84-spread,316),(91-spread,258),(93,223),(99,198),(100,164),(85,150),(85-spread,132)]
    d.polygon(pts,fill=255)
    mask=mask.resize(size,Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(2.8))
    # Introduce family paint only inside cloth. Face and hand pixels remain identical across tiers.
    colored=Image.blend(base,abstraction(TAKES/'PAINT-ROOM-A.png',size),.15)
    init=Image.composite(colored,base,mask)
    src=key+'-base.png';mname=key+'-mask.png'
    init.save(COMFY/'input'/src);mask.convert('RGB').save(COMFY/'input'/mname)
    run=graph(RECIPE);prompt='Front facing full body heroic fantasy illustration of the same smiling dark brown-skinned human man with short black curls, both hands resting by his sides. '+LEVELS[level]+' Hand painted field attire for the orcish floodgate guild, practical stitching, clean bold shape design, parchment studio background. The healer carries all equipment on his body.'
    run['2']['inputs']['text']=prompt
    run['8']={'class_type':'LoadImage','inputs':{'image':src}}
    run['9']={'class_type':'VAEEncode','inputs':{'pixels':['8',0],'vae':['1',2]}}
    run['10']={'class_type':'LoadImageMask','inputs':{'image':mname,'channel':'red'}}
    run['11']={'class_type':'SetLatentNoiseMask','inputs':{'samples':['9',0],'mask':['10',0]}}
    seed=83201+level;denoise=.93
    run['5']['inputs'].update(seed=seed,steps=8,denoise=denoise,latent_image=['11',0])
    prefix='DS_factory/ART004/'+key+'_'+str(seed);run['7']['inputs']['filename_prefix']=prefix
    record=PRIVATE/'history'/(key+'.json')
    outputs=submit(run,prefix,500,record)
    generated=image(next(p for p in outputs if p.suffix=='.png'))
    Image.composite(generated,base,mask).save(out)
    job=read(record);ev=dict(job['history']['status']['messages'])
    write(TAKES/(key+'.json'),dict(cell=key,kind='progression',family='A',prompt=prompt,seed=seed,refs=['RACE-1','PAINT-ROOM-A'],size=list(size),steps=8,cfg=1,sampler='euler',scheduler='simple',denoise=denoise,workflow=RECIPE,model=run['1']['inputs']['ckpt_name'],mask_sha256=digest(COMFY/'input'/mname),source_sha256=digest(out),prompt_id=job['prompt_id'],method='VAEEncode + SetLatentNoiseMask + kompozycja w obszarze garderoby',server_seconds=(ev['execution_success']['timestamp']-ev['execution_start']['timestamp'])/1000))
if __name__=='__main__':
    with exclusive():
        for i in range(5):repaint(i)
        for i,desc in [
         (0,'Full body adult green-skinned ORC woman, massive broad muscular torso and neck, green face with broad flat nose, wide heavy jaw, lower ivory tusks, long pointed ears, heavy eyebrows and black braided topknot. Simple sleeveless undyed linen shift and breeches, both feet bare, hands open and arms extending down and out in a neutral A-pose. Strict frontal anatomy sheet.'),
         (2,'An adult stout DWARF woman standing front, with an exceptionally short stocky body four and a half heads tall, thick short legs, muscular wide forearms, broad freckled nose and chin, two long heavy ginger braids. Plain sleeveless gray linen undershirt and rolled knee breeches. Neutral A pose, barefoot.'),
         (3,'Tall gaunt undead REVENANT man, visibly dead pale grey-blue skin, sunken charcoal eye sockets, high cheekbones, hollow temples, pale narrow lips, silver cropped hair, intact face, wiry elongated forearms. Short plain grey linen tunic with sleeves rolled up, unarmed barefoot neutral A pose with palms visible.')]:
            generate('FIX-RACE-'+str(i),'B' if i==3 else 'A','race',desc,(640,864),86511+i,denoise=.91,brief_only=True)

"""Repaint the obstructed lower nave in the B study while preserving its existing walls."""
from PIL import Image,ImageDraw,ImageFilter
from art004_factory import TAKES,PRIVATE,COMFY,RECIPE,graph,submit,read,write,digest,image,exclusive
def nave():
    key='FINAL-ROOM-B';out=TAKES/(key+'.png')
    if out.exists():return
    base=image(TAKES/'PAINT-ROOM-B.png');w,h=base.size
    def coords(pts):return [(round(x*w),round(y*h)) for x,y in pts]
    # The dry floor joins the side aisles; leave a narrow gutter on the far side.
    poly=coords([(.30,1),(.31,.77),(.43,.64),(.49,.51),(.56,.45),(.62,.54),(.68,.65),(.73,.77),(.83,.88),(.75,1)])
    mask=Image.new('L',base.size);ImageDraw.Draw(mask).polygon(poly,fill=255)
    floor=Image.new('RGB',base.size,'#617378');d=ImageDraw.Draw(floor)
    import random
    rng=random.Random(44)
    for row in range(13):
        y=int(.40*h+row*45)
        for col in range(15):
            x=col*112+(row%2)*49
            value=rng.randrange(-7,8)
            d.polygon([(x,y),(x+110,y-13),(x+126,y+24),(x+16,y+38)],fill=(109+value,123+value,125+value))
    init=Image.composite(floor,base,mask)
    mask=mask.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(8))
    src=key+'-init.png';mn=key+'-mask.png';init.save(COMFY/'input'/src);mask.convert('RGB').save(COMFY/'input'/mn)
    run=graph(RECIPE)
    prompt='High oblique aerial painted view looking down onto the broad walkable stone floor of a vaulted gothic dungeon nave. Large worn slate flagstones in cool blue grey, a central unoccupied dry combat aisle, engraved rectangular bands and a shallow step to the side reading gallery. Green spectral canal only along the far narrow edge. The stone floor connects the left gallery to the right stair. Volumetric cool light falls across the floor from the tall arch behind. A few old cracks and a small cluster of fallen papers. Hand painted heroic fantasy environment artwork, no text.'
    run['2']['inputs']['text']=prompt
    run['8']={'class_type':'LoadImage','inputs':{'image':src}}
    run['9']={'class_type':'VAEEncode','inputs':{'pixels':['8',0],'vae':['1',2]}}
    run['10']={'class_type':'LoadImageMask','inputs':{'image':mn,'channel':'red'}}
    run['11']={'class_type':'SetLatentNoiseMask','inputs':{'samples':['9',0],'mask':['10',0]}}
    seed=95381;run['5']['inputs'].update(seed=seed,steps=8,denoise=.82,latent_image=['11',0])
    prefix='DS_factory/ART004/'+key;run['7']['inputs']['filename_prefix']=prefix
    record=PRIVATE/'history'/(key+'.json');files=submit(run,prefix,500,record)
    im=image(next(p for p in files if p.suffix=='.png'))
    Image.composite(im,base,mask).save(out)
    job=read(record);ev=dict(job['history']['status']['messages'])
    write(TAKES/(key+'.json'),dict(cell=key,family='B',kind='room',prompt=prompt,seed=seed,refs=['PAINT-ROOM-B'],size=[w,h],steps=8,cfg=1,sampler='euler',scheduler='simple',denoise=.82,workflow=RECIPE,model=run['1']['inputs']['ckpt_name'],mask_sha256=digest(COMFY/'input'/mn),source_sha256=digest(out),prompt_id=job['prompt_id'],method='Miejscowa korekta suchej nawy. VAEEncode + SetLatentNoiseMask + kompozycja.',server_seconds=(ev['execution_success']['timestamp']-ev['execution_start']['timestamp'])/1000))
if __name__=='__main__':
    with exclusive():nave()

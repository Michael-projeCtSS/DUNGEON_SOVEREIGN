"""Private image references -> original 2D exploration. Only finished plates leave the studio."""
import argparse
import hashlib
from pathlib import Path
from PIL import Image, ImageDraw, ImageOps, ImageFilter
from asset_factory import ROOT, COMFY, exclusive, graph, submit, read, write
from art004_brief import FAMILIES, ROOMS, STYLE, studies

PRIVATE = ROOT/'.local/art004'
REF = PRIVATE/'references'
TAKES = PRIVATE/'takes'
PUBLIC = ROOT/'reports/ART-004'
RECIPE = 'flux_concept_api.json'

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def image(path):
    with Image.open(path) as source:
        return source.convert('RGB')

def abstraction(path, size, grid=(18,14)):
    return ImageOps.fit(image(path),size).resize(grid,Image.Resampling.BOX).resize(size,Image.Resampling.BICUBIC)

def base_image(family, kind, size):
    ids={'A':[1,3,4], 'B':[5,6,1], 'C':[2,3,1]}[family]
    refs=[REF/f'{n}.png' for n in ids]
    if kind=='character' or kind=='race':
        refs.append(REF/'4.png')
    base=abstraction(refs[0],size)
    for i,ref in enumerate(refs[1:],2):
        base=Image.blend(base,abstraction(ref,size),1/i)
    room=TAKES/f'PAINT-ROOM-{family}.png'
    if kind!='room':
        base=Image.blend(base,abstraction(room,size,(72,54)),.57)
        return base,[f'W{n}' for n in ids]+(['W4'] if kind in ('race','character') else [])+[room.stem]
    return base,[f'W{n}' for n in ids]

def room_layout(family,size):
    # Value masses for the open approach and two service wings in an oblique view.
    w,h=size
    def poly(pts,color):
        draw.polygon([(int(x*w),int(y*h)) for x,y in pts],fill=color)
    palettes={'A':('#392e27','#a07850','#67503b','#5b5050','#bd8554'),'B':('#222939','#63757b','#38465b','#394052','#719d95'),'C':('#31433d','#b7a16d','#567663','#435359','#c5b07a')}
    dark,floor,side,wall,edge=palettes[family]
    plate=Image.new('RGB',size,dark)
    draw=ImageDraw.Draw(plate)
    poly([(0,.64),(.58,.14),(1,.42),(.76,.70),(.46,.79),(.19,1),(0,1)],floor)
    poly([(.04,.53),(.54,.08),(.54,.25),(.06,.68)],wall)
    poly([(.54,.08),(.98,.33),(.98,.48),(.54,.25)],side)
    poly([(0,.92),(.21,.72),(.32,.78),(.10,1),(0,1)],edge)
    poly([(.49,.46),(.66,.32),(.89,.45),(.73,.58)],edge)
    return plate.filter(ImageFilter.GaussianBlur(8))

def generate(key,family,kind,description,size,seed,anchor=None,denoise=None,brief_only=False):
    target=TAKES/(key+'.png')
    record=TAKES/(key+'.json')
    if target.is_file() and record.is_file():return
    TAKES.mkdir(parents=True,exist_ok=True)
    colors,ids=base_image(family,kind,size)
    if kind=='room':
        if key.startswith('REV'):
            from art004_layout import thumbnail
            init=Image.blend(thumbnail(family,size),colors,.21)
        else:
            init=Image.blend(room_layout(family,size),colors,.33)
        framing='Wide oblique overhead game environment painting, high strategic view looking into a roofless working interior, visible inhabited corridors continue past the edges of the composition. '
    else:
        init=Image.blend(Image.new('RGB',size,'#c7beb0'),colors,.35)
        framing='One single centered full subject in three-quarter view on a plain light warm gray studio ground. Generous clear margins, entire subject inside the picture. No collage or text. '
    if anchor:
        init=Image.blend(ImageOps.fit(image(TAKES/(anchor+'.png')),size),init,.13)
        ids.append(anchor)
    prompt=framing+description+' '+FAMILIES[family]+' '+STYLE
    if brief_only:
        prompt=description+' Painterly heroic fantasy PC game concept art, sculpted volume and hand-painted edges. Pale neutral studio background. Complete subject centrally framed with space on all sides.'
    if kind in ('character','race','progression'):
        prompt+=' Exactly one adult with two arms and two legs, readable expressive face, separated hands, both boots visible. Anatomically grounded, natural weight, no wings. '
    prefix='DS_factory/ART004/'+key+'_'+str(seed)
    name='DS_ART004_'+key+'.png'
    init.save(COMFY/'input'/name)
    run=graph(RECIPE)
    run['2']['inputs']['text']=prompt
    run['8']={'class_type':'LoadImage','inputs':{'image':name}}
    run['9']={'class_type':'VAEEncode','inputs':{'pixels':['8',0],'vae':['1',2]}}
    strength=denoise if denoise else (.85 if kind=='room' else .90)
    steps=8 if key.startswith('PAINT-') else (6 if brief_only else 4)
    run['5']['inputs'].update(seed=seed,steps=steps,denoise=strength,latent_image=['9',0])
    run['7']['inputs']['filename_prefix']=prefix
    raw=PRIVATE/'history'/(key+'.json')
    outs=submit(run,prefix,500,raw)
    output=next(p for p in outs if p.suffix.lower()=='.png')
    image(output).save(target)
    result=read(raw)
    events=dict(result['history']['status']['messages'])
    write(record,dict(cell=key,family=family,kind=kind,prompt=prompt,seed=seed,refs=ids,
                      reference_method='Low-frequency RGB fields, blended with spatial block-in or neutral ground. Optional original sketch anchor.',
                      workflow=RECIPE,model=run['1']['inputs']['ckpt_name'],size=size,
                      sampler=run['5']['inputs']['sampler_name'],scheduler=run['5']['inputs']['scheduler'],cfg=1,steps=steps,
                      denoise=strength,prompt_id=result['prompt_id'],source_sha256=digest(target),init_sha256=digest(COMFY/'input'/name),
                      server_seconds=(events['execution_success']['timestamp']-events['execution_start']['timestamp'])/1000))
    print(key,flush=True)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('stage',choices=['rooms','studies','layout-trial'])
    args=p.parse_args()
    with exclusive():
        if args.stage=='rooms':
            for k,desc in ROOMS.items():generate('ROOM-'+k,k,'room',desc,(1344,896),74000+ord(k))
            directions=[
                'Gigantic RED CANYON orcish floodgate workshop, enormous weathered timber waterwheel on one side, bright red knotted suspended banners, lashing ropes across massive ceiling joists, riveted gates, cargo cranes and lumber. The open muster aisle connects two working side bays and a raised captains balcony. Five small visible orc workers.',
                'A many-aisled gothic subterranean archival cathedral, its high rib vaults plunging into blue mist; rows of side burial-file niches with green lanterns, stairs ascending to a black stone magistrates bench occupied by a tall undead woman. Bridges over a narrow flooded aisle.',
                'A living SUNKEN RAIN TEMPLE interior inside a green limestone grotto. Huge fig roots curve around stepped terraces, vines and ferns over split aqueducts; limpid turquoise stream beside dry golden sandstone floor, amber-lit raised nursery porch, plum cloth and brass seed lamps.']
            for i,(f,desc) in enumerate(ROOMS.items()):
                generate('PAINT-ROOM-'+f,f,'room','Highly detailed hand-painted isometric cutaway game environment key art. '+directions[i]+' '+desc,(1344,896),471021+i,'ROOM-'+f,.91)
        elif args.stage=='layout-trial':
            for i,(f,desc) in enumerate(ROOMS.items()):
                generate('REV-ROOM-'+f,f,'room','Isometric cutaway matte painting on a double page of an illustrated fantasy world atlas. Three connected chambers continuing beyond frame, carved into a vast mountainside. Bold painted shadows, richly textured surfaces, complex irregular cross section. '+desc,(1344,896),84142+i,denoise=.79)
        else:
            for job in studies():generate(*job)

"""Six local concept studies. Private guides stay outside the report and Git."""
import argparse
from hashlib import sha256
from pathlib import Path
from uuid import uuid4
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from asset_factory import COMFY, ROOT, exclusive, graph, read, request, submit, validate, write

WORK = ROOT / '.local/art005'
REF = ROOT / '.local/art004/references'
PUBLIC = ROOT / 'reports/ART-005'
SIZE = (960, 1152)
MODEL = 'flux_concept_api.json'
PAINT = (' A full-page hand painted heroic high fantasy MMORPG illustration. Sculpt the '
         'form with broad saturated gouache strokes, chunky sweeping curves, deep indigo '
         'occlusion shadows, warm sunlit bevels and deliberate exaggeration. Clear edges, '
         'energetic shape rhythm. No writing, logo, border or UI.')
PROMPTS = {
    'ORC': 'Entire body of one massive adult green orc foundry captain called Ruk, straight-on relaxed neutral A-pose for a character designer. Two hands hanging apart from hips, palms inward, elbows away from waist, heavy bare feet. Barrel chest, shoulders four head widths across, thick bull neck, projecting square lower jaw, broad flattened nose, one chipped short upward tusk, split left eyebrow, black undercut with a copper-bound braid. Huge mobile forearms, short heavily muscled legs. Expressive intelligent amber eyes. Bare torso with deep mint and moss skin planes, one faded ochre diagonal guild tattoo above the collarbone. Simple indigo wrapped shorts and cord, no armor or carried items. Neutral cool lavender smoky backdrop, unbroken silhouette, generous margins.',
    'UNDEAD': 'One full body neutral front anatomy portrait of an adult undead archive messenger. Extreme lanky angular silhouette, angular narrow ribcage leaning forward, very long forearms and knuckled hands away from thighs in an A-pose, hooked bony shoulders, slightly bowed thin legs, elongated bare feet. Sallow violet-blue skin pulled across the bone. Strong distinct face with hollow cheeks, deep-set yellow lantern eyes, asymmetrical missing nose bridge, gaunt jaw, swept ivory hair tuft, clean stylized silhouette. Tattered plain sleeveless indigo linen waist wrap, exposed anatomy, no armor, headgear or equipment. Front view on an uncluttered muted ground with entire head and both feet visible.',
    'WARRIOR': 'Full body portrait of the SAME massive green orc captain in his legendary Sluicebreaker regalia. His green face and small chipped tusk are EXPOSED. Immense sweeping terraced pauldrons carved like river mill vanes, thick turquoise oxidized bronze over night-indigo enamel, molten amber circular bearing housings in each shoulder and belt, broad stepped collar below the jaw, ochre rivets, layered tidal lamellae, thick leather straps, asymmetric dark indigo divided skirt, two heavy boots. One immense bronze forge maul at his right side with a hollow amber sunwheel inside the squared head. Heroic looming power, exaggerated broad volumes over compact hips. Neutral painted background. Read as the master of the flood gates at thumbnail size.',
    'BOSS': 'Monumental full figure portrait of the ancient undead Sovereign of the Soundless Bell. Tall inverted triangular silhouette. His gaunt exposed aquiline undead face is framed by an enormous suspended BROKEN BRONZE BELL ARCH rising behind the shoulders, two segmented bell-shaped pauldrons and indigo funeral cloth cascading to the floor. His pectoral is a dark sunken bell with a small incandescent chartreuse clapper. Oxidized deep teal metal with bronze chipped rims, cascading weighty chains hanging from belt, extremely long hands, tapering robes. One ceremonial chime baton. Head bare with wispy white hair, jaw visible. Powerful original silhouette, blue-violet vault recedes behind him and mint underlight strikes the face. The arch is a single solid object, not wings. No skull ornaments, crown, demon horns or sword.',
    'GEAR': 'A production asset inventory plate with EXACTLY SIX individual large detached original epic items in two clean rows of three on dark desaturated blue studio paper. Top left a pair of tall turbine-blade pauldrons with inset amber bearings, top middle empty massive layered breastplate with circular amber sunwheel, top right a broad armored belt with segmented hip guard. Bottom left two heavy gauntlets, bottom middle a matched pair of thick high greaves and boots, bottom right a single WHOLE oversized forge maul with a cuboid head pierced by a round amber turbine and a long wrapped shaft. No mannequin or wearer. All six groups together are one Sluicebreaker set for a giant orc: swept scalloped teal-black enamel plates, very broad bronze bevels, amber bearing hubs, indigo leather. Clear open space between individual items, three quarter component views, visible backing and attachment points, flat graphic composition.',
    'DUNGEON': 'A spectacular readable axonometric overhead cutaway painting of a substantial underground orc hydraulic fortress. The whole composition shows FIVE DISTINCT ROOFLESS walkable chambers separated by thick dark rock, linked by short wide L-shaped lit corridors at ground level. From lower left entrance sorting yard through a central OPEN muster hall with crimson banners, west to a two-furnace smithy, upper right to the elevated amber flywheel boss hall, right to a recessed map and stores room with a long strategy table and cranes. Draw the channel of green-blue water along an outer rim, not through the playable route. Thick terraced retaining walls in cut red basalt, huge bronze impellers, stepped arches, warm lava-orange furnaces, pools of teal reflected light. Tiny workers and equipment for scale, large quiet empty floors against densely decorated wall tops. Continuous rocky mountain around the cutaway, highest camera angle, zoomed OUT strategic planning view, dark silhouette gaps separate the rooms. No text.'
}

def photo(path):
    with Image.open(path) as src:
        return src.convert('RGB')

def digest(path):
    return sha256(path.read_bytes()).hexdigest()

def ground(size):
    return ImageOps.colorize(Image.radial_gradient('L').resize(size), '#adb0a4', '#364157')

def filtered_patch(canvas, ref, box, dest, opacity):
    """Transfer local value transitions and metal edges in a chosen anatomical/material region."""
    x,y,w,h = dest
    patch = ImageOps.fit(photo(REF/f'{ref}.png').crop(box), (w,h))
    patch = patch.filter(ImageFilter.GaussianBlur(2))
    texture = ImageChops.subtract(patch,patch.filter(ImageFilter.GaussianBlur(13)),offset=128)
    old = canvas.crop((x,y,x+w,y+h))
    painted = ImageChops.overlay(old,texture)
    feather = Image.new('L',(w,h))
    ImageDraw.Draw(feather).rounded_rectangle((5,5,w-6,h-6),radius=22,fill=opacity)
    canvas.paste(painted,(x,y),feather.filter(ImageFilter.GaussianBlur(8)))

def figure(undead=False):
    plate = ground(SIZE)
    if not undead:
        # Owner's architecture example, first box: retain large anatomy and weight distribution.
        cut = photo(REF/'7.png').crop((32,93,207,265))
        bg = ImageOps.grayscale(cut).point(lambda v: min(255,(250-v)*12) if v<250 else 0)
        crop = bg.getbbox()
        cut, bg = cut.crop(crop), bg.crop(crop)
        size = (718,986)
        cut = ImageOps.colorize(ImageOps.grayscale(cut), '#132939','#a6b563',mid='#527350')
        plate.paste(cut.resize(size,Image.Resampling.BICUBIC),(121,90),bg.resize(size,Image.Resampling.BICUBIC))
        filtered_patch(plate,4,(209,518,310,618),(396,132,165,161),212)
        filtered_patch(plate,1,(265,323,506,499),(238,255,262,216),105)
    else:
        draw=ImageDraw.Draw(plate)
        def poly(points,fill):
            draw.polygon(points,fill=fill)
        for side in (-1,1):
            def sidepoly(points,fill):
                poly([(480+side*x,y) for x,y in points],fill)
            sidepoly([(44,236),(126,214),(170,244),(196,377),(228,455),(244,535),(291,654),(287,704),(262,691),(237,633),(211,587),(156,473),(132,394),(97,343),(65,365)],'#737d8c')
            sidepoly([(16,577),(92,559),(105,690),(84,801),(115,893),(118,1009),(151,1048),(64,1051),(53,971),(42,859),(35,771),(5,667)],'#78818b')
        poly([(410,220),(467,194),(516,202),(555,222),(614,257),(586,368),(547,455),(560,528),(580,586),(530,644),(430,632),(383,584),(408,522),(419,454),(379,374),(350,263)],'#899297')
        for y in range(307,410,19):
            draw.arc((381,y-30,571,y+20),0,166,fill='#536471',width=7)
        draw.polygon([(429,229),(423,159),(439,105),(489,82),(536,113),(540,172),(513,226),(469,245)],fill='#9fa8a7')
        poly([(398,520),(558,505),(575,629),(534,668),(492,634),(442,681),(394,639)],'#494862')
        filtered_patch(plate,4,(354,518,449,617),(425,103,114,135),230)
        filtered_patch(plate,5,(279,311,457,439),(383,250,195,179),135)
    return plate

def render(key, guide, seed, denoise, refs, mask=None, revision=''):
    WORK.mkdir(parents=True,exist_ok=True)
    tag=key+revision
    name='DS_ART005_'+tag
    src=COMFY/'input'/(name+'.png')
    guide.save(src)
    run=graph(MODEL)
    run['2']['inputs']['text']=PROMPTS[key]+PAINT
    run['8']={'class_type':'LoadImage','inputs':{'image':src.name}}
    run['9']={'class_type':'VAEEncode','inputs':{'pixels':['8',0],'vae':['1',2]}}
    latent=['9',0]
    if mask is not None:
        m=src.with_name(name+'-mask.png')
        mask.convert('RGB').save(m)
        run['10']={'class_type':'LoadImageMask','inputs':{'image':m.name,'channel':'red'}}
        run['11']={'class_type':'SetLatentNoiseMask','inputs':{'samples':latent,'mask':['10',0]}}
        latent=['11',0]
    run['5']['inputs'].update(seed=seed,steps=8,denoise=denoise,latent_image=latent)
    prefix='DS_factory/ART005/'+tag+'_'+uuid4().hex[:12]
    run['7']['inputs']['filename_prefix']=prefix
    # Query the nodes used by this workflow; the full registry includes large unrelated schemas.
    registered={}
    for kind in sorted({n['class_type'] for n in run.values()}):
        registered.update(request('/object_info/'+kind))
    validate(run,registered)
    record=WORK/(tag+'-history.json')
    files=submit(run,prefix,600,record)
    result=photo(next(x for x in files if x.suffix=='.png'))
    if mask is not None:
        base=photo(WORK/'ORC-R3.png')
        result=Image.composite(result,base,mask)
    output=WORK/(tag+'.png')
    result.save(output)
    job=read(record)
    events=dict(job['history']['status']['messages'])
    data=dict(id=key,take=tag,model=run['1']['inputs']['ckpt_name'],workflow=MODEL,
              prompt=run['2']['inputs']['text'],seed=seed,steps=8,cfg=1,denoise=denoise,
              sampler='euler',scheduler='simple',size=list(result.size),refs=refs,
              nodes=[n['class_type'] for n in run.values()],init_sha256=digest(src),
              render_sha256=digest(output),job=job['prompt_id'],
              seconds=(events['execution_success']['timestamp']-events['execution_start']['timestamp'])/1000)
    if mask is not None:
        data['mask_sha256']=digest(m)
    write(WORK/(tag+'.json'),data)
    print(tag,data['seconds'],flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('stage',choices=['bodies','equipment','dungeon','warrior'])
    args=parser.parse_args()
    with exclusive():
        if args.stage=='bodies':
            render('ORC',figure(),620501,.84,['W7: sylwetka orka','W4: żuchwa','W1: przejścia walorowe'])
            render('UNDEAD',figure(True),620502,.88,['własny szkic anatomii','W4: policzki i oczodoły','W5: rytm cieni'])
        else:
            from art005_studies import study
            study(args.stage)

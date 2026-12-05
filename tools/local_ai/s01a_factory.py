"""Local concept and mesh trials; a trial is never an owner approval."""
import argparse
import hashlib
import shutil
import uuid
from pathlib import Path
from PIL import Image
from asset_factory import ROOT, COMFY, exclusive, graph, input_set, read, submit, write

ART = ROOT / 'reports/SPRINT-01A/art'
RAW = ROOT / 'models3d/inbox/S01A'
STYLE = ('Original heroic fantasy game art of the Brass Moth Observatory, richly hand-painted gouache texture, broad sculptural shapes, '
         'soft shadow gradients painted into material, worn light-catching gold edges, blue-black shadows, deep petroleum green, deep oxblood and aged honey bronze. ')
PLATE = (' Single isolated whole object centered on seamless pure white background, no cast shadow, no platform, no floor, '
         'strong near-frontal three-quarter modeling reference, enough margin around the entire object. No lettering or borrowed emblems.')
PROMPTS = {
    'ART-003': 'High oblique isometric cutaway of a square dungeon observatory. A broad clear slate combat floor with faded astronomical circles, '
        'massive curved tapering buttresses, carved bronze moth wing reliefs, deep arched niches, draped burgundy pennants. '
        'An enormous armored warden in the far half on stepped dais. Five small individual adventurers near the open entrance. '
        'Ember orange braziers against cool blue twilight, turquoise arcane glass and tarnished gilded edges, ornament concentrated near walls. '
        'View inside a subterranean keep. Visually rich textured MMORPG environment painting. No frame or labels.',
    'arch': 'A single freestanding architectural wall bay, almost square frontal profile, thick solid continuous back wall of dark indigo stone. '
        'Twin tapered wing-shaped buttresses framing a recessed blind pointed arch, one copper moth medallion over the keystone, '
        'heavy golden beveled cornice, chipped masonry, turquoise enamel and hanging burgundy textile in the niche.'+PLATE,
    'boss': 'One full body original Moth Regent, imposing broad heavily armored male warrior monarch, standing firmly on two separated armored boots, '
        'elbows away from torso, large shoulders of overlapping brass moth-wing plates, split burgundy traveling cloak, blackened teal steel breastplate, '
        'ivory carved crested helmet with turquoise eyes, huge gauntlets and heroic proportions, arms resting apart, three-quarter front view.'+PLATE,
    'tank': 'Full body stout stocky female armored guardian, massive layered blue steel armor and huge rectangular embossed bronze tower shield held to side, short hammer, rooted separated boots.'+PLATE,
    'healer': 'Full body tall female oracle in flowing ivory and peacock teal embroidered vestments, flared hood, gentle human face, large ivory crescent staff to side, sleeves away from waist, standing.'+PLATE,
    'ranger': 'Full body lean hooded woodland scout, green and ochre leather armor, curved longbow held at side, quiver, staggered tall boots, asymmetrical fur shoulder.'+PLATE,
    'mage': 'Full body elderly astral sorcerer wearing elaborate violet robes, broad angled hat, orbit-shaped brass staff with turquoise crystal, dark beard and layered sash.'+PLATE,
    'duelist': 'Full body swashbuckling female mercenary wearing fitted crimson and warm leather armor, two broad curved blades held away on either side, long swept braid, high dark boots.'+PLATE,
    'stone': 'Seamless top-down environmental texture swatch, ancient blue grey slate flagstone, mineral washes and warm brown patina, large irregular fissures, subtle small chips, painted diffuse color, flat illumination. Fill entire square, no object, no border.',
    'floor-paint': 'Diffuse albedo map only. Entire image filled edge to edge by a continuous weathered slab of muted blue gray limestone. Broad hand painted strokes, soft worn color variation, very sparse sienna mineral veins, chipped edges, very fine hairline cracks. Flat orthographic overhead material scan. No border, objects, emblems, lettering or lighting.',
    'basalt': 'Top down hand painted game environment texture completely filled with rough stratified slate bedrock and dark moss green and blue petrol minerals. Richly detailed, broad painterly brush strokes, worn warm highlights along organic fissures, patches of oxidation and earth. Flat rock surface covering the full image, no isolated objects, no people, no furniture, no text, no frame.',
}
def make(kind, asset):
    ART.mkdir(parents=True,exist_ok=True)
    RAW.mkdir(parents=True,exist_ok=True)
    src=ART/(asset+'.png')
    dest=src if kind=='image' else RAW/(asset+'.glb')
    if dest.exists():
        print('Already present:',dest.name)
        return
    token=uuid.uuid4().hex
    prefix=f'DS_factory/S01A/{asset}_{token}'
    filename='flux_concept_api.json' if kind=='image' else 'pixal3d_chest_api.json'
    run=graph(filename)
    if kind=='image':
        input_set(run,'2','text',PROMPTS[asset] if asset in ('floor-paint','basalt') else STYLE+PROMPTS[asset])
        run['4']['inputs'].update(width=1024,height=1024)
        input_set(run,'5','seed',53003+list(PROMPTS).index(asset))
        input_set(run,'7','filename_prefix',prefix)
        if asset=='ART-003':
            ref='S01A_'+token+'.png'
            shutil.copyfile(ROOT/'reports/SPRINT-01/art/ART-002.png',COMFY/'input'/ref)
            run['8']={'class_type':'LoadImage','inputs':{'image':ref}}
            run['9']={'class_type':'VAEEncode','inputs':{'pixels':['8',0],'vae':['1',2]}}
            run['5']['inputs'].update(latent_image=['9',0],denoise=.82)
    else:
        ref='S01A_'+asset+'_'+token+'.png'
        shutil.copyfile(src,COMFY/'input'/ref)
        input_set(run,'122','image',ref)
        input_set(run,'322','filename_prefix',prefix)
    record=RAW/(asset+'-'+kind+'-job.json')
    outputs=submit(run,prefix,1800,record)
    shutil.copyfile(next(f for f in outputs if f.suffix==dest.suffix),dest)
    job=read(record)
    messages=dict(job['history']['status']['messages'])
    info={'id':asset,'phase':kind,'workflow':filename,'prompt_id':job['prompt_id'],'elapsed_sec':job['elapsed_sec'],
          'server_sec':(messages['execution_success']['timestamp']-messages['execution_start']['timestamp'])/1000,
          'sha256':hashlib.sha256(dest.read_bytes()).hexdigest(),'bytes':dest.stat().st_size}
    if kind=='image':
        info.update(prompt=run['2']['inputs']['text'],seed=run['5']['inputs']['seed'],model=run['1']['inputs']['ckpt_name'])
        # Preserve the source digest and publish just the pixels, without Comfy job metadata.
        info['source_sha256']=info['sha256']
        with Image.open(dest) as image:
            clean=image.convert('RGB')
        clean.save(dest)
        info.update(sha256=hashlib.sha256(dest.read_bytes()).hexdigest(),bytes=dest.stat().st_size)
    else:
        info['sampler_seeds']={node:settings['inputs']['seed'] for node,settings in run.items()
                               if 'seed' in settings.get('inputs',{})}
    write(ART/(asset+'-'+kind+'.json'),info)
    print(dest.name,info['server_sec'],flush=True)
if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('kind',choices=['image','mesh'])
    parser.add_argument('assets',nargs='+',choices=PROMPTS)
    args=parser.parse_args()
    with exclusive():
        for asset in args.assets:make(args.kind,asset)

"""One local two-reference interpretation using the checked Asset Factory graph."""
import shutil
import uuid
from asset_factory import COMFY, ROOT, exclusive, graph, read, request, submit, validate, write

def main():
    report = ROOT / 'reports/SPRINT-01'
    out = report / 'art'
    out.mkdir(parents=True, exist_ok=True)
    if (out/'ART-002.png').exists():
        raise SystemExit('ART-002 already exists')
    run = graph('flux_concept_api.json')
    token = uuid.uuid4().hex
    for node, letter in [('8','C'), ('9','A')]:
        name = f'DS_ART002_{token}_{letter}.png'
        shutil.copyfile(ROOT/f'reports/SPRINT-00/ART-001/{letter}.png', COMFY/'input'/name)
        run[node] = {'class_type':'LoadImage','inputs':{'image':name}}
    run['10'] = {'class_type':'ImageBlend','inputs':{'image1':['8',0],'image2':['9',0],'blend_mode':'normal','blend_factor':0.30}}
    run['11'] = {'class_type':'VAEEncode','inputs':{'pixels':['10',0],'vae':['1',2]}}
    del run['4']
    prompt = ('Isometric high-angle hand-painted fantasy strategy game room, keep the regular pale slate square grid and open floor of reference C. '
              'Bring in the amber sandstone, brass chest bindings, turquoise arcane flames and richly colored edge strokes of reference A. '
              'One crowned boss on a stepped octagonal dais at the rear, glowing carved turquoise trap inset on right, treasure along walls, '
              'split gateposts at the near entrance, dwarfed adventurers, cutaway walls on near sides. Warm torch pools and cool blue shadows. No text.')
    run['2']['inputs']['text'] = prompt
    run['5']['inputs'].update(seed=42852,latent_image=['11',0],denoise=0.73)
    prefix = f'DS_factory/ART-002/{token}'
    run['7']['inputs']['filename_prefix']=prefix
    validate(run,request('/object_info'))
    job = ROOT/'.local/art002-job.json'
    files = submit(run,prefix,600,job)
    shutil.copyfile(next(f for f in files if f.suffix=='.png'),out/'ART-002.png')
    result=read(job)
    write(out/'ART-002.json',{'references':['ART-001-C','ART-001-A'],'prompt':prompt,'seed':42852,'graph':run,'prompt_id':result['prompt_id'],'elapsed_sec':result['elapsed_sec'],'model':run['1']['inputs']['ckpt_name'],'history':result['history']['status']['messages']})
if __name__=='__main__':
    with exclusive():
        main()

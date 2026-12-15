#!/usr/bin/env python3
"""Local-only asset factory. Uses the two workflows already tested by the owner."""
import argparse
import copy
import datetime as dt
import html
import json
from pathlib import Path
import re
import secrets
import shutil
import sys
import time
import urllib.request
import urllib.error
import uuid
from contextlib import contextmanager

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / 'tools' / 'local_ai' / 'workflows'
REVIEW = ROOT / 'reports' / 'generated' / 'asset_reviews'
COMFY = Path(r'C:\AI\ComfyUI_windows_portable\ComfyUI')
API = 'http://127.0.0.1:8188'

def read(p):
    return json.loads(p.read_text(encoding='utf-8-sig'))

def write(p, data):
    p.parent.mkdir(parents=True, exist_ok=True)
    tmp = p.with_suffix(p.suffix + '.tmp')
    tmp.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    tmp.replace(p)

def now():
    return dt.datetime.now(dt.timezone.utc).isoformat()

def request(path, data=None):
    req = urllib.request.Request(API + path, data=None if data is None else json.dumps(data).encode(), headers={'Content-Type':'application/json'})
    try:
        with urllib.request.urlopen(req, timeout=30) as resp:
            return json.load(resp)
    except urllib.error.HTTPError as e:
        raise RuntimeError(f'ComfyUI HTTP {e.code}: {e.read().decode(errors="replace")}') from e

def graph(name):
    obj = read(WORK / name)
    return obj.get('prompt', obj)

def input_set(g, node, key, value, expected=None):
    n = g[node]
    if expected and n['class_type'] != expected:
        raise ValueError(f'Node {node}: expected {expected}, got {n["class_type"]}')
    if key not in n['inputs']:
        raise ValueError(f'Node {node}: missing input {key}')
    n['inputs'][key] = value

def validate(g, available):
    missing = sorted({n['class_type'] for n in g.values()} - set(available))
    if missing:
        raise RuntimeError('Missing ComfyUI nodes: ' + ', '.join(missing))

def folder(asset):
    if not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9_-]{0,63}', asset):
        raise ValueError('Asset ID: use 1–64 ASCII letters, numbers, hyphens or underscores.')
    return REVIEW / asset

@contextmanager
def exclusive():
    path = ROOT / 'tools' / 'local_ai' / '.asset_factory.lock'
    try:
        with path.open('x') as f:
            f.write(str(now()))
    except FileExistsError:
        raise RuntimeError(f'Asset Factory is locked: {path}. Remove only after confirming no generation is running.')
    try:
        yield
    finally:
        path.unlink(missing_ok=True)

def submit(g, prefix, timeout, record):
    q = request('/queue')
    if q.get('queue_running') or q.get('queue_pending'):
        raise RuntimeError('ComfyUI already has work queued. Do not mix asset batches.')
    job = request('/prompt', {'prompt':g})
    if job.get('node_errors') or not job.get('prompt_id'):
        raise RuntimeError(f'Prompt rejected: {job}')
    pid = job['prompt_id']
    write(record, {'prompt_id':pid, 'prefix':prefix, 'submitted':now(), 'graph':g})
    print(f'Queued: {pid}', flush=True)
    start = time.monotonic()
    while time.monotonic()-start < timeout:
        hist = request('/history/'+pid).get(pid)
        if hist:
            status = hist.get('status', {})
            write(record, {'prompt_id':pid, 'prefix':prefix, 'graph':g, 'history':hist, 'finished':now(), 'elapsed_sec':round(time.monotonic()-start,2)})
            if status.get('status_str') != 'success' or not status.get('completed'):
                raise RuntimeError(f'Generation failed: {status}')
            out = COMFY / 'output'
            p = out / prefix
            # Unique prefix avoids accidentally attributing an older export to this run.
            return sorted(x for x in p.parent.rglob(p.name+'*') if x.is_file())
        time.sleep(2)
    raise TimeoutError(f'Job {pid} exceeded local polling timeout; it may still be running. Inspect /history and /queue before retrying.')

def gallery(d, manifest):
    esc=html.escape
    cards=''.join(f'<article><img src="{esc(v["file"],quote=True)}" alt="Variant {esc(v["variant"])}"><h2>{esc(v["variant"])}</h2><p>Seed {v["seed"]}</p></article>' for v in manifest['variants'])
    page='''<!doctype html><html lang="pl"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Asset review</title><style>body{background:#101820;color:#e5e9ef;font:16px system-ui;margin:32px}main{max-width:1450px;margin:auto}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:16px}article{background:#1b2835;padding:12px;border:1px solid #354658;border-radius:10px}img{width:100%;aspect-ratio:1;object-fit:contain;background:#121b23;border-radius:6px}h1{font-size:30px}h2{font-size:20px}p{line-height:1.55}code{overflow-wrap:anywhere;color:#f0bb78}</style><main>'''
    page+=f'<h1>Dungeon Sovereign / {esc(manifest["asset"])}</h1><p>Koncepcje do zatwierdzenia. Żaden wariant nie jest automatycznie zaakceptowany.</p><p>{esc(manifest["prompt"])}</p><section>{cards}</section><p>Aby zatwierdzić np. A: <code>python tools/local_ai/asset_factory.py select {esc(manifest["asset"])} A</code>. Możesz również odrzucić wszystkie i utworzyć nowy identyfikator.</p></main></html>'
    (d/'review.html').write_text(page, encoding='utf-8')

def concept(args):
    d=folder(args.asset)
    if d.exists(): raise ValueError('Asset ID already exists. Use a new ID for a new revision.')
    g=graph('flux_concept_api.json')
    validate(g,request('/object_info'))
    d.mkdir(parents=True)
    manifest={'asset':args.asset,'prompt':args.prompt,'created':now(),'model':'flux1-schnell-fp8.safetensors','status':'generating','variants':[]}
    write(d/'manifest.json',manifest)
    for i in range(args.variants):
        variant=chr(65+i); seed=secrets.randbelow(2**32) if args.seed is None else args.seed+i
        run=copy.deepcopy(g); prefix=f'DS_factory/{args.asset}/{uuid.uuid4().hex}_{variant}'
        input_set(run,'2','text',args.prompt,'CLIPTextEncode')
        for k in ('width','height'): input_set(run,'4',k,args.size,'EmptySD3LatentImage')
        input_set(run,'5','seed',seed,'KSampler')
        input_set(run,'7','filename_prefix',prefix,'SaveImage')
        files=submit(run,prefix,args.timeout,d/f'job_{variant}.json')
        images=[x for x in files if x.suffix.lower()=='.png']
        if not images: raise RuntimeError('No PNG found after successful generation.')
        dest=d/f'{variant}.png'; shutil.copy2(images[0],dest)
        manifest['variants'].append({'variant':variant,'seed':seed,'file':dest.name})
        write(d/'manifest.json',manifest); gallery(d,manifest)
    manifest['status']='awaiting_owner_review'; write(d/'manifest.json',manifest); gallery(d,manifest)
    print(d/'review.html')

def select(args):
    d=folder(args.asset); m=read(d/'manifest.json')
    if m['status']!='awaiting_owner_review': raise ValueError('Concept batch is not ready for approval.')
    v=next((v for v in m['variants'] if v['variant']==args.variant),None)
    if not v: raise ValueError('Unknown variant.')
    if (d/'selection.json').exists(): raise ValueError('Selection already recorded. Use a new revision for another decision.')
    write(d/'selection.json',{'asset':args.asset,'variant':v['variant'],'file':v['file'],'approved_at':now(),'notes':args.notes})
    print('Selection recorded:',d/'selection.json')

def mesh(args):
    d=folder(args.asset); s=read(d/'selection.json'); m=read(d/'manifest.json')
    v=next(v for v in m['variants'] if v['variant']==s['variant'] and v['file']==s['file'])
    g=graph('pixal3d_chest_api.json'); validate(g,request('/object_info'))
    runid=uuid.uuid4().hex
    image=f'DS_factory_{args.asset}_{runid}.png'
    shutil.copy2(d/v['file'],COMFY/'input'/image)
    prefix=f'DS_factory/{args.asset}/{runid}_mesh'
    input_set(g,'122','image',image,'LoadImage')
    input_set(g,'322','filename_prefix',prefix)
    files=submit(g,prefix,args.timeout,d/f'job_mesh_{runid}.json')
    models=[x for x in files if x.suffix.lower()=='.glb']
    if not models: raise RuntimeError('No GLB found at the expected output prefix. Inspect the saved job history and ComfyUI output.')
    dest=ROOT/'models3d'/'inbox'/args.asset/runid; dest.mkdir(parents=True)
    for f in models:
        with f.open('rb') as stream:
            if stream.read(4)!=b'glTF': raise ValueError(f'Invalid GLB header: {f}')
        shutil.copy2(f,dest/f.name)
    write(dest/'asset.json',{'asset':args.asset,'variant':v['variant'],'source':str((d/v['file']).relative_to(ROOT)),'model_workflow':'pixal3d_chest_api.json','state':'raw_requires_blender_and_godot_validation','created':now(),'files':[f.name for f in models],'api_cost':'local_no_paid_api'})
    print(dest)

def doctor():
    print('Project:',ROOT)
    print('ComfyUI:',COMFY)
    assert (ROOT/'Unity'/'DUNGEON SOVEREIGN'/'Assets').is_dir() or (ROOT/'project.godot').is_file(), 'project root not found (Unity project or archived Godot prototype)'
    assert (COMFY/'input').is_dir() and (COMFY/'output').is_dir(), 'ComfyUI folders not found'
    stats=request('/system_stats'); print('Devices:',json.dumps(stats.get('devices'),ensure_ascii=False))
    nodes=request('/object_info')
    for name in ('flux_concept_api.json','pixal3d_chest_api.json'):
        validate(graph(name),nodes); print('PASS: workflow nodes present:',name)
    print('PASS: local preflight only. No generation submitted.')

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    sub=parser.add_subparsers(dest='cmd',required=True)
    sub.add_parser('doctor')
    p=sub.add_parser('concept');p.add_argument('asset');p.add_argument('--prompt',required=True);p.add_argument('--variants',type=int,choices=range(1,5),default=3);p.add_argument('--size',type=int,choices=[768,1024],default=1024);p.add_argument('--seed',type=int);p.add_argument('--timeout',type=int,default=600)
    p=sub.add_parser('select');p.add_argument('asset');p.add_argument('variant',choices=list('ABCD'));p.add_argument('--notes',default='')
    p=sub.add_parser('mesh');p.add_argument('asset');p.add_argument('--timeout',type=int,default=1800)
    args=parser.parse_args()
    if args.cmd=='doctor': doctor()
    else:
        with exclusive(): {'concept':concept,'select':select,'mesh':mesh}[args.cmd](args)

if __name__=='__main__':
    try: main()
    except Exception as e:
        print('ERROR:',e,file=sys.stderr);sys.exit(1)

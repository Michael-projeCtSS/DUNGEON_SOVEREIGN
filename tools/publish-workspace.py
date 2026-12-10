"""Publish canonical sprint reports into a local Mr. Mak card; no network.
LATEST ONLY: a Production Intelligence card is replaced as a whole (folder copy + steps) at every publication."""
import argparse, json, shutil, re, subprocess, sys
from pathlib import Path
from datetime import date
root=Path(__file__).resolve().parents[1]
ap=argparse.ArgumentParser(); ap.add_argument('--workspace-root',type=Path,default=root)
ap.add_argument('--finalize', metavar='SPRINT', help='Przy zamknięciu sprintu wyeksportuj i sprawdź paczkę Game Directora')
args=ap.parse_args()
ws=args.workspace_root.resolve()/'workspace'; ws.mkdir(parents=True,exist_ok=True)
registry=ws/'workspace.json'; data=json.loads(registry.read_text(encoding='utf-8-sig')) if registry.exists() else {'entities':[]}
folder='2026-12-05_dungeon-sovereign'; dest=ws/folder; dest.mkdir(exist_ok=True)
steps=[]
sprint_cards=[]
pi_cards=[]
for path in sorted((root/'reports').iterdir()):
    if not path.is_dir() or not re.fullmatch(r'(?:SPRINT-[0-9]+[A-Za-z]?(?:-[A-Za-z0-9-]+)?|ART-[0-9]+|U[0-9]+[A-Za-z]?(?:-[A-Za-z0-9-]+)?)',path.name): continue
    package=path/'package'
    if (package/'REPORT.html').is_file():
        # Production Intelligence (U09+): the package from tools/report_intel.py is the only source; the card copy is replaced as a whole
        if any(f.is_symlink() for f in package.rglob('*')): raise SystemExit('Refuse symlink in report '+str(package))
        target=(dest/path.name).resolve()
        if target.parent!=dest.resolve(): raise SystemExit('Unexpected card folder '+str(target))
        if target.exists(): shutil.rmtree(target)
        shutil.copytree(package,target)
        steps.append({'name':path.name,'path':path.name+'/REPORT.html'})
        manifest=json.loads((package/'PACKAGE_MANIFEST.json').read_text(encoding='utf-8'))
        summary=path/'intel'/'summary.json'
        title=json.loads(summary.read_text(encoding='utf-8-sig')).get('title',path.name) if summary.is_file() else path.name
        pi_cards.append((path.name,title,manifest.get('stage','FINAL'),manifest.get('sections',[])))
        continue
    if not (path/'index.html').is_file(): continue
    if any(f.is_symlink() for f in path.rglob('*')): raise SystemExit('Refuse symlink in report '+str(path))
    shutil.copytree(path,dest/path.name,dirs_exist_ok=True)
    steps.append({'name':path.name,'path':path.name+'/index.html'})
    report_file=path/'report.json'
    if report_file.is_file():
        report=json.loads(report_file.read_text(encoding='utf-8-sig'))
        if report.get('workspace_card'):
            sprint_cards.append((path.name,report['title']))
for name in ['GDD','DECISIONS','BACKLOG','PRODUCTION']:
    shutil.copy2(root/'docs'/f'{name}.md',dest/f'{name}.md'); steps.append({'name':name,'path':name+'.md'})
entity={'id':'dungeon-sovereign','title':'Dungeon Sovereign','description':'Reverse MMORPG · development hub, reviews and decisions','type':'group','category':'project','created':'2026-12-05','updated':date.today().isoformat(),'folder':folder,'steps':steps,'status':'active','pinned':True,'sample':False,'defaultStep':0}
old=next((x for x in data['entities'] if x.get('id')==entity['id']),None)
if old:
    if old.get('folder')!=folder: raise SystemExit('Existing card uses another folder; review manually')
    # preserve user-authored extra tabs and metadata; replace generated tabs by path
    generated={x['path'] for x in steps}; entity['steps']+= [x for x in old.get('steps',[]) if x.get('path') not in generated]; entity['created']=old.get('created',entity['created']); old.update(entity)
else: data['entities'].append(entity)
for sprint,title in sprint_cards:
    key='dungeon-sovereign-'+sprint.lower()
    card=next((x for x in data['entities'] if x.get('id')==key),None)
    if card and card.get('folder')!=folder+'/'+sprint:
        raise SystemExit('Existing sprint card uses another folder')
    if card is None:
        card={'id':key,'created':date.today().isoformat(),'steps':[]}
        data['entities'].append(card)
    card.update(title=title,description='Raport, galeria i decyzje właściciela',type='group',
                category='project',folder=folder+'/'+sprint,updated=date.today().isoformat(),
                status='active',sample=False,defaultStep=0)
    if not any(step.get('path')=='index.html' for step in card['steps']):
        card['steps'].insert(0,{'name':sprint,'path':'index.html'})
for sprint,title,stage,sections in pi_cards:
    key='dungeon-sovereign-'+sprint.lower()
    card=next((x for x in data['entities'] if x.get('id')==key),None)
    if card and card.get('folder')!=folder+'/'+sprint:
        raise SystemExit('Existing sprint card uses another folder')
    if card is None:
        card={'id':key,'created':date.today().isoformat(),'steps':[]}
        data['entities'].append(card)
    generated=[{'name':f'{sprint} · raport','path':'REPORT.html'}]+[{'name':f"{s['n']}. {s['title']}",'path':s['entry']} for s in sections]
    paths={x['path'] for x in generated}
    lat=root/'reports'/sprint/'intel'/'latest.json'
    cp=json.loads(lat.read_text(encoding='utf-8-sig')).get('checkpoint') if lat.is_file() else None
    # LATEST ONLY (GD U09 CP023): one current report per sprint; the card's steps are replaced as a whole, nothing from earlier runs is kept
    card.update(title=(f'{title} · {cp} · LATEST' if cp else title)+(f' [{stage}]' if stage.upper()!='FINAL' else ''),
                description=f'Production Intelligence · LATEST ONLY · {cp or stage}: najpierw „Co nowego”, potem stan aktualny; historia w repozytorium raportów',
                type='group',category='project',folder=folder+'/'+sprint,updated=date.today().isoformat(),status='active',sample=False,defaultStep=0,
                steps=generated)
tmp=registry.with_suffix('.tmp'); tmp.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8'); tmp.replace(registry)
print('Workspace card published:',registry)
if args.finalize:
    subprocess.run([sys.executable,str(root/'tools/export-review.py'),args.finalize],check=True)

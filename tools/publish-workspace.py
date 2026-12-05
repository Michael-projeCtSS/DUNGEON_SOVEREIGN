"""Publish canonical sprint reports into a local Mr. Mak card; no network."""
import argparse, json, shutil, re
from pathlib import Path
from datetime import date
root=Path(__file__).resolve().parents[1]
ap=argparse.ArgumentParser(); ap.add_argument('--workspace-root',type=Path,default=root); args=ap.parse_args()
ws=args.workspace_root.resolve()/'workspace'; ws.mkdir(parents=True,exist_ok=True)
registry=ws/'workspace.json'; data=json.loads(registry.read_text(encoding='utf-8-sig')) if registry.exists() else {'entities':[]}
folder='2026-12-05_dungeon-sovereign'; dest=ws/folder; dest.mkdir(exist_ok=True)
steps=[]
for path in sorted((root/'reports').glob('SPRINT-*')):
    if not path.is_dir() or not re.fullmatch(r'SPRINT-[0-9]+(?:-[A-Za-z0-9-]+)?',path.name) or not (path/'index.html').is_file(): continue
    if any(f.is_symlink() for f in path.rglob('*')): raise SystemExit('Refuse symlink in report '+str(path))
    shutil.copytree(path,dest/path.name,dirs_exist_ok=True)
    steps.append({'name':path.name,'path':path.name+'/index.html'})
for name in ['GDD','DECISIONS','BACKLOG','PRODUCTION']:
    shutil.copy2(root/'docs'/f'{name}.md',dest/f'{name}.md'); steps.append({'name':name,'path':name+'.md'})
entity={'id':'dungeon-sovereign','title':'Dungeon Sovereign','description':'Reverse MMORPG · development hub, reviews and decisions','type':'group','category':'project','created':'2026-12-05','updated':date.today().isoformat(),'folder':folder,'steps':steps,'status':'active','pinned':True,'sample':False,'defaultStep':0}
old=next((x for x in data['entities'] if x.get('id')==entity['id']),None)
if old:
    if old.get('folder')!=folder: raise SystemExit('Existing card uses another folder; review manually')
    # preserve user-authored extra tabs and metadata; replace generated tabs by path
    generated={x['path'] for x in steps}; entity['steps']+= [x for x in old.get('steps',[]) if x.get('path') not in generated]; entity['created']=old.get('created',entity['created']); old.update(entity)
else: data['entities'].append(entity)
tmp=registry.with_suffix('.tmp'); tmp.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8'); tmp.replace(registry)
print('Workspace card published:',registry)

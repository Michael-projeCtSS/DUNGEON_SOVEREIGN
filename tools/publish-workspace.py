"""Publish canonical sprint reports into a local Mr. Mak card; no network.
Owner decision 11.12.2026 (MR. MAK REDESIGN): one checkpoint = one tab. A Production Intelligence sprint card holds the newest
checkpoint pages (reports/<S>/mrmak/<CP>/, tools/report_mrmak.py) as tabs, then the sprint archive (older checkpoints) and the full
technical report (package -> tech/). The project card opens on the Global Project Overview (reports/overview, LATEST ONLY).
Manually added tabs are kept."""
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
        shutil.copytree(package,target/'tech')
        mm=path/'mrmak'
        cps=sorted([d.name for d in mm.iterdir() if d.is_dir() and (d/'index.html').is_file()],reverse=True) if mm.is_dir() else []
        for c in cps: shutil.copytree(mm/c,target/c)
        if (mm/'archive.html').is_file(): shutil.copy2(mm/'archive.html',target/'archive.html')
        steps.append({'name':path.name,'path':path.name+(f'/{cps[0]}/index.html' if cps else '/tech/REPORT.html')})
        manifest=json.loads((package/'PACKAGE_MANIFEST.json').read_text(encoding='utf-8'))
        summary=path/'intel'/'summary.json'
        title=json.loads(summary.read_text(encoding='utf-8-sig')).get('title',path.name) if summary.is_file() else path.name
        pi_cards.append((path.name,title,manifest.get('stage','FINAL'),cps,(mm/'archive.html').is_file()))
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
overview=root/'reports'/'overview'
if (overview/'index.html').is_file():
    if (dest/'OVERVIEW').exists(): shutil.rmtree(dest/'OVERVIEW')
    shutil.copytree(overview,dest/'OVERVIEW')
    steps.insert(0,{'name':'Przegląd projektu','path':'OVERVIEW/index.html'})
for name in ['GDD','DECISIONS','BACKLOG','PRODUCTION']:   # PRODUCTION.md stays in the folder; the PRODUCTION tab shows it with the graph
    shutil.copy2(root/'docs'/f'{name}.md',dest/f'{name}.md'); steps.append({'name':name,'path':name+'.md'})
# GD MR MAK WORKSPACE UPDATE (15.12.2026): fixed tab bar Przegląd · CLAUDE · CODEX · GROK · PRODUCTION · GDD · DECISIONS · BACKLOG ·
# ARCHIWUM. Report folders are still copied (nothing deleted); tools/mrmak_agents.py renders the agent, PRODUCTION and ARCHIWUM
# tabs and writes workspace.json under the shared publish lock with compare-and-swap (same rule as Mr. Mak itself).
sys.path.insert(0,str(root/'tools')); import mrmak_agents
mrmak_agents.WS=ws; mrmak_agents.REGISTRY=registry
def mutate(data):
    entity={'id':'dungeon-sovereign','title':'Dungeon Sovereign','description':'Reverse MMORPG · development hub, reviews and decisions','type':'group','category':'project','created':'2026-12-05','updated':date.today().isoformat(),'folder':folder,'steps':list(steps),'status':'active','pinned':True,'sample':False,'defaultStep':0}
    old=next((x for x in data['entities'] if x.get('id')==entity['id']),None)
    if old:
        if old.get('folder')!=folder: raise SystemExit('Existing card uses another folder; review manually')
        # preserve user-authored extra tabs and metadata; replace generated tabs by path
        generated={x['path'] for x in steps}; entity['steps']+= [x for x in old.get('steps',[]) if x.get('path') not in generated and not re.match(r'^[^/]+/(REPORT\.html|CP\d+/index\.html)$|^OVERVIEW/',x.get('path',''))]; entity['created']=old.get('created',entity['created']); old.update(entity)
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
    KEEP_TABS=3   # newest checkpoint tabs; older checkpoints are grouped in the sprint archive
    GEN=re.compile(r'^(REPORT\.html|sections/|tech/|archive\.html|CP\d+/index\.html)')
    for sprint,title,stage,cps,has_archive in pi_cards:
        key='dungeon-sovereign-'+sprint.lower()
        card=next((x for x in data['entities'] if x.get('id')==key),None)
        if card and card.get('folder')!=folder+'/'+sprint:
            raise SystemExit('Existing sprint card uses another folder')
        if card is None:
            card={'id':key,'created':date.today().isoformat(),'steps':[]}
            data['entities'].append(card)
        generated=[{'name':f'{sprint}-{c}','path':f'{c}/index.html'} for c in cps[:KEEP_TABS]]
        if has_archive and len(cps)>0: generated.append({'name':f'{sprint} · archiwum checkpointów','path':'archive.html'})
        generated.append({'name':f'{sprint} · raport techniczny','path':'tech/REPORT.html'})
        manual=[x for x in card.get('steps',[]) if not GEN.match(x.get('path',''))]   # tabs added by hand stay
        cp=cps[0] if cps else None
        card.update(title=(f'{title} · {cp}' if cp else title)+(f' [{stage}]' if stage.upper()!='FINAL' else ''),
                    description=f'Jeden checkpoint = jedna zakładka · najnowszy {cp or stage}; starsze w archiwum sprintu, pełne dane w raporcie technicznym',
                    type='group',category='project',folder=folder+'/'+sprint,updated=date.today().isoformat(),status='active',sample=False,defaultStep=0,
                    steps=generated+manual)
    mrmak_agents.set_main_tabs(data)   # fixed tab bar; history -> ARCHIWUM and agent tabs
with mrmak_agents.publish_lock('publish-workspace'):
    mrmak_agents.update_registry(mutate)
mrmak_agents.publish(card_dir=dest,full=True)
print('Workspace card published:',registry)
if args.finalize:
    subprocess.run([sys.executable,str(root/'tools/export-review.py'),args.finalize],check=True)

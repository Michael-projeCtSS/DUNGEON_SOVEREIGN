"""DUNGEON SOVEREIGN · Production Intelligence report (standard U09+, docs/REPORTING_STANDARD.md).

One generator for Claude Code and Codex. Builds the Game Director package for a sprint from real project data:
  automatic : art/manifest.json, git, reports/costs/token_costs.json, reports/*/data/gpu_jobs.jsonl, reports/<S>/data/test-unity.json
              (+ tests_raw_*.json), reports/<S>/data/unity_inventory.json, reports/<S>/data/mesh_queue_*.jsonl, perf_*.json
  hand-made : reports/<S>/intel/*.json  (single source of truth for what cannot be measured: summary, requirements, status, risks...)
Output (gitignored, regenerated): reports/<S>/package/  00..13 *.md, HANDOFF.md, REPORT.html, data/, media/, tests/, documentation/,
PACKAGE_MANIFEST.json; plus the committed history snapshot reports/history/<S>.json used for sprint-to-sprint comparisons.
Missing data is written as NOT AVAILABLE; a measurement not performed as NOT RUN; estimates carry ESTIMATE + method.

python tools/report_intel.py U09            # build the package
python tools/report_intel.py U09 --no-media # data + documents only (fast)
python tools/report_intel.py U09 --all      # package + Mr. Mak tab (publish-workspace) + DUNGEON_SOVEREIGN_U09_REVIEW.zip (export-review)
python tools/report_intel.py U09 --all --github CP020   # + private GitHub reports repo and Release U09-CP020 (tools/publish_review.py)
The same data feed the Mr. Mak tab, the standalone REPORT.html, the MD/JSON/CSV files, the ZIP and reports/history (cumulative stats):
there is no second report. Any moment of a sprint can be exported; intel/summary.json "report_stage" (e.g. INTERIM / IN PROGRESS)
or --stage marks an interim package.

LATEST ONLY (GD, U09 CP023): the package shows the CURRENT state only. intel/latest.json names the checkpoint and says what is new
(first tab "Co nowego"); media carry "cp" and an optional "status"; intel/media_policy.json lists legacy / superseded evidence.
Superseded versions (folder X when X_v2 exists, archived models), BEFORE/AFTER boards and failed attempts of earlier checkpoints are
left out of the package and listed in data/media_legacy.json; history stays in the reports repository (checkpoints/, Releases).
reports/<S>/data/checkpoints.json records the sprint cost at each checkpoint, so the cost of the last checkpoint is measured.
"""
import argparse
import csv
import datetime as dt
import html
import io
import json
import re
import shutil
import subprocess
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
NA, NR = 'NOT AVAILABLE', 'NOT RUN'
STATUSES = ['COMPLETE', 'PARTIAL', 'IN PROGRESS', 'NOT STARTED', 'BLOCKED', 'FAILED', 'TECHNICAL PLACEHOLDER', 'ART REVIEW REQUIRED',
            'ACCEPT_TECH', 'ACCEPT_ART']
MATURITY = {0: 'NOT STARTED', 1: 'DESIGN ONLY', 2: 'PROTOTYPE', 3: 'FUNCTIONAL FOUNDATION', 4: 'INTEGRATED SYSTEM', 5: 'PRODUCTION READY',
            6: 'FINAL POLISH / OWNER ACCEPTED'}
MEDIA_CATS = ['concepts', 'references', 'comparisons', 'characters', 'armor', 'creatures', 'legendary', 'environments', 'monuments', 'unity',
              'animations', 'videos', 'audio', 'failed_attempts']
CAT_ALIAS = {'video': 'videos', 'compare': 'comparisons', 'failed': 'failed_attempts', 'models': 'characters'}  # older intel/media.json spellings
TABS = [('new', 'Co nowego'), ('exec', 'Aktualny stan projektu'), ('sprint', 'Sprint Progress'), ('global', 'Global Project Status'), ('roadmap', 'Roadmap'),
        ('gallery', 'Art Gallery'), ('env', 'Environment Review'), ('atlas', 'Character Atlas'), ('equip', 'Equipment'),
        ('anim', 'Animation'), ('audio', 'Voice & Audio'), ('gameplay', 'Gameplay'), ('perf', 'Performance'),
        ('prod', 'Production Analytics'), ('cost', 'Cost Tracking'), ('tech', 'Technical Architecture'), ('qa', 'QA'),
        ('risk', 'Risk Register'), ('lore', 'Lore & World'), ('dec', 'Decisions'), ('gd', 'Game Director Review'), ('next', 'Next Sprint')]
# evidence folder -> gallery category (reports/<S>/unity/<folder>, reports/<S>/review/<folder>)
FOLDER_CAT = {'ds_weapon': 'comparisons', 'ds_boss_anim': 'animations', 'ds_rig': 'animations', 'ds_v2': 'animations', 'hm_play': 'animations',
              'throne_demo': 'videos', 'DS_rig': 'characters', 'DS_anim': 'animations', 'lineup': 'characters'}
PRIVATE = re.compile(r'(?i)[a-z]:[\\/]+users[\\/]+(?!public[\\/])[^\\/"\s]+|/c/users/(?!public/)[^/"\s]+')


PAGE_CSS = r'''
:root{--bg:#0e1016;--pn:#161a24;--ln:#262c3a;--tx:#dfe3ee;--mu:#8d96ab;--ac:#8fa6ff}
*{box-sizing:border-box}body{margin:0;font:14px/1.5 system-ui,Segoe UI,sans-serif;background:var(--bg);color:var(--tx);display:flex}
nav{width:240px;flex:none;min-height:100vh;background:var(--pn);border-right:1px solid var(--ln);position:sticky;top:0;align-self:flex-start;max-height:100vh;overflow:auto;padding:12px 0}
nav h1{font-size:15px;margin:4px 16px 12px}nav a{display:block;padding:5px 16px;color:var(--mu);text-decoration:none}nav a.on,nav a:hover{color:#fff;background:#222a3c}
main{flex:1;min-width:0;padding:18px 26px 80px;max-width:1600px}.tab{display:none}.tab.on{display:block}h2{margin-top:0}h3{margin-top:26px;color:#c9d2ff}
.stage{background:#3a2c0c;border:1px solid #8a6a1c;color:#ffd27a;padding:8px 14px;margin:0 0 14px;font-weight:600}
.tw{margin:8px 0 18px}.tb{display:flex;flex-wrap:wrap;align-items:center;gap:8px;margin-bottom:6px}
.tx{overflow-x:auto}table{border-collapse:collapse;width:100%;font-size:12.5px}
th,td{border:1px solid var(--ln);padding:5px 7px;vertical-align:top;text-align:left}th{background:#1d2230;cursor:pointer;white-space:nowrap}
td{min-width:70px;max-width:520px}td .c{max-height:7.6em;overflow:hidden;overflow-wrap:anywhere}tr.open td .c{max-height:none}
td.more .c{-webkit-mask-image:linear-gradient(#000 70%,transparent)}tbody tr{cursor:pointer}tbody tr:hover{background:#141927}
.hc{display:none}.pg{display:none}.flt{background:#10131b;border:1px solid var(--ln);color:var(--tx);padding:5px 8px;width:240px}.cnt{color:var(--mu);font-size:12px}
.colbtn,.morebtn,.chip,.btn{background:#1d2230;color:var(--tx);border:1px solid var(--ln);padding:4px 10px;cursor:pointer}
.cols{display:none;flex-wrap:wrap;gap:4px 12px;width:100%;font-size:12px;color:var(--mu)}.cols.on{display:flex}
.na{color:#d39a6a}.note{color:var(--mu)}.meta{color:var(--mu)}.kpis{display:flex;flex-wrap:wrap;gap:10px}.kpi{background:var(--pn);border:1px solid var(--ln);padding:10px 14px;min-width:150px}
.kpi b{display:block;font-size:20px;color:#fff}.kpi span{color:var(--mu);font-size:12px}.two{display:grid;grid-template-columns:1fr 1fr;gap:20px}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(290px,1fr));gap:12px;margin:8px 0 18px}.card{margin:0;background:var(--pn);border:1px solid var(--ln);display:flex;flex-direction:column}
.card img{width:100%;display:block;cursor:zoom-in;aspect-ratio:16/10;object-fit:contain;background:#0a0c11}.card video{width:100%;display:block;background:#000}
.card audio{width:100%;display:block}.aud{font-size:34px;text-align:center;color:var(--mu);padding:8px}
.card figcaption{padding:6px 8px;font-size:12px;flex:1}img.wide{width:100%;cursor:zoom-in;border:1px solid var(--ln)}.chips{margin:8px 0}.chip{margin:2px}
.chip.on{background:var(--ac);color:#000}.chart{width:100%;max-width:820px;background:var(--pn);border:1px solid var(--ln);margin:8px 0}.ct{fill:#fff;font-size:13px}.cx{fill:var(--mu);font-size:10px}.cv{fill:#fff;font-size:10px}
#lb{position:fixed;inset:0;background:rgba(0,0,0,.92);display:none;align-items:center;justify-content:center;z-index:9}#lb img{max-width:96vw;max-height:94vh}
.q{border:1px solid var(--ln);padding:10px 14px;margin:10px 0;background:var(--pn)}pre{white-space:pre-wrap;color:var(--mu);font-size:11px}
.rv{padding:4px 8px 8px;font-size:12px;border-top:1px solid var(--ln)}.rv summary{cursor:pointer;color:var(--ac)}.rv.set summary{color:#7ee08f}.rv.set summary::after{content:" ✓"}
.rv select,.catv{background:#10131b;color:var(--tx);border:1px solid var(--ln);margin:4px 4px 0 0}.rv textarea,#gnotes,#payload{width:100%;background:#10131b;color:var(--tx);border:1px solid var(--ln);margin-top:4px}
.catd{margin:8px 0}.catd label{display:inline-block;margin:4px 14px 4px 0}fieldset.gdq{border:1px solid var(--ln);margin:8px 0}fieldset.gdq label{margin-right:16px}
#dbtn{position:fixed;right:18px;bottom:16px;z-index:8;background:var(--ac);color:#000;border:0;padding:9px 14px;font-weight:600;cursor:pointer}
#dpan{position:fixed;right:0;top:0;bottom:0;width:min(480px,96vw);background:var(--pn);border-left:1px solid var(--ln);z-index:10;padding:14px;overflow:auto;display:none}#dpan.on{display:block}
.st-COMPLETE,.st-PASS,.st-ACCEPTTECH,.st-ACCEPTART{color:#7ee08f}.st-PARTIAL,.st-INPROGRESS,.st-ARTREVIEWREQUIRED{color:#ffd27a}.st-FAILED,.st-BLOCKED,.st-FAIL{color:#ff7a8a}
@media (max-width:900px){body{display:block}nav{position:static;width:auto;min-height:0;max-height:none}.two{grid-template-columns:1fr}}
'''
PAGE_JS = r'''
const tabs=[...document.querySelectorAll('.tab')],links=[...document.querySelectorAll('nav a')];
function show(id){if(!tabs.some(t=>t.id===id))id='new';tabs.forEach(t=>t.classList.toggle('on',t.id===id));links.forEach(a=>a.classList.toggle('on',a.dataset.tab===id));window.scrollTo(0,0);}
links.forEach(a=>a.onclick=e=>{e.preventDefault();show(a.dataset.tab);history.replaceState(null,'','#'+a.dataset.tab);});
window.addEventListener('hashchange',()=>show(location.hash.slice(1)));show((location.hash||'#new').slice(1));
// tables: column chooser, clamp + expand on click, paging over 50 rows, filter, sort
const PAGE=50;
document.querySelectorAll('table.sortable').forEach(t=>{
  const hide=new Set((t.dataset.hide||'').split(',').filter(x=>x!=='').map(Number)),ths=[...t.tHead.rows[0].cells],w=t.closest('.tw'),box=w.querySelector('.cols'),btn=w.querySelector('.colbtn');
  const apply=()=>{[...t.rows].forEach(r=>[...r.cells].forEach((c,i)=>c.classList.toggle('hc',hide.has(i))));btn.textContent='Kolumny ('+(ths.length-hide.size)+'/'+ths.length+')';mark();};
  ths.forEach((th,i)=>{const l=document.createElement('label'),c=document.createElement('input');c.type='checkbox';c.checked=!hide.has(i);c.onchange=()=>{c.checked?hide.delete(i):hide.add(i);apply();};l.append(c,' '+th.textContent);box.append(l);});
  btn.onclick=()=>box.classList.toggle('on');
  const rows=[...t.tBodies[0].rows];
  const page=()=>{rows.forEach((r,i)=>r.classList.toggle('pg',!w.dataset.all&&i>=PAGE));};
  if(rows.length>PAGE){const b=document.createElement('button');b.className='morebtn';b.textContent='Pokaż wszystkie ('+rows.length+')';b.onclick=()=>{w.dataset.all=1;page();b.remove();mark();};w.append(b);}
  page();
  t.tBodies[0].addEventListener('click',e=>{if(e.target.closest('a,select,textarea,input,button,audio,video'))return;const r=e.target.closest('tr');if(r)r.classList.toggle('open');});
  ths.forEach((th,k)=>th.onclick=()=>{const asc=th.dataset.o!=='a';th.dataset.o=asc?'a':'d';
    rows.sort((x,y)=>{const p=x.cells[k].textContent,q=y.cells[k].textContent,n=parseFloat(p.replace(/[^0-9.-]/g,'')),m=parseFloat(q.replace(/[^0-9.-]/g,''));
    return (isNaN(n)||isNaN(m)?p.localeCompare(q,'pl'):n-m)*(asc?1:-1);}).forEach(r=>t.tBodies[0].appendChild(r));page();});
  apply();
});
function mark(){document.querySelectorAll('.tab.on td').forEach(td=>{const c=td.firstElementChild;if(c)td.classList.toggle('more',c.scrollHeight>c.clientHeight+2);});}
links.forEach(a=>a.addEventListener('click',()=>setTimeout(mark,30)));setTimeout(mark,60);
document.querySelectorAll('.flt').forEach(i=>i.oninput=()=>{const q=i.value.toLowerCase(),t=document.getElementById(i.dataset.t),full=!t.closest('.tw').querySelector('.morebtn');
  [...t.tBodies[0].rows].forEach((r,n)=>{r.style.display=r.textContent.toLowerCase().includes(q)?'':'none';r.classList.toggle('pg',!q&&!full&&n>=PAGE);});});
const lb=document.getElementById('lb');document.querySelectorAll('.card img,img.wide').forEach(i=>i.onclick=()=>{lb.firstChild.src=i.src;lb.style.display='flex';});lb.onclick=()=>lb.style.display='none';
document.querySelectorAll('.chip').forEach(c=>c.onclick=()=>{document.querySelectorAll('.chip').forEach(x=>x.classList.toggle('on',x===c));
  document.querySelectorAll('#gal .card').forEach(f=>f.style.display=(c.dataset.cat==='wszystkie'||f.dataset.cat===c.dataset.cat)?'':'none');});
// owner's decisions and ratings: kept in localStorage, exported as JSON (copy to the conversation or download)
const S=document.body.dataset.sprint,KEY='ds-review-'+S,st={reviews:{},categories:{},decisions:{},notes:''};
try{const o=JSON.parse(localStorage.getItem(KEY)||'{}');for(const k in st)if(o[k]!==undefined)st[k]=o[k];}catch(e){}
const pl=document.getElementById('payload'),nd=document.getElementById('ndec'),stl=document.getElementById('dstat');
function payload(){return{report:document.title,sprint:S,stage:document.body.dataset.stage,created_at:new Date().toISOString(),
  decisions:Object.entries(st.decisions).filter(e=>e[1]).map(([group,choice])=>({group,choice})),
  categories:Object.entries(st.categories).filter(e=>e[1]).map(([category,verdict])=>({category,verdict})),
  reviews:Object.entries(st.reviews).filter(e=>e[1].verdict||e[1].score||e[1].notes).map(([id,v])=>Object.assign({id},v)),notes:st.notes};}
function save(){const p=payload();pl.value=JSON.stringify(p,null,2);nd.textContent=p.decisions.length+p.categories.length+p.reviews.length;stl.textContent='';
  try{localStorage.setItem(KEY,JSON.stringify(st));}catch(e){}}
function sync(id,src){const v=st.reviews[id]||{};document.querySelectorAll('.rv').forEach(d=>{if(d.dataset.id!==id)return;
  if(d!==src){d.querySelector('.vd').value=v.verdict||'';d.querySelector('.sc').value=v.score||'';d.querySelector('.nt').value=v.notes||'';}
  d.classList.toggle('set',!!(v.verdict||v.score||v.notes));});}
document.querySelectorAll('.rv').forEach(d=>{const id=d.dataset.id,upd=()=>{st.reviews[id]={title:d.dataset.title,cat:d.dataset.cat,verdict:d.querySelector('.vd').value,
  score:d.querySelector('.sc').value,notes:d.querySelector('.nt').value};sync(id,d);save();};
  d.querySelectorAll('select').forEach(x=>x.addEventListener('change',upd));d.querySelector('textarea').addEventListener('input',upd);});
Object.keys(st.reviews).forEach(id=>sync(id,null));
document.querySelectorAll('.catv').forEach(s=>{s.value=st.categories[s.dataset.cat]||'';s.onchange=()=>{st.categories[s.dataset.cat]=s.value;save();};});
document.querySelectorAll('fieldset.gdq input[type=radio]').forEach(r=>{if(st.decisions[r.name]===r.value)r.checked=true;r.onchange=()=>{st.decisions[r.name]=r.value;save();};});
document.querySelectorAll('fieldset.gdq .clear').forEach(b=>b.onclick=()=>{b.closest('fieldset').querySelectorAll('input').forEach(i=>{i.checked=false;delete st.decisions[i.name];});save();});
const gn=document.getElementById('gnotes');gn.value=st.notes||'';gn.oninput=()=>{st.notes=gn.value;save();};
document.getElementById('dbtn').onclick=()=>document.getElementById('dpan').classList.toggle('on');
document.getElementById('dclose').onclick=()=>document.getElementById('dpan').classList.remove('on');
document.getElementById('dcopy').onclick=async()=>{pl.focus();pl.select();try{await navigator.clipboard.writeText(pl.value);stl.textContent='Skopiowano. Wklej treść do rozmowy.';}
  catch(e){let ok=false;try{ok=document.execCommand('copy');}catch(_){}stl.textContent=ok?'Skopiowano. Wklej treść do rozmowy.':'Treść zaznaczona: Ctrl+C i wklej do rozmowy.';}};
document.getElementById('dsave').onclick=()=>{const u=URL.createObjectURL(new Blob([pl.value],{type:'application/json'})),a=document.createElement('a');
  a.href=u;a.download='director-decisions-'+S+'.json';document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(u),30000);
  stl.textContent='Zlecono pobranie. Jeśli plik jest niewidoczny, użyj „Kopiuj do rozmowy”.';};
document.getElementById('dclear').onclick=()=>{if(!confirm('Wyczyścić wszystkie oceny tego raportu?'))return;st.reviews={};st.categories={};st.decisions={};st.notes='';
  try{localStorage.removeItem(KEY);}catch(e){}location.reload();};
save();
'''


# ------------------------------------------------------------------ io helpers
def jload(p, default=None):
    p = Path(p)
    if not p.exists():
        return default
    try:
        return json.loads(p.read_text(encoding='utf-8-sig'))
    except Exception as e:  # a broken data file is reported, never silently ignored
        print('WARN unreadable', p, e)
        return default


def jsonl(p):
    out = []
    p = Path(p)
    if p.exists():
        for line in p.read_text(encoding='utf-8-sig').splitlines():
            line = line.strip()
            if line:
                try:
                    out.append(json.loads(line))
                except Exception:
                    pass
    return out


def git(*args):
    try:
        return subprocess.run(['git', *args], cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace').stdout
    except Exception:
        return ''


def scrub(text):
    """No local user paths in any generated file."""
    return PRIVATE.sub('<LOCAL>', text)


def wcsv(path, rows, cols=None):
    cols = cols or sorted({k for r in rows for k in r})
    buf = io.StringIO()
    w = csv.DictWriter(buf, fieldnames=cols, extrasaction='ignore')
    w.writeheader()
    for r in rows:
        w.writerow({k: (json.dumps(v, ensure_ascii=False) if isinstance(v, (list, dict)) else v) for k, v in r.items()})
    path.write_text(scrub(buf.getvalue()), encoding='utf-8')


def wjson(path, data):
    path.write_text(scrub(json.dumps(data, ensure_ascii=False, indent=1)), encoding='utf-8')


# ------------------------------------------------------------------ automatic collectors
def classify_asset(a):
    if a.get('category'):
        return a['category']
    i, o = a.get('id', '').upper(), (a.get('output', '') + ' ' + a.get('source', '')).replace('\\', '/')
    if '/Party/' in o or i.startswith('PARTY') or '/Bodies/' in o or i.startswith(('RACE', 'BODY', 'HERO')):
        return 'MODULAR_HERO'
    if '/Unique/' in o or i.startswith(('DS-', 'CHAR-DS', 'LEG', 'UNI')):
        return 'UNIQUE_FIXED'
    if '/Creatures/' in o or '/Mobs/' in o or i.startswith(('MOB', 'CRE', 'ELITE')):
        return 'CREATURE_VARIANTS'
    if '/Equipment/' in o or '/Weapons/' in o or i.startswith(('EQ', 'ARM', 'WPN')):
        return 'EQUIPMENT'
    if '/VFX/' in o or i.startswith('VFX'):
        return 'VFX'
    if '/Audio/' in o or i.startswith(('AUD', 'VOICE', 'MUS', 'SFX')):
        return 'AUDIO'
    if i.startswith(('ENV', 'SCN', 'TEX', 'GD-ENV', 'KIT')) or '/Environment/' in o:
        return 'ENVIRONMENT'
    if i.startswith(('ART-', 'CON')) or 'concept' in o.lower():
        return 'CONCEPT'
    return 'OTHER'


def stage_of(a, inv):
    st = str(a.get('status', '')).upper()
    o = a.get('output', '')
    if 'FAIL' in st or 'REJECT' in st:
        return 'rejected'
    if a.get('approved') is True or 'ACCEPT_ART' in st:
        return 'accepted_art'
    if inv and inv.get('scenes'):
        return 'used_in_scenes'
    if '.fbx' in o.lower() or '.prefab' in o.lower() or 'Unity/' in o:
        return 'imported_unity'
    if '.glb' in o.lower():
        return 'generated_source'
    if a.get('id', '').startswith('GD-ENV') or 'reference' in st.lower():
        return 'reference'
    return 'concept_or_other'


def collect_assets(sprint, inventory):
    man = jload(ROOT / 'art/manifest.json', {}) or {}
    def core(n):
        n = n.lower()
        for pre in ('pf_u08_', 'pf_u09_', 'pf_', 'sm_', 'sk_'):
            if n.startswith(pre):
                n = n[len(pre):]
                break
        return re.sub(r'_v\d+$', '', n)
    inv_by = {}
    for item in (inventory or {}).get('prefabs', []):
        inv_by.setdefault(core(item.get('name', '')), item)
    rows = []
    for a in man.get('assets', []):
        out = a.get('output', '')
        inv = None
        for n in re.findall(r'(?:PF|SM|SK|NK)_[A-Za-z0-9_]+', out):
            inv = inv_by.get(core(n)) or inv
            if inv:
                break
        r = dict(id=a.get('id'), name=a.get('name', a.get('id')), category=classify_asset(a), version=a.get('version'),
                 status=a.get('status', NA), approved=a.get('approved', False), source=a.get('source', NA), output=out,
                 license=a.get('license', NA), note=a.get('note', ''), stage=stage_of(a, inv))
        if inv:
            r.update({k: inv.get(k) for k in ('tris', 'verts', 'materials', 'bones', 'lods', 'colliders', 'tex_max', 'animator', 'scenes')})
        rows.append(r)
    return rows


def collect_gpu():
    jobs = []
    for f in sorted(ROOT.glob('reports/*/data/gpu_jobs.jsonl')):
        for j in jsonl(f):
            if 'kind' not in j:
                continue
            b = j.get('before', {}) or {}
            jobs.append(dict(job_id=j.get('tag'), sprint=j.get('sprint', f.parts[-3]), kind=j.get('kind'),
                             model=(j.get('meta') or {}).get('model', NA), start_utc=j.get('start_utc'), end_utc=j.get('end_utc', NA),
                             seconds=j.get('seconds', NA), outcome=j.get('outcome', NA), vram_peak_gb=j.get('vram_peak_gb', NA),
                             ram_free_before_gb=b.get('ram_free_gb', NA), commit_free_before_gb=b.get('commit_free_gb', NA),
                             temp_max_c=j.get('temp_max_c', NA), energy_wh=j.get('energy_wh', NA), power_mean_w=j.get('power_mean_w', NA),
                             error=j.get('error', '')))
    return jobs


def collect_queue(sprint):
    out = []
    for f in sorted((ROOT / 'reports' / sprint / 'data').glob('mesh_queue_*.jsonl')):
        out += [dict(r, ledger=f.name) for r in jsonl(f)]
    return out


def collect_code():
    files = [f for f in git('ls-files').splitlines() if f]
    area_rules = [('Unity Runtime C#', r'Assets/DungeonSovereign/Scripts/Runtime/.*\.cs$'), ('Unity Editor C#', r'Assets/DungeonSovereign/Scripts/Editor/.*\.cs$'),
                  ('Unity Tests C#', r'Assets/DungeonSovereign/Tests/.*\.cs$'), ('Unity builders (copied AgentScripts)', r'^tools/unity/.*\.cs$'),
                  ('Python tools', r'^tools/.*\.py$'), ('Blender Python', r'^tools/blender/.*\.py$'), ('Shell/PowerShell', r'\.(sh|ps1|cmd)$'),
                  ('Godot archive (GDScript)', r'\.gd$'), ('Docs (md)', r'\.md$')]
    stats = []
    for area, rx in area_rules:
        sel = [f for f in files if re.search(rx, f)]
        loc = 0
        for f in sel:
            try:
                loc += sum(1 for _ in open(ROOT / f, encoding='utf-8', errors='ignore'))
            except OSError:
                pass
        stats.append(dict(area=area, files=len(sel), lines=loc))
    ext = Counter(Path(f).suffix.lower() or '(none)' for f in files)
    local_agent = list((ROOT / 'Unity/DUNGEON SOVEREIGN/AgentScripts').glob('*.cs'))
    return dict(tracked_files=len(files), by_area=stats, by_extension=dict(ext.most_common(25)),
                agent_scripts_local=dict(files=len(local_agent), note='AgentScripts/ jest gitignorowany; kopie builderów sprintu w tools/unity/<sprint>/'),
                note='Liczba linii nie jest miarą jakości ani postępu funkcjonalnego.')


def collect_commits(sprint):
    log = git('log', '--pretty=%h|%ad|%s', '--date=short', '-n', '400')
    rows = []
    for line in log.splitlines():
        h, d, s = (line.split('|', 2) + ['', ''])[:3]
        if re.match(rf'{re.escape(sprint)}\b', s):
            rows.append(dict(hash=h, date=d, subject=s))
    return rows


def newest_test_file(sprint):
    """The most recent tools/test-unity.ps1 result of the sprint (data/test-unity.json or tests/*.json), by its utc stamp."""
    b = ROOT / 'reports' / sprint
    cands = [p for p in [b / 'data' / 'test-unity.json', *sorted((b / 'tests').glob('*.json'))] if p.exists()]
    best, stamp = None, ''
    for p in cands:
        u = str((jload(p) or {}).get('utc') or '')
        if u > stamp:
            best, stamp = p, u
    return best


def collect_tests(sprint):
    src = newest_test_file(sprint)
    t = jload(src) if src else None
    steps = []
    if t:
        for name, v in (t.get('steps') or {}).items():
            steps.append(dict(name=name, status=v.get('status'), evidence=v.get('evidence'), utc=t.get('utc')))
    raw = {}
    for f in (ROOT / 'reports' / sprint / 'data').glob('tests_raw_*.json'):
        raw[f.stem] = jload(f)
    return dict(steps=steps or [dict(name='tools/test-unity.ps1', status=NR, evidence='brak reports/%s/data/test-unity.json' % sprint)], raw=raw)


def collect_costs():
    c = jload(ROOT / 'reports/costs/token_costs.json', {}) or {}
    return c


# ------------------------------------------------------------------ svg charts (no external libraries)
def svg_bars(items, title, unit='', w=760, h=260, color='#6f8cff'):
    if not items:
        return f'<p class="na">{NA}: {html.escape(title)}</p>'
    mx = max(v for _, v in items) or 1
    bw = (w - 60) / len(items)
    out = [f'<svg viewBox="0 0 {w} {h}" class="chart" role="img" aria-label="{html.escape(title)}"><text x="8" y="16" class="ct">{html.escape(title)}</text>']
    for i, (k, v) in enumerate(items):
        bh = (h - 70) * v / mx
        x = 50 + i * bw
        out.append(f'<rect x="{x + 3:.1f}" y="{h - 40 - bh:.1f}" width="{bw - 6:.1f}" height="{bh:.1f}" fill="{color}"><title>{html.escape(str(k))}: {v:,.2f} {unit}</title></rect>')
        out.append(f'<text x="{x + bw / 2:.1f}" y="{h - 26}" class="cx" text-anchor="middle">{html.escape(str(k))[:9]}</text>')
        out.append(f'<text x="{x + bw / 2:.1f}" y="{h - 44 - bh:.1f}" class="cv" text-anchor="middle">{v:,.0f}</text>')
    out.append('</svg>')
    return ''.join(out)


def svg_line(items, title, unit='', w=760, h=260, color='#ffb15c'):
    if len(items) < 2:
        return svg_bars(items, title, unit, w, h, color)
    mx = max(v for _, v in items) or 1
    step = (w - 70) / (len(items) - 1)
    pts = [(50 + i * step, h - 40 - (h - 70) * v / mx) for i, (_, v) in enumerate(items)]
    out = [f'<svg viewBox="0 0 {w} {h}" class="chart"><text x="8" y="16" class="ct">{html.escape(title)}</text>',
           '<polyline fill="none" stroke="%s" stroke-width="2.5" points="%s"/>' % (color, ' '.join(f'{x:.1f},{y:.1f}' for x, y in pts))]
    for (x, y), (k, v) in zip(pts, items):
        out.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="3.5" fill="{color}"><title>{html.escape(str(k))}: {v:,.2f} {unit}</title></circle>')
        out.append(f'<text x="{x:.1f}" y="{h - 26}" class="cx" text-anchor="middle">{html.escape(str(k))[:9]}</text>')
    out.append(f'<text x="{pts[-1][0]:.1f}" y="{pts[-1][1] - 8:.1f}" class="cv" text-anchor="end">{items[-1][1]:,.2f} {unit}</text></svg>')
    return ''.join(out)


def svg_stack(rows, keys, title, w=760, h=280):
    if not rows:
        return f'<p class="na">{NA}: {html.escape(title)}</p>'
    pal = ['#6f8cff', '#4fd1c5', '#ffb15c', '#f56f8d', '#b28dff']
    mx = max(sum(r[1].get(k, 0) for k in keys) for r in rows) or 1
    bw = (w - 60) / len(rows)
    out = [f'<svg viewBox="0 0 {w} {h}" class="chart"><text x="8" y="16" class="ct">{html.escape(title)}</text>']
    for i, (label, vals) in enumerate(rows):
        y = h - 40
        for j, k in enumerate(keys):
            v = vals.get(k, 0)
            bh = (h - 80) * v / mx
            y -= bh
            out.append(f'<rect x="{50 + i * bw + 3:.1f}" y="{y:.1f}" width="{bw - 6:.1f}" height="{bh:.1f}" fill="{pal[j % len(pal)]}"><title>{html.escape(label)} {k}: {v:,.0f}</title></rect>')
        out.append(f'<text x="{50 + i * bw + bw / 2:.1f}" y="{h - 26}" class="cx" text-anchor="middle">{html.escape(label)[:9]}</text>')
    for j, k in enumerate(keys):
        out.append(f'<rect x="{60 + j * 140}" y="{h - 14}" width="10" height="10" fill="{pal[j % len(pal)]}"/><text x="{74 + j * 140}" y="{h - 5}" class="cx">{html.escape(k)}</text>')
    out.append('</svg>')
    return ''.join(out)


# ------------------------------------------------------------------ html pieces
def esc(v):
    if v is None or v == '':
        return f'<span class="na">{NA}</span>'
    if isinstance(v, bool):
        return 'tak' if v else 'nie'
    if isinstance(v, (list, tuple)):
        return '<br>'.join(esc(x) for x in v) if v else f'<span class="na">—</span>'
    if isinstance(v, dict):
        return '<br>'.join(f'<b>{html.escape(str(k))}</b>: {esc(x)}' for k, x in v.items())
    s = html.escape(str(v))
    for st in STATUSES + [NA, NR, 'ESTIMATE', 'PASS', 'FAIL']:
        s = s.replace(st, f'<span class="st st-{re.sub(r"[^A-Za-z]", "", st)}">{st}</span>') if s == st else s
    return s


# columns hidden by default in wide tables (the reader re-enables them with "Kolumny"); long cells are clamped, a click on a row expands it
LOW_COLS = {'files', 'commits', 'deps', 'tests', 'scope', 'license', 'source', 'retarget', 'root_motion', 'versions', 'consequences', 'alternatives',
            'systems', 'utc', 'sessions', 'cache_write_5m', 'cache_write_1h', 'colliders', 'tex_max', 'scenes', 'materials', 'lods', 'skeleton',
            'deform', 'foot_contact', 'setpass', 'gc', 'load_s', 'cpu_ms', 'gpu_ms', 'low1', 'fps_median', 'batches', 'effects', 'animated',
            'vram_peak_gb', 'commit_free_before_gb', 'temp_max_c', 'energy_wh', 'artifacts', 'attempts', 'engine', 'true_peak', 'author', 'priority'}
MAX_VISIBLE = 8


def table(rows, cols, tid, caption=''):
    if not rows:
        return f'<p class="na">{NA}{(": " + html.escape(caption)) if caption else ""}</p>'
    hidden = [i for i, (k, _) in enumerate(cols) if k in LOW_COLS] if len(cols) > MAX_VISIBLE else []
    vis = [i for i in range(len(cols)) if i not in hidden]
    hidden += vis[MAX_VISIBLE:]
    head = ''.join(f'<th data-k="{i}">{html.escape(label)}</th>' for i, (_, label) in enumerate(cols))
    body = ''.join('<tr>' + ''.join(f'<td><div class="c">{esc(r.get(k))}</div></td>' for k, _ in cols) + '</tr>' for r in rows)
    return (f'<div class="tw"><div class="tb"><input class="flt" placeholder="filtruj…" data-t="{tid}"><span class="cnt">{len(rows)} wierszy</span>'
            f'<button type="button" class="colbtn" data-t="{tid}">Kolumny ({len(cols) - len(set(hidden))}/{len(cols)})</button><span class="cols"></span></div>'
            f'<div class="tx"><table id="{tid}" class="sortable" data-hide="{",".join(map(str, sorted(set(hidden))))}"><thead><tr>{head}</tr></thead>'
            f'<tbody>{body}</tbody></table></div></div>')


VERDICTS = ('ACCEPT', 'REVISE', 'REJECT', 'MIX')       # the same choices as the ART-xxx review boards (tools/art_review.py)


def review(rid, title, cat):
    """Owner's rating widget (verdict, 1–5 score, note) for one image / model / board; state lives in the decision panel."""
    a = lambda v: html.escape(str(v), quote=True)
    return (f'<details class="rv" data-id="{a(rid)}" data-title="{a(title)}" data-cat="{a(cat)}"><summary>Oceń</summary>'
            '<select class="vd"><option value="">Bez decyzji</option>' + ''.join(f'<option>{v}</option>' for v in VERDICTS) + '</select>'
            '<select class="sc"><option value="">ocena 1–5</option>' + ''.join(f'<option>{i}</option>' for i in range(1, 6)) + '</select>'
            '<textarea class="nt" rows="2" placeholder="Co zachować lub poprawić?"></textarea></details>')


def card(m):
    """One media tile (image / video / audio) with the owner's rating widget."""
    rel, title = m.get('rel'), m.get('title', '')
    if rel and rel.endswith('.webp'):
        media = f'<img loading="lazy" src="{rel}" alt="{html.escape(title, quote=True)}">'
    elif rel and rel.endswith(('.mp4', '.webm')):
        media = f'<video controls preload="metadata" src="{rel}"></video>'
    elif rel and rel.endswith(('.mp3', '.ogg', '.wav')):
        media = f'<div class="aud">♪</div><audio controls preload="none" src="{rel}"></audio>'
    else:
        media = f'<p class="na">{NA}: {html.escape(m.get("file", ""))}</p>'
    return (f'<figure class="card" data-cat="{m["cat"]}">{media}<figcaption><b>{html.escape(title)}</b><br><small>{html.escape(m["cat"])} · '
            f'{html.escape(m.get("note", ""))}</small></figcaption>{review(m.get("source") or m.get("file", title), title, m["cat"]) if rel else ""}</figure>')


def cards(media, cats):
    sel = [m for m in media if m['cat'] in cats]
    return ('<div class="grid">' + ''.join(card(m) for m in sel) + '</div>') if sel else f'<p class="na">{NA}</p>'


def bullets(items):
    if not items:
        return f'<p class="na">{NA}</p>'
    return '<ul>' + ''.join(f'<li>{esc(i)}</li>' for i in items) + '</ul>'


def md_table(rows, cols):
    if not rows:
        return NA + '\n'
    out = ['| ' + ' | '.join(l for _, l in cols) + ' |', '|' + '---|' * len(cols)]
    for r in rows:
        cells = []
        for k, _ in cols:
            v = r.get(k)
            v = NA if v in (None, '') else (', '.join(map(str, v)) if isinstance(v, list) else str(v))
            cells.append(v.replace('|', '/').replace('\n', ' '))
        out.append('| ' + ' | '.join(cells) + ' |')
    return '\n'.join(out) + '\n'


def md_list(items):
    return '\n'.join(f'- {i}' for i in items) + '\n' if items else NA + '\n'


# ------------------------------------------------------------------ media
COMPARE_RX = re.compile(r'(?i)before|after|(^|[_/ ])ba[_ ]|\bA/B\b|_ab_|v\d+ */ *v\d+')


def media_state(e, cp, policy, newest):
    """LATEST ONLY: 'current' or a reason why the item is history (kept on GitHub, not in the current report)."""
    f, text = e['file'], e['file'] + ' ' + str(e.get('title', ''))
    if e.get('status') in ('superseded', 'rejected', 'legacy', 'archived'):
        return f"status {e['status']}" + (f": {e['note']}" if e.get('note') and e.get('status') != 'current' else '')
    for p in policy.get('legacy') or []:
        if re.search(p['pattern'], f):
            return p.get('reason', 'legacy')
    m = re.search(r'/(unity|review)/([^/]+)/', f)
    if m:
        b, v = re.fullmatch(r'(.*?)(?:_v(\d+))?', m.group(2)).groups()
        if newest.get(b, 1) > int(v or 1):
            return f'zastąpione przez {b}_v{newest[b]}'
    c = CAT_ALIAS.get(e.get('cat'), e.get('cat'))
    if c == 'failed_attempts' or (c in ('comparisons', 'videos', 'animations') and COMPARE_RX.search(text)):
        return 'current' if e.get('cp') == cp else f'porównanie / próba z {e.get("cp") or "wcześniejszego checkpointu"}'
    return 'current'


def build_media(sprint, pkg, intel, use_media):
    """Collect gallery entries: explicit intel/media.json + automatic (Unity shots, review sheets, failed attempts). WebP, max 1600 px.
    LATEST ONLY: returns (current media, legacy list); only the current media are copied into the package."""
    entries = list(intel.get('media') or [])
    seen = {e['file'] for e in entries}
    base = ROOT / 'reports' / sprint
    auto = []
    for f in sorted((base / 'unity').rglob('*.png')):
        rel = f.relative_to(ROOT).as_posix()
        if rel not in seen:
            scene = f.parent.name
            cat = ('failed_attempts' if f.stem.startswith('failed') else 'comparisons' if scene == 'compare' or re.search(r'before|after|(^|_)ba_', f.stem)
                   else FOLDER_CAT.get(scene) or ('animations' if scene.endswith('_rig') else 'characters' if 'party' in f.stem or 'lineup' in f.stem
                                                 else 'environments'))
            auto.append(dict(file=rel, cat=cat, title=f'{scene} · {f.stem}', note='Unity URP, natywny render kamery (AgentScripts)'))
    for f in sorted((base / 'unity').rglob('*.mp4')):              # editor/Play Mode videos (frames joined with ffmpeg)
        rel = f.relative_to(ROOT).as_posix()
        if rel not in seen:
            auto.append(dict(file=rel, cat='videos', title=f'{f.parent.name} · {f.stem}', note='wideo z klatek Unity (metodę podaje intel/animations.json)'))
    for f in sorted((base / 'review').glob('*/*.png')):             # Unity / Blender diagnostic boards next to the per-asset sheets
        rel = f.relative_to(ROOT).as_posix()
        if rel not in seen and f.is_file() and f.name != 'sheet.png' and f.parent.name in FOLDER_CAT:
            auto.append(dict(file=rel, cat=FOLDER_CAT[f.parent.name], title=f'{f.parent.name} · {f.stem}', note='plansza diagnostyczna'))
    for f in sorted((base / 'review').glob('*/sheet.png')):
        rel = f.relative_to(ROOT).as_posix()
        if rel not in seen:
            auto.append(dict(file=rel, cat='monuments', title=f'{f.parent.name} · arkusz: przód, bok, tył, 3/4, clay, wireframe',
                             note='Blender EEVEE, neutralne światło, bez efektów maskujących'))
    for f in sorted((base / 'review' / '_failed').rglob('sheet.png')):
        auto.append(dict(file=f.relative_to(ROOT).as_posix(), cat='failed_attempts', title=f'{f.parent.name} · odrzucona próba', note='zachowane do analizy'))
    entries += auto
    cp = (intel.get('latest') or {}).get('checkpoint')
    policy = intel.get('media_policy') or {}
    newest = {}
    for e in entries:
        m = re.search(r'/(unity|review)/([^/]+)/', e['file'])
        if m:
            b, v = re.fullmatch(r'(.*?)(?:_v(\d+))?', m.group(2)).groups()
            newest[b] = max(newest.get(b, 1), int(v or 1))
    legacy, keep = [], []
    for e in entries:
        st = media_state(e, cp, policy, newest)
        if st == 'current':
            keep.append(e)
        else:
            legacy.append(dict(file=e['file'], title=e.get('title'), cp=e.get('cp'), reason=st))
    entries = keep
    out = []
    if use_media:
        from PIL import Image
    for e in entries:
        src = ROOT / e['file']
        cat = CAT_ALIAS.get(e.get('cat'), e.get('cat'))
        cat = cat if cat in MEDIA_CATS else 'unity'
        if not src.exists():
            out.append(dict(e, cat=cat, rel=None, missing=True))
            continue
        ext = src.suffix.lower()
        stem = re.sub(r'[^A-Za-z0-9_.-]+', '_', f'{src.parent.name}_{src.stem}')[:90]
        if ext in ('.png', '.jpg', '.jpeg', '.webp'):
            rel = f'media/{cat}/{stem}.webp'
            if use_media:
                dst = pkg / rel
                dst.parent.mkdir(parents=True, exist_ok=True)
                im = Image.open(src).convert('RGB')
                if im.width > 1600:
                    im = im.resize((1600, round(im.height * 1600 / im.width)), Image.LANCZOS)
                im.save(dst, 'WEBP', quality=80, method=4)
        else:
            rel = f'media/{cat}/{stem}{ext}'
            if use_media:
                (pkg / rel).parent.mkdir(parents=True, exist_ok=True)
                ff = shutil.which('ffmpeg')
                if ext in ('.mp4', '.m4v') and ff:      # web playback: index (moov) at the start, streams copied bit-exact
                    r = subprocess.run([ff, '-y', '-loglevel', 'error', '-i', str(src), '-map', '0', '-c', 'copy', '-movflags', '+faststart', str(pkg / rel)],
                                       capture_output=True, text=True)
                    if r.returncode != 0:
                        shutil.copy2(src, pkg / rel)
                else:
                    shutil.copy2(src, pkg / rel)
        out.append(dict(e, cat=cat, rel=rel, source=e['file']))
    return out, legacy


def build_comparisons(sprint, pkg, intel, use_media):
    """One board per GD location: reference | 3D assets | Unity result, composed with PIL (identical layout for all four)."""
    out = []
    comps = intel.get('comparisons') or []
    if not comps:
        return out
    if use_media:
        from PIL import Image, ImageDraw
    for c in comps:
        rel = f"media/comparisons/{c['board']}_comparison.webp"
        if use_media:
            from PIL import ImageFont
            def font(sz):
                for f in ('C:/Windows/Fonts/segoeui.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'):
                    try:
                        return ImageFont.truetype(f, sz)
                    except OSError:
                        pass
                return ImageFont.load_default()
            F1, F2 = font(30), font(22)
            W, H = 2400, 1780
            canvas = Image.new('RGB', (W, H), (14, 16, 22))
            d = ImageDraw.Draw(canvas)

            def paste(path, box, label=None):
                p = ROOT / path
                if not p.exists():
                    d.rectangle(box, outline=(120, 60, 60)); d.text((box[0] + 10, box[1] + 10), NA, fill=(200, 120, 120), font=F2); return
                im = Image.open(p).convert('RGB'); bw, bh = box[2] - box[0], box[3] - box[1]
                sc = min(bw / im.width, bh / im.height); im = im.resize((max(1, int(im.width * sc)), max(1, int(im.height * sc))), Image.LANCZOS)
                canvas.paste(im, (box[0] + (bw - im.width) // 2, box[1] + (bh - im.height) // 2))
                if label:
                    d.rectangle((box[0], box[1], box[0] + 12 * len(label) + 20, box[1] + 32), fill=(0, 0, 0)); d.text((box[0] + 8, box[1] + 3), label, fill=(240, 240, 250), font=F2)
            d.text((20, 10), f"{c['board']} · {c.get('title', '')}  —  referencja GD (lewo) | wynik Unity URP (prawo, dół) | assety 3D", fill=(235, 235, 245), font=F1)
            paste(c['board_file'], (20, 60, 1190, 720), 'REFERENCJA GD')
            un = c.get('unity') or []
            if un:
                paste(un[0], (1210, 60, 2380, 720), 'UNITY · ' + Path(un[0]).stem)
            for i, u in enumerate(un[1:5]):
                x0 = 20 + i * 595
                paste(u, (x0, 740, x0 + 585, 1070), 'UNITY · ' + Path(u).stem)
            assets = (c.get('assets') or [])[:4]
            for i, a2 in enumerate(assets):
                x0 = 20 + i * 595
                paste(a2, (x0, 1090, x0 + 585, 1480), 'ASSET 3D · ' + Path(a2).parent.name)
            d.text((20, 1500), 'Zgodne z planszą:', fill=(150, 220, 160), font=F2)
            for i, t in enumerate(c.get('matches', [])[:5]):
                d.text((30, 1532 + i * 30), '• ' + t, fill=(190, 230, 195), font=F2)
            d.text((1210, 1500), 'Brakuje / odchylenia:', fill=(240, 170, 120), font=F2)
            for i, t in enumerate(c.get('missing', [])[:5]):
                d.text((1220, 1532 + i * 30), '• ' + t[:95], fill=(245, 200, 165), font=F2)
            dst = pkg / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            canvas.save(dst, 'WEBP', quality=82)
        out.append(dict(c, rel=rel))
    return out


# ------------------------------------------------------------------ main build
def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('sprint')
    ap.add_argument('--no-media', action='store_true')
    ap.add_argument('--stage', help='etap raportu, np. "INTERIM / IN PROGRESS" albo FINAL (domyślnie intel/summary.json report_stage)')
    ap.add_argument('--publish', action='store_true', help='po zbudowaniu zaktualizuj zakładkę w Mr. Mak (tools/publish-workspace.py)')
    ap.add_argument('--zip', action='store_true', help='po zbudowaniu wyeksportuj i sprawdź DUNGEON_SOVEREIGN_<S>_REVIEW.zip')
    ap.add_argument('--all', action='store_true', help='--publish i --zip')
    ap.add_argument('--github', metavar='CPxxx', help='po --zip opublikuj checkpoint w prywatnym repo raportów i GitHub Release (tools/publish_review.py)')
    a = ap.parse_args()
    S = a.sprint.upper()
    base = ROOT / 'reports' / S
    idir = base / 'intel'
    intel = {p.stem: jload(p) for p in sorted(idir.glob('*.json'))} if idir.exists() else {}
    pkg = base / 'package'
    if pkg.exists():
        shutil.rmtree(pkg)
    for sub in ['data', 'tests/editmode', 'tests/playmode', 'tests/standalone', 'tests/profiling', 'documentation'] + ['media/' + c for c in MEDIA_CATS]:
        (pkg / sub).mkdir(parents=True, exist_ok=True)
    now = dt.datetime.now(dt.timezone.utc).isoformat(timespec='seconds')
    summ = intel.get('summary') or {}
    stage = a.stage or summ.get('report_stage') or 'FINAL'

    inventory = jload(base / 'data' / 'unity_inventory.json', {})
    assets = collect_assets(S, inventory)
    gpu = collect_gpu()
    queue = collect_queue(S)
    code = collect_code()
    commits = collect_commits(S)
    tests = collect_tests(S)
    costs = collect_costs()
    media, media_legacy = build_media(S, pkg, intel, not a.no_media)
    comps = build_comparisons(S, pkg, intel, not a.no_media)

    # ---------- data/
    D = pkg / 'data'
    wjson(D / 'project_status.json', intel.get('project_status') or [])
    wjson(D / 'sprint_requirements.json', intel.get('requirements') or [])
    wjson(D / 'assets.json', assets)
    wcsv(D / 'assets.csv', assets, ['id', 'name', 'category', 'stage', 'version', 'status', 'approved', 'tris', 'verts', 'materials', 'bones', 'lods',
                                    'colliders', 'tex_max', 'license', 'source', 'output', 'note'])
    for k in ('characters', 'animations', 'voices', 'risks', 'decisions', 'roadmap'):
        wjson(D / f'{k}.json', intel.get(k) or [])
    rows = costs.get('rows', [])
    wjson(D / 'token_costs.json', costs)
    wcsv(D / 'token_costs.csv', rows)
    wcsv(D / 'gpu_metrics.csv', gpu, ['job_id', 'sprint', 'kind', 'model', 'start_utc', 'end_utc', 'seconds', 'outcome', 'vram_peak_gb',
                                      'ram_free_before_gb', 'commit_free_before_gb', 'temp_max_c', 'power_mean_w', 'energy_wh', 'error'])
    wcsv(D / 'production_jobs.csv', queue or [dict(note=NA)])
    perf = intel.get('performance') or []
    wcsv(D / 'performance.csv', perf or [dict(scene=NR, note='brak pomiarów w intel/performance.json')])
    wjson(D / 'tests.json', tests)
    wjson(D / 'code_stats.json', code)
    wjson(D / 'commits.json', commits)
    wjson(D / 'media_legacy.json', dict(note='LATEST ONLY: materiały historyczne poza bieżącym raportem; pełna historia w repozytorium raportów '
                                             '(checkpoints/, Releases)', items=media_legacy))

    # ---------- tests/, documentation/
    tsrc = newest_test_file(S)
    if tsrc:
        shutil.copy2(tsrc, pkg / 'tests' / 'test-unity.json')
    for name, data in tests['raw'].items():
        sub = 'playmode' if 'play' in name else 'editmode'
        wjson(pkg / 'tests' / sub / f'{name}.json', data)
    for f in (base / 'data').glob('perf*.json'):
        shutil.copy2(f, pkg / 'tests' / 'profiling' / f.name)
    for f in (base / 'data').glob('build*.json'):
        shutil.copy2(f, pkg / 'tests' / 'standalone' / f.name)
    # single source of truth for race and character heights (GD review CP022)
    rh = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Data/Races/race_heights.json'
    if rh.exists():
        shutil.copy2(rh, D / 'race_heights.json')
    for doc in ['GDD', 'TDD', 'ART', 'DECISIONS', 'BACKLOG', 'REPORTING_STANDARD', f'{S}_PRODUCTION_PLAN']:
        p = ROOT / 'docs' / f'{doc}.md'
        if p.exists():
            t = re.sub(r'\[([^\]]+)\]\(\.\./([^)#]+)\)', r'\1 (`\2`, w repozytorium gry)', p.read_text(encoding='utf-8'))
            (pkg / 'documentation' / f'{doc}_snapshot.md').write_text(scrub(t), encoding='utf-8')
    # Production Atlas (CP030+): living graph view for the owner (Claude + Codex nodes), contracts and UI system
    prod = ROOT / 'docs' / 'production'
    for rel in ['STATUS.md', 'Production_Graph.html', 'UI_DESIGN_SYSTEM.md', 'contracts/PORTRAIT_CONTRACT.md']:
        p = prod / rel
        if p.exists():
            (pkg / 'documentation' / ('PRODUCTION_' + p.name)).write_text(scrub(p.read_text(encoding='utf-8')), encoding='utf-8')
    for name in ('HANDOFF.md', 'SESSION_BOOTSTRAP.md'):
        if (ROOT / name).exists():
            (pkg / name).write_text(scrub((ROOT / name).read_text(encoding='utf-8')), encoding='utf-8')
    # special standalone reports (e.g. night production) and their data, built by dedicated generators
    for f in sorted((base / 'review' / 'night').glob('*.html')):
        (pkg / f.name).write_text(scrub(f.read_text(encoding='utf-8')), encoding='utf-8')
    for f in sorted((base / 'data' / 'night').glob('*')):
        if f.is_file():
            (D / 'night').mkdir(parents=True, exist_ok=True)
            shutil.copy2(f, D / 'night' / f.name)

    # ---------- aggregates
    per_sprint = list((costs.get('per_sprint_pln') or {}).items())
    cum, acc = [], 0.0
    for k, v in per_sprint:
        acc += v; cum.append((k, round(acc, 2)))
    tok = defaultdict(lambda: defaultdict(float))
    by_agent, by_model = defaultdict(float), defaultdict(float)
    for r in rows:
        t = tok[r['sprint']]
        t['wejście'] += r.get('input_uncached', 0); t['cache read'] += r.get('cache_read', 0)
        t['cache write'] += r.get('cache_write_5m', 0) + r.get('cache_write_1h', 0); t['wyjście'] += r.get('output', 0)
        by_agent[r.get('agent', NA)] += r.get('hypothetical_pln', 0); by_model[r.get('model', NA)] += r.get('hypothetical_pln', 0)
    gpu_by = defaultdict(lambda: defaultdict(float))
    gstat = Counter()
    for j in gpu:
        if isinstance(j['seconds'], (int, float)):
            gpu_by[j['sprint']][j['kind']] += j['seconds'] / 60
        gstat[(j['kind'], j['outcome'])] += 1
    gpu_kinds = sorted({k for v in gpu_by.values() for k in v})
    cur_cost = dict(per_sprint).get(S)
    # ---------- checkpoint cost ledger (committed): sprint cost at every checkpoint -> cost of the latest checkpoint
    latest = intel.get('latest') or {}
    cpid = latest.get('checkpoint')
    cpl_path = base / 'data' / 'checkpoints.json'
    cpl = jload(cpl_path, []) or []
    cp_cost = cp_prev = None
    if cpid and isinstance(cur_cost, (int, float)):
        prev = [x for x in cpl if x.get('cp') != cpid]
        cp_prev = prev[-1] if prev else None
        cp_cost = round(cur_cost - cp_prev['sprint_pln'], 2) if cp_prev else None
        cpl = prev + [dict(cp=cpid, utc=now, sprint_pln=cur_cost, total_pln=costs.get('total_hypothetical_pln'), cp_pln=cp_cost,
                           commit=git('rev-parse', '--short', 'HEAD').strip())]
        wjson(cpl_path, cpl)
    history = sorted((ROOT / 'reports' / 'history').glob('*.json'))

    # ---------- history snapshot (committed)
    hist = dict(sprint=S, generated_utc=now, hypothetical_pln=cur_cost if cur_cost is not None else NA,
                cumulative_pln=costs.get('total_hypothetical_pln', NA), actual_api_pln=costs.get('actual_additional_api_pln', NA),
                assets_by_category=dict(Counter(x['category'] for x in assets)), assets_by_stage=dict(Counter(x['stage'] for x in assets)),
                requirements_by_status=dict(Counter(r.get('status') for r in (intel.get('requirements') or []))),
                maturity={r.get('area'): r.get('maturity') for r in (intel.get('project_status') or [])},
                tracked_files=code['tracked_files'], gpu_jobs=len([j for j in gpu if j['sprint'] == S]), stage=stage,
                media=len(media), commits=len(commits))
    (ROOT / 'reports' / 'history').mkdir(exist_ok=True)
    wjson(ROOT / 'reports' / 'history' / f'{S}.json', hist)
    history = [jload(p) for p in sorted((ROOT / 'reports' / 'history').glob('*.json'))]
    # cumulative project statistics: one row per sprint snapshot + token costs of every sprint (also sprints without a PI snapshot)
    snap = {h.get('sprint'): h for h in history if h}
    cumul, acc2 = [], 0.0
    for k, v in per_sprint:
        acc2 += v
        h = snap.get(k) or {}
        cumul.append(dict(sprint=k, stage=h.get('stage', NA), hypothetical_pln=round(v, 2), cumulative_pln=round(acc2, 2),
                          requirements=sum((h.get('requirements_by_status') or {}).values()) or NA, assets=sum((h.get('assets_by_category') or {}).values()) or NA,
                          gpu_jobs=h.get('gpu_jobs', NA), media=h.get('media', NA), tracked_files=h.get('tracked_files', NA), generated_utc=h.get('generated_utc', NA)))
    cdir = ROOT / 'reports' / 'history' / 'cumulative'
    cdir.mkdir(exist_ok=True)
    ctot = dict(generated_utc=now, by_sprint=cumul, total_hypothetical_pln=costs.get('total_hypothetical_pln', NA),
                actual_additional_api_pln=costs.get('actual_additional_api_pln', NA), gpu_jobs_total=len(gpu),
                gpu_hours_total=round(sum(j['seconds'] for j in gpu if isinstance(j['seconds'], (int, float))) / 3600, 2), assets_now=len(assets))
    for d0 in (cdir, D):
        wjson(d0 / 'project_cumulative.json', ctot)
        wcsv(d0 / 'project_cumulative.csv', cumul, list(cumul[0]) if cumul else None)
    # open tasks and blockers (everything that is not finished), one list for HTML, MD and CSV
    DONE = {'COMPLETE', 'ACCEPT_TECH', 'ACCEPT_ART', 'ARCHIVED'}
    open_rows = [dict(id=r.get('id'), goal=r.get('goal'), status=r.get('status'), remaining=r.get('remaining'), deps=r.get('deps'))
                 for r in (intel.get('requirements') or []) if r.get('status') not in DONE]
    blockers = list((intel.get('next_sprint') or {}).get('blockers') or [])
    wcsv(D / 'open_tasks.csv', open_rows or [dict(id=NA)], ['id', 'goal', 'status', 'remaining', 'deps'])
    # status consistency (GD U09 section 9): manual intel vs measured facts (asset stages, animation library, prefabs, decisions)
    sys.path.insert(0, str(ROOT / 'tools'))
    import consistency_check
    incons = consistency_check.check(S, intel)
    wjson(D / 'consistency.json', dict(sprint=S, findings=incons))
    for f in incons:
        print(f"CONSISTENCY {f['severity']} {f['where']}: {f['message']} -> {f['fact']}")
    cons_cols = [('severity', 'Waga'), ('where', 'Źródło'), ('message', 'Sprzeczność'), ('fact', 'Fakt')]

    # ---------- sections (HTML)
    sec = {}
    req = intel.get('requirements') or []
    rc = Counter(r.get('status') for r in req)
    def lst(k, src=None):
        v = (src if src is not None else latest).get(k)
        return bullets(v) if isinstance(v, list) else f'<p>{esc(v)}</p>'
    newm = [m for m in media if m.get('cp') == cpid]
    cp_cost_txt = (f'{cp_cost:,.2f} PLN (hipotetyczna wartość tokenów, od {cp_prev["cp"]})' if isinstance(cp_cost, (int, float))
                   else f'{NA} (brak wpisu poprzedniego checkpointu w data/checkpoints.json)')
    sec['new'] = (
        f'<h2>Co nowego · {S} · {esc(cpid or NA)}</h2><p class="meta">Aktualizacja {now} · poprzedni checkpoint {esc(latest.get("previous") or NA)} · '
        f'agent {esc(summ.get("agent"))} · LATEST ONLY: raport pokazuje stan bieżący, historia w repozytorium raportów</p>'
        f'<div class="kpis">' + ''.join(f'<div class="kpi"><b>{v}</b><span>{html.escape(k)}</span></div>' for k, v in [
            ('checkpoint', esc(cpid or NA)), ('nowe materiały', len(newm)), ('koszt checkpointu', cp_cost_txt.split(' (')[0]),
            ('faktyczne API', f'{costs.get("actual_additional_api_pln", 0):,.2f} PLN')]) + '</div>'
        + ''.join(f'<h3>{t}</h3>{lst(k)}' for k, t in [('done', 'Wykonano od poprzedniego checkpointu'), ('fixed', 'Naprawione błędy'), ('temporary', 'Tymczasowe (do wymiany)'),
                                                       ('new_problems', 'Nowo wykryte problemy'), ('regressions', 'Regresje i odrzucone próby'),
                                                       ('owner_decisions', 'Wymaga decyzji właściciela')])
        + f'<h3>Koszt ostatniego checkpointu</h3><p>{cp_cost_txt}. Sprint {S}: {f"{cur_cost:,.2f}" if isinstance(cur_cost, (int, float)) else NA} PLN, '
          f'projekt: {costs.get("total_hypothetical_pln", 0):,.2f} PLN. {esc(latest.get("cost_note") or "")}</p>'
        + '<h3>Następne zadania</h3>' + lst('next')
        + f'<h3>Nowe modele, grafiki i nagrania ({len(newm)})</h3>' + (('<div class="grid">' + ''.join(card(m) for m in newm) + '</div>') if newm else f'<p class="na">{NA}</p>'))
    chars = intel.get('characters') or []
    DONE0 = {'COMPLETE', 'ACCEPT_TECH', 'ACCEPT_ART', 'ARCHIVED'}
    open0 = [r for r in req if r.get('status') not in DONE0]
    sec['exec'] = (
        f'<h2>Aktualny stan projektu · {html.escape(summ.get("title", S))}</h2><p class="meta">Sprint {S} · {esc(cpid or "")} · wersja {esc(summ.get("version"))} · '
        f'wygenerowano {now}</p>'
        f'<div class="kpis">' + ''.join(f'<div class="kpi"><b>{v}</b><span>{html.escape(k)}</span></div>' for k, v in [
            ('wymagania', len(req)), ('COMPLETE', rc.get('COMPLETE', 0)), ('otwarte', len(open0)),
            ('ART REVIEW REQUIRED', sum(1 for r in req if 'ART REVIEW' in str(r.get('status')))), ('BLOCKED / FAILED', rc.get('BLOCKED', 0) + rc.get('FAILED', 0)),
            ('koszt sprintu (hipot.)', f'{cur_cost:,.2f} PLN' if isinstance(cur_cost, (int, float)) else NA),
            ('kumulatywnie (hipot.)', f'{costs.get("total_hypothetical_pln", 0):,.2f} PLN'), ('faktyczne API', f'{costs.get("actual_additional_api_pln", 0):,.2f} PLN')]) + '</div>'
        + f'<h3>Stan bieżący</h3><p>{esc(summ.get("state_after"))}</p>'
        + '<h3>Wyniki testów (ostatni przebieg)</h3>' + table(tests['steps'], [('name', 'Krok'), ('status', 'Wynik'), ('evidence', 'Dowód'), ('utc', 'UTC')], 't_xtests')
        + '<h3>Aktualne wersje postaci</h3>' + table(chars, [('id', 'ID'), ('name', 'Nazwa'), ('category', 'Kategoria'), ('status', 'Status'), ('versions', 'Wersja'),
                                                            ('rig', 'Rig'), ('issues', 'Problemy')], 't_xchars')
        + '<h3>Aktualne środowiska</h3>' + bullets([f'{c["board"]} · {c.get("title", "")}' for c in comps])
        + '<h3>Aktualne wyposażenie</h3>' + bullets([f'{x["id"]} · {x["stage"]} · {x["status"]}' for x in assets if x['category'] == 'EQUIPMENT'])
        + f'<h3>Aktualne animacje</h3><p>{len(intel.get("animations") or [])} klipów w rejestrze (zakładka Animation).</p>'
        + '<h3>Otwarte zadania</h3>' + table([dict(id=r.get('id'), goal=r.get('goal'), status=r.get('status'), remaining=r.get('remaining')) for r in open0],
                                            [('id', 'ID'), ('goal', 'Cel'), ('status', 'Status'), ('remaining', 'Pozostało')], 't_xopen')
        + '<h3>Decyzje wymagające akceptacji właściciela</h3>' + bullets(latest.get('owner_decisions') or summ.get('owner_decisions_needed'))
        + '<h3>Roadmapa</h3><div class="two"><div><h4>W toku</h4>' + bullets((intel.get('roadmap') or {}).get('current')) + '</div><div><h4>Najbliższe</h4>'
        + bullets((intel.get('roadmap') or {}).get('next')) + '</div></div>'
        + '<h3>Koszty kumulatywne (PLN, hipotetyczna wartość tokenów)</h3>' + svg_line(cum, 'Koszt kumulatywny [PLN]', 'PLN')
        + '<h3>Odpowiedzi dla niezależnego Game Directora</h3>' + table(
            [dict(q=k, a=v) for k, v in (summ.get('director_answers') or {}).items()], [('q', 'Pytanie'), ('a', 'Odpowiedź')], 't_da'))
    sec['sprint'] = ('<h2>Rozliczenie wymagań sprintu</h2>' + table(req, [('id', 'ID'), ('goal', 'Cel'), ('scope', 'Zakres'), ('priority', 'Priorytet'),
                     ('status', 'Status'), ('work', 'Wykonane prace'), ('files', 'Pliki'), ('commits', 'Commity'), ('evidence', 'Dowody'), ('tests', 'Testy'),
                     ('limits', 'Ograniczenia'), ('remaining', 'Pozostało'), ('deps', 'Zależności / blockery')], 't_req')
                     + '<h3>Niewykonane zadania i blockery</h3>' + table(open_rows, [('id', 'ID'), ('goal', 'Cel'), ('status', 'Status'), ('remaining', 'Pozostało'),
                                                                                  ('deps', 'Zależności / blockery')], 't_open')
                     + bullets(summ.get('not_done')) + '<h4>Blockery</h4>' + bullets(blockers)
                     + '<h4>Kontrola spójności statusów (tools/consistency_check.py)</h4>'
                     + (table(incons, cons_cols, 't_cons') if incons else '<p>Brak wykrytych sprzeczności między intel a stanem projektu.</p>')
                     + '<h3>Commity sprintu</h3>' + table(commits, [('hash', 'Hash'), ('date', 'Data'), ('subject', 'Opis')], 't_commits'))
    ps = intel.get('project_status') or []
    for r in ps:
        r['maturity_label'] = f"{r.get('maturity')} — {MATURITY.get(r.get('maturity'), NA)}"
    sec['global'] = ('<h2>Stan całego projektu</h2><p>Skala dojrzałości 0–6: ' + ', '.join(f'{k} {v}' for k, v in MATURITY.items())
                     + '. Brak procentów ukończenia gry — dojrzałość jest oceną obszaru na podstawie działających dowodów.</p>'
                     + table(ps, [('area', 'Obszar'), ('maturity_label', 'Dojrzałość'), ('works', 'Co działa'), ('placeholder', 'Placeholder'),
                                  ('improve', 'Do poprawy'), ('missing', 'Nie istnieje'), ('deps', 'Zależności'), ('next', 'Następny krok')], 't_ps')
                     + '<h3>Historia dojrzałości (migawki sprintów)</h3>' + table(
                         [dict(sprint=h.get('sprint'), **{k: v for k, v in (h.get('maturity') or {}).items()}) for h in history if h],
                         [('sprint', 'Sprint')] + [(r.get('area'), r.get('area')) for r in ps], 't_mhist'))
    rm = intel.get('roadmap') or {}
    sec['roadmap'] = '<h2>Roadmapa i mapa zależności</h2>' + ''.join(f'<h3>{t}</h3>{bullets(rm.get(k))}' for k, t in [
        ('done', 'Zakończone etapy'), ('current', 'Aktualnie realizowane'), ('next', 'Najbliższe etapy'), ('long_term', 'Cele długoterminowe'),
        ('critical_path', 'Ścieżka krytyczna'), ('parallel', 'Możliwe równolegle'), ('vertical_slice', 'Niezbędne do pierwszego vertical slice'),
        ('full_game', 'Niezbędne do pełnej gry'), ('optional', 'Opcjonalne'), ('future', 'Przyszłe rozszerzenia')]) \
        + '<h3>Zależności</h3>' + table(rm.get('blocked_by') or [], [('task', 'Zadanie'), ('needs', 'Wymaga')], 't_dep') \
        + f'<p class="note">{esc(rm.get("estimates_note"))}</p>'
    cats = sorted({m['cat'] for m in media})
    sec['gallery'] = ('<h2>Galeria</h2><p class="note">Filtr kategorii, kliknięcie obrazu powiększa go. „Oceń” zapisuje werdykt (ACCEPT / REVISE / REJECT / MIX), '
                      'ocenę 1–5 i uwagę w panelu „Decyzje i oceny”, skąd eksportujesz JSON do rozmowy z Game Directorem. ACCEPT_ART nadaje wyłącznie właściciel.</p>'
                      '<div class="chips">' + ''.join(f'<button class="chip" data-cat="{c}">{c} <small>{sum(1 for m in media if m["cat"] == c) if c != "wszystkie" else len(media)}</small></button>'
                                                      for c in ['wszystkie'] + cats) + '</div>'
                      + '<details class="catd"><summary>Decyzje dla całych kategorii</summary>' + ''.join(
                          f'<label>{c} <select class="catv" data-cat="{c}"><option value="">Bez decyzji</option>' + ''.join(f'<option>{v}</option>' for v in VERDICTS)
                          + '</select></label>' for c in cats) + '</details>'
                      + '<div class="grid" id="gal">' + ''.join(card(m) for m in media) + '</div>'
                      + '<h3>Katalog assetów</h3>' + table(assets, [('id', 'ID'), ('category', 'Kategoria'), ('stage', 'Etap'), ('version', 'Wersja'),
                          ('status', 'Status'), ('approved', 'ACCEPT_ART'), ('tris', 'Tris'), ('materials', 'Mat.'), ('bones', 'Kości'), ('lods', 'LOD'),
                          ('colliders', 'Kolizje'), ('tex_max', 'Tekstura max'), ('scenes', 'Sceny'), ('license', 'Licencja'), ('note', 'Uwagi')], 't_assets'))
    stage_counts = Counter((x['category'], x['stage']) for x in assets)
    sec['gallery'] += '<h3>Etapy produkcji wg kategorii</h3>' + table(
        [dict(category=c, stage=s, n=n) for (c, s), n in sorted(stage_counts.items())], [('category', 'Kategoria'), ('stage', 'Etap'), ('n', 'Liczba')], 't_stage')
    sec['env'] = '<h2>Przegląd środowisk</h2>' + ''.join(
        f'<h3>{html.escape(c["board"])} · {html.escape(c.get("title", ""))}</h3><img class="wide" loading="lazy" src="{c["rel"]}">'
        + review('board:' + c['board'], f'{c["board"]} · {c.get("title", "")}', 'environments')
        + 
        f'<div class="two"><div><h4>Zgodne z zamierzeniem</h4>{bullets(c.get("matches"))}</div><div><h4>Brakuje</h4>{bullets(c.get("missing"))}</div></div>'
        for c in comps) + ('' if comps else f'<p class="na">{NA}: intel/comparisons.json</p>')
    ch = intel.get('characters') or []
    sec['atlas'] = '<h2>Atlas postaci</h2>' + cards(media, ('characters', 'concepts')) + '<h3>Karty postaci</h3>' + table(ch, [('id', 'ID'), ('name', 'Nazwa'), ('group', 'Grupa'), ('category', 'Kategoria'), ('status', 'Status'),
                                                        ('equipment', 'Wyposażenie'), ('rig', 'Rig'), ('animations', 'Animacje'), ('issues', 'Problemy'), ('versions', 'Wersje')], 't_chars')
    # Equipment (owner CP024 review: the tab showed U02/U07 data): current sources first, legacy rows collapsed
    eq_mod = (jload(base / 'data' / 'modular' / 'HERO-TANK-B-MOD_parts.json', {}) or {}).get('items') or []
    eq_arm = []
    am = base / 'data' / 'night' / 'ASSET_MANIFEST.csv'
    if am.exists():
        import csv as _csv
        with am.open(encoding='utf-8') as fh:
            eq_arm = [dict(id=r['asset_id'], status=r.get('art_status'), stage='imported' if r.get('stage_imported') == 'True' else 'source', prefab=r.get('unity_prefab'), note=r.get('note'))
                      for r in _csv.DictReader(fh) if r.get('group') in ('ARMORY', 'DEATH_SOVEREIGN')]
    eq_legacy = [x for x in assets if x['category'] == 'EQUIPMENT']
    sec['equip'] = ('<h2>Wyposażenie</h2><p class="note">Bieżące źródła: części modularne (ModularOutfit, data/modular), zbrojownia U09 i wyposażenie DS (data/night/ASSET_MANIFEST.csv). '
                    'Wyposażenie U02/U07 to LEGACY (zwinięte niżej).</p>'
                    + '<h3>Części modularne HERO-TANK-B MOD</h3>' + table(eq_mod, [('id', 'Część'), ('slot', 'Slot'), ('rig', 'Skinning'), ('metal', 'Metal'), ('tris', 'Tris'), ('status', 'Status'), ('note', 'Uwagi')], 't_eqmod')
                    + '<h3>Zbrojownia U09 i wyposażenie Death Sovereign</h3>' + table(eq_arm, [('id', 'ID'), ('stage', 'Etap'), ('status', 'Status'), ('prefab', 'Prefab'), ('note', 'Uwagi')], 't_eqarm')
                    + (f'<details><summary>LEGACY: wyposażenie U02/U07 ({len(eq_legacy)})</summary>' + table(eq_legacy, [('id', 'ID'), ('stage', 'Etap'), ('status', 'Status'), ('tris', 'Tris'), ('note', 'Uwagi')], 't_equip') + '</details>' if eq_legacy else ''))
    sec['anim'] = '<h2>Animacje</h2>' + cards(media, ('animations', 'videos')) + '<h3>Klipy</h3>' + table(intel.get('animations') or [], [('clip', 'Klip'), ('source', 'Źródło'), ('license', 'Licencja'), ('skeleton', 'Szkielet'),
                     ('length_s', 'Długość s'), ('loop', 'Loop'), ('root_motion', 'Root motion'), ('retarget', 'Retarget'), ('ik', 'IK'), ('foot_contact', 'Kontakt stóp'),
                     ('weapon_grip', 'Chwyt broni'), ('deform', 'Deformacja'), ('unity', 'Unity'), ('issues', 'Problemy')], 't_anim')
    vo = intel.get('voices') or {}
    sec['audio'] = ('<h2>Dubbing i audio</h2><p class="note">Odsłuch ocenia człowiek; pomiar LUFS nie zastępuje odsłuchu. Muzyka o nieustalonych prawach '
                    'nie trafia do paczki.</p>' + cards(media, ('audio',)) + '<h3>Profile głosów</h3>') + table(vo.get('profiles') if isinstance(vo, dict) else vo, [('character', 'Postać'), ('profile', 'Voice profile'), ('lang', 'Język'),
                     ('unique_lines', 'Kwestie'), ('recordings', 'Nagrania'), ('variants', 'DRY/GAMEPLAY/CINEMATIC/POWER'), ('engine', 'TTS'), ('attempts', 'Próby'),
                     ('lufs', 'LUFS'), ('true_peak', 'True peak'), ('artifacts', 'Artefakty'), ('listen_status', 'Odsłuch')], 't_voice') \
        + ''.join(f'<h3>{t}</h3>' + table(vo.get(k) or [], [('id', 'ID'), ('name', 'Nazwa'), ('status', 'Status'), ('license', 'Licencja'), ('note', 'Uwagi')], 't_' + k)
                  for k, t in [('music', 'Muzyka'), ('sfx', 'SFX'), ('ambient', 'Ambient')] if isinstance(vo, dict))
    sec['gameplay'] = '<h2>Rozgrywka i systemy</h2>' + table(intel.get('gameplay') or [], [('feature', 'Funkcja'), ('status', 'Status'), ('how_to_run', 'Jak uruchomić'), ('evidence', 'Dowód')], 't_gp')
    sec['perf'] = '<h2>Wydajność</h2>' + table(perf, [('scene', 'Scena'), ('mode', 'Editor/Build'), ('resolution', 'Rozdz.'), ('units', 'Jednostki'), ('animated', 'Animowane'),
                     ('effects', 'Efekty'), ('duration_s', 'Czas s'), ('fps_avg', 'FPS śr.'), ('fps_median', 'FPS med.'), ('low1', '1% low'), ('frametime_ms', 'ms'),
                     ('cpu_ms', 'CPU ms'), ('gpu_ms', 'GPU ms'), ('ram_mb', 'RAM MB'), ('vram_mb', 'VRAM MB'), ('draw_calls', 'Draw calls'), ('batches', 'Batches'),
                     ('setpass', 'SetPass'), ('tris', 'Tris'), ('lights', 'Światła'), ('gc', 'GC'), ('load_s', 'Ładowanie s'), ('notes', 'Uwagi')], 't_perf', 'NOT RUN')
    gs = [dict(kind=k, outcome=o, n=n) for (k, o), n in sorted(gstat.items())]
    sec['prod'] = ('<h2>GPU, RAM i analityka produkcji</h2>' + svg_stack([(s, gpu_by[s]) for s in sorted(gpu_by)], gpu_kinds, 'Czas zadań GPU [min] wg sprintu i typu')
                   + table(gs, [('kind', 'Typ'), ('outcome', 'Wynik'), ('n', 'Liczba')], 't_gs')
                   + '<h3>Kolejki produkcyjne sprintu (checkpointy)</h3>' + table(queue, [('id', 'Asset'), ('event', 'Zdarzenie'), ('seconds', 's'), ('rc', 'rc'), ('ok', 'OK'),
                       ('attempt', 'Próba'), ('depth_ratio', 'Głębokość'), ('note', 'Uwagi'), ('decision', 'Decyzja')], 't_queue')
                   + '<h3>Wszystkie zadania GPU</h3>' + table(gpu, [('sprint', 'Sprint'), ('job_id', 'Zadanie'), ('kind', 'Typ'), ('model', 'Model'), ('seconds', 's'),
                       ('outcome', 'Wynik'), ('vram_peak_gb', 'VRAM peak GB'), ('commit_free_before_gb', 'Commit wolny GB'), ('temp_max_c', 'Temp max'), ('energy_wh', 'Wh')], 't_gpu')
                   + f'<p class="note">{esc((intel.get("production") or {}).get("analysis"))}</p>')
    sec['cost'] = ('<h2>Koszty (PLN)</h2><p><b>Hipotetyczna wartość tokenów wg cennika API ≠ faktyczne wydatki.</b> Faktyczny dodatkowy koszt API: '
                   f'{esc(costs.get("actual_additional_api_pln"))} PLN. Abonamenty: {esc(costs.get("subscriptions"))}.</p>'
                   + svg_bars(per_sprint, 'Hipotetyczny koszt sprintów [PLN]', 'PLN') + svg_line(cum, 'Koszt kumulatywny [PLN]', 'PLN')
                   + svg_stack([(s, tok[s]) for s in dict(per_sprint)], ['wejście', 'cache read', 'cache write', 'wyjście'], 'Tokeny wg sprintu i kategorii')
                   + svg_bars(sorted(by_agent.items(), key=lambda x: -x[1]), 'Podział wg wykonawcy [PLN]', 'PLN', color='#4fd1c5')
                   + svg_bars(sorted(by_model.items(), key=lambda x: -x[1]), 'Podział wg modelu [PLN]', 'PLN', color='#b28dff')
                   + table(rows, [('sprint', 'Sprint'), ('agent', 'Agent'), ('model', 'Model'), ('requests', 'Żądania'), ('sessions', 'Sesje'), ('input_uncached', 'Wejście'),
                                  ('cache_write_5m', 'Cache 5m'), ('cache_write_1h', 'Cache 1h'), ('cache_read', 'Cache read'), ('output', 'Wyjście'),
                                  ('hypothetical_pln', 'PLN hipot.'), ('cumulative_project_pln', 'PLN kum.')], 't_cost')
                   + '<h3>Źródła stawek i kursu</h3>' + f'<pre>{html.escape(json.dumps(costs.get("sources"), ensure_ascii=False, indent=1))[:4000]}</pre>'
                   + f'<p class="note">Koszt wg obszaru produkcji: {esc((intel.get("production") or {}).get("cost_by_area", NA))}</p>')
    tech = intel.get('tech') or {}
    sec['tech'] = ('<h2>Architektura i dług techniczny</h2>' + f'<p>{esc(tech.get("architecture"))}</p>'
                   + table(code['by_area'], [('area', 'Obszar'), ('files', 'Pliki'), ('lines', 'Linie')], 't_code')
                   + f'<p class="note">{html.escape(code["note"])} Plików śledzonych: {code["tracked_files"]}. {html.escape(code["agent_scripts_local"]["note"])}</p>'
                   + ''.join(f'<h3>{t}</h3>{bullets(tech.get(k))}' for k, t in [('systems', 'Najważniejsze systemy'), ('new_classes', 'Nowe i zmienione klasy / moduły'),
                             ('dependencies', 'Nowe zależności'), ('debt', 'Dług techniczny'), ('scalability', 'Skalowalność'), ('regression_risk', 'Ryzyko regresji'),
                             ('refactor', 'Do refaktoryzacji')]))
    qa = intel.get('qa') or {}
    sec['qa'] = ('<h2>QA i regresje</h2><h3>Automatyczne (tools/test-unity.ps1)</h3>' + table(tests['steps'], [('name', 'Krok'), ('status', 'Wynik'), ('evidence', 'Dowód'), ('utc', 'UTC')], 't_tsteps')
                 + '<h3>Testy szczegółowe</h3>' + table(qa.get('tests') or [], [('name', 'Nazwa'), ('system', 'System'), ('type', 'Rodzaj'), ('result', 'Wynik'),
                     ('duration', 'Czas'), ('requirement', 'Wymaganie'), ('importance', 'Znaczenie'), ('new', 'Nowy')], 't_qa')
                 + '<h3>Odbiór artystyczny i rozgrywka (oddzielnie od testów technicznych)</h3>' + bullets(qa.get('art_and_play'))
                 + '<h3>Nieobjęte testami</h3>' + bullets(qa.get('not_covered')) + '<h3>Regresje</h3>' + bullets(qa.get('regressions')))
    sec['risk'] = '<h2>Rejestr ryzyk</h2>' + table(intel.get('risks') or [], [('id', 'ID'), ('desc', 'Opis'), ('area', 'Obszar'), ('prob', 'P'), ('impact', 'Wpływ'),
                     ('priority', 'Priorytet'), ('status', 'Status'), ('consequences', 'Konsekwencje'), ('mitigation', 'Ograniczenie'), ('deps', 'Zależności')], 't_risk')
    lore = intel.get('lore') or {}
    lcols = [('id', 'ID'), ('name', 'Nazwa'), ('archetype', 'Archetyp'), ('affiliation', 'Przynależność'), ('role', 'Rola'), ('character', 'Charakter'),
             ('motivation', 'Motywacja'), ('look', 'Wygląd'), ('weapon', 'Broń'), ('voice', 'Głos'), ('production', 'Produkcja')]
    sec['lore'] = ('<h2>Świat, frakcje i lore</h2><h3>Zatwierdzone</h3>' + table(lore.get('approved') or [], lcols, 't_lore_a')
                   + '<h3>Propozycje (niezatwierdzone)</h3>' + table(lore.get('proposals') or [], lcols, 't_lore_p')
                   + '<h3>Frakcje, kultury, domeny, chronologia</h3>' + table(lore.get('world') or [], [('topic', 'Temat'), ('status', 'Status'), ('content', 'Treść')], 't_world'))
    sec['dec'] = '<h2>Rejestr decyzji</h2>' + table(intel.get('decisions') or [], [('id', 'ID'), ('date', 'Data'), ('sprint', 'Sprint'), ('desc', 'Opis'), ('author', 'Autor'),
                     ('status', 'Status'), ('why', 'Uzasadnienie'), ('alternatives', 'Alternatywy'), ('consequences', 'Konsekwencje'), ('systems', 'Systemy')], 't_dec')
    gq = intel.get('gd_questions') or []
    sec['gd'] = '<h2>Pytania do Game Directora</h2>' + (''.join(
        f'<div class="q"><h3>{html.escape(q.get("id", ""))} · {html.escape(q.get("problem", ""))}</h3>'
        + table(q.get('options') or [], [('id', 'Wariant'), ('desc', 'Opis'), ('pros', 'Zalety'), ('cons', 'Wady')], 't_gq_' + str(i))
        + '<fieldset class="gdq"><legend>Decyzja właściciela</legend>' + ''.join(
            f'<label><input type="radio" name="{html.escape(str(q.get("id")), quote=True)}" value="{html.escape(str(o.get("id")), quote=True)}"> '
            f'{html.escape(str(o.get("id")))}</label>' for o in (q.get('options') or []))
        + '<button type="button" class="clear">Pozostaw otwarte</button></fieldset>'
        + ''.join(f'<p><b>{t}:</b> {esc(q.get(k))}</p>' for k, t in [('impact_production', 'Wpływ na produkcję'), ('impact_gameplay', 'Wpływ na gameplay'),
                  ('impact_quality', 'Wpływ na jakość'), ('recommendation', 'Rekomendacja wykonawcy'), ('defer_consequence', 'Konsekwencje odłożenia')])
        + bullets(q.get('materials')) + '</div>' for i, q in enumerate(gq)) or f'<p class="na">{NA}</p>')
    ns = intel.get('next_sprint') or {}
    sec['next'] = '<h2>Propozycja następnego sprintu</h2>' + f'<p><b>{esc(ns.get("id"))}</b> {esc(ns.get("title"))}</p>' + ''.join(
        f'<h3>{t}</h3>{bullets(ns.get(k))}' for k, t in [('priorities', 'Priorytety'), ('backlog', 'Zaległości'), ('blockers', 'Blockery'), ('fixes', 'Najważniejsze poprawki'),
                                                        ('workflow', 'Usprawnienia workflow'), ('deps', 'Zależności'), ('deliverables', 'Deliverables'),
                                                        ('acceptance', 'Kryteria odbioru'), ('risks', 'Ryzyka')])

    # ---------- REPORT.html
    nav = ''.join(f'<a href="#{k}" data-tab="{k}">{i + 1}. {html.escape(t)}</a>' for i, (k, t) in enumerate(TABS))
    body = ''.join(f'<section id="{k}" class="tab">{sec.get(k, NA)}</section>' for k, _ in TABS)
    stage_banner = (f'<div class="stage">{html.escape(stage)} · raport pośredni: sprint {S} trwa, statusy i materiały mogą się jeszcze zmienić</div>'
                    if stage.upper() != 'FINAL' else '')
    panel = ('<button id="dbtn" type="button">Decyzje i oceny (<span id="ndec">0</span>)</button><aside id="dpan"><h3>Decyzje i oceny właściciela</h3>'
             '<p class="note">Werdykty z kart „Oceń”, decyzje kategorii i pytań GD. Zapis lokalny w przeglądarce; eksport JSON przekaż do rozmowy. '
             'Import do docs/DECISIONS.md wykonuje agent po potwierdzeniu właściciela.</p><label>Uwagi ogólne<textarea id="gnotes" rows="4"></textarea></label>'
             '<textarea id="payload" readonly rows="14"></textarea><p><button class="btn" id="dcopy" type="button">Kopiuj do rozmowy</button> '
             '<button class="btn" id="dsave" type="button">Pobierz JSON</button> <button class="btn" id="dclear" type="button">Wyczyść</button> '
             '<button class="btn" id="dclose" type="button">Zamknij</button></p><p id="dstat" class="note"></p></aside>')
    page = (f'<!DOCTYPE html><html lang="pl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">'
            f'<title>DUNGEON SOVEREIGN · {S} · Production Intelligence{" · " + html.escape(stage) if stage.upper() != "FINAL" else ""}</title>'
            f'<style>{PAGE_CSS}</style></head><body data-sprint="{S}" data-stage="{html.escape(stage, quote=True)}"><nav><h1>DUNGEON SOVEREIGN<br>'
            f'<small>{S} · Production Intelligence<br>{html.escape(stage)}</small></h1>{nav}</nav><main>{stage_banner}{body}</main>{panel}'
            f'<div id="lb"><img alt=""></div><script>{PAGE_JS}</script></body></html>')
    (pkg / 'REPORT.html').write_text(scrub(page), encoding='utf-8')

    # ---------- markdown documents 00..13
    def doc(name, title, content):
        (pkg / name).write_text(scrub(f'# {title} · {S}\n\n_Wygenerowano {now} przez tools/report_intel.py z danych projektu. Brak danych = {NA}, brak pomiaru = {NR}._\n\n' + content), encoding='utf-8')
    va = summ.get('vision_alignment') or {}
    def mlist(k):
        v = latest.get(k)
        return md_list(v) if isinstance(v, list) else f'{v or NA}\n'
    doc('00_WHATS_NEW.md', f'Co nowego · {cpid or NA}', f'Aktualizacja {now}; poprzedni checkpoint {latest.get("previous") or NA}. LATEST ONLY: stan bieżący, historia w repozytorium raportów.\n\n'
        + ''.join(f'## {t}\n{mlist(k)}\n' for k, t in [('done', 'Wykonano od poprzedniego checkpointu'), ('fixed', 'Naprawione błędy'), ('temporary', 'Tymczasowe (do wymiany)'), ('new_problems', 'Nowo wykryte problemy'),
                                                    ('regressions', 'Regresje i odrzucone próby'), ('owner_decisions', 'Wymaga decyzji właściciela')])
        + f'## Koszt ostatniego checkpointu\n{cp_cost_txt}. {latest.get("cost_note") or ""}\n\n## Następne zadania\n{mlist("next")}\n'
        + f'## Nowe modele, grafiki i nagrania ({len(newm)})\n' + ''.join(f'- [{m.get("title")}]({m.get("rel")}) — {m["cat"]}\n' for m in newm if m.get('rel')))
    doc('00_EXECUTIVE_SUMMARY.md', 'Aktualny stan projektu', f'## Stan bieżący\n{summ.get("state_after") or NA}\n\n## Wyniki testów\n'
        + md_table(tests['steps'], [('name', 'Krok'), ('status', 'Wynik'), ('evidence', 'Dowód')])
        + '\n## Otwarte zadania\n' + md_table([dict(id=r.get('id'), goal=r.get('goal'), status=r.get('status')) for r in open0], [('id', 'ID'), ('goal', 'Cel'), ('status', 'Status')])
        + f'\n## Decyzje wymagające akceptacji właściciela\n{md_list(latest.get("owner_decisions") or summ.get("owner_decisions_needed"))}\n'
        + f'## Zgodność z wizją\n{va.get("verdict", NA)}\n\n'
        + '## Odpowiedzi dla Game Directora\n' + md_table([dict(q=k, a=v) for k, v in (summ.get('director_answers') or {}).items()], [('q', 'Pytanie'), ('a', 'Odpowiedź')]))
    doc('01_SPRINT_REPORT.md', 'Sprint Requirements Traceability', md_table(req, [('id', 'ID'), ('goal', 'Cel'), ('priority', 'Priorytet'), ('status', 'Status'), ('work', 'Wykonane prace'),
        ('evidence', 'Dowody'), ('tests', 'Testy'), ('limits', 'Ograniczenia'), ('remaining', 'Pozostało'), ('deps', 'Zależności')]) + '\n## Commity\n' + md_table(commits, [('hash', 'Hash'), ('date', 'Data'), ('subject', 'Opis')]))
    doc('02_GLOBAL_PROJECT_STATUS.md', 'Global Project Status', 'Skala: ' + ', '.join(f'{k} {v}' for k, v in MATURITY.items()) + '\n\n' + md_table(ps, [('area', 'Obszar'), ('maturity_label', 'Dojrzałość'),
        ('works', 'Co działa'), ('placeholder', 'Placeholder'), ('improve', 'Do poprawy'), ('missing', 'Nie istnieje'), ('deps', 'Zależności'), ('next', 'Następny krok')]))
    doc('03_ROADMAP.md', 'Roadmap & Dependency Map', ''.join(f'## {t}\n{md_list(rm.get(k))}\n' for k, t in [('done', 'Zakończone'), ('current', 'W toku'), ('next', 'Najbliższe'),
        ('long_term', 'Długoterminowe'), ('critical_path', 'Ścieżka krytyczna'), ('parallel', 'Równolegle'), ('vertical_slice', 'Vertical slice'), ('full_game', 'Pełna gra'),
        ('optional', 'Opcjonalne'), ('future', 'Rozszerzenia')]) + md_table(rm.get('blocked_by') or [], [('task', 'Zadanie'), ('needs', 'Wymaga')]) + f'\n{rm.get("estimates_note", "")}\n')
    doc('04_GAME_VISION_ALIGNMENT.md', 'Game Vision Alignment', f'{va.get("verdict", NA)}\n\n## Zgodne\n{md_list(va.get("aligned"))}\n## Rozbieżności\n{md_list(va.get("gaps"))}')
    doc('05_ART_REVIEW.md', 'Art Production Report', md_table([dict(category=c, stage=s, n=n) for (c, s), n in sorted(stage_counts.items())], [('category', 'Kategoria'), ('stage', 'Etap'), ('n', 'Liczba')])
        + '\n## Karty assetów\n' + md_table(assets, [('id', 'ID'), ('category', 'Kategoria'), ('stage', 'Etap'), ('status', 'Status'), ('tris', 'Tris'), ('lods', 'LOD'), ('bones', 'Kości'),
        ('license', 'Licencja'), ('note', 'Uwagi')]) + '\n## Plansze porównawcze\n' + ''.join(f'### {c["board"]}\n![{c["board"]}]({c["rel"]})\n\nZgodne:\n{md_list(c.get("matches"))}\nBrakuje:\n{md_list(c.get("missing"))}\n' for c in comps)
        + f'\n## Media ({len(media)})\n' + ''.join(f'- [{m.get("title")}]({m.get("rel")}) — {m["cat"]}\n' for m in media if m.get('rel')))
    doc('06_GAMEPLAY_REPORT.md', 'Gameplay & System Demonstration', md_table(intel.get('gameplay') or [], [('feature', 'Funkcja'), ('status', 'Status'), ('how_to_run', 'Jak uruchomić'), ('evidence', 'Dowód')]))
    doc('07_PERFORMANCE_REPORT.md', 'Performance Report', md_table(perf, [('scene', 'Scena'), ('mode', 'Tryb'), ('resolution', 'Rozdz.'), ('units', 'Jedn.'), ('fps_avg', 'FPS'),
        ('frametime_ms', 'ms'), ('draw_calls', 'DC'), ('batches', 'Batches'), ('tris', 'Tris'), ('ram_mb', 'RAM'), ('vram_mb', 'VRAM'), ('notes', 'Uwagi')]) if perf else f'{NR}: brak pomiarów w intel/performance.json\n')
    doc('08_COST_REPORT.md', 'Cost Tracking & Project Economics', f'Hipotetyczna wartość tokenów ≠ faktyczne wydatki. Faktyczny dodatkowy koszt API: {costs.get("actual_additional_api_pln", NA)} PLN. '
        f'Kumulatywnie (hipot.): {costs.get("total_hypothetical_pln", NA)} PLN. Abonamenty: {costs.get("subscriptions", NA)}\n\n' + md_table([dict(sprint=k, pln=v, cum=c) for (k, v), (_, c) in zip(per_sprint, cum)],
        [('sprint', 'Sprint'), ('pln', 'PLN hipot.'), ('cum', 'PLN kum.')]) + '\n' + md_table(rows, [('sprint', 'Sprint'), ('agent', 'Agent'), ('model', 'Model'), ('requests', 'Żądania'),
        ('input_uncached', 'Wejście'), ('cache_read', 'Cache read'), ('cache_write_5m', 'Cache 5m'), ('cache_write_1h', 'Cache 1h'), ('output', 'Wyjście'), ('hypothetical_pln', 'PLN')])
        + f'\nKoszt wg obszaru: {(intel.get("production") or {}).get("cost_by_area", NA)}\n')
    doc('09_TECHNICAL_REPORT.md', 'Codebase & Technical Debt', f'{tech.get("architecture", NA)}\n\n' + md_table(code['by_area'], [('area', 'Obszar'), ('files', 'Pliki'), ('lines', 'Linie')])
        + f'\n{code["note"]}\n' + ''.join(f'## {t}\n{md_list(tech.get(k))}\n' for k, t in [('systems', 'Systemy'), ('new_classes', 'Nowe klasy/moduły'), ('dependencies', 'Zależności'),
        ('debt', 'Dług techniczny'), ('scalability', 'Skalowalność'), ('regression_risk', 'Ryzyko regresji'), ('refactor', 'Refaktoryzacja')]))
    doc('10_QA_REPORT.md', 'QA & Regression', md_table(tests['steps'], [('name', 'Krok'), ('status', 'Wynik'), ('evidence', 'Dowód')]) + '\n' + md_table(qa.get('tests') or [], [('name', 'Nazwa'),
        ('system', 'System'), ('type', 'Rodzaj'), ('result', 'Wynik'), ('requirement', 'Wymaganie')]) + f'\n## Odbiór artystyczny i rozgrywka\n{md_list(qa.get("art_and_play"))}\n## Nieobjęte testami\n{md_list(qa.get("not_covered"))}')
    doc('11_RISK_REGISTER.md', 'Project Risk Register', md_table(intel.get('risks') or [], [('id', 'ID'), ('desc', 'Opis'), ('area', 'Obszar'), ('prob', 'P'), ('impact', 'Wpływ'), ('priority', 'Priorytet'),
        ('status', 'Status'), ('mitigation', 'Ograniczenie')]))
    doc('12_DECISIONS.md', 'Decision Log', md_table(intel.get('decisions') or [], [('id', 'ID'), ('date', 'Data'), ('sprint', 'Sprint'), ('desc', 'Opis'), ('author', 'Autor'), ('status', 'Status'), ('why', 'Uzasadnienie')])
        + '\n## Pytania do Game Directora\n' + ''.join(f'### {q.get("id")} · {q.get("problem")}\n' + md_table(q.get('options') or [], [('id', 'Wariant'), ('desc', 'Opis'), ('pros', 'Zalety'), ('cons', 'Wady')])
        + f'\nRekomendacja: {q.get("recommendation", NA)}\nOdłożenie: {q.get("defer_consequence", NA)}\n\n' for q in gq))
    doc('14_OPEN_TASKS.md', 'Open Tasks & Blockers', md_table(open_rows, [('id', 'ID'), ('goal', 'Cel'), ('status', 'Status'), ('remaining', 'Pozostało'),
        ('deps', 'Zależności / blockery')]) + f'\n## Niewykonane (podsumowanie)\n{md_list(summ.get("not_done"))}\n## Blockery\n{md_list(blockers)}'
        + '\n## Kontrola spójności statusów\n' + (md_table(incons, cons_cols) if incons else 'Brak wykrytych sprzeczności (tools/consistency_check.py).\n'))
    doc('13_NEXT_SPRINT_PROPOSAL.md', 'Next Sprint Proposal', f'**{ns.get("id", NA)}** {ns.get("title", "")}\n\n' + ''.join(f'## {t}\n{md_list(ns.get(k))}\n' for k, t in [('priorities', 'Priorytety'),
        ('backlog', 'Zaległości'), ('blockers', 'Blockery'), ('fixes', 'Poprawki'), ('workflow', 'Workflow'), ('deps', 'Zależności'), ('deliverables', 'Deliverables'), ('acceptance', 'Kryteria odbioru'), ('risks', 'Ryzyka')]))

    # ---------- one entry page per section: Mr. Mak steps point here (the app encodes '#' in step paths)
    (pkg / 'sections').mkdir(exist_ok=True)
    for i, (k, t) in enumerate(TABS):
        (pkg / 'sections' / f'{i + 1:02d}_{k}.html').write_text(
            f'<!DOCTYPE html><html lang="pl"><head><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../REPORT.html#{k}">'
            f'<title>{S} · {html.escape(t)}</title></head><body style="background:#0e1016;color:#dfe3ee;font:14px system-ui">'
            f'<a style="color:#8fa6ff" href="../REPORT.html#{k}">{S} · {i + 1}. {html.escape(t)}</a></body></html>', encoding='utf-8')

    # ---------- package manifest (purpose + source for every file)
    purpose = {'sections': 'wejście do sekcji (karta Mr. Mak)', 'data': 'dane maszynowe', 'media': 'materiały wizualne/audio', 'tests': 'surowe wyniki testów', 'documentation': 'migawka dokumentacji'}
    files = []
    for f in sorted(pkg.rglob('*')):
        if f.is_file():
            rel = f.relative_to(pkg).as_posix()
            top = rel.split('/')[0]
            src = next((m.get('source') for m in media if m.get('rel') == rel), None)
            files.append(dict(path=rel, bytes=f.stat().st_size, purpose=purpose.get(top, 'raport / dokument'), source=src or 'tools/report_intel.py'))
    def _git(*a):
        try:
            return subprocess.check_output(['git', *a], cwd=ROOT, timeout=30, stderr=subprocess.DEVNULL).decode().strip()
        except Exception:
            return NA
    dirty = [l[3:] for l in _git('status', '--porcelain').splitlines() if l.strip()] if _git('rev-parse', 'HEAD') != NA else []
    git_meta = dict(production_commit=_git('rev-parse', 'HEAD'), production_commit_date=_git('log', '-1', '--format=%cI'),
                    production_commit_subject=_git('log', '-1', '--format=%s'), uncommitted_files=len(dirty),
                    note='raport zbudowany z tego commitu produkcyjnego; niezatwierdzone pliki to dane raportu albo cudze zmiany lokalne')
    wjson(pkg / 'PACKAGE_MANIFEST.json', dict(sprint=S, stage=stage, generated_utc=now, generator='tools/report_intel.py', git=git_meta,
                                              tests_source=(tsrc.relative_to(ROOT).as_posix() if tsrc else NR),
                                              sections=[dict(n=i + 1, id=k, title=t, entry=f'sections/{i + 1:02d}_{k}.html') for i, (k, t) in enumerate(TABS)],
                                              files=files))
    total = sum(x['bytes'] for x in files)
    print(f'REPORT_INTEL {S} [{stage}]: {len(files)} plików, {total / 1e6:.1f} MB -> {pkg.relative_to(ROOT)} ; historia reports/history/{S}.json')
    # ---------- Mr. Mak view (owner decision 11.12.2026): one page per checkpoint + global project overview, from the same data
    if not a.no_media:
        import report_mrmak
        st = {x['name']: x for x in tests['steps']}
        def _ev(n):
            return str((st.get(n) or {}).get('evidence') or '')
        em = re.search(r'(\d+) passed, (\d+) failed', _ev('tests-editmode'))
        pm = re.search(r'"total":(\d+),"passed":(\d+)', _ev('tests-playmode'))
        tsum = ' · '.join(x for x in [f'EditMode {em.group(1)}/{int(em.group(1)) + int(em.group(2))}' if em else '',
                                      f'PlayMode {pm.group(2)}/{pm.group(1)}' if pm else ''] if x)
        tstep = {x['name']: dict(status=x.get('status'), evidence=x.get('evidence')) for x in tests['steps']}
        cpc = [x for x in cpl if x.get('cp') == cpid]
        prev_c = (cp_prev or {}).get('commit', '').strip() if cp_prev else ''
        rng = f'{prev_c}..HEAD' if prev_c else '-n 6'
        commits_cp = [dict(hash=l.split('|', 1)[0], subject=l.split('|', 1)[1]) for l in git('log', '--pretty=%h|%s', *rng.split()).splitlines() if '|' in l]
        led = [json.loads(l) for l in (base / 'data' / 'meshy' / 'meshy_ledger.jsonl').read_text(encoding='utf-8').splitlines() if l.strip()] \
            if (base / 'data' / 'meshy' / 'meshy_ledger.jsonl').exists() else []
        bal = next((r.get('balance') for r in reversed(led) if r.get('op') == 'balance'), NA)
        pub = jload(ROOT / 'tools' / 'reports_repo.json', {}) or {}
        repo_url = f'https://github.com/{pub.get("repo", "Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS")}'
        mctx = dict(now=now, tests=dict(summary=tsum, steps=tstep), cp_cost=cp_cost, actual_api=costs.get('actual_additional_api_pln', 0),
                    total=costs.get('total_hypothetical_pln', 0), per_sprint=per_sprint, meshy_balance=bal, commits=commits_cp,
                    links={'Pełny raport techniczny sprintu (wszystkie dane)': '../tech/REPORT.html',
                           'GitHub Reports · LATEST': f'{repo_url}/blob/main/LATEST.md',
                           f'GitHub Release {S}-{cpid}': f'{repo_url}/releases/tag/{S}-{cpid}'})
        if cpid:
            report_mrmak.build_checkpoint(S, dict(latest, title=latest.get('title') or summ.get('title', '').split('·')[-1].strip()), mctx)
        report_mrmak.build_overview(S, intel, dict(mctx, cp_link=f'../{S}/{cpid}/index.html'))
        print(f'MR. MAK {S}: zakładka {S}-{cpid} (reports/{S}/mrmak/{cpid}) + panel projektu (reports/overview)')
    # ---------- the same package feeds Mr. Mak and the Game Director ZIP
    if a.publish or a.all:
        subprocess.run([sys.executable, str(ROOT / 'tools' / 'publish-workspace.py')], check=True)
    if a.zip or a.all:
        subprocess.run([sys.executable, str(ROOT / 'tools' / 'export-review.py'), S], check=True)
        # archive-level consistency (real ZIP contents, companion films, test age, commit id, links)
        try:
            sys.path.insert(0, str(ROOT / 'tools'))
            import consistency_check as cc
            pk = cc.check_package(S)
            (base / 'data' / 'consistency_package.json').write_text(json.dumps(dict(sprint=S, findings=pk), ensure_ascii=False, indent=1), encoding='utf-8')
            for f in pk:
                print(f"PACKAGE {f['severity']:5} {f['where']}: {f['message']} -> {f['fact']}")
            print(f'PACKAGE CONSISTENCY {S}: {sum(f["severity"] == "ERROR" for f in pk)} ERROR, {sum(f["severity"] == "WARN" for f in pk)} WARN')
        except Exception as e:
            print('WARN package consistency check failed:', e)
    if a.github:
        subprocess.run([sys.executable, str(ROOT / 'tools' / 'publish_review.py'), S, a.github], check=True)


if __name__ == '__main__':
    sys.exit(main())

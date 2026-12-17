"""Mr. Mak view of Production Intelligence (owner decision 11.12.2026, "MR. MAK - REDESIGN RAPORTOWANIA").

Not a second reporting system: tools/report_intel.py calls this module with the data it already collected
(intel/*.json, tests, costs, git) and this module only renders the visual pages Mr. Mak shows:

  reports/<S>/mrmak/<CP>/index.html   one page per checkpoint (max six sections, Technical Details collapsed),
                                      written once per checkpoint and kept; cp.json is the committed snapshot
  reports/<S>/mrmak/archive.html      every checkpoint of the sprint (older tabs are grouped here)
  reports/overview/index.html         Global Project Overview (LATEST ONLY, replaced at every checkpoint):
                                      roadmap, production state, open problems, visual model library, costs, Meshy

Images are real Unity renders (reports/catalog/renders, AgentScripts U09CAT.cs) and checkpoint evidence; nothing is invented
to fill a section: a section without content is not rendered.
"""
import datetime as dt
import html
import json
import re
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FFMPEG = shutil.which('ffmpeg')
STATUS_CLS = {'COMPLETE': 'ok', 'ACCEPT_TECH': 'ok', 'ACCEPT_ART': 'ok', 'PASS': 'ok', 'PARTIAL': 'warn', 'IN PROGRESS': 'info',
              'WORK IN PROGRESS': 'info', 'ART REVIEW REQUIRED': 'review', 'PLACEHOLDER': 'mute', 'TECHNICAL PLACEHOLDER': 'mute',
              'LEGACY': 'legacy', 'NOT STARTED': 'mute', 'BLOCKED': 'bad', 'FAILED': 'bad', 'FAIL': 'bad', 'FLAKY': 'warn'}
MATURITY = ['NOT STARTED', 'DESIGN ONLY', 'PROTOTYPE', 'FUNCTIONAL FOUNDATION', 'INTEGRATED SYSTEM', 'PRODUCTION READY', 'FINAL / OWNER ACCEPTED']
AREAS = {
    'Postacie': ['Rasy bazowe (ciała)', 'Bohaterowie modularni (wygląd)', 'Postacie UNIQUE_FIXED', 'Stwory CREATURE_VARIANTS', 'Ekwipunek (dane)'],
    'Świat': ['Kit środowiska nekropolii', 'Monumenty unikalne', 'Lokacje GD (sceny)', 'Oświetlenie i post-process', 'VFX', 'Nawigacja (NavMesh)'],
    'Animacje i dźwięk': ['Animacje humanoidalne', 'Animacje UNIQUE/stworów', 'Głosy i dubbing', 'Muzyka', 'SFX i ambient'],
    'Rozgrywka': ['Symulacja bohaterów MMO', 'Drużyny i raidy', 'AI walki', 'Threat / aggro i role', 'Bossowie i areny', 'Ekonomia łupów',
                  'Dungeon Architect (budowanie)', 'Pułapki i placeables', 'Jednostki lorda (moby)', 'Kamera strategiczna 2.5D', 'UI / HUD'],
}
CAT_ORDER = ['Bohater MMORPG', 'Boss / władca', 'Przywódca rasy', 'Władca krypty', 'Stwór / przeciwnik']
KEEP_TABS = 3   # newest checkpoint tabs in the sprint card; older ones only in archive.html

CSS = r'''
:root{--bg:#0d0f14;--pn:#151922;--pn2:#1b2130;--ln:#272e3e;--tx:#e4e7ef;--mu:#8e97ab;--ac:#9db0ff;--ok:#4fc28a;--warn:#e6b450;--bad:#ef6b6b;--info:#6fa8ff;--rev:#c78bff;--leg:#7d8597}
*{box-sizing:border-box}html{scroll-behavior:smooth}body{margin:0;font:15px/1.6 "Segoe UI",system-ui,sans-serif;background:var(--bg);color:var(--tx)}
a{color:var(--ac)}main{max-width:1320px;margin:0 auto;padding:28px 32px 80px}
header.hero{padding:30px 32px 22px;background:linear-gradient(135deg,#1a2135,#0d0f14 70%);border-bottom:1px solid var(--ln)}
header.hero .in{max-width:1320px;margin:0 auto}header.hero h1{margin:0;font-size:30px;font-weight:650;letter-spacing:.2px}
header.hero p{margin:6px 0 0;color:var(--mu)}nav.toc{display:flex;gap:8px;flex-wrap:wrap;margin-top:16px}
nav.toc a{padding:6px 14px;border:1px solid var(--ln);border-radius:20px;text-decoration:none;color:var(--tx);background:var(--pn);font-size:13px}
nav.toc a:hover{border-color:var(--ac)}section{margin-top:44px}h2{font-size:22px;margin:0 0 16px;font-weight:600}h3{font-size:16px;margin:22px 0 8px;color:#cfd5e4}
.kpis{display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:12px}.kpi{background:var(--pn);border:1px solid var(--ln);border-radius:12px;padding:14px 16px}
.kpi b{display:block;font-size:22px;font-weight:650}.kpi span{color:var(--mu);font-size:12.5px}
.lead{font-size:16.5px;color:#d5dae6;max-width:980px}.list{margin:0;padding-left:20px}.list li{margin:5px 0}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(280px,1fr));gap:18px}.grid.big{grid-template-columns:1fr}
.card{background:var(--pn);border:1px solid var(--ln);border-radius:14px;overflow:hidden;display:flex;flex-direction:column}
.card .im{background:#0a0c10;display:block;cursor:zoom-in}.card .im img{width:100%;display:block;aspect-ratio:3/4;object-fit:cover}
.grid.big .card .im img{aspect-ratio:auto;object-fit:initial}
.grid.big .card .bd{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,1fr);gap:0 24px}.grid.big .card .bd>*{grid-column:1}.grid.big .card .bd>.video,.grid.big .card .bd>.vcap{grid-column:2;grid-row:1/span 6}
.card .bd{padding:12px 15px 15px}.card h4{margin:0 0 4px;font-size:16px}.card p{margin:6px 0 0;color:#c3c9d6;font-size:13.5px}
.card .meta{color:var(--mu);font-size:12.5px}.card .iss{color:#e9c07a;font-size:12.5px;margin-top:8px}
.badge{display:inline-block;padding:2px 9px;border-radius:10px;font-size:11.5px;font-weight:600;letter-spacing:.3px;border:1px solid}
.badge.ok{color:var(--ok);border-color:#2b6b4d;background:#12261d}.badge.warn{color:var(--warn);border-color:#6e5624;background:#2a2312}
.badge.bad{color:var(--bad);border-color:#7a3333;background:#2b1515}.badge.info{color:var(--info);border-color:#2f4f80;background:#121d30}
.badge.review{color:var(--rev);border-color:#5b3d7d;background:#20162c}.badge.mute,.badge.legacy{color:var(--leg);border-color:#3a404d;background:#171a21}
.wide{width:100%;border-radius:12px;border:1px solid var(--ln);display:block;cursor:zoom-in;background:#0a0c10}
.ba{display:grid;grid-template-columns:1fr 1fr;gap:12px}.ba figure{margin:0}.ba figcaption{color:var(--mu);font-size:12.5px;margin-top:4px}
.box{background:var(--pn);border:1px solid var(--ln);border-radius:14px;padding:16px 20px}.box.hl{border-color:#5b3d7d;background:#191424}
.cols{display:grid;grid-template-columns:repeat(auto-fit,minmax(300px,1fr));gap:16px}
.prog{margin:10px 0}.prog .t{display:flex;justify-content:space-between;font-size:13.5px}.bar{height:8px;background:#232a39;border-radius:5px;overflow:hidden;margin-top:4px}
.bar i{display:block;height:100%;background:linear-gradient(90deg,#6f8cff,#9db0ff)}.bar.m i{background:linear-gradient(90deg,#3f8f6b,#4fc28a)}
.video{position:relative;display:block;border-radius:12px;overflow:hidden;border:1px solid var(--ln)}.video img{width:100%;display:block}
.video:after{content:"▶";position:absolute;left:50%;top:50%;transform:translate(-50%,-50%);width:74px;height:74px;border-radius:50%;background:rgba(10,12,18,.72);
color:#fff;font-size:30px;display:flex;align-items:center;justify-content:center;border:2px solid rgba(255,255,255,.6)}
details.tech{margin-top:44px;background:var(--pn);border:1px solid var(--ln);border-radius:14px;padding:4px 20px}
details.tech summary{cursor:pointer;padding:12px 0;font-weight:600;font-size:17px}table{border-collapse:collapse;width:100%;font-size:13px;margin:8px 0 16px}
th,td{border-bottom:1px solid var(--ln);padding:6px 8px;text-align:left;vertical-align:top}th{color:var(--mu);font-weight:600}
.chips{display:flex;flex-wrap:wrap;gap:8px}.chip{padding:5px 12px;border-radius:16px;background:var(--pn2);border:1px solid var(--ln);font-size:13px}
.chip.cur{border-color:var(--ac);color:var(--ac)}.chip.done{color:var(--mu)}.filters{display:flex;gap:8px;flex-wrap:wrap;margin:0 0 14px}
.filters button{background:var(--pn);color:var(--tx);border:1px solid var(--ln);border-radius:16px;padding:5px 13px;cursor:pointer;font:inherit;font-size:13px}
.filters button.on{border-color:var(--ac);color:var(--ac)}
#lb{position:fixed;inset:0;background:rgba(5,6,9,.94);display:none;z-index:50;align-items:center;justify-content:center;flex-direction:column}
#lb.on{display:flex}#lb img{max-width:94vw;max-height:84vh;border-radius:8px}#lb .cap{color:#cfd5e4;margin-top:10px;font-size:14px}
#lb .x,#lb .pv,#lb .nx{position:absolute;color:#fff;font-size:34px;cursor:pointer;user-select:none;padding:10px 18px}#lb .x{top:10px;right:16px}
#lb .pv{left:10px;top:50%}#lb .nx{right:10px;top:50%}
#md{position:fixed;inset:0;background:rgba(5,6,9,.9);display:none;z-index:40;overflow:auto}#md.on{display:block}
#md .in{max-width:1200px;margin:30px auto;background:var(--pn);border:1px solid var(--ln);border-radius:16px;padding:22px 26px}
#md .views{display:grid;grid-template-columns:repeat(4,1fr);gap:10px}#md .views img{width:100%;border-radius:10px;cursor:zoom-in;background:#0a0c10}
#md .close{float:right;cursor:pointer;font-size:26px;color:var(--mu)}.muted{color:var(--mu)}.small{font-size:12.5px}
@media(max-width:800px){.ba{grid-template-columns:1fr}#md .views{grid-template-columns:repeat(2,1fr)}}
'''
JS = r'''
(()=>{const lb=document.getElementById('lb');if(!lb)return;const im=lb.querySelector('img'),cap=lb.querySelector('.cap');let set=[],i=0;
function show(){im.src=set[i].dataset.full||set[i].src;cap.textContent=set[i].alt||'';lb.classList.add('on')}
document.addEventListener('click',e=>{const t=e.target.closest('img.zoom');if(t){const g=t.dataset.group;set=[...document.querySelectorAll('img.zoom')].filter(x=>!g||x.dataset.group===g);
i=set.indexOf(t);show();e.preventDefault();return}
const c=e.target.closest('[data-item]');if(c){openItem(c.dataset.item);return}});
lb.querySelector('.x').onclick=()=>lb.classList.remove('on');lb.querySelector('.pv').onclick=()=>{i=(i-1+set.length)%set.length;show()};
lb.querySelector('.nx').onclick=()=>{i=(i+1)%set.length;show()};lb.addEventListener('click',e=>{if(e.target===lb)lb.classList.remove('on')});
document.addEventListener('keydown',e=>{if(!lb.classList.contains('on'))return;if(e.key==='Escape')lb.classList.remove('on');if(e.key==='ArrowLeft')lb.querySelector('.pv').click();if(e.key==='ArrowRight')lb.querySelector('.nx').click()});
const md=document.getElementById('md');function openItem(id){const t=document.getElementById('it-'+id);if(!md||!t)return;md.querySelector('.body').innerHTML=t.innerHTML;md.classList.add('on')}
if(md){md.addEventListener('click',e=>{if(e.target===md||e.target.classList.contains('close'))md.classList.remove('on')})}
document.querySelectorAll('.filters').forEach(f=>f.addEventListener('click',e=>{const b=e.target.closest('button');if(!b)return;f.querySelectorAll('button').forEach(x=>x.classList.toggle('on',x===b));
const k=b.dataset.f;document.querySelectorAll(f.dataset.target+' .card').forEach(c=>{c.style.display=(!k||c.dataset.cat===k||c.dataset.st===k)?'':'none'})}))})();
'''


def esc(v):
    return html.escape('' if v is None else str(v))


def badge(status):
    s = str(status or '').upper()
    return f'<span class="badge {STATUS_CLS.get(s, "mute")}">{esc(status)}</span>' if status else ''


def jload(p, d=None):
    try:
        return json.loads(Path(p).read_text(encoding='utf-8-sig'))
    except Exception:
        return d


def page(title, header_html, body, modal=False):
    return (f'<!DOCTYPE html><html lang="pl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">'
            f'<title>{esc(title)}</title><style>{CSS}</style></head><body>{header_html}<main>{body}</main>'
            '<div id="lb"><span class="x">×</span><span class="pv">‹</span><span class="nx">›</span><img alt=""><div class="cap"></div></div>'
            + ('<div id="md"><div class="in"><span class="close">×</span><div class="body"></div></div></div>' if modal else '')
            + f'<script>{JS}</script></body></html>')


def bullets(items):
    items = [x for x in (items or []) if x]
    return '<ul class="list">' + ''.join(f'<li>{esc(x)}</li>' for x in items) + '</ul>' if items else ''


class Media:
    """Copy evidence into a page folder: images -> JPEG (max width), videos -> mp4 + poster frame. Paths in pages stay relative."""

    def __init__(self, out_dir: Path):
        self.dir = out_dir / 'media'
        self.dir.mkdir(parents=True, exist_ok=True)
        self.used = set()

    def _name(self, src: Path, suffix):
        n = re.sub(r'[^A-Za-z0-9_.-]+', '_', src.stem)[:80] + suffix
        self.used.add(n)
        return n

    def image(self, rel, maxw=1800, name=None, q=86):
        from PIL import Image
        src = (ROOT / rel) if not Path(rel).is_absolute() else Path(rel)
        if not src.is_file():
            return None
        n = name or self._name(src, '.jpg')
        dst = self.dir / n
        if not dst.exists() or dst.stat().st_mtime < src.stat().st_mtime:
            im = Image.open(src).convert('RGB')
            if im.width > maxw:
                im = im.resize((maxw, round(im.height * maxw / im.width)), Image.LANCZOS)
            im.save(dst, quality=q, optimize=True)
        self.used.add(n)
        return 'media/' + n

    def video(self, rel):
        src = ROOT / rel
        if not src.is_file():
            return None, None
        n = self._name(src, '.mp4')
        if not (self.dir / n).exists() or (self.dir / n).stat().st_size != src.stat().st_size:
            shutil.copy2(src, self.dir / n)
        poster = self._name(src, '_poster.jpg')
        if FFMPEG and not (self.dir / poster).exists():
            subprocess.run([FFMPEG, '-y', '-loglevel', 'error', '-ss', '3', '-i', str(src), '-frames:v', '1', '-vf', 'scale=1280:-2',
                            str(self.dir / poster)], check=False)
        return 'media/' + n, ('media/' + poster if (self.dir / poster).exists() else None)

    def prune(self):
        for f in self.dir.iterdir():
            if f.name not in self.used:
                f.unlink()


def video_block(m, rel, title):
    v, poster = m.video(rel)
    if not v:
        return ''
    inner = f'<img src="{poster}" alt="{esc(title)}">' if poster else f'<div class="box">{esc(title)}</div>'
    return f'<a class="video" href="{v}" target="_blank" title="{esc(title)} · kliknij, aby odtworzyć">{inner}</a>'


# ------------------------------------------------------------------ checkpoint page
def build_checkpoint(S, latest, ctx):
    """One Mr. Mak tab per checkpoint. ctx: tests, cost dict, commits, links, now. Returns the folder."""
    cp = latest.get('checkpoint')
    out = ROOT / 'reports' / S / 'mrmak' / cp
    out.mkdir(parents=True, exist_ok=True)
    m = Media(out)
    secs = []
    t = ctx.get('tests') or {}
    kp = [('Checkpoint', f'{S}-{cp}'), ('Data', latest.get('date') or ctx['now'][:10])]
    if t.get('summary'):
        kp.append(('Testy', t['summary']))
    if ctx.get('cp_cost') is not None:
        kp.append(('Koszt checkpointu', f'{ctx["cp_cost"]:,.2f} PLN'.replace(',', ' ')))
    kp.append(('Faktyczny koszt API', f'{ctx.get("actual_api", 0):,.2f} PLN'))
    if latest.get('meshy'):
        kp.append(('Meshy', latest['meshy']))
    prog = ''.join(f'<div class="prog"><div class="t"><span>{esc(p["task"])}</span><span>{badge(p.get("status"))} {int(p.get("pct", 0))}%</span></div>'
                   f'<div class="bar"><i style="width:{int(p.get("pct", 0))}%"></i></div></div>' for p in latest.get('progress') or [])
    secs.append(('overview', 'Overview',
                 (f'<p class="lead">{esc(latest.get("goal"))}</p>' if latest.get('goal') else '')
                 + '<div class="kpis">' + ''.join(f'<div class="kpi"><b>{esc(v)}</b><span>{esc(k)}</span></div>' for k, v in kp) + '</div>'
                 + (f'<h3>Najważniejsze osiągnięcia</h3>{bullets(latest.get("highlights") or latest.get("done"))}')
                 + (f'<h3>Postęp najważniejszych zadań</h3>{prog}' if prog else '')))
    # New Content: cards with large renders / videos
    cards = []
    for i, c in enumerate(latest.get('content') or []):
        imgs = [m.image(p) for p in c.get('images') or []]
        imgs = [x for x in imgs if x]
        vid = video_block(m, c['video'], c.get('video_title') or c['title']) if c.get('video') else ''
        first = f'<a class="im"><img class="zoom" data-group="c{i}" src="{imgs[0]}" alt="{esc(c["title"])}"></a>' if imgs else ''
        more = ''.join(f'<img class="zoom" data-group="c{i}" src="{x}" alt="{esc(c["title"])}" style="width:23%;margin:1%;border-radius:6px;cursor:zoom-in">' for x in imgs[1:])
        cards.append(f'<div class="card">{first}<div class="bd"><h4>{esc(c["title"])} {badge(c.get("status"))}</h4><p>{esc(c.get("desc"))}</p>'
                     + (f'<div class="iss">{esc(c["issues"])}</div>' if c.get('issues') else '') + (f'<div>{more}</div>' if more else '') + f'{vid}</div></div>')
    if cards:
        secs.append(('content', 'New Content', f'<div class="grid big">{"".join(cards)}</div>'))
    # Improvements: BEFORE/AFTER pairs or single boards + fixed list
    imp = []
    for i, c in enumerate(latest.get('improvements') or []):
        if c.get('before') and c.get('after'):
            b, a = m.image(c['before']), m.image(c['after'])
            pair = (f'<div class="ba"><figure><img class="wide zoom" data-group="i{i}" src="{b}" alt="BEFORE · {esc(c["title"])}"><figcaption>BEFORE</figcaption></figure>'
                    f'<figure><img class="wide zoom" data-group="i{i}" src="{a}" alt="AFTER · {esc(c["title"])}"><figcaption>AFTER</figcaption></figure></div>') if b and a else ''
        else:
            ims = [m.image(p) for p in c.get('images') or []]
            pair = ''.join(f'<img class="wide zoom" data-group="i{i}" src="{x}" alt="{esc(c["title"])}" style="margin-top:8px">' for x in ims if x)
        imp.append(f'<h3>{esc(c["title"])} {badge(c.get("status"))}</h3><p class="muted">{esc(c.get("desc"))}</p>{pair}')
    if latest.get('fixed'):
        imp.append(f'<h3>Naprawione błędy</h3>{bullets(latest["fixed"])}')
    if imp:
        secs.append(('improvements', 'Improvements', ''.join(imp)))
    gp = []
    for c in latest.get('gameplay') or []:
        gp.append(f'<h3>{esc(c["title"])} {badge(c.get("status"))}</h3><p class="muted">{esc(c.get("desc"))}</p>'
                  + (video_block(m, c['video'], c['title']) if c.get('video') else '')
                  + ''.join(f'<img class="wide zoom" src="{x}" alt="{esc(c["title"])}">' for x in [m.image(p) for p in c.get('images') or []] if x))
    if gp:
        secs.append(('gameplay', 'Gameplay', ''.join(gp)))
    rv = ''
    if latest.get('owner_decisions'):
        rv += f'<div class="box hl"><h3 style="margin-top:0">Do oceny właściciela</h3>{bullets(latest["owner_decisions"])}</div>'
    probs = (latest.get('new_problems') or []) + (latest.get('temporary') or [])
    if probs:
        rv += f'<div class="cols" style="margin-top:16px"><div class="box"><h3 style="margin-top:0">Znane problemy</h3>{bullets(latest.get("new_problems"))}</div>' \
              f'<div class="box"><h3 style="margin-top:0">Tymczasowe (do wymiany)</h3>{bullets(latest.get("temporary"))}</div></div>'
    if latest.get('next'):
        rv += f'<h3>Kolejne zadania</h3>{bullets(latest["next"])}'
    if rv:
        secs.append(('review', 'Review & Next Steps', rv))
    # Technical Details (collapsed)
    tech = ''
    if t.get('steps'):
        tech += '<h3>Testy</h3><table><tr><th>Krok</th><th>Wynik</th><th>Szczegóły</th></tr>' + ''.join(
            f'<tr><td>{esc(k)}</td><td>{badge(v.get("status"))}</td><td>{esc(v.get("evidence"))}</td></tr>' for k, v in t['steps'].items()) + '</table>'
    if latest.get('tests_note'):
        tech += f'<p class="small">{esc(latest["tests_note"])}</p>'
    if ctx.get('commits'):
        tech += '<h3>Commity</h3><table><tr><th>Hash</th><th>Opis</th></tr>' + ''.join(
            f'<tr><td><code>{esc(c["hash"])}</code></td><td>{esc(c["subject"])}</td></tr>' for c in ctx['commits']) + '</table>'
    if latest.get('cost_note'):
        tech += f'<h3>Koszty</h3><p>{esc(latest["cost_note"])}</p>'
    if latest.get('tech'):
        tech += f'<h3>Dane techniczne</h3>{bullets(latest["tech"])}'
    links = ctx.get('links') or {}
    if links:
        tech += '<h3>Źródła i pełne dane</h3><ul class="list">' + ''.join(f'<li><a href="{esc(u)}" target="_blank">{esc(n)}</a></li>' for n, u in links.items()) + '</ul>'
    nav = ''.join(f'<a href="#{k}">{esc(t_)}</a>' for k, t_, _ in secs) + ('<a href="#tech">Technical Details</a>' if tech else '')
    head = (f'<header class="hero"><div class="in"><h1>{esc(S)}-{esc(cp)} · {esc(latest.get("title") or "")}</h1>'
            f'<p>{esc(latest.get("date") or "")} · checkpoint {esc(cp)} (poprzedni {esc(latest.get("previous") or "—")}) · ten raport pokazuje wyłącznie zmiany tego checkpointu</p>'
            f'<nav class="toc">{nav}</nav></div></header>')
    body = ''.join(f'<section id="{k}"><h2>{esc(t_)}</h2>{h}</section>' for k, t_, h in secs)
    if tech:
        body += f'<details class="tech" id="tech"><summary>Technical Details</summary>{tech}</details>'
    (out / 'index.html').write_text(page(f'{S}-{cp}', head, body), encoding='utf-8')
    m.prune()
    snap = dict(sprint=S, checkpoint=cp, generated_utc=ctx['now'], title=latest.get('title'), date=latest.get('date'), goal=latest.get('goal'),
                sections=[k for k, _, _ in secs] + (['tech'] if tech else []), tests=t.get('summary'), cp_cost_pln=ctx.get('cp_cost'),
                commits=ctx.get('commits'), latest=latest)
    (out / 'cp.json').write_text(json.dumps(snap, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    build_archive(S)
    return out


def build_archive(S):
    base = ROOT / 'reports' / S / 'mrmak'
    cps = sorted([d for d in base.iterdir() if d.is_dir() and (d / 'cp.json').is_file()], key=lambda d: d.name, reverse=True)
    rows = []
    for d in cps:
        c = jload(d / 'cp.json', {}) or {}
        hl = (c.get('latest') or {}).get('highlights') or (c.get('latest') or {}).get('done') or []
        rows.append(f'<div class="card"><div class="bd"><h4><a href="{d.name}/index.html">{esc(S)}-{esc(d.name)}</a></h4>'
                    f'<div class="meta">{esc(c.get("date"))} · {esc(c.get("title") or "")}</div>{bullets(hl[:4])}</div></div>')
    head = (f'<header class="hero"><div class="in"><h1>{esc(S)} · archiwum checkpointów</h1><p>Każdy checkpoint ma własną stronę. '
            f'Mr. Mak pokazuje {KEEP_TABS} najnowsze jako zakładki; starsze są tutaj. Checkpointy sprzed nowego standardu (do CP023): historia w repozytorium raportów.</p></div></header>')
    (base / 'archive.html').write_text(page(f'{S} · archiwum', head, f'<div class="grid">{"".join(rows)}</div>'), encoding='utf-8')
    return [d.name for d in cps]


# ------------------------------------------------------------------ global overview
def build_overview(S, intel, ctx):
    out = ROOT / 'reports' / 'overview'
    out.mkdir(parents=True, exist_ok=True)
    m = Media(out)
    latest = intel.get('latest') or {}
    cp = latest.get('checkpoint')
    t = ctx.get('tests') or {}
    meta = jload(ROOT / 'reports' / 'catalog' / 'catalog_meta.json', {}) or {}
    tech = jload(ROOT / 'reports' / 'catalog' / 'renders' / 'tech.json', {}) or {}
    items = meta.get('items') or []
    counts = {}
    for it in items:
        counts[it['status']] = counts.get(it['status'], 0) + 1
    kp = [('Sprint', f'{S} · w toku'), ('Checkpoint', cp or '—'), ('Testy', t.get('summary') or 'NOT RUN'),
          ('Koszt projektu (hipotetyczny)', f'{ctx.get("total", 0):,.2f} PLN'.replace(',', ' ')), ('Faktyczny koszt API', f'{ctx.get("actual_api", 0):,.2f} PLN'),
          ('Meshy · saldo kredytów', ctx.get('meshy_balance', 'NOT AVAILABLE')), ('Modele w bibliotece', len(items))]
    rm = intel.get('roadmap') or {}
    road = ('<div class="chips">' + ''.join(f'<span class="chip done">✓ {esc(x)}</span>' for x in rm.get('done') or [])
            + ''.join(f'<span class="chip cur">● {esc(x)}</span>' for x in rm.get('current') or [])
            + ''.join(f'<span class="chip">{esc(x)}</span>' for x in rm.get('next') or []) + '</div>'
            + (f'<p class="small muted" style="margin-top:10px">Dalej: {esc(" · ".join(rm.get("long_term") or []))}</p>' if rm.get('long_term') else ''))
    ps = {r.get('area'): r for r in intel.get('project_status') or []}
    state = ''
    for grp, areas in AREAS.items():
        rows = ''
        for a in areas:
            r = ps.get(a)
            if not r:
                continue
            mt = int(r.get('maturity') or 0)
            rows += (f'<div class="prog"><div class="t"><span>{esc(a)}</span><span class="muted small">{mt}/6 · {MATURITY[mt]}</span></div>'
                     f'<div class="bar m"><i style="width:{mt / 6 * 100:.0f}%"></i></div>'
                     + (f'<div class="small muted">dalej: {esc(r.get("next"))}</div>' if r.get('next') and r.get('next') != '—' else '') + '</div>')
        state += f'<div class="box"><h3 style="margin-top:0">{esc(grp)}</h3>{rows}</div>'
    risks = [r for r in intel.get('risks') or [] if r.get('priority') == 'P0' and r.get('status') not in ('zamknięte', 'closed')]
    probs = [f'{r.get("desc")} — {r.get("mitigation")}' for r in risks] + list(latest.get('new_problems') or [])
    # visual library (CP051: canonical registry - main grid = in game, candidates and models awaiting an art decision;
    # legacy / archive / purge candidates only in a collapsed archive block, never as the source of current production)
    MAIN = ('ACTIVE_PRODUCTION', 'CURRENT_CANDIDATE', 'ART_REVIEW_REQUIRED')
    RLBL = {'ACTIVE_PRODUCTION': 'W GRZE', 'CURRENT_CANDIDATE': 'KANDYDAT', 'ART_REVIEW_REQUIRED': 'CZEKA NA ACCEPT_ART',
            'LEGACY_REFERENCE_ONLY': 'LEGACY · tylko referencja', 'ARCHIVE_ONLY': 'ARCHIWUM', 'PURGE_CANDIDATE': 'DO USUNIĘCIA'}
    def reg(it):
        return it.get('registry') or ('LEGACY_REFERENCE_ONLY' if it['status'] == 'LEGACY' else 'CURRENT_CANDIDATE')
    main_items = [i for i in items if reg(i) in MAIN]
    arch_items = [i for i in items if reg(i) not in MAIN]
    cats = [c for c in CAT_ORDER if any(i['category'] == c for i in main_items)]
    filt = ('<div class="filters" data-target="#lib"><button class="on" data-f="">Wszystkie</button>'
            + ''.join(f'<button data-f="{esc(c)}">{esc(c)}</button>' for c in cats)
            + ''.join(f'<button data-f="{esc(RLBL[s])}">{esc(RLBL[s])}</button>' for s in MAIN if any(reg(i) == s for i in main_items)) + '</div>')
    cards, tmpl, acards = [], [], []
    order = {c: i for i, c in enumerate(CAT_ORDER)}
    srank = {'ACTIVE_PRODUCTION': 0, 'ART_REVIEW_REQUIRED': 1, 'CURRENT_CANDIDATE': 2}
    for it in sorted(items, key=lambda x: (order.get(x['category'], 9), srank.get(reg(x), 5), x['id'])):
        rid = it['id']
        main = reg(it) in MAIN
        rd = ROOT / 'reports' / 'catalog' / 'renders' / rid
        views = {v: m.image(rd / f'{v}.png', maxw=900, name=f'{rid}_{v}.jpg', q=84) for v in ('front', 'q3', 'side', 'back') if (rd / f'{v}.png').is_file()}
        thumb = m.image(rd / 'q3.png', maxw=480 if main else 240, name=f'{rid}_card.jpg', q=82) if (rd / 'q3.png').is_file() else None
        tk = tech.get(rid) or {}
        vid = video_block(m, it['video'], f'Film · {it["name"]}') if it.get('video') else ''
        card = (f'<div class="card" data-cat="{esc(it["category"])}" data-st="{esc(RLBL.get(reg(it), ""))}">'
                + (f'<a class="im" data-item="{esc(rid)}"><img src="{thumb}" alt="{esc(it["name"])}" loading="lazy"></a>' if thumb else '')
                + f'<div class="bd" data-item="{esc(rid)}" style="cursor:pointer"><h4>{esc(it["name"])}</h4><div class="meta">{esc(it["category"])} · {esc(it["function"])} · {esc(it["version"])}</div>'
                f'<div style="margin-top:6px">{badge(RLBL.get(reg(it), reg(it)))} {badge(it["status"])}</div><p>{esc(it["desc"])}</p>'
                + (f'<div class="iss">⚠ {esc(it["issues"])}</div>' if it.get('issues') else '') + '</div></div>')
        (cards if main else acards).append(card)
        trows = ''.join(f'<tr><th>{esc(k)}</th><td>{esc(v)}</td></tr>' for k, v in [
            ('ID', rid), ('Rejestr', RLBL.get(reg(it))), ('Wysokość wizualna', f'{tk["height_visual_m"]} m' if 'height_visual_m' in tk else None), ('Trójkąty (widoczne)', tk.get('tris')),
            ('Kości', tk.get('bones')), ('Materiały', tk.get('materials')), ('Części modularne', tk.get('modular_pieces') or None),
            ('Prefab', tk.get('prefab')), ('Poza renderu', tk.get('pose'))] if v not in (None, ''))
        tmpl.append(f'<template id="it-{esc(rid)}"><h2>{esc(it["name"])} {badge(RLBL.get(reg(it), ""))}</h2><p class="muted">{esc(it["category"])} · {esc(it["function"])} · {esc(it["version"])}</p>'
                    f'<div class="views">' + ''.join(f'<figure style="margin:0"><img class="zoom" data-group="v-{esc(rid)}" src="{v}" alt="{esc(it["name"])} · {n}"><figcaption class="small muted">{n}</figcaption></figure>'
                                                   for n, v in [('przód', views.get('front')), ('3/4', views.get('q3')), ('bok', views.get('side')), ('tył', views.get('back'))] if v)
                    + f'</div><p>{esc(it["desc"])}</p>' + (f'<p class="iss">⚠ {esc(it["issues"])}</p>' if it.get('issues') else '') + vid
                    + f'<table>{trows}</table></template>')
    # canonical registry: one row per character (in game / candidate / in development / awaiting ACCEPT_ART)
    rrows = ''
    for c in meta.get('characters') or []:
        a = c.get('active') or {}
        cand = [x for x in c.get('candidates') or []]
        dev = [x['asset_id'] for x in cand if x.get('owner', '').startswith('CLAUDE') or x.get('owner', '').startswith('CODEX')]
        wait = [x['asset_id'] for x in cand if x.get('status') == 'ART_REVIEW_REQUIRED']
        old = [f'{x["asset_id"]} ({RLBL.get(x.get("status"), x.get("status"))})' for x in c.get('superseded') or []]
        rrows += (f'<tr><th>{esc(c["name"])}<div class="small muted">{esc(c.get("role", ""))}</div></th><td><b>{esc(a.get("asset_id", "—"))}</b><div class="small muted">{esc(a.get("prefab") or "")}</div></td>'
                  f'<td>{esc(", ".join(x["asset_id"] for x in cand) or "—")}</td><td>{esc(", ".join(wait) or "—")}</td>'
                  f'<td class="small muted">{esc("; ".join(old) or "—")}</td></tr>'
                  + (f'<tr><td></td><td colspan="4" class="small">⚠ {esc(a.get("note"))}</td></tr>' if 'NIEZGODNO' in (a.get('note') or '') else ''))
    regtab = (f'<h3>Rejestr kanoniczny postaci (jeden model produkcyjny na postać)</h3><table><tr><th>Postać</th><th>W grze</th><th>Kandydaci</th><th>Czeka na ACCEPT_ART</th><th>Zastąpione</th></tr>{rrows}</table>'
              if rrows else '')
    lib = (f'<p class="muted">Rzeczywiste rendery Unity (Play Mode, idle, to samo światło i kamera dla wszystkich). Główna biblioteka pokazuje tylko modele w grze, kandydatów i modele czekające na decyzję właściciela. '
           f'Kliknij kartę: przód, bok, tył, 3/4 i dane techniczne. ACCEPT_ART nadaje wyłącznie właściciel.</p>{regtab}{filt}<div class="grid" id="lib">{"".join(cards)}</div>'
           + (f'<details style="margin-top:14px"><summary>Archiwum modeli: legacy i zastąpione ({len(arch_items)}) – nie są źródłem bieżącej produkcji</summary><div class="grid">{"".join(acards)}</div></details>' if acards else '')
           + "".join(tmpl))
    costs = ''
    if ctx.get('per_sprint'):
        mx = max(v for _, v in ctx['per_sprint']) or 1
        costs = ''.join(f'<div class="prog"><div class="t"><span>{esc(k)}</span><span class="muted small">{v:,.2f} PLN</span></div><div class="bar"><i style="width:{v / mx * 100:.0f}%"></i></div></div>'
                        for k, v in ctx['per_sprint'])
    secs = [('status', 'Stan projektu', '<div class="kpis">' + ''.join(f'<div class="kpi"><b>{esc(v)}</b><span>{esc(k)}</span></div>' for k, v in kp) + '</div>'
             + (f'<p class="lead" style="margin-top:16px">Ostatni checkpoint: <a href="{esc(ctx.get("cp_link", "#"))}">{esc(S)}-{esc(cp)}</a> — {esc(latest.get("goal") or "")}</p>' if cp else '')),
            ('roadmap', 'Roadmapa', road),
            ('production', 'Stan produkcji', f'<p class="muted small">Dojrzałość obszarów w skali 0–6 (bez procentów): 0 brak · 2 prototyp · 3 fundament · 4 zintegrowany system · 5 gotowy do produkcji · 6 zaakceptowany przez właściciela.</p><div class="cols">{state}</div>'),
            ('problems', 'Najważniejsze otwarte problemy', bullets(probs[:10])),
            ('library', 'Biblioteka modeli', lib),
            ('costs', 'Koszty', f'<p class="muted">Hipotetyczna wartość tokenów według cennika API (nie faktyczny wydatek). Faktyczny dodatkowy koszt API: {ctx.get("actual_api", 0):,.2f} PLN.</p>{costs}')]
    nav = ''.join(f'<a href="#{k}">{esc(t_)}</a>' for k, t_, _ in secs)
    head = (f'<header class="hero"><div class="in"><h1>Dungeon Sovereign · panel projektu</h1><p>Odwrócone MMORPG · stan na {esc(ctx["now"][:10])} · '
            f'aktualizowany po każdym checkpoincie (LATEST ONLY: pokazuje tylko stan bieżący)</p><nav class="toc">{nav}</nav></div></header>')
    body = ''.join(f'<section id="{k}"><h2>{esc(t_)}</h2>{h}</section>' for k, t_, h in secs)
    (out / 'index.html').write_text(page('Dungeon Sovereign · panel projektu', head, body, modal=True), encoding='utf-8')
    m.prune()
    (out / 'overview.json').write_text(json.dumps(dict(generated_utc=ctx['now'], sprint=S, checkpoint=cp, kpis=dict(kp), status_counts=counts,
                                                       items=[i['id'] for i in items]), ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    return out

"""Mr. Mak agent tabs (GD MR MAK WORKSPACE UPDATE, 15.12.2026). Part of the existing Mr. Mak pipeline, not a second system.

The project card has a fixed tab bar: Przegląd projektu · CLAUDE · CODEX · GROK · PRODUCTION · GDD · DECISIONS · BACKLOG · ARCHIWUM.
Publishing a report never adds a tab: each agent tab shows its newest report and its whole report history; older sprint
reports are reachable from ARCHIWUM. Nothing is deleted from reports/ or from the workspace folder.

Report sources (read-only, one tree per agent, paths in tools/mrmak_sources.json relative to this repository):
  reports/agents/<AGENT>/<REPORT_ID>/report.json     contract docs/ops/AGENT_REPORT_CONTRACT.md (schema ds-agent-report/1)
  reports/<SPRINT>/mrmak/<CP>/cp.json + index.html   checkpoint pages of tools/report_intel.py (Claude, Codex)

    python tools/mrmak_agents.py publish --agent CODEX   # rebuild one agent tab + overview strip + tab bar (any agent may run it)
    python tools/mrmak_agents.py publish                 # all agents
    python tools/mrmak_agents.py check                   # validate sources and the workspace tab bar, write nothing

Concurrency: one writer at a time through PROJEKTY_AI/.ds_shared/mrmak_publish.lock (stale when the PID is gone or after
15 min); workspace.json is replaced atomically and only when nobody changed it since it was read (same rule as Mr. Mak).
Each agent writes report data only in its own tree; this tool writes only workspace/<card>/{AGENTS,PRODUCTION,ARCHIWUM}/,
the overview strip and the card's tab list.
"""
import argparse
import datetime as dt
import html
import json
import os
import re
import shutil
import sys
import time
from contextlib import contextmanager
from pathlib import Path

import sys as _sys; _sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools' / 'ops')); import studio_paths as SP  # noqa: E402 (CP059 studio layout)
ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
WS = ROOT / 'workspace'
REGISTRY = WS / 'workspace.json'
CARD_ID = 'dungeon-sovereign'
FOLDER = '2026-12-05_dungeon-sovereign'
LOCK = SP.SHARED / 'mrmak_publish.lock'   # CP059: inside the main repo
SCHEMA = 'ds-agent-report/1'
AGENTS = ['CLAUDE', 'CODEX', 'GROK']
MAIN_TABS = [('Przegląd projektu', 'OVERVIEW/index.html'), ('CLAUDE', 'AGENTS/CLAUDE/index.html'), ('CODEX', 'AGENTS/CODEX/index.html'),
             ('GROK', 'AGENTS/GROK/index.html'), ('PRODUCTION', 'PRODUCTION/index.html'), ('GDD', 'GDD.md'),
             ('DECISIONS', 'DECISIONS/index.html'), ('BACKLOG', 'BACKLOG.md'), ('ARCHIWUM', 'ARCHIWUM/index.html')]
# tabs this pipeline ever generated; anything else on the card was added by hand and is kept after ARCHIWUM
GENERATED = re.compile(r'^(OVERVIEW/|AGENTS/|PRODUCTION/|ARCHIWUM/|(GDD|DECISIONS|BACKLOG|PRODUCTION)\.md$|[A-Za-z0-9-]+/(index\.html|CP\d+/index\.html|tech/REPORT\.html|archive\.html)$)')
IMG = {'.jpg', '.jpeg', '.png', '.webp', '.gif'}
VID = {'.mp4', '.webm'}
AUD = {'.mp3', '.wav', '.ogg', '.m4a'}
REQUIRED = ['agent', 'id', 'sprint', 'checkpoint', 'date', 'title', 'branch', 'commits', 'current_task', 'done', 'tests', 'next', 'status']


def esc(v):
    return html.escape('' if v is None else str(v))


def jload(p, d=None):
    try:
        return json.loads(Path(p).read_text(encoding='utf-8-sig'))
    except Exception:
        return d


def sources():
    cfg = jload(ROOT / 'tools' / 'mrmak_sources.json', {})
    return {a: cfg.get(a, {}) for a in AGENTS}


# ------------------------------------------------------------------ lock + registry (compare-and-swap, like Mr. Mak)
def _pid_alive(pid):
    try:
        import psutil
        return psutil.pid_exists(int(pid))
    except Exception:
        return True


@contextmanager
def publish_lock(agent, timeout=300):
    LOCK.parent.mkdir(parents=True, exist_ok=True)
    t0 = time.time()
    while True:
        try:
            fd = os.open(LOCK, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            os.write(fd, json.dumps({'agent': agent, 'pid': os.getpid(), 'utc': dt.datetime.now(dt.timezone.utc).isoformat(timespec='seconds')}).encode())
            os.close(fd)
            break
        except FileExistsError:
            held = jload(LOCK, {})
            age = time.time() - LOCK.stat().st_mtime if LOCK.exists() else 0
            if not _pid_alive(held.get('pid', 0)) or age > 900:
                LOCK.unlink(missing_ok=True)          # holder is gone or stuck: stale
                continue
            if time.time() - t0 > timeout:
                raise SystemExit(f'Mr. Mak publish lock busy: {held}')
            time.sleep(1.0)
    try:
        yield
    finally:
        if jload(LOCK, {}).get('pid') == os.getpid():
            LOCK.unlink(missing_ok=True)


def update_registry(mutate):
    """Apply mutate(registry) and save only if nobody else changed the file meanwhile; retry from a fresh read."""
    for attempt in range(8):
        src = REGISTRY.read_text(encoding='utf-8-sig') if REGISTRY.exists() else '{"entities": []}'
        data = json.loads(src)
        mutate(data)
        tmp = REGISTRY.with_name(f'workspace.{os.getpid()}.tmp')
        tmp.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
        now = REGISTRY.read_text(encoding='utf-8-sig') if REGISTRY.exists() else '{"entities": []}'
        if now != src:
            tmp.unlink(missing_ok=True)
            continue
        try:
            tmp.replace(REGISTRY)
            return data
        except PermissionError:
            tmp.unlink(missing_ok=True)
            time.sleep(0.05 * (attempt + 1))
    raise SystemExit('workspace.json kept changing; publish aborted (nothing overwritten)')


def set_main_tabs(data):
    card = next((x for x in data['entities'] if x.get('id') == CARD_ID), None)
    if card is None:
        return
    manual = [s for s in card.get('steps', []) if not GENERATED.match(s.get('path', ''))]
    card['steps'] = [{'name': n, 'path': p} for n, p in MAIN_TABS] + manual
    card['defaultStep'] = 0
    card['updated'] = dt.date.today().isoformat()
    for e in data['entities']:          # old per-sprint cards stay readable but leave the active list (ARCHIWUM has them)
        if e.get('id', '').startswith(CARD_ID + '-') and e.get('status') == 'active':
            e['status'] = 'archived'


# ------------------------------------------------------------------ report collection
def _rel_root(r):
    p = (ROOT / r).resolve()
    return p if p.is_dir() else None


def _media_from_dir(d: Path):
    out = []
    if not d.is_dir():
        return out
    for f in sorted(d.iterdir()):
        ext = f.suffix.lower()
        if f.name.endswith('_poster.jpg') or f.name.endswith('_480p.mp4'):
            continue
        kind = 'image' if ext in IMG else 'video' if ext in VID else 'audio' if ext in AUD else None
        if kind:
            poster = d / (f.stem + '_poster.jpg')
            out.append({'kind': kind, 'abs': f, 'title': f.stem.replace('_', ' '), 'poster': poster if poster.is_file() else None})
    return out


def _from_cp(agent, cfg, page_dir: Path, sprint):
    cp = jload(page_dir / 'cp.json', {})
    L = cp.get('latest') or {}
    issues = list(L.get('new_problems') or []) + list(L.get('regressions') or [])
    statuses = [x.get('status') for k in ('gameplay', 'content', 'improvements') for x in (L.get(k) or []) if isinstance(x, dict)]
    tech = L.get('status_tech') or ('TECH_PASS' if any(s in ('TECHNICAL PASS', 'TECH_PASS', 'COMPLETE') for s in statuses) else next((s for s in statuses if s and 'ART' not in str(s).upper()), 'NOT AVAILABLE'))
    art = L.get('status_art') or ('ART_REVIEW' if any('ART' in str(s) for s in statuses) else 'NOT AVAILABLE')
    nxt = list(L.get('next') or [])
    return {
        'agent': agent, 'id': f"{sprint}-{cp.get('checkpoint', page_dir.name)}", 'sprint': sprint, 'checkpoint': cp.get('checkpoint', page_dir.name),
        'date': cp.get('date') or L.get('date'), 'updated_utc': cp.get('generated_utc', ''), 'title': cp.get('title') or L.get('title'),
        'goal': cp.get('goal') or L.get('goal'), 'branch': L.get('branch') or cfg.get('branch', 'NOT AVAILABLE'),
        'commits': L.get('commits') or cp.get('commits') or [],
        'current_task': L.get('current_task') or {'title': nxt[0] if nxt else 'NOT AVAILABLE', 'state': 'NEXT'},
        'done': L.get('highlights') or L.get('done') or [], 'changed': L.get('changed') or L.get('tech') or [],
        'tests': L.get('tests_note') or cp.get('tests') or 'NOT RUN', 'issues': issues,
        'meshy': L.get('meshy'), 'next': nxt, 'status': {'technical': tech, 'art': art},
        'coordination': L.get('coordination', ''), 'cost': L.get('cost_note', ''),
        '_page_dir': page_dir, '_media': _media_from_dir(page_dir / 'media'), '_kind': 'checkpoint'}


def _from_contract(agent, rdir: Path):
    r = jload(rdir / 'report.json', {})
    media = []
    for m in r.get('media') or []:
        f = (rdir / m.get('file', '')).resolve()
        if f.is_file():
            ext = f.suffix.lower()
            media.append({'kind': m.get('kind') or ('image' if ext in IMG else 'video' if ext in VID else 'audio' if ext in AUD else 'file'),
                          'abs': f, 'title': m.get('title') or f.stem, 'poster': None})
    r.update(_page_dir=None, _media=media, _kind='contract', _dir=rdir)
    return r


def validate(r):
    probs = [f'missing {k}' for k in REQUIRED if r.get(k) in (None, '', [])]
    if r.get('_kind') == 'contract':
        if r.get('schema') != SCHEMA:
            probs.append(f'schema != {SCHEMA}')
        if r.get('agent') not in AGENTS:
            probs.append('unknown agent')
        if not re.fullmatch(r'[A-Za-z0-9._-]+', str(r.get('id', ''))):
            probs.append('id must be [A-Za-z0-9._-]')
        st = r.get('status') or {}
        if str(st.get('art', '')).upper() == 'ACCEPT_ART' and not r.get('owner_decision'):
            probs.append('ACCEPT_ART without owner_decision')
    return probs


def collect(agent):
    cfg = sources()[agent]
    found = {}
    for root in [_rel_root(x) for x in cfg.get('roots', [])] + [ROOT]:
        if not root:
            continue
        base = root / 'reports' / 'agents' / agent
        for rdir in sorted(base.glob('*/report.json')) if base.is_dir() else []:
            r = _from_contract(agent, rdir.parent)
            found.setdefault(r.get('id'), r)
    for lg in cfg.get('checkpoint_pages', []):
        root = _rel_root(lg.get('root', '.'))
        if not root:
            continue
        mm = root / lg['dir']
        for d in sorted(mm.glob('CP*/cp.json')) if mm.is_dir() else []:
            r = _from_cp(agent, cfg, d.parent, lg['sprint'])
            r['_ws_page'] = lg.get('workspace_dir')
            found.setdefault(r['id'], r)
    return sorted(found.values(), key=lambda r: (str(r.get('date') or ''), str(r.get('updated_utc') or ''), str(r.get('id'))), reverse=True)


# ------------------------------------------------------------------ rendering
def _link_or_copy(src: Path, dst: Path):
    dst.parent.mkdir(parents=True, exist_ok=True)
    if dst.exists() and dst.stat().st_size == src.stat().st_size:
        return
    dst.unlink(missing_ok=True)
    try:
        os.link(src, dst)                 # same volume: no extra disk space
    except OSError:
        shutil.copy2(src, dst)


def _bul(items):
    items = [x for x in (items or []) if x]
    if isinstance(items, str):
        items = [items]
    return '<ul class="list">' + ''.join(f'<li>{esc(x)}</li>' for x in items) + '</ul>' if items else '<p class="muted">—</p>'


def _tests(t):
    if isinstance(t, list):
        return _bul([f"{x.get('name', '')}: {x.get('result', '')}" if isinstance(x, dict) else x for x in t])
    return f'<p>{esc(t)}</p>'


def _meshy(m):
    if not m:
        return '<p class="muted">nie dotyczy</p>'
    if isinstance(m, dict):
        return '<p>' + esc(' · '.join(f'{k}: {v}' for k, v in m.items())) + '</p>'
    return f'<p>{esc(m)}</p>'


def _media_html(r, base_rel):
    """base_rel: path from the agent index to the folder holding media/ (pages are rendered with media next to them)."""
    imgs, vids, auds = [], [], []
    for i, m in enumerate(r['_media']):
        src = f"{base_rel}media/{m['abs'].name}"
        t = esc(m['title'])
        if m['kind'] == 'image':
            imgs.append(f'<figure class="mi"><img class="zoom" data-group="{esc(r["id"])}" loading="lazy" src="{src}" alt="{t}"><figcaption>{t}</figcaption></figure>')
        elif m['kind'] == 'video':
            poster = f' poster="{base_rel}media/{m["poster"].name}"' if m.get('poster') else ''
            vids.append(f'<figure class="mv"><video controls preload="none"{poster} src="{src}"></video><figcaption>{t}</figcaption></figure>')
        elif m['kind'] == 'audio':
            auds.append(f'<figure class="ma"><figcaption>{t}</figcaption><audio controls preload="none" src="{src}"></audio></figure>')
    out = ''
    if vids:
        out += '<h3>Nagrania</h3><div class="mg v">' + ''.join(vids) + '</div>'
    if imgs:
        out += '<h3>Zdjęcia i rendery</h3><div class="mg">' + ''.join(imgs[:24]) + '</div>'
    if auds:
        out += '<h3>Audio (odsłuch)</h3><div class="mg a">' + ''.join(auds) + '</div>'
    return out or '<p class="muted">Brak materiałów wizualnych w tym raporcie.</p>'


def _summary(r, base_rel, full_link):
    ct = r.get('current_task') or {}
    if isinstance(ct, str):
        ct = {'title': ct}
    st = r.get('status') or {}
    commits = ', '.join(f'<code title="{esc(c.get("subject", ""))}">{esc(c.get("hash"))}</code>' if isinstance(c, dict) else f'<code>{esc(c)}</code>'
                        for c in (r.get('commits') or [])[:6]) or '—'
    full = f'<a class="btn" href="{full_link}">Pełny raport checkpointu →</a>' if full_link else ''
    return f'''<div class="kpis">
<div class="kpi"><span>Sprint · checkpoint</span><b>{esc(r.get('sprint'))} · {esc(r.get('checkpoint'))}</b></div>
<div class="kpi"><span>Aktualizacja</span><b>{esc(r.get('date'))}</b></div>
<div class="kpi"><span>Status techniczny</span><b>{badge(st.get('technical'))}</b></div>
<div class="kpi"><span>Status artystyczny</span><b>{badge(st.get('art'))}</b></div></div>
<div class="box" style="margin-top:14px"><b>Gałąź</b> <code>{esc(r.get('branch'))}</code> · <b>commity</b> {commits}<br>
<b>Aktualne zadanie:</b> {esc(ct.get('title'))} {badge(ct.get('state'))} {esc(' '.join(ct.get('nodes') or []))}</div>
{f'<p class="lead">{esc(r.get("goal"))}</p>' if r.get('goal') else ''}{full}
<div class="cols"><div><h3>Wykonane zadania</h3>{_bul(r.get('done'))}</div><div><h3>Zmodyfikowane elementy gry</h3>{_bul(r.get('changed'))}</div></div>
{_media_html(r, base_rel)}
<div class="cols"><div><h3>Wyniki testów</h3>{_tests(r.get('tests'))}</div><div><h3>Wykryte problemy</h3>{_bul(r.get('issues'))}</div></div>
<div class="cols"><div><h3>Następne kroki</h3>{_bul(r.get('next'))}</div><div><h3>Kredyty Meshy</h3>{_meshy(r.get('meshy'))}
{f'<h3>Koordynacja</h3><p>{esc(r.get("coordination"))}</p>' if r.get('coordination') else ''}{f'<h3>Koszt</h3><p>{esc(r.get("cost"))}</p>' if r.get('cost') else ''}</div></div>'''


def _departments_html(cfg):
    """CP059: studio departments (STUDIO/<dir>/backlog.json + REPORTS/*.json, schema ds-dept-task/1), CLAUDE tab only."""
    deps = cfg.get('departments') or []
    if not deps:
        return ''
    out = []
    for d in deps:
        base = ROOT / 'STUDIO' / d['dir']
        bl = jload(base / 'backlog.json', {}) or {}
        items = bl.get('items') or []
        reps = []
        for f in sorted((base / 'REPORTS').glob('*.json')) if (base / 'REPORTS').is_dir() else []:
            r = jload(f, {}) or {}
            if r.get('schema') == 'ds-dept-task/1':
                reps.append(r)
        reps.sort(key=lambda r: r.get('finished_utc') or r.get('started_utc') or '', reverse=True)
        cnt = {}
        for it in items:
            cnt[it.get('state', '?')] = cnt.get(it.get('state', '?'), 0) + 1
        cur = [it for it in items if it.get('state') in ('IN PROGRESS', 'ASSIGNED', 'QA')]
        done = [it for it in items if it.get('state') == 'DONE']
        blocked = [it for it in items if it.get('state') == 'BLOCKED']
        prog = ' · '.join(f'{k} {v}' for k, v in sorted(cnt.items())) or '—'
        rows = ''
        for r in reps[:4]:
            qa = r.get('qa') or {}
            verdict = qa.get('verdict') or 'czeka na kontrolę TD'
            tests = r.get('tests') or []
            ttxt = '; '.join(f"{t.get('name')}: {t.get('result')}" for t in tests if isinstance(t, dict)) or 'NOT RUN'
            rows += (f"<div class='box' style='margin-top:8px'><b>{esc(r.get('task'))}</b> {esc(r.get('title'))} {badge(r.get('state'))} "
                     f"· QA TD: {badge(verdict)}<div class='cols'><div><h3>Wykonane</h3>{_bul(r.get('done'))}"
                     f"<h3>Zmodyfikowane zasoby</h3>{_bul(r.get('changed'))}</div><div><h3>Testy</h3><p>{esc(ttxt)}</p>"
                     f"<h3>Problemy</h3>{_bul(r.get('issues'))}<h3>Blokady</h3>{_bul(r.get('blocked'))}</div></div></div>")
        out.append(f"""<div class='box' style='margin-top:14px'><h3 style='margin-top:0'>{esc(d['name'])} <small>· {esc(d.get('role', ''))} · <code>{esc(d.get('agent', ''))}</code></small></h3>
<p><b>Backlog:</b> {esc(prog)} (razem {len(items)})</p>
<div class='cols'><div><h3>Aktualne zadania</h3>{_bul([f"{it['id']} · {it['title']} [{it['state']}]" for it in cur])}</div>
<div><h3>Zakończone</h3>{_bul([f"{it['id']} · {it['title']}" for it in done])}<h3>Zablokowane</h3>{_bul([f"{it['id']} · {it['title']} — {it.get('blocked_by', '')}" for it in blocked])}</div></div>
{rows or "<p><i>Brak raportów zadań.</i></p>"}</div>""")
    return ("<section><h2>Działy studia (Technical Director: Claude)</h2><p class='lead'>Stan z <code>STUDIO/&lt;dział&gt;/backlog.json</code> "
            "i raportów zadań <code>ds-dept-task/1</code>; werdykt QA nadaje wyłącznie TD. Wyniki bez werdyktu są oznaczone.</p>" + ''.join(out) + '</section>')


STATUS_CLS = {'TECH_PASS': 'ok', 'TECHNICAL PASS': 'ok', 'COMPLETE': 'ok', 'PASS': 'ok', 'ACCEPT_ART': 'ok', 'PARTIAL': 'warn', 'IN PROGRESS': 'info',
              'NEXT': 'info', 'ART_REVIEW': 'review', 'ART REVIEW REQUIRED': 'review', 'BLOCKED': 'bad', 'FAILED': 'bad', 'NEEDS REPAIR': 'warn'}


def badge(s):
    return f'<span class="badge {STATUS_CLS.get(str(s or "").upper(), "mute")}">{esc(s)}</span>' if s else ''


EXTRA_CSS = '''.btn{display:inline-block;margin:12px 0;padding:8px 16px;border:1px solid var(--ac);border-radius:18px;text-decoration:none}
.mg{display:grid;grid-template-columns:repeat(auto-fill,minmax(260px,1fr));gap:12px}.mg.v{grid-template-columns:repeat(auto-fill,minmax(420px,1fr))}
.mg figure{margin:0;background:var(--pn);border:1px solid var(--ln);border-radius:12px;overflow:hidden}.mg img{width:100%;display:block;aspect-ratio:16/10;object-fit:cover;cursor:zoom-in}
.mg video{width:100%;display:block;background:#000}.mg figcaption{padding:6px 10px;color:var(--mu);font-size:12.5px}.mg.a figure{padding:8px}.mg audio{width:100%}
.hist td a{white-space:nowrap}.agent-strip{display:grid;grid-template-columns:repeat(auto-fit,minmax(300px,1fr));gap:14px;margin:6px 0 30px}
.agent-strip .box h3{margin:0 0 6px}code{background:#1b2130;padding:1px 6px;border-radius:6px;font-size:12.5px}'''


def _page(title, head, body):
    import report_mrmak as rm
    return rm.page(title, head, body).replace('</style>', EXTRA_CSS + '</style>', 1)


def _hero(title, sub, back=None):
    b = f'<p><a href="{back}">← {esc("powrót")}</a></p>' if back else ''
    return f'<header class="hero"><div class="in">{b}<h1>{esc(title)}</h1><p>{esc(sub)}</p></div></header>'


def render_agent(card_dir: Path, agent):
    cfg = sources()[agent]
    out = card_dir / 'AGENTS' / agent
    reps = collect(agent)
    rdir = out / 'r'
    keep = set()
    for r in reps:
        d = rdir / r['id']
        keep.add(r['id'])
        if r['_kind'] == 'checkpoint':
            ws_page = r.get('_ws_page')
            if ws_page and (card_dir / ws_page / r['checkpoint'] / 'index.html').is_file():
                r['_full'] = f"../../{ws_page}/{r['checkpoint']}/index.html"       # already published by publish-workspace
                r['_media_base'] = f"../../{ws_page}/{r['checkpoint']}/"
            else:
                for f in r['_page_dir'].rglob('*'):
                    if f.is_file():
                        _link_or_copy(f, d / f.relative_to(r['_page_dir']))
                # checkpoint pages link the sprint's technical report as ../tech/REPORT.html
                tech = r['_page_dir'].parent.parent / 'package' / 'REPORT.html'
                if tech.is_file() and not (rdir / 'tech' / 'REPORT.html').is_file():
                    _link_or_copy(tech, rdir / 'tech' / 'REPORT.html')
                    for rel in set(re.findall(r'(?:src|href|poster)="([^"#:]+)"', tech.read_text(encoding='utf-8', errors='ignore'))):
                        f = (tech.parent / rel).resolve()
                        if f.is_file() and tech.parent.resolve() in f.parents:
                            _link_or_copy(f, rdir / 'tech' / rel)
                keep.add('tech')
                r['_full'] = f"r/{r['id']}/index.html"
                r['_media_base'] = f"r/{r['id']}/"
        else:
            for m in r['_media']:
                _link_or_copy(m['abs'], d / 'media' / m['abs'].name)
            d.mkdir(parents=True, exist_ok=True)
            sub = f"{agent} · {r.get('sprint')} · {r.get('checkpoint')} · {r.get('date')}"
            (d / 'index.html').write_text(_page(r.get('title') or r['id'], _hero(r.get('title') or r['id'], sub, back='../../index.html'),
                                                _summary(r, '', None)), encoding='utf-8')
            r['_full'] = f"r/{r['id']}/index.html"
            r['_media_base'] = f"r/{r['id']}/"
    if rdir.is_dir():
        for old in rdir.iterdir():
            if old.is_dir() and old.name not in keep:
                shutil.rmtree(old)
    role = cfg.get('role', '')
    if reps:
        latest = reps[0]
        body = f'<section style="margin-top:8px"><h2>Najnowszy raport · {esc(latest["id"])}</h2><h3 style="margin-top:0">{esc(latest.get("title"))}</h3>'
        body += _summary(latest, latest['_media_base'], latest['_full']) + '</section>'
    else:
        body = (f'<section><div class="box hl"><h2>Brak raportu agenta {esc(agent)}</h2><p>Agent publikuje raport według '
                f'<code>docs/ops/AGENT_REPORT_CONTRACT.md</code> (skill <code>ds-agent-reporting</code>): plik '
                f'<code>reports/agents/{agent}/&lt;ID&gt;/report.json</code> we własnym drzewie, potem '
                f'<code>python tools/mrmak_agents.py publish --agent {agent}</code>.</p></div></section>')
    body += _departments_html(cfg)
    rows = ''.join(f'<tr><td>{esc(r.get("date"))}</td><td><a href="{r["_full"]}">{esc(r["id"])}</a></td><td>{esc(r.get("title"))}</td>'
                   f'<td>{badge((r.get("status") or {}).get("technical"))} {badge((r.get("status") or {}).get("art"))}</td></tr>' for r in reps)
    if rows:
        body += f'<section><h2>Historia raportów ({len(reps)})</h2><table class="hist"><tr><th>Data</th><th>Raport</th><th>Tytuł</th><th>Status</th></tr>{rows}</table></section>'
    head = _hero(f'{agent} · {role}', f"Workspace: {cfg.get('workspace', '—')} · gałąź: {cfg.get('branch', '—')} · aktualizacja zakładki "
                 f"{dt.datetime.now().strftime('%Y-%m-%d %H:%M')}")
    out.mkdir(parents=True, exist_ok=True)
    (out / 'index.html').write_text(_page(f'{agent} · raporty', head, body), encoding='utf-8')
    return reps


def overview_strip(card_dir: Path, latest_by_agent):
    ov = card_dir / 'OVERVIEW' / 'index.html'
    if not ov.is_file():
        return
    cards = []
    for a in AGENTS:
        r = latest_by_agent.get(a)
        role = sources()[a].get('role', '')
        if r:
            ct = r.get('current_task') or {}
            ct = ct if isinstance(ct, dict) else {'title': ct}
            st = r.get('status') or {}
            cards.append(f'<div class="box"><h3><a href="../AGENTS/{a}/index.html">{a}</a> <span class="muted small">{esc(role)}</span></h3>'
                         f'<b>{esc(r["id"])}</b> · {esc(r.get("date"))}<br>{esc(r.get("title"))}<br><span class="small">Teraz: {esc(ct.get("title"))}</span><br>'
                         f'{badge(st.get("technical"))} {badge(st.get("art"))}</div>')
        else:
            cards.append(f'<div class="box"><h3><a href="../AGENTS/{a}/index.html">{a}</a> <span class="muted small">{esc(role)}</span></h3><span class="muted">brak raportu</span></div>')
    block = '<!--DS-AGENTS--><section style="margin-top:10px"><h2>Agenci · najnowsze raporty</h2><div class="agent-strip">' + ''.join(cards) + '</div></section><!--/DS-AGENTS-->'
    t = ov.read_text(encoding='utf-8')
    t = re.sub(r'<!--DS-AGENTS-->.*?<!--/DS-AGENTS-->', '', t, flags=re.S)
    if '.agent-strip' not in t:
        t = t.replace('</style>', EXTRA_CSS + '</style>', 1)
    t = t.replace('<main>', '<main>' + block, 1)
    ov.write_text(t, encoding='utf-8')


def md_html(text):
    """Small Markdown renderer (headings, lists, tables, code, paragraphs) for the PRODUCTION tab; no third-party package."""
    out, para, inlist, table = [], [], False, []

    def inline(s):
        s = esc(s)
        s = re.sub(r'`([^`]+)`', r'<code>\1</code>', s)
        s = re.sub(r'\*\*([^*]+)\*\*', r'<b>\1</b>', s)
        return re.sub(r'\[([^\]]+)\]\(([^)]+)\)', r'<a href="\2">\1</a>', s)

    def flush():
        nonlocal para, inlist, table
        if para:
            out.append('<p>' + inline(' '.join(para)) + '</p>'); para = []
        if inlist:
            out.append('</ul>'); inlist = False
        if table:
            rows = [r for r in table if not re.fullmatch(r'\|?[\s:|-]+\|?', r)]
            out.append('<table>' + ''.join('<tr>' + ''.join(f'<td>{inline(c.strip())}</td>' for c in r.strip().strip('|').split('|')) + '</tr>' for r in rows) + '</table>')
            table = []
    for line in text.replace('\r\n', '\n').split('\n'):
        if line.startswith('#'):
            flush(); n = len(line) - len(line.lstrip('#')); out.append(f'<h{min(n + 1, 4)}>{inline(line.lstrip("#").strip())}</h{min(n + 1, 4)}>')
        elif re.match(r'\s*[-*] ', line):
            if para or table:
                flush()
            if not inlist:
                out.append('<ul class="list">'); inlist = True
            out.append('<li>' + inline(re.sub(r'^\s*[-*] ', '', line)) + '</li>')
        elif line.strip().startswith('|'):
            if para or inlist:
                flush()
            table.append(line)
        elif not line.strip():
            flush()
        else:
            para.append(line.strip())
    flush()
    return '\n'.join(out)


def render_production(card_dir: Path):
    out = card_dir / 'PRODUCTION'
    out.mkdir(parents=True, exist_ok=True)
    g = ROOT / 'docs' / 'production' / 'Production_Graph.html'
    if g.is_file():
        shutil.copy2(g, out / 'Production_Graph.html')
    parts = []
    for name, p in [('Stan grafu (STATUS.md)', ROOT / 'docs/production/STATUS.md'), ('Zasady produkcji (docs/PRODUCTION.md)', ROOT / 'docs/PRODUCTION.md')]:
        if p.is_file():
            parts.append(f'<details class="tech"><summary>{esc(name)}</summary>{md_html(p.read_text(encoding="utf-8-sig"))}</details>')
    body = ('<p><a class="btn" href="Production_Graph.html">Otwórz graf produkcji na całym ekranie →</a></p>'
            '<iframe src="Production_Graph.html" style="width:100%;height:78vh;border:1px solid var(--ln);border-radius:12px;background:#0d0f14"></iframe>' + ''.join(parts))
    (out / 'index.html').write_text(_page('PRODUCTION', _hero('PRODUCTION · Production Atlas', 'Żywy graf zadań (docs/production): statusy, właściciele, zależności, commity, dowody'), body), encoding='utf-8')


def render_decisions(card_dir: Path):
    """U09-CP045 Owner Decision Center: one card per open owner decision (docs/production/decision_center.json, ids and
    texts from decisions.json), real evidence copied next to the page, then the full decision log (docs/DECISIONS.md)."""
    out = card_dir / 'DECISIONS'
    media = out / 'm'
    if media.is_dir():
        shutil.rmtree(media)
    media.mkdir(parents=True, exist_ok=True)
    dc = jload(ROOT / 'docs' / 'production' / 'decision_center.json', {}) or {}
    reg = {x['id']: x for x in (jload(ROOT / 'docs' / 'production' / 'decisions.json', {}) or {}).get('decisions', [])}

    def asset(rel):
        src = ROOT / rel if rel else None
        if not src or not src.is_file():
            return None
        dst = media / src.name
        _link_or_copy(src, dst)
        return 'm/' + src.name

    cards, nav = [], []
    for c in dc.get('cards', []):
        pd = reg.get(c['id'], {})
        st = pd.get('status', 'NOT AVAILABLE')
        nav.append(f'<a href="#{esc(c["id"])}">{esc(c["id"])}</a>')
        opts = ''
        if c.get('options'):
            rows = ''.join(
                f'<tr><td><b>{esc(o["id"])}</b><br>{esc(o.get("name"))}</td><td>{_bul(o.get("pros"))}</td><td>{_bul(o.get("cons"))}</td>'
                f'<td>{esc(o.get("gameplay"))}</td><td>{esc(o.get("graphics"))}</td><td>{esc(o.get("perf"))}</td><td>{esc(o.get("cost"))}'
                f'{("<br><span class=muted>" + esc(o["metrics"]) + "</span>") if o.get("metrics") else ""}</td></tr>' for o in c['options'])
            opts = ('<table><tr><th>Opcja</th><th>Zalety</th><th>Wady</th><th>Rozgrywka</th><th>Grafika</th><th>Wydajność</th><th>Koszt</th></tr>'
                    + rows + '</table>')
        else:
            opts = f'<p class="muted">{esc(c.get("options_note") or "NOT AVAILABLE")}</p>'
        ev = []
        for e in c.get('evidence', []):
            src = asset(e.get('file'))
            if src:
                ev.append(f'<figure><img class="zoom" data-group="{esc(c["id"])}" loading="lazy" src="{src}" alt="{esc(e.get("caption"))}"><figcaption>{esc(e.get("caption"))}</figcaption></figure>')
        au = []
        for e in c.get('audio', []):
            src = asset(e.get('file'))
            if src:
                au.append(f'<figure><figcaption>{esc(e.get("caption"))}</figcaption><audio controls preload="none" src="{src}"></audio></figure>')
        extra = ''.join(f'<p><b>{lbl}:</b> {esc(c[k])}</p>' for k, lbl in [('mix', 'MIX'), ('fonts', 'Czcionki'), ('license', 'Licencja'), ('data', 'Dane')] if c.get(k))
        cards.append(
            f'<section class="box" id="{esc(c["id"])}" style="margin:18px 0"><h2 style="margin-top:0">{esc(c["id"])} · {esc(c.get("title"))} {badge(st)}</h2>'
            f'<p class="muted">Rejestr: {esc(pd.get("text", ""))}{(" · źródło: " + esc(pd["ref"])) if pd.get("ref") else ""}</p>'
            f'<p><b>Problem:</b> {esc(c.get("problem"))}</p>{opts}{extra}'
            f'<div class="cols"><div><h3>Rekomendacja techniczna (nie decyzja)</h3><p>{esc(c.get("recommendation"))}</p></div>'
            f'<div><h3>Skutki odłożenia decyzji</h3><p>{esc(c.get("defer"))}</p></div></div>'
            + (f'<h3>Dowody wizualne</h3><div class="mg v">{"".join(ev)}</div>' if ev else '<p class="muted">Dowody wizualne: brak (nie dotyczy lub NOT AVAILABLE).</p>')
            + (f'<h3>Odsłuch</h3><div class="mg a">{"".join(au)}</div>' if au else '') + '</section>')
    comp = []
    for x in dc.get('comparisons', []):
        src = asset(x.get('file'))
        fig = f'<img class="zoom" data-group="cmp" loading="lazy" src="{src}" alt="{esc(x["title"])}">' if src else ''
        comp.append(f'<figure>{fig}<figcaption><b>{esc(x["title"])}</b> – {esc(x.get("note"))}</figcaption></figure>')
    log = ROOT / 'docs' / 'DECISIONS.md'
    body = (f'<div class="box hl" style="margin-top:8px"><b>Zasada:</b> {esc(dc.get("rule"))}<br><span class="muted">Aktualizacja {esc(dc.get("updated"))} · {esc(dc.get("by"))}</span></div>'
            f'<p>{" · ".join(nav)} · <a href="#cmp">porównania</a> · <a href="#log">rejestr decyzji</a></p>' + ''.join(cards)
            + (f'<section id="cmp"><h2>Inne porównania do decyzji</h2><div class="mg v">{"".join(comp)}</div></section>' if comp else '')
            + (f'<details class="tech" id="log"><summary>Pełny rejestr decyzji (docs/DECISIONS.md)</summary>{md_html(log.read_text(encoding="utf-8-sig"))}</details>' if log.is_file() else ''))
    (out / 'index.html').write_text(_page('DECISIONS', _hero('DECISIONS · Centrum decyzji właściciela', 'Otwarte decyzje z opcjami, kosztami, dowodami i rekomendacją techniczną; wybór należy do właściciela'), body), encoding='utf-8')


def render_archive(card_dir: Path):
    out = card_dir / 'ARCHIWUM'
    out.mkdir(parents=True, exist_ok=True)
    rows = []
    for d in sorted(card_dir.iterdir()):
        if not d.is_dir() or d.name in ('OVERVIEW', 'AGENTS', 'PRODUCTION', 'ARCHIWUM', 'DECISIONS'):
            continue
        title = (jload(ROOT / 'reports' / d.name / 'report.json', {}) or {}).get('title') or (jload(ROOT / 'reports' / d.name / 'intel' / 'summary.json', {}) or {}).get('title') or d.name
        links = []
        if (d / 'index.html').is_file():
            links.append(f'<a href="../{d.name}/index.html">raport</a>')
        cps = sorted([c.name for c in d.iterdir() if c.is_dir() and re.fullmatch(r'CP\d+', c.name)], reverse=True)
        links += [f'<a href="../{d.name}/{c}/index.html">{c}</a>' for c in cps]
        if (d / 'archive.html').is_file():
            links.append(f'<a href="../{d.name}/archive.html">archiwum checkpointów</a>')
        if (d / 'tech' / 'REPORT.html').is_file():
            links.append(f'<a href="../{d.name}/tech/REPORT.html">raport techniczny</a>')
        if links:
            rows.append(f'<tr><td><b>{esc(d.name)}</b></td><td>{esc(title)}</td><td>{" · ".join(links)}</td></tr>')
    ag = ''.join(f'<li><a href="../AGENTS/{a}/index.html">{a}</a>: najnowszy raport i pełna historia</li>' for a in AGENTS)
    repo = jload(ROOT / 'tools' / 'reports_repo.json', {}) or {}
    gh = f'<p>Historia publikacji: GitHub <code>{esc(repo.get("repo", ""))}</code> (checkpoints/, Releases).</p>' if repo.get('repo') else ''
    body = (f'<section style="margin-top:8px"><h2>Raporty sprintów i korekt</h2><table><tr><th>Sprint</th><th>Tytuł</th><th>Materiały</th></tr>{"".join(reversed(rows))}</table></section>'
            f'<section><h2>Raporty agentów</h2><ul class="list">{ag}</ul>{gh}</section>')
    (out / 'index.html').write_text(_page('ARCHIWUM', _hero('ARCHIWUM', 'Wszystkie wcześniejsze raporty; nic nie zostało usunięte'), body), encoding='utf-8')


def publish(agents=None, card_dir=None, who='claude', full=True):
    card_dir = card_dir or (WS / FOLDER)
    card_dir.mkdir(parents=True, exist_ok=True)
    with publish_lock(who):
        latest = {}
        for a in AGENTS:
            if agents and a not in agents and (card_dir / 'AGENTS' / a / 'index.html').is_file():
                reps = collect(a)              # strip in the overview still needs every agent's newest entry
            else:
                reps = render_agent(card_dir, a)
            if reps:
                latest[a] = reps[0]
        overview_strip(card_dir, latest)
        if full or not (card_dir / 'ARCHIWUM' / 'index.html').is_file():
            render_production(card_dir)
            render_decisions(card_dir)
            render_archive(card_dir)
        update_registry(set_main_tabs)
    return latest


def check():
    bad = 0
    for a in AGENTS:
        for r in collect(a):
            p = validate(r)
            if p:
                bad += 1
                print(f'INVALID {a} {r.get("id")}: {", ".join(p)}')
    reg = jload(REGISTRY, {'entities': []})
    card = next((x for x in reg['entities'] if x.get('id') == CARD_ID), {})
    names = [s['name'] for s in card.get('steps', [])][:len(MAIN_TABS)]
    if names != [n for n, _ in MAIN_TABS]:
        bad += 1
        print('TABS   main tab bar differs:', names)
    for s in card.get('steps', []):
        if not (WS / FOLDER / s['path']).is_file():
            bad += 1
            print('MISSING tab file', s['path'])
    print('Mr. Mak agents check:', 'OK' if not bad else f'{bad} problem(s)')
    return bad


if __name__ == '__main__':
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('cmd', choices=['publish', 'check'])
    ap.add_argument('--agent', choices=AGENTS, action='append')
    ap.add_argument('--who', default=os.environ.get('DS_AGENT', 'claude'))
    a = ap.parse_args()
    if a.cmd == 'publish':
        got = publish(a.agent, who=a.who, full=not a.agent)
        print('MR. MAK agent tabs:', ', '.join(f'{k} {v["id"]}' for k, v in got.items()) or 'no reports')
    sys.exit(1 if check() else 0)

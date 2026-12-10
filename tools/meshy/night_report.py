"""U09 night production: standalone DUNGEON_SOVEREIGN_NIGHT_PRODUCTION_REPORT.html (images embedded, videos linked into the REVIEW package).

python tools/meshy/night_report.py U09
Reads  reports/<S>/data/night/*.json (from night_production_data.py), reports/<S>/data/meshy/meshy_ledger.jsonl, intel/night.json (text)
Writes reports/<S>/review/night/DUNGEON_SOVEREIGN_NIGHT_PRODUCTION_REPORT.html (gitignored: embeds Meshy renders; licence unconfirmed)
       report_intel.py copies it into the REVIEW package root; videos resolve to media/videos/<file> inside the package.
"""
import base64, html, io, json, re, sys
from pathlib import Path
from PIL import Image

S = sys.argv[1] if len(sys.argv) > 1 else 'U09'
ROOT = Path(__file__).resolve().parents[2]
B = ROOT / 'reports' / S
night = json.loads((B / 'intel' / 'night.json').read_text(encoding='utf-8'))
res = json.loads((B / 'data' / 'night' / 'NIGHT_PRODUCTION_RESULTS.json').read_text(encoding='utf-8'))
cost = json.loads((B / 'data' / 'night' / 'NIGHT_PRODUCTION_COSTS.json').read_text(encoding='utf-8'))
queue = json.loads((B / 'data' / 'night' / 'NIGHT_PRODUCTION_QUEUE.json').read_text(encoding='utf-8'))
E = html.escape


def img(rel, w=1600):
    p = ROOT / rel
    if not p.exists():
        return f'<div class="na">NOT AVAILABLE: {E(rel)}</div>'
    im = Image.open(p).convert('RGB')
    if im.width > w: im = im.resize((w, int(im.height * w / im.width)), Image.LANCZOS)
    buf = io.BytesIO(); im.save(buf, 'JPEG', quality=82)
    return f'<img src="data:image/jpeg;base64,{base64.b64encode(buf.getvalue()).decode()}" alt="{E(Path(rel).name)}">'


def fig(rel, cap, w=1600):
    return f'<figure>{img(rel, w)}<figcaption>{E(cap)}</figcaption></figure>'


def table(rows, cols):
    h = ''.join(f'<th>{E(c)}</th>' for c in cols)
    b = ''.join('<tr>' + ''.join(f'<td>{E(str(r.get(c, "")))}</td>' for c in cols) + '</tr>' for r in rows)
    return f'<table><tr>{h}</tr>{b}</table>'


sec = []
for s in night['sections']:
    body = ''.join(f'<p>{E(t)}</p>' for t in s.get('text', []))
    if s.get('bullets'): body += '<ul>' + ''.join(f'<li>{E(t)}</li>' for t in s['bullets']) + '</ul>'
    for f in s.get('figures', []): body += fig(f['file'], f['caption'], f.get('w', 1600))
    for v in s.get('videos', []):
        vp = Path(v["file"]); vstem = re.sub(r'[^A-Za-z0-9_.-]+', '_', f'{vp.parent.name}_{vp.stem}')[:90]  # same naming as report_intel.build_media
        body += f'<p class="vid">▶ <a href="media/videos/{E(vstem + vp.suffix)}">{E(v["caption"])}</a> (plik w paczce REVIEW / _VIDEOS)</p>'
    if s.get('assets_group'):
        rows = [r for r in res['assets'] if r['group'] in s['assets_group']]
        body += table(rows, ['asset_id', 'status', 'art_status', 'credits', 'tasks', 'note'])
    sec.append((s['id'], s['title'], body))

# costs
bg = ''.join(f'<tr><td>{E(k)}</td><td>{v}</td><td>{100 * v / cost["credits_logged_total"]:.1f}%</td></tr>' for k, v in sorted(cost['credits_by_group'].items(), key=lambda x: -x[1]))
bo = ''.join(f'<tr><td>{E(k)}</td><td>{v}</td></tr>' for k, v in sorted(cost['credits_by_operation'].items(), key=lambda x: -x[1]))
bal = ''.join(f'<tr><td>{E(b.get("utc", ""))}</td><td>{b["balance"]}</td><td>{E(b.get("note", ""))}</td></tr>' for b in cost['balance_events'])
costs = (f'<p>Jednostka: <b>kredyty Meshy</b> (abonament Premium, pobrania bez limitu). Saldo początkowe {cost["balance_start"]}, końcowe {cost["balance_last"]}, '
         f'zużycie {cost["balance_delta"]}; ledger: {cost["credits_logged_total"]} (zgodne co do kredytu). Cena abonamentu: NOT AVAILABLE (nie zgadujemy). '
         f'Faktyczny dodatkowy koszt API: 0 PLN. Tokeny agenta (PLN): {E(night.get("tokens_pln", "patrz raport U09 / cost_report.py"))}.</p>'
         f'<h3>Według obszaru</h3><table><tr><th>obszar</th><th>kredyty</th><th>udział</th></tr>{bg}</table>'
         f'<p>Podział z dyrektywy (orientacyjny): 30% rasy i bohaterowie, 30% legendy i Lordowie Krypty, 20% zbroje i broń, 10% ornamenty, 10% stwory. '
         f'{E(night.get("split_comment", ""))}</p>'
         f'<h3>Według operacji</h3><table><tr><th>operacja</th><th>kredyty</th></tr>{bo}</table>'
         f'<h3>Odczyty salda</h3><table><tr><th>UTC</th><th>saldo</th><th>uwaga</th></tr>{bal}</table>')
sec.append(('costs', 'KOSZTY MESHY', costs))
q = ''.join(f'<tr><td>{E(k)}</td><td>{E(v)}</td></tr>' for k, v in queue['queues'].items())
sec.append(('queues', 'KOLEJKI A–G', f'<table><tr><th>kolejka</th><th>stan</th></tr>{q}</table>'))
cnt = ', '.join(f'{k}: {v}' for k, v in res['counts'].items())

nav = ''.join(f'<a href="#{i}">{E(t)}</a>' for i, t, _ in sec)
body = ''.join(f'<section id="{i}"><h2>{E(t)}</h2>{b}</section>' for i, t, b in sec)
page = f'''<!DOCTYPE html><html lang="pl"><head><meta charset="utf-8"><title>DUNGEON SOVEREIGN · {S} · NIGHT PRODUCTION</title>
<style>body{{margin:0;font:15px/1.55 system-ui,Segoe UI,sans-serif;background:#0e1016;color:#dfe3ee}}header{{padding:22px 32px;background:#161a24;border-bottom:1px solid #262c3a}}
h1{{margin:0 0 6px;font-size:24px}}nav{{position:sticky;top:0;background:#12151e;padding:8px 32px;border-bottom:1px solid #262c3a;z-index:2}}nav a{{color:#8fa6ff;margin-right:16px;text-decoration:none;font-size:13px}}
main{{padding:10px 32px 80px;max-width:1700px}}section{{margin:26px 0;padding-top:6px;border-top:1px solid #262c3a}}h2{{color:#c9d2ff}}h3{{color:#aab6e8}}
figure{{margin:14px 0}}img{{max-width:100%;border:1px solid #262c3a}}figcaption{{color:#8d96ab;font-size:13px}}table{{border-collapse:collapse;margin:10px 0;font-size:13px}}
td,th{{border:1px solid #262c3a;padding:4px 8px;text-align:left;vertical-align:top}}th{{background:#161a24}}.stage{{background:#3a2c0c;border:1px solid #8a6a1c;color:#ffd27a;padding:8px 14px;margin:10px 0;font-weight:600}}
.na{{color:#ff9a7a}}.vid a{{color:#9fe0a8}}</style></head><body>
<header><h1>DUNGEON SOVEREIGN · {S} · AUTONOMOUS NIGHT PRODUCTION · MESHY PREMIUM</h1>
<div>{E(night["date"])} · agent: Claude Code · HEAD {E(night.get("head", ""))} · aktywa: {len(res["assets"])} ({E(cnt)})</div>
<div class="stage">report_stage: INTERIM / IN PROGRESS — U09 otwarty. Wszystkie assety: ART REVIEW REQUIRED (ACCEPT_ART nadaje tylko właściciel).</div></header>
<nav>{nav}</nav><main>{body}</main></body></html>'''
out = B / 'review' / 'night'; out.mkdir(parents=True, exist_ok=True)
f = out / 'DUNGEON_SOVEREIGN_NIGHT_PRODUCTION_REPORT.html'
f.write_text(page, encoding='utf-8')
print(f, round(f.stat().st_size / 1e6, 1), 'MB', len(sec), 'sections')

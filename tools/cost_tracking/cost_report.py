"""COST_TRACKING · hypothetical API value of the tokens used on this project, per sprint, agent and model, in PLN.

Reads only local logs and never sends them anywhere:
  * Claude Code: ~/.claude/projects/<repo-slug>/*.jsonl and */subagents/*.jsonl, assistant `message.usage`;
  * Codex: ~/.codex/sessions/**/rollout-*.jsonl and ~/.codex/archived_sessions/**, `token_count` events, for sessions whose
    cwd is this repository.
Prices: tools/cost_tracking/pricing.json (public list prices, source + check date). Exchange rate: NBP table A USD mid
(api.nbp.pl, public), the rate of the request's day or the last publication before it; cached in reports/costs/nbp_usd.json.

Counting rules (no category is counted twice):
  * Claude: input_tokens = uncached input; cache_creation split into 5m and 1h TTL (ephemeral_*); cache_read separate;
    output_tokens already include thinking. One request = one requestId (the log repeats a request once per content
    block; the line with the largest output_tokens is kept). Web searches: server_tool_use.web_search_requests.
  * Codex: input_tokens INCLUDE cached_input_tokens, so uncached = input - cached; output_tokens include reasoning.
    One request = one token_count event whose cumulative total changed; its last_token_usage is used, priced at the
    long-context rate when that request's input exceeded the threshold.
Sprint attribution: a request belongs to the first sprint whose last commit (git log, subject prefix before ':', with
"checkpoint" dropped) is at or after the request time; anything after the last sprint commit goes to --current.
Actual additional API charges are reported separately (0 unless --actual-pln is given): subscriptions are not API bills.

python tools/cost_tracking/cost_report.py --current U07
"""
import argparse
import csv
import glob
import json
import os
import re
import subprocess
import urllib.request
from collections import defaultdict
from datetime import date, datetime, timedelta, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'reports/costs'
PRICES = json.loads((Path(__file__).with_name('pricing.json')).read_text(encoding='utf-8'))['models']
PLANS = set()
CATS = ['input', 'cache_write_5m', 'cache_write_1h', 'cache_read', 'output']


def ts(s):
    return datetime.fromisoformat(s.replace('Z', '+00:00')).astimezone(timezone.utc)


def repo_slug():
    return re.sub(r'[^A-Za-z0-9]', '-', str(ROOT))


# ---------------------------------------------------------------- Claude Code
def claude_requests():
    base = Path.home() / '.claude/projects' / repo_slug()
    files = sorted(base.glob('*.jsonl')) + sorted(base.glob('*/subagents/*.jsonl'))
    best = {}
    for f in files:
        with f.open(encoding='utf-8', errors='replace') as fh:
            for line in fh:
                if '"usage"' not in line:
                    continue
                try:
                    o = json.loads(line)
                except ValueError:
                    continue
                m = o.get('message') or {}
                u = m.get('usage')
                if o.get('type') != 'assistant' or not u or m.get('model') in (None, '<synthetic>'):
                    continue
                key = o.get('requestId') or m.get('id')
                if key in best and best[key]['usage'].get('output_tokens', 0) >= u.get('output_tokens', 0):
                    continue
                best[key] = dict(t=ts(o['timestamp']), model=m['model'], usage=u, session=f.stem.split('.')[0],
                                 sidechain=bool(o.get('isSidechain')) or 'subagents' in f.parts)
    out = []
    for key, r in best.items():
        u = r['usage']
        cc = u.get('cache_creation') or {}
        w1h = cc.get('ephemeral_1h_input_tokens', 0)
        w5m = cc.get('ephemeral_5m_input_tokens', u.get('cache_creation_input_tokens', 0) - w1h)
        th = PRICES.get(r['model'], {}).get('long_context_threshold_prompt')
        prompt = u.get('input_tokens', 0) + u.get('cache_creation_input_tokens', 0) + u.get('cache_read_input_tokens', 0)
        out.append(dict(agent='claude-code', model=r['model'], t=r['t'], session=r['session'], long=bool(th and prompt > th),
                        input=u.get('input_tokens', 0), cache_write_5m=w5m, cache_write_1h=w1h,
                        cache_read=u.get('cache_read_input_tokens', 0), output=u.get('output_tokens', 0),
                        reasoning=(u.get('output_tokens_details') or {}).get('thinking_tokens', 0),
                        web_search=(u.get('server_tool_use') or {}).get('web_search_requests', 0)))
    return out, len(files)


# ---------------------------------------------------------------- Codex
def codex_requests():
    files = glob.glob(str(Path.home() / '.codex/sessions/**/*.jsonl'), recursive=True) + \
        glob.glob(str(Path.home() / '.codex/archived_sessions/**/*.jsonl'), recursive=True)
    out, used, checks = [], 0, []
    for f in files:
        cwd, model, prev, rows, final = None, None, None, [], None
        with open(f, encoding='utf-8', errors='replace') as fh:
            for line in fh:
                try:
                    o = json.loads(line)
                except ValueError:
                    continue
                p = o.get('payload') or {}
                if o.get('type') == 'session_meta':
                    cwd = p.get('cwd')
                elif o.get('type') == 'turn_context':
                    model = p.get('model') or model
                    cwd = cwd or p.get('cwd')
                elif p.get('type') == 'token_count' and p.get('info'):
                    PLANS.add((p.get('rate_limits') or {}).get('plan_type'))
                    tot, last = p['info']['total_token_usage'], p['info']['last_token_usage']
                    final = tot
                    if tot == prev:
                        continue
                    prev = tot
                    cached = last.get('cached_input_tokens', 0)
                    rows.append(dict(agent='codex', model=model, t=ts(o['timestamp']), session=Path(f).stem, long=False,
                                     input=last['input_tokens'] - cached, input_total=last['input_tokens'],
                                     cache_write_5m=last.get('cache_write_input_tokens', 0), cache_write_1h=0,
                                     cache_read=cached, output=last['output_tokens'],
                                     reasoning=last.get('reasoning_output_tokens', 0), web_search=0))
        if cwd and Path(cwd).resolve() == ROOT.resolve() and rows:
            used += 1
            s = sum(r['input_total'] + r['output'] for r in rows)
            checks.append(dict(session=Path(f).stem, sum_of_requests=s, logged_total=final['total_tokens'] if final else None))
            for r in rows:
                inp = r.pop('input_total')
                th = PRICES.get(r['model'], {}).get('long_context_threshold_input')
                r['long'] = bool(th and inp > th)
            out += rows
    return out, used, checks


# ---------------------------------------------------------------- pricing
def nbp_rates(d0, d1):
    cache = OUT / 'nbp_usd.json'
    rates = json.loads(cache.read_text(encoding='utf-8')) if cache.exists() else {}
    try:
        url = f'https://api.nbp.pl/api/exchangerates/rates/a/usd/{(d0 - timedelta(days=10)).isoformat()}/{d1.isoformat()}/?format=json'
        with urllib.request.urlopen(url, timeout=20) as r:
            for x in json.load(r)['rates']:
                rates[x['effectiveDate']] = dict(mid=x['mid'], table=x['no'])
    except OSError as e:                      # offline: use the cached publications, say so
        print('NBP offline, cached rates used:', e)
    if rates:
        OUT.mkdir(parents=True, exist_ok=True)
        cache.write_text(json.dumps(dict(sorted(rates.items())), indent=1), encoding='utf-8')
    return rates


def rate_for(rates, d):
    k = max(k for k in rates if k <= d.isoformat())
    return k, rates[k]['mid'], rates[k]['table']


def usd(r):
    p = PRICES.get(r['model'])
    if not p:
        return None
    lc = p.get('long_context', {}) if r['long'] else {}
    g = lambda k, fallback=None: lc.get(k, p.get(k, p.get(fallback) if fallback else 0))
    total = (r['input'] * g('input') + r['cache_write_5m'] * g('cache_write_5m', 'input') +
             r['cache_write_1h'] * g('cache_write_1h', 'input') + r['cache_read'] * g('cache_read') +
             r['output'] * g('output')) / 1e6
    return total + r['web_search'] * p.get('web_search_per_1000', 0) / 1000


# ---------------------------------------------------------------- sprints
def sprint_ends():
    log = subprocess.run(['git', 'log', '--reverse', '--format=%aI\t%s'], cwd=ROOT, capture_output=True, text=True,
                         encoding='utf-8').stdout.splitlines()
    ends = {}
    for line in log:
        t, s = line.split('\t', 1)
        m = re.match(r'^([A-Z][A-Z0-9+\-]*)(?: checkpoint)?:', s)
        if m:
            ends[m.group(1)] = ts(t)
    return sorted(((t, k) for k, t in ends.items()), key=lambda x: x[0])


def generations():
    """GPU generation counts and seconds from the sprint ledgers that exist (older sprints did not log them)."""
    g = {}
    for f in sorted(glob.glob(str(ROOT / 'reports/*/data/concepts.json'))):
        d = json.loads(Path(f).read_text(encoding='utf-8'))
        sp = Path(f).parents[1].name
        g.setdefault(sp, {})['images'] = len(d)
        g[sp]['image_gpu_seconds'] = round(sum(x.get('seconds') or 0 for x in d), 1)
    for f in sorted(glob.glob(str(ROOT / 'reports/*/data/tts_log.jsonl'))):
        rows = [json.loads(l) for l in Path(f).read_text(encoding='utf-8').splitlines() if l.strip()]
        sp = Path(f).parents[1].name
        g.setdefault(sp, {})['voice_clips'] = len(rows)
        g[sp]['voice_gpu_seconds'] = round(sum(x.get('gen_s', 0) for x in rows), 1)
    for f in sorted(glob.glob(str(ROOT / 'reports/*/data/gpu_jobs.jsonl'))):
        rows = [json.loads(l) for l in Path(f).read_text(encoding='utf-8').splitlines() if l.strip()]
        sp = Path(f).parents[1].name
        for x in rows:
            k = x.get('kind', 'other')
            g.setdefault(sp, {})[f'{k}_jobs'] = g.get(sp, {}).get(f'{k}_jobs', 0) + 1
            g[sp][f'{k}_gpu_seconds'] = round(g[sp].get(f'{k}_gpu_seconds', 0) + x.get('seconds', 0), 1)
            if x.get('energy_wh') is not None:
                g[sp]['energy_wh_measured'] = round(g[sp].get('energy_wh_measured', 0) + x['energy_wh'], 2)
    return g


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--current', default='U07', help='sprint label for usage after the last sprint commit')
    ap.add_argument('--actual-pln', type=float, default=0.0, help='actual additional API charges (invoices), if any')
    a = ap.parse_args()
    cl, n_cl_files = claude_requests()
    cx, n_cx, checks = codex_requests()
    reqs = cl + cx
    ends = sprint_ends()
    rates = nbp_rates(min(r['t'] for r in reqs).date(), datetime.now(timezone.utc).date())
    agg = defaultdict(lambda: dict(requests=0, sessions=set(), usd=0.0, pln=0.0, **{c: 0 for c in CATS}, reasoning=0, web_search=0,
                                   unpriced_requests=0, first=None, last=None))
    for r in reqs:
        sp = next((k for t, k in ends if t >= r['t']), a.current)
        key = (sp, r['agent'], r['model'])
        x = agg[key]
        x['requests'] += 1
        x['sessions'].add(r['session'])
        for c in CATS + ['reasoning', 'web_search']:
            x[c] += r[c]
        v = usd(r)
        if v is None:
            x['unpriced_requests'] += 1
        else:
            d, mid, _ = rate_for(rates, r['t'].date())
            x['usd'] += v
            x['pln'] += v * mid
        x['first'] = min(x['first'] or r['t'], r['t'])
        x['last'] = max(x['last'] or r['t'], r['t'])
    order = [k for _, k in ends] + [a.current]
    rows, cum = [], 0.0
    for key in sorted(agg, key=lambda k: (order.index(k[0]) if k[0] in order else 99, k[1], k[2])):
        x = agg[key]
        cum += x['pln']
        rows.append(dict(sprint=key[0], agent=key[1], model=key[2], requests=x['requests'], sessions=len(x['sessions']),
                         input_uncached=x['input'], cache_write_5m=x['cache_write_5m'], cache_write_1h=x['cache_write_1h'],
                         cache_read=x['cache_read'], output=x['output'], of_which_reasoning=x['reasoning'],
                         total_tokens=sum(x[c] for c in CATS), web_searches=x['web_search'],
                         hypothetical_usd=round(x['usd'], 2), hypothetical_pln=round(x['pln'], 2),
                         cumulative_project_pln=round(cum, 2), unpriced_requests=x['unpriced_requests'],
                         first_utc=x['first'].isoformat(timespec='seconds'), last_utc=x['last'].isoformat(timespec='seconds')))
    by_sprint = defaultdict(float)
    for r in rows:
        by_sprint[r['sprint']] += r['hypothetical_pln']
    k_last, mid_last, tab_last = rate_for(rates, datetime.now(timezone.utc).date())
    report = dict(
        schema='ds.costs.v1', generated_utc=datetime.now(timezone.utc).isoformat(timespec='seconds'),
        definitions=dict(total_tokens='input_uncached + cache_write_5m + cache_write_1h + cache_read + output (reasoning is inside output)',
                         hypothetical='value of the logged tokens at public list API prices; NOT money paid',
                         actual_additional_api_pln='invoiced API charges outside subscriptions'),
        sources=dict(claude_logs=f'~/.claude/projects/<repo> ({n_cl_files} plików)', codex_sessions=n_cx, codex_checks=checks,
                     pricing={m: dict(source=p['source'], checked=p['checked']) for m, p in PRICES.items()},
                     fx=dict(source='NBP tabela A, https://api.nbp.pl/api/exchangerates/rates/a/usd/',
                             rule='kurs średni z dnia żądania lub ostatniej publikacji przed nim', latest=dict(date=k_last, mid=mid_last, table=tab_last))),
        rows=rows,
        per_sprint_pln={k: round(v, 2) for k, v in sorted(by_sprint.items(), key=lambda kv: order.index(kv[0]) if kv[0] in order else 99)},
        total_hypothetical_pln=round(cum, 2),
        actual_additional_api_pln=a.actual_pln,
        subscriptions='NOT PROVIDED (właściciel nie podał kosztów abonamentów). Plan Codex odczytany z logu: ' + ', '.join(sorted(x for x in PLANS if x)),
        generations=generations(),
        energy='NOT AVAILABLE dla historii; od U07 gpu_guard zapisuje pobór mocy GPU (power.draw) i energia zadań GPU jest liczona w gpu_jobs.jsonl',
    )
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'token_costs.json').write_text(json.dumps(report, ensure_ascii=False, indent=1), encoding='utf-8')
    with (OUT / 'token_costs.csv').open('w', newline='', encoding='utf-8') as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0]))
        w.writeheader()
        w.writerows(rows)
    for r in rows:
        print(f"{r['sprint']:<14}{r['agent']:<12}{r['model']:<16}{r['requests']:>6} req {r['total_tokens']:>13,} tok "
              f"{r['hypothetical_pln']:>10,.2f} PLN  (cum {r['cumulative_project_pln']:,.2f})")
    print('TOTAL', report['total_hypothetical_pln'], 'PLN; Codex checks', checks)


if __name__ == '__main__':
    main()

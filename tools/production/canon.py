#!/usr/bin/env python3
"""Canonical character registry (CP051, Claude) - ONE CANONICAL PRODUCTION MODEL PER CHARACTER.

The registry is the `characters` section of the existing asset catalogue reports/catalog/catalog_meta.json (the same file
that feeds the Mr. Mak model library); it is not a second database. Hand-written fields: character id, statuses,
candidates, superseded versions, notes. Machine fields (`auto`) are refreshed from the Unity project by `build`.

  python tools/production/canon.py build            refresh GUID / source FBX / controller / avatar / materials / textures / commit
  python tools/production/canon.py check            0 ERROR required: one ACTIVE_PRODUCTION per character, GUIDs match .meta,
                                                     files exist, valid statuses, no ARCHIVE/PURGE model marked active
  python tools/production/canon.py gate <CHAR> [--agent CLA|COD]
                                                     the mandatory pre-work gate (skills ds-character-integration-gate,
                                                     ds-roadmap-execution): registry entry, live GUIDs, Character Factory
                                                     clone state for the same files, open reservations
  python tools/production/canon.py reserve <CHAR> --agent CLA|COD --scope "..." [--release]
"""
import argparse, json, re, subprocess, sys
from datetime import date
from pathlib import Path

import sys as _sys; _sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools' / 'ops')); import studio_paths as SP  # noqa: E402 (CP059 studio layout)
ROOT = Path(__file__).resolve().parents[2]
CAT = ROOT / 'reports' / 'catalog' / 'catalog_meta.json'
UP = ROOT / 'Unity' / 'DUNGEON SOVEREIGN'
DS = 'Assets/DungeonSovereign/'
CF = SP.CF_CLONE
RES = ROOT / 'docs' / 'production' / 'reservations.json'
STATUSES = ['ACTIVE_PRODUCTION', 'CURRENT_CANDIDATE', 'ART_REVIEW_REQUIRED', 'LEGACY_REFERENCE_ONLY', 'ARCHIVE_ONLY', 'PURGE_CANDIDATE']
GUID = re.compile(r'guid: ([0-9a-f]{32})')
_map = None


def guid_map():
    global _map
    if _map is None:
        _map = {}
        for m in (UP / 'Assets').rglob('*.meta'):
            try:
                g = GUID.search(m.read_text(encoding='utf-8', errors='ignore')[:400])
            except OSError:
                continue
            if g:
                _map[g.group(1)] = m.relative_to(UP).as_posix()[:-5]
    return _map


def git(*a, cwd=ROOT):
    return subprocess.run(['git', *a], cwd=cwd, capture_output=True, text=True, encoding='utf-8').stdout.strip()


def meta_guid(asset):
    p = UP / (asset + '.meta')
    if not p.is_file():
        return None
    g = GUID.search(p.read_text(encoding='utf-8', errors='ignore'))
    return g.group(1) if g else None


def refs(asset):
    p = UP / asset
    if not p.is_file():
        return []
    gm = guid_map()
    return [gm[g] for g in dict.fromkeys(GUID.findall(p.read_text(encoding='utf-8', errors='ignore'))) if g in gm]


def auto(prefab):
    """Machine fields of one prefab (path under Assets/DungeonSovereign/)."""
    a = DS + prefab
    r = refs(a)
    mats = [x for x in r if x.endswith('.mat')]
    tex = sorted({t for m in mats for t in refs(m) if t.lower().endswith(('.png', '.tga', '.jpg', '.exr'))})
    models = [x for x in r if x.lower().endswith(('.fbx', '.glb', '.obj'))]
    rel = (UP / a).relative_to(ROOT).as_posix()
    tracked = bool(git('ls-files', '--', rel))
    return {
        'exists': (UP / a).is_file(), 'guid': meta_guid(a), 'git_tracked': tracked,
        'commit': git('log', '-1', '--format=%h %ad', '--date=short', '--', rel) if tracked else 'LOCAL (gitignored, backup STUDIO/08_LEGACY_ARCHIVE when retired)',
        'source_models': [m.replace(DS, '') for m in models][:6],
        'controller': next((x.replace(DS, '') for x in r if x.endswith(('.controller', '.overrideController'))), None),
        'materials': [m.replace(DS, '') for m in mats][:12], 'textures': [t.replace(DS, '') for t in tex][:16],
        'equipment_prefabs': [x.replace(DS, '') for x in r if x.endswith('.prefab')][:12],
    }


def load():
    return json.loads(CAT.read_text(encoding='utf-8'))


def save(d):
    CAT.write_text(json.dumps(d, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')


def models_of(c):
    yield 'active', c.get('active') or {}
    for k in ('candidates', 'superseded'):
        for m in c.get(k) or []:
            yield k, m


def build(_):
    d = load()
    for c in d.get('characters', []):
        for _, m in models_of(c):
            if m.get('prefab'):
                m['auto'] = auto(m['prefab'])
    d['registry_updated'] = date.today().isoformat()
    save(d)
    print(f'registry: {len(d.get("characters", []))} characters refreshed')
    return check(_)


def check(_):
    d = load()
    err, warn = [], []
    ids = set()
    for c in d.get('characters', []):
        cid = c.get('character_id')
        if cid in ids:
            err.append(f'{cid}: duplicate character id')
        ids.add(cid)
        act = c.get('active') or {}
        if act and act.get('status') != 'ACTIVE_PRODUCTION':
            err.append(f'{cid}: active model status {act.get("status")}')
        n_act = sum(1 for _, m in models_of(c) if m.get('status') == 'ACTIVE_PRODUCTION')
        if n_act > 1:
            err.append(f'{cid}: {n_act} models marked ACTIVE_PRODUCTION')
        for kind, m in models_of(c):
            st = m.get('status')
            if st and st not in STATUSES:
                err.append(f'{cid}/{m.get("asset_id")}: unknown status {st}')
            au = m.get('auto') or {}
            if m.get('prefab') and st not in ('ARCHIVE_ONLY',):
                if not au.get('exists'):
                    (err if kind == 'active' else warn).append(f'{cid}/{m.get("asset_id")}: prefab missing {m["prefab"]}')
                elif m.get('guid') and au.get('guid') != m['guid']:
                    err.append(f'{cid}/{m.get("asset_id")}: GUID changed {m["guid"]} -> {au.get("guid")}')
            if kind == 'active' and st in ('ARCHIVE_ONLY', 'PURGE_CANDIDATE', 'LEGACY_REFERENCE_ONLY'):
                err.append(f'{cid}: active model is {st}')
    for e in err:
        print('ERROR', e)
    for w in warn:
        print('WARN ', w)
    print(f'CANON {len(ids)} characters: {len(err)} ERROR, {len(warn)} WARN')
    return 1 if err else 0


def cf_state(paths):
    if not CF.is_dir():
        return ['Character Factory clone not found: NOT AVAILABLE']
    out = [f'CF clone {CF.name}: branch {git("rev-parse", "--abbrev-ref", "HEAD", cwd=CF)} HEAD {git("rev-parse", "--short", "HEAD", cwd=CF)} '
           f'({git("log", "-1", "--format=%ad", "--date=iso", cwd=CF)})']
    st = git('status', '--porcelain', '--untracked-files=all', cwd=CF).splitlines()
    for p in paths:
        stem = Path(p).parent.name if p.endswith('.prefab') else Path(p).stem
        hits = [s for s in st if stem and stem in s]
        if hits:
            out.append(f'  ACTIVE CODEX WORK touching {stem}: {len(hits)} changes, e.g. {hits[0][:110]}')
        cfp = CF / 'Unity' / 'DUNGEON SOVEREIGN' / (DS + p)
        mp = UP / (DS + p)
        if cfp.is_file() and mp.is_file() and cfp.stat().st_mtime > mp.stat().st_mtime + 60:
            out.append(f'  NEWER IN CF: {p} (clone {date.fromtimestamp(cfp.stat().st_mtime)})')
    recent = git('log', '-5', '--format=%h %ad %s', '--date=short', cwd=CF).splitlines()
    out += ['  recent CF commits:'] + [f'    {x[:120]}' for x in recent]
    return out


def gate(a):
    d = load()
    c = next((c for c in d.get('characters', []) if c['character_id'] == a.char.upper()), None)
    if not c:
        print(f'{a.char}: not in the registry -> add it before any work (no unregistered model may be edited)')
        return 1
    print(f'== GATE {c["character_id"]} · {c.get("name")} · {c.get("role")}')
    for kind, m in models_of(c):
        au = m.get('auto') or {}
        live = meta_guid(DS + m['prefab']) if m.get('prefab') else None
        ok = 'OK' if (not m.get('guid') or live == m.get('guid')) else f'GUID MISMATCH (live {live})'
        print(f'  [{kind:10}] {m.get("status"):22} {m.get("asset_id")}  {m.get("prefab") or "-"}  guid {m.get("guid") or "-"} {ok}')
        if kind == 'active' and au:
            print(f'      source {au.get("source_models")} controller {au.get("controller")} commit {au.get("commit")}')
    paths = [m['prefab'] for _, m in models_of(c) if m.get('prefab')] + [s for m in [c.get('active') or {}] for s in (m.get('auto') or {}).get('source_models') or []]
    for line in cf_state(paths):
        print(line)
    rs = json.loads(RES.read_text(encoding='utf-8')) if RES.is_file() else {}
    r = rs.get(c['character_id'])
    print(f'  reservation: {r if r else "none"}')
    if r and a.agent and r.get('agent') != a.agent:
        print(f'  STOP: reserved by {r["agent"]} ({r.get("scope")}) - pick another character or agree the hand-over')
        return 2
    print('  next: reserve the scope (canon.py reserve), work on an isolated candidate, never on ARCHIVE_ONLY / PURGE_CANDIDATE models')
    return 0


def reserve(a):
    rs = json.loads(RES.read_text(encoding='utf-8')) if RES.is_file() else {}
    k = a.char.upper()
    if a.release:
        rs.pop(k, None)
    else:
        if k in rs and rs[k].get('agent') != a.agent:
            print(f'{k} reserved by {rs[k]["agent"]}: {rs[k].get("scope")}')
            return 2
        rs[k] = {'agent': a.agent, 'scope': a.scope, 'date': date.today().isoformat()}
    RES.write_text(json.dumps(rs, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(f'{k}: ' + ('released' if a.release else f'reserved by {a.agent} ({a.scope})'))
    return 0


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    sp = ap.add_subparsers(dest='cmd', required=True)
    sp.add_parser('build'); sp.add_parser('check')
    g = sp.add_parser('gate'); g.add_argument('char'); g.add_argument('--agent')
    r = sp.add_parser('reserve'); r.add_argument('char'); r.add_argument('--agent', required=True); r.add_argument('--scope', default=''); r.add_argument('--release', action='store_true')
    a = ap.parse_args()
    sys.exit({'build': build, 'check': check, 'gate': gate, 'reserve': reserve}[a.cmd](a))

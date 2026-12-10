"""Production Intelligence · status consistency check (U09 continuation, GD section 9).

python tools/consistency_check.py <Uxx>          # prints findings, writes reports/<Uxx>/data/consistency.json
(also called by tools/report_intel.py, which adds the findings to 14_OPEN_TASKS.md and the HTML open-tasks section)

Compares the manually written intel (requirements, next_sprint, summary) with facts measured on disk:
  * asset stage manifest reports/<S>/data/night/NIGHT_PRODUCTION_RESULTS.json (Meshy factory, per asset);
  * the installed animation library (Assets/DungeonSovereign/Art/Animation/Library) and its catalog;
  * prefabs that exist in the Unity project;
  * owner decisions in docs/DECISIONS.md (ARCHIVE / ACCEPT_ART_SOURCE / REJECT_ART).
Each finding: severity (ERROR = a statement contradicted by a fact, WARN = probably stale), where, message, fact.
Nothing is rewritten automatically: the intel author fixes the source, the next report shows the result.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign'
DONE = {'COMPLETE', 'ACCEPT_TECH', 'ACCEPT_ART', 'ARCHIVED'}
ID_RE = re.compile(r'\b(?:LDR|CRYPT|CRE|ARM|HERO|DS)[-_][A-Z0-9][A-Z0-9_-]*\b')
# phrases that claim something is missing, with the fact that would contradict them
STALE = [
    (re.compile(r'pobiera właściciel|pobrać bibliotek|do pobrania|download', re.I), 'anim_library', 'biblioteka animacji jest zainstalowana'),
    (re.compile(r'wybór peleryny|peleryn[ay] A/B', re.I), 'cape_decided', 'peleryna rozstrzygnięta decyzją właściciela (Meshy CAPE = ACCEPT_ART_SOURCE)'),
    (re.compile(r'\brig DS\b|rig Death Sovereign|rig i animacje DS', re.I), 'ds_rig', 'rig DS istnieje (Humanoid, prefab DSM, nagranie Play Mode)'),
    (re.compile(r'filmy z animacji|wideo z animacji|brak (?:filmów|wideo)', re.I), 'videos', 'w paczce są nagrania Play Mode'),
]
GROUP_REQ = {'LEGENDARY_LEADERS': 'U09-CHR-LEG', 'CRYPT_LORDS': 'U09-CHR-LEG', 'CREATURES': 'U09-CHR-LEG', 'ARMORY': 'U09-EQ', 'HERO_FACTORY': 'U09-EQ'}


def jload(p, default=None):
    try:
        return json.loads(Path(p).read_text(encoding='utf-8-sig'))
    except Exception:
        return default


def facts(sprint):
    lib = UNITY / 'Art' / 'Animation' / 'Library'
    n_fbx = sum(1 for _ in lib.rglob('*.fbx')) if lib.exists() else 0
    dec = (ROOT / 'docs' / 'DECISIONS.md').read_text(encoding='utf-8') if (ROOT / 'docs' / 'DECISIONS.md').exists() else ''
    res = jload(ROOT / 'reports' / sprint / 'data' / 'night' / 'NIGHT_PRODUCTION_RESULTS.json', {}) or {}
    pf = UNITY / 'Prefabs' / 'Characters' / 'Unique'
    return dict(
        anim_library=n_fbx > 50, anim_library_fbx=n_fbx,
        cape_decided=bool(re.search(r'CAPE[^\n]{0,80}ACCEPT_ART_SOURCE|ACCEPT_ART_SOURCE[^\n]{0,80}CAPE', dec)),
        ds_rig=(pf / 'PF_U09_DSM_Armed.prefab').exists() or (pf / 'PF_U09_DSM_Body.prefab').exists(),
        assets={a['asset_id']: a for a in res.get('assets', [])},
        videos=sum(1 for _ in (ROOT / 'reports' / sprint).rglob('*playmode*.mp4')) >= 3,
        archived=set(re.findall(r'\b(DS[- ]?V4|DSN v1|DSN_v1)\b[^\n]{0,40}ARCHIVE', dec)),
    )


def check(sprint, intel=None):
    base = ROOT / 'reports' / sprint / 'intel'
    intel = intel or {k: jload(base / f'{k}.json') for k in ('requirements', 'next_sprint', 'summary')}
    F = facts(sprint)
    out = []

    def add(sev, where, msg, fact):
        out.append(dict(severity=sev, where=where, message=msg, fact=fact))

    reqs = intel.get('requirements') or []
    texts = []
    for r in reqs:
        if r.get('status') in DONE:
            continue
        texts.append((f"requirements/{r.get('id')}", ' '.join(str(r.get(k) or '') for k in ('goal', 'remaining', 'deps', 'limits'))))
    ns = intel.get('next_sprint') or {}
    for k in ('blockers', 'backlog', 'deps'):
        for i, t in enumerate(ns.get(k) or []):
            texts.append((f'next_sprint/{k}[{i}]', str(t)))
    for i, t in enumerate((intel.get('summary') or {}).get('not_done') or []):
        texts.append((f'summary/not_done[{i}]', str(t)))

    for where, t in texts:
        for rx, key, fact in STALE:
            if rx.search(t) and F.get(key):
                extra = f' ({F["anim_library_fbx"]} FBX)' if key == 'anim_library' else ''
                add('ERROR', where, f'nieaktualne: „{rx.search(t).group(0)}”', fact + extra)
        for aid in set(ID_RE.findall(t)):
            a = F['assets'].get(aid)
            if a and str(a.get('status', '')).startswith('UNITY') and re.search(r'w produkcji|do zrobienia|przyszł|TODO|NOT STARTED', t, re.I):
                add('ERROR', where, f'{aid} opisany jako przyszłe zadanie', f'{aid}: {a["status"]}')
    # requirement NOT STARTED while its group already has assets in Unity
    by_req = {}
    for a in F['assets'].values():
        rq = GROUP_REQ.get(a.get('group'))
        if rq and str(a.get('status', '')).startswith('UNITY'):
            by_req[rq] = by_req.get(rq, 0) + 1
    for r in reqs:
        n = by_req.get(r.get('id'), 0)
        if r.get('status') == 'NOT STARTED' and n:
            add('ERROR', f"requirements/{r.get('id')}", 'status NOT STARTED', f'{n} assetów tej grupy jest już w Unity')
    # assets: SOURCE_ONLY while a Unity prefab exists
    for aid, a in F['assets'].items():
        p = a.get('unity_prefab') or ''
        if str(a.get('status')) == 'SOURCE_ONLY' and p and (UNITY / p).exists():
            add('ERROR', f'night/{aid}', 'status SOURCE_ONLY', f'istnieje prefab {p}')
    return out


def main():
    S = sys.argv[1] if len(sys.argv) > 1 else 'U09'
    res = check(S)
    p = ROOT / 'reports' / S / 'data' / 'consistency.json'
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(json.dumps(dict(sprint=S, findings=res), ensure_ascii=False, indent=1), encoding='utf-8')
    for f in res:
        print(f"{f['severity']:5} {f['where']}: {f['message']} -> {f['fact']}")
    print(f'CONSISTENCY {S}: {sum(f["severity"] == "ERROR" for f in res)} ERROR, {sum(f["severity"] == "WARN" for f in res)} WARN -> {p.relative_to(ROOT)}')


if __name__ == '__main__':
    main()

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
import datetime as dt
import json
import re
import subprocess
import sys
import zipfile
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
    (re.compile(r'integracj\w* DSM[^.;]{0,40}(?:Sal\w* Tronow|tron)', re.I), 'dsm_throne', 'scena tronu z DSM i intro istnieją (U09_ThroneOfEternalWinter_DSM)'),
    (re.compile(r'nowe postacie', re.I), 'new_characters', 'postacie Meshy są w Unity'),
    (re.compile(r'\bVoid Lord\b[^.;]{0,30}(?:przyszł|do wygenerowania|nie (?:wygenerowan|rozpocz))', re.I), 'void_lord', 'Void Lord (CRYPT-007) jest w Unity'),
]
# narrative fields: a phrase is stale only when it sits in a "not started / not done" context
NEG_CTX = re.compile(r'(?:nie rozpocz\w*|nie wykonan\w*|brak|do zrobienia|nie zrobion\w*|niewykonan\w*)[^.]{0,160}', re.I)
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
        dsm_throne=(UNITY / 'Scenes' / 'Dungeon' / 'U09_ThroneOfEternalWinter_DSM.unity').exists(),
        new_characters=sum(1 for a in res.get('assets', []) if str(a.get('status', '')).startswith('UNITY')) > 0,
        void_lord=str(({a['asset_id']: a for a in res.get('assets', [])}.get('CRYPT-007') or {}).get('status', '')).startswith('UNITY'),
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
    summ = intel.get('summary') or {}
    for i, t in enumerate(summ.get('not_done') or []):
        texts.append((f'summary/not_done[{i}]', str(t)))
    # narrative fields (executive summary, director answers): only their "not started / not done" clauses
    narr = [('summary/state_after', summ.get('state_after') or '')] + [(f'summary/director_answers/{k}', str(v)) for k, v in (summ.get('director_answers') or {}).items()]
    for where, t in narr:
        for m in NEG_CTX.finditer(t):
            texts.append((where, m.group(0)))
    # HANDOFF: only the current sprint belongs there; older sprints go to docs/handoff/
    hp = ROOT / 'HANDOFF.md'
    if hp.exists():
        for m in re.finditer(r'^# Handoff · (U\d+|SPRINT-\d+|S\d+)\b', hp.read_text(encoding='utf-8'), re.M):
            if m.group(1) != sprint:
                add('ERROR', 'HANDOFF.md', f'sekcja historyczna „{m.group(0)[2:40]}” przedstawiona jako bieżący handoff', 'przenieś do docs/handoff/')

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


def _git(*a):
    try:
        return subprocess.check_output(['git', *a], cwd=ROOT, timeout=30, stderr=subprocess.DEVNULL).decode().strip()
    except Exception:
        return ''


def _utc(s):
    try:
        return dt.datetime.fromisoformat(str(s).replace('Z', '+00:00')[:32].split('.')[0] + ('+00:00' if 'Z' in str(s) or '+' not in str(s)[19:] else str(s)[-6:]))
    except Exception:
        return None


def check_package(sprint):
    """Archive-level checks on what is actually delivered (after report_intel --all / export-review)."""
    out = []

    def add(sev, where, msg, fact):
        out.append(dict(severity=sev, where=where, message=msg, fact=fact))

    pkg = ROOT / 'reports' / sprint / 'package'
    man = jload(pkg / 'PACKAGE_MANIFEST.json', {}) or {}
    head = _git('rev-parse', 'HEAD')
    # 1. tests newer than the last code change (C# under Assets) and present at all
    t = jload(pkg / 'tests' / 'test-unity.json', {}) or {}
    tu = _utc(t.get('utc'))
    scripts = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign' / 'Scripts'
    newest = max((f.stat().st_mtime for f in scripts.rglob('*.cs')), default=0)
    newest_dt = dt.datetime.fromtimestamp(newest, dt.timezone.utc) if newest else None
    if not tu:
        add('ERROR', 'tests/test-unity.json', 'brak wyniku testów w paczce', 'uruchom tools/test-unity.ps1 -Out reports/<S>/data/test-unity.json')
    elif newest_dt and tu < newest_dt:
        add('ERROR', 'tests/test-unity.json', f'testy z {tu.isoformat()} są starsze niż ostatnia zmiana kodu C#', f'najnowszy plik .cs: {newest_dt.isoformat(timespec="seconds")}')
    if t and any((v or {}).get('status') != 'PASS' for v in (t.get('steps') or {}).values()):
        add('WARN', 'tests/test-unity.json', 'nie wszystkie kroki testów PASS', ', '.join(f'{k}={v.get("status")}' for k, v in t['steps'].items()))
    # 2. commit identity: manifest = export = current HEAD (or an ancestor of it: report-data commit on top)
    pc = (man.get('git') or {}).get('production_commit', '')
    if not pc:
        add('ERROR', 'PACKAGE_MANIFEST.json', 'brak commitu produkcyjnego w manifeście', 'report_intel zapisuje git.production_commit')
    elif head and pc != head and subprocess.run(['git', 'merge-base', '--is-ancestor', pc, head], cwd=ROOT).returncode != 0:
        add('ERROR', 'PACKAGE_MANIFEST.json', f'commit raportu {pc[:8]} nie jest przodkiem HEAD {head[:8]}', 'raport z innej gałęzi lub nieaktualny')
    # 3. delivered archives: GIT_INFO commit, companion films, counts, links
    out_dir = ROOT / 'exports' / 'review'
    main_zip = out_dir / f'DUNGEON_SOVEREIGN_{sprint}_REVIEW.zip'
    vid_zip = out_dir / f'DUNGEON_SOVEREIGN_{sprint}_REVIEW_VIDEOS.zip'
    if not main_zip.exists():
        add('ERROR', main_zip.name, 'brak archiwum REVIEW', 'report_intel --all')
        return out
    with zipfile.ZipFile(main_zip) as z:
        names = set(z.namelist())
        gi = z.read('GIT_INFO.md').decode('utf-8') if 'GIT_INFO.md' in names else ''
        m = re.search(r'\b([0-9a-f]{40})\b', gi)
        if not m:
            add('ERROR', f'{main_zip.name}/GIT_INFO.md', 'brak identyfikatora commitu', '')
        elif pc and m.group(1) != pc:
            add('ERROR', f'{main_zip.name}/GIT_INFO.md', f'GIT_INFO {m.group(1)[:8]} ≠ manifest {pc[:8]}', 'paczka i ZIP z różnych commitów')
        comp = json.loads(z.read('VIDEO_COMPANION.json')) if 'VIDEO_COMPANION.json' in names else None
        zman = json.loads(z.read('PACKAGE_MANIFEST.json')) if 'PACKAGE_MANIFEST.json' in names else {}
        if zman.get('generated_utc') != man.get('generated_utc'):
            add('ERROR', main_zip.name, 'ZIP zawiera inną generację paczki niż reports/<S>/package', f'{zman.get("generated_utc")} ≠ {man.get("generated_utc")}')
        # markdown links inside the archive
        for n in sorted(x for x in names if x.endswith('.md')):
            for ref in re.findall(r'\]\(([^)#\s]+)\)', z.read(n).decode('utf-8', 'replace')):
                if '://' in ref or ref.startswith('mailto:'):
                    continue
                tgt = str(Path(n).parent / ref).replace('\\', '/').lstrip('./')
                if tgt not in names and not (comp and tgt in comp.get('files', [])):
                    add('WARN', f'{main_zip.name}/{n}', f'odnośnik do nieistniejącego pliku: {ref}', '')
    if comp:
        if not vid_zip.exists():
            add('ERROR', vid_zip.name, 'raport wymaga archiwum filmów, którego nie ma', f'{len(comp["files"])} filmów')
        else:
            with zipfile.ZipFile(vid_zip) as z:
                have = {n for n in z.namelist() if n != 'MANIFEST.json'}
            miss, extra = set(comp['files']) - have, have - set(comp['files'])
            if miss or extra:
                add('ERROR', vid_zip.name, f'VIDEO_COMPANION ≠ archiwum: brak {len(miss)}, nadmiar {len(extra)}', ', '.join(sorted(miss)[:5]))
            if comp.get('archive_sha256'):
                import hashlib
                h = hashlib.sha256(vid_zip.read_bytes()).hexdigest()
                if h != comp['archive_sha256']:
                    add('ERROR', vid_zip.name, 'suma SHA-256 archiwum filmów różni się od zapisanej w VIDEO_COMPANION.json', 'archiwum z innej generacji')
    return out


def main():
    S = sys.argv[1] if len(sys.argv) > 1 else 'U09'
    if '--package' in sys.argv:
        res = check_package(S)
        for f in res:
            print(f"{f['severity']:5} {f['where']}: {f['message']} -> {f['fact']}")
        print(f'PACKAGE CONSISTENCY {S}: {sum(f["severity"] == "ERROR" for f in res)} ERROR, {sum(f["severity"] == "WARN" for f in res)} WARN')
        return 1 if any(f['severity'] == 'ERROR' for f in res) else 0
    res = check(S)
    p = ROOT / 'reports' / S / 'data' / 'consistency.json'
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(json.dumps(dict(sprint=S, findings=res), ensure_ascii=False, indent=1), encoding='utf-8')
    for f in res:
        print(f"{f['severity']:5} {f['where']}: {f['message']} -> {f['fact']}")
    print(f'CONSISTENCY {S}: {sum(f["severity"] == "ERROR" for f in res)} ERROR, {sum(f["severity"] == "WARN" for f in res)} WARN -> {p.relative_to(ROOT)}')


if __name__ == '__main__':
    sys.exit(main())

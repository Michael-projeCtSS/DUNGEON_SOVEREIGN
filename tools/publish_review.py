"""GitHub Reports · publish a checkpoint to the reports repository (standard since U09 CP019).

Visibility follows the owner's decision recorded in tools/reports_repo.json (PUBLIC since 10.12.2026); a mismatch stops publishing.
LATEST ONLY (GD, U09 CP023): LATEST.md / LATEST.json / galleries/<S>/ show the current checkpoint only (the gallery folder is rebuilt
from scratch, "Co nowego" first); history = checkpoints/<S>/<CP>/ + Releases + Git history.

python tools/publish_review.py U09 CP019              # text reports + galleries -> repo, archives + films -> Release U09-CP019
python tools/publish_review.py U09 CP019 --dry-run    # build the staging tree only, publish nothing
python tools/publish_review.py U09 CP019 --no-release # repository only

Input is the package that `tools/report_intel.py <S> --all` already built and verified (reports/<S>/package,
exports/review/DUNGEON_SOVEREIGN_<S>_REVIEW*.zip). Nothing is regenerated here. Steps:
 1. consistency: intel ↔ facts (consistency_check.check) and delivered archives (check_package); any ERROR stops (--force to override);
 2. the target repository must exist and be PRIVATE (created private if missing); the game repository is never touched;
 3. staging clone in .local/reports_repo: checkpoints/<S>/<CP>/ (MD/JSON/CSV), galleries/<S>/ (JPEG previews, video frame sheets),
    costs/, manifests/, README.md, LATEST.md, LATEST.json, HANDOFF.md;
 4. privacy scan of every text file (user names, local user paths, e-mail, signatures, tokens, Meshy account id); images are re-encoded
    (no EXIF / text chunks); raw models (FBX/GLB/BLEND/OBJ, textures of commercial sources) are never copied;
 5. commit + push the reports repository;
 6. GitHub Release <S>-<CP>: REVIEW.zip, REVIEW_VIDEOS.zip, night report HTML, key films (intel/publish.json), 480p previews, SHA256SUMS.txt
    (files over 1.9 GB are split into numbered parts);
 7. verification on GitHub: visibility PRIVATE, LATEST.md and the checkpoint folder present with the same SHA, every release asset present with
    the same size; result in reports/<S>/data/publish_<CP>.json and printed links.
Works for any sprint and for Codex sessions (only gh CLI auth, git, ffmpeg, Pillow). No paid services.
"""
import argparse
import datetime as dt
import hashlib
import io
import json
import re
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REPO = 'Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS'
STAGE = ROOT / '.local' / 'reports_repo'
RELEASE_LIMIT = 1_900_000_000
TEXT = {'.md', '.json', '.csv', '.txt', '.html'}
RAW = {'.fbx', '.glb', '.gltf', '.blend', '.obj', '.usd', '.usdz', '.ma', '.mb', '.max', '.unitypackage'}
def _private_pattern():
    """Generic secrets + identifiers of this machine/account, derived at run time (never written into the repository):
    the OS user name, the git e-mail, and optional extra literals from .local/privacy_patterns.txt (one per line, gitignored)."""
    import getpass
    import os
    lits = set()
    for v in (os.environ.get('USERNAME'), os.environ.get('USER'), Path.home().name):
        if v and len(v) >= 3:
            lits.add(v)
    try:
        mail = subprocess.check_output(['git', 'config', 'user.email'], cwd=ROOT, text=True).strip()
        if mail:
            lits.add(mail); lits.add(mail.split('@')[0])
    except Exception:
        pass
    try:
        lits.add(getpass.getuser())
    except Exception:
        pass
    extra = ROOT / '.local' / 'privacy_patterns.txt'
    if extra.exists():
        lits |= {l.strip() for l in extra.read_text(encoding='utf-8').splitlines() if l.strip() and not l.startswith('#')}
    generic = (r'[a-z]:[\\/]+users[\\/]+(?!public)|signature=|[?&]sign=|ghp_[a-z0-9]{20}|gho_[a-z0-9]{20}|github_pat_|sk-[a-z0-9]{20}|'
               r'bearer\s+[a-z0-9._-]{20}|-----begin [a-z ]*private key|@gmail\.com')
    return re.compile('(?i)(' + '|'.join([re.escape(x) for x in sorted(lits)] + [generic]) + ')')


PRIVATE = _private_pattern()
sys.path.insert(0, str(ROOT / 'tools'))


def run(*cmd, cwd=None, check=True, capture=True):
    r = subprocess.run(list(cmd), cwd=cwd, text=True, encoding='utf-8', errors='replace',
                       stdout=subprocess.PIPE if capture else None, stderr=subprocess.PIPE if capture else None)
    if check and r.returncode:
        raise SystemExit(f'FAILED: {" ".join(cmd[:4])}…\n{(r.stderr or "")[-1500:]}')
    return (r.stdout or '').strip()


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()


def jload(p, default=None):
    try:
        return json.loads(Path(p).read_text(encoding='utf-8-sig'))
    except Exception:
        return default


def scrub_check(rel, data):
    m = PRIVATE.search(data)
    if m:
        raise SystemExit(f'PRIVACY STOP: {rel} contains "{m.group(0)[:24]}…". Fix the source, nothing was published.')


# ------------------------------------------------------------------ staging
def stage_repo(dry):
    if (STAGE / '.git').exists():
        if not dry:
            run('git', 'fetch', '-q', 'origin', cwd=STAGE, check=False)
            if run('git', 'ls-remote', '--heads', 'origin', 'main', cwd=STAGE, check=False):
                run('git', 'reset', '-q', '--hard', 'origin/main', cwd=STAGE)
    else:
        STAGE.parent.mkdir(parents=True, exist_ok=True)
        if STAGE.exists():
            shutil.rmtree(STAGE)
        r = subprocess.run(['gh', 'repo', 'clone', REPO, str(STAGE), '--', '-q'], text=True, capture_output=True)
        if r.returncode:
            STAGE.mkdir(parents=True)
            run('git', 'init', '-q', '-b', 'main', cwd=STAGE)
            run('git', 'remote', 'add', 'origin', f'https://github.com/{REPO}.git', cwd=STAGE)
    if not (STAGE / '.git').exists():
        run('git', 'init', '-q', '-b', 'main', cwd=STAGE)


def copy_text(src, dst):
    data = Path(src).read_bytes()
    try:
        txt = data.decode('utf-8-sig')
    except UnicodeDecodeError:
        return False
    scrub_check(str(dst.relative_to(STAGE)), txt)
    dst.parent.mkdir(parents=True, exist_ok=True)
    dst.write_text(txt, encoding='utf-8')
    return True


def jpeg(src_bytes, dst, width=1280):
    from PIL import Image
    im = Image.open(io.BytesIO(src_bytes))
    im = im.convert('RGB')
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
    dst.parent.mkdir(parents=True, exist_ok=True)
    b = io.BytesIO()
    im.save(b, 'JPEG', quality=80, optimize=True)            # no EXIF / text chunks are written
    if not dst.exists() or dst.read_bytes() != b.getvalue():
        dst.write_bytes(b.getvalue())


def video_sheet(src, dst):
    """6 evenly spaced frames, 3x2, 1600 px wide."""
    try:
        dur = float(run('ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', str(src)))
    except Exception:
        return False
    dst.parent.mkdir(parents=True, exist_ok=True)
    step = dur / 6.0
    flt = f"fps=1/{step:.3f},scale=533:-2,tile=3x2"
    r = subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-ss', f'{step / 2:.2f}', '-i', str(src), '-vf', flt, '-frames:v', '1',
                        '-q:v', '4', str(dst)], capture_output=True)
    return r.returncode == 0 and dst.exists()


def video_preview(src, dst):
    if dst.exists() and dst.stat().st_mtime >= src.stat().st_mtime:
        return True
    dst.parent.mkdir(parents=True, exist_ok=True)
    r = subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', str(src), '-vf', 'scale=-2:480', '-c:v', 'libx264', '-crf', '30',
                        '-preset', 'medium', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '96k', '-map_metadata', '-1',
                        '-movflags', '+faststart', str(dst)], capture_output=True)
    return r.returncode == 0


def build(S, CP, release_url, repo_url):
    pkg = ROOT / 'reports' / S / 'package'
    man = jload(pkg / 'PACKAGE_MANIFEST.json', {}) or {}
    git = man.get('git') or {}
    cpdir = STAGE / 'checkpoints' / S / CP
    if cpdir.exists():
        shutil.rmtree(cpdir)
    n_text = 0
    # 1. checkpoint folder: every MD/JSON/CSV of the package (data, tests, documentation), no media
    for f in sorted(pkg.rglob('*')):
        rel = f.relative_to(pkg)
        if not f.is_file() or rel.parts[0] in ('media', 'sections') or f.suffix.lower() not in TEXT - {'.html'}:
            continue
        if f.stat().st_size > 8_000_000:
            continue
        n_text += copy_text(f, cpdir / rel)
    for extra in ('consistency.json', 'consistency_package.json'):
        p = ROOT / 'reports' / S / 'data' / extra
        if p.exists():
            n_text += copy_text(p, cpdir / 'data' / extra)
    zp = ROOT / 'exports' / 'review' / f'DUNGEON_SOVEREIGN_{S}_REVIEW.zip'
    with zipfile.ZipFile(zp) as z:
        for name in ('GIT_INFO.md', 'VIDEO_COMPANION.json', 'MANIFEST.json', 'CHANGELOG.md'):
            if name in z.namelist():
                t = z.read(name).decode('utf-8')
                scrub_check(name, t)
                (cpdir / name).write_text(t, encoding='utf-8')
                n_text += 1
    # 2. galleries/<S>/: JPEG previews of every package image (deterministic names: unchanged images add nothing to Git)
    gal = STAGE / 'galleries' / S
    if gal.exists():                                  # LATEST ONLY: no stale previews; older galleries live in Git history and Releases
        shutil.rmtree(gal)
    media = jload(ROOT / 'reports' / S / 'intel' / 'media.json', []) or []
    titles = {m.get('file'): m for m in media}
    rows, sheets = [], []
    for rec in man.get('files', []):
        rel = rec['path']
        if not rel.startswith('media/'):
            continue
        src = pkg / rel
        ext = src.suffix.lower()
        info = titles.get(rec.get('source')) or {}
        if ext in ('.webp', '.png', '.jpg', '.jpeg'):
            dst = gal / Path(rel).relative_to('media').with_suffix('.jpg')
            jpeg(src.read_bytes(), dst)
            rows.append((dst.relative_to(gal).as_posix(), info.get('title') or Path(rel).stem, info.get('note') or ''))
        elif ext in ('.mp4', '.webm'):
            dst = gal / 'video_sheets' / (Path(rel).stem + '.jpg')
            if video_sheet(src, dst):
                sheets.append((dst.relative_to(gal).as_posix(), info.get('title') or Path(rel).stem, rel))
    idx = [f'# Galeria {S} · stan aktualny po {CP} (LATEST ONLY)', '', f'Tylko aktualne wersje i porównania z bieżącego checkpointu. Podglądy JPEG 1280 px z paczki REVIEW. '
           f'Pełne pliki i filmy: [Release {S}-{CP}]({release_url}). Wcześniejsze galerie: historia Git i Releases poprzednich checkpointów.', '',
           '## Filmy: plansze klatek (6 klatek równo rozłożonych)', '']
    idx += [f'### {t}\n\n`{r}`\n\n![{t}]({p})\n' for p, t, r in sheets]
    idx += ['## Obrazy', '']
    by_cat = {}
    for p, t, n in rows:
        by_cat.setdefault(p.split('/')[0], []).append((p, t, n))
    for cat, items in sorted(by_cat.items()):
        idx.append(f'### {cat} ({len(items)})\n')
        idx += [f'**{t}**' + (f' — {n}' if n else '') + f'\n\n![{t}]({p})\n' for p, t, n in items]
    (gal / 'README.md').write_text('\n'.join(idx), encoding='utf-8')
    # 3. costs/ and manifests/
    cdir = STAGE / 'costs'
    for f in ('token_costs.json', 'token_costs.csv'):
        p = ROOT / 'reports' / 'costs' / f
        if p.exists():
            copy_text(p, cdir / f)
            copy_text(p, cdir / 'history' / f'{S}_{CP}_{f}')
    for p in (ROOT / 'reports' / S / 'data' / 'night').glob('NIGHT_COSTS*'):
        copy_text(p, cdir / 'meshy' / p.name)
    mdir = STAGE / 'manifests' / S
    for p in sorted((ROOT / 'reports' / S / 'data' / 'night').glob('*')):
        if p.suffix.lower() in TEXT - {'.html'}:
            copy_text(p, mdir / 'night' / p.name)
    for name in ('assets.csv', 'assets.json', 'open_tasks.csv', 'sprint_requirements.json', 'project_status.json', 'characters.json', 'animations.json'):
        p = pkg / 'data' / name
        if p.exists():
            copy_text(p, mdir / name)
    for doc in ('BACKLOG', 'DECISIONS', 'ART', 'REPORTING_STANDARD'):
        p = ROOT / 'docs' / f'{doc}.md'
        if p.exists():
            copy_text(p, mdir / 'docs' / f'{doc}.md')
    # 4. HANDOFF, LATEST.md / LATEST.json, README.md
    copy_text(ROOT / 'HANDOFF.md', STAGE / 'HANDOFF.md')
    tests = jload(pkg / 'tests' / 'test-unity.json', {}) or {}
    cons = jload(ROOT / 'reports' / S / 'data' / 'consistency.json', {}) or {}
    consp = jload(ROOT / 'reports' / S / 'data' / 'consistency_package.json', {}) or {}
    costs = jload(ROOT / 'reports' / 'costs' / 'token_costs.json', {}) or {}
    per = costs.get('per_sprint_pln') or {}
    night = jload(ROOT / 'reports' / S / 'data' / 'night' / 'NIGHT_PRODUCTION_RESULTS.json', {}) or {}
    led = [json.loads(l) for l in (ROOT / 'reports' / S / 'data' / 'meshy' / 'meshy_ledger.jsonl').read_text(encoding='utf-8').splitlines() if l.strip()] \
        if (ROOT / 'reports' / S / 'data' / 'meshy' / 'meshy_ledger.jsonl').exists() else []
    bal = next((r.get('balance', r.get('balance_after')) for r in reversed(led) if r.get('op') == 'balance' or r.get('balance_after') is not None), None)
    now = dt.datetime.now(dt.timezone.utc).isoformat(timespec='seconds')
    base_url = f'{repo_url}/blob/main'
    latest = dict(sprint=S, checkpoint=CP, stage=man.get('stage'), published_utc=now, package_generated_utc=man.get('generated_utc'),
                  production_commit=git.get('production_commit'), production_commit_subject=git.get('production_commit_subject'),
                  game_repo='https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN',
                  tests=dict(utc=tests.get('utc'), steps={k: dict(status=v.get('status'), evidence=v.get('evidence')) for k, v in (tests.get('steps') or {}).items()}),
                  consistency=dict(intel_errors=sum(f['severity'] == 'ERROR' for f in cons.get('findings', [])),
                                   intel_warn=sum(f['severity'] == 'WARN' for f in cons.get('findings', [])),
                                   package_errors=sum(f['severity'] == 'ERROR' for f in consp.get('findings', [])),
                                   package_warn=sum(f['severity'] == 'WARN' for f in consp.get('findings', []))),
                  whats_new=dict(jload(ROOT / 'reports' / S / 'intel' / 'latest.json', {}) or {},
                                 checkpoint_cost_pln=next((x.get('cp_pln') for x in reversed(jload(ROOT / 'reports' / S / 'data' / 'checkpoints.json', []) or [])
                                                           if x.get('cp') == CP), None)),
                  # total from the cost report itself (sum of unrounded rows); summing the rounded per-sprint values drifted by 0.02 PLN
                  costs_pln=dict(hypothetical_api_value_sprint=per.get(S), hypothetical_api_value_total=costs.get('total_hypothetical_pln'),
                                 actual_extra_api_cost=0.0, note='wartość hipotetyczna wg publicznego cennika API; faktyczny koszt: abonament, 0 PLN dodatkowo'),
                  meshy=dict(balance_credits=bal, assets=len(night.get('assets', [])) if night else None),
                  links=dict(latest_md=f'{base_url}/LATEST.md', checkpoint=f'{repo_url}/tree/main/checkpoints/{S}/{CP}',
                             gallery=f'{base_url}/galleries/{S}/README.md', release=release_url),
                  files_text=n_text, gallery_images=len(rows), video_sheets=len(sheets))
    (STAGE / 'LATEST.json').write_text(json.dumps(latest, ensure_ascii=False, indent=2), encoding='utf-8')
    order = sorted(cpdir.glob('[01][0-9]_*.md'), key=lambda p: (p.name != '00_WHATS_NEW.md', p.name))
    head = [f'# Dungeon Sovereign · {S} · {CP} · {man.get("stage")} · LATEST', '',
            f'_Stan bieżący (LATEST ONLY): najpierw „Co nowego”, potem aktualny stan. Historia: [checkpoints/{S}](checkpoints/{S}) i Releases._', '',
            f'- **Opublikowano:** {now}',
            f'- **Commit produkcyjny:** `{git.get("production_commit")}` — {git.get("production_commit_subject")}',
            f'- **Testy Unity:** {tests.get("utc")} — ' + ', '.join(f'{k} {v.get("status")}' for k, v in (tests.get('steps') or {}).items()),
            f'- **Spójność:** intel {latest["consistency"]["intel_errors"]} ERROR / {latest["consistency"]["intel_warn"]} WARN; '
            f'archiwa {latest["consistency"]["package_errors"]} ERROR / {latest["consistency"]["package_warn"]} WARN',
            f'- **Koszty (PLN):** {S} {per.get(S)} (hipotetyczna wartość tokenów), projekt {latest["costs_pln"]["hypothetical_api_value_total"]}; faktyczny dodatkowy koszt API 0',
            f'- **Meshy:** saldo {bal} kredytów',
            f'- **Checkpoint:** [checkpoints/{S}/{CP}](checkpoints/{S}/{CP}) · **Galeria:** [galleries/{S}](galleries/{S}/README.md) · **Release:** {release_url}',
            '', '---', '']
    body = []
    for f in order:
        t = f.read_text(encoding='utf-8')
        # links inside sections point to package-relative files: rebase them onto the checkpoint folder
        t = re.sub(r'\]\((?!https?:|#|mailto:)([^)]+)\)', lambda m: f'](checkpoints/{S}/{CP}/{m.group(1)})', t)
        body.append(t.rstrip() + '\n\n---\n')
    (STAGE / 'LATEST.md').write_text('\n'.join(head) + '\n'.join(body), encoding='utf-8')
    hist = sorted({p.parent.name + '/' + p.name for p in (STAGE / 'checkpoints').glob('*/*') if p.is_dir()})
    readme = [f'# DUNGEON SOVEREIGN · raporty produkcyjne', '',
              'Repozytorium raportów dla właściciela i Game Directora. Kod gry: '
              '[Michael-projeCtSS/DUNGEON_SOVEREIGN](https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN).', '',
              f'**Najnowszy checkpoint:** {S} {CP} ({man.get("stage")}) — [LATEST.md](LATEST.md) · [LATEST.json](LATEST.json) · '
              f'[galeria](galleries/{S}/README.md) · [Release]({release_url})', '',
              '## Struktura', '',
              '- `LATEST.md` — najnowszy raport: „Co nowego”, potem stan aktualny (sekcje 00–14); `LATEST.json` — stan maszynowy',
              '- `HANDOFF.md` — bieżący kontekst projektu',
              '- `checkpoints/<sprint>/<CP>/` — raport checkpointu: MD, dane JSON/CSV, testy, spójność, GIT_INFO',
              '- `galleries/<sprint>/` — podglądy JPEG i plansze klatek filmów: wyłącznie stan aktualny (LATEST ONLY), przebudowywane przy każdej publikacji',
              '- `costs/` — koszty tokenów (bieżące i historia per checkpoint), Meshy',
              '- `manifests/` — manifesty assetów, statusy, kolejki, backlog i decyzje',
              '- Releases `<sprint>-<CP>` — REVIEW.zip, REVIEW_VIDEOS.zip, raport nocny HTML, filmy, podglądy 480p, SHA256SUMS.txt', '',
              'Treść: dowody produkcji, metryki i dokumentacja. Bez surowych modeli Meshy/Mixamo i innych źródeł o ograniczonej licencji.', '',
              '## Checkpointy', ''] + [f'- [{h}](checkpoints/{h})' for h in reversed(hist)]
    (STAGE / 'README.md').write_text('\n'.join(readme) + '\n', encoding='utf-8')
    # final privacy sweep over every text file of the staging tree
    for f in STAGE.rglob('*'):
        if f.is_file() and '.git' not in f.parts and f.suffix.lower() in TEXT:
            scrub_check(f.relative_to(STAGE).as_posix(), f.read_text(encoding='utf-8', errors='replace'))
        if f.is_file() and f.suffix.lower() in RAW:
            raise SystemExit(f'LICENCE STOP: raw model {f} in staging')
    return latest


# ------------------------------------------------------------------ release
def release_files(S, CP):
    out = ROOT / 'exports' / 'review'
    files = [out / f'DUNGEON_SOVEREIGN_{S}_REVIEW.zip', out / f'DUNGEON_SOVEREIGN_{S}_REVIEW_VIDEOS.zip']
    files += sorted((ROOT / 'reports' / S / 'review' / 'night').glob('*.html'))
    cfg = jload(ROOT / 'reports' / S / 'intel' / 'publish.json', {}) or {}
    key = [ROOT / p for p in cfg.get('key_videos', [])]
    prev_dir = ROOT / '.local' / 'publish_previews' / S
    previews = []
    for v in key:
        if v.exists():
            pv = prev_dir / (v.stem + '_480p.mp4')
            if video_preview(v, pv):
                previews.append(pv)
    files = [f for f in files if f.exists()] + [v for v in key if v.exists()] + previews
    for v in key + previews:     # films: no local paths in container metadata
        if v.exists():
            with open(v, 'rb') as fh:
                head = fh.read(1 << 20)
            if PRIVATE.search(head.decode('latin-1')):
                raise SystemExit(f'PRIVACY STOP: metadata of {v.name}')
    parts = []
    for f in files:
        if f.stat().st_size <= RELEASE_LIMIT:
            parts.append(f)
            continue
        with open(f, 'rb') as fh:
            i = 1
            while True:
                b = fh.read(RELEASE_LIMIT)
                if not b:
                    break
                pf = prev_dir / f'{f.name}.part{i:02d}'
                pf.write_bytes(b)
                parts.append(pf)
                i += 1
    sums = prev_dir / 'SHA256SUMS.txt'
    prev_dir.mkdir(parents=True, exist_ok=True)
    sums.write_text(''.join(f'{sha(p)}  {p.name}\n' for p in parts), encoding='utf-8')
    return parts + [sums]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('sprint')
    ap.add_argument('checkpoint', help='np. CP019')
    ap.add_argument('--dry-run', action='store_true')
    ap.add_argument('--no-release', action='store_true')
    ap.add_argument('--force', action='store_true', help='publikuj mimo błędów spójności (oznaczone w LATEST)')
    a = ap.parse_args()
    S, CP = a.sprint.upper(), a.checkpoint.upper()
    if not re.fullmatch(r'CP\d{3}', CP):
        ap.error('checkpoint w formacie CP019')
    tag = f'{S}-{CP}'
    # 1. consistency
    import consistency_check as cc
    ci, cp = cc.check(S), cc.check_package(S)
    for f in ci + cp:
        print(f"{f['severity']:5} {f['where']}: {f['message']} -> {f['fact']}")
    errs = [f for f in ci + cp if f['severity'] == 'ERROR']
    if errs and not a.force:
        raise SystemExit(f'STOP: {len(errs)} ERROR spójności. Popraw źródła i uruchom report_intel --all ponownie (albo --force).')
    # 2. repository: exists, visibility as decided by the owner (tools/reports_repo.json)
    pol = jload(ROOT / 'tools' / 'reports_repo.json', {}) or {}
    want = str(pol.get('expected_visibility', 'PRIVATE')).upper()
    vis = subprocess.run(['gh', 'repo', 'view', REPO, '--json', 'visibility,url'], text=True, capture_output=True)
    if vis.returncode:
        if a.dry_run:
            vis_d = dict(visibility=want, url=f'https://github.com/{REPO}')
        else:
            run('gh', 'repo', 'create', REPO, '--private', '--description', 'Dungeon Sovereign - production reports (private)')
            vis_d = json.loads(run('gh', 'repo', 'view', REPO, '--json', 'visibility,url'))
    else:
        vis_d = json.loads(vis.stdout)
    if vis_d['visibility'] != want:
        raise SystemExit(f'STOP: {REPO} ma widoczność {vis_d["visibility"]}, decyzja właściciela: {want} (tools/reports_repo.json). Nic nie opublikowano.')
    repo_url = vis_d['url']
    release_url = f'{repo_url}/releases/tag/{tag}'
    # 3–4. staging
    stage_repo(a.dry_run)
    latest = build(S, CP, release_url, repo_url)
    print(f'STAGING {STAGE.relative_to(ROOT)}: {latest["files_text"]} plików tekstowych, {latest["gallery_images"]} podglądów, {latest["video_sheets"]} plansz filmów')
    if a.dry_run:
        return 0
    # 5. commit + push
    run('git', 'add', '-A', cwd=STAGE)
    if run('git', 'status', '--porcelain', cwd=STAGE):
        run('git', 'commit', '-q', '-m', f'{tag}: report ({latest["stage"]}), production commit {str(latest["production_commit"])[:8]}', cwd=STAGE)
    run('git', 'push', '-q', '-u', 'origin', 'main', cwd=STAGE)
    head = run('git', 'rev-parse', 'HEAD', cwd=STAGE)
    remote = run('git', 'ls-remote', 'origin', 'refs/heads/main', cwd=STAGE).split()[0]
    if head != remote:
        raise SystemExit(f'STOP: push nie potwierdzony ({head[:8]} ≠ {remote[:8]})')
    # 6. release
    assets = []
    if not a.no_release:
        files = release_files(S, CP)
        notes = (f'{S} {CP} · {latest["stage"]}\n\nCommit produkcyjny gry: {latest["production_commit"]}\n'
                 f'Raport: {repo_url}/blob/main/LATEST.md\nGaleria: {repo_url}/blob/main/galleries/{S}/README.md\n\n'
                 'Rozpakuj REVIEW.zip i REVIEW_VIDEOS.zip do tego samego folderu; REPORT.html odtworzy filmy. Sumy: SHA256SUMS.txt.')
        exists = subprocess.run(['gh', 'release', 'view', tag, '--repo', REPO], capture_output=True).returncode == 0
        if not exists:
            run('gh', 'release', 'create', tag, '--repo', REPO, '--title', f'{S} {CP} ({latest["stage"]})', '--notes', notes, '--target', 'main')
        else:
            run('gh', 'release', 'edit', tag, '--repo', REPO, '--notes', notes)
        for f in files:
            print(f'  upload {f.name} ({f.stat().st_size / 1e6:.1f} MB)')
            run('gh', 'release', 'upload', tag, str(f), '--repo', REPO, '--clobber', capture=True)
        assets = [dict(name=f.name, bytes=f.stat().st_size, sha256=sha(f)) for f in files]
    # 7. verification on GitHub
    problems = []
    if json.loads(run('gh', 'repo', 'view', REPO, '--json', 'visibility'))['visibility'] != want:
        problems.append(f'widoczność repo ≠ {want}')
    for rel in ('LATEST.md', 'LATEST.json', 'README.md', 'HANDOFF.md', f'checkpoints/{S}/{CP}/00_EXECUTIVE_SUMMARY.md', f'checkpoints/{S}/{CP}/00_WHATS_NEW.md', f'galleries/{S}/README.md'):
        r = subprocess.run(['gh', 'api', f'repos/{REPO}/contents/{rel}', '--jq', '.sha'], text=True, capture_output=True)
        local = run('git', 'hash-object', str(STAGE / rel))
        if r.returncode or r.stdout.strip() != local:
            problems.append(f'{rel} niezgodny na GitHubie')
    if assets:
        rel = json.loads(run('gh', 'release', 'view', tag, '--repo', REPO, '--json', 'assets,url'))
        have = {x['name']: x['size'] for x in rel['assets']}
        for x in assets:
            if have.get(x['name']) != x['bytes']:
                problems.append(f'asset {x["name"]}: {have.get(x["name"])} ≠ {x["bytes"]}')
        release_url = rel['url']
    rec = dict(sprint=S, checkpoint=CP, utc=dt.datetime.now(dt.timezone.utc).isoformat(timespec='seconds'), repo=repo_url, visibility=want,
               reports_commit=head, production_commit=latest['production_commit'], release=release_url, assets=assets,
               links=latest['links'], verification='PASS' if not problems else 'FAIL', problems=problems)
    (ROOT / 'reports' / S / 'data' / f'publish_{CP}.json').write_text(json.dumps(rec, ensure_ascii=False, indent=1), encoding='utf-8')
    print(f'GITHUB REPORTS {tag}: {"PASS" if not problems else "FAIL"}' + ('' if not problems else ' — ' + '; '.join(problems)))
    print(f'  repo     {repo_url}')
    print(f'  LATEST   {latest["links"]["latest_md"]}')
    print(f'  CP       {latest["links"]["checkpoint"]}')
    print(f'  galeria  {latest["links"]["gallery"]}')
    print(f'  release  {release_url}')
    return 0 if not problems else 1


if __name__ == '__main__':
    sys.exit(main())

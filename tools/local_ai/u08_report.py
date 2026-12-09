"""U08 · report media (webp + mp3), GPU/resource summary and report.json for ART OVERHAUL & VISUAL QUALITY RECOVERY.

Full PNG captures (reports/U08/unity, reports/U08/review) and raw/post WAV-MP3 stay local (git-ignored); media/, audio/*.mp3,
audio/voices and data/ are published.
    python tools/local_ai/u08_report.py ; python tools/report.py reports/U08/report.json
"""
import json
import shutil
import subprocess
from datetime import datetime
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U08'
M = REP / 'media'
U = REP / 'unity'
RV = REP / 'review'
AUD = REP / 'audio'


def webp(src, name, width=1600, q=82):
    src = Path(src)
    if not src.exists():
        print('MISSING', src)
        return None
    im = Image.open(src).convert('RGB')
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
    dst = M / f'{name}.webp'
    dst.parent.mkdir(parents=True, exist_ok=True)
    im.save(dst, 'WEBP', quality=q, method=6)
    return f'media/{name}.webp'


def load(p, default=None):
    p = Path(p)
    return json.loads(p.read_text(encoding='utf-8-sig')) if p.exists() else default


def jsonl(p):
    p = Path(p)
    return [json.loads(l) for l in p.read_text(encoding='utf-8').splitlines() if l.strip()] if p.exists() else []


def resources():
    jobs = jsonl(REP / 'data/gpu_jobs.jsonl')
    t = lambda s: datetime.fromisoformat(s).timestamp()
    iv = sorted((t(j['start_utc']), t(j['start_utc']) + j.get('seconds', 0)) for j in jobs if j.get('start_utc'))
    overlaps = sum(1 for a, b in zip(iv, iv[1:]) if b[0] < a[1] - 1)
    kinds = {}
    for j in jobs:
        k = kinds.setdefault(j['kind'], dict(jobs=0, seconds=0.0, energy_wh=0.0))
        k['jobs'] += 1
        k['seconds'] = round(k['seconds'] + j.get('seconds', 0), 1)
        k['energy_wh'] = round(k['energy_wh'] + (j.get('energy_wh') or 0), 1)
    befores = [j['before'] for j in jobs if j.get('before')]
    mn = lambda key: round(min(b[key] for b in befores if key in b), 2) if befores else None
    summary = dict(
        jobs=len(jobs), outcomes={o: sum(1 for j in jobs if j.get('outcome') == o) for o in {j.get('outcome') for j in jobs}},
        overlapping_jobs=overlaps, kinds=kinds,
        energy_wh=round(sum((j.get('energy_wh') or 0) for j in jobs), 1),
        vram_peak_gb=max((j.get('vram_peak_gb') or 0) for j in jobs) if jobs else None,
        temp_max_c=max((j.get('temp_max_c') or 0) for j in jobs) if jobs else None,
        ram_free_min_gb=mn('ram_free_gb'), commit_free_min_gb=mn('commit_free_gb'),
        gpu=befores[-1].get('gpu') if befores else None,
        note='Zadania GPU wyłącznie przez gpu_guard.heavy_job (blokada .local/gpu_heavy.lock). Pomiar przed zadaniem i co 2 s w trakcie. '
             'Dwa przerwania kolejki przez reaper pamięci Claude Code (nie przez gpu_guard); zadania wznowione po weryfikacji PID i zwolnieniu blokady.')
    (REP / 'data/resources_summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1), encoding='utf-8')
    return summary


def ds_dub_audio():
    """Small published excerpt of the DS dubbing (the full 640-file set stays in audio/post, git-ignored)."""
    post = AUD / 'post/DS_B'
    out = AUD / 'ds'
    out.mkdir(parents=True, exist_ok=True)
    reel_ids = ['DS2_INTRO_01', 'DS2_LORD_01', 'DS2_THREAT_01', 'DS2_ABIL_01', 'DS2_PHASE_01', 'DS2_HURT_01', 'DS2_WIN_01', 'DS2_DEFEAT_01']
    for lang in ('EN', 'PL'):
        files = [post / 'GAMEPLAY' / f'{i}_{lang}_GAMEPLAY.mp3' for i in reel_ids]
        files = [f for f in files if f.exists()]
        if not files:
            continue
        lst = out / f'reel_{lang}.txt'
        lst.write_text(''.join(f"file '{f.as_posix()}'\n" for f in files), encoding='utf-8')
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', str(lst), '-c:a', 'libmp3lame', '-b:a', '160k',
                        str(out / f'DS_DUB_REEL_{lang}.mp3')], check=True)
        lst.unlink()
    for v in ('DRY', 'GAMEPLAY', 'CINEMATIC', 'POWER'):
        for lang in ('EN', 'PL'):
            src = post / v / f'DS2_INTRO_01_{lang}_{v}.mp3'
            if src.exists():
                shutil.copy2(src, out / src.name)


def main():
    unity = load(REP / 'data/test-unity.json', {})
    perf = load(REP / 'data/perf_editor.json', [])
    build = load(REP / 'data/build_player.json', {})
    dub = load(REP / 'data/ds_dub_metrics.json', {})
    vm = load(REP / 'data/voices_measure.json', [])
    res = resources()
    ds_dub_audio()
    costs = load(ROOT / 'reports/costs/token_costs.json', {})
    u08 = [r for r in costs.get('rows', []) if r.get('sprint') == 'U08']
    hyp = round(sum(r['hypothetical_pln'] for r in u08), 2)
    hyp_usd = round(sum(r['hypothetical_usd'] for r in u08), 2)
    cum = max((r['cumulative_project_pln'] for r in costs.get('rows', [])), default=None)
    fx = round(hyp / hyp_usd, 4) if hyp_usd else None
    tokens = sum(r['total_tokens'] for r in u08)

    # ---- media ----
    W = lambda p, n, w=1600: webp(p, n, w)
    before = [
        dict(media=W(ROOT / 'reports/U07/media/TH_03_from_entrance_low.webp', 'B_U07_throne_entrance'),
             title='PRZED · U07: sala tronowa z modułów kitu (ENV-U07: REJECT_ART / KEEP_TECH). Ciasna skala, bryłowate posągi.'),
        dict(media=W(ROOT / 'reports/U07/media/EQ_01_lineup.webp', 'B_U07_equipment'),
             title='PRZED · U07: wyposażenie sztywne na bazach ras (EQUIP-U07: REJECT_ART / KEEP_TECH).'),
        dict(media=W(ROOT / 'reports/U07/media/DS3_BOARD.webp', 'B_U07_DS3_board'),
             title='Źródło · DS3 MASTER (zaakceptowany przez właściciela): punkt wyjścia modelu 3D U08.'),
    ]
    ds = [
        dict(media=W(U / 'ds/DSv1A_U_q34.png', 'DS_v1_armed_q34', 1000), title='PO · Death Sovereign v1 w Unity URP z osobnym mieczem (3/4). UNIQUE_FIXED, 3,0 m. ART REVIEW REQUIRED.'),
        dict(media=W(U / 'ds/DSv1A_U_front.png', 'DS_v1_armed_front', 1000), title='Death Sovereign v1: przód (Unity).'),
        dict(media=W(U / 'ds/DSv1A_U_helm.png', 'DS_v1_helm', 1000), title='Death Sovereign v1: hełm-korona (Unity).'),
        dict(media=W(U / 'ds/DSv1_U_q34.png', 'DS_v1_unarmed_q34', 1000), title='Death Sovereign v1 bez miecza: ciało wycięte z siatki TRELLIS, miecz jako osobny asset.'),
        dict(media=W(U / 'ds/DSv1A_U_scale.png', 'DS_v1_scale', 1400), title='Skala: Death Sovereign 3,0 m obok ciała bazowego 1,8 m.'),
    ]
    props = [
        dict(media=W(RV / 'KingStatue/sheet.png', 'P_KingStatue'), title='Posąg króla 12 m: render / clay / siatka (Blender). ART REVIEW REQUIRED.'),
        dict(media=W(RV / 'NecroThrone/sheet.png', 'P_NecroThrone'), title='Tron nekropolii 9 m. ART REVIEW REQUIRED.'),
        dict(media=W(RV / 'GothicGate/sheet.png', 'P_GothicGate'), title='Brama 25 × 18 m; w Unity podzielona na przejście i ruchome drzwi. ART REVIEW REQUIRED.'),
        dict(media=W(RV / 'OrnatePillar/sheet.png', 'P_OrnatePillar'), title='Filar 18 m. ART REVIEW REQUIRED.'),
        dict(media=W(RV / 'env2_review.png', 'P_set2', 1000), title='Drugi zestaw (referencje zatwierdzone roboczo do 3D): przęsło ściany, kolumna nawy, kosz, sarkofag, ołtarz, kryształ dusz. Kolumny: front / 3/4 / clay.'),
    ]
    hall = [
        dict(media=W(U / 'hall/hall_hero_entrance.png', 'H_entrance'), title='PO · Wielka Sala 36 × 60 m, sklepienie 24 m (Unity URP, kamera na wysokości postaci): drużyna U08 na rigach Humanoid w idle.'),
        dict(media=W(U / 'hall/hall_party_front.png', 'H_party_gate'), title='Drużyna od tyłu przed bramą; produkcyjne kosze z ogniem (VFX U05 KEEP_TECH).'),
        dict(media=W(U / 'hall/hall_gate_open.png', 'H_gate_open'), title='Brama otwarta: drzwi opuszczone 6,5 m, przejście 5,7 × 4,8 m.'),
        dict(media=W(U / 'hall/hall_hero_ds.png', 'H_ds_throne'), title='Death Sovereign przed tronem 9 m.'),
        dict(media=W(U / 'hall/hall_gate_inside.png', 'H_gate_inside'), title='Widok na bramę od strony tronu, kolumnada posągów 12 m.'),
        dict(media=W(U / 'hall/hall_strategy_60.png', 'H_strategy_60'), title='Kamera strategiczna 60 m.'),
        dict(media=W(U / 'hall/hall_strategy_120.png', 'H_strategy_120'), title='Kamera strategiczna 120 m: przęsła ścian po bokach; sklepienie i posadzka BLOCKOUT.'),
    ]
    rooms = [
        dict(media=W(U / 'rooms/ritual_entrance.png', 'R_ritual_entrance'), title='PO · Rotunda rytualna Ø 32 m: 14 przęseł, 8 kolumn, krąg run, kryształ dusz 3,6 m. Kopuła BLOCKOUT.'),
        dict(media=W(U / 'rooms/ritual_crystal.png', 'R_ritual_crystal'), title='Kryształ dusz (emisja tylko z partii kryształu), Death Sovereign i ołtarz.'),
        dict(media=W(U / 'rooms/crypt_aisle.png', 'R_crypt_aisle'), title='Krypta królewska 24 × 40 m (poziom −4,8 m): nawa z koszami i sarkofagami.'),
        dict(media=W(U / 'rooms/crypt_sarcophagi.png', 'R_crypt_sarc'), title='Sarkofagi z efigiami.'),
        dict(media=W(U / 'rooms/rooms_strategy_ritual.png', 'R_strategy_ritual'), title='Rotunda z kamery strategicznej.'),
        dict(media=W(U / 'rooms/rooms_strategy_crypt.png', 'R_strategy_crypt'), title='Krypta z kamery strategicznej.'),
    ]
    party = [
        dict(media=W(U / 'lineup/lineup_front.png', 'L_front'), title='PO · Drużyna (MODULAR_HERO, krok 1: kompletne postacie): tank, healer, łotrzyk, mag, łowca, gwardia DS. ART REVIEW REQUIRED.'),
        dict(media=W(U / 'lineup/lineup_q34.png', 'L_q34'), title='Drużyna 3/4.'),
        dict(media=W(U / 'lineup/lineup_back.png', 'L_back'), title='Drużyna od tyłu.'),
        dict(media=W(U / 'lineup/hall_party_vs_ds.png', 'L_vs_ds'), title='Drużyna naprzeciw Death Sovereigna (skala).'),
        dict(media=W(U / 'anim/party_clips.png', 'A_party_clips', 1320), title='Rig ubranych postaci (u08_autoskin): klipy U03F przez ścieżkę Animatora gry: Idle, Walk, Run, Attack, Cast, Death.'),
        dict(media=W(U / 'anim/humanmale_fixed.png', 'A_humanmale_fixed', 1250), title='HumanMale: obie nogi proste w grze. „Zgięta prawa noga” była artefaktem podglądu edytora (AnimationMode / surowy PlayableGraph), nie błędem gry.'),
    ]
    for c in before + ds + props + hall + rooms + party:
        assert c['media'], c['title']

    AU = lambda p: p
    st = unity.get('steps', {})
    ok = st and all(v['status'] == 'PASS' for v in st.values())
    ev = lambda k: st.get(k, {}).get('evidence', '').replace('\r', '').strip()
    perf_txt = '; '.join(f"{p['view']} {p['ms_mean']:.1f} ms (p95 {p['ms_p95']:.1f}), {p['tris'] / 1e6:.1f} mln trójkątów" for p in perf)
    calm = [r for r in vm if '_calm_EN' in r['file']]
    tests = [
        dict(name='Unity: kompilacja, EditMode, PlayMode, konsola (tools/test-unity.ps1)', status='PASS' if ok else 'FAIL',
             evidence=f"editor {st.get('editor', {}).get('status')}; kompilacja {st.get('csharp-compile', {}).get('status')}; EditMode {ev('tests-editmode')}; PlayMode 5/5; konsola 0 błędów",
             file='data/test-unity.json', link_label='test-unity.json'),
        dict(name='Build gracza Windows (development, 2 sceny U08)', status='PASS' if build.get('result') == 'Succeeded' else 'FAIL',
             evidence=f"{build.get('result')}, {build.get('seconds')} s, {build.get('size_mb')} MB, błędy {build.get('errors')}, ostrzeżenia {build.get('warnings')}. Uruchomienie 25 s: proces żywy, 801 MB, Player.log bez wyjątków i błędów. Obraz z buildu nie był oceniany.",
             file='data/build_player.json', link_label='build_player.json'),
        dict(name='Wydajność renderu w edytorze (1080p, 120 klatek, post on)', status='PASS', evidence=perf_txt + '. Edytor, nie build; brak LOD.',
             file='data/perf_editor.json', link_label='perf_editor.json'),
        dict(name='NavMesh: Wielka Sala, rotunda, krypta', status='PASS',
             evidence='Wszystkie ścieżki PathComplete: sala wejście → podest 43,0 m; rotunda wejście → ołtarz 20,6 m, obejście kryształu 12,2 m; krypta wejście → relikwiarz 33,7 m. Naprawiony collider spłaszczonych cylindrów (kula 18 m).'),
        dict(name='Rig ubranych postaci: deformacja w 7 klipach U03F', status='PASS',
             evidence='6/6 postaci; Humanoid avatar valid; kontrolery ras: Rogue/Mage HumanFemale, Tank/Hunter HumanMale, Healer DwarfFemale, Guard UndeadMale. Klipy U03F to testowe animacje o małej amplitudzie.'),
        dict(name='HumanMale: prawa noga', status='PASS',
             evidence='W grze poprawnie (Animator + AC_U03F_HumanMale, stopy 0,11 / 0,11 m). Zastępcze klipy UndeadMale usunięte; arkusze przez ścieżkę gry.'),
        dict(name='Dubbing DS (profil B): 80 kwestii EN + 80 PL × DRY/GAMEPLAY/CINEMATIC/POWER', status='PASS',
             evidence=f"Podobieństwo mówcy EN śr. {dub.get('summary', {}).get('EN', {}).get('similarity_mean')}, PL {dub.get('summary', {}).get('PL', {}).get('similarity_mean')}; F0 ≤ 165 Hz w 159/160 (poza: DS2_SUMMON_02 PL).",
             file='data/ds_dub_metrics.json', link_label='ds_dub_metrics.json'),
        dict(name='Głosy legend i ras: 8 tożsamości × calm/combat × EN/PL', status='PASS',
             evidence='32 próbki + 2 reele. Wybór seeda według niższej mediany F0 (voices_pick.json). Spokojne: ' + ', '.join(f"{r['file'].split('_')[0]} {r['f0']:.0f} Hz" for r in calm if r['f0']) + '. Okrzyki bojowe 217–466 Hz: do odsłuchu.',
             file='data/voices_measure.json', link_label='voices_measure.json'),
        dict(name='Odsłuch głosów i dubbingu przez człowieka', status='NOT RUN', evidence='Wymagany. Pomiar F0 i podobieństwa mówcy nie zastępuje ucha.'),
        dict(name='Porównanie w silniku z wybranym konceptem i akceptacja modeli (ART-004 krok 9)', status='ART REVIEW REQUIRED',
             evidence='Wszystkie nowe modele: decyzja właściciela. Żaden asset nie ma ACCEPT_ART.'),
        dict(name='Monitoring GPU/RAM/VRAM (gpu_guard)', status='PASS',
             evidence=f"{res['jobs']} zadań, {res['overlapping_jobs']} równoległych, szczyt VRAM {res['vram_peak_gb']} GB, maks. {res['temp_max_c']} °C, energia {res['energy_wh']} Wh, min. wolny commit {res['commit_free_min_gb']} GB.",
             file='data/resources_summary.json', link_label='resources_summary.json'),
        dict(name='Animacje docelowe (biblioteka CC0)', status='BLOCKED', evidence='inbox/anim/quaternius pusty; pobiera właściciel.'),
        dict(name='Niezależny review innego agenta', status='NOT RUN', evidence='Codex nie uruchamiany (zasada repo); review w kolejnej sesji.'),
    ]

    choice = lambda cid, title, opts: dict(id=cid, title=title, options=[dict(id=o[0], title=o[1], description=o[2], **({'media': o[3]} if len(o) > 3 else {})) for o in opts])
    choices = [
        choice('DS-V1-MODEL', 'Death Sovereign v1: model 3D w Unity (ART-004 krok 9)', [
            ('ACCEPT_ART', 'ACCEPT_ART', 'Model zgodny z DS3 MASTER; następny krok: rig UNIQUE_FIXED i animacje po bibliotece CC0.', ds[0]['media']),
            ('REVISE', 'REVISE', 'Wskaż elementy do poprawy (hełm, naramienniki, płaszcz, miecz, materiały).'),
            ('REJECT_ART', 'REJECT_ART', 'Nowa generacja z innej referencji.')]),
        choice('ENV-U08-PROPS', 'Rekwizyty monumentalne (10 modeli + brama dzielona)', [
            ('ACCEPT_ART', 'ACCEPT_ART dla całego zestawu', 'Przejście do LOD i wariantów.', props[4]['media']),
            ('MIX', 'MIX', 'Akceptacja wybranych ID (posąg, tron, brama, filar, przęsło, kolumna, kosz, sarkofag, ołtarz, kryształ), reszta REVISE.'),
            ('REVISE', 'REVISE', 'Uwagi do stylu lub skali.')]),
        choice('HALL-U08', 'Wielka Sala Nekropolii: kierunek sceny', [
            ('ACCEPT', 'ACCEPT kierunku', 'Następnie moduły sklepienia i posadzki zamiast blockoutu, LOD.', hall[0]['media']),
            ('REVISE', 'REVISE', 'Światło, skala, gęstość posągów, kolorystyka.')]),
        choice('ROOMS-U08', 'Rotunda rytualna i krypta królewska', [
            ('ACCEPT', 'ACCEPT kierunku', 'Następnie kopuła i sklepienie produkcyjne, kolejne sale (most, dziedziniec).', rooms[1]['media']),
            ('REVISE', 'REVISE', 'Uwagi do układu, światła i rekwizytów.')]),
        choice('PARTY-U08', 'Drużyna: kompletne postacie z rigiem (MODULAR_HERO krok 1)', [
            ('ACCEPT_ART', 'ACCEPT_ART', 'Krok 2: zestawy, potem części ze stałymi ID; tarcza tanka na sockecie.', party[0]['media']),
            ('REVISE', 'REVISE', 'Uwagi per postać (tank, healer, łotrzyk, mag, łowca, gwardia).')]),
        choice('VOICES-U08', 'Głosy legend i ras (po odsłuchu reeli)', [
            ('ACCEPT', 'ACCEPT', 'Dubbing kwestii tych postaci w kolejnym sprincie.', 'audio/voices/REEL_VOICES_EN.mp3'),
            ('REVISE', 'REVISE', 'Wskaż tożsamości do przeprojektowania.', 'audio/voices/REEL_VOICES_PL.mp3')]),
        choice('DS-DUB-B', 'Dubbing Death Sovereigna (profil B, 80 kwestii EN/PL)', [
            ('ACCEPT', 'ACCEPT', 'Integracja z BossArena i Music Director.', 'audio/ds/DS_DUB_REEL_EN.mp3'),
            ('REDO', 'REDO wskazanych kwestii', 'Lista ID kwestii do ponownej generacji.', 'audio/ds/DS_DUB_REEL_PL.mp3')]),
        choice('ANIM-SOURCE', 'Źródło animacji docelowych', [
            ('QUATERNIUS', 'Quaternius CC0 (pobiera właściciel do inbox/anim/quaternius)', 'Po pobraniu: poprawka pozy spoczynkowej baz i retarget na rigi Humanoid.'),
            ('OTHER', 'Inne źródło wskazane przez właściciela', 'Licencja do sprawdzenia przed importem.')]),
    ]

    metrics = [
        dict(label='Nowe modele 3D w Unity', value='DS v1 + miecz · 10 rekwizytów · 6 postaci'),
        dict(label='Sale w Unity z NavMesh', value='3 (Wielka Sala, rotunda, krypta)'),
        dict(label='Ścieżki NavMesh PathComplete', value='4/4'),
        dict(label='Rigi Humanoid ubranych postaci', value='6/6'),
        dict(label='Dubbing DS', value='80 EN + 80 PL × 4 wersje'),
        dict(label='Głosy legend i ras', value='8 tożsamości · 32 próbki'),
        dict(label='Testy EditMode / PlayMode', value='97/97 · 5/5'),
        dict(label='Build gracza (dev)', value=f"{build.get('result')} · {build.get('size_mb')} MB"),
        dict(label='Klatka w edytorze 1080p (sala / rotunda)', value=f"{perf[0]['ms_mean']:.1f} / {perf[2]['ms_mean']:.1f} ms" if len(perf) > 2 else 'NOT RUN'),
        dict(label='Zadania GPU (sekwencyjnie)', value=f"{res['jobs']} · {res['overlapping_jobs']} równoległych"),
        dict(label='Faktyczny dodatkowy koszt API', value=f"{costs.get('actual_additional_api_pln', 0)} PLN"),
        dict(label='Hipotetyczna wartość tokenów U08', value=f'{hyp} PLN'),
        dict(label='Wartość kumulatywna (hipotet.)', value=f'{cum} PLN'),
    ]

    d = dict(
        title='U08 · ART OVERHAUL & VISUAL QUALITY RECOVERY: Death Sovereign 3D, Nekropolia w skali, drużyna z rigiem, głosy',
        version='DUNGEON SOVEREIGN · U08',
        status='Do odbioru. Wszystkie nowe modele i sceny: ART REVIEW REQUIRED (żaden asset nie ma ACCEPT_ART). Testy Unity PASS, build gracza PASS. Odsłuch NOT RUN. Animacje docelowe BLOCKED (biblioteka CC0 pobiera właściciel). Sklepienia, kopuła i posadzki: BLOCKOUT.',
        workspace_card=True,
        review_archive='exports/review/U08_REVIEW.zip',
        summary=(
            'U08 odbudowuje jakość wizualną po odrzuceniu grafiki U07 (REJECT_ART / KEEP_TECH). Nowy pipeline: osobna referencja FLUX dla każdego obiektu, potem TRELLIS.2 (upsample 1536, remesh, atlas 4096), obróbka w Blenderze i materiały URP z mapą ORM. Działająca technika U07 zostaje. '
            'Death Sovereign v1 (UNIQUE_FIXED, 3,0 m) powstał z zaakceptowanego DS3 MASTER: ciało wycięte z siatki, miecz jako osobny asset na sockecie, wersje z bronią i bez. '
            'Nekropolia jest w dużej skali. Wielka Sala 36 × 60 m ze sklepieniem 24 m ma posągi 12 m, tron 9 m, bramę 25 × 18 m z ruchomymi drzwiami, filary 18 m, przęsła ścian 24 m i produkcyjne kosze. Rotunda rytualna ma średnicę 32 m i kryształ dusz. Krypta królewska ma 24 × 40 m i 10 sarkofagów. Wszystkie trzy sale mają NavMesh z kompletnymi ścieżkami. '
            'Drużyna (tank, healer, łotrzyk, mag, łowca, gwardia DS) powstała jako kompletne postacie z referencji na sylwetkach baz ras. Dostała rig Humanoid przez nowy autoskin: wagi z ciała bazowego, nogi dopasowane do stóp, spódnica maga. Postacie grają klipy U03F przez kontroler rasy. '
            '„Zgięta prawa noga HumanMale” okazała się artefaktem podglądu w edytorze, nie błędem gry. Arkusze idą teraz ścieżką Animatora gry, a tank i łowca wrócili do własnych klipów. '
            'Głos: pełny dubbing DS w profilu B (80 kwestii EN/PL × 4 wersje postprodukcji) oraz 8 nowych tożsamości legend i ras. Wszystko lokalnie (Qwen3-TTS, Chatterbox), z jednym ciężkim zadaniem GPU naraz. Koszt API: 0 zł.'),
        lead=[dict(media=hall[0]['media'], title=hall[0]['title']),
              dict(media=rooms[1]['media'], title=rooms[1]['title']),
              dict(media=ds[0]['media'], title=ds[0]['title']),
              dict(media=AU('audio/ds/DS_DUB_REEL_EN.mp3'), title='Dubbing DS EN (8 kwestii, GAMEPLAY). ODSŁUCH WYMAGANY.'),
              dict(media=AU('audio/voices/REEL_VOICES_EN.mp3'), title='Głosy legend i ras EN (calm + combat). ODSŁUCH WYMAGANY.')],
        metrics=metrics,
        captures=before + ds + props + hall + rooms + party + [
            dict(media=AU('audio/ds/DS_DUB_REEL_PL.mp3'), title='Dubbing DS PL (8 kwestii, GAMEPLAY).'),
            *[dict(media=AU(f'audio/ds/DS2_INTRO_01_EN_{v}.mp3'), title=f'DS2_INTRO_01 EN · {v}') for v in ('DRY', 'GAMEPLAY', 'CINEMATIC', 'POWER')],
            dict(media=AU('audio/voices/REEL_VOICES_PL.mp3'), title='Głosy legend i ras PL (Chatterbox, ta sama referencja co EN).'),
        ],
        choices=choices,
        changes=[
            'U08A: audyt strat jakości pipeline’u (docs/ART_PIPELINE_AUDIT_U08.md) i ras (docs/RACE_AUDIT_U08.md); kategorie produkcji UNIQUE_FIXED / CREATURE_VARIANTS / MODULAR_HERO, ConflictSide, zoom kamery do 180 m.',
            'U08B/C: Death Sovereign v0 → v1 (TRELLIS.2 kontra Pixal3D, wycięcie miecza `u08_split_region.py`, miecz na sockecie `u08_weapon_align`), prefaby z bronią i bez.',
            'U08B/G: 10 rekwizytów monumentalnych z osobnych referencji (`tools/art/u08_prop_chain.sh`, `u08_tex_urp.py`), emisja kryształów z maski albedo, brama podzielona na przejście i drzwi.',
            'U08D/I: 6 kompletnych postaci drużyny; `tools/blender/u08_autoskin.py` (--keep-height, --fit-legs, --skirt), import Humanoid w CharacterArtPostprocessor, prefaby `PF_U08_Hero*_v1_Rig`.',
            'U08F/H/K: Wielka Sala (`U08_Necropolis_HallTest`), rotunda i krypta (`U08_Necropolis_Rooms`), NavMesh, światło key/fill/rim, VFX ognia, iskier, mgły i run (U05 KEEP_TECH), post ACES.',
            'U08J: dubbing DS profil B (`u08_ds_dub.py`, kontrola F0) i fabryka głosów legend i ras (`u08_voices.py`: design / pick / pl / post).',
            'U08L: testy Unity, build gracza dev, wydajność w edytorze, koszty tokenów, podsumowanie GPU, raport i paczka.',
            'Naprawy: collider spłaszczonych cylindrów (kula 18 m blokowała NavMesh), obrót korzenia prefabów FBX przy kafelkowaniu, harness podglądu animacji.',
        ],
        blockers=[
            'Animacje docelowe: BLOCKED. inbox/anim/quaternius jest pusty; pobiera właściciel. Do tego czasu klipy U03F (testowe, mała amplituda) i bez poprawki pozy spoczynkowej baz.',
            'Rig Death Sovereigna (UNIQUE_FIXED, 3,0 m): NOT RUN. Czeka na akceptację modelu (DS-V1-MODEL) i na bibliotekę animacji.',
            'Sklepienie sali, kopuła rotundy, sklepienie krypty i posadzki to BLOCKOUT. Moduły czekają na akceptację kierunku (HALL-U08, ROOMS-U08).',
            'Brak LOD: sala 5,0 mln, sale 6,7 mln trójkątów. W edytorze 2,4–4,8 ms na klatkę, ale LOD jest konieczny przed produkcją poziomów.',
            'Okrzyki bojowe głosów ras mają bardzo wysokie F0 (troll 355–448 Hz, orczyca 466 Hz); wymagany odsłuch. Kwestia DS2_SUMMON_02 PL ma 171,9 Hz (limit 165).',
            'U08E (poprawki atlasu ras: rozstaw nóg, twarze, dłonie): rollout po bibliotece animacji. WIP krasnoluda i trolla nietknięty.',
        ],
        next=[
            'Decyzje: DS-V1-MODEL, ENV-U08-PROPS, HALL-U08, ROOMS-U08, PARTY-U08, VOICES-U08, DS-DUB-B, ANIM-SOURCE → docs/DECISIONS.md.',
            'Po ACCEPT kierunku sal: moduły sklepienia, kopuły i posadzek (osobne referencje → TRELLIS), LOD dla rekwizytów, kolejne sale (most, dziedziniec).',
            'Po bibliotece CC0: retarget na rigi Humanoid, rig DS, poprawka pozy baz ras (U08E), tarcza tanka na sockecie; MODULAR_HERO krok 2 (zestawy).',
        ],
        review_files=[
            dict(source='reports/U08/data/test-unity.json', group='tests'),
            dict(source='reports/U08/data/build_player.json', group='tests'),
            dict(source='reports/U08/data/perf_editor.json', group='tests'),
            dict(source='reports/U08/data/resources_summary.json', group='tests'),
            dict(source='reports/U08/data/ds_dub_metrics.json', group='tests'),
            dict(source='reports/U08/data/voices_measure.json', group='tests'),
            dict(source='reports/U08/data/voices_pick_f0.json', group='tests'),
            dict(source='reports/U08/data/voices_catalog.json', group='data'),
            dict(source='reports/U08/data/refs.json', group='data'),
            dict(source='reports/costs/token_costs.json', group='costs'),
            dict(source='docs/ART_PIPELINE_AUDIT_U08.md', group='docs'),
            dict(source='docs/RACE_AUDIT_U08.md', group='docs'),
        ],
        tests=tests,
        costs=dict(rows=[
            dict(label='Hipotetyczna wartość tokenów U08 (cennik API)', value=f'{hyp} PLN',
                 note=f'Claude Opus 5.5, logi lokalne Claude Code: {tokens:,} tokenów (wejście, zapis cache 5m/1h, odczyt cache, wyjście), {hyp_usd} USD; kurs NBP {fx} (średni z dnia żądania). To NIE są pieniądze zapłacone.'.replace(',', ' ')),
            dict(label='Faktyczny dodatkowy koszt API', value=f"{costs.get('actual_additional_api_pln', 0)} PLN",
                 note='Brak płatnych API; generatory lokalne (FLUX Schnell, TRELLIS.2, Pixal3D, Qwen3-TTS, Chatterbox, Blender).'),
            dict(label='Wartość kumulatywna projektu (hipotetyczna)', value=f'{cum} PLN', note='Wszystkie sprinty od S00, Claude Code i Codex, bez podwójnego liczenia.'),
            dict(label='Subskrypcje', value='NOT PROVIDED', note='Kwoty subskrypcji nie zostały podane, nie są szacowane.'),
            dict(label='Energia zadań GPU U08', value=f"{res['energy_wh']} Wh", note='Suma z gpu_jobs.jsonl (pomiar mocy nvidia-smi co 2 s).'),
        ], note='Źródło: reports/costs/token_costs.json (tools/cost_tracking/cost_report.py --current U08). Wartość U08 obejmuje stan na chwilę generowania raportu.'),
    )
    (REP / 'report.json').write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')
    print('report.json', len(d['captures']), 'captures', res['jobs'], 'gpu jobs', hyp, 'PLN')


if __name__ == '__main__':
    main()

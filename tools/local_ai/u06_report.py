"""U06 · report media (webp + mp3), resource summary and report.json for the VISUAL FIRST sprint.

Full PNG concepts (reports/U06/concepts) and raw WAV (reports/U06/audio/raw) stay local (git-ignored); media/, audio/*.mp3
and data/ are published.  python tools/local_ai/u06_report.py ; python tools/report.py reports/U06/report.json
"""
import json
from pathlib import Path
from statistics import mean
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U06'
M = REP / 'media'
C = REP / 'concepts'


def webp(src, name, width, q=82):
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
    return [json.loads(l) for l in Path(p).read_text(encoding='utf-8').splitlines() if l.strip()]


def resources():
    rows = jsonl(REP / 'data/resources.jsonl')
    tts = jsonl(REP / 'data/tts_log.jsonl')
    rng = lambda k: (min(r[k] for r in rows if k in r), max(r[k] for r in rows if k in r))
    st = {}
    for s in ('design', 'clone_en', 'chatterbox_pl'):
        x = [t for t in tts if t['stage'] == s]
        st[s] = dict(n=len(x), audio_s=round(sum(t['audio_s'] for t in x), 1), gen_s=round(sum(t['gen_s'] for t in x), 1),
                     vram_peak_gb=max(t['vram_peak_gb'] for t in x))
    summary = dict(samples=len(rows), first=rows[0]['utc'], last=rows[-1]['utc'], gpu=rows[-1].get('gpu'),
                   vram_total_gb=rows[-1].get('vram_total_gb'), ram_total_gb=rows[-1]['ram_total_gb'],
                   ram_free_gb=rng('ram_free_gb'), commit_free_gb=rng('commit_free_gb'), vram_used_gb=rng('vram_used_gb'),
                   gpu_temp_c=rng('gpu_temp_c'), gpu_util=rng('gpu_util'), tts=st,
                   note='Próbki gpu_guard przed każdym zadaniem FLUX (ComfyUI). VRAM TTS = szczyt torch.cuda.max_memory_allocated procesu TTS. TTS uruchamiany wyłącznie po /free ComfyUI, nigdy równolegle z grafiką.')
    (REP / 'data/resources_summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1), encoding='utf-8')
    return summary


def tests_rows(unity, voice):
    st = unity.get('steps', {})
    overall = 'PASS' if st and all(v['status'] == 'PASS' for v in st.values()) else ('NOT RUN' if not st else 'FAIL')
    summary = '; '.join(f"{k}: {v['status']} ({v['evidence'].replace(chr(13), '').strip()[:70]})" for k, v in st.items())
    en = [v['speaker_sim'] for v in voice if v['lang'] == 'EN']
    pl = [v['speaker_sim'] for v in voice if v['lang'] == 'PL']
    pl_high = [v['id'] for v in voice if v['lang'] == 'PL' and (v['f0_median_hz'] or 0) > 110]
    return [
        dict(name='Unity: kompilacja, EditMode, PlayMode, konsola (tools/test-unity.ps1)', status=overall, evidence=summary or 'brak danych',
             file='data/test-unity.json', link_label='test-unity.json'),
        dict(name='Death Sovereign: 3 nowe warianty po ART-004 REVISE + rekomendacja', status='ART REVIEW REQUIRED',
             evidence='24 ujęcia całej postaci (8 na wariant), 3 zbliżenia hełmu, 3 key arty, efekt mocy, test kamery strategicznej. Wybór na planszy DS2_BOARD.'),
        dict(name='Death Sovereign: produkcja modelu 3D', status='BLOCKED', evidence='Wstrzymana poleceniem właściciela do zatwierdzenia nowej planszy (ART-004).'),
        dict(name='Środowisko: koncepcje monumentalności', status='ART REVIEW REQUIRED', evidence='15 renderów (5 tematów × 3), 5 wybranych na ENV_BOARD.'),
        dict(name='Dialogi: pakiet EN/PL (22 kwestie, 6 kategorii)', status='PASS', evidence='art/source/dialogue/DS_orthan_pack_v1.json; tekst oryginalny, bez cytatów cudzego IP.',
             file='data/DS_orthan_pack_v1.json', link_label='pakiet JSON'),
        dict(name='Głos EN: Qwen3-TTS VoiceDesign → Base (klon)', status='PASS', evidence=f'22/22 plików. Podobieństwo mówcy do referencji: śr. {mean(en):.3f}, min {min(en):.3f}.',
             file='data/voice_metrics.json', link_label='voice_metrics.json'),
        dict(name='Głos PL: Chatterbox Multilingual (ta sama referencja głosu)', status='PASS', evidence=f'22/22 plików. Podobieństwo mówcy: śr. {mean(pl):.3f}, min {min(pl):.3f}. Wyższa wysokość tonu (F0 > 110 Hz) w: {", ".join(pl_high)}.'),
        dict(name='Odsłuch próbek przez człowieka', status='NOT RUN', evidence='Wymagany. Pomiar (LUFS, F0, podobieństwo mówcy) nie zastępuje odsłuchu.'),
        dict(name='Rozpoznawanie mowy (zrozumiałość)', status='NOT RUN', evidence='Brak lokalnego ASR (Whisper niezainstalowany).'),
        dict(name='Postacie: poprawki modeli (dłonie, głowy, nogi)', status='NOT RUN', evidence='Sprint zużyty na dwie rundy Death Sovereign po REVISE właściciela, środowiska i głos.'),
        dict(name='Unity: scena środowiska z nowym oświetleniem', status='NOT RUN', evidence='Czeka na wybór koncepcji środowiska.'),
        dict(name='Monitoring GPU/RAM/VRAM (gpu_guard)', status='PASS', evidence='Pomiar przed każdym zadaniem; data/resources_summary.json.',
             file='data/resources_summary.json', link_label='resources_summary.json'),
    ]


def main():
    unity = load(REP / 'data/test-unity.json', {})
    voice = load(REP / 'data/voice_metrics.json', [])
    concepts = load(REP / 'data/concepts.json', [])
    res = resources()
    (REP / 'data/DS_orthan_pack_v1.json').write_text((ROOT / 'art/source/dialogue/DS_orthan_pack_v1.json').read_text(encoding='utf-8'), encoding='utf-8')
    ds2 = webp(C / 'DS2_BOARD.jpg', 'DS2_BOARD', 1920, 84)
    env = webp(C / 'ENV_BOARD.jpg', 'ENV_BOARD', 1920, 84)
    picks = {k: webp(C / rel, k, 1000) for k, rel in {
        'DS2-A': 'ds2/DS2-A-FROZEN_s0.png', 'DS2-B': 'ds2/DS2-B-EMPEROR_s0.png', 'DS2-C': 'ds2/DS2-C-DREAD_s0_C.png',
        'DS2-A-POWER': 'ds2_extra/DS2-A-POWER_s0_C.png', 'DS2-A-TOPDOWN': 'ds2_extra/DS2-A-TOPDOWN_s1.png',
        'DS2-A-KEYART': 'ds2_extra/DS2-A-KEYART_s0.png', 'DS2-A-HELM': 'ds2_extra/DS2-A-FROZEN-HELMCU.png',
        'DS2-A-ALT': 'ds2/DS2-A-FROZEN_s5.png',
        'ENV-GATE': 'env/ENV-GATE_s0.png', 'ENV-THRONE': 'env/ENV-THRONE_s1.png', 'ENV-BRIDGE': 'env/ENV-BRIDGE_s1_C.png',
        'ENV-BELL': 'env/ENV-BELL_s0.png', 'ENV-CRYPT-ISO': 'env/ENV-CRYPT-ISO_s1.png'}.items()}
    history = [
        dict(media=webp(ROOT / 'reports/U05/concepts/legends/LEG-DEATHKING-V2.png', 'H0_U05_V2', 700), title='PRZED · U05 V2: król w całunie (U05, odrzucony kierunek).'),
        dict(media=webp(C / 'DS_BOARD.jpg', 'H1_U06_round1', 1400, 84), title='U06 runda 1: A dzwon, B aureola (rekomendacja), C kostnica.'),
        dict(media=webp(C / 'ds_mix/DS-MIX_FINAL.png', 'H2_MIX', 700), title='MIX B + dzwon A. Decyzja właściciela: REVISE („bardziej arcymag niż Król Lisz”).'),
        dict(media=picks['DS2-A'], title='PO · runda 2, A Frozen Death King: zamknięty hełm-korona, oczy, miecz runiczny, szerokie naramienniki.'),
    ]
    tests = tests_rows(unity, voice)
    AU = lambda n: f'audio/{n}.mp3'
    d = dict(
        title='U06 · VISUAL FIRST: Death Sovereign, monumentalne środowiska i pierwszy głos władcy',
        version='DUNGEON SOVEREIGN · U06',
        status='Do odbioru. Death Sovereign po REVISE: 3 nowe warianty + rekomendacja A (ART REVIEW REQUIRED, model 3D wstrzymany). Środowiska: 5 koncepcji (ART REVIEW REQUIRED). Dialogi EN/PL i 44 próbki głosu: PASS technicznie, odsłuch NOT RUN. Poprawki postaci NOT RUN.',
        workspace_card=True,
        review_archive='exports/review/U06_REVIEW.zip',
        summary=(
            'U06 skupia się na oprawie wizualnej. Death Sovereign przeszedł dwie rundy. W pierwszej powstały trzy kierunki (dzwon, aureola, kostnica) i MIX B + dzwon A. Właściciel ocenił MIX jako „bardziej szkieletowego arcymaga niż legendarnego Króla Lisza” i zlecił REVISE: zamknięty hełm zintegrowany z koroną, świecące oczy, oryginalny dwuręczny miecz runiczny, szersze barki, aureola tylko jako efekt mocy. '
            'Druga runda daje trzy spójne koncepty: A Frozen Death King, B Eternal Undead Emperor i C Dread Sovereign. Każdy ma całą postać, zbliżenie hełmu i key art. Rekomenduję A: najczystsza militarna sylwetka (pionowa korona, poziome naramienniki, pionowy miecz wbity w lód), dominująca postawa władcy, czytelna z kamery strategicznej (test DS2-A-TOPDOWN), a aureola lodu działa jako efekt aktywacji (DS2-A-POWER). Model 3D wstrzymany do decyzji. '
            'Środowiska: brama nekropolii ze schodami i posągami, sala tronowa z sarkofagami, most żałobników nad przepaścią, sanktuarium Popielnego Dzwonu i krypta z kamery strategicznej. '
            'Dialogi: 22 oryginalne kwestie Orthana Bezgłośnego, Króla Popielnego Dzwonu (intro, prowokacje, fazy walki, zwycięstwo, porażka, władca), EN i PL. Głos zaprojektował Qwen3-TTS VoiceDesign, kwestie EN wygenerował Base 1.7B jako klon. Polski powstał w Chatterbox Multilingual (zainstalowany lokalnie, MIT, za zgodą właściciela) z tej samej referencji głosu. Obróbka FFmpeg: rezonans hełmu, pogłos sali, -16 LUFS. '
            'Nikt jeszcze nie odsłuchał próbek: pomiary nie zastępują ucha. GPU_RESOURCE_MANAGER nie istnieje w repo, więc zastępuje go `gpu_guard.py`, który mierzy przed każdym zadaniem. TTS nigdy nie działał równolegle z grafiką. Koszt API: 0 zł.'),
        lead=[dict(media=ds2, title='Death Sovereign po REVISE: A Frozen Death King · B Eternal Undead Emperor · C Dread Sovereign (postać, hełm, key art) oraz efekt mocy i test kamery strategicznej dla A.'),
              dict(media=env, title='Środowiska: brama, sala tronowa, most żałobników, sanktuarium Dzwonu, krypta z kamery strategicznej.'),
              dict(media=AU('ORTHAN_REEL_EN'), title='Próbka EN (8 kwestii): Qwen3-TTS, klon głosu Base 1.7B, obróbka FFmpeg. ODSŁUCH WYMAGANY.'),
              dict(media=AU('ORTHAN_REEL_PL'), title='Próbka PL (8 kwestii): Chatterbox Multilingual, ta sama referencja głosu. ODSŁUCH WYMAGANY.')],
        metrics=[dict(label='Warianty Death Sovereign (runda 2)', value='3 + rekomendacja A'),
                 dict(label='Rendery FLUX w U06', value=str(len(concepts) + 3)),
                 dict(label='Koncepcje środowisk', value='5 / 15'),
                 dict(label='Kwestie dialogowe', value='22 × EN/PL'),
                 dict(label='Próbki głosu', value='44 + 2 próbki zbiorcze'),
                 dict(label='Podobieństwo mówcy EN / PL', value=f"{mean(v['speaker_sim'] for v in voice if v['lang']=='EN'):.2f} / {mean(v['speaker_sim'] for v in voice if v['lang']=='PL'):.2f}"),
                 dict(label='VRAM szczyt FLUX / TTS', value=f"{res['vram_used_gb'][1]} / {max(s['vram_peak_gb'] for s in res['tts'].values())} GB"),
                 dict(label='Koszt API', value='0 zł')],
        captures=history + [
            dict(media=picks['DS2-A-HELM'], title='A: zbliżenie hełmu-korony (crop + img2img 0,42 z wybranej postaci).'),
            dict(media=picks['DS2-A-POWER'], title='A: aktywacja mocy, aureola lodu jako efekt (nie stały element).'),
            dict(media=picks['DS2-A-TOPDOWN'], title='A: czytelność z kamery strategicznej, skala względem drużyny.'),
            dict(media=picks['DS2-A-KEYART'], title='A: key art, dais na szczycie schodów nekropolii.'),
            dict(media=picks['DS2-A-ALT'], title='A: alternatywne ujęcie (s5), szersze naramienniki i miecz wbity ostrzem w dół.'),
            dict(media=picks['DS2-B'], title='B Eternal Undead Emperor: imperialny hełm, szerokie ostrze z grawerunkiem.'),
            dict(media=picks['DS2-C'], title='C Dread Sovereign: brutalny hełm, korona z ostrzy, tasakowy miecz.'),
            dict(media=picks['ENV-GATE'], title='Brama nekropolii: posągi rycerzy, setki stopni.'),
            dict(media=picks['ENV-THRONE'], title='Sala tronowa: dais, sarkofagi, sklepienia, światło księżyca.'),
            dict(media=picks['ENV-BRIDGE'], title='Most żałobników: posągi z latarniami dusz, forteca iglic.'),
            dict(media=picks['ENV-BELL'], title='Sanktuarium Popielnego Dzwonu: pęknięty dzwon nad ołtarzem (lore domeny).'),
            dict(media=picks['ENV-CRYPT-ISO'], title='Krypta królewska z kamery strategicznej: filary, ołtarz, sarkofagi, krąg run.'),
            dict(media=AU('DS_INTRO_02_EN'), title='DS_INTRO_02 EN: „I was a king before your gods had names…”'),
            dict(media=AU('DS_INTRO_02_PL'), title='DS_INTRO_02 PL: „Byłem królem, zanim wasi bogowie mieli imiona…”'),
            dict(media=AU('DS_PHASE_04_EN'), title='DS_PHASE_04 EN (enrage).'),
            dict(media=AU('DS_PHASE_04_PL'), title='DS_PHASE_04 PL (enrage).'),
            dict(media=AU('DS_DEFEAT_01_EN'), title='DS_DEFEAT_01 EN.'),
            dict(media=AU('DS_DEFEAT_01_PL'), title='DS_DEFEAT_01 PL.'),
        ],
        choices=[
            dict(id='DS2-VARIANT', title='Death Sovereign po REVISE: wariant do referencji produkcyjnej (bramka ART-004: koncepcja)', options=[
                dict(id='A', title='A Frozen Death King (rekomendacja)', description='Najczystsza sylwetka i dominująca postawa, miecz wbity w lód, aureola tylko jako efekt mocy. Hełm ma metalową, czaszkopodobną zasłonę twarzy: oceń, czy nie jest za blisko „odsłoniętej czaszki”.', media=picks['DS2-A']),
                dict(id='B', title='B Eternal Undead Emperor', description='Imperialny, z mieczem opartym o ziemię. Szerokie, zdobione ostrze jest bardziej ceremonialne niż bojowe.', media=picks['DS2-B']),
                dict(id='C', title='C Dread Sovereign', description='Najbardziej brutalny, wygląda jak boss raidu. Pochylona postawa jest mniej królewska. Stopy mają pazurzaste sabatony.', media=picks['DS2-C']),
                dict(id='MIX', title='MIX', description='Podaj identyfikatory składników, np. DS2-A-FROZEN_s0 sylwetka + miecz z DS2-C-DREAD_s3.'),
                dict(id='REVISE', title='REVISE', description='Kolejna runda z uwagami.')]),
            dict(id='ENV-U06', title='Środowiska: które koncepcje przenieść do sceny Unity', options=[
                dict(id='GATE', title='Brama nekropolii', description='Wejście do domeny i pierwsze wrażenie.', media=picks['ENV-GATE']),
                dict(id='THRONE', title='Sala tronowa', description='Arena bossa Death Sovereign.', media=picks['ENV-THRONE']),
                dict(id='BRIDGE', title='Most żałobników', description='Przejście nad przepaścią, już obecne w kicie U05.', media=picks['ENV-BRIDGE']),
                dict(id='BELL', title='Sanktuarium Dzwonu', description='Unikatowa sala domeny. Ciepłe światło kontrastuje z resztą.', media=picks['ENV-BELL']),
                dict(id='CRYPT_ISO', title='Krypta (kamera strategiczna)', description='Wzorzec czytelności dla Architekta.', media=picks['ENV-CRYPT-ISO'])]),
            dict(id='VOICE-ORTHAN', title='Głos Orthana: tożsamość (po odsłuchu)', options=[
                dict(id='ACCEPT', title='Przyjmij głos', description='Referencja orthan_voice_cand0 (najniższy ton, mediana F0 66 Hz) jako stała tożsamość EN/PL.', media=AU('ORTHAN_REEL_EN')),
                dict(id='OTHER_CANDIDATE', title='Inny kandydat VoiceDesign', description='cand1 lub cand2 (pliki w audio/raw, lokalnie).'),
                dict(id='REVISE_PL', title='Popraw PL', description='Np. obniżyć ton w kwestiach z F0 > 110 Hz albo zmienić cfg/exaggeration.', media=AU('ORTHAN_REEL_PL'))]),
            dict(id='CHARACTER-FIX', title='Postacie: następny krok', options=[
                dict(id='OGRE_ORC_FIRST', title='Najpierw dłoń ogra i głowa orka', description='Z audytu U05, bez remeshu, porównanie BEFORE/AFTER.'),
                dict(id='DS_FIRST', title='Najpierw referencja produkcyjna Death Sovereign', description='Po wyborze wariantu: przód, bok, tył, potem model 3D (TRELLIS.2 lokalnie).')]),
        ],
        changes=[
            'Death Sovereign runda 1: 3 kierunki × 9 ujęć, popiersia, key arty, MIX B + dzwon A (paint-over z blockoutem, piksele poza maską bez zmian).',
            'Death Sovereign runda 2 (REVISE): 24 ujęcia, 3 zbliżenia hełmów, 3 key arty, efekt mocy, test kamery strategicznej; plansza DS2_BOARD.',
            'Środowiska: 5 tematów × 3 rendery, plansza ENV_BOARD.',
            'Dialogi: `art/source/dialogue/DS_orthan_pack_v1.json` (schemat ds.dialogue.v1: id, kategoria, wyzwalacz, EN, PL, reżyseria głosu, post-FX).',
            'Głos: `u06_tts_qwen.py` (VoiceDesign → Base), `u06_tts_chatterbox.py` (PL, offline z lokalnego cache), `u06_audio_post.py` (FFmpeg, LUFS, F0, podobieństwo mówcy).',
            'Chatterbox Multilingual 0.1.7 zainstalowany w osobnym venv `Documents/AI_TOOLS/Chatterbox` (torch 2.8 cu128, wagi 3,0 GB, licencja MIT kodu i modelu; dodaje niesłyszalny znak wodny Perth).',
            'Narzędzia grafiki: `gpu_guard.py` (zastępuje brakujący GPU_RESOURCE_MANAGER), `u06_factory.py`, `u06_clean.py`, `u06_mix_bells.py`, `u06_ds2.py`, `u06_report.py`.',
        ],
        blockers=['Model 3D Death Sovereign wstrzymany przez właściciela do zatwierdzenia planszy DS2.',
                  'Odsłuch głosu: wymagany człowiek (NOT RUN).',
                  'Poprawki modeli postaci: NOT RUN w U06.',
                  'Inpainting FLUX Schnell wpisuje tekst zamiast go usuwać, więc pseudo-podpisy przycinam (DS2-C, A-POWER, ENV-BRIDGE).',
                  'Pliki krasnoluda U02 i materiały trolla w drzewie roboczym nadal czekają na decyzję właściciela (nie dotykane).'],
        next=['Wybór wariantu Death Sovereign (A/B/C/MIX), potem referencja produkcyjna przód/bok/tył, a po akceptacji model 3D.',
              'Odsłuch i decyzja o głosie; potem import kwestii do Unity (AudioClip + dane dialogów, wyzwalacze z pakietu).',
              'Wybrane środowisko do sceny Unity z nowym oświetleniem; poprawka dłoni ogra i głowy orka.'],
        review_files=[dict(source='reports/U06/data/test-unity.json', group='tests'),
                      dict(source='reports/U06/data/resources_summary.json', group='tests'),
                      dict(source='reports/U06/data/voice_metrics.json', group='tests'),
                      dict(source='reports/U06/data/DS_orthan_pack_v1.json', group='tests')],
        tests=tests,
    )
    (REP / 'report.json').write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')
    print('REPORT_JSON_OK', len(tests), 'media', round(sum(f.stat().st_size for f in M.rglob('*.webp')) / 1e6, 1), 'MB')


if __name__ == '__main__':
    main()

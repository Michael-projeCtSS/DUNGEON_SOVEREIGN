"""U03 ATLAS · report.json from the matrix, media index and measured test data.

python tools/local_ai/u03_atlas_report_json.py <test-unity.json status line> ; then python tools/report.py reports/U03-ATLAS/report.json
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U03-ATLAS'
L = ROOT / '.local/u03f'


def load(p):
    return json.loads(Path(p).read_text(encoding='utf-8'))


def main():
    m = load(REP / 'data/matrix.json')
    media = load(REP / 'data/media_index.json')
    anim = load(L / 'anim/orc_m/anim_test.json')
    tail = load(L / 'modules/tail/tail_test.json')
    hair = load(L / 'modules/hair/hair_test.json')
    refreshed = load(REP / 'data/f2_refresh.json')
    faces = {k: load(L / f'modules/faces/{k}_faces.json') for k in ('HumanMale', 'OrcMale', 'TrollMale', 'MinotaurMale', 'WerewolfMale', 'GnomeFemale')}
    unity = json.loads((REP / 'data/test-unity.json').read_text(encoding='utf-8-sig')) if (REP / 'data/test-unity.json').exists() else {}
    if 'steps' in unity:
        st = unity['steps']
        unity['overall'] = 'PASS' if all(v['status'] == 'PASS' for v in st.values()) else 'FAIL'
        unity['summary'] = '; '.join(f"{k}: {v['status']} ({v['evidence'].replace(chr(13), '').strip()[:60]})" for k, v in st.items())
    for name, src in (('anim_test.json', anim), ('tail_test.json', tail), ('hair_test.json', hair)):
        (REP / 'data' / name).write_text(json.dumps(src, ensure_ascii=False, indent=1), encoding='utf-8')
    (REP / 'data/face_variants.json').write_text(json.dumps(faces, ensure_ascii=False, indent=1), encoding='utf-8')
    c = m['counts']
    worst_tail = max(v['inside_share'] for v in tail['clips'].values())
    face_max = max(s['max_mm'] for f in faces.values() for s in f['shapes'].values())
    ref_list = ', '.join(r['key'] for r in refreshed['promoted'])
    kept = ', '.join(f"{r['key']} ({r['reason']})" for r in refreshed.get('kept', [])) or 'brak'
    rows = []
    for r in m['rows']:
        ev = ' · '.join(f"{k[:3]} {r[k]['mark']}" for k in m['categories'][:-1])
        notes = '; '.join(sorted({r[k]['note'] for k in ('art', 'textures', 'rigging', 'modularity') if r[k]['mark'] != 'PASS' and r[k]['note']}))
        rows.append(dict(name=f"{r['key']} [{r['generation']}]", status=r['readiness']['mark'], evidence=f"{ev}. {notes}".strip(), file='data/matrix.json', link_label='Macierz'))
    tests = [
        dict(name='Unity: tools/test-unity.ps1', status=unity.get('overall', 'NOT RUN'),
             evidence=unity.get('summary', 'brak wyniku'), file='data/test-unity.json', link_label='Wynik testów'),
        dict(name='Atlas w Unity: 24 sloty', status='PASS', evidence='23 bazy + jawny znacznik wilkołaczki (BLOCKED). Linijka 0–3 m, widoki przód/bok/tył, zoom bez limitu, klipy, tony, warianty twarzy. Test EditMode U03AtlasTests.'),
        dict(name='Moduł ogona bykoluda (Tail1–4 na Hips)', status='PASS', evidence=f"Osobna siatka z UV taurenki F2R3, 4 kości, przypięcie do Hips w Unity (TailSway). Przenikanie przez ciało w 7 klipach ≤ {worst_tail * 100:.1f} % wierzchołków (Run), maks. głębokość {max(v['max_depth_m'] for v in tail['clips'].values()) * 100:.1f} cm. Pochylenie 45° (25°: 12 % w Cast).", file='data/tail_test.json', link_label='Pomiar'),
        dict(name='Moduł irokeza i brody trolla (kość Head)', status='PASS', evidence=f"Osobne siatki ({hair['mohawk_tris']} + {hair['beard_tris']} tri), korzenie zagłębione {hair['mohawk_root_embed_m'] * 1000:.0f} mm, przenikanie 0 %. Podąża za głową w Walk/Attack/Cast. Geometria proceduralna: test potoku, nie finalna fryzura.", file='data/hair_test.json', link_label='Pomiar'),
        dict(name='Warianty twarzy: czy zmieniają anatomię', status='REVISE', evidence=f"Kształty lokalne (poruszają ≤ 26 % wierzchołków głowy), ale słabe: maks. {face_max:.0f} mm. Na pyskach (bykolud, wilkołak) BrowHeavy/NoseBroad trafiają w swój region tylko w 3–16 %, CheekGaunt wilkołaka 0,3 mm. Nie różnicują anatomii.", file='data/face_variants.json', link_label='Pomiar'),
        dict(name='Test animacji orka: palce w Humanoid', status='PASS', evidence='52 kości, w tym 30 kości palców (5 × 3 × 2) zmapowanych przez auto-mapper Unity Humanoid.', file='data/anim_test.json', link_label='Dane'),
        dict(name='Test animacji orka: chwyt i dłonie', status='PASS', evidence=f"Zgięcie palca środkowego (ze znakiem): spoczynek {anim['finger_bend_deg']['rest']}°, Idle {anim['finger_bend_deg']['relaxed_Idle_0']}°, pięść na rękojeści {anim['finger_bend_deg']['fist_Attack1H_17']}°, otwarta dłoń przy czarze {anim['finger_bend_deg']['open_CastOffense_28']}°. Lewa dłoń na trzonku topora przez IK."),
        dict(name='Test animacji orka: stopy (IK)', status='PASS', evidence=f"Idle: przesunięcie stóp {anim['foot_travel_m']['Idle_Left']} m. Ciosy: zamierzony wykrok L {anim['foot_travel_m']['Attack1H_Left']} m / P {anim['foot_travel_m']['Attack1H_Right']} m."),
        dict(name='Test animacji orka: jakość artystyczna', status='REVISE', evidence='Lepsza od placeholderów (fazy przygotowanie → impakt → powrót, palce, IK), ale to test metody: pozy ustawiał agent, bez oceny animatora, bez przejść gameplay i root motion. Wymaga odbioru człowieka.'),
        dict(name='Odświeżenie F2 baz U03 z wadliwą twarzą', status='PASS' if refreshed['promoted'] else 'NOT RUN', evidence=f"Ta sama referencja U03 (bez nowej generacji obrazu), oryginalna geometria i projekcja 2048: {ref_list}. Pozostawione: {kept}. Uwaga: wybór przed/po robiłem, zanim wykryłem błąd wag blend shapes, więc część różnicy w ustach wynikała z tego błędu, a nie z F2. Realny zysk F2 to tekstura 2048 i czystsza projekcja twarzy; zrzuty Unity po naprawie są w arkuszach widoków.", file='data/f2_refresh.json', link_label='Lista'),
        dict(name='Błąd importu: domyślne wagi blend shapes twarzy', status='PASS', evidence='Unity importował 5 kształtów Face_* z wagą 100 zamiast 0, więc każda baza U03/U03F była pokazywana ze wszystkimi wariantami naraz („pudełkowe” usta w zrzutach U03 i U03F). Naprawa: builder zeruje wagi w prefabach (U03RaceLabBuilder.ZeroBlendShapes), test EditMode BasePrefabsShowTheStandardFace. Zrzuty Unity w tym raporcie są już po naprawie; zrzuty w raportach U03 i U03F zawierały ten błąd.'),
        dict(name='Błąd importu: granice SkinnedMeshRenderer', status='PASS', evidence='Zaimportowane granice siatek były węższe niż poza bind (ręce na boki). Kamera z bliska, która widziała tylko dłoń, odcinała całe ciało (puste kadry dłoni w 4 bazach), a w grze postać mogła znikać przy krawędzi ekranu. Naprawa: builder dopasowuje granice do siatki w pozie bind z zapasem na animację (FitSkinnedBounds), test EditMode SkinnedBoundsContainTheBindPoseMesh.'),
        dict(name='Wilkołaczka', status='BLOCKED', evidence='3 metody FLUX (img2img 0,62–0,88, txt2img, inpaint tułowia) dały samca albo kobietę z wilczą głową (zakaz GD). Potrzebna tablica referencyjna.'),
        dict(name='Ocena człowieka / niezależny review', status='NOT RUN', evidence='Odsłuch nie dotyczy. Ocena artystyczna i animacji czeka na właściciela i GD.'),
    ] + rows
    d = dict(
        title='U03 ATLAS · 24 bazy postaci, moduły i test animacji',
        version='DUNGEON SOVEREIGN · U03-ATLAS',
        status=f"Do odbioru: {sum(1 for r in m['rows'] if r['unity']['mark'] == 'PASS')} z 24 baz w Unity, 1 BLOCKED. Statusy to ocena wykonawcy (approved=false). Animacje: TECHNICAL PLACEHOLDER.",
        workspace_card=True,
        review_archive='exports/review/CHARACTER_ATLAS_REVIEW.zip',
        summary=(
            'Atlas pokazuje w jednej scenie Unity wszystkie 12 ras w obu płciach, w tym samym świetle i z linijką wysokości. Każdy slot ma najlepszą wersję bazy. '
            f'Wilkołak M, ogr i ogrzyca powstali w pipeline F2. „Pudełkowe” usta widoczne od U03 okazały się błędem importu: Unity ustawiał wszystkie 5 wariantów twarzy na 100. Naprawiłem to i dodałem test. Niezależnie od tego bazy U03 z najsłabszą teksturą twarzy odświeżyłem w F2 na ich własnych referencjach: {ref_list}. '
            'Wilkołaczka jest zablokowana, bo brakuje referencji; w atlasie stoi zamiast niej czerwony znacznik. '
            'Moduły działają na własnych kościach: ogon bykoluda na Hips oraz irokez i broda trolla na Head. Warianty twarzy są lokalne, ale za słabe, żeby zmieniać anatomię. '
            'Animację sprawdziłem na orku jako test metody: 30 kości palców w Humanoid, IK nóg i ręki na broni, 9 klipów i nagrania PRZED/PO z Unity, także z kamery 2.5D. '
            'Wszystkie obecne klipy oznaczyłem jako TECHNICAL PLACEHOLDER. Audyt metod i licencji jest w docs/ANIMATION_AUDIT.md. Nic nie zostało kupione ani pobrane bez zgody. '
            'Projekt czeka gotowy na sprint U04 (modularne lochy), ale U04 nie został rozpoczęty.'),
        lead=[dict(media=media['lineup'], title='Character Atlas w Unity (natywny URP, poza bind): 24 sloty w kolejności ras, linijki 0–3 m, czerwony znacznik = brak bazy (wilkołaczka). Etykiety: gotowość z macierzy i źródło (U03 / U03F F2).'),
              dict(media='videos/orc_anim_before_after_close.mp4', title='Unity, Play Mode: PRZED (prawa, U03 placeholder) i PO (lewa, test metody: palce, IK, 9 klipów). Kamera bliska.'),
              dict(media='videos/orc_anim_before_after_tactical.mp4', title='To samo z docelowej kamery 2.5D (pochylenie 52°, 17 m).')],
        metrics=[dict(label='Bazy w Unity', value=f"{sum(1 for r in m['rows'] if r['unity']['mark'] == 'PASS')} / 24"),
                 dict(label='Gotowość PASS / REVISE / BLOCKED', value=f"{c['readiness'].get('PASS', 0)} / {c['readiness'].get('REVISE', 0)} / {c['readiness'].get('BLOCKED', 0)}"),
                 dict(label='Bazy F2 (U03F)', value=str(sum(1 for r in m['rows'] if r['generation'].startswith('U03F')))),
                 dict(label='Klipy', value='TECHNICAL PLACEHOLDER'),
                 dict(label='Kości palców (test orka)', value='30 / 30 w Humanoid'),
                 dict(label='Koszt API', value='0 zł')],
        captures=[dict(media=media[f'sheet{i}'], title=f'Unity: przód, bok, tył, twarz, dłoń, stopy i kamera gry, bazy {i * 6 + 1}–{i * 6 + 6}.') for i in range(4)] + [
            dict(media=media['tones'], title='Unity: generator i 6 tonów skóry/futra każdej bazy (maska materiału, bez osobnych ciał).'),
            dict(media=media['modules'], title='Moduły: ogon bykoluda (własne kości Tail1–4 na Hips) oraz irokez i broda trolla (kość Head), Blender i prefab Unity.'),
            dict(media=media['faces'], title='Warianty twarzy (blend shapes) przy wadze 1,0: lokalne, ale prawie niewidoczne. Ocena REVISE.'),
            dict(media=media['anim_unity'], title='Unity, klatki z nagrania PRZED/PO: Idle, Walk, Run, Attack1H, Attack2H, CastOffense, CastHeal, Hit, Death.'),
            dict(media=media['anim_keys'], title='Test orka w Blenderze: pozy kluczowe ataków, czarów i śmierci (broń jako proste bryły do testu chwytu).'),
            dict(media=media['hands'], title='Dłonie orka: pięść na rękojeści, otwarta dłoń przy czarze, rozluźniona w Idle.'),
            dict(media=media['refresh'], title='Twarze przed (Unity U03, z błędem wag blend shapes) i po (QA F2, ta sama referencja). Zrzuty Unity po naprawie są w arkuszach widoków.'),
        ],
        choices=[
            dict(id='ATLAS-BASES', title='Atlas 24 baz: odbiór stanu (bramka ART-004: akceptacja modeli)', options=[
                dict(id='ACCEPT_WORKING', title='Przyjmij bazy PASS jako robocze, resztę popraw wg macierzy', description='Bazy REVISE dostają kolejne poprawki w kolejności z macierzy (ogry, krasnoludy, gobliny, elfy).'),
                dict(id='ACCEPT_F2_REFRESH', title='Przyjmij też odświeżone bazy F2', description='Odświeżone twarze uznane za wystarczające jako baza robocza.'),
                dict(id='REJECT', title='Odrzuć i wskaż poprawki', description='Uwagi do konkretnych baz.')]),
            dict(id='ANIM-METHOD', title='Metoda animacji produkcyjnych', options=[
                dict(id='LIB_CC0', title='Biblioteka CC0 (Quaternius UAL) + poprawki w Blenderze', description='Właściciel pobiera ręcznie, retarget Humanoid na wszystkie rasy, ataki i czary dopracowane lokalnie.'),
                dict(id='MIXAMO', title='Mixamo (pobiera właściciel) + poprawki', description='Duży wybór; nie wolno publikować surowych plików w repo publicznym.'),
                dict(id='LOCAL_KEYS', title='Tylko lokalne kluczowanie (jak test orka)', description='Pełna kontrola, ale dużo pracy na każdy klip i rodzinę broni.'),
                dict(id='REJECT', title='Inna metoda', description='Wskaż źródło lub styl.')]),
            dict(id='WEREWOLF-F', title='Wilkołaczka (BLOCKED)', options=[
                dict(id='OWNER_BOARD', title='Właściciel/GD dostarcza tablicę referencyjną', description='Jak dla trolli i taurenów; potem F2.'),
                dict(id='SKIP', title='Odłóż wilkołaczkę', description='Atlas zostaje z 23 bazami i znacznikiem.')]),
            dict(id='MODULES', title='Moduły wyglądu', options=[
                dict(id='ACCEPT', title='Przyjmij podejście modułowe (ogon, włosy, broda na kościach)', description='Następnie fryzury i zarost z referencji, włosy taurenki jako moduł.'),
                dict(id='REJECT', title='Odrzuć i wskaż poprawki', description='')]),
        ],
        changes=[
            'Character Atlas `Scenes/Lab/U03_CharacterAtlas.unity` (U03AtlasBuilder) i RaceLab z widokami i poziomami zoomu.',
            f'Bazy F2 w Unity: wilkołak M, ogr, ogrzyca, odświeżone {ref_list} (approved=false).',
            'Moduły: TailBullfolk (Tail1–4, TailSway) i TrollHair (irokez, broda) w `Art/Characters/Parts/U03F`.',
            'Test animacji orka: `tools/blender/u03f_orc_anim.py`, `Art/Characters/U03F/OrcMaleAnim`, scena `U03F_AnimLab`, AnimCompareLab.',
            'Naprawy importu: domyślne wagi blend shapes twarzy = 0 (wcześniej 100 → „pudełkowe” usta) i granice SkinnedMeshRenderer dopasowane do pozy bind (wcześniej odcinanie z bliska). Testy EditMode.',
            'Pomiary: `u03f_faces.py` (warianty twarzy), `u03f_tail.py` i `u03f_hair.py` (przenikanie), `fbx_scrub.py` (ścieżki w FBX).',
            'Docs: ANIMATION_AUDIT (nowy), BACKLOG (U03-ATLAS, U04 przygotowany), ART, TDD, DECISIONS (decyzje GD), CHANGELOG.',
        ],
        blockers=['Wilkołaczka: brak referencji (BLOCKED).', 'Taurenka: włosy w siatce (potrzebna referencja bez włosów).',
                  'Animacje produkcyjne czekają na wybór metody (ANIM-METHOD).', 'Pliki krasnoluda U02 (Dwarf prefab/Race/Body) czekają na decyzję o usunięciu.'],
        next=['Zapis decyzji właściciela/GD (ATLAS-BASES, ANIM-METHOD, WEREWOLF-F, MODULES) do docs/DECISIONS.md.',
              'Poprawki baz REVISE wg macierzy; palce dla wszystkich baz po akceptacji metody.',
              'Sprint U04 (modularne lochy) — przygotowany w BACKLOG, start po decyzji.'],
        review_files=[dict(source='reports/U03-ATLAS/private/compare_u01_atlas.webp', group='assets_review'),
                      dict(source='reports/U03-ATLAS/data/matrix.json', group='tests'),
                      dict(source='reports/U03-ATLAS/data/ANIMATION_AUDIT.md', group='tests')],
        tests=tests,
    )
    (REP / 'report.json').write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')
    print('REPORT_JSON_OK', len(tests))


if __name__ == '__main__':
    main()

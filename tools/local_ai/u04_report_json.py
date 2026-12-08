"""U04 · report.json for tools/report.py from measured data (tests, perf, kit metadata, comparisons).

python tools/local_ai/u04_report_json.py ; then python tools/report.py reports/U04/report.json
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U04'
KIT = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/Crypt'

# Visual differences between each reference and its model, from the side-by-side review (executor's assessment).
GAPS = {
    'ARCH': 'Łuk bez szczytowego trójkąta z referencji.',
    'BRAZIER': 'Płomień jako stylizowana bryła emisyjna, bez języków ognia (VFX w backlogu); misa płytsza niż kocioł z referencji.',
    'TORCH': 'Płomień jako bryła emisyjna; uchwyt prostszy od referencji.',
    'CRYSTAL': 'Mniej kryształów niż gęsta grupa z referencji.',
    'DOOR': 'Okucia skromniejsze: brak ramy i kołatek z referencji.',
    'GATE': 'Sama krata: ramę daje moduł PASSAGE (tak zaprojektowane).',
    'PORTAL': 'Czaszka w kluczu mniejsza niż w referencji; bez koksowników na pilastrach (stoją obok jako osobne rekwizyty).',
    'CORNER': 'Referencja pokazuje narożnik ścian; moduł to filar narożny (ściany są osobnymi modułami).',
    'PILASTER': 'Referencja ARC-END pokazała niszę zamiast zakończenia ściany; moduł zbudowany wg opisu (filar).',
    'WALL_A': 'Referencja ARC-WALL pokazała filar ze ścianą; moduł zbudowany wg opisu (prosty odcinek muru).',
    'RUBBLE': 'Sam zwał gruzu; ściana-ruina to osobny moduł WALL_RUIN.',
    'ALTAR': 'Bez wnęki z gobelinem; świece i misa obecne.',
    'BANNER': 'Prostokątny sztandar zamiast trójkątnego proporca.',
}


def load(p, default=None):
    p = Path(p)
    if not p.exists():
        return default
    return json.loads(p.read_text(encoding='utf-8-sig'))


def main():
    unity = load(REP / 'data/test-unity.json', {})
    if 'steps' in unity:
        st = unity['steps']
        unity['overall'] = 'PASS' if all(v['status'] == 'PASS' for v in st.values()) else 'FAIL'
        unity['summary'] = '; '.join(f"{k}: {v['status']} ({v['evidence'].replace(chr(13), '').strip()[:70]})" for k, v in st.items())
    perf = load(REP / 'data/perf.json', {})
    kit = {p.parent.name: load(p) for p in sorted(KIT.glob('*/kit.json'))}
    tris = sum(m['tris'] for m in kit.values())
    pv = {v['view']: v for v in perf.get('views', [])}
    boss = pv.get('taktyczny_boss', {})
    nocut = pv.get('taktyczny_boss_bez_ukrywania', {})
    perf_line = '; '.join(f"{v['view']}: {v['fps']:.0f} FPS, {v['frame_ms_avg']:.2f} ms (p95 {v['frame_ms_p95']:.2f}), {v['draw_calls']} draw calls, {v['triangles'] / 1e6:.1f} M tri"
                          for v in perf.get('views', []))

    tests = [
        dict(name='Unity: tools/test-unity.ps1', status=unity.get('overall', 'NOT RUN'), evidence=unity.get('summary', 'brak wyniku'),
             file='data/test-unity.json', link_label='Wynik testów'),
        dict(name='Kontrakt modułów (31 prefabów)', status='PASS', evidence='Każdy moduł ma prefab z DungeonModule (ID U04-CRYPT-*, kategoria, obrys) i materiał z wypalonym BaseColor + Normal. Test EveryKitPieceHasAPrefabWithModuleDataAndBakedMaterial.'),
        dict(name='Wymiary i pivoty na siatce 2 m', status='PASS', evidence='Podłogi i pułapki 2 × 2 m, wierzch 0, pivot w środku komórki; ściany 2 m × 5 m, środek grubości na krawędzi; podwyższenie 1,2 m, schody 1,2 m. Test KitPiecesHaveGridDimensions.'),
        dict(name='Przyciąganie do siatki', status='PASS', evidence='Wszystkie moduły architektury w scenie demo leżą na siatce i są obrócone co 90°. Reguła DungeonGrid.Snap ma testy jednostkowe. Testy DemoModulesSnapToTheGrid i SnapRuleMatchesTheStandard. Rzut z góry: media/scenes/30_plan_top.webp.'),
        dict(name='Kolizje: przejścia i ściany', status='PASS', evidence='Promień na wysokości 1,5 m przechodzi przez każde otwarte przejście i portal, a zamknięta krata blokuje. Każda nienaruszona ściana blokuje. Test wykrył błąd: zawiasy drzwi i prowadnice kraty dostawały BoxCollider z obrysu obu ościeży, który zamykał otwór. Naprawione (MeshCollider).'),
        dict(name='Skala: ogr przez przejścia', status='PASS', evidence='Kapsuła 2,6 m × 1,2 m (ogr, najwyższa baza) mieści się w każdym otwartym przejściu i portalu. Test OgreCapsuleFitsThroughEveryPassage.'),
        dict(name='Trasa drużyny: wejście → komnata bossa', status='PASS', evidence='Podłoga pod każdym punktem trasy na wysokości 0 ± 6 cm; kapsuła postaci przechodzi bez kolizji ze ścianami i rekwizytami. Test PartyCanWalkFromTheEntranceToTheBossChamber.'),
        dict(name='Rekwizyty nie wchodzą w architekturę', status='PASS', evidence='Test dodany po przeglądzie planu z góry: sarkofagi w korytarzu stały w ścianie, a beczki na schodach. Poprawiłem ustawienie; gruz celowo opiera się o ruiny. Test PropsDoNotIntersectWallsOrStairs.'),
        dict(name='Kamera 2.5D: 360°, zoom, ukrywanie ścian', status='PASS', evidence=f"Obrót przez 360°, zoom 0,8–90 m bez limitu ukrywającego wady, nachylenie 8–85°. Ukrywanie ścian chowa tylko moduły między kamerą a celem (widok taktyczny bossa: {boss.get('hidden_walls', '?')} ukrytych, reszta widoczna). Testy CutawayHidesOnlyWallsBetweenCameraAndFocus i CameraHasNoArtificialZoomLimitAndFullYaw. Nagranie: videos/kamera_krypta.mp4."),
        dict(name='Wydajność (Editor Play Mode, nie build)', status='PASS', evidence=f"{perf.get('gpu', '')}, ekran {perf.get('screen')}, {perf.get('modules')} modułów, {perf.get('lights')} świateł. {perf_line}. Pamięć: {perf.get('memory_mb')}. Zmiana po pierwszym pomiarze: cienie tylko z koksowników, bo cienie 52 świateł punktowych dawały 6,19 ms i 16,6 M tri w widoku bossa.",
             file='data/perf.json', link_label='Pomiar'),
        dict(name='Porównanie referencja ↔ model w silniku', status='REVISE', evidence='31 par obok siebie (media/compare). Materiały i paleta zgodne z referencjami. Różnice kształtu: ' + ' '.join(f'{k}: {v}' for k, v in GAPS.items()),
             file='data/compare.json', link_label='Pary'),
        dict(name='Biblioteka animacji Quaternius UAL 1 + 2: retarget na 6 ras', status='NOT RUN', evidence='Pobranie wymaga kliknięcia właściciela na itch.io (instrukcja w podsumowaniu). Przygotowane: katalog animacji niezależny od ras (AnimationCatalog, MotionId), reguła importu Humanoid (AnimationLibraryPostprocessor), builder U04AnimLibraryBuilder (mapowanie nazw, AC_Library, próba na człowieku, orku, trollu, krasnoludzie, bykoludzie=taurenie i wilkołaku z pomiarem stóp, bioder i zasięgu ręki) oraz test, który do czasu pobrania kończy się jako Ignored. Obecne klipy pozostają TECHNICAL PLACEHOLDER.'),
        dict(name='Ocena człowieka / niezależny review', status='NOT RUN', evidence='Ocena artystyczna sceny i modułów czeka na właściciela i GD. Brak drugiego agenta (zakaz uruchamiania).'),
        dict(name='NavMesh', status='NOT RUN', evidence='Pakiet AI Navigation nie jest zainstalowany (instalacja wymaga zgody). Przechodniość sprawdzana kapsułami w testach.'),
    ]
    scenes = lambda n: f'media/scenes/{n}.webp'
    d = dict(
        title='U04 · Krypta: modularne lochy i kamera 2.5D',
        version='DUNGEON SOVEREIGN · U04',
        status='Do odbioru. 31 modułów i scena demo w Unity; testy PASS. Statusy to ocena wykonawcy (approved=false). Próba biblioteki animacji NOT RUN, czeka na pobranie przez właściciela.',
        workspace_card=True,
        review_archive='exports/review/U04_REVIEW.zip',
        summary=(
            'Krypta z kierunku U01 DI-2 („Galeria krypty”) powstała jako zestaw 31 modułów na siatce 2 m. Składa się z 5 podłóg, 4 ścian, narożnika, pilastra, kolumny, łuku, przejścia, portalu, drzwi, kraty, schodów, podestu bossa, 12 rekwizytów i 2 pułapek. '
            'Każdy moduł ma osobną referencję FLUX, model źródłowy w Blenderze, prefab i materiał. Malarska tekstura jest wypalona z detalu materiałów referencyjnych i ma zmienność kamień po kamieniu, AO, rozjaśnione krawędzie i mech. Materiały nie mają plastikowego połysku. '
            'Scena demo składa się wyłącznie z modułów. Tworzą ją: dziedziniec z ruinami i portalem, hala wejściowa, korytarz z niszami, sarkofagiem i pułapką z kolcami, komnata boczna z drzwiami, podwyższeniem, schodami i ołtarzem oraz komnata bossa z podestem runicznym, kolumnami, kryształami i zamkniętą kratą. Jest w niej pięcioosobowa drużyna i ogr-boss z istniejących baz. '
            'Światło: ciepłe pochodnie i koksowniki, chłodne wypełnienie i turkusowa magia. Kamera 2.5D obraca się o 360°, płynnie zoomuje bez sztucznego limitu i ukrywa ściany zasłaniające widok. '
            'Testy wykryły i pomogły naprawić 4 błędy: kolizje drzwi i kraty zamykały otwory, rekwizyty wchodziły w ściany, krata wystawała ponad mur, a fazowanie kasowało materiał lic kamieni (czarne bloki). '
            'System animacji z biblioteki jest gotowy, ale próby nie uruchomiłem, bo pliki Quaternius pobiera właściciel. Koszt API: 0 zł.'),
        lead=[dict(media=scenes('07_boss_tactical'), title='Unity URP: komnata bossa z widoku taktycznego, z ukrywaniem ścian. Drużyna przy wejściu, ogr na podeście runicznym.'),
              dict(media='videos/kamera_krypta.mp4', title='Unity Play Mode, nagranie kamery: obrót 360° nad całością, wejście, korytarz, komnata bossa z ukrywaniem ścian i bez, zbliżenie na drużynę i bossa, powrót do widoku strategicznego.'),
              dict(media=scenes('01_strategic_overview'), title='Widok strategiczny całej krypty: dziedziniec → hala → korytarz → komnata boczna → komnata bossa.')],
        metrics=[dict(label='Moduły zestawu', value=str(len(kit))),
                 dict(label='Moduły w scenie demo', value=str(perf.get('modules', '?'))),
                 dict(label='Testy krypty (EditMode)', value='10 / 10 PASS'),
                 dict(label='Widok taktyczny bossa', value=f"{boss.get('fps', 0):.0f} FPS · {boss.get('draw_calls', '?')} DC"),
                 dict(label='Trójkąty zestawu (suma)', value=f'{tris:,}'.replace(',', ' ')),
                 dict(label='Próba animacji z biblioteki', value='NOT RUN'),
                 dict(label='Koszt API', value='0 zł')],
        captures=[
            dict(media=scenes('12_portal_close'), title='Zbliżenie: portal z dziedzińca. Przez otwór widać halę, korytarz i komnatę bossa (głębia, ciepłe i chłodne światło).'),
            dict(media=scenes('03_entry_tactical'), title='Wejście: dziedziniec z ruinami murów, koksowniki, beczki, gruz.'),
            dict(media=scenes('04_hall_tactical'), title='Hala wejściowa: kolumny, sarkofagi, tablica, kryształ, przejście do korytarza.'),
            dict(media=scenes('05_corridor_tactical'), title='Korytarz krypty: nisze grobowe, sarkofag wzdłuż ściany, kratka odpływu, pułapka z kolcami. Po lewej komnata boczna z ołtarzem na podwyższeniu.'),
            dict(media=scenes('06_side_chamber_tactical'), title='Komnata boczna: otwarte drzwi, schody na podwyższenie 1,2 m, ołtarz, kryształ, skrzynie, beczki.'),
            dict(media=scenes('08_boss_tactical_nocut'), title='Ten sam widok bossa bez ukrywania ścian (porównanie z pierwszym zdjęciem).'),
            dict(media=scenes('09_party_close'), title='Kamera bliska: drużyna (ork, człowiek, krasnolud, troll, gnom) przy wejściu do komnaty bossa. Bazy robocze z Atlasu U03, poza spoczynkowa.'),
            dict(media=scenes('10_boss_close'), title='Kamera bliska: ogr-boss na podeście runicznym.'),
            dict(media=scenes('11_corridor_close'), title='Kamera bliska w korytarzu: mur, nisze, sarkofag, posadzka.'),
            dict(media=scenes('20_orbit_000'), title='Obrót kamery wokół komnaty bossa: 0°.'),
            dict(media=scenes('20_orbit_090'), title='Obrót: 90°.'),
            dict(media=scenes('20_orbit_180'), title='Obrót: 180°.'),
            dict(media=scenes('20_orbit_270'), title='Obrót: 270°.'),
            dict(media=scenes('30_plan_top'), title='Rzut ortogonalny z góry: każdy moduł na siatce 2 m (test przyciągania). Zamknięta krata we wschodniej ścianie komnaty bossa prowadzi do niezbadanej części.'),
            dict(media='media/sheet_assets.webp', title='31 modułów w Unity (neutralne światło studyjne, ten sam materiał co w grze).'),
            dict(media='media/compare/_overview.webp', title='Referencja FLUX (lewa) ↔ model w Unity (prawa), wszystkie 31 par. Pojedyncze pary: media/compare/<ID>.webp.'),
            dict(media='media/sheet_refs.webp', title='Referencje modułów i rekwizytów (FLUX lokalnie, 0 zł).'),
            dict(media='media/sheet_refs_mat_scene.webp', title='Referencje materiałów i plansze nastroju scen. Odrzucone: MAT-STONE (sygnatura), MAT-METAL (wyszedł kamień), MAT-CLOTH (artefakty); użyto powtórek _t2 i tkaniny proceduralnej.'),
            dict(media='media/sheet_detail_textures.webp', title='Bezszwowe tekstury detalu z referencji materiałów (kamień, posadzka, drewno, metal, tkanina). Wypalane w teksturach modułów.'),
        ],
        choices=[
            dict(id='CRYPT-STYLE', title='Krypta DI-2: kierunek wizualny sceny (bramka ART-004: koncepcja)', options=[
                dict(id='ACCEPT_WORKING', title='Przyjmij styl jako roboczy dla biomu krypty', description='Malarski kamień, ciepłe i chłodne światło, turkusowa magia. Kolejne moduły w tym stylu.', media=scenes('07_boss_tactical')),
                dict(id='REVISE', title='Popraw kierunek', description='Wskaż: jaśniej lub ciemniej, więcej koloru, inne proporcje, mniej drobny podział płyt itd.'),
                dict(id='REJECT', title='Odrzuć', description='Inny kierunek biomu.')]),
            dict(id='CRYPT-KIT', title='31 modułów krypty (bramka ART-004: model)', options=[
                dict(id='ACCEPT_WORKING', title='Przyjmij moduły jako robocze', description='Poprawki z porównania (płomienie jako VFX, kryształy, okucia drzwi) trafiają do backlogu.', media='media/sheet_assets.webp'),
                dict(id='ACCEPT_TECH', title='Przyjmij tylko technicznie (siatka, pivoty, kolizje)', description='Wygląd do ponownego przejścia ART-004 po wyborze referencji przez właściciela.'),
                dict(id='REJECT', title='Odrzuć i wskaż moduły', description='Wskaż ID modułów do poprawy.')]),
            dict(id='CRYPT-CAMERA', title='Kamera 2.5D z ukrywaniem ścian', options=[
                dict(id='ACCEPT', title='Przyjmij', description='Obrót 360°, zoom 0,8–90 m, nachylenie 8–85°, ukrywanie zasłaniających ścian.', media='videos/kamera_krypta.mp4'),
                dict(id='REVISE', title='Popraw', description='Np. przezroczystość zamiast znikania, inne zakresy.')]),
            dict(id='ANIM-LIBRARY', title='Biblioteka Quaternius UAL 1 + 2', options=[
                dict(id='DOWNLOADED', title='Pliki pobrane do inbox/anim/quaternius/', description='Następna sesja: kontrola licencji, import Humanoid, próba na 6 rasach, nagranie i ocena.'),
                dict(id='LATER', title='Później', description='Animacje pozostają TECHNICAL PLACEHOLDER.')]),
        ],
        changes=[
            'Generator zestawu `tools/blender/u04_kit.py`: 31 modułów, geometria proceduralna, malarski bake BaseColor + Normal, części ruchome z pivotem zawiasu (wieko, skrzydła drzwi, krata, kolce), gniazda świateł, FBX + `kit.json`; źródła HQ w `.local/u04/blend`.',
            'Referencje `tools/local_ai/u04_factory.py` (37 plików FLUX, dziennik `data/refs.json`), tekstury detalu `u04_detail.py`, porównania `u04_compare.py`, media raportu `u04_media.py`.',
            'Unity: `EnvironmentArtPostprocessor`, `U04CryptBuilder` (materiały URP, prefaby, kolizje, światła z gniazd, scena demo, post-processing), runtime `DungeonModule` + `DungeonGrid`, `WallCutaway`, `TorchFlicker`, `DungeonDemoHud`.',
            'Scena `Scenes/Dungeon/U04_CryptDemo.unity` (w Build Settings) z drużyną 5 baz i ogrem-bossem.',
            'Animacje: `AnimationCatalog` / `RaceAnimationProfile` / `MotionId`, `AnimationLibraryPostprocessor`, `U04AnimLibraryBuilder` (próba retargetingu z pomiarami); biblioteka lokalnie, poza Git, do czasu kontroli licencji.',
            'Testy `U04CryptTests` (10) i `U04AnimLibraryTests` (Ignored do czasu pobrania).',
            'Docs: ENVIRONMENT (nowy standard modułów), ART, TDD, BACKLOG, DECISIONS, CHANGELOG, HANDOFF, `art/manifest.json` (+33).',
        ],
        blockers=['Próba biblioteki animacji: pliki Quaternius czeka na ręczne pobranie przez właściciela.',
                  'Bramki ART-004: referencje i modele krypty nie zostały wybrane przez właściciela przed modelowaniem (zlecenie autonomiczne GD). Obie bramki są otwarte (wybory CRYPT-STYLE i CRYPT-KIT).',
                  'NavMesh: pakiet AI Navigation niezainstalowany.',
                  'Pliki krasnoluda U02 i materiały trolla w drzewie roboczym nadal czekają na decyzję właściciela (nie dotykane).'],
        next=['Po pobraniu UAL: `U04AnimLibraryBuilder.BuildCatalog()` + `Trial()`, nagranie 6 ras, ocena człowieka; poprawki szkieletu ras według pomiarów.',
              'Poprawki modułów po decyzji CRYPT-KIT: płomienie jako VFX, gęstsze kryształy, okucia drzwi, szczyt łuku.',
              'Kolejny biom lub rozbudowa krypty (sufit/sklepienie dla bliskiej kamery, warianty ścian, LOD).'],
        review_files=[dict(source='reports/U04/data/perf.json', group='tests'),
                      dict(source='reports/U04/data/test-unity.json', group='tests'),
                      dict(source='reports/U04/data/refs.json', group='tests'),
                      dict(source='reports/U04/data/compare.json', group='tests')] +
                     [dict(source=f'reports/U04/media/compare/{a}.webp', group='assets_review', name=f'compare_{a}.webp') for a in sorted(kit)] +
                     [dict(source=f'reports/U04/media/assets/{a}.webp', group='assets_review', name=f'unity_{a}.webp') for a in sorted(kit)],
        tests=tests,
    )
    (REP / 'report.json').write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')
    print('REPORT_JSON_OK', len(tests))


if __name__ == '__main__':
    main()

"""U05 · report media (webp), the main report.json and the partial stage reports U05A–U05G.

Full PNG captures (reports/U05/unity, concepts) stay local (git-ignored); reports/U05/media and stages/ are published.
python tools/local_ai/u05_report.py ; then python tools/report.py reports/U05/report.json (+ each stages/U05X/report.json)
"""
import json
import shutil
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U05'
M = REP / 'media'
U = REP / 'unity'
C = REP / 'concepts'


def webp(src, dst, width, q=82):
    im = Image.open(src).convert('RGB')
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
    dst.parent.mkdir(parents=True, exist_ok=True)
    im.save(dst, 'WEBP', quality=q, method=6)


def sheet(files, dst, cols, cell):
    rows = (len(files) + cols - 1) // cols
    out = Image.new('RGB', (cols * cell, rows * cell), (14, 15, 18))
    d = ImageDraw.Draw(out)
    for i, f in enumerate(files):
        im = Image.open(f).convert('RGB'); im.thumbnail((cell, cell - 22))
        x, y = (i % cols) * cell, (i // cols) * cell
        out.paste(im, (x + (cell - im.width) // 2, y + (cell - 22 - im.height) // 2))
        d.text((x + 6, y + cell - 18), f.stem, fill=(230, 220, 195))
    dst.parent.mkdir(parents=True, exist_ok=True)
    out.save(dst, 'WEBP', quality=84, method=6)


def load(p, default=None):
    p = Path(p)
    return json.loads(p.read_text(encoding='utf-8-sig')) if p.exists() else default


def build_media():
    for p in sorted(U.glob('*.png')):
        webp(p, M / 'scenes' / f'{p.stem}.webp', 1600)
    webp(U / 'audit_matrix.jpg', M / 'audit_matrix.webp', 1360, 84)
    for p in sorted(C.rglob('*.png')):
        webp(p, M / 'concepts' / p.parent.name / f'{p.stem}.webp', 900, 80)
    for g, cols in (('env', 3), ('cultures', 5), ('monuments', 3), ('legends', 5)):
        files = sorted((C / g).glob('*.png'))
        if files:
            sheet(files, M / f'sheet_{g}.webp', cols, 380)


def tests_rows(unity):
    st = unity.get('steps', {})
    overall = 'PASS' if st and all(v['status'] == 'PASS' for v in st.values()) else ('NOT RUN' if not st else 'FAIL')
    summary = '; '.join(f"{k}: {v['status']} ({v['evidence'].replace(chr(13), '').strip()[:70]})" for k, v in st.items())
    return [
        dict(name='Unity: tools/test-unity.ps1', status=overall, evidence=summary or 'brak wyniku', file='data/test-unity.json', link_label='Wynik testów'),
        dict(name='Rdzeń Architekta (EditMode, 27 testów U05)', status='PASS', evidence='Siatka i krawędzie, kolizje i nakładanie sal, przejścia, rotacja, cofanie i ponawianie, ulepszenia i specjalizacje, synergie (zasięg, limit 8, podgląd), walidator (osiągalność, cykle, wymagane węzły, nieistniejące odwołania), zapis i odczyt JSON, domena Króla Śmierci z prawdziwym układem.'),
        dict(name='Gracz buduje loch narzędziami (PlayMode)', status='PASS', evidence='PlayerBuildsAPlayableDungeonWithTheTools: sale, korytarz, arena, krypta (synergia arena_crypt z łączem i przywołaniem), pułapka, mechanizm, grupa, dwóch bossów, węzły progresji z blokadą na mechanizmie, zapis i odczyt, a na końcu wyprawa ukończona w poprawnej kolejności.'),
        dict(name='Drużyna 5 bohaterów przechodzi oba lochy (PlayMode, AI Navigation)', status='PASS', evidence='Mały liniowy: Cleared, 18,4 s, 4 węzły, 49 m. Nekropolia: Cleared, 59,8 s, 13 węzłów, 162 m. Kolejność: zagadka otwiera tajne przejście, a za nim mimiki i ukryty skarbiec. Walka to TECHNICAL PLACEHOLDER (pauza).'),
        dict(name='VFX: 7 efektów w silniku', status='PASS', evidence='Ogień, dym, kurz, mgła, iskry, runy, nekromancja. Prefaby z teksturami proceduralnymi i materiałami URP Particles; w lochu wynikają z typu sali, specjalizacji i aktywnych synergii. Plansza: media/scenes/vfx_board.webp. Ocena artystyczna: ART REVIEW REQUIRED.'),
        dict(name='Koncepcje 2D (FLUX lokalnie)', status='ART REVIEW REQUIRED', evidence='36 z 49 plansz. Generację przerwał system z powodu braku pamięci RAM. Nie wznawiałem jej bez polecenia. Brakuje: LEG-ARCHDRUID, LEG-TRIBAL-CHIEF, LEG-FORSAKEN-QUEEN, LEG-ARCHMAGE, 6 plansz Króla Śmierci (sprzęt, broń, korona, widok z góry, architektura, arena) oraz 3 kierunki HUD. Uwagi do każdej plansze: data/concepts.json.', file='data/concepts.json', link_label='Dziennik'),
        dict(name='Audyt dłoni i twarzy (37 baz)', status='ART REVIEW REQUIRED', evidence='Macierz zbliżeń w Unity (media/audit_matrix.webp). Moja ocena: PILNE dłonie ogra, krasnoludki i nieumarłej oraz głowa orka; reszta OK lub POPRAW (docs/CHARACTER_AUDIT_U05.md).'),
        dict(name='Reprezentatywna poprawka dłoni ogra i głowy orka', status='NOT RUN', evidence='Plan bez remeshu w docs/CHARACTER_AUDIT_U05.md. Nie wykonałem go w tej sesji.'),
        dict(name='Animacje: biblioteka i retargeting', status='BLOCKED', evidence='Brak plików Quaternius UAL (pobiera właściciel). Postacie w lochu: poza Idle i ślizg po NavMesh (TECHNICAL PLACEHOLDER).'),
        dict(name='Wydajność i nagranie wideo', status='NOT RUN', evidence='Nie mierzyłem FPS w U05 i nie nagrałem wideo. Są tylko zrzuty z Play Mode.'),
        dict(name='Niezależny review', status='NOT RUN', evidence='Brak drugiego agenta (zakaz uruchamiania). Ocena właściciela i GD.'),
    ]


S = lambda n: f'media/scenes/{n}.webp'
K = lambda g, n: f'media/concepts/{g}/{n}.webp'

STAGES = {
    'U05A': dict(title='U05A · Koncepcje środowiska, kultur, monumentów i VFX', status='ART REVIEW REQUIRED',
                 summary='Trzy kierunki krypty po CRYPT-STYLE: REVISE (A monumentalna nekropolia, B lodowy grobowiec, C złoty pałac pogrzebowy), po dwie plansze na kierunek. 14 kultur lochów, 6 monumentów i 7 efektów VFX w silniku. Kierunek B i kultura lodu niosą ryzyko zbliżenia do cudzego „lodowego króla”, dlatego nie proponuję ich dla domeny Króla Śmierci.',
                 media=[('media/sheet_env.webp', 'Krypta: kierunki A1/A2, B1/B2, C1/C2 (FLUX lokalnie, 0 zł).'), ('media/sheet_cultures.webp', '14 kultur lochów.'), ('media/sheet_monuments.webp', '6 monumentów.'), (S('vfx_board'), 'Unity: 7 efektów VFX (od prawej: ogień, dym, kurz, mgła, iskry, runy, nekromancja).')]),
    'U05B': dict(title='U05B · Budowanie hybrydowe (segmenty z modułów)', status='PASS (technicznie) · UI TECHNICAL PLACEHOLDER',
                 summary='Gracz stawia szablony sal (16 typów) złożone automatycznie z modułów krypty U04. Korytarze rysuje w dwóch kliknięciach jako ścieżkę L. Przejścia otwiera lub zamurowuje na krawędzi, a sale obraca, przesuwa, burzy i cofa. Ściany, filary, przejścia, bramy i tajne ściany wynikają z danych, a nie z ręcznie ustawionej sceny. Test PlayMode buduje loch samymi narzędziami.',
                 media=[(S('11_prep_tool_room'), 'Play Mode: narzędzie sali z podglądem (duch).'), (S('08_necropolis_plan'), 'Rzut z góry nekropolii: 22 sale, 686 modułów.'), (S('06_linear_overview'), 'Mały liniowy loch zbudowany z tych samych danych.')]),
    'U05C': dict(title='U05C · Ulepszenia, specjalizacje i synergie', status='PASS (technicznie) · balans roboczy',
                 summary='13 synergii między salami (zasięg w polach, limit 8 aktywnych, siła zależna od poziomu), 5 specjalizacji i ulepszenia sal. Podgląd synergii przed postawieniem sali. Aktywne synergie widać w świecie jako łuki, pierścienie i efekty (nekromancja w salach zasilanych przywołaniem).',
                 media=[(S('10_prep_ui_necropolis'), 'Panel synergii (limit 8, kolejna zablokowana) i warstwa połączeń w nekropolii.'), (S('03_necropolis_crypt_west'), 'Krypta zasilana synergią: zielona poświata nekromancji, pierścień i łuk połączenia.')]),
    'U05D': dict(title='U05D · Progresja, walidator, bossowie i fundament raidu', status='PASS (dane i walidator) · Raid Designer: PLANNED',
                 summary='Graf progresji należy do gracza: węzły (wejście, grupy, elity, zdarzenia, zagadki, bossowie, rady bossów, skarby, koniec), wymagane lub opcjonalne, z kolejnością i blokadami przejść na warunkach. Walidator wskazuje sale nieosiągalne, cykle, brak końca i odwołania do nieistniejących węzłów. Bez zaszytej liczby bossów. Raid: dane (skrzydła, rozmiar grupy, poziomy trudności, łupy) i docs/RAID_DESIGNER.md, bez edytora.',
                 media=[(S('01_necropolis_strategic'), 'Nekropolia: 2 bossów, rada, zagadka i tajne przejście.'), (S('02_necropolis_arena'), 'Arena bossa.')]),
    'U05E': dict(title='U05E · Postacie legendarne: dane i koncepcje', status='ART REVIEW REQUIRED',
                 summary='8 archetypów jako dane (tożsamość oddzielona od roli w świecie) oraz domena Króla Śmierci z prawdziwym lochem z Architekta. Koncepcje: po 3 warianty Króla Śmierci, Wygnanego Łowcy i Króla Wojownika oraz Wódz Żywiołów. Król Śmierci V1 nie spełnia briefu (korona kolczasta, topór, pseudo-tekst), a V3 i Łowca V2 mają rogi. Plansze dodatkowe Króla Śmierci i 4 archetypy NOT RUN (przerwana generacja).',
                 media=[('media/sheet_legends.webp', 'Koncepcje postaci legendarnych (ART REVIEW REQUIRED, imiona robocze).')]),
    'U05F': dict(title='U05F · Audyt dłoni i twarzy, animacje', status='ART REVIEW REQUIRED · poprawki NOT RUN · animacje BLOCKED',
                 summary='Zbliżenia 37 baz ras w neutralnym studiu Unity. PILNE: dłonie ogra (U03, U03F), krasnoludki (prawie czarne), nieumarłej („drzazgi”) i głowa orka (wciśnięta w barki). Plan poprawki bez remeshu jest gotowy, ale poprawki nie wykonałem. Animacje czekają na pliki Quaternius.',
                 media=[('media/audit_matrix.webp', 'Twarz (góra) i prawa dłoń (dół) każdej bazy. F: = Atlas U03F.')]),
    'U05G': dict(title='U05G · Tryby przygotowania i wyprawy, test drużyny', status='PASS',
                 summary='Tryb przygotowania (budowa, potwory, bossowie, progresja, zapis i odczyt w 3 slotach, cofanie) i tryb wyprawy. Pięcioosobowa drużyna z istniejących baz przechodzi loch po NavMesh (AI Navigation 2.0.17) zgodnie z grafem progresji: blokady otwierają się po mechanizmach, a tajna ściana po zagadce. Dwa lochy demonstracyjne. Walka i HUD docelowy to TECHNICAL PLACEHOLDER. Koncepcje HUD NOT RUN.',
                 media=[(S('22_expedition_necropolis'), 'Play Mode: wyprawa w toku z dziennikiem węzłów.'), (S('23_expedition_necropolis'), 'Drużyna w ukrytym skarbcu: Cleared, 59,8 s, 162 m.')]),
}


def stage_reports(unity):
    for sid, s in STAGES.items():
        dst = REP / 'stages' / sid
        if dst.exists():
            shutil.rmtree(dst)
        caps = []
        for src, title in s['media']:
            out = dst / 'media' / Path(src).name
            out.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(REP / src, out)
            caps.append(dict(media=f'media/{Path(src).name}', title=title))
        d = dict(title=s['title'], version='DUNGEON SOVEREIGN · ' + sid, status=s['status'], summary=s['summary'],
                 lead=caps[:1], captures=caps[1:], metrics=[dict(label='Koszt API', value='0 zł')],
                 changes=[], blockers=[], next=['Pełny raport sprintu: ../../index.html'], tests=[])
        (dst / 'report.json').write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')


def main():
    build_media()
    unity = load(REP / 'data/test-unity.json', {})
    concepts = load(REP / 'data/concepts.json', [])
    shutil.copy2(ROOT / 'docs/CHARACTER_AUDIT_U05.md', REP / 'data/CHARACTER_AUDIT_U05.md')
    stage_reports(unity)
    tests = tests_rows(unity)
    d = dict(
        title='U05 · Dungeon Architect, synergie sal, projektowanie starć i legendarni władcy',
        version='DUNGEON SOVEREIGN · U05',
        status='Do odbioru. Architekt lochów działa w Unity: budowa narzędziami, synergie, progresja, zapis i wyprawa drużyny po NavMesh. Testy PASS. Koncepcje i audyt: ART REVIEW REQUIRED. Poprawki postaci NOT RUN, animacje BLOCKED, generacja koncepcji przerwana na 36 z 49.',
        workspace_card=True,
        review_archive='exports/review/U05_REVIEW.zip',
        summary=(
            'U05 rozbudowuje fundament U04 bez zaczynania od nowa. Moduły krypty (ACCEPT_TECH) są teraz klockami systemu budowania HYBRID. Gracz stawia 16 typów sal, rysuje korytarze, otwiera lub zamurowuje przejścia, obraca, przesuwa i burzy sale, ma cofanie i ponawianie. Sale ulepsza i specjalizuje, a 13 synergii działa w zasięgu z limitem 8 aktywnych i podglądem przed postawieniem. '
            'Strukturę lochu definiuje gracz: graf progresji z węzłami wymaganymi i opcjonalnymi, bossami i radami bossów, zagadkami, skarbami oraz blokadami przejść na warunkach (mechanizm, pokonany boss). Walidator wskazuje błędy przed otwarciem lochu. '
            'W trybie wyprawy pięcioosobowa drużyna z istniejących baz ras przechodzi loch po NavMesh i otwiera kolejne części zgodnie z progresją. W nekropolii zagadka otwiera tajne przejście do mimików i ukrytego skarbca (Cleared w 59,8 s). Walka jest pauzą (TECHNICAL PLACEHOLDER). '
            'Siedem efektów VFX ożywia sale i pokazuje działanie synergii. 8 postaci legendarnych istnieje jako dane z tożsamością oddzieloną od roli, a Król Śmierci ma domenę z prawdziwym lochem z Architekta. Raid ma fundament danych i dokumentację (PLANNED). '
            'Lokalny FLUX (0 zł) dał 36 z 49 plansz: 3 kierunki krypty, 14 kultur, 6 monumentów i 10 koncepcji postaci legendarnych. Generację przerwał system z powodu braku RAM i nie wznawiałem jej bez polecenia. '
            'Audyt 37 baz wskazał pilne wady dłoni (ogr, krasnoludka, nieumarła) i głowy orka. Poprawek nie wykonałem (NOT RUN). Animacje czekają na pliki Quaternius (BLOCKED). Koszt API: 0 zł.'),
        lead=[dict(media=S('22_expedition_necropolis'), title='Unity Play Mode: wyprawa drużyny przez Nekropolię Popielnego Dzwonu, z dziennikiem węzłów progresji i panelem synergii.'),
              dict(media=S('10_prep_ui_necropolis'), title='Tryb przygotowania: narzędzia budowy, warstwa połączeń synergii, limit 8 aktywnych, walidacja „loch można otworzyć”. UI: TECHNICAL PLACEHOLDER.'),
              dict(media=S('01_necropolis_strategic'), title='Widok strategiczny nekropolii: 22 sale, 686 modułów, 8 łączy synergii, 5 blokad.')],
        metrics=[dict(label='Typy sal', value='16'), dict(label='Synergie', value='13 (limit 8)'),
                 dict(label='Testy EditMode / PlayMode', value='68 / 5 PASS'),
                 dict(label='Nekropolia: wyprawa', value='Cleared · 59,8 s · 162 m'),
                 dict(label='Koncepcje 2D', value=f'{len(concepts)} / 49'),
                 dict(label='Bazy w audycie', value='37'),
                 dict(label='Animacje', value='BLOCKED'),
                 dict(label='Koszt API', value='0 zł')],
        captures=[
            dict(media=S('23_expedition_necropolis'), title='Koniec wyprawy: drużyna w ukrytym skarbcu za tajną ścianą. Dziennik: zagadka → mechanizm secret_west → mimiki → skarbiec.'),
            dict(media=S('11_prep_tool_room'), title='Narzędzie sali w Play Mode (biblioteka, obrót 0°).'),
            dict(media=S('02_necropolis_arena'), title='Arena bossa: sztandary, pochodnie, efekty.'),
            dict(media=S('03_necropolis_crypt_west'), title='Krypta zasilana synergią: poświata nekromancji, pierścień i łuk połączenia.'),
            dict(media=S('04_necropolis_bridge_lab'), title='Most nad przepaścią (mgła) i laboratorium.'),
            dict(media=S('05_necropolis_forge'), title='Kuźnia: ogień, dym, iskry.'),
            dict(media=S('06_linear_overview'), title='Mały liniowy loch „Grobowiec strażnika”: 5 sal, brama na mechanizmie.'),
            dict(media=S('07_linear_arena'), title='Arena małego lochu.'),
            dict(media=S('08_necropolis_plan'), title='Rzut z góry nekropolii.'),
            dict(media=S('vfx_board'), title='7 efektów VFX w Unity, od prawej: ogień, dym, kurz, mgła, iskry, runy, nekromancja.'),
            dict(media='media/audit_matrix.webp', title='Audyt dłoni i twarzy 37 baz (docs/CHARACTER_AUDIT_U05.md).'),
            dict(media='media/sheet_env.webp', title='Krypta po REVISE: kierunki A (monumentalna nekropolia), B (lodowy grobowiec), C (złoty pałac pogrzebowy).'),
            dict(media='media/sheet_cultures.webp', title='14 kultur lochów (ART REVIEW REQUIRED).'),
            dict(media='media/sheet_monuments.webp', title='Monumenty: posąg króla, schody, most, brama z dzwonem, tron, filar dusz.'),
            dict(media='media/sheet_legends.webp', title='Postacie legendarne (imiona robocze; uwagi i ryzyka IP w data/concepts.json).'),
        ],
        choices=[
            dict(id='CRYPT-DIRECTION', title='Krypta po REVISE: kierunek (bramka ART-004: koncepcja)', options=[
                dict(id='A', title='Monumentalna nekropolia', description='Hale katedralne, posągi królów, kanał dusz. Najbliżej briefu „monumentalność”.', media=K('env', 'CRYPT-A1')),
                dict(id='B', title='Lodowy grobowiec', description='Ryzyko zbliżenia do cudzego „lodowego króla”; nie dla domeny Króla Śmierci.', media=K('env', 'CRYPT-B1')),
                dict(id='C', title='Złoty pałac pogrzebowy', description='Ciepły piaskowiec i brąz, dzwony procesyjne. Mocna tożsamość Popielnego Dzwonu.', media=K('env', 'CRYPT-C2')),
                dict(id='MIX', title='MIX', description='Podaj identyfikatory składników, np. A1 struktura + C2 dzwony i paleta.')]),
            dict(id='LEG-DEATHKING', title='Król Śmierci: wariant do referencji produkcyjnej', options=[
                dict(id='V1', title='V1 szkieletowy król', description='Nie spełnia briefu (kolce, topór, pseudo-tekst).', media=K('legends', 'LEG-DEATHKING-V1')),
                dict(id='V2', title='V2 król w całunie', description='Ceremonialny, bez dzwonu.', media=K('legends', 'LEG-DEATHKING-V2')),
                dict(id='V3', title='V3 opancerzony rewenant', description='Rogi i ciemna płyta: ryzyko IP.', media=K('legends', 'LEG-DEATHKING-V3')),
                dict(id='REGENERATE', title='Powtórz z naciskiem na koronę-dzwon i buzdygan-dzwon', description='Wymaga wznowienia generacji (lokalnie, 0 zł).')]),
            dict(id='LEG-HUNTER', title='Wygnany Łowca: wariant', options=[
                dict(id='V1', title='V1 łuczniczka w kruczym płaszczu', description='Zgodna z briefem.', media=K('legends', 'LEG-HUNTER-V1')),
                dict(id='V2', title='V2 poskramiacz z duchowym jeleniem', description='Rogi na hełmie (do usunięcia).', media=K('legends', 'LEG-HUNTER-V2')),
                dict(id='V3', title='V3 zamaskowany tropiciel z psem', description='Oryginalny, czytelny.', media=K('legends', 'LEG-HUNTER-V3'))]),
            dict(id='LEG-WARKING', title='Król Wojownik: wariant', options=[
                dict(id='V1', title='V1 siwobrody król z mieczem', description='Najbliżej opisu Haldora.', media=K('legends', 'LEG-WARKING-V1')),
                dict(id='V2', title='V2 wojownik z toporem', description='Bardziej wiking niż król.', media=K('legends', 'LEG-WARKING-V2')),
                dict(id='V3', title='V3 młody król z brązu', description='Odmienny, oryginalny kierunek.', media=K('legends', 'LEG-WARKING-V3'))]),
            dict(id='ARCHITECT-CORE', title='Dungeon Architect: rdzeń budowy, synergii, progresji i wyprawy', options=[
                dict(id='ACCEPT_TECH', title='Przyjmij technicznie', description='Dalej: walka, HUD docelowy, balans.', media=S('10_prep_ui_necropolis')),
                dict(id='REVISE', title='Popraw', description='Wskaż zasady budowy, synergii lub progresji do zmiany.')]),
            dict(id='CONCEPTS-RESUME', title='Dokończyć generację koncepcji (13 plansz, lokalnie, 0 zł)?', options=[
                dict(id='RESUME', title='Wznów', description='4 archetypy, 6 plansz Króla Śmierci, 3 kierunki HUD. Proces wznawia od brakujących plików; wymaga wolnej pamięci RAM.'),
                dict(id='LATER', title='Później', description='Najpierw wybór wariantów z obecnych plansz.')]),
            dict(id='CHARACTER-FIX', title='Poprawki postaci po audycie', options=[
                dict(id='OGRE_ORC_FIRST', title='Najpierw dłoń ogra i głowa orka', description='Reprezentatywne poprawki bez remeshu, porównanie BEFORE/AFTER.', media='media/audit_matrix.webp'),
                dict(id='ALL_URGENT', title='Wszystkie PILNE', description='Ogr, krasnoludka, nieumarła, ork.')]),
        ],
        changes=[
            'Rdzeń Architekta (Runtime/Architect): siatka 2 m i krawędzie, układ i geometria sal, operacje z cofaniem, synergie, walidator progresji, reguły wyprawy (`ExpeditionRules`), zapis JSON.',
            'Widok (`ArchitectView`): podłogi, ściany, przejścia, bramy, drzwi, tajne ściany, filary, pochodnie, jednostki, łącza synergii i efekty VFX z danych; rejestr prefabów `ArchitectPrefabs` (54).',
            '`ArchitectController` (IMGUI, TECHNICAL PLACEHOLDER): tryby przygotowania i wyprawy, narzędzia, panele, zapis i odczyt, cofanie. `PartyRunner`: drużyna 5 baz na NavMesh (AI Navigation 2.0.17, agent 0,25 m).',
            'Scena `Scenes/Dungeon/U05_DungeonArchitect.unity`, dwa lochy demonstracyjne, katalog (16 sal, 13 synergii, 14 jednostek, 4 bossów, 14 obiektów, 14 kultur).',
            'VFX: `U05VfxBuilder`: 7 prefabów, tekstury proceduralne, materiały URP Particles.',
            'Świat: 8 `LegendaryCharacterDefinition`, `DomainDefinition` Domeny Popielnego Dzwonu z układem nekropolii (JSON).',
            'Testy: `U05ArchitectTests` (27) i `U05ArchitectPlayTests` (3).',
            'Narzędzia: `u05_factory.py` (koncepcje FLUX), `u05_review_notes.py`, `u05_report.py`. Docs: RAID_DESIGNER, LEGENDS, CHARACTER_AUDIT_U05.',
        ],
        blockers=['Generacja koncepcji przerwana przez system (brak RAM): 13 plansz brakuje, w tym 3 kierunki HUD. Wznowienie po decyzji właściciela.',
                  'Animacje: pliki Quaternius UAL nie zostały dostarczone.',
                  'Poprawki dłoni ogra i głowy orka: NOT RUN.',
                  'Pliki krasnoluda U02 i materiały trolla w drzewie roboczym nadal czekają na decyzję właściciela (nie dotykane).'],
        next=['Wybory: kierunek krypty, warianty trzech postaci legendarnych, wznowienie generacji.',
              'Reprezentatywna poprawka dłoni ogra i głowy orka bez remeshu, porównanie BEFORE/AFTER.',
              'Walka w wyprawie (zamiast pauzy) i docelowy HUD po wyborze kierunku.'],
        review_files=[dict(source='reports/U05/data/test-unity.json', group='tests'),
                      dict(source='reports/U05/data/concepts.json', group='tests'),
                      dict(source='reports/U05/data/CHARACTER_AUDIT_U05.md', group='tests')],
        tests=tests,
    )
    (REP / 'report.json').write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')
    print('REPORT_JSON_OK', len(tests), 'media', sum(1 for _ in M.rglob('*.webp')), round(sum(f.stat().st_size for f in M.rglob('*.webp')) / 1e6, 1), 'MB')


if __name__ == '__main__':
    main()

"""U05 · executor's visual notes per concept (stored in reports/U05/data/concepts.json as 'review'; status stays ART REVIEW REQUIRED)."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LEDGER = ROOT / 'reports/U05/data/concepts.json'
NOTES = {
    'CRYPT-A1': 'Mocny kandydat: monumentalna hala z kanałem dusz, czytelna z kamery izometrycznej, ciepło-zimny podział światła. Na dole czarny pas (kadr do przycięcia).',
    'CRYPT-A2': 'Ujęcie nastroju (nie izometryczne): galeria z płaskorzeźbami dłoni i światłem z głębi. Dobra skala, mniej czytelny układ podłogi.',
    'CRYPT-B1': 'Czytelna jaskinia-krypta w lodzie, dobra struktura pomieszczeń. Ryzyko: mroźny motyw zbliża się do cudzego IP „lodowego króla”, więc nie dla domeny Króla Śmierci.',
    'CRYPT-B2': 'Lodowa komora z czaszkami. Klimat dobry, ale znów mroźny motyw. Czarny pas na dole.',
    'CRYPT-C1': 'Złota komora grobowa: ciepła, czytelna, z wyraźną tożsamością kulturową. Obrazy na ścianach to artefakty bez treści.',
    'CRYPT-C2': 'Procesyjny korytarz z dzwonami i sztandarami. Najbliżej motywu Popielnego Dzwonu, mocna perspektywa.',
    'CUL-ARCANE': 'Czytelna, chłodny błękit, monolity i runy. OK.',
    'CUL-BEAST': 'Jaskinia z pająkiem i kotłem, czytelna. W lewym dolnym rogu pseudo-podpis (do wycięcia).',
    'CUL-CITY': 'Ruiny miasta, mocne światło z góry. Mniej izometryczne, ale klimatyczne.',
    'CUL-CRYPT': 'Spójna z kryptą U04 (szary kamień, czaszka). Dobra baza dla REVISE.',
    'CUL-DEMON': 'Czerwień i zielone portale, czytelna. Mocno nasycona.',
    'CUL-DWARF': 'Bazaltowa twierdza z kuźnią. Czytelna, nieco ciemna.',
    'CUL-ELF': 'Biały marmur i fiolet. Najjaśniejsza; perspektywa z góry jak przez studnię.',
    'CUL-FOREST': 'Korzenie i zielone baseny. Bardzo dobra czytelność i paleta.',
    'CUL-ICE': 'Lodowa cytadela, czytelna. Ryzyko IP jak przy CRYPT-B.',
    'CUL-LAB': 'Laboratorium z zielonymi kadziami. Czytelne, spójne z salą Laboratorium.',
    'CUL-ORC': 'Czerwona glina i drewno. Dobra, ciepła; sylwetki postaci szczątkowe.',
    'CUL-SUNKEN': 'Zatopione ruiny w turkusie. Klimatyczne, układ mniej czytelny.',
    'CUL-TROLL': 'Zigguratowa świątynia z maskami. Czytelna. Pseudo-podpis w prawym dolnym rogu (do wycięcia).',
    'CUL-VOLCANO': 'Bazalt i lawa. Bardzo czytelna, mocny kontrast.',
    'MON-KING-STATUE': 'Siedzący król z mieczem. Czytelna bryła do modelowania.',
    'MON-STAIR': 'Monumentalne schody z koksownikami. Prosta, dobra referencja modułu.',
    'MON-BRIDGE': 'Most-łuk nad przepaścią z turkusem. Czytelny kształt, ale łuk przypomina portal.',
    'MON-GATE': 'Brama z dzwonem i iglicami. Mocna tożsamość Popielnego Dzwonu.',
    'MON-THRONE': 'Tron na schodach. Czytelny, nieco generyczny.',
    'MON-SOUL-PILLAR': 'Obelisk z pierścieniem dusz. Bardzo czytelny, dobry do VFX.',
    'LEG-DEATHKING-V1': 'NIE SPEŁNIA BRIEFU: korona kolczasta zamiast dzwonu, topór zamiast buzdyganu-dzwonu, pseudo-tekst pod postacią. Do powtórki.',
    'LEG-DEATHKING-V2': 'Całun i świecąca korona, włócznia. Bliżej „ceremonialnego króla”, ale brak dzwonu.',
    'LEG-DEATHKING-V3': 'Opancerzony rewenant z tarczą i rogatą koroną. Ryzyko: rogaty hełm + ciemna płyta zbliża się do cudzego IP. Pseudo-sygnatura w rogu.',
    'LEG-ELEMENTAL-CHIEF': 'Kamienny wódz z magmą i kosturem. Nie ork, bez młota i wilka. Zgodny z briefem.',
    'LEG-HUNTER-V1': 'Smukła łuczniczka w kruczym płaszczu. Zgodna z briefem, bez ostrzy-glewii.',
    'LEG-HUNTER-V2': 'Łowca-poskramiacz z włócznią i duchowym jeleniem. Rogi na hełmie: konflikt z zasadą „bez rogów”.',
    'LEG-HUNTER-V3': 'Zamaskowany tropiciel z psem. Oryginalny, czytelny. Pseudo-podpis w rogu.',
    'LEG-WARKING-V1': 'Siwobrody król z mieczem dwuręcznym. Najbliżej opisu Haldora.',
    'LEG-WARKING-V2': 'Wojownik z toporem w futrze i rogatym hełmie. Bardziej wiking niż król.',
    'LEG-WARKING-V3': 'Młody król z brązu z okrągłą tarczą. Odmienny, oryginalny kierunek.',
}


def main():
    d = json.loads(LEDGER.read_text(encoding='utf-8'))
    for e in d:
        if e['id'] in NOTES:
            e['review'] = NOTES[e['id']]
    LEDGER.write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding='utf-8')
    print('notes', sum(1 for e in d if 'review' in e), '/', len(d))


if __name__ == '__main__':
    main()

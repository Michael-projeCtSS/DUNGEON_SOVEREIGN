# U05 · wewnętrzny plan produkcyjny (Dungeon Architect)

Zlecenie: docs/DECISIONS.md, sekcja „U05”. Plan prowadzi sprint przez wiele sesji. Każdy etap kończy się checkpointem: commitem, wpisem w HANDOFF i raportem cząstkowym `reports/U05x/`. Etapu nie zamykam tylko dlatego, że kod się uruchamia: liczy się dowód działania w Play Mode i ocena jakości.

## Zależności

```
U05B  rdzeń danych: szablon → instancja → architektura → zawartość → starcie → stan wyprawy
  ├─► U05C  rozbudowa, specjalizacje, synergie (ewaluator danych)
  ├─► U05D  graf progresji + walidator, grupy mobów, BossDefinition, fundament raidów
  │     └─► nawigacja (AI Navigation) + testowa drużyna 5 osób
  ├─► budowniczy widoku: layout → moduły U04 (+ nowe moduły U05A)
  │     └─► U05G  tryb przygotowania w Play Mode: budowa/obrót/łączenie/rozbudowa/undo/redo, podgląd synergii, zapis/odczyt
  U05A  koncepcje (krypta REVISE, kultury/biomy, HUD) → wybór właściciela → produkcja modułów monumentalnych; VFX
  U05E  legendarne postacie: dane (tożsamość ≠ rola, domeny, relacje, eskalacja interwencji) + koncepcje 2D → wybór → Król Śmierci 3D
  U05F  audyt dłoni i twarzy ras → reprezentatywna poprawka (dłoń ogra, głowa orka) → animacje (czeka na pliki Quaternius)
```

Najpierw rdzeń systemu (priorytety 1–4 zlecenia). Sztuka wymaga bramek ART-004, więc koncepcje powstają równolegle z kodem, a produkcję 3D uruchamiam dopiero po wyborze właściciela. Dla VFX i UI technicznego wybór właściciela nie jest potrzebny: te elementy są oznaczone jako TECHNICAL PLACEHOLDER do czasu oceny.

## Etapy i kryteria

| Etap | Zakres w U05 | Dowód |
|---|---|---|
| U05B | `Architect` (Runtime): definicje (ScriptableObject) i stan (serializowalny). Nieregularne obrysy, poziomy wysokości, punkty połączeń, korytarze, dodatkowe wejścia, zmiana dozwolonych ścian. Kolizje i nakładanie, obrót, wykrywanie połączeń. Budowniczy widoku z modułów U04. | EditMode: umieszczanie, nakładanie, obrót, połączenia. PlayMode: zbudowanie, obrót i rozbudowa w scenie. |
| U05C | Poziomy z architekturą i odblokowaniami, specjalizacje (Nekromancja, Zaraza, Gwardia śmierci, Magia dusz, Forteca). Synergie z warunkami (sąsiedztwo, przejście, kanał, dystans, biom, poziom, specjalizacja, władca, technologia, zasób), kompleksy, malejące korzyści, limity, konflikty, utrzymanie, kontrmechaniki. Podgląd aktywnych i potencjalnych synergii, warstwa graficzna połączeń. | EditMode: aktywacja, dezaktywacja, limity. PlayMode: widoczny efekt (odblokowana jednostka, zdolność bossa, krąg przywołań, linie energii). |
| U05D | Graf progresji (węzły starć, zagadki, mechanizmy, wydarzenia, fale, obrona, rytuały) z warunkami logicznymi oddzielonymi od połączeń fizycznych. Walidator: nieosiągalne obowiązkowe, cykle, brak drogi ukończenia, złe zależności, niedostępne cele, zablokowane przejścia. Grupy mobów, patrole, BossDefinition z fazami i budżetem mechanik, loot i trudność (model danych), raid (fundament). | EditMode: dowolna liczba bossów, odnogi, blokady, cykle. Raport walidacji przed otwarciem. |
| Nawigacja | Pakiet Unity AI Navigation (oficjalny). NavMesh z dowolnego layoutu, drużyna (tank, healer, melee, ranged, caster) idzie według walidatora i zatrzymuje się przy starciach (rozstrzygnięcie testowe). | PlayMode: przejście dwóch różnych layoutów, nagranie. |
| U05G | Tryb przygotowania i tryb wyprawy, panel pomieszczenia, graf progresji w UI, zapis i odczyt po restarcie. Koncepcje HUD dark heroic fantasy. | PlayMode i nagrania budowy, rozbudowy, synergii, konfiguracji bossa i przejścia. |
| U05A | Koncepcje: krypta REVISE (3 warianty), kierunki 14 kultur i biomów, monumentalne elementy. Po wyborze: moduły monumentalne. VFX: ogień, dym, pył, mgła, iskry, runy, nekromancja. | Plansze koncepcji, porównania BEFORE/AFTER w silniku. |
| U05E | Dane legendarnych postaci i domen, relacje, eskalacja interwencji. Koncepcje 8 archetypów, po 3 warianty dla Króla Śmierci, Wygnanego Łowcy i Króla Wojownika; dla Króla Śmierci dodatkowo wyposażenie, broń, hełm, sylwetka top-down, architektura i arena. | Plansze; model 3D dopiero po wyborze referencji. |
| U05F | Audyt dłoni i twarzy 23 baz. Reprezentatywna poprawka dłoni ogra i głowy orka bez remeshu ciała. Animacje z biblioteki, gdy będą pliki. | BEFORE/AFTER w Unity, macierz audytu. |

## Zasady stanu i danych

- Definicje (`*Definition`, ScriptableObject) opisują treść gry. Stan (`DungeonLayout`, `RoomInstance`…, klasy `[Serializable]`) zawiera wyłącznie identyfikatory definicji.
- Zapis: JSON z `formatVersion` i migracją krok po kroku. Scena Unity jest tylko widokiem layoutu.
- Logika (umieszczanie, synergie, walidacja) nie zależy od sceny, więc da się ją testować w EditMode i jest deterministyczna.
- Liczby (koszty, siła synergii, budżety) to wartości robocze do balansu, a nie ustalenia projektowe.

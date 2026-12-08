# U08F/K · Nekropolia Wiecznej Śmierci — plan Vertical Slice (wersja robocza 1, 09.12.2026)

Siatka 2 m pozostaje jednostką konstrukcyjną (`DungeonGrid`), poziomy co 1,2 m. Wymiary to punkt wyjścia do prób w Unity z rzeczywistymi postaciami (człowiek 1,8 m, Death Sovereign 3,0 m), kamerą strategiczną (dystans do 180 m) i NavMesh. Każda sala ma funkcję, punkt zainteresowania i własny materiał.

| # | Sala | Wymiary (szer. × dł. × wys.) | Funkcja w rozgrywce | Punkt zainteresowania | Materiał wiodący |
|---|---|---|---|---|---|
| 1 | Monumentalne wejście | dziedziniec 40 × 30 m, brama 14 m szer. / 22 m wys. (otwór 8 × 14 m) | wejście drużyny, pierwsza patrol-straż | brama z wieżami i strażnikami na przyporach | ciemny granit, żelazo, srebrne reliefy |
| 2 | Hala pierwszego starcia | 36 × 60 m, sklepienie 24 m, nawy boczne 8 m z kolumnadą, balkony na +7,2 m | walka z falami sług, strzelcy na balkonach | rząd kolosalnych posągów rycerzy (12 m) | granit + czarny marmur, ciepłe kosze ognia przy wejściu |
| 3 | Most nad przepaścią | 10 m szer., 70 m dł., przepaść ok. 60 m | przejście pod ostrzałem, wąskie gardło | filary mostu z posągami żałobników, widok na odległą salę tronową | szary kamień, lód, mgła z dołu |
| 4 | Komnata rytualna | rotunda Ø 32 m, kopuła 28 m, krąg run Ø 14 m, galeria na +4,8 m | mini-boss, mechanika kręgu | krąg run i kryształ dusz nad nim | czarny marmur, lodowe runy, kryształ |
| 5 | Królewska krypta | 24 × 40 m, poziom −4,8 m, sklepienie 12 m | opcjonalne skarby, sarkofagi-pułapki | rzędy sarkofagów królów, relikwiarz | biały marmur z patyną, brąz |
| 6 | Sala tronowa | 50 × 80 m, arena Ø 40 m, sklepienie 36 m, podest tronu +7,2 m | walka z Death Sovereignem w 3 fazach | monumentalny tron, kolosalne posągi władców (16–18 m), Popielny Dzwon | czarny marmur, srebro, lód, zimne światło + ciepłe akcenty |
| 7 | Przestrzenie boczne | galeria kostnicy 8 × 30 m, kordegarda 16 × 16 m | skróty, zasadzki | ossuarium, stojaki broni | kość, drewno, żelazo |

## Zasady
- Duże przestrzenie wypełnia architektura (rytm kolumn, żebra sklepień, balkony, schody, posągi), nie losowe dekoracje.
- Każdy unikalny obiekt (posąg, tron, brama, filar, sarkofag, ołtarz) ma indywidualną referencję i model 3D (image-to-3D + Blender), w kilku zaprojektowanych wariantach, a nie dziesiątki kopii.
- Konstrukcja (ściany, posadzki, sklepienia, schody) z modułów w skali sal (segment ściany 4 m × 6–12 m wysokości, kolumna 18–30 m), z materiałami PBR per kultura (biblioteka materiałów nekropolii).
- Zgodność z Dungeon Architect: sale jako `RoomDefinition` z rozmiarem w komórkach siatki; unikalne segmenty jako prefaby „monumentalne” z punktami połączeń na siatce.
- Kamera: `StrategyCameraController.maxDistance` 180 m, far clip zależny od dystansu; cutaway ścian dla sal o wysokości > 12 m.
- U07 sala tronowa i trasa domeny: tylko punkt odniesienia techniczny (NavMesh, BossArena, testy); warstwa artystyczna U07 odrzucona.

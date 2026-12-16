# U09-CP041 · ISS-006 · Król Śmierci: świat Unity a symulacja

Data: 16.12.2026 · Claude. Dane: `reports/U09/data/parity_cp041.json`. Narzędzia: `tools/unity/u09/U09ParityAudit.cs` (macierz czynników bez grafiki), `U09WorldParity.cs` (sparowane próby w świecie z dokładną powtórką), `U09KingSample.cs`, `U09EcoTune.cs`, `U09MPlusProbe.cs`.

## Wynik
**Przyczyna: błąd implementacji – dwie różne reguły doświadczenia.** Świat (`PartyRunner`, CP026) dawał za zwykłą grupę mobów poziom 1 (120 XP), symulacja (`ExpeditionRunner`, CP028) poziom 2 (240 XP). Drużyna świata przychodziła do Króla poziom niżej (10 zamiast 11: 970 z 1000 XP). Druga różnica – kolejność woli Władcy (świat Wzmocnienie→Pułapka→Wzmocnienie obrońców liczone po skutku, symulacja `(LordAction)(used % 3)`) – nie zmienia wyniku (165 vs 166/200), bo przy Królu wola jest już wydana na Pana Kości.

**Dlaczego „0/3” w świecie:** wszystkie trzy obserwacje (CP034, CP038, CP039) to stały seed sceny `combatSeed = 26` – nie były niezależnymi próbami. Seed 26 przegrywał w świecie 5/5 uruchomień.

## Determinizm (sparowane próby, 40 seedów, świat przy 8×)
Każda walka w świecie zapisana przy `onFightStart` (arena ze sceny, pozycje, kierunki) i powtórzona bez grafiki:
- R1 – dokładna powtórka: **40/40 identycznych wyników i czasów (±0,05 s)**. Update/FixedUpdate, deltaTime, timeScale, kolejność systemów i animacje nie wpływają na walkę.
- R2 – wola Władcy oceniana co krok zamiast co klatkę: 40/40 bez zmian.
- R3 – te same reguły na otwartej arenie symulacji: 20/40 vs świat 25/40 (8 przeciw 4 rozbieżnym parom – w granicach szumu). Uproszczenie areny jest uzasadnione → uzupełnienie PD-009.

## Kluczowe momenty walki z Królem (mediana, 10 seedów, świat | otwarta arena)
Obrażenia tanka w 30 s 2,25 | 2,1 × maks. HP · mana uzdrowiciela w 30 s 43 | 42,5 · droga drużyny 508 | 496 m · pierwsza śmierć 146 | 141 s · szał po 150 s 9/10 | 10/10 · przerwania zgodne · interwencje Władcy 0 | 0 · przyczyny śmierci: ciosy Króla w szale 21 | 26, przed szałem 10 | 8, mechaniki 3 | 1.

## Naprawa (jedna reguła dla obu ścieżek)
`ExpeditionRunner.IsBoss / Tier / AutoLord` używane przez `ExpeditionRunner`, `PartyRunner` i `EncounterView`. Wartość XP: **skalibrowana (poziom 2 dla każdej walki poza bossem)** – na niej oparto zatwierdzony balans CP028–CP033. Boss nie został osłabiony, brak mnożników.

| Pomiar | Przed | Wariant B: poziom 1 wszędzie | **Po (poziom 2 wszędzie)** |
|---|---|---|---|
| Symulacja: Król za 1. razem / cała wyprawa (200) | 166 / 199 | 99 / 179 | **165 / 199** |
| Świat: Król za 1. razem | 25/40 (poziom 10) | – | **18/20 (poziom 11)**, seed 26: zwycięstwo 158 s |
| Ekonomia 8 światów (zrównoważony/pasywny/rzeźnik) | 3287 / 2649 / −977 | 3195 / 2839 / −872 | **3287 / 2649 / −980** |
| Ekonomia 4 światy | 1494 / 1264 / −454 | 1319 / 1377 / −439 (odwrócenie) | **1494 / 1264 / −457** |
| M+4 tyrania, skill 0,6 / 0,8 (szczegółowy, 12 seedów) | 91% / 100% | 66% / 91% | **91% / 100%** |

Wariant B (poziom 1) jest zapisany jako **PD-011** do decyzji GD/właściciela; wymagałby przestrojenia ekonomii i M+.

## Testy
`U09ParityTests.WorldAndRunnerShareExperienceTiersBossFlagAndLordOrder`, `WorldAndSimulatedPartyReachTheDeathKingAtTheSameLevel`; test ekonomii na 8 światach (próba wskazana w dyrektywie; 4 światy były zbyt wrażliwe na szum – zob. pamięć projektu CP032).

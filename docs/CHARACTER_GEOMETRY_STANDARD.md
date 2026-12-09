# Standard niezależnej geometrii postaci (od U09, obowiązkowy)

Źródło: decyzja właściciela i Game Directora z 09.12.2026 (DS-CAPE-V3-B: REJECT_ART, DS-CAPE-V4: REQUIRED).

Standard dotyczy każdej postaci z ruchomym wyposażeniem: Death Sovereigna, Warriora, Maga, legendarnych przywódców, ras, mobów i bohaterów modularnych. Obowiązuje Claude Code i Codexa.

## Zasada
Każdy element, który ma ruszać się inaczej niż ciało, jest osobną siatką z własnymi UV i materiałem:
- peleryny i płaszcze;
- szaty, tabardy i fartuchy;
- broń i tarcze;
- łańcuchy, wstęgi i torby.

Ciało nie może nosić tkaniny, która zwisa poza obrys kończyny. Taka tkanina jest wtedy przewiązana do kości nóg albo rąk i w ruchu wygląda na przyklejoną.

Broń to sztywny rekwizyt w sockecie, nigdy skórowany do ciała. Tkaniny przypina się tylko u nasady (barki, pas). Dolne i boczne krawędzie są swobodne.

## Kontrola obowiązkowa przed importem
1. **Audyt geometrii w Blenderze**:
   - klasy ścian (pancerz, chronione, tkanina z kończyn, skorupa, płachty);
   - wyspy siatki;
   - zduplikowane powierzchnie;
   - dominujące kości tkanin;
   - plansza klas i JSON audytu w raporcie.

   Wzorzec: `tools/blender/u09_ds_cape.py` z opcją `--cape-v4`, wynik w `body_audit_v4.json`.
2. **Ochrona części**: stóp, dłoni, głowy, nakolanników i naramienników nie wolno usunąć. Po każdej zmianie wykonaj render przód | bok | tył bez tkanin (`tools/blender/u09_ds_body_render.py`).
3. **Rekonstrukcja lokalna** zamiast maskowania tam, gdzie po usunięciu tkaniny brakuje pancerza. Usztywnienie tkaniny ani dociąganie starej skorupy do kości nie jest naprawą.

## Testy w Unity (Play Mode, z bliska, przód | bok | tył)
Narzędzie: `tools/unity/u09/U09DSDiag.cs` (`Stage`, `RecordV`). Kodowanie: `tools/unity/u09/encode_reel.py`.

| Test | Zawartość |
|---|---|
| A | model bez żadnej tkaniny, renderer i Cloth usunięte |
| B | sama tkanina z wizualizacją ograniczeń Cloth (czerwony = przypięty, zielony = swobodny) i kapsułami kolizji |
| C | kompletny model w ruchu: chód, bieg, start i stop |
| D | ręce w górze, ataki, zaklęcia, obroty |

Dla każdej zmiany przygotuj porównanie BEFORE/AFTER z tą samą kamerą i tą samą sekwencją.

## Kryterium odbioru
Liczy się efekt wizualny w animacji. Liczba kości, poprawny Avatar, brak błędów konsoli ani procent penetracji nie wystarczają. ACCEPT_ART nadaje wyłącznie właściciel.

## Unity Cloth (CapeClothRig)
- Pas przypięcia jest liczony od górnej krawędzi tkaniny. Przed pierwszym krokiem symulacji cząstki leżą w przestrzeni renderera, potem w przestrzeni kości głównej.
- Kapsuły tułowia są dopasowane do spoczynkowej tkaniny: tuż pod nią, nigdy przez nią. Wypełniają objętość pancerza, żeby wypukłości poruszające się z kręgosłupem nie przebijały tkaniny.

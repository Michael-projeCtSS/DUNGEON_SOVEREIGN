# Środowisko · standard modułów lochów (U04)

Dotyczy biomu krypty `U04-CRYPT-*` i każdego kolejnego zestawu architektury. Moduły mają w przyszłości służyć graczowi do budowy własnych lochów. Dlatego komnata nigdy nie jest jednym modelem, tylko składa się z modułów na siatce.

## Jednostki i siatka

- Metry, Y w górę. Strona pomieszczenia (lico ściany) to lokalne **+Z** w Unity (w Blenderze −Y).
- Komórka siatki **2 × 2 m**. Środek komórki (i, j) leży w punkcie (2i, 0, 2j).
- Podłoga chodzi na wysokości 0. Podwyższenie (FLOOR_RAISED) ma wierzch na 1,2 m, a schody (STAIRS) pokonują 1,2 m na 4 m w kierunku +Z.
- Ściana ma 5,0 m wysokości (gzyms 4,70–5,00) i 0,7 m grubości. Stoi na krawędzi komórki, środkiem grubości na linii siatki.
- Wspólne wysokości warstw muru: `COURSES = [0, 0.46, 0.98, 1.52, 2.02, 2.56, 3.08, 3.62, 4.14, 4.70]`. Dzięki nim spoiny sąsiednich modułów się pokrywają.
- Otwory przejść: PASSAGE 3,0 × 4,4 m (mieści ogra 2,6 m), PORTAL 3,4 × 5,0 m. DOOR i GATE pasują do PASSAGE.

## Pivoty i przyciąganie (DungeonGrid.Snap)

| Kategoria | Pivot | Przyciąganie |
|---|---|---|
| Floor, Trap, prop 1×1 | środek komórki, wierzch 0 | środek komórki (parzyste metry) |
| Wall, Passage, Portal, Arch, Door, Gate | środek krawędzi, poziom podłogi | krawędź komórki (nieparzysta współrzędna w poprzek); długość parzysta → nieparzysta oś, nieparzysta → parzysta |
| Corner, Pilaster | wierzchołek siatki | oba wymiary nieparzyste |
| Stairs (2×2), Dais (4×4) | środek obrysu | parzysty obrys → nieparzyste osie |
| WallProp (pochodnia, sztandar, tablica) | punkt montażu na licu ściany | dowolnie, jako dziecko modułu ściany (chowa się razem z nim) |
| Prop, Column, Arch | podstawa, środek | swobodnie (dekoracja) |

Obrót tylko co 90° (`DungeonGrid.SnapYaw`). Testy `U04CryptTests.DemoModulesSnapToTheGrid` i `SnapRuleMatchesTheStandard`.

## Części ruchome i gniazda

- Każda część ruchoma to osobny obiekt z pivotem na zawiasie: `Lid` (skrzynia), `DoorL`/`DoorR` (drzwi, zawiasy na ±1,5 m), `Gate` (krata, podnoszona w +Y), `Spikes` (pułapka).
- Gniazda światła to obiekty `SOCKET_<LightWarm|LightArcane>_<n>`. Builder zamienia je na światło punktowe z `TorchFlicker`. Cienie rzucają tylko koksowniki (światła kluczowe). Pochodnie są wypełnieniem bez cieni, bo koszt cieni świateł punktowych zmierzono w U04.

## Kolizje

- Architektura: `MeshCollider` na warstwie `DungeonWall` (9). Podłogi, pułapki, schody i podest: warstwa `DungeonFloor` (8), po której kamera wykrywa grunt.
- Części ruchome: `BoxCollider` na części. Statyczne zawiasy i prowadnice drzwi i kraty: `MeshCollider`. Prostokąt obrysu łączyłby oba ościeża i zamykał otwór (błąd wykryty testem w U04).
- Rekwizyty: `BoxCollider` z obrysu.
- Testy: przejścia otwarte, ściany blokują, kapsuła ogra 2,6 × 1,2 m przechodzi przez każde przejście, drużyna przechodzi od wejścia do komnaty bossa.

## Materiały

- Jeden materiał URP Lit na moduł (`M_U04_<ID>`): wypalony BaseColor (malarski: detal z referencji materiału, zmienność per kamień, AO, rozjaśnione krawędzie, mech) i mapa Normal. Smoothness 0,14, metallic 0, więc bez plastikowego połysku.
- Materiały emisyjne są wspólne (`_Shared/M_U04_Flame|Ember|Rune|Crystal`). Emisja HDR i bloom dają czytelne ciepłe i magiczne akcenty.
- Detal materiału pochodzi z lokalnych referencji FLUX (`reports/U04/refs/MAT-*`) jako bezszwowe tekstury luminancji (`tools/local_ai/u04_detail.py`). Tkanina jest proceduralna, bo referencja była wadliwa.

## Źródła i wersje

- Generator: `tools/blender/u04_kit.py` (Blender 5.3, bez zewnętrznych assetów). Źródła HQ `.blend` leżą lokalnie w `.local/u04/blend/`. W Unity jest tylko wersja gry (FBX + PNG + `kit.json`).
- `kit.json` każdego modułu zawiera: kategorię, obrys, pivot, ID `U04-CRYPT-<ID>`, referencję, liczbę trójkątów, gniazda, części i `approved: false`.
- Import: `EnvironmentArtPostprocessor` (skala 1, bez animacji, normalne z pliku). Prefaby i scena: `U04CryptBuilder` (`BuildKit`, `BuildDemo`).

## Kamera 2.5D i ukrywanie ścian

- `StrategyCameraController`: obrót 360°, płynny zoom 0,8–90 m bez sztucznego limitu, przesuw, nachylenie 8–85°. Widoki: strategiczny, taktyczny, bliski.
- `WallCutaway`: moduł zasłaniający (ściana, narożnik, pilaster, przejście, portal), którego strona pomieszczenia jest odwrócona od kamery i który stoi między kamerą a punktem obserwacji, renderuje tylko cień. Rekwizyty na ścianie znikają razem z nią.

## U07 · kit tronowy i domena
- Generator: `tools/blender/u07_throne_kit.py` (na bibliotece U04; materiały zimne, emisja `U07_IceRune/IceFlame/IceGlass`). Wyjście: `Art/Environment/Throne/<ID>/`, prefaby `PF_U07_<ID>` (`U07ThroneBuilder.BuildKit`).
- Wysokie ściany 10 m (`WALL_TALL`, `WALL_TALL_WINDOW` = 2 krawędzie, `WALL_TALL_TOP` nad PORTAL/PASSAGE z U04), `TERRACE` piętrowany co 1,2 m, `STAIRS_GRAND` 5×2 komórek, `FLOOR_RUNE_RING` 3×3 (znacznik fazy), `THRONE` (podest 4 × 0,3 m), `THRONE_SCREEN` 7 krawędzi, `GATE_GRAND` 5 krawędzi z kratą `Gate`, `BRIDGE_SPAN` 3×2, `BRIDGE_PIER`, `ALTAR_ASH`, `BELL_FRAME`.
- Kamera: yaw 0 = kamera po stronie −Z patrzy na +Z.
- Sceny: `U07_ThroneHall` (`U07ThroneBuilder.BuildScene`), `U07_DomainApproach` (`U07DomainBuilder.BuildScene`); NavMesh zapisany obok sceny; `BossArena` trzyma kotwice faz, spawnów, tronu i kamery intro.

# U09 · plan produkcji nekropolii na podstawie plansz Game Directora

Stan na 09.12.2026. Autor: Claude Code (U09A). Plansze GD-ENV-001…004 są nadrzędnym kierunkiem artystycznym (decyzja właściciela i GD z 09.12.2026). Oryginały leżą lokalnie w `.local/reference/gd/` (sha256 w `art/manifest.json`), a w raporcie są tylko kopie WebP.

## Zasady

- **Wymiary.** Wymiary z plansz (220 m, 120 m) są koncepcyjne. Skala gry wynika z bohatera 1,8 m, kamery strategicznej do 180 m, NavMesh i raidu 40 osób. Wszystkie wymiary poniżej to wartości robocze w metrach.
- **Dwie metody produkcji:**
  - **K, kit proceduralny** (Blender Python, `tools/blender/u09_kit.py`): powtarzalna konstrukcja. Daje kontrolowaną geometrię na siatce, czyste UV pod materiały kafelkowe i trim, oraz proste kolizje.
  - **T, TRELLIS.2**: rzeźby, płaskorzeźby i unikalne monumenty z referencji wyciętych z plansz GD (`tools/local_ai/u09_refs.py` → `u08_mesh.py`). Dalej obróbka w Blenderze, LOD i prefab.
- **Siatka modułów:** przęsło 8 m, podsiatka 2 m, poziomy co 1,2 m (zgodnie z U04 i U07). Ściana dolnego rzędu ma 12 m, galeria jest na +12 m, sklepienie startuje na 24 m. Stopień schodów ma 0,3 × 0,8 m.
- **Budżety trójkątów:**

  | Rodzaj | Budżet |
  |---|---|
  | moduł kitu | 2–15 tys. |
  | rekwizyt średni (LOD0) | 20–60 tys. |
  | monument T (LOD0) | 80–150 tys. |

  - LOD1 i LOD2 to kolejno 40% i 12% trójkątów; poniżej culling.
  - Kolizje: proste bryły (box, capsule), nigdy z siatki T.
- **Materiały (wspólna biblioteka):**
  - kamień ciosany: 2 warianty kafelkowe;
  - kamień rzeźbiarski: z atlasu T;
  - ciemny metal z trimem złota;
  - lód magiczny: shader z emisją i fresnelem;
  - szron: maska po normalnej Y;
  - tkaniny sztandarów: purpura, granat, kość słoniowa;
  - posadzka: kafel z fugą i decalami ornamentu.

## GD-ENV-001 · Brama Upadłych Królów

| Warstwa | Zawartość | Metoda |
|---|---|---|
| Architektura główna | fasada 64 m szer. × 48 m (wieże do 72 m), portal ostrołukowy 12 × 24 m, przypory, wieże ze iglicami, dalsze mury nekropolii | K (fasada, wieże, przypory), T (wimperga portalu) |
| Geometria przestrzeni | plac 64 × 48 m → schody ceremonialne 16 m szer., wznios 9,6 m (32 stopnie, 2 spoczniki) → taras 64 × 12 m → portal | K |
| Moduły | ściana z niszą, ściana z oknem, łuk, balustrada, schody, spocznik, posadzka placu, przypora, wieża | K |
| Unikalne monumenty | 2 posągi królów 30 m (na cokołach 6 m), relief „Upadli Królowie” w tympanonie, kosze-korony | T: GD1-KINGSTATUE, GD1-RELIEF, GD1-CROWNBRAZIER |
| Dekoracje | sztandary (purpura, granat, kość), latarnie, gruz, ławy | K (sztandar = płat z teksturą z planszy), U08 kosze |
| Materiały | ciemny kamień z żyłkami złota, brąz/złoto koron, tkanina | wspólna biblioteka |
| Ornament | trójliście, róża w maswerku, korona, motyw krzyża-miecza | decale + T |
| Oświetlenie | księżyc chłodny (key), niebieski ogień dusz w koszach, ciepłe akcenty w niszach, mgła przyziemna | URP |
| VFX | ogień dusz, duchy-strażnicy (sylwetki), mgła | U05 VFX (KEEP_TECH) + nowe ognie dusz |
| Funkcje | wejście raidu (plac = strefa zbiórki 40 osób), drzwi ruchome (z U08), punkty strażników na tarasie, punkt pierwszego starcia, węzeł grafu progresji `gate` | prefab z `GateController` i kotwicami |
| Mechaniki (przyszłe) | obrona twierdzy, zamykanie bramy, fale na schodach | kotwice spawnów |

## GD-ENV-002 · Sala Tronowa Wiecznej Zimy

| Warstwa | Zawartość | Metoda |
|---|---|---|
| Architektura główna | plan krzyżowy (z widoku z góry): nawa 24 m szer., arena centralna Ø 40 m, ramiona transeptu, apsyda tronowa; sklepienie żebrowe na 24–40 m, okna lancetowe 20 m z lodowym szkłem | K |
| Geometria przestrzeni | wejście → nawa 48 m → arena → schody tronowe 12 m szer. (wznios 9,6 m) z bocznymi biegami → podest tronu; balkony na +12 m wokół areny | K |
| Moduły | filar z kapitelem, łuk arkady, przęsło sklepienia, okno, balkon z balustradą, schody, posadzka z kafla | K |
| Unikalne monumenty | Tron Wiecznej Zimy z lodowymi iglicami, 4 posągi gwardii 20 m, filary z płaskorzeźbami (2–4 sztuki przy tronie) | T: GD2-THRONE, GD2-GUARDIAN, GD2-COLUMN |
| Dekoracje | sztandary z płatkiem śniegu (granat), świece na balkonach, kosze z niebieskim ogniem, sople, formacje lodu | K + T (lód) |
| Materiały | kamień jasnoszary z szronem, ciemny metal z trimem złota, lód magiczny, tkanina granatowa | wspólna biblioteka |
| Ornament | gwiazda-płatek śniegu na posadzce areny (decal), maswerk okien, czaszki w reliefach | decal + T |
| Oświetlenie | trzy warianty: A ceremonialny (zimny przez okna + ciepłe świece), B walka (burza, intensywny), C pogrzebowy (fiolet, świece); bez jednolitego niebieskiego | URP + profile Volume |
| VFX | mgła, płatki śniegu, aura tronu, aktywacja mocy (pierścień lodu) | U05 VFX + nowe |
| Funkcje | arena centralna (bezpieczna/niebezpieczna strefa), 4–8 punktów przywoływania, kryształy-interakcje, przejście aren 3 faz (U07 `BossArena`), galerie dla dodatkowego poziomu | `BossArena` (KEEP_TECH) |

## GD-ENV-003 · Most Żałobników

| Warstwa | Zawartość | Metoda |
|---|---|---|
| Architektura główna | most 16 m szer. × 160 m (2 przęsła po 64 m + przyczółki), filary łukowe od dołu do −120 m, dalsze mosty i wieże w tle | K (pomost, filary, łuki, balustrada) |
| Geometria przestrzeni | prosty przejazd z poszerzeniem środkowym 24 m (arena), przepaść ~200 m z mgłą, niższe poziomy nekropolii widoczne pod mostem | K |
| Moduły | segment pomostu 8 m, łuk przęsła, filar, balustrada z panelem reliefu, cokół posągu, przyczółek | K |
| Unikalne monumenty | posągi żałobników 18 m, przykute kolosy 40 m (popiersia nad przepaścią), medalion w posadzce | T: GD3-MOURNER, GD3-COLOSSUS, GD3-FUNERARY |
| Dekoracje | łańcuchy (K: ogniwa po krzywej), sztandary, kosze dusz | K + T: GD3-SOULBRAZIER |
| Materiały | szary kamień ze złotymi żyłkami, żelazo łańcuchów, tkanina bordowa | wspólna biblioteka |
| Oświetlenie | pochmurne niebo, turkusowy ogień dusz, mgła wolumetryczna (cząsteczki + fog) | URP |
| Funkcje | szeroka droga raidu; arena środkowa dla przyszłego kolosa; fragmenty mostu jako osobne obiekty (możliwe zniszczenie); kotwice łańcuchów | prefab segmentowy |

## GD-ENV-004 · Królewskie Ossuarium Dusz

| Warstwa | Zawartość | Metoda |
|---|---|---|
| Architektura główna | rotunda Ø 44 m, arkady parteru z niszami grobowymi, galeria na +10 m, bęben i kopuła żebrowa (start 22 m, szczyt 40 m) z oculusem | K |
| Geometria przestrzeni | wejście → pierścień sarkofagów (8) → centralna posadzka z koncentrycznym ornamentem → ołtarz na podeście 1,2 m; galeria dostępna schodami | K |
| Unikalne monumenty | zawieszony kryształ dusz (10 m) w koronie-klatce na łańcuchach, ołtarz rytualny, sarkofagi królewskie z efigiami, posągi strażników z aureolą | T: GD4-SOULCRYSTAL, GD4-ALTAR, GD4-SARCOPHAGUS, GD4-GUARDIAN |
| Dekoracje | świece (skupiska), purpurowo-złote sztandary, nisze ze szkieletami, nagrobki | K + T |
| Materiały | jasny marmur z żyłkami, złoto, purpura, lód/kryształ fioletowo-błękitny | wspólna biblioteka + shader kryształu |
| Oświetlenie | zimna magia kryształu kontra ciepłe świece; światło z oculusa | URP |
| VFX | wiry dusz wokół kryształu, iskry, mgła przy posadzce | nowe cząsteczki |
| Funkcje | typ pomieszczenia Dungeon Architect `ossuary` (rytuał, wzmacnianie nieumarłych, magazyn dusz, arena minibossa) | `RoomTemplateDefinition` |

## Wspólna biblioteka (U09B)

Kit proceduralny `NK_*`: łuk ostrołukowy (8, 12 m), przęsło sklepienia żebrowego 8 × 8 m, filar 2,4 m z bazą i kapitelem (12 i 24 m), przypora, wieża z iglicą, balkon 4 m z balustradą, balustrada 1,1 m, schody (bieg i spocznik), ściana pełna / z niszą / z oknem / z portalem, posadzka 4 × 4 m (zwykła i z bordiurą), segment pomostu, łuk mostu, filar mostu, sztandar (płat z kośćmi do animacji wiatru), łańcuch, świece, sople.

Z U08 (ENV-U08-PROPS: ACCEPT_DIRECTION) przechodzą do biblioteki: posąg króla, tron, brama i drzwi, filar zdobiony, przęsło ściany, kolumna nawy, kosz, sarkofag, ołtarz i kryształ. W nowych scenach dostają role pomocnicze. Unikalne monumenty U09 je zastępują tam, gdzie plansza wymaga innego projektu.

## Kolejność

1. U09A: ten plan, rejestr plansz i wycinki referencji.
2. U09B: kit `NK_*` i biblioteka materiałów.
3. U09D: Sala Tronowa jako pierwsze kompletne środowisko. Najpierw blockout całości, potem kit, monumenty, światło i review z trzech kamer.
4. U09C, U09E, U09F: kolejno Brama, Most i Ossuarium.
5. U09G: dungeon połączony segmentami z punktami połączeń.

Tory niezależne biegną równolegle w ramach zasobów, z jednym ciężkim zadaniem GPU naraz:
- U09H Death Sovereign;
- U09L animacje i HumanMale;
- U09M głosy;
- U09I moby;
- U09J legendy;
- U09K modularność.

## Kontynuacja U09 (09.12.2026): kolejność po decyzjach właściciela
- **P0:**
  - Animation Factory (inwentaryzacja `.local/anim_sources/`, katalog, import);
  - DS z profesjonalnymi animacjami, peleryna Unity Cloth, miecz i IK;
  - Quality Gate DS / Warrior / Mage w Play Mode;
  - poprawiona scena tronowa z głosem B (PL/EN w Unity);
  - wykończenie środowisk GD-ENV-001..004.
- **P1:**
  - połączony dungeon (Dungeon Architect);
  - legendy (Król Wojownik, Wódz Żywiołów, Pradawny Czarnoksiężnik, Wygnany Łowca);
  - rodzina nieumarłych (moby i elity);
  - modularne wyposażenie;
  - poprawki ras;
  - rozszerzenie AvatarTPose per rodzina anatomiczna.
- **P2:** głosy, dialogi, muzyka (shuffle bag, crossfade, ducking), VFX, katalog cinematic.
- **Przed zamknięciem:**
  - regresja, profilowanie (scenariusze 1–10), samodzielny build Windows;
  - raport (Animation Factory, walidator spójności), COST_TRACKING, ZIP-y, Mr. Mak, HANDOFF.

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

## Character Factory V2 (od 09.12.2026, obowiązkowa)
Decyzja właściciela i GD po odrzuceniu DS-BODY-V4 i DS-CAPE-V4. Nie łatamy wadliwych generacji: jeśli bryła nie przechodzi bramki, generujemy nową.

Kolejne etapy:
1. **Concept art:** zatwierdzony kierunek postaci.
2. **Czysta referencja ciała:** jeden arkusz sześciu widoków z jednej generacji (przód, ¾ przód, lewy, tył, ¾ tył, prawy), w pozie A, na przewodniku pozy i bryły.
   - Bez peleryny, broni, tarczy, wiszących płatów, łańcuchów między kończynami, podstawki, VFX i otoczenia.
   - Narzędzia: `tools/blender/u09_dsn_guide.py`, `tools/local_ai/u09_dsn_refs.py`.
3. **Generacja ciała:** kilku kandydatów, w tym Pixal3D z kondycjonowaniem wielowidokowym (przód, lewy, tył, prawy z tego samego arkusza) oraz TRELLIS.2 i Pixal3D z jednego widoku. Narzędzie: `tools/local_ai/u09_dsn_mesh.py`.
4. **Bramka geometrii:** `tools/blender/u09_geometry_gate.py` i `tools/art/u09_gate_board.py`.
   - Obroty 360° w trybach tekstura, bryła i siatka; normalne i spójne składowe; zbliżenia butów, dłoni, kolan i pleców.
   - Pomiary:
     - rozdzielenie rąk od tułowia i nóg;
     - wysokość krocza;
     - ślad stóp na ziemi („narty”);
     - cienkie wyspy przy ziemi;
     - głębokość za nogami (resztki tkanin);
     - krawędzie brzegowe (dziury).
   - Kandydat bez zaliczonej bramki nie idzie do riggingu.
5. **Rigging:** `tools/blender/u09_dsn_rig.py`.
   - Szkielet humanoidalny z palcami rąk (15 kości na dłoń) i palcami stóp.
   - Punkty orientacyjne mierzone na siatce; liczba rozdzielonych palców jest mierzona, nie zakładana.
   - Wagi „sztywnego pancerza”: ostry spadek wpływu, przejścia tylko przy stawach, hełm w całości na kości głowy.
6. **Test animacji ciała:**
   - ekstremalne pozy w Blenderze (`tools/blender/u09_dsn_posetest.py`);
   - reprezentatywne klipy w Unity: idle, chód, bieg, postawa, atak, ciężkie cięcie, zaklęcie, przyzwanie, obrót, śmierć.
7. **Niezależne wyposażenie:** broń jako sztywny rekwizyt w sockecie (pivot, punkty chwytu, IK oburęczne) i peleryna z własnym konceptem, siatką pod Cloth i mocowaniem przy barkach. Dopasowanie dopiero do gotowego ciała.
8. **Cloth i IK.**
9. **Kompletna postać.**
10. **Końcowa bramka jakości:** testy A/B/C/D, zbliżenia, neutralne światło i docelowa scena.

Obowiązuje legendarne postacie, bossów, humanoidalne stworzenia, modularnych bohaterów, Warriora, Maga oraz pozostałe klasy i rasy. Pełna modularność pancerza nie jest wymagana. Wymagane jest oddzielenie elementów, które poruszają się niezależnie.

## EQ · Globalny standard wyposażenia: niezależna geometria (od 10.12.2026, obowiązkowy)
Źródło: dyrektywa GD „GLOBAL CHARACTER EQUIPMENT STANDARD” z 10.12.2026. Zakres: bohaterowie MMORPG, przywódcy ras, Crypt Lords, bossowie, opancerzone jednostki. Zasada: **metal zachowuje się jak metal, tkanina jak tkanina, ciało jak ciało.**

### Trzy klasy geometrii
Każdy element wyposażenia ma przypisaną klasę (`EquipmentRigidity` w `HeadgearMount.cs`, kolumna `class` w audycie). Każda klasa ma osobną technikę integracji i animacji.

| Klasa | Przykłady | Integracja | Animacja |
|---|---|---|---|
| **RIGID** | hełmy, korony, maski, sztywne naramienniki, płyty, tarcze, broń, klamry, sztywne ozdoby | osobna siatka w sockecie (`AttachmentSockets`), na kości pomocniczej lub z wagą 1.0 na jednej kości | wyłącznie transformacja kości; zero rozciągania krawędzi |
| **SKINNED** | dopasowane ubrania, skórzany pancerz, elementy elastyczne | wagi na wspólnym szkielecie (`AttachmentMode.Skinned`) | deformacja przy stawach |
| **CLOTH** | peleryny, szaty, tabardy, wiszące płaty | osobna siatka pod Unity Cloth / `CapeClothRig`, przypięta u nasady | symulacja z kolizjami |

Element RIGID, który rozciąga się w animacji, nie przechodzi bramki. Tak samo traktujemy tkaninę sklejoną z kończyną.

### Nakrycia głowy (hełmy, korony, maski, kaptury)
1. Hełm to **osobna siatka**, niezależna od głowy i ciała.
2. Sztywny hełm przypinamy do `HeadSocket` (`AttachmentPoint.Head`) albo do kości `Head`. Nie skórujemy go do twarzy ani szyi.
   - Komponent: `HeadgearMount` z metodami `Equip` / `Unequip` / `Swap`.
   - Kontrola sztywności prefabu: `HeadgearMount.IsRigid`.
3. Pod hełmem musi być **kompletna, poprawnie wymodelowana głowa i twarz**: czaszka, uszy, włosy przy skórze. Pusta skorupa po wycięciu hełmu jest niedopuszczalna.
4. Hełm jest dopasowany do rasy i postaci. Dopasowanie zapisujemy jako override socketu `Head` (pozycja, obrót, skala) per ciało lub per rodzina anatomiczna.
5. Ruchoma przyłbica:
   - osobna siatka z pivotem w nitach zawiasu;
   - komponent `VisorHinge` z metodami `Open` / `Close` / `Toggle`.
6. Włosy, broda, rogi i uszy nie mogą przenikać przez hełm. `HeadgearMount.conflicts` przełącza część pełną na wariant ściśnięty pod hełmem albo ją ukrywa, zgodnie z `BodyCoverage`.
   - Rogi i długie uszy wymagają otworów w hełmie albo wariantu hełmu dla danej rasy.
   - Ukrywanie rogów lub uszu wymagających otworów nie jest dozwolone.
7. Korony i maski są RIGID. Kaptury zależą od materiału:
   - kaptur miękki to CLOTH albo SKINNED na szyi i głowie;
   - kaptur usztywniony (karbowany, skórzany) to RIGID na `Head`.

### Pozostałe elementy RIGID
- Naramienniki: osobne siatki w sockecie `ShoulderRight` / `ShoulderLeft` (kość ramienia), albo na kości pomocniczej, która uśrednia obrót obojczyka i ramienia.
  - Nie mogą się zginać przy unoszeniu ręki.
  - Lewy to lustrzany prefab `_L`.
- Napierśnik monolityczny: sztywno na `Chest`/`UpperChest`. Segmenty kirysu i fartucha mogą być osobnymi płytami na kolejnych kościach kręgosłupa i miednicy.

### Bramka jakości wyposażenia (EQ-GATE), przed dalszą produkcją postaci
**Pomiar w Blenderze:** `tools/blender/u09_equipment_audit.py`.
- Bierzemy krawędzie strefy głowy i korony.
- Pozujemy głowę (yaw 40°, pitch 25°) i szyję (15°).
- Liczymy rozciągnięcie krawędzi względem spoczynku.
- To samo robimy dla barków (ręka w dół 50° i w górę 40°).

| Pomiar | Próg PASS | Uwagi |
|---|---|---|
| korona p95 (hełm/korona) | < 1 % | 1–3 % = NEAR-RIGID do poprawy wag |
| głowa p95 (bez szczęki i szyi) | twarz: wynik informacyjny | twarz może się deformować (mimika), metal nie |
| barki p95 (strefa naramiennika) | < 1 % dla naramienników RIGID | tkanina i skóra pod naramiennikiem bez progu |
| udział wag sztywnych hełmu | ≥ 98 % wierzchołków hełmu na łańcuchu `Head` | |

**Testy w Unity (z bliska, przód | bok | ¾):**
1. obrót i pochylenie głowy;
2. animacja szyi i mimiki;
3. hełm założony i zdjęty, swap;
4. przyłbica otwarta i zamknięta;
5. ruch ramion i naramienników;
6. dynamiczne animacje walki.

Wymagany brak deformacji metalu, brak kolizji wyposażenia i zachowane dopasowanie do sylwetki. BEFORE/AFTER robimy tą samą kamerą.

### Naprawa istniejących modeli (kolejność)
1. **Nie regenerujemy automatycznie** wszystkich postaci.
2. Najpierw próbujemy Blendera:
   - rozdzielenie geometrii, odbudowa brakującej głowy lub ciała;
   - poprawa topologii, UV, materiałów i wag.
   - Samo przepięcie wag (hełm, korona, czaszka, naramienniki) to **rozwiązanie tymczasowe** (decyzja GD, przegląd CP021). Wolno je stosować, dopóki nie powstanie niezależna geometria, i tylko wtedy, gdy pomiar przechodzi próg, a porównanie wizualne nie wykazuje pogorszenia. Automat: `RigidRegionRepair` (sekcja „Naprawa automatyczna sztywnych stref”).
   - **Cel docelowy dla wszystkich postaci, także legendarnych i bossów:** niezależna geometria hełmów, koron, naramienników i sztywnych płyt.
3. Gdy hełmu nie da się wydzielić bez straty jakości (pod skorupą nie ma głowy), tworzymy **niezależny hełm i głowę**, w razie potrzeby przez Meshy w ramach dostępnych kredytów:
   - ciało bez hełmu z edytowanej referencji;
   - hełm jako osobny rekwizyt.

   Wynik nieudanej próby w Blenderze zapisujemy jako dowód.
4. Niedopuszczalne:
   - prowizoryczne odcinanie geometrii;
   - zostawianie dziur;
   - utrata jakości tekstur.

### Produkcja Meshy (od U09 CP021)
Podział planujemy już na etapie referencji:
- ciało z głową i włosami przy skórze;
- hełm lub nakrycie głowy;
- włosy i broda (jeśli mają być wymienne);
- pancerz;
- naramienniki;
- broń i tarcza;
- peleryna i szaty;
- akcesoria.

Koncept jest celem wizualnym, a nie jedną nierozdzielną siatką. Referencję ciała generujemy bez hełmu, broni i tkanin (Character Factory V2, etap 2). Każdy element wyposażenia dostaje własną referencję (izolowany rekwizyt) i własną generację.

Postacie legendarne i bossowie nie muszą mieć wymiennego wyposażenia. **Niezależna geometria hełmów i koron jest jednak także dla nich standardem docelowym** (GD, przegląd CP021). Dotyczy to również naramienników, sztywnych płyt, broni i peleryn. Przepięcie wag jest tylko etapem przejściowym.


### Naprawa automatyczna sztywnych stref (od U09 CP022)
Celem jest naprawa istniejących modeli bez masowej regeneracji. Narzędzie: `DungeonSovereign.EditorTools.RigidRegionRepair` (Editor), sterowane skryptem `tools/unity/u09/U09RIG.cs`.
- **Zasada:** zmieniamy wyłącznie wagi skóry. FBX źródłowy, kości, bind pose i awatar zostają nietknięte.
  - Wynikiem jest kopia siatki `SK_<prefab>_EQR.asset` przypisana do prefabu.
  - Przywrócenie oryginału to ponowne przypisanie siatki z FBX.
- **Czaszka, twarz, hełm i korona:** strefa nad linią szczęki staje się sztywna na kości `Head`.
  - Z przodu linia sztywności schodzi niżej (podbródek), a pasmo przejścia jest dłuższe (broda).
  - Pasmo przejścia do szyi jest płynne.
  - Pomijamy wierzchołki sterowane głównie barkami lub ramionami.
- **Naramienniki:** maska metalu z tekstury MetallicSmoothness (R = metallic) w strefie nad stawem ramienia.
  - Każda spójna płyta dostaje jedną uśrednioną wagę: porusza się sztywnie, jak kość pomocnicza w ok. 50 %.
  - Pasmo przejścia ma 7 cm mierzone po powierzchni (Dijkstra), a nie liczbę pierścieni.
- **Pomiar:** `RigStrain` mierzy w Unity te same pozy co audyt w Blenderze: koronę, głowę, pasmo twarzy i brody, barki oraz same płyty.
- **Bramka wizualna (obowiązkowa):**
  - BEFORE/AFTER tą samą kamerą i w tej samej pozie (`tools/unity/u09/U09RIGVIS.cs`);
  - model, którego twarz lub broda wygląda gorzej, dostaje tylko naprawę naramienników (`REJECTED_VISUAL_QA`) i trafia na listę Blendera.
  - Pasmo twarzy w skrajnej pozie (40°/25°) nie nadaje się na automatyczną bramkę: przy sztywnej czaszce podbródek musi przejść nad klatką, więc odkształcenie przenosi się na szyję.
- **Ograniczenie:** to rozwiązanie przejściowe.
  - Na granicy płyty i w paśmie szyi odkształcenie się koncentruje.
  - Zrośnięte długie brody i źle osadzony staw głowy wymagają Blendera albo osobnej siatki.

### Weryfikacja naprawy CP022 i bramka v3 (od U09 CP023, GD REVIEW CP022)
- **Wynik weryfikacji:** naprawa głowy z CP022 była błędna i została wycofana (`reports/U09/data/pose/rig_repair_v2.json`, `rig_repair_v3.json`). Każde przeliczenie startuje od siatki źródłowej FBX; model bez zysku wraca do wag źródłowych, a asset `_EQR` jest usuwany.
- **Przyczyny (zmierzone):**
  1. Wygładzanie Laplace'a przypinało tylko koronę (y > staw + 0,2 długości głowy). Przez 20–150 przebiegów sztywny udział „wyciekał” z twarzy, więc „sztywna czaszka” odkształcała twarz.
  2. Rigi Meshy ważą szczękę i dolną część twarzy do **obojczyków** (`LeftShoulder`/`RightShoulder`) i `Spine1` (HERO-HEALER: 881 + 818 + 376 wierzchołków w strefie dolnej twarzy). Ochrona wag „ramienia” liczyła obojczyki jako ramię, więc twarz nigdy nie stawała się sztywna, a obrót głowy ciągnął żuchwę do barków.
  3. Promień sztywnej strefy (0,75 długości głowy od stawu) nie obejmował nosa i brody twarzy wysuniętej do przodu.
- **Naprawa narzędzia:** przypinanie każdego w pełni sztywnego wierzchołka; tryb głowy 3 (cała twarz sztywna do linii żuchwy, promień 1,1 długości głowy, chroniona tylko prawdziwa ręka od UpperArm w dół); osobne kości głów wielogłowych rigów (`*_twin`) zachowują swoje wagi.
- **Bramka v3 (bez ukrytych regresji):**
  - strefy pomiaru: korona, górna twarz, dolna twarz, gardło, kark, głowa, barki poza płytą, płyta; dwie pozy głowy (szyja 15°, yaw 40°, pitch 25° w dół; szyja −10°, yaw −30°, pitch 20° w górę) i dwie pozy ramion;
  - strefy sztywne (korona, twarz, głowa, barki) nie mogą się pogorszyć: `po > przed × 1,10 + 0,01` = odrzucenie;
  - gardło i kark to strefy zgięcia: mogą przejąć odkształcenie, które rig źródłowy umieszczał w twarzy, ale **szczyt odkształcenia całego układu głowa–szyja nie może wzrosnąć** (`max(gardło, kark) po ≤ max(stref głowy i szyi) przed × 1,10 + 0,01`);
  - wybór kandydata: najmniejsza suma korony i szczytu szyi; potem ponowna kontrola całego modelu (płyty odpadają pierwsze, potem głowa).
- Modele odrzucone przez bramkę zostają na wagach źródłowych i trafiają do kolejki geometrii (osobna broda, włosy, naramienniki, korony); to nie jest usterka do ukrycia metryką.

### Stawy głowy i rigi wielogłowe (od U09 CP023)
- `tools/blender/u09_rig_head_fix.py`: tryb `move <dz>` przesuwa staw `Head` w górę (ogon szyi idzie za nim, dzieci zostają na miejscu), tryb `twin` dodaje kości `HeadL_twin`/`HeadR_twin` pod `Head` i przenosi wagi każdej głowy powyżej garbu.
- Wykonane: LDR-DWARF +4 cm (staw głowy na wysokości brody), CRE-ICE-CONSTRUCT +12 cm (staw na wysokości piersi), LDR-OGRE: dwie głowy. CRE-GARGOYLE: staw jest poprawny, a „staw przy szyi” był fałszywym alarmem (długość głowy liczona razem ze skrzydłami).
- `MultiHeadRig` (Runtime): wspólny `Head` zachowuje 25 % animowanego obrotu, każda głowa dostaje resztę wokół własnego pivotu i powolne, niezależne rozsynchronizowanie (yaw 10°, pitch 5°). Orientacja każdej głowy w świecie odpowiada animacji (test EditMode).
- Przesunięcie stawu jest warunkiem koniecznym, ale nie wystarcza: granica wag Head/Neck u krasnoluda nadal przecina nos (BEFORE/AFTER w `reports/U09/review/rigrepair/jointfix/`).

### Wysokości: jedno źródło prawdy (od U09 CP023)
- `Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Data/Races/race_heights.json` (schemat `ds.race_heights.v1`): rasy M/K według tabeli GD i każda postać (rasa, płeć, odchylenie albo wartość stała, rodzaj nakrycia głowy, blokada).
- Czytają go: `RaceHeightTable` (Runtime), `RaceHeightSync` (Race_*.asset), `U09LDR.TargetHeight` (import Meshy), `U09HGT2` (pomiar i skalowanie), `tools/local_ai/u03_produce.py` (bazy Blendera), `report_intel` (kopia w `data/race_heights.json`). Test: `U09RaceHeightTests`.
- Wzrost anatomiczny: podeszwa–szczyt czaszki. Dla `headgear` none/separate liczony z siatki (kolumna głowy), dla metal/hood/horns jako ESTIMATE ze stawu głowy × mediana k ras bez nakrycia, nigdy powyżej szczytu siatki. Wysokość wizualną raportujemy osobno.

### Profile postawy głowy (od U09 CP023)
- `HeadPostureProfile` (ScriptableObject, `Data/Characters/HeadPosture/HPP_*.asset`): Humanoid (−20…+12°), SmallFolk (−30…+10°), Brute (−15…+20°, 55 % na szyję), Creature i Boss (korekta wyłączona: własne klipy).
- W stanach wolnych profilu (Attack, Cast, Hit, Death, tag `HeadFree`) i przy `Hold(true)` / `Release(s)` z dialogu lub interakcji korekta wygasa w 0,2 s i wraca po zakończeniu; ruch głowy z animacji nie jest blokowany.

### Rig, skala i animacja: kontrole obowiązkowe (od U09 CP022)
1. **Wysokość mierzymy z wypieczonej siatki** (`BakeMesh`), nigdy z `Renderer.bounds`.
   - Bounds nieanimowanego `SkinnedMeshRenderer` to AABB importera, ok. 1,2 × za duży.
   - Przez ten błąd 35 prefabów Meshy było o 10–43 % za niskich; naprawione w CP022.
   - Unity 6000.6: `BakeMesh(m, false)` zwraca wierzchołki już w skali renderera (sprawdzone wysokością kości głowy), więc mnożymy je tylko przez TRS bez skali.
   - Tolerancja wysokości względem tabeli rasy: ±3 %.
2. **Staw głowy** musi leżeć u podstawy czaszki, nad stawem szyi.
   - Rig, w którym `Head` pokrywa się z `Neck` (wykryte: LDR-DWARF, CRE-GARGOYLE, CRE-ICE-CONSTRUCT), obraca twarz wokół podstawy szyi.
   - Naprawa w Blenderze: przesunięcie stawu i ponowne ważenie głowy.
3. **Wspólny kontroler bohaterów:** `AC_U09_Hero_Shared` (Quaternius UAL, CC0, te same stany i parametry co `AC_DS_Humanoid_Test`).
   - Kontroler testowy z klipami orka obniżał głowę każdej postaci o ok. 39° w Idle i 47–52° w Attack i Cast; nie przypisujemy go postaciom gry.
4. **`HeadPosture`** (Runtime) na każdej postaci humanoidalnej z klipami współdzielonymi.
   - Ogranicza nadmiarowe pochylenie głowy względem bind pose do 12° w dół i 20° w górę.
   - Korekta jest dzielona między szyję i głowę; ruch w tym zakresie zostaje zachowany.
   - Pomiar: `tools/unity/u09/U09POSE.cs`.

### Twarz: mimika, szczęka i lip-sync (wymagania produkcyjne od U09 CP022)
Każda nowa postać mówiąca (bohaterowie, przywódcy, bossowie, NPC z dialogiem) musi już na etapie modelu umożliwiać przyszłą mimikę.
- **Topologia twarzy:** pętle wokół oczu i ust; usta i powieki otwierane (szczelina, nie zrośnięta powierzchnia); wnętrze ust, zęby i język jako osobne elementy lub wycięte wnętrze.
  - Siatki Meshy z jedną zrośniętą powierzchnią twarzy nie spełniają tego wymagania. Dla postaci mówiących planujemy retopologię głowy w Blenderze albo osobną głowę.
- **Kość `Jaw`** (Humanoid opcjonalna: Jaw), z pivotem przy stawie skroniowo-żuchwowym.
  - Szczęka, broda i dolne zęby ważone do `Jaw`.
  - Test: otwarcie 0–20° bez rozerwania policzków.
- **Kości oczu** `LeftEye` / `RightEye` (Humanoid: oczy), gałki oczne jako osobne siatki.
- **Blendshapes:**
  - minimalny zestaw wizemów do lip-sync: `viseme_sil, PP, FF, TH, DD, kk, CH, SS, nn, RR, aa, E, I, O, U` (15, konwencja wizemów Oculus);
  - podstawowa mimika: `blink_L/R, brow_up_L/R, brow_down, smile, frown, jaw_open`.
  - Nazwy wpisujemy w `art/manifest.json` (pole `face_rig`).
- **Włosy, broda i hełm a twarz:**
  - broda ważona do `Jaw` i `Head`, z przejściem na szyję, albo jako osobna siatka;
  - hełm z zasłoną twarzy wymaga wariantu bez zasłony do dialogów.
- **Kontrola:** audyt `RigStrain` dla pasma twarzy, nagranie z bliska z otwieraniem szczęki i mrugnięciem, BEFORE/AFTER.

### Modularny bohater: separacja wyposażenia (od U09 CP024, GD REVIEW CP023 P0)
Wzorzec: HERO-TANK-B (`tools/blender/u09_modular_hero.py`, Unity `AgentScripts/U09MOD.cs` → kopia `tools/unity/u09/U09MOD.cs`, runtime `ModularOutfit`).
- **Pełna anatomia pod pancerzem.** Osobne ciało bazowe (Meshy z tej samej referencji twarzy, bez zbroi: skóra, koszula, spodnie, buty) na tym samym szkielecie mixamo co strój. Strój nie jest „narzucany”: każda część jest osobną siatką z własnymi wagami.
- **Segmentacja stroju (Blender).** Najpierw spaw szwów UV (`remove_doubles`, UV per pętla zostają), dopiero potem decymacja; decymacja rozciętej siatki rozrywa szwy w kolce. Etykieta wierzchołka z kości dominującej i odległości od skóry, wygładzanie większościowe na grafie krawędzi, scalanie małych wysp (< 250 wierzchołków). Naramiennik wyznacza geometria wokół stawu ramienia (kopuła, powłoka zewnętrzna > 5 cm od skóry), a granica napierśnik/naramiennik biegnie po złotym obszyciu (mapa metallic, region growing z barierą na obszyciu kołnierza). Wyspy ścian < 40 i odpryski < 12 ścian są scalane lub usuwane.
- **Klasy wag.** RIGID: płyty jednolicie na 1–2 kości (napierśnik Spine1/Spine2, naramiennik Shoulder 0,55 / Arm 0,45, karwasz ForeArm); płyty zawiasowe (fartuch, nagolenniki z kolanem); SKINNED: kolczuga i nogawice przez transfer wag z ciała, rękawice i trzewiki z wagami źródła. Metal dostaje rant (Solidify 4 mm).
- **Maska ciała.** Każda ściana ciała zakryta przez część (promień ≤ 6 cm na zewnątrz lub skóra wystająca ≤ 5 cm przez część) trafia do slotu `BODY__<część>`. Maska jest erodowana o 3 pierścienie ścian od widocznego ciała, bo w ruchu skóra przesuwa się pod sztywną płytą (maska równo z krawędzią płyty otwiera dziury). `ModularOutfit` przy każdej zmianie składa widoczne ciało w jeden submesh (jedno wywołanie rysowania) na własnej kopii siatki; asset źródłowy pozostaje nietknięty.
- **Kolejność submeshy w Unity** wynika z pierwszego użycia materiału w FBX, nie z indeksu slotu. Import dopasowuje submesh do części po liczbie trójkątów (`parts.json → body_slots`) i stronie ciała; nie zakładamy kolejności.
- **Postprocesor:** szkielet humanoidalny tylko dla nazw `*_Rig.fbx` w `Art/Characters/{Heroes,Leaders,Creatures,Unique}` (`CharacterArtPostprocessor`); inne nazwy importują się jako statyczne siatki.
- **Twarz.** Kości `Jaw` (pivot 0,36 długości głowy nad stawem głowy) i `LeftEye`/`RightEye` (same kości; oczy malowane, bez gałek) zmapowane w awatarze Humanoid; dolna twarz ważona na Jaw. Broda to osobna siatka (Jaw 0,8 / Head 0,2).
- **Dowody wymagane dla każdej postaci modularnej:** trzy stany (bez zbroi / częściowy / pełny) tą samą kamerą i światłem, zbliżenia barków w Play Mode (pozie animowanej, nie tylko w pozie bazowej, bo maska zawodzi dopiero w ruchu), wideo zakresu ruchu z zakładaniem, zdejmowaniem i zamianą części w trakcie gry.

### Narzędzia EQ
| Narzędzie | Zastosowanie |
|---|---|
| `tools/blender/u09_equipment_audit.py` | audyt rigów: rozciąganie korony, głowy i barków, rendery |
| `tools/art/u09_equipment_classify.py` | klasyfikacja i lista napraw (`reports/<Uxx>/data/equipment_audit.csv`) |
| `tools/blender/u09_helmet_fit.py` | dopasowanie niezależnego hełmu do głowy: test przecięć trójkątów, eksport znormalizowany do stawu głowy |
| `tools/unity/u09/U09EQ.cs` | import hełmu do Unity, prefab z `HeadgearMount`, scena BEFORE/AFTER |
| `Scripts/Editor/RigidRegionRepair.cs` + `tools/unity/u09/U09RIG.cs` | automatyczna naprawa wag czaszki i naramienników, pomiar `RigStrain` przed i po |
| `tools/unity/u09/U09RIGVIS.cs`, `U09CP22VID.cs` | zdjęcia i wideo z Play Mode BEFORE/AFTER |
| `tools/unity/u09/U09HGT.cs` | audyt wysokości i proporcji (siatka wypieczona), plansza ze skalą metrową, korekta skali prefabów |
| `tools/unity/u09/U09POSE.cs`, `U09HERO.cs` | pomiar pochylenia głowy dla kontrolerów, budowa `AC_U09_Hero_Shared`, przypisanie z `HeadPosture` |

Zdjęcia: `Stills`; wideo EQ-GATE: `Record`. W nagraniu `HeadTurnProbe` nakłada obrót głowy na animację. Opcja `restBase` zaczyna obrót od pozy spoczynkowej, wspólnej dla obu porównywanych postaci.

## ONE GAME — ONE VISUAL QUALITY STANDARD (od U09 CP047, decyzja właściciela 16.12.2026, obowiązkowy dla Claude, Codexa i przyszłych agentów)
Cała gra ma jeden poziom wykonania. Punktem odniesienia są najlepsze współczesne modele projektu (głównie Meshy U09). Narzędzie wykonania jest dowolne: ręcznie, proceduralnie, w Blenderze lub Meshy, byle wynik osiągał ten sam lub wyższy poziom. Zestaw referencyjny to `docs/production/VISUAL_GOLD_STANDARD.md` (plansza `reports/U09/review/cp047/VISUAL_GOLD_STANDARD.jpg`). Każdy nowy model porównuj z referencją swojej kategorii w identycznym świetle i kamerach (`tools/unity/u09/U09CharStudio.cs`).

### Modele historyczne
Modele z U03, U07, U08 i innych starszych generacji mają status **LEGACY_REFERENCE_ONLY**. Nie wracają do gry tylko dlatego, że mają poprawny rig, więcej animacji, osobne wyposażenie, łatwiejszy import, wygodniejsze narzędzia albo mniej błędów technicznych.
- Wolno z nich czerpać koncepcję ubioru, kolorystykę, charakter, projekt zbroi i broni, sylwetkę, rozwiązania techniczne oraz animacje po zweryfikowanym retargetingu.
- Geometrii i tekstur nie przenosimy automatycznie. Każdy wykorzystany element przechodzi bieżącą bramkę jakości.
- Historycznych assetów nie usuwamy.

### Wymagania modelu docelowego
- **Stylistyka i forma:** spójna stylistyka fantasy, charakterystyczna sylwetka, poprawna anatomia i czytelne proporcje rasy, szczegółowość geometrii adekwatna do roli.
- **Twarz:** naturalna twarz, prawdziwe gałki oczne, poprawne powieki (kształt `Blink` lub kości), funkcjonalna szczęka (kość `Jaw` lub blend shapes).
- **Osobne siatki:** włosy i broda (jeśli występują) oraz wyposażenie. Dłonie z palcami.
- **Materiały i technika:** spójne materiały PBR (skóra nie wygląda jak plastik ani metal), poprawne UV, normalne i tangenty, poprawny skinning.
- **Odbiór:** naturalna animacja w tempie 1×, czytelność z kamery gry i jakość z bliska.

Sama liczba poligonów nie jest dowodem jakości. TECH_PASS ≠ ART_PASS. Różnice rasy, klasy i charakteru są pożądane, różnice poziomu wykonania nie.

### Statusy modelu (osobne, nie utożsamiać)
| Status | Znaczenie |
|---|---|
| `LEGACY_REFERENCE_ONLY` | tylko referencja |
| `CURRENT_CANDIDATE` | kandydat do bramki |
| `RECONSTRUCTION_IN_PROGRESS` | w przebudowie |
| `TECH_PASS` | technicznie poprawny |
| `ART_REVIEW_REQUIRED` | czeka na ocenę właściciela |
| `REJECTED_ART` | odrzucony artystycznie |
| `ACCEPT_ART` | wyłącznie decyzja właściciela |
| `INTEGRATED` | w świecie gry |

Rejestr statusów: `docs/production/VISUAL_GOLD_STANDARD.md` (sekcja „Statusy postaci slice”).

### Dowody przed integracją (te same światło i kamery)
- **Twarz:** przód, profil, 45°, tył głowy, oczy otwarte i zamknięte (Blink 0/25/50/75/100%), ruch szczęki.
- **Sylwetka:** cała postać, dłonie, wersja bez wyposażenia i z wyposażeniem.
- **W ruchu i w grze:** animacje 1×, widok z kamery gry, żywy portret, porównanie z referencją Gold Standard.

Ujęcie laboratoryjne nie jest integracją w świecie i nie wolno go tak przedstawiać.

### Meshy: najpierw to, za co już zapłaciliśmy
- Zanim zaczniesz nowy model, sprawdź katalog zadań Meshy przez MCP (`list_tasks` / `get_task`, operacje tylko do odczytu) i pliki lokalne (`.local/meshy/`). Inwentarz zadań: `docs/production/MESHY_CATALOG.md`.
- Nie pobieraj ponownie plików, które są już lokalnie i są identyczne.
- Nowa generacja wymaga zamówienia (cel, referencja, wymagania, użycie, koszt w kredytach, powód, dla którego istniejące modele nie wystarczają) i zatwierdzonego budżetu.


# Handoff · U09 (W TOKU) · MONUMENTAL WORLD, CHARACTER PRODUCTION & VISUAL IDENTITY · 09.12.2026

**Agent:** Claude Code (Opus 5.5).

**Stan:** sprint w toku; NIE zamknięty. Lock sesji: `claude`.

**Checkpointy (wypchnięte, origin/main zweryfikowany):**
- `dae784f` (1);
- `b91da2e` (2);
- `8ca461a` (3: standard raportowania);
- `2d7e865` (4: atmosfera);
- `493fd8d` (5: rig DS);
- `3fd9bdc` (6: wideo Play Mode);
- `897e7e9` (7: peleryna DS v2, greatsword v2, WeaponGrip IK);
- `8f106b3` (8: 16 animacji bossa);
- `cdefa3f` (9: testy regresji HumanMale i DS, poprawka IK miecza wbitego);
- `41c9eed` (10: DS na tronie, BossIntroSequence, głos B w scenie);
- `0c3d673` (korekta raportowania: Mr. Mak, jeden generator, REVIEW.zip INTERIM);
- `f141b52` (11: audyt animacji, AvatarTPose dla DS, decyzje właściciela);
- `5184af7` (12: peleryna V3 A/B, usunięty blok między nogami, rig v3);
- `7bcb92a` (13: Animation Factory, animacje DS V2, chwyt miecza ze szkieletu źródłowego);
- `663b327` (14: korekta siatki DS, ciało v4 i peleryna V4);
- `e89d9fe` (15: Character Factory V2, DSN v1);
- `028d7d3` (16: Meshy, przywódcy i Crypt Lords z rigiem, stwory);
- `cc61a86` (17: zbrojownia i drużyna Meshy, neutralne światło);
- `d58e6f4` (18: Void Lord, raport nocny, hook paczki);
- checkpoint 19: integracja DSM (Meshy DS) — materiał, peleryna Cloth, miecz, Death, Sala Tronowa (hash w `git log`).

**Plansze GD:** lokalnie w `.local/reference/gd/` (GD-ENV-001..004), poza repo.

## NOCNA PRODUKCJA MESHY (10.12.2026, checkpointy 16–18)
- **Zakres:** Meshy Premium przez MCP w ramach kredytów subskrypcji (bez doładowań, bez płatnego API poza abonamentem). Każde zadanie trafia do `reports/U09/data/meshy/meshy_ledger.jsonl`.
- **Wynik:** 55 assetów, wszystkie ART REVIEW REQUIRED, bez ACCEPT_ART.
  - Przywódcy ras: 12 (`LDR-*`).
  - Crypt Lords: CRYPT-002..007, w tym Void Lord z ref6.
  - Stwory: 12 (`CRE-*`).
  - Zbrojownia: 17 rekwizytów (`ARM-*`).
  - Drużyna U08 jako bohaterowie Meshy: 5 (`HERO-*`).
  - Stan w Unity: zobacz `reports/U09/data/night/NIGHT_PRODUCTION_RESULTS.json` i `ASSET_MANIFEST.csv`.
- **Potoki:**
  - Postacie: referencje nano-banana-pro (przód i tył, T-pose, bez broni i długiej tkaniny) → `multi_image_to_3d` meshy-7 PBR → `check_rigging` → `rig_model` (mixamo, palce) → `tools/blender/u09_meshy_rig_extract.py` → `tools/unity/u09/U09LDR.cs` (`ImportKind`).
  - Rekwizyty: `image_to_3d` meshy-7.1 + tekstura meshy-7 → `tools/unity/u09/U09ARM.cs`.
- **Licencja:** wyniki Meshy nie są CC0. Źródła są w `.local/meshy/`, a binaria w Unity są w gitignore (`Art|Prefabs/Characters/{Leaders,Creatures,Heroes}`, `Art|Prefabs/Equipment/U09`). Warunki komercyjne sprawdza właściciel.
- **Raport nocny:**
  - `python tools/meshy/night_production_data.py U09` tworzy `reports/U09/data/night/*`;
  - `python tools/meshy/night_report.py U09` tworzy samodzielny HTML w `reports/U09/review/night/`;
  - `report_intel` kopiuje oba wyniki do paczki REVIEW.
- **Do zrobienia (backlog):**
  - separacja szat i peleryn jako osobnych siatek Cloth (LDR-HELF/WELF/UNDEAD, CRYPT-002/004/007, ARM-SHOULDERS);
  - sockety broni;
  - rig wraitha;
  - skrzydła gargulca;
  - palce TANK (kości bez nazw).

## KONTYNUACJA U09 · INTEGRACJA DSM (10.12.2026, checkpoint 19)
- **Dyrektywa:** „U09 CONTINUATION: INTEGRATION, ART POLISH & LIVING WORLD” (P0 Death Sovereign Meshy). Bez regeneracji ciała, peleryny i ostrza DS (0 kredytów Meshy w tym etapie; saldo 723).
- **DSM = jeden prefab `PF_U09_DSM_Armed`** (lokalny, gitignore):
  - ciało Meshy 150k z rigiem mixamo i palcami;
  - peleryna HP zdecymowana do 14k: UV i haft 4K zachowane, skin na szkielet DSM (`tools/blender/u09_dsm_assemble.py`), Unity Cloth (`CapeClothRig`) z kapsułami ciała i sferą podłogi;
  - miecz Meshy 24k + LOD1 na `WeaponGrip` (chwyt z klipów źródłowych);
  - materiał v2 (`tools/art/u09_dsm_textures.py`): ciemna królewska stal, granat, srebrny ornament, lodowa emisja.
- **Death:** `GroundContact` (runtime) skinuje na CPU próbkę wierzchołków ciała tylko w stanie Death i podnosi biodra do podłogi. Pomiar: min y ciała −0,04 m (przed: −0,30 m). Peleryna ląduje na podłodze (wcześniej znikała: Cloth bez kolizji). Dowód: `reports/U09/review/meshy/ds/DSM_v3_*`.
- **Sala Tronowa z DSM:** lokalna scena `Scenes/Dungeon/U09_ThroneOfEternalWinter_DSM.unity` (gitignore; śledzona scena tronu zostaje z DS v2). Buduje ją `tools/unity/u09/U09ThroneDSM.cs` (`Setup(0.29, 53.26, 52.85, 0.3, 0.62)`).
  - Siad: `GroundContact.lifts` unosi biodra o 0,29 m (tron wyższy niż krzesło klipu); `FootPlant` (IK dwóch kości) stawia stopy na stopniu.
  - Wstanie: autorski `Boss_ThroneStand.anim` przez `AOC_U09_DSM.overrideController` (klip biblioteczny „Sitting” był statyczny). Koniec wstawania przechodzi w blokadę stóp, biodra 13,45 m = Idle, bez skoku. Miecz zostaje wbity (`WeaponGrip.plantWorldLock`), a korzeń schodzi 0,31 m na stopień.
  - `BossIntroSequence`: nowe pola kroków `activate`/`deactivate`/`summon`/`moveTo`; crossfade w sekundach (`CrossFadeInFixedTime`).
  - Timeline 36 s: 3 kwestie PL/EN (INTRO, PHASE, SUMMON), muzyka OST-003 z duckingiem, aura lodu, przywołanie 4 nieumarłych (`SummonGroup`, wynurzenie + błysk), Command, CombatStance.
  - VFX: `PF_VFX_U09_FROSTAURA`, `PF_VFX_U09_SUMMON` (proceduralne, `U09ThroneDSM.BuildFrostVfx`).
  - Filmy: `reports/U09/review/meshy/ds/DSM_throne_intro_{PL,EN}.mp4` i plansza `DSM_throne_intro_board.jpg`.
- **Raportowanie (sekcja 9):**
  - `tools/consistency_check.py` wykrywa sprzeczności intel ↔ fakty; wynik trafia do `report_intel` (`data/consistency.json`, tabela w 14_OPEN_TASKS);
  - etapy assetów: source/optimized/imported/rigged/animated/tested/art;
  - nazwa znanego miecza zastąpiona neutralnym określeniem w aktualnych dokumentach (bez przepisywania historii Git).
- **Znane ograniczenia DSM:**
  - na początku wstawania kolana unoszą się (~0,5 s);
  - w szerokich ujęciach jasne światło sceny rozjaśnia zbroję;
  - peleryna na neutralnej scenie szaroniebieska; do decyzji przyciemnienie bazy.
- **Status:** ART REVIEW REQUIRED. ACCEPT_ART nadaje właściciel.

## Zrobione w U09
- **Necropolis Kit i biblioteka kamienia CC0:**
  - 9 monumentów TRELLIS z izolowanych referencji;
  - cztery lokacje GD: Gate v2, Throne v3 (warianty A/B/C), Bridge v2, Rotunda v2;
  - NavMesh, kamery strategiczne i bohaterskie;
  - przed/po tą samą kamerą w `reports/U09/unity/compare/`.
- **Standard Production Intelligence:**
  - `docs/REPORTING_STANDARD.md`;
  - generator `python tools/report_intel.py U09`;
  - dane ręczne w `reports/U09/intel/*.json`.
- **Death Sovereign:**
  - rig Humanoid: `tools/blender/u09_ds_rig.py` oraz `tools/unity/u09/U09DS.cs`;
  - prefaby `PF_U09_DeathSovereign_v1_Rig(_Armed)`;
  - animowany na tronie (Throne v3);
  - wideo Play Mode: `reports/U09/unity/ds_rig/`.
- **HumanMale:** wideo Play Mode potwierdza poprawne nogi. Zgięcie z U08 było artefaktem próbkowania edytora.
- **Git:** audyt sekretów w historii (wynik w intel U09-GIT). Historii nie przepisywano, zgodnie z decyzją właściciela.

- **Death Sovereign v2 (addendum):**
  - osobna peleryna na kościach (CapeSpring);
  - greatsword v2 z gripem, socketem i IK dwóch rąk (WeaponGrip, tryb Curve sterowany krzywymi klipów);
  - 16 dedykowanych klipów `Boss_*` + `Boss_Locomotion`;
  - DS siedzi na tronie w `U09_ThroneOfEternalWinter`; `BossIntroSequence`: wstaje → kwestia → moc → przywołanie, PL/EN.
  - Wideo: `reports/U09/unity/{ds_v2,ds_boss_anim,throne_demo}/`. Wersja z muzyką tylko w `.local/u09/throne_demo/` (prawa nieustalone).
- **Testy regresji PlayMode:** `U09CharacterRegressionPlayTests` 2/2 PASS.
- **Raportowanie (korekta właściciela):**
  - `python tools/report_intel.py U09 --all` aktualizuje Mr. Mak (zakładka U09 + karta z 21 sekcjami), REPORT.html, MD/JSON/CSV, ZIP i `reports/history/cumulative/`;
  - paczka INTERIM: `exports/review/DUNGEON_SOVEREIGN_U09_REVIEW.zip` + `_VIDEOS.zip`;
  - nowy plik `SESSION_BOOTSTRAP.md`.

- **Korekta krytyczna animacji (decyzje właściciela 09.12: DS-CAPE-V2 i DS-ANIMATION mają REJECT_ART):**
  - przyczyny i naprawy opisane w `docs/ANIMATION_AUDIT.md` (sekcja U09);
  - `AvatarTPose` (Editor): referencja Avatara w pozie T, bez ruszania siatki;
  - rig v3 (`SK_DeathSovereign_v3_Rig.fbx`, `--cape-v3 1`);
  - prefaby `PF_U09_DeathSovereign_v3` (A: `CapeChain`) i `_v3_ClothB` (B: `CapeClothRig`, Unity Cloth);
  - scena A/B `Scenes/Lab/U09_CapeAB.unity`; skrypt `tools/unity/u09/U09CapeAB.cs` (Build / Setup / Measure / Record);
  - dane `reports/U09/data/cape_v3_ab.json`; filmy i plansze `reports/U09/unity/cape_v3/`.
  - Scena tronu wciąż używa DS v2. Podmiana na v3 nastąpi po wyborze A/B przez właściciela i po animacjach V2.

- **Kontynuacja U09 (decyzje właściciela w `docs/DECISIONS.md`, sekcja „U09 · kontynuacja”):**
  - **Animation Factory:**
    - `tools/anim_factory/` obejmuje `scan_fbx.py` (Blender, wznawialny), `build_catalog.py` i `install_library.py`;
    - katalog: `art/animation_catalog.{json,csv}` oraz `_summary.json`, 713 klipów;
    - surowe archiwa właściciela leżą w `.local/anim_sources/` i nie były ruszane;
    - wypakowane pliki: `.local/anim_work/extracted/`.
  - **Biblioteka Unity:**
    - `Art/Animation/Library/` jest gitignorowana, bo Mixamo nie pozwala na redystrybucję;
    - na nowej maszynie odtwarza ją `python tools/anim_factory/install_library.py`;
    - stan: 202 FBX Humanoid, wszystkie Avatary poprawne.
  - **DS V2:**
    - kontroler `Animation/U09/AC_U09_DS_V2.controller` i prefab `PF_U09_DeathSovereign_v3_Anim` (wariant B, Unity Cloth);
    - budowa: `tools/unity/u09/U09DSAnimV2.cs` (`Build(base prefab)`);
    - wideo Play Mode z 4 widokami: `reports/U09/unity/ds_anim_v2/ds_v2_reel_4view.mp4`;
    - przegląd stanów: `U09StateSheet.cs`; rolka: `U09DSReel.cs` (Stage → playmode → Record → Status).
  - **Chwyt miecza:**
    - oś liczona ze szkieletu źródłowego (`reports/U09/data/ds_anim_v2_grip.txt`);
    - `WeaponGrip` dostał krzywą drugiej dłoni per stan oraz tryb `Rest`.
  - **Znane braki DS V2:**
    - brak klipu odłożenia i podniesienia miecza (przejście do `Rest` jest blendem 0,3 s);
    - śmierć z mieczem w dłoni;
    - bieg 5,86 m/s jest pochylonym sprintem;
    - Throne v3 i `BossIntroSequence` wciąż używają DS v2 (podmiana jest następnym krokiem).
- **Korekta krytyczna siatki DS (09.12.2026; DS-CAPE-V3-B REJECT_ART, DS-CAPE-V4 REQUIRED), checkpoint 14:**
  - **Przyczyna znaleziona testem A**, czyli DS bez peleryny i bez Cloth:
    - tkanina siedziała w ciele: płaty z ramion przewiązane w V2 do ud i łydek;
    - stara skorupa peleryny była dociągnięta do kapsuł nóg (ciemne „kapsuły”);
    - przy kostkach leżały płachty, a do tego boczne płaty i kolec przy bucie.
  - **Ciało v4** (`tools/blender/u09_ds_cape.py --cape-v4 1`):
    - audyt klas ścian w `.local/u09/ds_rig_v4/body_audit_v4.json`; usunięte ok. 40 tys. ścian;
    - stopy, dłonie, głowa i nakolanniki chronione;
    - tył nóg i pasa zrekonstruowany lokalnie.
  - **Peleryna V4:**
    - nowa siatka z własnym UV i proceduralną tkaniną;
    - wagi tylko Spine2 i łańcuchy;
    - Unity Cloth (`CapeClothRig`: kapsuły tułowia dopasowane do spoczynkowej peleryny, pas przypięcia w poprawnej przestrzeni).
  - **Prefaby:** `PF_U09_DeathSovereign_v4_Rig`, `_v4`, `_v4_ClothB`, `_v4_Anim` (`AC_U09_DS_V2`).
  - **Bieg:** Pro Magic „Standing Run Forward”, pochylenie 17,7° zamiast 30,1°.
  - **Dowody:** `reports/U09/unity/ds_mesh_fix/`
    - testy A/B/C+D przed i po (3 kamery z bliska);
    - `CMP_*_before_after.mp4`;
    - `BOARD_before_after_v3_v4.png`;
    - audyt Blendera.
  - **Narzędzia:** `tools/unity/u09/U09DSDiag.cs` (`Stage`/`RecordV`), `encode_reel.py`, `tools/blender/u09_ds_body_render.py`.
  - **Standard globalny:** `docs/CHARACTER_GEOMETRY_STANDARD.md` (wpis w AGENTS.md).
  - **Otwarte:**
    - odbiór artystyczny właściciela;
    - górny brzeg peleryny prosty;
    - kolor i krój peleryny proceduralne, bez konceptu;
    - brak klipu odkładania i podnoszenia miecza (przejście Rest 0,3 s);
    - przy śmierci miecz zostaje w dłoni;
    - dłonie: rig DS bez kości palców;
    - scena tronu i `BossIntroSequence` nadal na DS v2.
- **RESET pipeline'u postaci (decyzja właściciela 09.12.2026, `docs/DECISIONS.md`):**
  - Statusy: DS-BODY-V4 i DS-CAPE-V4 mają REJECT_ART. Animation Factory, Unity Cloth, miecz i kierunek konceptu zostają.
  - DS V4 jest w archiwum: fallback i porównanie, pliki i GUID nienaruszone.
  - **Character Factory V2:** etapy i narzędzia opisane w `docs/CHARACTER_GEOMETRY_STANDARD.md`.
- **Nowy DS (DSN v1), Character Factory V2, ART REVIEW REQUIRED:**
  - **Referencje:**
    - `tools/local_ai/u09_dsn_refs.py` na przewodniku pozy `tools/blender/u09_dsn_guide.py` (`--arms 20` = szersza poza A);
    - plansza `reports/U09/review/dsn/refs/`.
  - **Kandydaci:**
    - 12 kandydatów 3D (A–L), `tools/local_ai/u09_dsn_mesh.py`;
    - bramka `tools/blender/u09_geometry_gate.py` (spawanie szwów UV, automatyczne progi);
    - plansza `reports/U09/review/dsn/DSN_candidates_board.png`, werdykty w `reports/U09/intel/dsn/candidates.json`.
    - Wybrany kandydat: I (TRELLIS.2, ziarno 7).
  - **Rig `tools/blender/u09_dsn_rig.py`:**
    - 52 kości, w tym 30 kości palców, wagi geodezyjne, pionowy kręgosłup;
    - pozy ekstremalne: `tools/blender/u09_dsn_posetest.py`, dowody w `reports/U09/review/dsn/pose/`.
  - **Unity:**
    - builder `tools/unity/u09/U09DSN.cs` (kopia w AgentScripts): Import / Stage / Record / Compare / PaletteB / Arm / RecordSword;
    - assety w `Art/Characters/Unique/DeathSovereignN/` (tekstury 2K; 4K w `.local/u09/dsn/rig/DSN-I/_4k_*`);
    - prefaby `PF_U09_DSN_v1_Body` (bez wyposażenia), `_ArmedBase`, `_Armed` (miecz v2 + WeaponGrip + RootMotionPolicy).
  - **Chwyt miecza na nowym ciele:**
    - `U09DSAnimV2.BuildKeepCtrl`: solver chwytu bez przebudowy kontrolera `AC_U09_DS_V2`, bo DS V4 trzyma referencję do jego GUID;
    - raport `reports/U09/data/dsn_v1_grip.txt`.
  - **Dowody:** `reports/U09/review/dsn/`
    - `unity/DSN_v1_body_anim_no_equipment.mp4`;
    - `unity/sword_v1` (test z mieczem);
    - `compare/` (V4 kontra DSN, paleta A/B);
    - `cape/DSN_cape_concepts_board.png` (12 koncepcji peleryny, ID N0F…V1B).
  - **Ograniczenia (do oceny właściciela):**
    - mniej detalu niż V4, tył z jednego widoku;
    - rozciąganie pach w pozach powyżej ok. 110°;
    - palce rękawic częściowo zrośnięte;
    - krótki przedni płat.
  - **Czeka na właściciela:**
    - (1) ACCEPT_ART ciała DSN v1 albo kolejny przebieg referencji;
    - (2) paleta A lub B;
    - (3) wybór konceptu peleryny (ID z planszy). Siatkę Cloth peleryny buduje się dopiero po wyborze (ART-004).
- **Quality Gate Warrior/Mage (W TOKU, niezweryfikowane wizualnie):**
  - `tools/unity/u09/U09QualityGate.cs` (`BuildAll`) zbudował `PF_U09_QG_Warrior` (HeroTank, miecz i tarcza) i `PF_U09_QG_Mage` (HeroMage, kostur) oraz kontrolery `AC_U09_QG_{Warrior,Mage}`;
  - chód i bieg są wybierane według zmierzonej prędkości do przodu: Warrior 1,63/3,73 m/s, Mage 1,74/3,95 m/s;
  - rigi U08 nie mają kości palców, więc chwyt broni pochodzi z przybliżenia (oś dłoni). Wymaga sprawdzenia na arkuszu `.local/anim_work/qg_{Warrior,Mage}/states_00.png` i korekty;
  - rekwizyty U07 (EQUIP-U07 REJECT_ART) pełnią wyłącznie rolę TECHNICAL PLACEHOLDER;
  - nic z tego nie jest jeszcze zacommitowane w Unity (prefaby i kontrolery QG).
- **Następne kroki (P0):**
  1. DSN v1: decyzje właściciela (ciało, paleta, koncept peleryny). Następnie peleryna jako osobna siatka pod Cloth, test z peleryną, kompletna postać, scena tronu z głosem B PL/EN. DS V4 pozostaje w archiwum.
  2. Sprawdzić arkusze QG Warrior/Mage. Zastosować standard geometrii (testy A/B/C/D) do szaty Maga i tarczy Warriora. Poprawić sockety, nagrać rolki, zacommitować.
  3. Polish środowisk GD-ENV-001..004 (Gate PathPartial 0,75 m, oświetlenie tronu, otchłań mostu, ossuarium).
- **DS:** odbiór artystyczny należy do właściciela.
- **Legendy, moby i elity, ekwipunek modułowy, poprawki ras.** Nie ruszać WIP Dwarf/Troll (niezacommitowane pliki właściciela).
- **Głosy i dialogi PL/EN.**
- **Środowisko:**
  - relief i ornament bramy, emblematy GD3/GD4, klify;
  - Throne przed/po z v1 (`dae784f`);
  - połączony loch;
  - Gate: PathPartial 0,75 m.
- **Scenariusze wydajności (U09-PERF).**
- **Zamknięcie sprintu:**
  1. czysta scena → `tools/test-unity.ps1`;
  2. `python tools/cost_tracking/cost_report.py --current U09`;
  3. `python tools/report_intel.py U09 --all` (zdejmij `report_stage` INTERIM w `intel/summary.json`);
  4. sprawdzenie ZIP i zakładki w Mr. Mak;
  5. pełny HANDOFF;
  6. `session.py end claude`.

## Uwagi techniczne
- **Wideo Play Mode:** `tools/unity/u09/U09PlayVideo.cs`, ffmpeg z WinGet.
- **Ręczny `cam.Render` w Edit Mode:** wymaga `SkinnedMeshRenderer.forceMatrixRecalculationPerRender`.
- **Niezwiązane zmiany do pominięcia w commitach:** w drzewie zostają zmiany `M_U07_ARM_*.mat` (Unity auto `_MainTex`) i Troll `.mat`. Nie commitować ich.

---

# Handoff · U08 / ART OVERHAUL & VISUAL QUALITY RECOVERY · 09.12.2026

**Agent:** Claude Code (Opus 5.5).
**Baza Git:**
- `dcc0d0d` (koniec U07);
- checkpointy U08: `f142544`, `998a382`, `b884690`, `2f80ba7`, `059513a`, `ae02b88`;
- commit zamykający i stan zdalny: GIT_INFO.md w paczce ZIP.

**Status:** U08 ukończony w zakresie wykonawczym, do odbioru właściciela i GD.
- Wszystkie nowe modele i sceny mają status ART REVIEW REQUIRED. Żaden asset nie ma ACCEPT_ART; ten status nadaje tylko właściciel.
- Rzeczywiste decyzje właściciela z U08 są w docs/DECISIONS.md. Wybory z raportu to propozycje.

## Odbiór
- Raport: `reports/U08/index.html` (karta „U08”):
  - zrzuty Unity `media/H_*` (Wielka Sala), `media/R_*` (rotunda, krypta), `media/DS_*`, `media/L_*`, `media/A_*`;
  - rekwizyty `media/P_*`;
  - dubbing DS `audio/ds/`, głosy legend i ras `audio/voices/`.
- Paczka GD: `exports/review/DUNGEON_SOVEREIGN_U08_REVIEW.zip`.

## Wynik
- **U08A audyt:**
  - `docs/ART_PIPELINE_AUDIT_U08.md` i `docs/RACE_AUDIT_U08.md`;
  - kategorie produkcji UNIQUE_FIXED / CREATURE_VARIANTS / MODULAR_HERO;
  - ConflictSide;
  - zoom kamery do 180 m.
- **U08B/C Death Sovereign v1 (3,0 m):**
  - TRELLIS.2 (wybrany po benchmarku z Pixal3D);
  - ciało bez miecza (`tools/blender/u08_split_region.py`);
  - miecz jako osobny asset na sockecie (`u08_weapon_align.py`);
  - prefaby `PF_U08_DeathSovereign_v1` / `_Armed`.
  - Rig DS: NOT RUN.
- **U08B/G rekwizyty (10):** posąg 12 m, tron 9 m, brama 25 × 18 m (przejście + ruchome drzwi), filar 18 m, przęsło ściany 12 m, kolumna nawy 18 m, kosz z ogniem, sarkofag, ołtarz-relikwiarz, kryształ dusz.
  - Każdy powstał z osobnej referencji. Referencje drugiego zestawu właściciel zatwierdził roboczo do 3D, nie zatwierdził ich jakości.
  - Łańcuch: `tools/art/u08_prop_chain.sh`. Materiały URP: `tools/art/u08_tex_urp.py`.
- **U08D/I drużyna:** tank, healer, łotrzyk, mag, łowca, gwardia DS jako kompletne postacie.
  - Rig Humanoid przez `tools/blender/u08_autoskin.py` (`--keep-height --fit-legs`, mag `--skirt`); prefaby `PF_U08_Hero*_v1_Rig`.
  - Kontrolery ras U03F: HumanFemale (łotrzyk, mag), HumanMale (tank, łowca), DwarfFemale (healer), UndeadMale (gwardia).
- **HumanMale „prawa noga”:** to nie był błąd gry. Animator z `AC_U03F_HumanMale` gra klipy poprawnie. Zgięcie dawało tylko próbkowanie w edytorze (`AnimationMode.SampleAnimationClip` i surowy `PlayableGraph`).
  - Arkusze klipów (`AgentScripts/U08Anim.cs`) idą teraz ścieżką gry.
  - Zastępcze klipy UndeadMale zostały usunięte.
- **U08F/H/K sale:**
  - Wielka Sala: `Scenes/Dungeon/U08_Necropolis_HallTest.unity`, 36 × 60 m, sklepienie 24 m, przęsła ścian, produkcyjne kosze, drużyna w idle, NavMesh 43 m.
  - Rotunda rytualna (Ø 32 m) i krypta królewska (24 × 40 m): `U08_Necropolis_Rooms.unity`, NavMesh, 3 ścieżki PathComplete.
  - Sklepienia, kopuła i posadzki: BLOCKOUT.
- **U08J głos:**
  - Dubbing DS w profilu B: 80 EN + 80 PL × DRY / GAMEPLAY / CINEMATIC / POWER (`tools/local_ai/u08_ds_dub.py`). F0 w limicie 165 Hz dla 159/160; wyjątek DS2_SUMMON_02 PL ma 171,9 Hz.
  - 8 tożsamości legend i ras × calm/combat × EN/PL (`tools/local_ai/u08_voices.py`). Seed wybrany według niższej mediany F0.
  - Odsłuch NOT RUN.
- **U08L:**
  - testy PASS;
  - build gracza dev PASS;
  - wydajność w edytorze;
  - koszty;
  - GPU;
  - raport i paczka.
- **Koszty (PLN):**
  - hipotetyczna wartość tokenów U08: 157,88 PLN (cennik API, 38,59 USD, kurs NBP 4,0912);
  - faktyczny dodatkowy koszt API: 0 PLN;
  - wartość kumulatywna projektu: 1 146,26 PLN;
  - subskrypcje: NOT PROVIDED;
  - energia zadań GPU: 303 Wh.

## Polecenia U08
- Siatki: `"$TRELLIS_PY" tools/local_ai/u08_mesh.py run --id X --src png --faces N --tex T --tag t1` (przez gpu_guard) → `.local/u08/mesh/<ID>_t1`.
- Rekwizyt: `bash tools/art/u08_prop_chain.sh <MESH_ID_TAG> <Folder> <Name> <wysokość> [metal]`, następnie Unity `AgentScripts/U08Props.cs --entry U08Props.Build --args '["Folder","Name"]'`.
- Rig: `blender -b --python tools/blender/u08_autoskin.py -- <body SK.fbx> <hero SK.fbx> <out.fbx> --keep-height --fit-legs [--skirt]`, następnie `AgentScripts/U08Anim.cs --entry U08Anim.Rig --args '["Rola","x","CiałoKlipów"]'` oraz `U08Anim.Sheet`.
- Sceny: `AgentScripts/U08Hall.cs --entry U08Hall.Build`, `AgentScripts/U08Rooms.cs --entry U08Rooms.Build`, `U08Lineup.cs`. Wydajność: `U08Perf.cs`. Build: `U08Build.cs`.
- Głos:
  - `"$QWEN/.venv/Scripts/python.exe" -I tools/local_ai/u08_voices.py design`;
  - Chatterbox (`HF_HOME=$CB/hf HF_HUB_OFFLINE=1`) `u08_voices.py pick|pl|post`;
  - dubbing: `u08_ds_dub.py` (`DUB_TRIES=4` dla ponownych prób F0).
- Raport: `python tools/local_ai/u08_report.py && python tools/report.py reports/U08/report.json`.
- Pamięć: przed TTS wywołaj POST `127.0.0.1:8188/free` (ComfyUI). Reaper pamięci Claude Code zabija procesy w tle, gdy sesja jest bezczynna: utrzymuj sesję aktywną.

## Zmienione pliki
- **Narzędzia:**
  - `tools/blender/`: `u08_autoskin.py`, `u08_split_region.py`, `u08_weapon_align.py`;
  - `tools/art/`: `u08_prop_chain.sh`, `u08_tex_urp.py`, `u08_sheet.py`;
  - `tools/local_ai/`: `u08_mesh.py`, `u08_refs.py`, `u08_ds_dub.py`, `u08_voices.py`, `u08_report.py`.
- **Unity:**
  - `CharacterArtPostprocessor` (gałąź `Unique/**/*_Rig.fbx` → Humanoid) i `U08UniqueCharacterBuilder` (warianty rekwizytów);
  - prefaby i assety w `Art/Characters/Unique`, `Art/Environment/Monumental`, `Prefabs/Characters/Unique`, `Prefabs/Environment/Monumental`;
  - sceny `U08_*`.
- **Dane i dokumentacja:**
  - `art/manifest.json` (U08-DS-*, U08-ENV-*, U08-HERO-*: art_review_required);
  - ART, BACKLOG, DECISIONS, ART_PIPELINE_AUDIT_U08, RACE_AUDIT_U08, CHANGELOG.

## Testy (rzeczywiste, 09–10.12.2026)
- Checkpoint 18 (`tools/test-unity.ps1`, 10.12 02:00 UTC, czysta scena): edytor, kompilacja i konsola PASS; **EditMode 98/98**; **PlayMode 7/7**; 0 błędów konsoli.
- Nocna produkcja: import Meshy w Unity. Każdy Avatar Humanoid valid (wyniki w ledgerze). Nagrania Play Mode dla przywódców, stworów, drużyny i ciała DS. Odbiór artystyczny NOT RUN (właściciel).
- Raport: `python tools/report_intel.py U09 --all` → REVIEW.zip 40,4 MB (404 pliki) i _VIDEOS.zip 494 MB (29 plików). Obie paczki PASS (CRC, SHA-256, odnośniki).
- Checkpoint 14 (`tools/test-unity.ps1`, 18:57 UTC): edytor, kompilacja i konsola PASS; **EditMode 98/98**; **PlayMode 7/7**; 0 błędów konsoli.
- Wcześniej (U08): EditMode 97/97; PlayMode 5/5.
- Build gracza Windows dev, 2 sceny U08: Succeeded, 105 s, 699 MB, 0 błędów.
  - Uruchomienie 25 s: 801 MB, Player.log bez błędów.
  - Obrazu z buildu nie oceniano.
- Wydajność w edytorze (1080p, 120 klatek), `reports/U08/data/perf_editor.json`:

  | Widok | ms/klatkę | p95 |
  |---|---|---|
  | sala | 4,8 | 8,2 |
  | sala, widok strategiczny | 2,4 | — |
  | rotunda | 4,4 | — |
  | krypta | 4,5 | — |

  Brak LOD: sala ma 5,0 mln trójkątów, sale 6,7 mln.
- NavMesh: 4/4 ścieżki PathComplete.
- GPU (`reports/U08/data/resources_summary.json`):
  - 29 zadań, 0 równoległych;
  - szczyt VRAM 15,6 GB, maks. 74 °C;
  - min. wolny commit 8,7 GB.
  - Dwa przerwania kolejki przez reaper pamięci Claude Code. Blokadę zwolniłem po weryfikacji PID na polecenie właściciela.
- NOT RUN: odsłuch, film z rozgrywki, niezależny review, rig DS. BLOCKED: animacje docelowe.

## Znane problemy
- Klipy U03F to testowe animacje o małej amplitudzie.
- Szata maga: przy rąbku zostaje drobny pas rozciągnięcia.
- Pozycja spoczynkowa baz ras: szeroki rozstaw nóg. Poprawka (`u08_leg_fix.py`) czeka na bibliotekę animacji.
- Okrzyki bojowe głosów ras: bardzo wysokie F0 (troll 355–448 Hz, orczyca 466 Hz). DS2_SUMMON_02 PL: 171,9 Hz.
- Brak LOD; sklepienia, kopuła i posadzki to blockout; Wielka Sala jest ciemna przy ścianach.
- `U08_Necropolis_Rooms` nie ma kamery gracza. W buildzie scena 1 (sala) ma kamerę ostatniego ujęcia.

## Następne kroki
1. Decyzje z raportu U08 → DECISIONS:
   - DS-V1-MODEL;
   - ENV-U08-PROPS;
   - HALL-U08;
   - ROOMS-U08;
   - PARTY-U08;
   - VOICES-U08;
   - DS-DUB-B;
   - ANIM-SOURCE.
2. Po akceptacji kierunku sal:
   - moduły sklepienia, kopuły i posadzek;
   - LOD;
   - kolejne sale (most, dziedziniec).
3. Po pobraniu biblioteki CC0:
   - retarget na rigi Humanoid;
   - rig DS;
   - poprawka baz ras (U08E);
   - tarcza tanka;
   - MODULAR_HERO krok 2.

## Lokalne (poza Git)
- `reports/U08/unity/` i `reports/U08/review/` (PNG).
- `reports/U08/audio/raw/` i `audio/post/` (WAV i 640 MP3 dubbingu).
- `.local/u08/`: siatki, .blend, logi, build `.local/u08/build/`.
- Nie ruszane:
  - pliki krasnoluda U02: `Art/Characters/Bodies/Dwarf`, `PF_Body_Dwarf`, `Race_Dwarf`, `Body_Dwarf`;
  - `M_Troll.mat`, `M_Troll_RawAlbedo.mat`.

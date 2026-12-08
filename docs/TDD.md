# Technical design — proposed implementation boundaries

> **Od U00 (07.12.2026) silnikiem jest Unity 6 URP (D-012).** Sekcje o Godocie (S00–S01A) dokumentują archiwalny prototyp. Zasady architektury (deterministyczna symulacja, stabilne ID, dane oddzielone od UI, wersjonowane zapisy, moduły sim/world, combat, economy, campaign) obowiązują dalej i przenoszą się do C#.
## Dowód integracji S00 · 05.12.2026

Godot 4.7.2 Compatibility i Blender 5.3.0. Skrypt `tools/build-assets.ps1` eksportuje próbkę z osobnego procesu Blendera. W generatorze kolor trzeba zapisać w wejściu Base Color węzła Principled BSDF. Sam parametr podglądu materiału pozostawił domyślne RGB 0,8 w GLB.

`tools/test-godot.ps1` używa konsolowego pliku wykonywalnego Godota, gdy jest dostępny. Import i 120 iteracji smoke przeszły. Po imporcie `godot --path . --resolution 960x540 --audio-driver Dummy --script res://tools/godot/s00_capture.gd` zapisuje dwa obrazy do `reports/SPRINT-00/dowody/`. Render wymaga aktywnego sterownika graficznego. GLB ma cztery siatki, 432 trójkąty i materiał Slate. Jedna płyta zajmuje 0,96 × 0,96 m, grubość 0,20 m. Źródła Blendera, raporty i publikacja Workspace mają pliki .gdignore, aby Godot importował tylko właściwy model.

Godot 4 standard + GDScript. Scene tree for presentation, independent local sim model for world/combat. Stable IDs and typed data resources; pure deterministic seeded simulation where feasible, fixed tick, no model/network in runtime. Commands validated before mutation; events with timestamp/tick and source/target. No sprawling autoload singleton. Save schema version, atomic temp+replace, migration tests; persistent identity across runs. Data tables for races/classes/spec/talents/abilities/items/encounters, difficulty profiles and factions; separate tuning from logic. Original lore strings separate from stable IDs and mechanics. Two faction hostility relation matrices, lord ownership and temporary pact unit permissions; fortress route reuses encounter rules via sides/targets. Do not implement all schemas in S00.

Proposed modules: sim/world (population, matchmaking, reputation, rival AI), sim/combat (actors, target/role, statuses, threat, abilities), sim/economy (loot, demand, influence), sim/campaign (flags, branching graph, political events), data (resources + validation), scenes (level/units/UI), tests (headless unit/scenario), tools (asset generator, captures, reports). Each module testable alone; UI reads snapshots/events, no duplicated authority. Later multiplayer requires deterministic input/state validation and separate security design; no network now.

First slice acceptance: seeded run reproducible, 5 correct roles, tank threat/heal/DPS behaviors observable, player places defenders/trap, one boss skill can change, loot generated only once per win, hero equips upgrade and persists into next run, combat log and before/after evidence, no crash, no new paid calls. Separate art and playtest acceptance. Use real engine screenshot and user UAT, not only headless.

## S01 · struktura pierwszej komnaty
Scena startowa to scenes/room/first_room.tscn. Layout określa siatkę 9 × 9 z polami po 2 m, zajęte pola, wejście (4,8) i podejście do podestu (4,3). Moduły ścian leżą na krawędziach pól. Construction zapisuje krawędzie oraz historię budowy i usuwania. BFS sprawdza czterokierunkową osiągalność, uwzględniając skrzynie, paleniska i podstawę bossa. To warunek budowy prototypu. Ruch przyszłych jednostek pozostaje decyzją projektową.
Oddzielne skrypty odpowiadają za składanie modeli, sterowanie kamerą i polski HUD. Stan budowy żyje przez jedno uruchomienie. Próby: tools/godot/s01_logic.gd (headless), s01_review.gd (zdarzenia w renderowanym viewport), s01_performance.gd (20 s czasu rzeczywistego) i s01_film.gd (Movie Maker, 24 kl./s). Po imporcie uruchamia się je z --path . --script res://tools/godot/NAZWA.gd. Pomiar wykonano z --resolution 1920x1080 --disable-vsync --max-fps 240.

## S01A · kamera i architektura
strategy_camera.gd przechowuje cel ruchu, azymut, nachylenie i rozpiętość kadru. Te same parametry zasilają ortografię i perspektywę 38°. Ruch po podłożu wynika z bazy bieżącej kamery. architecture_visibility.gd zmienia skalę Y wyłącznie instancji graficznych. Moduły obrzeża mają normalną zewnętrzną. Dla konstrukcji wewnętrznych promień do sylwetki postaci jest sprawdzany w przestrzeni ściany. Budowa wskazuje wspólną płaszczyznę siatki, rozbiórka dodatkowo wybiera najbliższą renderowaną objętość postawionej ściany. Layout i Construction zachowują reguły S01.

Regresje sceny i wejścia uruchamia tools/godot/s01a_review.gd. Osobny s01_logic.gd przyjmuje DS_LOGIC_FILE, a s01_performance.gd przyjmuje DS_PERFORMANCE_FILE. Przy ponawianiu prób ustaw osobną ścieżkę w katalogu badanego sprintu, aby zachować wcześniejsze pomiary. Film generuje tools/godot/s01a_film.gd w trybie Godot Movie Maker. Domyślna konfiguracja renderera to Compatibility. Forward+ sprawdzono w osobnym procesie z flagą --rendering-method forward_plus.

## Modularne postacie i sprzęt · kontrakt do dalszego projektu
Stan docelowy ma łączyć trwały identyfikator bohatera z odrębnymi danymi rasy, indywidualnego wyglądu, klasy, roli i ekwipunku. Definicja przedmiotu opisuje użycie, statystyki, poziom i warunki klasy. Osobny identyfikator prezentacji wskazuje siatkę, materiał, wariant dopasowania, punkt mocowania oraz ewentualny efekt. Awans BiS zmienia przypisanie przedmiotu w slocie, zachowując twarz i tożsamość bohatera. To kontrakt koncepcyjny do późniejszej implementacji.

| Warstwa | Plan techniczny | Sprawdzenie przed późniejszą akceptacją modelu |
|---|---|---|
| Ciało i wygląd | Neutralna A-pose lub T-pose, wspólne osie i jednostki w obrębie rodziny anatomicznej. Głowa, włosy, zarost, ślady i paleta indywidualne. | Odsłonięte barki, łokcie, biodra i nadgarstki pozwalają sprawdzić proporcje oraz zakres deformacji. |
| Szkielet i ruch | Rodziny szkieletów z opisem kości, pozy spoczynkowej i osi. Współdzielone klipy oraz retargeting między kompatybilnymi proporcjami. | Sięgnięcie do uchwytu, praca tarczy, krok i głęboki przysiad dla każdej wspieranej sylwetki. |
| Pancerz | Robocze sloty Head, Shoulders, Chest, Hands, Wrists, Waist, Legs, Feet, Back. Wspólny projekt ma wariant siatki i wag dla konkretnej anatomii. Osłonięte strefy ciała można ukryć maską. | Zmiana elementu osobno, bez dziur przy sąsiednim slocie, test karku, dłoni, bioder i kolan pod obciążeniem. |
| Broń i osłona | Main Hand i Off Hand, niezależne modele, lokalny punkt chwytu, kierunek ostrza, punkty mocowania na dłoni, przedramieniu lub plecach. | Broń przechodzi między zgodnymi postaciami. Chwyt pasuje do dłoni, tarcza nie przecina twarzy. |
| Materiały i efekty | Osobne materiały i tekstury ciała, slotu i broni. Efekt klasy albo przedmiotu ma własne mocowanie i cykl życia. Biżuteria, amulety i talizmany mogą działać bez dodatkowej siatki. | Po zdjęciu przedmiotu znika jego efekt, twarz i skóra są nadal stabilne. |
| Dopasowanie | Każdy wariant określa rodzinę ciała, zakryte strefy i sąsiednie sloty. Pomiary testowe różnią się dla krępej, długokończynowej i masywnej sylwetki. | Skręty i pozycje krańcowe ujawniają przenikanie. Brak wersji dopasowanej jest ograniczeniem zasobu do rozstrzygnięcia. |

Po zatwierdzeniu 2D pierwsza próba techniczna powinna łączyć jedno ciało, dwa wymienne elementy i jedno mocowanie broni. Zakres wymaga osobnego zlecenia. W ART-004 powstają plansze i opis architektury.

## Unity · struktura projektu (U00/U01)
- Projekt: `Unity/DUNGEON SOVEREIGN`, Unity 6000.6.12f1, URP 17.6 (zasoby PC_RPAsset i Mobile_RPAsset przez Quality), Input System 1.20, com.unity.pipeline 1.0.1 (CLI), test-framework z zależności.
- Kod: `Assets/DungeonSovereign/Scripts/Runtime` (asmdef DungeonSovereign.Runtime), `Scripts/Editor` (DungeonSovereign.Editor), `Tests/EditMode`, `Tests/PlayMode`. Przestrzeń nazw `DungeonSovereign.*`.
- Dane: `RaceBaseDefinition` (ScriptableObject: raceId, assetId, wersja, wysokość, rodzina anatomii, poza spoczynkowa, prefab, flagi rigReady i ownerApproved). `EquipmentSlot` (Head, Shoulders, Chest, Hands, Wrists, Waist, Legs, Feet, Back, MainHand, OffHand), `AnatomyFamily` (Humanoid, Massive, Gaunt, Digitigrade), `RestPose`. `RaceBaseInstance` oznacza korzeń prefabu ciała. Ekwipunek będzie osobnym prefabem dopasowanym do rodziny anatomii, nigdy częścią siatki ciała.
- Import: `CharacterArtPostprocessor` dla `Assets/DungeonSovereign/Art/Characters/` (FBX bez kamer, świateł, animacji i materiałów; tangenty Mikk; tekstury _Normal jako normal map, _MetallicSmoothness liniowo). `RaceStagingBuilder` buduje materiały URP Lit (BaseMap, BumpMap, MetallicGlossMap, OcclusionMap), prefaby, definicje, scenę `Scenes/Staging/U01_RaceLineup.unity` i natywne ujęcia.
- Testy: 15 EditMode (URP, definicje, materiały, skala ±3%, pivot, budżet 40k trójkątów, sloty, build settings) i 1 PlayMode (scena ładuje się, 60 klatek, 4 ciała, kamera, brak nieoczekiwanych logów). Uruchamianie: `tools/test-unity.ps1`.
- Sterowanie agentem: `unity command --project-path "Unity/DUNGEON SOVEREIGN" <group> <cmd>`; pliki robocze `AgentScripts/` (ignorowane przez Git).
- Prywatność repozytorium: filtr Git `unity-cloud-ids` (tools/setup-git-filters.ps1) czyści organizationId i cloudProjectId przy stagingu; eksport FBX zastępuje lokalną ścieżkę neutralnym tokenem.

## Postacie · pipeline po U02-RECOVERY (D-013)
- `tools/blender/u02_character.py keep <key> <Key> <h> [--keep-tris N] [--nosym] [--debug]`: rig na siatce generatora (opcjonalna decymacja collapse z `delimit UV`), `skin_by_proxy` — heat diffusion (ARMATURE_AUTO) na wokselowym proxy (0,012·H/2,2), transfer `VGROUP_WEIGHTS` przez DATA_TRANSFER `POLYINTERP_NEAREST`, limit 4 wpływów i normalizacja. Bez prostowania ramion: poza spoczynkowa jak z generatora, kąt opuszczenia ramion w klipach liczony z pomiaru (`rest_drop_deg`). `--debug` trzyma wynik w `.local` (bez zapisu do Unity).
- Etap `body` (remesh + QuadriFlow + bake + `straighten_arms`) jest wycofany z produkcji; zostaje w kodzie wyłącznie do odtworzenia audytu.
- Landmarki: gałąź „bark z górnego obrysu” tylko dla opadu ramion > 20°; przekroje min. ±0,016 m i próg przerwy 0,03 m dla niskich sylwetek; zapasowa oś ramienia z centroidów pasm X, gdy SVD wskazuje w przód.
- Audyt: `tools/blender/u02_audit_render.py` (ortho, 3 słońca, EEVEE Standard, widoki i zbliżenia od wysokości modelu, statystyki trójkątów/UV/tekstur), `tools/local_ai/u02_audit_sheet.py`, `tools/blender/u02_clip_video.py` (sekwencje klipów → ffmpeg), `u02_deform_sheet.py --tex`.
- Paczki REVIEW obsługują identyfikatory `Uxx-NAZWA` (np. U02-RECOVERY).

## U03 · produkcja baz ras
- `tools/local_ai/u03_factory.py` (tile / ref / mesh; ComfyUI lokalnie), `u03_produce.py <base>` (keep + eksport Unity + maska skóry i tony + `u03_base.json`), `u03_skin.py`, `u03_qa.sh` (audyt matte + clay, klipy, wagi), `u03_qasheet.sh`, `u03_rerig_all.sh`, `tools/blender/u03_face_render.py`.
- Etap keep: `--face-variants` (5 blend shapes Face_* po transferze wag), `--hang-swing` (zwis ramion w klipach liczony jako obrót z rzeczywistego kierunku kości ramienia do wspólnego kierunku 64° — naprawia bazy z rękami wysuniętymi do przodu), opad spoczynkowy z kości (LeftArm→LeftHand), FBX w pozie spoczynkowej (reset pozy przed eksportem), mapy generatora bez re-bake (MetallicSmoothness: R=0, G=AO, A=1−roughness).
- Unity: `CharacterArtPostprocessor` (`Art/Characters/U03/` jako Humanoid z klipami; `_SkinMask` liniowo z alfą, `_Tone` sRGB bez mipmap), `U03RaceLabBuilder` (materiały M_<Key> i M_<Key>_Tone0–5, kontroler AC_U03_<Key> z własnych klipów bazy, prefab PF_U03_<Key>, scena `Scenes/Lab/U03_RaceLab.unity`), `RaceLab` (wybór bazy, kamera, klipy, poza T/A z bindpose, tony, warianty twarzy), testy `U03RaceBaseTests`. Ujęcia natywne: `AgentScripts/U03Capture.cs` (poza Git).

## U03F · pipeline F2
- `tools/local_ai/u03f_run.py build <base> <ref> --tag <T> [--only ...] [--cut "box;...;r:ridge"]`: etapy mesh (Pixal3D, odzysk zakończonego zadania ComfyUI), proj (`tools/blender/u03f_project.py`: maska, zrzut, dopasowanie IoU, bake 2048), clean (`tools/blender/u03f_clean.py`), topo (`tools/local_ai/u03f_topo.py`), keep (`u03_produce.py --art .local/u03f/stage/<tag>`), qa (audyt matte/clay, arkusz 20 paneli), anim (`tools/blender/u03f_anim.py` + `u03f_gif.py`). Checkpoint `f2_state.json` po etapie (pomiar RAM/VRAM co 2 s, `POST /free` ComfyUI); etap pomijany, gdy wyniki są nowsze od wejść. `promote <base> --tag` przenosi z `stage/` do `Art/Characters/U03F/<Key>` z archiwizacją poprzednich plików (GUID-y .meta zachowane) i `u03f_version.json` (approved=false).
- `tools/local_ai/u03f_refs.py pose` (obrót ramienia w 2D), `u03f_anatomy.py` (specyfikacje w `tools/local_ai/u03f_specs/`), `u03f_profile.py` (profil pleców), `u03f_detail.py` (miara hf), `u03f_report_media.py`, `u03f_videos.sh`.
- `tools/blender/u02_character.py`: `separate_hanging_hands` — geodezyjne etykiety (Dijkstra po krawędziach od rdzeni ramion, nóg i kręgosłupa) poniżej łokcia; wierzchołki ramienia zachowują tylko grupy łańcucha ramienia, reszta tylko pozostałe; raport `hanging_hand_separation`.
- Unity: generacja `U03RaceLabBuilder.U03F` (`Art/Characters/U03F`, prefaby `PF_U03F_<Key>`, kontrolery `AC_U03F_<Key>`, scena `Scenes/Lab/U03F_RaceLab.unity`, `BuildFinal()`).

## U03-ATLAS · Atlas, moduły, test animacji
**Atlas postaci**
- `U03AtlasBuilder.Build()` najpierw przebudowuje generację U03F (prefaby z modułami), potem tworzy scenę `Scenes/Lab/U03_CharacterAtlas.unity`.
  - W scenie są 24 sloty w kolejności ras. Każdy slot dostaje prefab U03F, a jeśli go nie ma, prefab U03; bez żadnego prefabu pojawia się znacznik `MISSING_<Key>`.
  - Linijki wysokości 0–3 m i etykiety gotowości pochodzą z `Assets/DungeonSovereign/Data/u03_atlas_status.json`, generowanego przez `tools/local_ai/u03_atlas_matrix.py`.
- `RaceLab`: `View(Front|Side|Back)`, `Zoom(Strategic|Tactical|Close|Face)` oraz pole `title`. Atlas ustawia `minDistance` 0,25, `minPitch` −10 i `groundClearance` 0,02, czyli bez sztucznego limitu zbliżenia.

**Moduły wyglądu**
- Ogon (`tools/blender/u03f_tail.py`): ogon wycięty z taurenki F2R3 jako osobna siatka z własnym UV. Ma armaturę TailRig z kośćmi Tail1–4 przypiętą do Hips, wagi liniowe wzdłuż osi, sprężynę testową w Blenderze i test przenikania parzystością promieni.
  - FBX: `Art/Characters/Parts/U03F/TailBullfolk/`. W Unity działa `TailSway` (Runtime, LateUpdate po Animatorze).
- Włosy (`tools/blender/u03f_hair.py`): irokez i warkocz brody jako proceduralne siatki pasm z teksturą pasm. Mocowanie na kość Head, eksport w przestrzeni bind ciała. FBX: `Art/Characters/Parts/U03F/TrollHair/`.
- `U03FAnimLabBuilder.AttachModules(key, model)` wstawia moduł do przestrzeni korzenia modelu i przepina go na kość z zachowaniem pozycji świata. Wywołanie jest w `U03RaceLabBuilder.Prefab` dla generacji U03F.

**Pomiary i test animacji**
- `tools/blender/u03f_faces.py`: przemieszczenie blend shapes Face_* w regionach głowy.
- `tools/blender/u03f_orc_anim.py`:
  - kości palców 5 × 3 na dłoń, z segmentacji siatki (kciuk jako wyspa przy niskim progu);
  - roll palców ustawiony na normalną dłoni; znak zgięcia wyznaczony z pozy spoczynkowej;
  - rig kontrolny z IK nóg (pole fit z pozy FK) i IK lewej ręki do chwytu na broni dwuręcznej;
  - 9 klipów zapiekanych do FK (`nla.bake`, visual keying); kości kontrolne usunięte przed eksportem;
  - broń skinowana do RightHand.
- Unity: `U03FAnimLabBuilder.Build()` tworzy prefab `PF_U03F_OrcMaleAnim`, kontroler z 9 stanami i scenę `Scenes/Lab/U03F_AnimLab.unity` z `AnimCompareLab` (PRZED/PO, zastępcze stany dla placeholderów, broń widoczna tylko w swoim ataku). `FingerReport()` raportuje mapowanie palców w Humanoid.
- Nagrania: `AgentScripts/U03FAnimRecord.cs` (poza Git, Play Mode, `FrameRecorder`) i ffmpeg.
- `tools/blender/fbx_scrub.py`: usuwa lokalne ścieżki z FBX modułów i testów.

**Naprawy importu postaci (U03-ATLAS)**
- `U03RaceLabBuilder.ZeroBlendShapes`: FBX z Blendera trafia do Unity z wagą 100 dla każdego shape key. Prefaby bazowe mają teraz wszystkie Face_* = 0 (twarz Standard). Test: `BasePrefabsShowTheStandardFace`.
- `U03RaceLabBuilder.FitSkinnedBounds`: `localBounds` każdego SkinnedMeshRenderer jest dopasowywane do siatki w pozie bind (w przestrzeni rootBone, zapas 25 % przekątnej). Test: `SkinnedBoundsContainTheBindPoseMesh`.
- Odświeżenie F2 baz U03: `u03f_run.py build <base> <ta sama referencja> --tag F2`, ocena przed/po, `promote` tylko przy realnej poprawie (`reports/U03-ATLAS/data/f2_refresh.json`).

## U04 · moduły lochów, kamera, katalog animacji
- Standard modułów (siatka 2 m, pivoty, kolizje, gniazda): docs/ENVIRONMENT.md. Runtime: `DungeonModule` + `DungeonGrid` (przyciąganie dla przyszłego budowania przez gracza), `WallCutaway` (moduły zasłaniające renderują tylko cień), `TorchFlicker`, `DungeonDemoHud`.
- Editor: `EnvironmentArtPostprocessor` (FBX krypty), `U04CryptBuilder.BuildKit()` (materiały, prefaby, kolizje, światła z gniazd) i `BuildDemo()` (scena z modułów, światło, post-processing, kamera). Warstwy 8 `DungeonFloor`, 9 `DungeonWall`.
- Cienie rzucają tylko koksowniki. Pomiar w U04: cienie wszystkich 52 świateł punktowych → 6,19 ms / 16,6 M tri w widoku bossa, po zmianie ok. 2,3 ms / 6,3 M tri (Editor Play Mode, RTX 5080).
- Animacje: `AnimationCatalog` (logiczny ruch → klip Humanoid, niezależny od rasy), `RaceAnimationProfile` (poprawki per rasa poza katalogiem), `AnimationLibraryPostprocessor` (biblioteki w `Art/Animation/Library/`, lokalnie poza Git do kontroli licencji), `U04AnimLibraryBuilder` (mapowanie nazw, `AC_Library`, próba na 6 rasach z pomiarem stóp, bioder i zasięgu ręki).
- Testy: `U04CryptTests` (kontrakt, wymiary, siatka, kolizje, ogr w przejściach, trasa drużyny, rekwizyty vs ściany, kamera), `U04AnimLibraryTests` (Ignored bez biblioteki).

## U05 · Dungeon Architect (budowa, synergie, progresja, wyprawa)
- Dane i logika bez UI: `Scripts/Runtime/Architect/` (namespace `DungeonSovereign.Architect`).
  - `ArchitectCore`: siatka 2 m, krawędzie, `GridMath` (EdgeCenter, EdgeYawFacingInto, Tangent).
  - `LayoutGeometry` (zajętość, `CanPlace`, przejścia), `ArchitectOps` (operacje zwracające `OpResult`, cofanie i ponawianie).
  - `SynergyEvaluator` (zasięg, limit 8, `Preview`), `ProgressionValidator` (osiągalność, cykle, wymagane węzły, nieistniejące odwołania), `ExpeditionRules` (Available, Complete, Cleared, blokady na warunkach).
  - `DungeonSave` (wersjonowany JSON).
- Katalog jako ScriptableObject: `Data/Architect/ArchitectCatalog.asset` (16 sal, 5 specjalizacji, 13 synergii, 14 jednostek, 4 bossów, 14 obiektów, 14 kultur). Budowany przez `U05ArchitectContent`.
- Widok: `ArchitectView.Build(layout, state)` składa loch z modułów U04 przez rejestr `ArchitectPrefabs` (klucze `Environment/Crypt/PF_U04_<ID>`, `VFX/PF_VFX_<ID>`).
  - Ściany na krawędziach bez połączenia; ruiny tylko w salach ≥ 4×4, bo gruz zapychał małe sale i blokował NavMesh.
  - Blokady: GATE, DOOR i tajna ściana. Każda ma NavMeshModifier (ignore) i przecinający NavMeshObstacle; `RefreshLocks` przełącza je w trakcie wyprawy.
- Nawigacja: pakiet `com.unity.ai.navigation` 2.0.17. Agent Humanoid: promień 0,25 m, wysokość 1,8, wspinanie 0,35. Zmiana zapisana w `ProjectSettings/NavMeshAreas.asset`, bo `NavMesh.CreateSettings` zmienia tylko kopię.
  - NavMeshSurface: PhysicsColliders, warstwy 8 | 9 | 1.
  - `PartyRunner`: wybiera najpierw węzły wymagane, potem najbliższe. Węzły wejścia zalicza od razu. Po otwarciu blokady ponawia ścieżkę do 3 s (opóźnienie carvingu).
- UI: `ArchitectController` (IMGUI, TECHNICAL PLACEHOLDER), tryby Preparation i Expedition. Scena `Scenes/Dungeon/U05_DungeonArchitect.unity` budowana przez `U05ArchitectScene.BuildScene()`.
- VFX: `U05VfxBuilder.Build()` tworzy 7 prefabów Shuriken z teksturami proceduralnymi i materiałami URP `Particles/Unlit`.
- Świat: `LegendaryCharacterDefinition`, `DomainDefinition`, `WorldState.roles`, `Relation`, `LordStanding` (`Scripts/Runtime/World/`). Dane: `U05LegendContent.Build()`.
- Testy:
  - `U05ArchitectTests`: 27 testów EditMode;
  - `U05ArchitectPlayTests`: 3 testy PlayMode (budowa narzędziami i wyprawa; drużyna w obu lochach).
- Narzędzia poza Git: `AgentScripts/U05Capture.cs` (ujęcia, plan, plansza VFX), `U05Shots.cs` (Play Mode), `U05Audit.cs` (zbliżenia twarzy i dłoni).

## U08 · kategorie produkcji postaci i pipeline jakości
- `CharacterProductionCategory { UniqueFixed, CreatureVariants, ModularHero }` jako dane postaci (ScriptableObject). UNIQUE_FIXED: jeden skinned mesh (+ osobne prefaby broni na socketach), warianty faz jako osobne prefaby/materiały. CREATURE_VARIANTS: prefab + lista wariantów. MODULAR_HERO: obecny system `CharacterInstance` / `EquipmentDefinition` / `AttachmentSockets` / zestawy, rozszerzany o skinned armour (weight transfer, maski ciała).
- Przynależność (`Affiliation`: Alliance-equivalent, Horde-equivalent, CryptLord, Independent) i rola (`King`, `Commander`, `Boss`, `Ally`…) są osobnymi polami tej samej tożsamości postaci.
- Pipeline 3D U08 (`tools/local_ai/u08_mesh.py`): zapis surowej siatki MASTER z TRELLIS.2 (przed remeshem), upsample 1536, wersja gameplayowa z budżetem per asset i atlasem 4096 dla bohaterów i UNIQUE_FIXED; mapy normal/AO pieczone z siatki MASTER. Mastery w `.local/u08/`, wersje gameplayowe jako FBX w `Assets/DungeonSovereign/Art/`.

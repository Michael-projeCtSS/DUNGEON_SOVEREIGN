# Handoff · U03-ATLAS / 24 bazy, moduły, test animacji · 08.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `6254812` (main = origin/main na starcie). Dokładny hash commita U03-ATLAS i stan zdalny: GIT_INFO.md w paczce ZIP. **Status:** do odbioru właściciela i GD. 23 z 24 baz w Unity, wilkołaczka BLOCKED. Wszystkie statusy to ocena wykonawcy (approved=false). Klipy mają status TECHNICAL PLACEHOLDER. Właściciel ani GD niczego jeszcze nie zatwierdzili.

## Odbiór
- Raport: `reports/U03-ATLAS/index.html` (karta „U03 ATLAS” w Mr. Mak).
- Paczka GD: `exports/review/CHARACTER_ATLAS_REVIEW.zip`, kopia ZIP wygenerowanego przez eksporter. Zawiera prywatne porównanie z U01.
- Unity:
  - `Scenes/Lab/U03_CharacterAtlas.unity`: Play → panel z widokami Przód/Bok/Tył, zoomem Strateg./Taktycz./Blisko/Twarz, klipami, tonami i twarzami;
  - `Scenes/Lab/U03F_AnimLab.unity`: ork PRZED/PO, 9 klipów.

## Wynik
- Bazy F2 (U03F):
  - nowe w tym etapie: wilkołak M, ogr, ogrzyca;
  - odświeżone na tych samych referencjach U03: człowiek M/K, orczyca, nieumarły M/K, krasnoludka, gnom M/K;
  - wysokie elfy zostają w wersji U03, bo próba F2 nie była lepsza.
- Macierz 24 × 8: `reports/U03-ATLAS/data/matrix.json`. Gotowość: 6 PASS / 17 REVISE / 1 BLOCKED.
- Naprawy importu (dotyczą wszystkich baz U03/U03F):
  - Unity importował 5 wariantów twarzy z wagą 100, stąd „pudełkowe” usta na zrzutach U03 i U03F. Builder zeruje teraz wagi.
  - Granice SkinnedMeshRenderer były za małe, co powodowało odcinanie z bliska. Builder dopasowuje je do pozy bind.
  - Oba testy są w `U03AtlasTests`.
- Moduły:
  - ogon bykoluda: Tail1–4 na Hips, przenikanie ≤ 2,7 %;
  - irokez i broda trolla: kość Head, 0 %.
- Warianty twarzy: kształty lokalne, ale za słabe (REVISE).
- Test animacji orka:
  - 30 kości palców w Humanoid, IK, 9 klipów;
  - nagrania PRZED/PO z kamery bliskiej i 2.5D;
  - audyt metod i licencji: `docs/ANIMATION_AUDIT.md`.

## Zmienione pliki
- Narzędzia:
  - `tools/blender/u03f_tail.py`, `u03f_hair.py`, `u03f_faces.py`, `u03f_orc_anim.py`, `fbx_scrub.py`;
  - `tools/local_ai/u03_atlas_matrix.py`, `u03_atlas_report.py`, `u03_atlas_report_json.py`;
  - wcześniejsze poprawki w `u03f_run.py`, `u03f_refs.py` i `u02_character.py`.
- Unity, kod:
  - `U03AtlasBuilder.cs`, `U03FAnimLabBuilder.cs`;
  - `U03RaceLabBuilder.cs` (ZeroBlendShapes, FitSkinnedBounds, moduły);
  - `RaceLab.cs` (widoki, zoom), `AnimCompareLab.cs`, `TailSway.cs`, `U03AtlasTests.cs`, `Data/u03_atlas_status.json`.
- Unity, zasoby:
  - `Art/Characters/U03F/<10 nowych baz>`, `Art/Characters/U03F/OrcMaleAnim`;
  - `Art/Characters/Parts/U03F/{TailBullfolk,TrollHair}`;
  - prefaby i kontrolery U03, U03F i U03F_OrcMaleAnim (przebudowane);
  - sceny `U03_CharacterAtlas`, `U03F_AnimLab`, `U03_RaceLab`, `U03F_RaceLab`, `EditorBuildSettings.asset`.
- Raport: `reports/U03-ATLAS/*`.
- Dokumentacja: ANIMATION_AUDIT (nowy), BACKLOG, ART, TDD, DECISIONS (decyzje GD U03F), CHANGELOG, `art/manifest.json` (+13), `.gitignore`.

## Testy (rzeczywiste, 08.12.2026)
- `tools/test-unity.ps1` (12:51 UTC):
  - edytor PASS, kompilacja PASS, konsola 0 błędów;
  - **EditMode 31/31 PASS**, w tym 5 testów U03AtlasTests: 24 sloty, twarz Standard, granice siatek, ogon na 4 kościach, 9 klipów i 30 kości palców;
  - **PlayMode 2/2 PASS**.
- Pomiary w Blenderze: przenikanie ogona i włosów, przemieszczenie wariantów twarzy, zgięcie palców, przesunięcie stóp.
- Zrzuty natywne Unity: 23 bazy × 7 widoków, tony, lineup. Nagrania mp4: 2.
- NOT RUN: ocena człowieka, niezależny review, LOD, build, palce dla baz innych niż ork, digitigrade.

## Lokalne (poza Git)
- `.local/u03f/`: qa, modules (tail, hair, faces), anim/orc_m, unity (klatki nagrań), archive.
- `.local/u03atlas/`: unity = zrzuty po naprawie, unity_before = zrzuty z błędem wag.
- `.local/u03/bases/<base>/F2/`.
- `reports/U03-ATLAS/private/` (ignorowane).
- Nietknięte i niezacommitowane: `M_Troll.mat`, `M_Troll_RawAlbedo.mat`, folder `Art/Characters/Bodies/Dwarf`, `PF_Body_Dwarf.prefab`, `Race_Dwarf.asset`, `Body_Dwarf.asset`. Ich usunięcie czeka na decyzję właściciela.

## Otwarte decyzje i następne kroki
Grupy decyzji w raporcie: ATLAS-BASES, ANIM-METHOD, WEREWOLF-F, MODULES.
1. Zapisać decyzje właściciela i GD w docs/DECISIONS.md.
2. Poprawić bazy REVISE według macierzy (ogry, wysokie elfy, krasnolud M, gobliny, mroczne elfy). Dodać palce wszystkim bazom po akceptacji metody animacji.
3. U04 (modularne lochy): zakres przygotowany w BACKLOG. Start wyłącznie po decyzji, sprint NIE został rozpoczęty.

## Wcześniejszy stan (U03F)

### U03F / bazy F2: trolle i taureni · 08.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `bfd7ede` (main = origin/main na starcie). Dokładny hash commita U03F i stan zdalny: GIT_INFO.md w paczce ZIP. **Status:** do odbioru właściciela. 4 z 4 baz F2 w Unity, approved=false. Statusy to ocena wykonawcy; nic nie jest zatwierdzone przez właściciela ani GD.

## Odbiór
Raport `reports/U03F/index.html` (karta „U03F” w Mr. Mak). Paczka GD: `exports/review/DUNGEON_SOVEREIGN_U03_FINAL_REVIEW.zip` (kopia pliku `DUNGEON_SOVEREIGN_U03F_REVIEW.zip` wygenerowanego przez eksporter; zawiera prywatne referencje i edycje anatomii). Unity: scena `Assets/DungeonSovereign/Scenes/Lab/U03F_RaceLab.unity` (nowe bazy obok starych U03).

## Wynik
- Troll M F2R2, trollica F2R2, tauren M F2R2, taurenka F2R3 w `Art/Characters/U03F/<Key>` (+ wilkołak M E_proj jako dowód metody). Poprzednie wersje: `.local/u03f/archive/<Key>/`.
- Pipeline: plansza właściciela → `u03f_refs.py pose` (ramiona odsunięte w 2D z oryginalnych pikseli) → `u03f_anatomy.py` (2 palce u stóp trolli, łuki pach) → `u03f_run.py build` (Pixal3D 30k, rzutowanie + bake 2048, clean, topo, keep, qa, anim; checkpoint `f2_state.json`) → `promote`.
- Detal całej postaci 2,04–2,41 (U03 0,97–1,24, U01 ork 2,63). Topologia 4/4 PASS.
- Osobny backlog: włosy taurenki w bazie, ogon taurenów bez kości, resztki tekstury grzebienia trollicy, plama przepaski trolla M, brak szkieletu digitigrade.

## Zmienione pliki
`tools/blender/u02_character.py` (separate_hanging_hands), `tools/blender/u03f_*` (project, clean, anim), `tools/local_ai/u03f_*` (run, refs, anatomy, topo, profile, detail, fit, gif, report_media, videos, specs), `u03_produce.py`, `u03_qa.sh`, `u03_qasheet.sh`; Unity: `CharacterArtPostprocessor.cs` (U03FBodies), `U03RaceLabBuilder.cs` (generacja U03F), `U02CharacterBuilder.cs` (jeden LODGroup), prefaby U02 Bodies (usunięty importowany LODGroup), `AC_DS_Humanoid_Test.controller` (przebudowa), `Art/Characters/U03F`, `Prefabs/Characters/U03F`, `Animation/U03F`, `Scenes/Lab/U03F_RaceLab.unity`, `EditorBuildSettings.asset`; `reports/U03F/*`; docs: DECISIONS, BACKLOG, ART, TDD, CHANGELOG; `art/manifest.json`; `.gitignore`.

## Testy (rzeczywiste, 08.12.2026)
`tools/test-unity.ps1`: edytor PASS, kompilacja PASS, EditMode 26/26 PASS, **PlayMode 2/2 PASS** (błąd LODGroup U02 naprawiony w builderze, test bez zmian), konsola 0 błędów. Topologia 4/4 PASS, rig/klipy/QA 4/4, nagrania 4 × mp4, ujęcia natywne Unity i lineup — przejrzane ręcznie. NOT RUN: ocena człowieka, niezależny review, LOD, fryzury i ubiór jako moduły, digitigrade, build.

## Lokalne (poza Git)
`.local/u03f/` (refs, stage, qa, qa_f1, video, unity, archive), `.local/u03/bases/<base>/<tag>/` (raw.glb, input.png, rig .blend, f2_state.json, topo.json). `reports/U03F/private/` (ignorowane). Niezacommitowane i nietknięte: `Art/Characters/Bodies/Troll/M_Troll.mat` (zmiana sprzed U03), `M_Troll_RawAlbedo.mat` (przypisanie tekstury przez przebudowę U02 — poza zakresem), folder `Art/Characters/Bodies/Dwarf`. **Uwaga:** `U02CharacterBuilder.BuildBodies()` utworzył z folderu Dwarf nowe pliki `Prefabs/Characters/Bodies/PF_Body_Dwarf.prefab`, `Data/Races/Race_Dwarf.asset`, `Data/Characters/Bodies/Body_Dwarf.asset` (+ .meta). Nie są w Git; usunięcie czeka na decyzję właściciela.

## Otwarte decyzje i następne kroki
Grupy w raporcie: U03F-F2, U03F-TAIL, U03F-NEXT.
1. Zapis decyzji właściciela do docs/DECISIONS.md.
2. Pozostałe bazy P0: wilkołaczka, wilkołak, ogrzyca, ogr tym samym pipeline (jedna postać naraz).
3. Po akceptacji modelu: fryzura, zarost, przepaska i ogon jako moduły.

## Wcześniejszy stan (U03)

### U03 / neutralne bazy ras V2 · 08.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `0f0248b` (main = origin/main na starcie). Dokładny hash commita U03 i stan zdalny: GIT_INFO.md w paczce ZIP. **Status:** do odbioru właściciela. 22 z 24 baz w Unity, 2 BLOCKED_REFERENCE. Wszystkie statusy to ocena wykonawcy; nic nie jest zatwierdzone przez właściciela ani GD.

## Odbiór
Raport `reports/U03/index.html` (karta „U03” w Mr. Mak). Paczka GD: `exports/review/DUNGEON_SOVEREIGN_U03_REVIEW.zip` (zawiera też prywatne porównania wejść z modelami i kandydatów referencji BLOCKED). Unity: `Unity/DUNGEON SOVEREIGN`, scena `Assets/DungeonSovereign/Scenes/Lab/U03_RaceLab.unity` (Play → panel: baza, kamera bliska, klipy, poza T/A, tony, warianty twarzy, obrót).

## Wynik
- Metoda referencji: wycinek figury z `01_RASY/<rasa>/01_T_pose_pair_CONCEPT_ONLY.png` (bez tekstu i emblematów) → BiRefNet → szare tło → FLUX Schnell img2img 0,80 (wilkołak 0,85, minotaur 0,86) → Pixal3D 30k/1024 → keep (bez remeshu, re-bake, prostowania ramion) → Unity.
- Macierz 24 baz: 8 PASS (wykonawca), 14 REVISE, 2 BLOCKED (wilkołaczka, ogrzyca). Szczegóły i uwagi: `reports/U03/data/bases.json`.
- Główna luka: tekstura twarzy z bliska miększa niż w U01. Wady generatora (włosy, pięści, czarne dłonie, artefakty) wymagają nowej referencji/generacji, nie retuszu.
- Rig: naprawiony zwis ramion dla baz z rękami wysuniętymi do przodu (`--hang-swing`, 2. próba po nowej diagnozie). Zostaje łuk przedramienia w Attack (orczyca, trolle, wilkołak, goblin M) i barki orka M.

## Zmienione pliki
`tools/blender/u02_character.py` (face_variants, hang-swing, opad z kości, eksport pozy spoczynkowej, mapy generatora), `tools/blender/u02_audit_render.py` (--matte), `tools/blender/u03_face_render.py`, `tools/local_ai/u03_*` (factory, produce, skin, qa, qasheet, rerig_all, videos, report_media, report_json, sheet), Unity: `CharacterArtPostprocessor.cs`, `U03RaceLabBuilder.cs`, `RaceLab.cs`, `U03RaceBaseTests.cs`, `Art/Characters/U03/*` (22 bazy), `Prefabs/Characters/U03`, `Animation/U03`, `Scenes/Lab/U03_RaceLab.unity`, `EditorBuildSettings.asset`; `reports/U03/*`; docs: DECISIONS, BACKLOG, ART, TDD, CHANGELOG; `art/manifest.json`; `.gitignore`.

## Testy (rzeczywiste, 08.12.2026)
`tools/test-unity.ps1`: edytor PASS, kompilacja PASS, EditMode 26/26 PASS (w tym 5 × U03RaceBaseTests), PlayMode 1/2 FAIL — `U02CharacterLabPlayTests` (ostrzeżenie o dwóch LODGroup na orku U02; U02 zamrożony, błąd sprzed U03), konsola 0 błędów. Rendery QA 22 baz, arkusze deformacji, 5 nagrań mp4, ujęcia natywne Unity — PASS jako dowody. NOT RUN: ocena człowieka, niezależny review, LOD, fryzury, oddzielny ubiór, kości digitigrade/kopyt, build.

## Lokalne (poza Git)
`.local/u03/` — refs (118 obrazów referencji, w tym odrzucone), bases (raw.glb, input.png, rig .blend, keep.json), qa, unity, video. `reports/U03/private/` (ignorowane). W kopii roboczej pozostają nietknięte cudze/wcześniejsze zmiany: `Art/Characters/Bodies/Troll/M_Troll.mat` (zmiana sprzed U03, niezacommitowana) i nieudany folder `Art/Characters/Bodies/Dwarf` (decyzja właściciela).

## Otwarte decyzje i następne kroki
Grupy w raporcie: U03-BASES, U03-FACES, U03-BLOCKED.
1. Zapis decyzji właściciela do docs/DECISIONS.md.
2. Następna baza do poprawki: **high_elf_f** (nowa generacja bez włosów), potem **troll_m / troll_f** (rozdzielone palce).
3. Po akceptacji LOD0 jednej bazy: fryzura i zarost jako osobne siatki + test z hełmem; potem LOD.

## Wcześniejszy stan (U02-RECOVERY)

### U02-RECOVERY / audyt regresu jakości postaci · 07.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `6feeb17` (main = origin/main przed checkpointem). Dokładny hash checkpointu i stan zdalny: GIT_INFO.md w paczce ZIP. **Status:** kierunek techniczny zatwierdzony przez GD (D-013); **stop na GATE 1** — czekamy na referencje produkcyjne neutralnych ras od GD. Nie generować referencji przez FLUX. Nie zaczynać masowej produkcji.

## Odbiór
Raport `reports/U02-RECOVERY/index.html` (karta „U02-RECOVERY” w Mr. Mak). Paczka GD: `exports/review/DUNGEON_SOVEREIGN_U02-RECOVERY_REVIEW.zip` (rendery porównawcze, nagrania animowanego orka U01, notatki audytu, prywatne porównanie referencji tylko w ZIP). Notatki: `reports/U02-RECOVERY/AUDIT_NOTES.md`.

## Wynik audytu
Przyczyną regresu był etap obróbki U02: remesh wokselowy + QuadriFlow 9k + wygładzanie (twarz, dłonie, mięśnie zatarte; przy tym samym budżecie 16,5k zwykła decymacja zachowuje formę), geometryczne prostowanie ramion o 69° (barki jak rura), słaba neutralna referencja FLUX (czerwone dłonie/stopy, fałszywy podpis) oraz ponowny bake na 384 wyspy UV. Generator Pixal3D, budżet trójkątów i import Unity nie są przyczyną. Test: ork U01 z szkieletem bez upraszczania (etap `keep`, wagi przez proxy) zachowuje detal w Idle/Walk/Run/Attack/Cast/Hit/Death.

## Zmienione pliki (ta iteracja)
`tools/blender/u02_character.py` (etap keep, skin_by_proxy, poprawki landmarków), `u02_audit_render.py`, `u02_clip_video.py`, `u02_deform_sheet.py` (--tex), `tools/local_ai/u02_audit_sheet.py`, `tools/export-review.py` i `tools/publish-workspace.py` (identyfikatory Uxx-NAZWA), `.gitignore` (`reports/U02-RECOVERY/private/`), `reports/U02-RECOVERY/*`, docs: DECISIONS (U02, STOP, D-013), ART, TDD, BACKLOG, CHANGELOG. Checkpoint obejmuje też całą wcześniej niezacommitowaną pracę U02 (Unity: Character Lab, Lineup, ciała, części, przedmioty, animacje, testy; skrypty u02_*; reports/U02) — zachowana jako materiał roboczy odrzucony jakościowo.

## Testy (rzeczywiste)
Rendery etapów w identycznych warunkach PASS (Blender 5.3 EEVEE, ortho, 3 światła). Test szkieletu U01 PASS (test, nie asset). Nagrania 3 × 305 klatek PASS. Unity EditMode: wszystkie PASS 07.12.2026 przed audytem (bez zmian kodu Unity w tej iteracji). NOT RUN: PlayMode i `tools/test-unity.ps1` w tej iteracji, build, ocena człowieka.

## Lokalne (poza Git)
`.local/u02/recovery/` (stages, sheets, deform, video), `.local/u02/races/poc_u01_orc/` (rig testowy), surowe GLB i rigi wszystkich ras U02, nieudane próby (`troll_t5_failed`, `dwarf_t6_failed`, `dwarf_t7_landmarks_failed`). W kopii roboczej Unity pozostaje niezacommitowany folder `Art/Characters/Bodies/Dwarf` (nieudany krasnolud t7, bez prefabu) — nie usunięto zgodnie z poleceniem; właściciel decyduje o jego losie. Scena wszystkich postaci obok siebie: `Assets/DungeonSovereign/Scenes/Lab/U02_Lineup.unity` (modele U02 odrzucone, U01 dla porównania).

## Otwarte decyzje i następne kroki
Decyzje w raporcie: U02R-POC-U01 (rola testowego orka U01), U02R-AUTORIG (ocena lokalnego auto-riggingu przed instalacją).
1. GATE 1: referencje GD → akceptacja właściciela.
2. GATE 2: jeden ork z Pixal3D w nowym pipeline, ocena w warunkach audytu (`u02_audit_render.py`).
3. GATE 3–4: `keep` + korekta wag barków + nagrania; dopiero potem modularne części, kamera, wydajność i LOD.

## Wcześniejszy stan (U00 + U01)


**Agent:** Claude Code (Opus 5.5). **Baza Git:** `2b53485` (main = origin/main na starcie). Commit U01 zawiera ten handoff; dokładny hash i stan zdalny podaje GIT_INFO.md w paczce ZIP. **Status:** do odbioru właściciela. Godot to archiwum (D-012).

## Odbiór
W Mr. Mak otwórz **U01 · Studio Unity i pierwsze bazy ras** albo `reports/U01/index.html`. Paczka dla Game Directora: `exports/review/DUNGEON_SOVEREIGN_U01_REVIEW.zip`. W Unity otwórz `Unity/DUNGEON SOVEREIGN`, scena `Assets/DungeonSovereign/Scenes/Staging/U01_RaceLineup.unity`. Porównania z prywatnymi referencjami: `reports/U01/private/` (poza Git, w paczce ZIP).

## Wykonane
- Preflight: Unity CLI PASS, Blender MCP PASS, ComfyUI 0.47 PASS, Asset Factory doctor PASS, launcher PASS statycznie (parsowanie + test Pipeline), pipeline Blender → Unity PASS. Unity MCP: wpis użytkownika wskazywał `Unity\` — poprawiono na `Unity\DUNGEON SOVEREIGN`, handshake 44 narzędzia; lista w kliencie odświeża się po restarcie Claude Code.
- Godot MCP wyłączony w `.mcp.json`, `.claude/settings.local.json`, `.codex/config.toml`; kopie w `.local/mcp-disabled/`.
- Unity: `Assets/DungeonSovereign/` (Runtime: RaceBaseDefinition, RaceBaseInstance, EquipmentSlot/AnatomyFamily/RestPose; Editor: CharacterArtPostprocessor, RaceStagingBuilder; Tests: 15 EditMode + 1 PlayMode). 4 FBX + tekstury, materiały URP Lit, prefaby PF_Race_*_Base, Race_*.asset, scena staging w Build Settings.
- Generacja lokalna, 0 zł: Pixal3D 4 × (44,0 / 26,0 / 19,7 / 25,7 s), FLUX 31 wywołań, 203,6 s (23 wymagane + 4 kadry poziomów + 4 powtórki; 5 odrzuconych prób jawnie w raporcie). Skrypty: `tools/local_ai/u01_factory.py`, `u01_boards.py`, `u01_report_media.py`, `tools/blender/u01_race_bases.py`.
- Dokumentacja Unity: AGENTS, CLAUDE, README, GDD, TDD, ART, DECISIONS (D-012, U01), BACKLOG (U02), PRODUCTION, INTEGRATIONS, ASSET_FACTORY_QUICKSTART. Skill ds-unity-test (ds-godot-test oznaczony jako archiwum). `tools/test-unity.ps1`, `tools/setup-git-filters.ps1`, `.gitattributes`, `.gitignore` Unity. Eksport/publikacja raportów obsługuje Uxx.

## Testy (rzeczywiste)
`tools/test-unity.ps1`: editor, kompilacja C#, EditMode 15/15, PlayMode 1/1, konsola 0 błędów — PASS. Play Mode przez CLI: wejście/wyjście PASS, 300 klatek w 0,825 s w edytorze (~364 FPS, nie build). 15 natywnych renderów URP + Game View. NOT RUN: rigging, wagi, animacje, retopologia, niezależny review, ręczna obsługa karty w Mr. Mak, pełne uruchomienie launchera od zera.

## Ograniczenia baz ras
Siatka trójkątna 30k po remeshu (bez pętli pod deformację); włosy, zarost i przepaska zlane z ciałem; tył/bok rekonstruowane z jednego przodu; albedo ciemniejsze od referencji; człowiek i ork blisko T-pose, nieumarły z asymetrią nadgarstków, wilkołak A-pose ze zgiętymi łokciami. Żadna rasa nie jest gotowa do riggingu bez retopologii. Styl i tożsamość ras zachowane (ocena wykonawcy, nie właściciela).

## Prywatność i Git
Referencje ras, surowe GLB, .blend i PNG bezstratne w `.local/u01/` i `reports/U01/private/` (ignorowane). Filtr `unity-cloud-ids` czyści organizationId/cloudProjectId przy stagingu (kopia robocza bez zmian; po klonowaniu `tools/setup-git-filters.ps1`). FBX: lokalna ścieżka zastąpiona tokenem. Pliki Unity Library/Temp/csproj/AgentScripts ignorowane.

## Niezatwierdzone i następne kroki
Otwarte grupy: U01-RACE-HUMAN/ORC/UNDEAD/WEREWOLF, U01-BIOME, U01-DUNGEON-EXT, U01-DUNGEON-INT, U01-WORLD, U01-GEAR-LIGHT/MEDIUM/HEAVY/WEAPONS, U01-GEAR-PROGRESSION, U01-PUBLISH-REFS.
1. Właściciel wybiera w raporcie U01; następna sesja zapisuje jawne wybory w docs/DECISIONS.md.
2. U02 po decyzji: retopologia i rozdzielenie włosów/ubioru przyjętych ras, korekta pozy i albedo, szkielety rodzin anatomii, test deformacji w Unity.
3. Pierwsza próba modularna: jedno ciało + dwa sloty + mocowanie broni z wybranego zestawu.

## Wcześniejszy stan (Godot, archiwum)

### ART-005 / pojedynczy ork · 06.12.2026

Codex zakończył jedną próbę Pixal3D z przekazanego orc.png. Szczegóły lokalne w reports/ART-005-PILOT/REVIEW.md i report.json. Surowy GLB i Blender w .local/orc-pilot. Izolowany Godot w .local/orc-pilot/godot. Cztery zdjęcia przeszły kontrolę wizualną. 30 000 trójkątów, eksport 4296172 B, trzy tekstury 1024 × 1024, 46.579 s generacji, koszt 0 zł. PASS import Blender/Godot. FAIL ścisła T-pose i rozdzielenie części. NOT RUN rigging i animacje.

Właściciel zatwierdził tylko próbę orka. Zestaw DS_RACE_REFERENCE_PACK zastępuje wcześniejsze losowe referencje baz rasowych. Produkcja kolejnych ras wymaga decyzji. Priorytet werewolf i undead_dark. Zachować wilczy pysk, grzywę i digitigrade wilkołaka oraz wychudzoną, mroczną anatomię nieumarłego. Model bazowy orka zawiera zlane włosy, zarost i ubiór. Wymaga ręcznej korekty topologii i pozy przed dalszym etapem.

Paczka lokalna exports/review/ART-005_PILOT_REVIEW.zip zawiera REVIEW, wyniki i cztery natywne zdjęcia. Materiały wejściowe i pochodne zachowano lokalnie, ich prawa publicznej dystrybucji wymagają potwierdzenia. Baza Git przed pilotem 8c0662f. Zmienione pliki to skrypt pojedynczej generacji, kontrola Blendera, gitignore, decyzje, backlog i handoff. S01A zachowuje działającą scenę. Następny krok to ocena orka przez właściciela.

## Wcześniejszy stan

# Handoff · ART-005 / Kalibracja stylu

**Codex, 06.12.2026. Sześć koncepcji czeka na decyzję właściciela.** Game Director pozytywnie ocenił proces, raporty i architekturę postaci w ART-004. Grafika okazała się zbyt bliska przyziemnemu średniowiecznemu RPG. Punkt odniesienia atlasu to `44150ab78d9e1fd674656a817a7610cea64225ae`. Grywalną komnatę i kamerę zachowano na wersji S01A.

## Odbiór

W Mr. Mak otwórz **ART-005 · Kalibracja stylu**. Raport kanoniczny to `reports/ART-005/index.html`. Sześć bezstratnych obrazów jest w `reports/ART-005/concepts/`, zaś `baselines/` zawiera wyłącznie zestawienia i wycinki poprzednich plansz. W raporcie kliknij dowolny obraz, aby go powiększyć. Można wskazać całą planszę lub jej element, dopisać uwagę i przekazać JSON albo zaznaczony tekst do rozmowy.

Paczka dla Game Directora to `exports/review/ART-005_REVIEW.zip`. Po rozpakowaniu otwórz `index.html`. GIT_INFO.md wskazuje dokładny commit zamknięcia i porównanie ze zdalną gałęzią main przy eksporcie. [Repozytorium projektu](https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN)

## Wyniki

- 25 lokalnych wywołań 2D na FLUX.1 Schnell FP8, łącznie 293,054 s czasu serwera. Liczba obejmuje poprawki, fragmenty złożonego widoku lochu i diagnostykę. Sześć końcowych tematów. Koszt płatnych API 0 zł.
- **PASS** dla testu przy stałym seedzie. Przy ośmiu krokach i denoise 0,915 szkic pełny i zredukowany do 18 × 14 dały identyczne obrazy. Przy 0,74 utrzymanie szczegółu wejścia pozwoliło zachować rysunek twarzy oraz dłoni. W drugiej parze średnia bezwzględna różnica kanałów RGB wyniosła odpowiednio 24,025, 21,560 i 24,430 poziomu w skali 0–255.
- **PASS** dla sześciu par porównawczych, identyfikatorów, źródeł i zgodności pikseli twarzy Ruka w oknie 82 × 54 px. Występują różnice obrysu płyt między arkuszem a ubranym wojownikiem. Skała obrzeża i progi przejść na widoku strategicznym pozostają uproszczone.
- **PASS** dla importu i 120 klatek smoke istniejącej sceny Godota. Badanie nie obejmowało integracji nowych modeli ani testu rozgrywki przez człowieka.
- **PASS** dla galerii i decyzji w ramce Chrome oraz rozpakowanego HTML. Ręczna obsługa w natywnym oknie Mr. Mak pozostaje **NOT RUN**.
- **NOT RUN** dla Redux, ControlNet, USO, IP-Adapter i Klein. Sprawdzono rzeczywiste wagi i wejścia loaderów. Alternatywy z rozmiarami i wymaganiami opisano w `reports/ART-005/analiza.md`. Nie instalowano dodatkowych wag.

## Źródła i dalszy krok

Źródłami technicznymi są `tools/local_ai/art005_*.py`, receptury i wyniki w `reports/ART-005/generacje.json`, kontrola w `kontrola.json`, szablon raportu oraz `art/manifest.json`. Referencje właściciela i szkice robocze pozostają prywatne. ART-004 zachowuje poprzednie obrazy i swój oddzielny formularz.

1. Właściciel ocenia Ruka bez wyposażenia i w pancerzu, nieumarłego, regenta, komplet uzbrojenia oraz pięciokomnatowy kompleks. Dla MIX podaje identyfikatory oraz sposób połączenia.
2. Następna sesja zapisuje jawne wybory w docs/DECISIONS.md. Indywidualne referencje produkcyjne dotyczą wybranych składników. Osobnej zgody wymaga próba z nowymi wagami.
3. Bramka zatwierdzenia modelu po porównaniu w Godocie nadal obowiązuje. S02 pozostaje odłożony.

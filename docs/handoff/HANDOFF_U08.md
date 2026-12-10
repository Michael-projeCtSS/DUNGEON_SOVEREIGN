> Archiwum: handoff sprintu U08 (przeniesiony z HANDOFF.md 10.12.2026). Zadania tutaj są historyczne; bieżący stan: HANDOFF.md.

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

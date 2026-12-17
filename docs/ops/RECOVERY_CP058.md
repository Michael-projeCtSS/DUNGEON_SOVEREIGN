# U09-CP058 · RECOVERY & PROJECT CONTINUITY

Autor: Claude · 18.12.2026 · decyzja właściciela: priorytet CP058 = odzyskiwanie przed produkcją postaci.

## Zdarzenie
17.12.2026 około 21:58–22:00 czyszczenie dysku poza katalogiem `DUNGEON_SOVEREIGN` usunęło niezamierzenie katalogi obok niego w `PROJEKTY_AI`:

| Katalog | Rola | Stan po zdarzeniu |
|---|---|---|
| `DS_CF_U09` | klon Codexa (Character Factory) | został pusty szkielet `Unity/…/Library/PackageCache`, bez `.git` |
| `DS_AUDIO_FACTORY` | worktree Groka, gałąź `audio/factory-001` | brak, worktree `prunable` |
| `DS_OPS_CLEANUP` | worktree Groka, gałąź `ops/cleanup-001` | brak, worktree `prunable` |
| `DS_INTEGRATION` | worktree Claude, gałąź `integration/ops-cleanup-001` | brak, worktree `prunable` |
| `DS_LEGACY_ARCHIVE` | archiwum Legacy Purge CP052 | brak |
| `.ds_shared` | wspólna blokada GPU | pusty, odtworzony automatycznie |

Repozytorium główne nie ucierpiało: `git fsck` bez błędów, 2 paczki, bez śmieci.

## 1. Zabezpieczenie (wykonane przed jakąkolwiek zmianą)
Bez `git prune`, `git gc`, `git worktree prune` i bez operacji destrukcyjnych.
- Pełna kopia katalogu `.git` (2,8 GB), razem z metadanymi worktree, indeksami i reflogami.
- `git bundle --all` (2,7 GB, zweryfikowany) w `.local/recovery/cp058/`.
- Kopie danych zewnętrznych:
  - baza historii wątków Codexa i dziennik jego sesji;
  - baza Mirli;
  - 10 odzyskanych plików WAV.

## 2. Inwentarz źródeł
| Źródło | Wynik |
|---|---|
| Gałęzie lokalne | `main` = `origin/main`. `audio/factory-001` (36 commitów) i `ops/cleanup-001` istniały **tylko w lokalnym `.git`**, bez kopii na origin, i przetrwały. |
| origin | `codex/u09-cf-cp002…cp004`, `integration/ops-cleanup-001`, `main` |
| Indeksy worktree (`.git/worktrees/*/index`) | 0 zmian przygotowanych do commitu (staged) we wszystkich trzech. Wszystko, co było zindeksowane, jest w commitach. |
| stash, LFS | stash pusty; LFS nieużywany (0 plików) |
| Kosz Windows | brak tych katalogów |
| Mirli (`~/.mirli/sounds`, 272 WAV z 15–16.12) | oryginały renderów Groka |
| Dziennik i baza wątków Codexa | treść skryptów pisanych w klonie (14–16.12) |
| Release repo raportów (228 zasobów) | paczki REVIEW U09-CF-CP002…004: rendery i dokumenty, **bez modeli** |
| Blender GUI (otwarta sesja) | pusta scena startowa, nic do odzyskania |
| Historia lokalna Cursora | brak wpisów z tych katalogów |

## 3. Wynik: odzyskane · utracone · do odtworzenia

### Audio (Grok)
- **Odzyskane w git:** cała produkcja do AUDIO-CP058, w tym 875 plików audio, metadane, narzędzia i PROCESSED CP050/CP051. Gałąź `audio/factory-001` jest kompletna.
- **Odzyskane bit w bit:** 10 szkiców muzyki AUDIO-CP046 (`MUS_MENU/PREP/TRANS/STING_*_a1.wav`). Odnalezione w Mirli przez `mirli_sound_id`, SHA-256 zgodne z manifestem w 10/10 przypadków. Kopia w `.local/recovery/cp058/audio/`.
- **Do odtworzenia:** 19 miksów odsłuchowych `audio/factory/REVIEW/mixes` (CP032_*, CP039_ROOMS*, EXCERPT_A/B/C, MENU/PREP_VARIANTS). To pochodne źródeł z git i Mirli, budowane narzędziami w `audio/factory/tools`, które są w git.
- **Nie było czego tracić:** 510 linii głosu w kolejce `voice_queue_cp055.json`. Mają status `PENDING_PD007`, a handoff AUDIO-CP058 podaje `voice_audio: 0`, czyli nigdy ich nie wyrenderowano.
- **Utracone:** ewentualne niezacommitowane pliki Groka spoza manifestu. Bez stanu katalogu nie da się ich policzyć (NOT AVAILABLE).

### Codex (Character Factory)
- **Odzyskane w git:** CF-CP002…CP004 na origin. Zawierają kod, dokumenty i kontrakty (`CF_PORTRAIT_CP004`, `CF_SKILLS_CP004`), w tym skrypty CF-MERIDIAN (`cf_sunweave.py`, `CourtReview.cs`, `CourtMotion.cs`). Gałęzie nie zawierają żadnego pliku binarnego.
- **Odzyskane z dziennika sesji:** 47 plików (ostatnia zapisana treść), w tym niezacommitowany CF-CP005:
  - `TravelAnimation.cs`, `TravelAnimationTests.cs`;
  - `PartyReview.cs`, `cf_travel_metrics.py`;
  - `CF09FittingRoom.cs`, `MeshyFittingRoom.cs`, `cf_verify.py`.

  Pliki leżą w `.local/recovery/cp058/codex_reconstructed/`. 19 kolejnych plików było budowanych dynamicznie i nie ma pełnej treści w dzienniku (UNRESOLVED). Wersje z git są nowsze tam, gdzie istnieją.
- **Utracone (lokalne, bez kopii):**
  - modele i tekstury CF: CF-MERIDIAN `Art/CFMesh/Court` (włosy Sunweave, diadem, tęczówki), CF09 oczy i powieki orka i trolla, prefaby `Prefabs/Characters/Travel`;
  - pliki `.blend` w `.local/CF2…CF5`;
  - paczki `CODEX_CF00N_INTEGRATION_LOCAL.zip`.
- **Do odtworzenia przez Codexa:** skrypty są w git lub w odzysku, a wejścia istnieją w `main/.local`:
  - Meshy `heroes/rig/HERO-MAGE.fbx`, `leaders/rig/LDR-ORC.fbx`, `LDR-TROLL.fbx` i tekstury;
  - ID zadań Meshy w `meshy_ledger.jsonl` pozwalają na ponowne pobranie (download), bez generowania i bez kredytów, ale **za zgodą właściciela**.
- **Bez zmian:** pliki Codexa na `main` (Dwarf body, `AC_U09_QG_*`, `PF_U09_QG_*`, `U09_ModularGate_C`). Leżały w drzewie main i są zabezpieczone migawką.

### Archiwum Legacy CP052
- **Odzyskiwalne z git:** 644 z 674 plików (CP052-A 24, B 48, C 572). Każdy ma polecenie `git checkout <commit> -- <ścieżka>`, a obecność obiektu (blob) jest sprawdzona: 0 braków.
- **Do odtworzenia z lokalnych źródeł:** 30 plików lokalnych.
  - Borin RECON v1/v2: FBX w `.local/borin/recon1`, `.local/borin/r3_2.0`; prefaby z `U09BorinRecon`.
  - TANK-B-MOD: Meshy `HERO-TANK-B` przez `U09MOD.cs`.
  - 3 sceny laboratoryjne: tylko na żądanie.
- **Utracone:** oryginalne MANIFEST.json z SHA-256. Odtworzone manifesty (status `RECONSTRUCTED_AFTER_LOSS`) są w `docs/production/legacy_manifests/`.

### Worktree
Metadane wszystkich trzech worktree są nienaruszone w `.git/worktrees/`. Katalogi można odtworzyć bez utraty historii poleceniem `git worktree repair` lub ponownym `git worktree add`, ale **dopiero po decyzji właściciela**.

## 4. Zabezpieczenie na przyszłość
- **`tools/ops/workspaces.json`:** rejestr wszystkich workspace, archiwów i cennych plików ignorowanych przez git (`keep_ignored`).
- **`python tools/ops/workspace_guard.py check`:** wykrywa brakujące katalogi, worktree `prunable`, gałęzie bez kopii zdalnej, braki w archiwum i brak świeżej migawki (domyślnie 24 h).
- **`python tools/ops/workspace_guard.py snapshot [--dest D]`:** dla każdego workspace tworzy:
  - bundle commitów, których nie ma na żadnym zdalnym repozytorium;
  - zip plików niezacommitowanych i cennych plików ignorowanych;
  - `SNAPSHOT.json` z SHA-256.

  Domyślnie zapis trafia do `.local/backups` wewnątrz repo. `--dest` pozwala zrobić drugą kopię na innym dysku. Pierwsza migawka: `.local/backups/20261217T231338Z` (bundle 479 MB z `audio/factory-001` i `ops/cleanup-001`; 201 plików z main).
- **`legacy_archive.py`:** archiwum przeniesione z `../DS_LEGACY_ARCHIVE` do `.local/legacy_archive`, nadal poza Assets. Każdy manifest trafia też do `docs/production/legacy_manifests/` w git. Inną lokalizację ustawia zmienna `DS_LEGACY_ARCHIVE`.
- **Rekomendacje (decyzja właściciela):**
  - nowe worktree i klony trzymać wewnątrz `DUNGEON_SOVEREIGN/.worktrees/` (gitignore, poza projektem Unity) albo oznaczyć `PROJEKTY_AI` jako chroniony przed czyszczeniem;
  - zezwolić na wypchnięcie lokalnych gałęzi Groka do prywatnego repozytorium (origin gry jest publiczny, a gałąź audio zawiera materiały `INTERNAL_PROTOTYPE_ONLY`, więc **nie** na origin);
  - drugą kopię migawki robić `--dest` na nośniku zewnętrznym;
  - migawkę i kontrolę wykonywać na początku i końcu każdej sesji każdego agenta.

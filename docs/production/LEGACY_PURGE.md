# LEGACY PURGE · fizyczne oczyszczanie aktywnego projektu Unity (U09-CP051+, Claude)

Zasada właściciela: ONE CANONICAL PRODUCTION MODEL PER CHARACTER. Przestarzałe modele opuszczają aktywne drzewo `Unity/DUNGEON SOVEREIGN/Assets`,
a nie tylko zmieniają status. Rejestr kanoniczny: sekcja `characters` w `reports/catalog/catalog_meta.json` (`tools/production/canon.py`).

## Metoda (każda partia)
1. **Audyt zależności** `python tools/report/dep_audit.py roots` → Unity `U09DepClosure.Run` → `dep_audit.py classify`
   → `docs/production/LEGACY_PURGE_AUDIT.json`. Korzenie:
   - świat `U09_Necropolis_World`, Resources, Data (ScriptableObject);
   - literały ścieżek w kodzie runtime i testach;
   - klucze prefabów ładowanych dynamicznie (`ArchitectPrefabs` / `PartyRunner`: `Prefabs/{key}.prefab`);
   - nazwy-literały w kodzie runtime (osobno: narzędzia edytora, `tools/`, inne sceny).
   Brak odwołania GUID nie jest dowodem nieużywania.
2. **Plan partii:** Unity `U09PurgePlan.Run(cand.txt)` zwraca wyłącznie zależności, do których nie dociera żaden inny prefab, scena, Resources, Data ani kandydat Reconstruction. Pliki współdzielone zostają.
3. **Kopia:** `python tools/ops/legacy_archive.py archive <plan> <BATCH> --reason … --successor …`. Zapis do `.local/legacy_archive/<BATCH>/` (poza Assets; od CP058, wcześniej `../DS_LEGACY_ARCHIVE` – utracone 17.12.2026, manifesty odtworzone w `docs/production/legacy_manifests/`):
   - pliki i `.meta` (te same GUID);
   - SHA-256;
   - stan git i ostatni commit;
   - powód, następca;
   - `RESTORE.md`.
   Kopia jest ponownie odczytywana (verify) przed usunięciem.
4. **Usunięcie:** `legacy_archive.py delete <BATCH>`. Pliki śledzone usuwa `git rm`, lokalne (Meshy, gitignore) zwykłe usunięcie, bo git nie jest dla nich kopią. Potem odświeżenie AssetDatabase.
5. **Kontrola:**
   - `python tools/ops/guid_check.py --baseline …` (brakujące referencje, linia bazowa sprzed partii);
   - `tools/test-unity.ps1`;
   - commit.

Nigdy nie usuwamy modelu używanego w grze przed integracją zaakceptowanego następcy ani niezacommitowanej pracy Codexa (klon `DS_CF_U09` nietknięty).

## Partie
| Partia | CP | Zakres | Pliki (z .meta) | Rozmiar | Lokalne | Kopia | Referencje | Testy |
|---|---|---|---|---|---|---|---|---|
| CP052-A | U09-CP051 | TANK-B-MOD (zastąpiony przez TANK-C-MOD, CP025), 5 prefabów U08 bez riggu + nieużywany U08 Guard (2 prefaby), sceny lab `U08_Lineup`, `U09_ModularGate` | 38 | 51,4 MB | 14 | `DS_LEGACY_ARCHIVE/CP052-A` verify PASS | 0 nowych braków | EditMode 193/193, PlayMode 7/7 |
| CP052-B | U09-CP052 | lokalne prefaby Borin RECON v1/v2 (zastąpione przez v3); 13 historycznych scen laboratoryjnych postaci (U01 RaceLineup, U02 CharacterLab/Lineup, U03/U03F RaceLab, AnimLab, CharacterAtlas, U07 ArmsLineup, 3 studia DS U08, U09 EquipmentGate/RigRepairGate/CapeAB) + SampleScene i ich wyłączne materiały; resztki materiałów TANK-B-MOD; 2 testy PlayMode tych scen | 60 | 4,3 MB | 12 | `CP052-B` verify PASS | 0 nowych braków | – |
| CP052-B2 | U09-CP052 | siatki `SK_BORIN_RECON_v1/v2.fbx` (0 odwołań) | 4 | 14,1 MB | 4 | `CP052-B2` verify PASS | 0 | – |
| CP052-C | U09-CP052 | 13 baz ras U03 spoza świata, Architekta i PartyRunner (DwarfFemale, Gnome ×2, HighElfMale, Human ×2, Minotaur ×2, OgreMale, OrcFemale, Troll ×2, WerewolfMale): prefaby, całe foldery ras, kontrolery `AC_U03_*` | 572 | 111,3 MB | 0 | `CP052-C` verify PASS | 0 | EditMode 190/190, PlayMode 5/5 |

**Razem CP051–CP052:** 674 pliki (z .meta), 181,1 MB poza aktywnym projektem, z czego 30 plików lokalnych (spoza git). Prefaby postaci w aktywnym projekcie: **137 → 116**. Sceny w Build Settings: 12 → 4 (gra U09 ładuje świat własną listą).

**Testy usunięte razem z zarchiwizowanymi scenami (jawnie, nie ukrywamy spadku liczby):**
- PlayMode `StagingScenePlayTests.RaceLineupLoadsAndRuns` i `U02CharacterLabPlayTests.LabHeroAnimatesAndSwapsAppearance` (7 → 5);
- EditMode `U03AtlasTests.AtlasHas24SlotsAndMarksMissingBases`, `RaceBaseAssetTests.StagingSceneIsInBuildSettings`, `U03RaceBaseTests.RaceLabListsEveryProducedBase` (193 → 190).

Kontrakty baz ras (humanoid, klipy, materiały, budżet) nadal obejmują każdą pozostałą bazę. Test `U09ModularOutfitTests.TankPatternPrefab…` sprawdza teraz wzorzec C (w grze) zamiast zarchiwizowanego B-MOD.

## Zablokowane (powód pozostawienia)
- **Death Sovereign v1–v3, U08 DS v0/v1, miecz v1:** zastąpione, ale wybór DSM vs DS v4 czeka na właściciela, a test regresji `DeathSovereign_BossMarchGuardAndPlantedSword` używa v2. Partia B po decyzji.
- **Bazy U03/U03F w świecie i Architekcie** (U03 DarkElf ×2, DwarfMale, Goblin ×2, HighElfFemale, OrcMale, Undead ×2; cały U03F): używane przez ArchitectCatalog/ArchitectPrefabs, PartyRunner i świat (przywołania). Usunięcie dopiero po integracji następców (bazy ras CF09 Codexa).
- **U08 Hero*_v1_Rig:** scena świata zawiera do nich odwołania tekstowe. Pozostają jako LEGACY_REFERENCE_ONLY do czasu podmiany.
- **Art/Animation/Library (Mixamo/Quaternius, lokalne):** źródło przyszłej biblioteki animacji bohaterów (CP059). Nie jest śmieciem.
- **Art/Equipment/U09 (zbrojownia Meshy, 391 MB, tylko scena ArmoryDisplay):** zawiera łuk, laski i księgę – materiał dla Sylwen/Ilmara (CP053/CP054).

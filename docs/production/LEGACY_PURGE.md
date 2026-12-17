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
3. **Kopia:** `python tools/ops/legacy_archive.py archive <plan> <BATCH> --reason … --successor …`. Zapis do `../DS_LEGACY_ARCHIVE/<BATCH>/` (poza Assets):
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

Prefaby postaci w aktywnym projekcie: **137 → 129**. Test `U09ModularOutfitTests.TankPatternPrefab…` sprawdza teraz wzorzec C (w grze) zamiast zarchiwizowanego B-MOD.

## Zablokowane (powód pozostawienia)
- **Death Sovereign v1–v3, U08 DS v0/v1, miecz v1:** zastąpione, ale wybór DSM vs DS v4 czeka na właściciela, a test regresji `DeathSovereign_BossMarchGuardAndPlantedSword` używa v2. Partia B po decyzji.
- **Bazy U03 spoza świata (13 prefabów, ~107 MB):** testy `U03RaceBaseTests` / `U03AtlasTests` sprawdzają cały komplet ras, a U03/U03F DwarfMale, OrcMale, UndeadMale i HumanMale są w świecie (przywołania, dane symulacji). Następca (bazy ras CF09 Codexa) nie jest zintegrowany. Partia B/C.
- **U08 Hero*_v1_Rig:** scena świata zawiera do nich odwołania tekstowe. Pozostają jako LEGACY_REFERENCE_ONLY do czasu podmiany.
- **Art/Animation/Library (Mixamo/Quaternius, lokalne):** źródło przyszłej biblioteki animacji bohaterów (CP059). Nie jest śmieciem.
- **Art/Equipment/U09 (zbrojownia Meshy, 391 MB, tylko scena ArmoryDisplay):** zawiera łuk, laski i księgę – materiał dla Sylwen/Ilmara (CP053/CP054).

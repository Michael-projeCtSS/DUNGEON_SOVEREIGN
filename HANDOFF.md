# Handoff · U05 / Dungeon Architect, synergie, starcia i legendarni władcy · 08.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `8fcf847` (U04). Checkpointy U05: `603675b`, `5d9cc66`, `4a63048`, potem commit zamykający U05 (hash i stan zdalny w GIT_INFO.md w paczce ZIP). **Status:** do odbioru właściciela i GD. Wszystkie statusy to ocena wykonawcy. Właściciel ani GD nie zatwierdzili niczego z U05.

## Odbiór
- Raport: `reports/U05/index.html` (karta „U05”). Raporty etapów: `reports/U05/stages/U05A…U05G/index.html`.
- Paczka GD: `exports/review/U05_REVIEW.zip`.
- Unity: `Scenes/Dungeon/U05_DungeonArchitect.unity`. W Play Mode lewy panel ma:
  - przyciski demo (Mały liniowy, Nekropolia, Pusty), zapis i odczyt, cofanie, „Test wyprawy”;
  - zakładki Sale, Treść, Potwory, Bossy, Postęp.
  Prawy panel pokazuje szczegóły sali, synergie i walidację.
- Sterowanie:
  - LPM: akcja; PPM lub Esc: wybór;
  - R: obrót, strzałki: przesuń, Del: wyburz, Ctrl+Z/Y: cofnij i ponów;
  - kamera jak w U04.

## Wynik (zakres U05A–G)
- **U05A:** 36 z 49 koncepcji FLUX (krypta A/B/C, 14 kultur, 6 monumentów) z uwagami w `reports/U05/data/concepts.json`. 7 VFX w silniku.
- **U05B:** budowa HYBRID z segmentów złożonych z modułów U04 (16 sal, korytarze L, przejścia, rotacja, przesuwanie, burzenie, cofanie).
- **U05C:** ulepszenia, 5 specjalizacji, 13 synergii (zasięg, limit 8, podgląd, łącza i efekty w świecie).
- **U05D:** progresja definiowana przez gracza (węzły, rady bossów, blokady na warunkach), walidator, fundament raidu (`docs/RAID_DESIGNER.md`).
- **U05E:** 8 postaci legendarnych jako dane, domena Króla Śmierci z prawdziwym lochem, 10 koncepcji (`docs/LEGENDS.md`).
- **U05F:** audyt dłoni i twarzy 37 baz (`docs/CHARACTER_AUDIT_U05.md`). **Poprawki NOT RUN, animacje BLOCKED** (folder `inbox/anim/quaternius/` pusty).
- **U05G:** tryby przygotowania i wyprawy, drużyna 5 baz na NavMesh, zapis i odczyt, 2 lochy demonstracyjne. **Koncepcje HUD NOT RUN.**

## Zmienione pliki
- Unity, kod:
  - `Scripts/Runtime/Architect/**` (rdzeń, `ExpeditionRules`, `View/ArchitectView`, `ArchitectController`, `PartyRunner`, `ArchitectPrefabs`);
  - `Scripts/Runtime/World/**`;
  - `Scripts/Editor/U05ArchitectContent.cs`, `U05ArchitectScene.cs`, `U05LegendContent.cs`, `U05VfxBuilder.cs`, `U04CryptBuilder.cs` (Lighting publiczne).
- Unity, dane i zasoby:
  - `Data/Architect/*`, `Data/World/**`, `Art/VFX/U05/*`, `Prefabs/VFX/*`;
  - `Scenes/Dungeon/U05_DungeonArchitect.unity`.
- Testy: `Tests/EditMode/U05ArchitectTests.cs`, `Tests/PlayMode/U05ArchitectPlayTests.cs`.
- Ustawienia: `Packages/manifest.json` i lock (`com.unity.ai.navigation` 2.0.17), `ProjectSettings/NavMeshAreas.asset`, `EditorBuildSettings.asset`.
- Narzędzia: `tools/local_ai/u05_factory.py`, `u05_review_notes.py`, `u05_report.py`.
- Dokumentacja: TDD, ART, BACKLOG, CHANGELOG, DECISIONS (decyzje GD na starcie i propozycje wyborów), RAID_DESIGNER, LEGENDS, CHARACTER_AUDIT_U05, `.gitignore`.
- Raport `reports/U05/*` (media webp). Pełne PNG zostają lokalnie, poza Git.

## Testy (rzeczywiste, 08.12.2026)
- `tools/test-unity.ps1`:
  - edytor, kompilacja i konsola (0 błędów): PASS;
  - **EditMode 68/68 PASS**;
  - **PlayMode 5/5 PASS**.
- Wyprawa w Play Mode:
  - nekropolia: Cleared, 59,8 s, 13 węzłów, 162 m;
  - mały liniowy: Cleared, 18,4 s.
- Natywne zrzuty Unity:
  - 8 ujęć lochów i plansza VFX;
  - 2 zrzuty interfejsu przygotowania i 4 zrzuty wyprawy;
  - macierz audytu (37 × 2).
- NOT RUN:
  - pomiar FPS i nagranie wideo;
  - poprawki ogra i orka;
  - 13 koncepcji;
  - build;
  - ocena człowieka i niezależny review.
- BLOCKED: animacje.

## Znane problemy
- Generację koncepcji przerwał system z powodu braku RAM (36/49). Wznawia się poleceniem `python tools/local_ai/u05_factory.py run`, które pomija gotowe pliki. Uruchomić dopiero po decyzji właściciela, przy wolnej pamięci.
- Król Śmierci V1 nie spełnia briefu (kolce, topór, pseudo-tekst). V3 i Łowca V2 mają rogi. Kierunek krypty B i kultura lodu: ryzyko zbliżenia do cudzego IP.
- Walka w wyprawie to pauza. UI to IMGUI (TECHNICAL PLACEHOLDER). Postacie w lochu ślizgają się w pozie Idle.
- Blokady na pojedynczym otworze to przeskalowane GATE/DOOR (0,62), oznaczone jako TECHNICAL PLACEHOLDER.

## Następne kroki
1. Wybory z raportu: CRYPT-DIRECTION, LEG-DEATHKING, LEG-HUNTER, LEG-WARKING, ARCHITECT-CORE, CONCEPTS-RESUME, CHARACTER-FIX. Zapis do DECISIONS.
2. Reprezentatywna poprawka dłoni ogra i głowy orka bez remeshu (plan w `docs/CHARACTER_AUDIT_U05.md`), BEFORE/AFTER w tym samym studiu (`AgentScripts/U05Audit.cs`).
3. Po dostarczeniu Quaternius: retargeting (`U04AnimLibraryBuilder`), potem walka w wyprawie i HUD.

## Lokalne (poza Git)
- `reports/U05/concepts/` (PNG FLUX) i `reports/U05/unity/` (pełne zrzuty i audyt).
- `Unity/DUNGEON SOVEREIGN/AgentScripts/U05*.cs` (skrypty ujęć).
- Nie ruszane, czekają na decyzję właściciela:
  - pliki krasnoluda U02 (`Art/Characters/Bodies/Dwarf`, `PF_Body_Dwarf`, `Race_Dwarf`, `Body_Dwarf`);
  - `M_Troll.mat` i `M_Troll_RawAlbedo.mat`.

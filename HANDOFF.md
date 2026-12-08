# Handoff · U04 / Krypta: modularne lochy i kamera 2.5D · 08.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `a3975b2` (main = origin/main na starcie). Dokładny hash commita U04 i stan zdalny: GIT_INFO.md w paczce ZIP. **Status:** do odbioru właściciela i GD. Wszystkie statusy to ocena wykonawcy (approved=false). Właściciel ani GD niczego z U04 jeszcze nie zatwierdzili. Próba biblioteki animacji: NOT RUN, bo pliki Quaternius pobiera właściciel.

## Odbiór
- Raport: `reports/U04/index.html` (karta „U04” w Mr. Mak).
- Paczka GD: `exports/review/U04_REVIEW.zip`.
- Unity: `Scenes/Dungeon/U04_CryptDemo.unity`. Po Play panel daje widoki Strateg./Taktycz./Blisko, skoki do 5 miejsc, przełącznik ukrywania ścian i powolny obrót. Sterowanie: WASD, Q/E, R/F, kółko, PPM.

## Wynik
- 31 modułów krypty DI-2 (`Art/Environment/Crypt/<ID>`, prefaby `Prefabs/Environment/Crypt/PF_U04_<ID>`):
  - architektura: FLOOR_A/B/C/GRATE/RAISED, WALL_A/B/NICHE/RUIN, CORNER, PILASTER, COLUMN, ARCH, PASSAGE, PORTAL, DOOR, GATE, STAIRS, DAIS;
  - rekwizyty i pułapki: TORCH, BRAZIER, CHEST, BARREL, BANNER, CRYSTAL, SARCOPHAGUS, ALTAR, PLAQUE, RUBBLE, TRAP_SPIKE, TRAP_RUNE.
- Każdy moduł ma osobną referencję FLUX (`reports/U04/refs`, lokalnie), źródło `.blend` (`.local/u04/blend`), FBX, materiał URP (wypalony malarski BaseColor + Normal), prefab z `DungeonModule` i `kit.json`.
- Standard: `docs/ENVIRONMENT.md` (siatka 2 m, pivoty, przyciąganie, części ruchome, gniazda, kolizje).
- Scena demo: dziedziniec z portalem → hala → korytarz (nisze, sarkofag, kratka, kolce) → komnata boczna (drzwi, schody, podwyższenie, ołtarz) → komnata bossa (podest runiczny, kolumny, kryształy, zamknięta krata do niezbadanej części). Drużyna 5 baz U03/U03F i ogr-boss.
- Kamera: `StrategyCameraController` (360°, zoom 0,8–90 m, nachylenie 8–85°) + `WallCutaway`.
- Animacje (przygotowane, NOT RUN): `AnimationCatalog`, `RaceAnimationProfile`, `MotionId`, `AnimationLibraryPostprocessor`, `U04AnimLibraryBuilder` (BuildCatalog, Trial), test `U04AnimLibraryTests` (Ignored bez plików).

## Zmienione pliki
- Narzędzia:
  - `tools/blender/u04_kit.py`;
  - `tools/local_ai/u04_factory.py`, `u04_detail.py`, `u04_compare.py`, `u04_media.py`, `u04_report_json.py`.
- Unity, kod:
  - `Scripts/Editor/EnvironmentArtPostprocessor.cs`, `U04CryptBuilder.cs`, `AnimationLibraryPostprocessor.cs`, `U04AnimLibraryBuilder.cs`;
  - `Scripts/Runtime/Dungeon/*` (DungeonModule, WallCutaway, TorchFlicker, DungeonDemoHud), `Scripts/Runtime/Animation/AnimationCatalog.cs`;
  - testy `U04CryptTests.cs`, `U04AnimLibraryTests.cs`.
- Unity, zasoby i ustawienia:
  - `Art/Environment/Crypt/**`, `Prefabs/Environment/Crypt/**`, `Scenes/Dungeon/U04_CryptDemo.unity` + `U04_CryptVolume.asset`;
  - `ProjectSettings/TagManager.asset` (warstwy 8 DungeonFloor, 9 DungeonWall), `EditorBuildSettings.asset`;
  - 19 plików `.meta` tekstur postaci odświeżył przy reimporcie istniejący CharacterArtPostprocessor (filtr Kaiser, aniso 4). To zgodność z jego kontraktem; w samych teksturach nic nie zmieniałem.
- Raport `reports/U04/*` (media webp; pełne PNG lokalnie, poza Git).
- Dokumentacja:
  - ENVIRONMENT (nowy), ART, TDD, BACKLOG, CHANGELOG, DECISIONS (zlecenie U04 i decyzje GD po U03-ATLAS, zapisane na starcie);
  - `art/manifest.json` (+33), `.gitignore`.

## Testy (rzeczywiste, 08.12.2026)
- `tools/test-unity.ps1`:
  - edytor PASS, kompilacja PASS, konsola 0 błędów;
  - **EditMode 41/41 PASS**, w tym U04CryptTests 10/10 (U04AnimLibraryTests: Ignored, bo brak biblioteki);
  - **PlayMode 2/2 PASS**.
- Wydajność (Editor Play Mode, RTX 5080, ekran 1469×719, nie build): widok strategiczny ok. 570 FPS, taktyczny boss ok. 440 FPS / 2,3 ms / 2 400 wywołań rysowania. Dane: `reports/U04/data/perf.json`.
- Natywne zrzuty Unity: 17 ujęć sceny, 31 modułów, 31 par ref ↔ model, nagranie `videos/kamera_krypta.mp4` (781 klatek, 30 fps).
- NOT RUN:
  - próba biblioteki animacji;
  - NavMesh (pakiet niezainstalowany);
  - build, LOD;
  - ocena człowieka i niezależny review.

## Znane problemy
- Bramki ART-004 krypty są otwarte. Referencji nie wybierał właściciel przed modelowaniem (zlecenie autonomiczne GD), stąd wybory CRYPT-STYLE i CRYPT-KIT.
- Różnice ref ↔ model:
  - płomienie to bryły emisyjne (potrzebny VFX);
  - mniej kryształów;
  - prostsze okucia drzwi;
  - łuk bez szczytu.
- Postacie w scenie stoją w pozie spoczynkowej (bazy robocze, klipy TECHNICAL PLACEHOLDER).
- Rig Error z `SK_OrcMaleAnim` (test animacji U03-ATLAS) pojawia się w konsoli przy reimporcie tego FBX. Jest to błąd sprzed U04: avatar testowego orka, nie środowisko.

## Następne kroki
1. Właściciel pobiera Quaternius UAL 1 i 2 (Standard). Instrukcja:
   - otwórz itch.io → „Download Now” → „No thanks, just take me to the downloads”;
   - zapisz oba zip w `inbox/anim/quaternius/`.
   Potem w kolejnej sesji:
   - sprawdź LICENSE;
   - skopiuj FBX do `Art/Animation/Library/Quaternius/` (lokalnie, poza Git);
   - uruchom `U04AnimLibraryBuilder.BuildCatalog()` i `Trial(...)`;
   - nagraj 6 ras i oceń z człowiekiem.
2. Zapis decyzji CRYPT-STYLE, CRYPT-KIT, CRYPT-CAMERA i ANIM-LIBRARY do docs/DECISIONS.md.
3. Poprawki modułów po decyzji (VFX płomieni, kryształy, drzwi, łuk), sklepienie i LOD dla bliskiej kamery.

## Lokalne (poza Git)
- `.local/u04/`:
  - `blend` (źródła HQ);
  - `tex` (tekstury detalu);
  - `frames` (klatki nagrania);
  - `kit_build.log`.
- `reports/U04/refs`, `reports/U04/unity`, `reports/U04/compare`: pełna rozdzielczość.
- `inbox/anim/quaternius/`: miejsce na pobrane pliki.
- Nie ruszane, czekają na decyzję właściciela:
  - pliki krasnoluda U02 (`Art/Characters/Bodies/Dwarf`, `PF_Body_Dwarf`, `Race_Dwarf`, `Body_Dwarf`);
  - `M_Troll.mat` i `M_Troll_RawAlbedo.mat`.

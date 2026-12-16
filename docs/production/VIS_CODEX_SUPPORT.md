# VIS · Faza B – wsparcie Character Factory (Codex) · stan 16.12.2026

Autor: Claude (Technical Art Lead, OPERATION VISUAL OVERHAUL). Przegląd **tylko do odczytu**: klon `../DS_CF_U09`
na gałęzi `codex/u09-cf-cp005` ma CP005 w toku (69 niezacommitowanych plików, głównie Unity i `tools/blender`) –
niczego w nim nie zmieniano. Celem jest wskazanie realnych problemów potoku, nie ocena pracy Codexa.

## 1. Co pokazuje ostatni raport Codexa (U09-CF-CP004, 15.12.2026)
- Dwie bazy ras (trollka, ork) z CP003: powieki, tęczówki, ruch oczu, palce trollki (46 mapowań Humanoid), kontrakt
  portretowy (mruganie po usunięciu skryptów gry). Status Codexa: NEEDS REPAIR / ART REVIEW REQUIRED.
- Meshy: saldo 270 wg raportu Codexa, zużycie CP004 = 0. Testy Codexa: EditMode 150/150, PlayMode 7/7.

## 2. Pięciu bohaterów vertical slice w `main` – audyt danych (sonda `tools/unity/u09/U09HeroAudit.cs`)
| Bohater | Siatki | Trójkąty | Osobne części | Kontroler | Klipy | Brak z 19 wymaganych ruchów |
|---|---|---|---|---|---|---|
| TANK_C_MOD | 18 (modularny) | 172 319 | hełm, tarcza, broń | AOC_U09_HeroTank_SS | 7 (Mixamo „sword and shield”) | 11 |
| HEALER | 1 | 80 000 | – | AC_U09_Hero_Shared | 7 (UAL CC0) | 11 |
| ROGUE | 1 | 82 401 | – | AC_U09_Hero_Shared | 7 | 11 |
| HUNTER | 1 (26 kości) | 80 000 | – | AC_U09_Hero_Shared | 7 | 11 |
| MAGE | 1 | 80 000 | – | AC_U09_Hero_Shared | 7 | 11 |

Brakujące u wszystkich: combat idle, start, stop, turn, heavy, cast loop, heal, block, stagger, dodge (+ ranged / cast
start zależnie od bohatera). Wspólny kontroler oznacza, że **mag, uzdrowicielka i łowczyni atakują animacją miecza**
(`UAL_Sword_Regular_A`), a łowczyni nie ma łuku.

## 3. Realne problemy potoku (nie winy wykonawcy)
1. **Priorytet:** ostatnie dwa CP fabryki dotyczyły twarzy baz ras (trollka/ork), a 4 z 5 bohaterów slice to wciąż
   pojedyncze siatki Meshy bez osobnej broni, hełmu i peleryny – niezgodne ze standardem niezależnej geometrii (AGENTS.md).
2. **Biblioteka jest, mapowania nie ma:** Animation Factory skatalogowała 713 klipów (~547 unikalnych; UAL1/UAL2,
   KayKit, KinemIQ = CC0; Mixamo lokalnie), w Unity są m.in. UAL1/UAL2, Mixamo Pro Magic (112), Sword and Shield (102),
   Great Sword (102). Bohaterowie slice używają 7 klipów.
3. **Wyposażenie jest, nie jest podpięte:** zestaw U07 ma łuk BOW_TRACKER, sztylet DAGGER_NIGHTGLASS, kostury
   STAFF_ASHVEIL/ORRERY, różdżkę WAND_VIGIL, buławę MACE_DAWN z `kit.json` (punkt mocowania, chwyt, miejsce na plecach),
   a runtime ma `AttachmentSockets` i `WeaponGrip`.
4. **Synchronizacja klonów:** `DS_CF_U09` stoi na commicie main z CP032 (2b91363) z niezacommitowaną pracą CP005;
   main jest od tego czasu 22 commity dalej. Integracja wymaga commita Codexa i bramki `ds-character-integration-gate`.
5. **Styl:** bazy trollki i orka są półrealistyczne (szczegółowe pory, skóra), a dyrektywa celuje w styl
   stylizowany i czytelny; projekty ras (niebieska trollka z długimi uszami i kłami, zielony ork) są bardzo bliskie
   znanych wzorców gatunku – **ryzyko IP do oceny właściciela/GD** (AGENTS.md: nie kopiujemy Warcraft IP).

## 4. Proponowany podział pracy per model (bez równoległej edycji tego samego modelu)
| Obszar | Codex (Character Factory, `DS_CF_U09`) | Claude (`main`) |
|---|---|---|
| 5 bohaterów slice – siatki | rozdzielenie broni/hełmu/peleryny, czystość topologii, LOD, wariant stylizowany | brak edycji siatek; audyt w grze (skala, chwyt, przenikanie) |
| Wyposażenie slice | nowe/poprawione modele broni, jeśli U07 nie wystarcza | warstwa integracyjna: podpięcie istniejących broni U07 przez `AttachmentSockets` w runtime (kod Claude), przełączalna |
| Animacje bohaterów | nowe klipy/retarget źródeł spoza Unity, naprawy rigu | klasowe override kontrolerów z klipów już w Unity (UAL CC0, Mixamo lokalnie), w runtime; mapa 19 ruchów |
| Bazy ras (trollka, ork) | dokończenie CP005, powieki/palce | ocena w grze po dostawie |
| Bossowie (Król Śmierci, Pan Kości, Death Sovereign) | po bohaterach slice | audyt animacji i kadru walki |
| Portrety | kontrakt portretowy (mruganie) | `PortraitStudio`, reakcje HUD (VIS-05) |

Pliki w `Prefabs/Characters`, `Animation`, `Art/Characters`, `Art/Equipment` pozostają własnością Codexa
(`docs/ops/path_ownership.json`); Claude nie nadpisuje ich GUID ani zawartości na `main`.

## 5. Następne kroki Claude
- **CP044 (VIS-D/E) – WYKONANE, TECH_PASS, ART REVIEW REQUIRED.** Warstwa prezentacji klas w kodzie Claude
  (`Scripts/Runtime/Presentation/ClassLoadouts.cs`, dane `Resources/Presentation/ClassLoadouts.asset`, budowane przez
  `tools/unity/u09/U09BuildLoadouts.cs`). Domyślnie WYŁĄCZONA, przełącznik F6 w grze. Pliki Codexa (prefaby, kontrolery,
  broń U07) nie są zmieniane: broń jest dołączana w runtime do `AttachmentSockets`, klipy podmieniane przez runtime
  `AnimatorOverrideController` na tych samych stanach (Locomotion/Attack/Cast/Hit/Death) – logika i czasy walki bez zmian.
  - Uzdrowicielka: różdżka WAND_VIGIL w prawej dłoni; Cast = Mixamo „Standing 2H Cast Spell 01”, Attack = „standing 1H cast spell 01”.
  - Łotrzyca: 2× DAGGER_NIGHTGLASS; Attack = UAL2 Sword_Regular_B (CC0).
  - Łowczyni: łuk BOW_TRACKER w lewej dłoni; idle/walk/run/strzał/trafienie/śmierć z Mixamo Pro Longbow + Longbow Locomotion
    (licencja Mixamo: użycie w grze, bez redystrybucji – pliki tylko lokalnie w gitignorowanej bibliotece).
  - Mag: laska STAFF_ORRERY na plecach (stow wg kit.json; trzymana w pięści przy opuszczonym ramieniu leżała poziomo – odrzucone);
    idle/walk/run z Magic Locomotion, Cast/Attack z Pro Magic Pack, trafienie/śmierć z Pro Magic Pack.
  - Tank bez zmian (komplet Codexa z AOC_U09_HeroTank_SS).
  - Chwyt liczony automatycznie z kości palców (różne osie dłoni w riggach Meshy); dowód: `reports/U09/review/cp044/CP044_CLASS_LOADOUT_BEFORE_AFTER.jpg`.
  - Znane braki: brak strzały/cięciwy (łuk bez animacji cięciwy), łotrzyca ma tylko jeden nowy klip, block/dodge/turn/stagger
    nie mają stanów w kontrolerze współdzielonym (to zmiana pliku Codexa – do uzgodnienia), ujęcie z kamery gry 1080/1440 NOT RUN.
- **CP045 (VIS-05) – żywe portrety:** mruganie i ruch ust wymagają geometrii, której bohaterowie slice nie mają
  (0 kształtów, brak kości Jaw/Eye w awatarze). Prośba do potoku postaci: powieki jako blend shape „Blink” (lub kości
  `*_eyelid`) i kość szczęki zmapowana w awatarze Humanoid – `PortraitStudio` wykryje je automatycznie.
- Przekazać Codexowi tabelę z p. 2 i 4 przez raport (bez uruchamiania Codexa): jeśli Codex zaakceptuje mapowanie z CP044,
  może przenieść je do własnych AOC/prefabów, a warstwa runtime zostanie wyłączona.
- Przekazać Codexowi tabelę z p. 2 i 4 przez raport (bez uruchamiania Codexa).

## CP047 · ONE GAME — ONE VISUAL QUALITY STANDARD (16.12.2026, właściciel; dotyczy także Codexa)
- Zasady: `docs/CHARACTER_GEOMETRY_STANDARD.md` § ONE GAME. Skille `ds-character-integration-gate`, `ds-visual-review`, `ds-living-portraits` są zaktualizowane w `skills/` (lustra przez `tools/sync-skills.py`); do klonu trafiają przy integracji `main`.
- Referencje jakości: `docs/production/VISUAL_GOLD_STANDARD.md`. Katalog opłaconych zadań Meshy: `docs/production/MESHY_CATALOG.md` (saldo 270, bez nowych generacji).
- Podział według GD REV.3:
  - **Claude:** Borin, kolejni bohaterowie slice (Alda → Kesh → Sylwen → Ilmar), naprawa i integracja, animacje klas, UI, portrety, QA.
  - **Codex:** bazy ras, modularność, rig, skinning, biblioteka animacji, narzędzia CF.
  - Konkretne postacie uzgadniamy według rzeczywistego stanu prac. Claude pracuje na izolowanych kopiach (`Art/Reconstruction`, `Prefabs/Reconstruction`) i nie dotyka plików ani GUID Codexa.
- Prośba do Codexa: rozszerzenie wspólnego kontrolera bohaterów (brakujące ruchy klas) jako jedna warstwa rozszerzeń, nie pięć osobnych systemów. Propozycję warstwy przygotuje Claude przy animacjach Aldy.

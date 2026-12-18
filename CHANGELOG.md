## U09 • CODEX CP060–062

Koniec prób wyprawy, rezerwa Woli i lokalny rytuał. Szczegóły w HANDOFF.md.

# Historia zmian

## U08 · ART OVERHAUL & VISUAL QUALITY RECOVERY · 08–09.12.2026

- Audyt pipeline'u i ras (U08A); kategorie produkcji UNIQUE_FIXED / CREATURE_VARIANTS / MODULAR_HERO, ConflictSide, zoom kamery do 180 m.
- Nowy pipeline 3D: osobna referencja FLUX dla każdego obiektu, TRELLIS.2 (upsample 1536, atlas 4096), obróbka w Blenderze, materiały URP z ORM.
- Death Sovereign v1 (3,0 m) z osobnym mieczem na sockecie, wersje z bronią i bez.
- 10 rekwizytów monumentalnych: posąg, tron, brama z ruchomymi drzwiami, filar, przęsło ściany, kolumna nawy, kosz, sarkofag, ołtarz, kryształ dusz.
- Sale w Unity z NavMesh: Wielka Sala 36 × 60 m, rotunda rytualna Ø 32 m, krypta królewska 24 × 40 m; VFX ognia, mgły i run; post ACES.
- Drużyna (6 kompletnych postaci) z rigiem Humanoid (`u08_autoskin.py`); „zgięta noga HumanMale” wyjaśniona jako artefakt podglądu w edytorze.
- Dubbing DS w profilu B: 80 kwestii EN/PL × 4 wersje; 8 głosów legend i ras EN/PL. Odsłuch NOT RUN.
- Testy: EditMode 97/97, PlayMode 5/5, build gracza dev. Koszty i GPU: raport `reports/U08/index.html`, paczka `exports/review/DUNGEON_SOVEREIGN_U08_REVIEW.zip`.
- Wszystko ART REVIEW REQUIRED.

## U07 · VISUAL PRODUCTION: Death Sovereign, sala tronowa, wyposażenie, głos · 08–09.12.2026 (częściowo)

- Sala tronowa (U07D): 25 modułów kitu w standardzie U04, scena `U07_ThroneHall` z NavMesh i `BossArena` (3 fazy). Trasa domeny (U07E): brama, most, sanktuarium Dzwonu, krypta królewska (`U07_DomainApproach`).
- Wyposażenie (U07F): 20 elementów sztywnych (broń, tarcze, hełmy, naramienniki) dla 9 zestawów; sockety barków, lustrzane naramienniki, skala socketu; dane loot/BiS; lineup 9 ras.
- Voice Factory (U07G): głosy A/B/C, 5 typów próbek, EN (Qwen3-TTS) i PL (Chatterbox), wersje DRY/GAMEPLAY/CINEMATIC/POWER, profile i 80 kwestii EN/PL. Odsłuch NOT RUN.
- Music Director (U07H): shuffle bag, priorytety, crossfade, ducking, szyny; OST z prawami RIGHTS UNVERIFIED tylko lokalnie.
- Referencja DS3 (U07A): 32 ujęcia FLUX, korekta kolorów, plansza. Model 3D (U07B) NOT RUN, animacje (U07C) BLOCKED.
- COST_TRACKING i GPU_RESOURCE_MANAGER; testy EditMode 97/97, PlayMode 5/5.
- Raport `reports/U07/index.html`, paczka `exports/review/U07_REVIEW.zip`.

## U06 · VISUAL FIRST: Death Sovereign, środowiska, głos władcy · 08.12.2026

- Death Sovereign, runda 1: 3 kierunki (dzwon, aureola, kostnica), popiersia, key arty, MIX B + dzwon A. Właściciel: REVISE.
- Death Sovereign, runda 2: A Frozen Death King, B Eternal Undead Emperor, C Dread Sovereign. Zamknięty hełm-korona, oczy, oryginalny miecz runiczny, szersze barki. Do tego zbliżenia hełmów, key arty, efekt mocy (aureola) i test kamery strategicznej. Rekomendacja A. Model 3D wstrzymany do decyzji.
- Środowiska: brama nekropolii, sala tronowa, most żałobników, sanktuarium Popielnego Dzwonu, krypta z kamery strategicznej.
- Pakiet dialogów Orthana Bezgłośnego (22 kwestie × EN/PL, `art/source/dialogue/DS_orthan_pack_v1.json`).
- Głos: Qwen3-TTS VoiceDesign → Base (EN, 22 kwestie) i Chatterbox Multilingual (PL, 22 kwestie) z jednej referencji. Obróbka FFmpeg, pomiar LUFS, F0 i podobieństwa mówcy (EN 0,93, PL 0,90). Odsłuch NOT RUN.
- Chatterbox Multilingual 0.1.7 zainstalowany lokalnie (MIT) za zgodą właściciela.
- `gpu_guard.py`: pomiar RAM, commit i VRAM przed każdym zadaniem; raport zasobów.
- Raport `reports/U06/index.html`, paczka `exports/review/U06_REVIEW.zip`.

## U05 · Dungeon Architect, synergie, starcia i legendarni władcy · 08.12.2026

- Dungeon Architect w Unity: gracz buduje loch z segmentów złożonych z modułów U04 (HYBRID). Ma 16 typów sal, korytarze w dwóch kliknięciach, przejścia otwierane i zamurowywane na krawędzi, rotację, przesuwanie, burzenie, cofanie i ponawianie.
- Ulepszenia, 5 specjalizacji i 13 synergii (zasięg, limit 8, podgląd przed postawieniem, łącza i efekty w świecie).
- Progresja definiowana przez gracza (węzły wymagane i opcjonalne, bossowie i rady, zagadki, skarby, blokady na warunkach) z walidatorem. Bez zaszytej liczby bossów.
- Tryb wyprawy: drużyna 5 baz na NavMesh (AI Navigation 2.0.17) przechodzi loch zgodnie z progresją. Nekropolia ukończona w 59,8 s (zagadka → tajne przejście → mimiki → skarbiec). Walka: TECHNICAL PLACEHOLDER.
- Zapis i odczyt JSON w 3 slotach, dwa lochy demonstracyjne, 7 efektów VFX.
- 8 postaci legendarnych jako dane (tożsamość ≠ rola), domena Króla Śmierci z prawdziwym lochem, fundament raidu (docs/RAID_DESIGNER.md, docs/LEGENDS.md).
- 36 koncepcji FLUX (krypta A/B/C, 14 kultur, 6 monumentów, 10 postaci) z uwagami i ryzykami IP. Generację przerwał system z powodu braku RAM.
- Audyt dłoni i twarzy 37 baz (docs/CHARACTER_AUDIT_U05.md). Poprawki NOT RUN, animacje BLOCKED.
- Raport `reports/U05/index.html` z raportami etapów `reports/U05/stages/U05A–U05G`, paczka `exports/review/U05_REVIEW.zip`.

## U04 · Krypta: modularne lochy i kamera 2.5D · 08.12.2026

- 31 modułów krypty DI-2 z generatora `tools/blender/u04_kit.py`: podłogi, ściany, narożnik, pilaster, kolumna, łuk, przejście, portal, drzwi, krata, schody, podest bossa, 12 rekwizytów, 2 pułapki. Każdy z osobną referencją FLUX, źródłem HQ, prefabem i materiałem (malarski bake BaseColor + Normal), approved=false.
- Standard modułów `docs/ENVIRONMENT.md`: siatka 2 m, pivoty, przyciąganie (`DungeonGrid`), części ruchome z zawiasami, gniazda świateł, kolizje.
- Scena demo `Scenes/Dungeon/U04_CryptDemo.unity`: dziedziniec z portalem, hala, korytarz z niszami i pułapką, komnata boczna z drzwiami i podwyższeniem, komnata bossa z podestem runicznym; drużyna 5 baz + ogr-boss; ciepłe i chłodne światło, bloom, ACES.
- Kamera 2.5D: obrót 360°, zoom 0,8–90 m bez limitu, ukrywanie zasłaniających ścian (`WallCutaway`). Nagranie mp4 z Play Mode, pomiar wydajności.
- Naprawy wykryte testami i przeglądem: fazowanie gubiło materiał lic kamieni (czarne bloki), kolizje drzwi i kraty zamykały otwory, rekwizyty w ścianach, krata ponad murem, rdzeń schodów zasłaniał stopnie, podkład portalu zamykał otwór, cienie wszystkich świateł punktowych (koszt ×3).
- Katalog animacji niezależny od ras i próba retargetingu biblioteki Quaternius UAL przygotowane; próba NOT RUN do czasu pobrania plików przez właściciela.
- Raport `reports/U04/index.html`, paczka `exports/review/U04_REVIEW.zip`.

## U03-ATLAS · 24 bazy, moduły i test animacji · 08.12.2026

- Character Atlas `Scenes/Lab/U03_CharacterAtlas.unity`: 24 sloty (23 bazy + czerwony znacznik wilkołaczki), linijki 0–3 m, wspólne światło, widoki przód/bok/tył, zoom strategiczny/taktyczny/bliski/twarz bez sztucznego limitu, klipy, tony, warianty twarzy.
- Nowe bazy F2: wilkołak M, ogr, ogrzyca. Odświeżenie F2 na tych samych referencjach: człowiek M/K, orczyca, nieumarły M/K, krasnoludka, gnom M/K. Wysokie elfy pozostały w wersji U03, bo próba F2 nie była lepsza.
- Naprawy importu: wagi blend shapes twarzy w prefabach zerowane (Unity importował 100 → „pudełkowe” usta we wszystkich bazach od U03). Granice SkinnedMeshRenderer dopasowane do pozy bind (wcześniej odcinanie przy kadrze z bliska).
- Moduły: ogon bykoluda (Tail1–4 na Hips, TailSway, przenikanie ≤ 2,7 %). Irokez i broda trolla (kość Head, 0 %).
- Pomiar wariantów twarzy: kształty są lokalne, ale za słabe (REVISE).
- Test metody animacji na orku: 30 kości palców w Humanoid, IK, 9 klipów, nagrania PRZED/PO z Unity (kamera bliska i 2.5D). Obecne klipy oznaczone jako TECHNICAL PLACEHOLDER. Audyt metod i licencji: `docs/ANIMATION_AUDIT.md`.
- Macierz 24 baz × 8 kategorii, testy U03AtlasTests. Raport `reports/U03-ATLAS/index.html`, paczka `exports/review/CHARACTER_ATLAS_REVIEW.zip`.
- U04 (modularne lochy) przygotowany w BACKLOG, nie rozpoczęty.

## U03F · bazy F2: trolle i taureni · 08.12.2026

- Troll M, trollica, tauren M i taurenka F2 w Unity (`Art/Characters/U03F`), approved=false; poprzednie wersje zarchiwizowane lokalnie.
- Referencje z plansz właściciela bez przerysowania: ramiona odsunięte w 2D z oryginalnych pikseli, dwa palce u stóp trolli, łuki pach.
- Pipeline `u03f_run.py` z checkpointem po etapie, pomiarem RAM/VRAM, kontrolą topologii przed riggingiem i jawnym `promote`.
- Detal całej postaci 2,04–2,41 (U03 0,97–1,24). Nagrania 7 klipów, arkusze QA, porównanie U03/F1/F2.
- Raport `reports/U03F/index.html`, paczka `exports/review/DUNGEON_SOVEREIGN_U03_FINAL_REVIEW.zip`.

## U03 · Neutralne bazy ras V2 · 08.12.2026

- 22 z 24 neutralnych baz (12 ras × M/F) w Unity: osobne referencje pojedynczej postaci z koncepcji GD → Pixal3D 30k/1024 bez remeshu i re-bake → rig keep, 7 klipów, matowy materiał, 6 tonów skóry przez maskę, 5 proceduralnych blend shapes twarzy.
- Wilkołaczka i ogrzyca: BLOCKED_REFERENCE. Macierz PASS/REVISE/BLOCKED/NOT RUN w raporcie.
- Naprawa zwisu ramion w klipach dla baz z rękami wysuniętymi do przodu; FBX w pozie spoczynkowej; poza T/A w Race Lab z bindpose.
- Race Lab `Scenes/Lab/U03_RaceLab.unity`, testy U03RaceBaseTests (EditMode 26/26). PlayMode 1/2 — błąd testu U02 sprzed U03.
- Raport `reports/U03/index.html`, paczka `exports/review/DUNGEON_SOVEREIGN_U03_REVIEW.zip`.

## U02-RECOVERY · audyt regresu jakości postaci · 07.12.2026

- Produkcja U02 wstrzymana decyzją właściciela i GD; praca U02 zachowana jako materiał roboczy odrzucony jakościowo.
- Audyt w identycznych warunkach: przyczyną regresu był etap obróbki (remesh + QuadriFlow + wygładzanie, prostowanie ramion o 69°, ponowny bake, słaba referencja neutralna), nie generator, budżet ani Unity.
- Test: szkielet dla oryginalnej siatki orka U01 bez upraszczania (wagi przez siatkę pomocniczą) — detal zachowany w 6 klipach; nagrania mp4.
- D-013: zatwierdzony kierunek techniczny. Nowy etap `keep`, poprawki landmarków, narzędzia audytu i nagrań, paczka REVIEW dla identyfikatorów Uxx-NAZWA.
- Raport `reports/U02-RECOVERY/index.html`, paczka `exports/review/DUNGEON_SOVEREIGN_U02-RECOVERY_REVIEW.zip`.

## U00 + U01 · Studio Unity i pierwsze bazy ras · 07.12.2026

- Silnik zmieniono na Unity 6 URP (D-012). Godot zostaje archiwalnym prototypem; Godot MCP wyłączony z kopią do przywrócenia. Unity MCP otrzymał poprawną ścieżkę projektu.
- Cztery bazy ras (człowiek, ork, nieumarły, wilkołak) z Pixal3D, oczyszczone w Blenderze, zaimportowane do Unity: materiały URP, prefaby, definicje ras, scena staging, natywne ujęcia, 16 testów i `tools/test-unity.ps1`.
- 23 koncepcje U01: biomy, wejścia i wnętrza lochów, plansza świata, lekkie, średnie i ciężkie zestawy, broń oraz progresja jakości. Raport `reports/U01/index.html`, paczka `exports/review/DUNGEON_SOVEREIGN_U01_REVIEW.zip`.
- Dokumentacja, skill ds-unity-test, .gitignore Unity, filtr Git czyszczący identyfikatory konta Unity, eksport raportów dla identyfikatorów Uxx.

## ART-004 · 05.12.2026

- Trzy rodziny koncepcyjne z odrębną architekturą, kulturą i obsadą. Siedemnaście plansz obejmuje również osobne rasy, sloty pancerzy, uzbrojenie i progresję tej samej postaci.
- Karta ART-004 pozwala porównać rodziny i przekazać decyzję w sprawie pojedynczego elementu. Eksporter przygotowuje paczkę z pełnymi planszami i dowodami.
- Ustalono kolejność akceptacji koncepcji i modeli oraz wymagania dla modularnych bohaterów. Gra i kamera pozostają na wersji S01A.

## Studio 0.3 · 05.12.2026

- Pierwsza komnata startowa, moduły oryginalnego zestawu kamiennego, pięć figur drużyny i boss. Dodano kamerę, podgląd konstrukcji, rozbiórkę, cofnięcie i kontrolę osiągalności celu.
- ART-002 na podstawie dwóch zatwierdzonych obrazów, raport SPRINT-01, porównanie materiału, nagranie z Godota i pomiary na RTX 5080. Odbiór wizualny i grywalności pozostaje otwarty.
- Publiczne repozytorium i współdzielony workflow zgodnie z D-011.

## Studio 0.2 · 05.12.2026

- Integracja Godot i Blender MCP, próba GLB, techniczna siatka, trzy koncepcje ART-001 i lokalne karty decyzji.

## 05.12.2026 · S01A
- Obserwatorium Ćmy, ART-003, sześć oryginalnych teksturowanych postaci, przęsła, skrzynia, dwie malarskie tekstury skały i nowy zestaw modułów.
- Dynamiczna kamera strategiczna, obrót ŚPM i Q/E, nachylenie, płynny zoom, ruch względem widoku, prezentacyjne odsłanianie jednostek oraz rozbiórka z dowolnej strony.
- Regresje logiki i zdarzeń viewportu, czysty import, MP4 z silnika oraz próby Compatibility i Forward+ na RTX 5080.
- Osobna karta SPRINT-01A i automatyczny, weryfikowany eksport ZIP dla Game Directora.

## ART-005 · 06.12.2026
- Sześć porównań z ART-004, dwie pary kontrolne przy tym samym seedzie i pomiar zachowania twarzy po założeniu wyposażenia.
- Osobna karta odbioru, bezstratne ilustracje i lokalna paczka dla Game Directora. Udokumentowano dostępne metody i wymagania dwóch alternatyw.

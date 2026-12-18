## CODEX CP062 · otwarte

GP-003 • parytet porażki i rezerwy w Play Mode. GP-001 • test portretów. AUD-07 • odsłuch rytuału po lokalnym imporcie. 3D i ANIM • sprawdzić 88 krawędzi i 86 próbek poniżej progu, bez automatycznych napraw.

# Roadmap — gated, not dates

**Od U00 (07.12.2026) produkcja w Unity 6 URP.** Pozycje S02–S06 opisują zakres projektowy niezależny od silnika; implementację budujemy od zera w Unity, bez migracji kodu Godota.
S00 zamknięty. Właściciel wybrał C + A i HYBRID 05.12.2026.
S01 · właściciel skierował oprawę i kamerę do poprawy. S01A · nowa komnata i kamera przekazane do odbioru. Cztery grupy decyzji S01A pozostają otwarte. S01-PLAYABLE oczekuje na wynik poprawek.
S02: data-driven units/skills, one faction roster and 5 persistent role heroes; movement/pathfinding, encounter start/end; test roles and reproducibility.
S03: boss threat, heal/interrupt/AoE/taunt, trap, tactics change; combat log and scripted user challenge. Establish loop.
S04: two real loot alternatives, BiS demand, actual drop/equip and repeat run; influence/repair cost toy model, scout preview; test no duplication, demand class bias and no role violations. First vertical slice milestone.
S05: approved art/UI/VFX/audio, campaign/skirmish shell, player power/intervention, balancing through seeded simulations and UAT.
S06+: rival dungeons, two factions, guilds, scouting/knowledge, pacts and councils, capture/corruption, tiers and keys in separate increments, campaign graph with branching fortress route, named world champions, additional rosters/raids. Define scope in separate owner decisions. Multiplayer post-singleplayer.
Each sprint requires plan, acceptance tests, actual evidence, decision report, handoff and commit checkpoint. Stop at gate, no blind multi-sprint work.

05.12.2026 · Właściciel zatwierdził C + A oraz D-010 HYBRID. S01 obejmuje pierwszą interaktywną komnatę, bez implementacji systemu trudności.

## ART-004 · odbiór koncepcji
Bieżąca bramka obejmuje 17 plansz 2D. Ocena osobno dla komnat, obiektów, postaci, ras, pancerzy, uzbrojenia i progresji. Po uzyskaniu decyzji należy zapisać wybrane ID, uwagi i elementy MIX. Utworzenie referencji indywidualnych dotyczy tylko zaakceptowanych składników. Rozbudowa sceny, generacja siatek i S02 pozostają wstrzymane.

## ART-005 · aktywna bramka
Do decyzji właściciela jest sześć obrazów kalibracyjnych i ich elementy. Pojedyncza dalsza próba modelu wieloreferencyjnego albo referencja produkcyjna dla wybranego obiektu wymaga odpowiedniej zgody. Zachować atlas ART-004 i scenę S01A.


## ART-005 / pilot orka · 06.12.2026
Próba pojedynczego orka zakończona. Odbiór modelu przed kolejnymi rasami. Następne priorytety po zgodzie to werewolf i undead_dark; osobne rodziny anatomii i kontrola T-pose.

## U00 · studio Unity · 07.12.2026 · zrealizowane
Preflight narzędzi, dokumentacja i workflow pod Unity, .gitignore i filtr identyfikatorów chmurowych, wyłączenie Godot MCP, `tools/test-unity.ps1`, skill ds-unity-test, raport/eksport dla identyfikatorów Uxx.

## U01 · pierwszy pakiet produkcyjny · do odbioru
Cztery bazy ras w Unity (Human, Orc, Undead, Werewolf): prefaby URP, dane ras, scena staging, testy. Koncepcje: 3 biomy, 3 wejścia lochów, 3 wnętrza, plansza świata; 3+3+3 zestawy pancerzy, 3 zestawy broni, plansza progresji. Raport reports/U01/index.html.

## U02 · propozycja (wymaga decyzji właściciela po U01)
1. Dla zaakceptowanych baz ras: ręczna retopologia, oddzielenie włosów/zarostu/przepaski, korekta T-pose, korekta jasności albedo, szkielet i wagi (rodziny Humanoid, Massive, Gaunt, Digitigrade) oraz test deformacji.
2. Pierwsza próba modularna: jedno ciało, dwa wymienne sloty i jedno mocowanie broni z wybranego zestawu U01.
3. Biom i loch wybrane przez właściciela: indywidualne referencje produkcyjne modułów. Rozgrywka (S02) dopiero po bramkach art.

## U02 · wstrzymane 07.12.2026 (jakość odrzucona)
Zrobione technicznie i zachowane jako materiał roboczy: Character Lab, scena Lineup, dane wyglądu i ekwipunku, przedmioty modularne, kamera trzech poziomów, testy U02. Modele ciał U02 (orki, troll, wysoki elf) odrzucone; mroczna elfka, goblin, krasnolud nie przeszły pipeline. Nie kontynuować bez bramek.

## U02-RECOVERY · aktywne · stop na GATE 1
1. GATE 1 — referencje produkcyjne neutralnych ras od GD → akceptacja właściciela. Nie generować referencji przez FLUX.
2. GATE 2 — jeden ork z Pixal3D, ocena surowego modelu w warunkach audytu.
3. GATE 3–4 — etap `keep`, korekta wag barków, nagrania klipów, porównanie z U01; włosy i ubiór rozdzielone od ciała.
4. GATE 5 — modularne fryzury i ekwipunek bez przenikania (ponowne dopasowanie przedmiotów do nowej bazy).
5. GATE 6 — kamera i wydajność (1/20/50/100/200), dopiero potem LOD.
Decyzje otwarte: U02R-POC-U01, U02R-AUTORIG.

## U03 · bazy ras V2 · do odbioru
Zrobione: 21 z 24 baz w Unity (Pixal3D z osobnych referencji pojedynczej postaci, etap keep, 7 klipów, 6 tonów skóry przez maskę, 5 proceduralnych blend shapes twarzy), Race Lab `Scenes/Lab/U03_RaceLab.unity`, testy U03. BLOCKED_REFERENCE: werewolf_f, ogre_f (2 próby referencji każda); minotaur_f — referencja do oceny. NOT RUN: fryzury i zarost jako osobne siatki, oddzielenie ubioru (przepaska zlana z ciałem → maskowanie ciała), LOD, szkielety digitigrade/kopyt (nogi traktowane jak humanoid).
Następne po decyzji właściciela: (1) poprawki baz REVISE wg macierzy raportu (nowe ujęcia referencji bez włosów/pięści, łuk przedramienia w Attack u cienkich ramion, barki orka); (2) referencje dla baz BLOCKED; (3) pierwsza fryzura i zarost jako osobne siatki dopasowane do czaszki jednej bazy; (4) LOD po akceptacji LOD0.

## U03F · bazy F2 · do odbioru
Zrobione: troll M F2R2, trollica F2R2, tauren M F2R2, taurenka F2R3 w `Art/Characters/U03F/` (approved=false); wilkołak M E_proj jako dowód metody. Raport `reports/U03F/index.html`.
Osobny backlog (poza bieżącą iteracją):
- **Taurenka — włosy w bazie:** włosy i warkocze zlane z siatką (2 próby neutralizacji w 2D nieudane); pasma na barkach rozciągają się w Cast/Attack. Potrzebna referencja bez włosów i fryzura jako moduł.
- **Ogon taurenów do animacji:** brak kości ogona; tauren M bez ogona w referencji. Propozycja: modułowa siatka ogona z 3–4 kośćmi przypięta do Hips (decyzja U03F-TAIL).
- **Trollica:** resztki tekstury grzebienia na górze pleców; **troll M:** ciemna plama przepaski na pośladkach.
- **Szkielety digitigrade/kopyt:** nogi taurenów na szkielecie humanoidalnym.
Następne: logowanie Unity Hub → Race Lab U03F, ujęcia, lineup, testy (LODGroup U02 w PlayMode); potem wilkołaczka, wilkołak, ogrzyca, ogr tym samym pipeline.

## U03-ATLAS · 24 bazy, moduły, test animacji · zamknięty (GD: ACCEPT_WORKING, 08.12.2026)
Zrobione:
- Character Atlas `Scenes/Lab/U03_CharacterAtlas.unity`: 24 sloty, najlepsza wersja każdej bazy, jawny znacznik brakującej wilkołaczki, linijka wysokości, widoki przód/bok/tył, zoom strategiczny/taktyczny/bliski/twarz bez limitu, klipy, tony, warianty twarzy.
- Bazy F2 w Unity:
  - z poprzedniego etapu: wilkołak M, ogr M, ogrzyca;
  - nowe: odświeżone F2 na tych samych referencjach (człowiek M/K, orczyca, nieumarły M/K, krasnoludka, gnom M/K); wysokie elfy zostają w U03, bo F2 nie było lepsze.
- Naprawy importu: wagi blend shapes twarzy = 0 (wcześniej 100, stąd „pudełkowe” usta) i granice SkinnedMeshRenderer dopasowane do pozy bind (wcześniej odcinanie przy kadrze z bliska).
- Test modułów:
  - ogon bykoluda na własnych kościach Tail1–4 przypiętych do Hips, przenikanie ≤ 2,7%;
  - irokez i broda trolla na kości Head, 0% przenikania.
- Pomiar wariantów twarzy: lokalne, ale prawie niewidoczne (3–23 mm, BrowHeavy i NoseBroad trafiają obok pyska). Ocena: REVISE.
- Test metody animacji na orku: 30 kości palców w Humanoid, IK nóg i ręki, 9 klipów, nagrania Unity PRZED/PO. Audyt: `docs/ANIMATION_AUDIT.md`.
- Macierz 24 × 8: `reports/U03-ATLAS/data/matrix.json`.

Otwarte (osobny backlog):
- **Wilkołaczka:** BLOCKED. Potrzebna tablica referencyjna od właściciela lub GD; 3 metody FLUX nieudane.
- **Taurenka:** włosy w siatce. Potrzebna referencja bez włosów, a fryzura jako moduł.
- **Animacje produkcyjne:** wybór metody (biblioteka CC0 lub Mixamo pobrana ręcznie przez właściciela, plus poprawki w Blenderze), potem rodziny broni.
- **Palce dla pozostałych baz:** metoda z testu orka, po akceptacji metody.
- **Wilkołak:** szkielet digitigradowy (segment śródstopia), test.
- **Warianty twarzy:** zastąpić landmarkami per rodzina albo modułami (żuchwa, kły, uszy, rogi).
- **Ogry:** dłonie, twarz kreskówkowa, plama na plecach ogrzycy; nowa referencja malowana jak plansze właściciela.
- **Wysokie elfy M/K:** nowa referencja (miękka twarz, wtopione białe włosy elfki).
- **Krasnolud M, mroczne elfy, gobliny:** tekstura 1024; odświeżenie F2 po akceptacji kierunku.
- **Orczyca:** sylwetka zbyt ludzka, kucyk w siatce.
- **Zdeformowane dłonie** (ogry, nieumarła, krasnoludka) i **tekstury** (miękkie twarze, smugi).
- **Materiały skóry i futra:** dopracowanie shadera (subsurface, futro).
- **Produkcyjne fryzury i zarost** jako moduły (z referencji, nie proceduralne pasma).
- **Kości anatomii ras:** digitigrade wilkołaka, palce wszystkich baz, ogon i uszy.
Wszystkie obecne klipy: TECHNICAL PLACEHOLDER. Atlasu nie regenerujemy (decyzja GD).

## U04 · modularne środowisko lochów · DO ODBIORU (08.12.2026)
Zrobione: 31 modułów krypty DI-2 (siatka 2 m, prefaby, kolizje, gniazda świateł), scena `Scenes/Dungeon/U04_CryptDemo.unity` (wejście, korytarz, komnata boczna, komnata bossa, drużyna 5 + boss), kamera 2.5D z ukrywaniem ścian, testy U04CryptTests 10/10, raport `reports/U04/`.
Otwarte:
1. Próba biblioteki Quaternius UAL 1 + 2 na 6 rasach (NOT RUN: pobranie przez właściciela → `U04AnimLibraryBuilder.BuildCatalog()` + `Trial()`; nagranie; ocena człowieka; korekty szkieletów ras).
2. Bramki ART-004 krypty (CRYPT-STYLE, CRYPT-KIT) – decyzja właściciela.
3. Poprawki z porównania ref ↔ model: płomienie pochodni i koksowników jako VFX (cząsteczki), gęstsza grupa kryształów, okucia i rama drzwi, szczyt łuku, proporzec zamiast prostokątnego sztandaru.
4. Sklepienie/sufit i LOD dla bliskiej kamery; warianty ścian (spękane, z korzeniami), dodatkowe pułapki.
5. NavMesh (pakiet AI Navigation – instalacja po zgodzie).
6. Narzędzie budowy lochów przez gracza na `DungeonGrid` (później, po vertical slice).

## U05 · Dungeon Architect · DO ODBIORU (08.12.2026)
Zrobione:
- budowa HYBRID (16 sal, korytarze, przejścia, rotacja, cofanie);
- 13 synergii i specjalizacje;
- progresja definiowana przez gracza z walidatorem;
- tryby przygotowania i wyprawy;
- drużyna 5 baz na NavMesh przechodzi oba lochy demonstracyjne;
- 7 VFX;
- 8 postaci legendarnych jako dane i domena Króla Śmierci;
- fundament raidu (docs/RAID_DESIGNER.md);
- 36 koncepcji;
- audyt 37 baz.
Testy: 68 EditMode i 5 PlayMode PASS. Raport `reports/U05/`.

Otwarte:
1. Wybory właściciela: kierunek krypty (A, B, C lub MIX), warianty Króla Śmierci, Łowcy i Króla Wojownika, ARCHITECT-CORE.
2. Dokończenie 13 koncepcji (4 archetypy, 6 plansz Króla Śmierci, 3 kierunki HUD). Generacja przerwana przez brak RAM, wznowienie po decyzji.
3. Reprezentatywna poprawka dłoni ogra i głowy orka bez remeshu (NOT RUN), potem pozostałe PILNE z audytu.
4. Animacje: biblioteka Quaternius UAL (BLOCKED, pobiera właściciel), retargeting według `AnatomyFamily`.
5. Walka w wyprawie zamiast pauzy, docelowy HUD (UI Toolkit) po wyborze kierunku, balans synergii i kosztów.
6. Raid Designer: walidator ról i skrzydeł, symulacja grupy 10/20/25, edytor skrzydeł.
7. Pomiar wydajności widoku Architekta i nagranie wideo z Play Mode (NOT RUN w U05).

## U06 · VISUAL FIRST · DO ODBIORU (08.12.2026)
Zrobione:
- Death Sovereign: 2 rundy, MIX, REVISE i 3 nowe warianty z rekomendacją A;
- 5 koncepcji środowisk;
- pakiet dialogów EN/PL;
- 44 próbki głosu (Qwen3-TTS EN, Chatterbox PL);
- raport zasobów GPU/RAM.
Testy Unity: EditMode 68 i PlayMode 5, PASS. Raport `reports/U06/`.

Otwarte:
1. Wybór wariantu Death Sovereign (DS2), potem referencja produkcyjna przód/bok/tył, a po akceptacji model 3D (TRELLIS.2 lokalnie, Blender).
2. Odsłuch głosu i decyzja VOICE-ORTHAN; import do Unity (AudioClip, dane dialogów, wyzwalacze, mikser „Voice”).
3. Wybrane środowisko do sceny Unity: nowe moduły (posągi, sarkofagi, sklepienia) i oświetlenie.
4. Poprawki postaci z audytu U05 (ogr, ork, krasnoludka, nieumarła): NOT RUN w U06. Scena lineup na koniec prac nad postaciami.
5. Brakujące koncepcje U05: 4 archetypy, Król Wojownik, HUD.
6. Lokalny ASR (np. Whisper) do automatycznej kontroli zrozumiałości próbek: opcjonalnie, wymaga zgody na instalację.

## U07 · VISUAL PRODUCTION · CZĘŚCIOWO, DO ODBIORU (09.12.2026)
Zrobione: U07D sala tronowa, U07E trasa domeny (4 lokacje w jednej scenie), U07F wyposażenie sztywne 20/9 zestawów, U07G Voice Factory A/B/C EN/PL, U07H Music Director (bez scen), koszty i GPU guard, U07A referencja DS3 (ART REVIEW REQUIRED).
Pozostało:
1. Decyzje właściciela z raportu U07 (VOICE-U07, DS3-REF, ENV-U07, EQUIP-U07, ANIM-SOURCE).
2. U07B model 3D DS: spójny arkusz front/bok/tył z hełmem MASTER → TRELLIS.2/Pixal3D → Blender (części: miecz, hełm, płaszcz, pancerz), UV, PBR, LOD, prefab URP, porównanie z referencją, akceptacja.
3. U07C rig + 15 animacji (BLOCKED: biblioteka CC0/Mixamo pobierana przez właściciela), kalibracja chwytu broni.
4. U07F pancerze skinned (napierśniki, rękawice, pasy, spodnie, buty, peleryny), topory dwuręczne, tarcze, kołczany; nadpisania socketów dla ogra, trolla, gnoma.
5. U07G dubbing 80 kwestii wybranym głosem i import do Unity; U07H VFX aureoli i mgły, światło mniej monochromatyczne, Music Director w scenach, film z rozgrywki, cinematic PoC.
6. U07I build gracza, pomiar FPS/pamięci w buildzie, LOD modułów tronu (~2 mln trójkątów).
## U08 · ART OVERHAUL & VISUAL QUALITY RECOVERY · DO ODBIORU (09.12.2026)
Stan na zamknięcie: punkty 1–3 i 5–7 wykonane (ART REVIEW REQUIRED). Punkt 4 (U08E) i animacje docelowe są BLOCKED do pobrania biblioteki CC0. Szczegóły w HANDOFF.md i reports/U08.

Zrobione:
- U08A: audyt pipeline'u i ras.
- U08B (część): benchmark DS TRELLIS kontra Pixal.
- U08C (część): DS v0 w Unity.
- Struktura świata: ConflictSide i CharacterProductionCategory.
- Zoom kamery do 180 m.
- Plan Nekropolii.
Do zrobienia:
1. U08B/G: TRELLIS dla posągu, tronu, bramy i filara, potem Blender i prefaby URP; arkusze porównawcze (koncept / źródło / obróbka / Unity).
2. U08C: osobny miecz DS na sockecie, ciało bez miecza, wersje z bronią i bez, rig. Animacje BLOCKED: biblioteka CC0 pobierana przez właściciela.
3. U08D: drużyna (tank, healer, łotrzyk, mag, łowca, gwardia DS) z referencji na bazowych ciałach; najpierw kompletna postać, potem zestaw, potem części.
4. U08E: poprawki atlasu ras (rozstaw nóg, twarze, dłonie, ogrzyca, masa trolla). WIP krasnoluda i trolla zostaje nietknięty.
5. U08F/K: Nekropolia w skali (sale 15–80 m), NavMesh, testy kamery; U08H światło i VFX; U08I animacje.
6. U08J: dubbing DS (80 kwestii EN/PL, profil B) i głosy legend i ras.
7. U08L: QA, build, profilowanie, koszty, raport, ZIP.

### U08 · nowe pozycje (09.12.2026)
- [ZAMKNIĘTE 09.12.2026] `U03F/HumanMale` „zgięta prawa noga”: to artefakt podglądu w edytorze (`AnimationMode.SampleAnimationClip` i surowy `PlayableGraph`), nie błąd gry. Animator z kontrolerem rasy gra klipy poprawnie. Arkusze klipów korzystają teraz ze ścieżki gry, a tank i łowca grają własne klipy HumanMale. Otwarte pytanie techniczne (niski priorytet): dlaczego próbkowanie bez kontrolera daje inny wynik tylko dla klipów HumanMale.
- [U08I] Szata maga: opcja `--skirt` usunęła rozciąganie panelu między nogami. Przy rąbku zostaje drobny pas; docelowo kości spódnicy albo cloth.
- [U08I] Docelowa biblioteka animacji (CC0) BLOCKED: pobiera właściciel do `inbox/anim/quaternius`. Dopiero potem poprawka pozy spoczynkowej baz (`u08_leg_fix.py`) z zachowaniem nazw take'ów.
- [U08D] Tarcza tanka jako osobny asset na sockecie; po akceptacji kompletnych postaci podział na zestaw i części (MODULAR_HERO).
- [U08F] Kopuła rotundy, sklepienie krypty i posadzki: moduły produkcyjne (referencje → TRELLIS) zamiast blockoutu. Ściany boczne Wielkiej Sali są już z przęseł; ściana szczytowa jeszcze nie.
- [U08F] Pozostałe sale Nekropolii (most, dziedziniec) dopiero po ocenie rotundy i krypty przez właściciela.
- [U08J] Głosy legend i ras: 8 tożsamości × calm/combat × EN/PL. Wybór seeda według niższej mediany F0 (`voices_pick.json`). Odsłuch NOT RUN, wymaga właściciela.

### U09 · nocna produkcja Meshy (10.12.2026)
Zrobione (ART REVIEW REQUIRED):
- 12 przywódców ras i Lordowie Krypty 002–006 w Unity. Rig Meshy, awatary Humanoid, lineup v3, wideo z Play Mode.
- 11 stworów nekropolii w Unity: lineup i wideo. Upiór (wraith) ma status MODEL_READY.
- Zbrojownia: 17 broni, tarcz i zbroi w Unity (U09ARM), plansza armory_v1.
- Bohaterowie: drużyna U08 (tank, healer, łotrzyk, mag, łowca) w wersji Meshy premium. Referencje przód i tył są gotowe; trwa generacja i rig.
- Ledger Meshy oraz `reports/U09/data/night/` (QUEUE / RESULTS / COSTS / ASSET_MANIFEST).

Do zrobienia:
1. [U09-NIGHT] Właściciel potwierdza warunki licencji Meshy dla publicznego repo. Do tego czasu binaria są lokalne.
2. [U09-NIGHT] NEEDS_CLOTH_SEPARATION: LDR-HELF, LDR-WELF, LDR-UNDEAD, CRYPT-002, CRYPT-004, CRYPT-007 (długa szata z ref6), ARM-SHOULDERS. Szaty bohaterów jako osobne siatki z Cloth.
3. [U09-NIGHT] Rig: upiór (lokalny rig w Blenderze), kości skrzydeł gargulca, palce przywódców niepełne (0–30 kości).
4. [U09-NIGHT] Sockety broni zbrojowni na przywódcach i bohaterach: Grip, IK dwuręczny. Kontrolery per rasa.
5. [U09-NIGHT] Death Sovereign (DSM). **Zrobione w checkpoint 19 (ART REVIEW REQUIRED):**
   - prefab z peleryną Cloth i ostrzem;
   - materiał v2 (ciemna stal);
   - Death na podłodze;
   - scena tronowa z intro PL/EN, aurą i przywołaniem.

   Zostaje:
   - puszczenie ostrza przy śmierci;
   - siatka sim peleryny i zapięcia, LOD1–3, testy B–G;
   - odbiór artystyczny właściciela;
   - ~~ewentualne przyciemnienie bazy peleryny~~ (granat v4, CP019);
   - ~~początek wstawania~~ (CP020: Meshy Sit to Stand, kolana równoległe).

   **CP020 (krytyczna poprawka GD, ART REVIEW REQUIRED):** peleryna dopasowana (refit r3, klamry, pod naramiennikami), bramka animacji g4, intro v5 PL/EN, reel przeglądu.
   Zostaje po CP020:
   - ACCEPT_ART właściciela: peleryna r3, lista ACCEPT/REJECT animacji, intro v5;
   - decyzja GD o biegu (obecnie ciężki chód ×1,6) — ewentualnie dedykowany klip biegu z wielkim mieczem;
   - metryka kolan w bramce (knee_over_feet myli stopy złączone z rozchodzeniem); reset harnessu na granicach segmentów;
   - przejście wstanie→przemowa obniża biodra o ~7 cm (stopy klipu Speech niżej).
6. [U09-NIGHT] Void Lord: szata jako osobna siatka Cloth i indywidualna broń (model jest w Unity, CRYPT-007). Widoki z tyłu CRYPT-005/006, pozostali lordowie z backlogu (Plague, Archlich, Soul, Beast).
7. [U09-NIGHT] QA światła: rendery Unity są chłodniejsze niż miniatury Meshy (niebieski rim i wygładzenie). Zbrojownię renderujemy już z neutralnym rimem.
8. [U09-NIGHT] Bramka geometrii A–D dla przywódców i bohaterów (CHARACTER_GEOMETRY_STANDARD).

### U09 · GLOBAL CHARACTER EQUIPMENT STANDARD (GD, 10.12.2026)
Standard: `docs/CHARACTER_GEOMETRY_STANDARD.md` (sekcja EQ). Audyt: `tools/blender/u09_equipment_audit.py` + `tools/art/u09_equipment_classify.py`, wynik w `reports/U09/data/equipment_audit.csv` (35 modeli).

**Zrobione w CP021 (ART REVIEW REQUIRED):**
- runtime: `HeadgearMount` (`Equip` / `Unequip` / `Swap`, konflikty włosów i uszu, kontrola RIGID), `VisorHinge`, `EquipmentRigidity`;
- testy EditMode `U09HeadgearTests`;
- demonstracja HERO-TANK z hełmem i bez, BEFORE/AFTER, wideo bramki EQ.

**Naprawy istniejących modeli (bez automatycznej regeneracji, najpierw Blender):**
1. **P1 · bohaterowie MMORPG z hełmem: niezależna głowa + hełm.**
   - HERO-TANK: zrobione (demo).
   - Kolejne hełmy bohaterów powstają już według nowego standardu Meshy.
2. **P2 · nakrycia głowy postaci niezdejmowalnych: przepięcie wag hełmu lub korony na łańcuch Head w Blenderze**, ponowny audyt (< 1 %). Postaci:
   - CRYPT-003, 004, 005, 006 (NEAR-RIGID 2,1 %);
   - LDR-DWARF, LDR-GNOME (gogle), LDR-GOBLIN (gogle), LDR-HELF, LDR-HUMAN, LDR-UNDEAD, LDR-WELF;
   - CRE-ARMORED-ELITE, CRE-FROST-KNIGHT, CRE-UNDEAD-GUARD;
   - DSM (korona-hełm).
3. **P2 · naramienniki (17 modeli, p95 10–41 %):** osobne sztywne naramienniki w socketach `ShoulderRight` / `ShoulderLeft` albo kość pomocnicza.
   - Kolejność: bohaterowie MMORPG → bossowie / Crypt Lords → elity.
4. **P3 · kaptury** (CRYPT-002, CRE-NECROMANCER, CRE-SKEL-ARCHER): kaptur SKINNED z miękkim przejściem na szyję, przegląd z bliska przy obrocie głowy.
5. **P3 · deformacja czaszki u postaci bez nakrycia:** wagi czaszki nad żuchwą na łańcuch Head. Mimika NOT AVAILABLE: modele Meshy nie mają blendshape'ów ani kości szczęki.

**Zrobione w CP022 (GD REVIEW CP021, ART REVIEW REQUIRED):**
- automatyczna naprawa sztywnych stref (`RigidRegionRepair` + `tools/unity/u09/U09RIG.cs`) na 35 prefabach Meshy: sztywna czaszka i korona, uśrednione wagi metalowych płyt barków. Wynik w `SK_<prefab>_EQR.asset`, źródłowe FBX nietknięte. Korona p95 mediana 0,102 → 0,000 (28/35 < 1 %), płyty barków 0,236 → 0,090. To naprawa TYMCZASOWA wagami; cel pozostaje: niezależne siatki;
- wspólny kontroler bohaterów `AC_U09_Hero_Shared` (Quaternius UAL CC0, root wypalony) i `HeadPosture` (−20…+12°): pochylenie głowy w Idle 38° → 12°;
- skala: 35 prefabów Meshy poprawionych o −6…−47 % (pomiar z wypalonej siatki, nie z bounds renderera); `U09LDR` naprawiony;
- rejestr kredytów Meshy uzupełniony (CP020 9 kredytów = 3 × animate_model DSM).

**Zostaje po CP022:**
1. **P1 · Blender re-rig stawu głowy:** LDR-DWARF, CRE-GARGOYLE, CRE-ICE-CONSTRUCT (staw Head na wysokości szyi).
2. **P1 · HERO-TANK:** broda jako osobna siatka (sztywna czaszka strzępi zrośniętą brodę; naprawa głowy odrzucona w QA).
3. **P2 · decyzja GD:** kanoniczna tabela wysokości ras (dane ras / `U09LDR` kontra tabela M/K w `tools/local_ai/u03_produce.py`), potem jedno `U09HGT.FixScale`.
4. **P2 · audyt proporcji baz ras** (nogi, barki, głowa: `reports/U09/data/pose/heights_after.csv`) i spójność wizualna z Meshy, obie płcie.
5. **P2 · `AC_Library`:** idle to `Swim_Idle_Loop` (błąd mapowania).
6. **P3 · DSM (Mixamo):** spojrzenie w idle ~25° w dół (postawa bojowa); do decyzji GD.
7. **P3 · mimika:** standard twarzy (Jaw, oczy, 15 wizemów, `face_rig` w manifeście) zapisany w `docs/CHARACTER_GEOMETRY_STANDARD.md`; wdrożenie przy nowych postaciach.

**Zrobione w CP023 (GD REVIEW CP022, ART REVIEW REQUIRED):**
- wycofanie wadliwej naprawy głowy CP022 i bramka v3 (0/35 z gorszą twarzą lub koroną; 19 napraw głowy, 10 napraw płyt); dane `reports/U09/data/pose/rig_repair_v3.json`;
- HERO-TANK-B: hełm bez przebić w 4 pozach testowych (36/47/30/36 → 0), `helmet_tank_b.json`;
- przeniesione stawy głowy LDR-DWARF, CRE-GARGOYLE, CRE-ICE-CONSTRUCT; dwugłowy ogr z `MultiHeadRig`;
- `race_heights.json` jako jedno źródło prawdy wysokości (Unity, buildery, generator Blender, raporty);
- profile `HeadPostureProfile` i swobodny ruch głowy w walce, dialogu i interakcji;
- raportowanie LATEST ONLY (Mr. Mak, REPORT.html, LATEST.md, galeria), naprawiony link ART-005, wyjaśniona różnica 0,02 PLN.

**Zostaje po CP023:**
1. **P0-4 · osobne siatki:** naramienniki i napierśnik HERO-TANK-B (rąbek podąża za głową w skrajnych pozach), broda HERO-TANK i LDR-DWARF (twarz krasnoluda: bramka odrzuca naprawę głowy, szczyt szyi 0,46 > 0,38), korony LDR-*, hełmy elit.
2. **P1 · głowy odrzucone przez bramkę v3** (HERO-HEALER, HERO-MAGE, HERO-ROGUE, HERO-TANK-B, LDR-DWARF, LDR-OGRE, LDR-ORC i inne): wagi w Blenderze (żuchwa z obojczyków na Head/Neck) zamiast automatu w Unity.
3. **P1 · kontrolery per archetyp** (AnimatorOverrideController dla ras, klas, bossów, stworów) na bazie `AC_U09_Hero_Shared`; profile HeadPosture gotowe.
4. **P1 · wysokości ESTIMATE:** CRYPT-002…006, CRE-ARMORED-ELITE, CRE-UNDEAD-GUARD wymagają pomiaru bez hełmu; DS 3 m – decyzja GD (anatomicznie czy wizualnie).
5. **P1 · audyt i przebudowa bazowych modeli ras (obie płcie)** do standardu produkcyjnego: najpierw kilka ras, potem skalowanie.
6. **P2 · CRE-GARGOYLE:** fałszywe wykrycie „stawu przy szyi” w bramce po przeniesieniu stawu (do korekty heurystyki).


### U09 CP024 · modularny bohater (GD REVIEW CP023)
- [x] DS 3,00 m anatomicznie + weryfikacja tronu, IK, peleryny, miecza, intro (NavMesh nie dotyczy).
- [x] Pomiar zapisanych prefabów, płeć przywódczyń, uczciwy audyt bramki v3.
- [x] HERO-TANK-B MOD: ciało bazowe + 15 części, maska, `ModularOutfit`, Jaw/oczy, trzy stany, wideo ruchu z zamianą części.
- [ ] HERO-TANK-B MOD: dopasowanie hełmu SM_HERO_TANK_HELM do nowej głowy (HeadgearMount), broda jako właściwa siatka (obecnie poszarpany brzeg), szczelina naramiennik–kołnierz przy opuszczonym ramieniu, nacięcie pod pachą (maska), cienkie płetwy na końcach kołnierza.
- [ ] LOD dla postaci modularnej (116k trójkątów łącznie, ciało 60k) i atlas materiałów.
- [ ] Chwyt broni przez `WeaponGrip` (obecnie dopasowanie statyczne w pozie T).
- [ ] 13 odrzuconych głów (Blender), lip-sync na kościach Jaw, biblioteki animacji per archetyp.
- [ ] Zastosować pipeline modularny do kolejnych bohaterów (9 klas) i przywódców.

### U09 CP031 · trzech agentów i role w walce (GD-2026-12-15-003-A)
- [x] Integracja pracy Groka na gałęzi `integration/ops-cleanup-001` (cce086d) z poprawkami; kolejka `docs/ops/INTEGRATION_QUEUE.md`.
- [x] Scalenie `integration/ops-cleanup-001` z main (zgoda właściciela, CP032 → 0c40326).
- [x] Mr. Mak: pasek 9 zakładek, zakładki agentów, ARCHIWUM, kontrakt raportu i skill `ds-agent-reporting`.
- [x] Kontrakt zdarzeń audio dla Groka (v1.1 w CP032); [x] AUD-07 SfxDirector V1 (Claude, CP032, PARTIAL do COM-01); [x] AUD-08 pierwsza partia SFX (Grok, 57/58 PASS bramki; licencja INTERNAL_PROTOTYPE_ONLY).
- [x] Audyt ról w walce + naprawy: boss bez bezczynności i kitingu, zestaw healera, leczenie skalowane ekwipunkiem, balans N/H/M/M+ i ekonomii.
- [x] Przerwania z czasem reakcji, przydziałem i cooldownami (CP032: nowicjusze 67–86%, domyślni 88–93%, weterani 96–100%). [ ] Test aggro reset, COM-01 kontrakt zdarzeń walki.
- [x] VFX: Kościana włócznia, Pancerz wiary, Modlitwa skupienia (CP032, proceduralne, ART REVIEW). [ ] Animacje rzutu włóczni i modlitwy (COM-02).
- [x] Zgodność poziomów wyjaśniona (CP032, U09Parity): rozbieżność CP031 to wyprawa z 3 próbami + 12 seedów. [ ] Król Śmierci H15 / M23 (krawędź many healera), M+4 8/12 po zmianie przerwań.
- [x] Światło sali tronowej (ambient + światła walki B) i kadr kamery z pasem bezpiecznym HUD (CP032). [ ] ACCEPT_ART właściciela.
- [x] Izolacja MCP (CP032): Cursor tylko Mirli; Codex Unity MCP → DS_CF_U09. [ ] Rotacja klucza Meshy (właściciel). [ ] Synchronizacja klonów Codexa/Groka wg `docs/ops/SYNC_PLAN_CP032.md`.


### U09 CP032 · do zrobienia dalej
- [ ] AUD-08 partia 2 (Grok): telegraf, stingery, faza/szał, przywołanie, kroki kości, trafienia flesh/arrow, krótszy `sfx.boss.bone_spear.hit` (≤ 0,8 s), pętla `amb.necropolis.throne`.
- [ ] Decyzja właściciela o licencji SFX (publikacja filmów z efektami).
- [ ] Odsłuch SFX przez właściciela (lokalny film z SFX w `.local/cp032/`).
- [ ] AUDIO-CP018 Groka: brak pola `commits` w raporcie.

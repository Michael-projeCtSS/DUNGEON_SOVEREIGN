# Decision ledger — 2026-12-05
APPROVED (owner messages; implementation not implied):
- D-001 Godot 4 3D, stylized slightly dark Warcraft-inspired original alternative world. Strong race variety. Single-player campaign/skirmish first, multiplayer later.
- D-002 New rising lord; motivations chosen and evolve; initial roster from different race families; pacts lend units temporarily.
- D-003 Persistent simulated MMORPG heroes, two competing factions, 1 tank/1 healer/3 DPS for dungeons; raids later; classes/races/spec/talents/equipment, intelligence and dialogue.
- D-004 Loot tables managed by lord; BiS incentives influence class demand and strengthen winning heroes; scouting and counter-composition, difficult strategy.
- D-005 Preparation + active powers + conditional direct boss control, depending on situation.
- D-006 Respawn until abandonment or alive capture/imprisonment/corruption; takeover is difficult.
- D-007 Branching linear campaign, rival councils, intrigue and succession, named world leaders intervene; dominance vs protective fortress route with different finales.
- D-008 Owner tests and approves, ChatGPT game director, Claude/Codex alternating; no extra paid tools/API; Suno existing plan only manual export. Stefan primary, Max Blade supplementary.
- D-009 No finished graphics or balance accepted yet; actual alternatives and renders required.
- D-010 HYBRID zatwierdzone 05.12.2026 przez właściciela. Start na Normal. Rozwój, zdolności lochu i reputacja odblokowują Heroic i Mythic; wcześniejsze profile pozostają dostępne do wyboru. Mythic+ dodaje klucze, timer i modyfikatory. Rajdy są osobnym typem instancji z własnymi trudnościami. Progi i balans otwarte, implementacja odłożona.
- ART-001 C + A zatwierdzone 05.12.2026. Posadzka i strategiczna kompozycja C, ciepłe barwy, materiały i magia A. B jako inspiracja przyszłych biomów. Szczegóły modeli i proporcje nadal do odbioru.
- D-011 (produkcja), 05.12.2026. Właściciel zezwala na publiczne repozytorium i regularny push sprawdzonych zmian. Osobno zatwierdził pierwszy lokalny checkpoint S00. Licencje poszczególnych zależności pozostają w mocy. Właściciel nie wskazał licencji open source dla gry.
OPEN: exact camera controls, starter roster size, initial character creation, capture risk/cost, pact expiry, currencies, intervention costs, difficulty qualification metrics, save/retreat rules, art palette/UI/language localization and plot specifics. Ask only decision(s) needed for next sprint; present 2–3 alternatives with consequences, recommendation and evidence. Record owner words, date, accepted option, impact; never mark proposed as approved without explicit decision.

05.12.2026 · Właściciel potwierdził zakres publikacji: „Opublikuj sprawdzone S00 i S01 na GitHubie”. S01-VISUAL, S01-CAMERA i S01-PLAYABLE oczekują na jego odpowiedź.

## Odbiór S01 i wymagania produkcyjne · 05.12.2026
Właściciel przekazał ART-002 / S01-VISUAL = REVISE oraz S01-CAMERA = REVISE. S01-PLAYABLE oczekuje na końcowy odbiór po poprawkach. Obowiązują oryginalne materiały heroic fantasy i strategiczny widok 2.5D z obrotem 360° w świecie 3D. Robocza ortografia, modele S01A i paleta Obserwatorium Ćmy pozostają propozycjami do oceny. Otwarte grupy to S01A-VISUAL, S01A-CHARACTERS, S01A-CAMERA i S01A-PLAYABLE.

Właściciel wymaga lokalnej paczki ZIP dla Game Directora po każdym sprincie i korekcie, począwszy od S01A. Dozwolone materiały i kontrolę eksportu opisuje PRODUCTION.md.

## ART-004 · wytyczne właściciela
Dotychczasowe grafika, postacie i rozmieszczenie S01A nie uzyskały akceptacji. Właściciel wstrzymał modele 3D i rozbudowę sceny oraz polecił zachować mechaniki i kamerę. Nie przekazał formalnej końcowej oceny grywalności ani nowego wyboru projekcji. Rozpoczyna się odbiór rodzin 2D A/B/C oraz modularnych ras, pancerzy, uzbrojenia i progresji. W7 objaśnia wymagany rozdział warstw postaci. Lista slotów i poziomów jakości ma charakter roboczy. Następna produkcja wymaga jawnego wyboru elementów i późniejszej akceptacji modeli.

## ART-005 · 06.12.2026
Game Director ocenił pozytywnie proces ART-004, raport oraz rozdzielenie ras, bohaterów, sprzętu i progresji. Wymaga dalszej kalibracji stylu heroic fantasy. Sześć nowych koncepcji pozostaje do niezależnego odbioru przez właściciela. Nie przekazano wyboru rodziny, zgody na nowy model ani akceptacji sceny 3D.


## ART-005 / pilot orka · 06.12.2026
Właściciel wskazał DS_RACE_REFERENCE_PACK jako nowe referencje baz rasowych oraz zlecił wyłącznie próbę orka z 02_front_inputs. Akceptacja modelu pozostaje otwarta.

## D-012 · zmiana silnika na Unity · 07.12.2026
Właściciel w zleceniu U00/U01: „Przejmujesz projekt Dungeon Sovereign po zmianie silnika z Godot na Unity. Nie migruj kodu ani scen z Godota. Dotychczasowa implementacja była tylko prototypem technicznym”. Zatwierdzony silnik: Unity 6.6 (6000.6.12f1), URP, Unity Personal, projekt `Unity/DUNGEON SOVEREIGN`. D-001 w części „Godot 4” zastępuje D-012; pozostałe treści D-001 (styl, świat, single-player najpierw) obowiązują. Godot pozostaje archiwalnym prototypem w repozytorium. Godot MCP wyłączony w aktywnej konfiguracji z możliwością przywrócenia. Preferowane sterowanie: Unity CLI, MCP pomocniczo. Na tym etapie bez ECS, DOTS i multiplayera.

## U01 · zlecenie produkcyjne · 07.12.2026
Właściciel zlecił: „Na podstawie grafik koncepcyjnych przygotuj pierwsze bazowe modele 3D postaci. Priorytet: Human, Orc, Undead, Worgen” oraz koncepcje świata, otoczenia i ekwipunku. To jawne polecenie wykonania modeli bazowych z DS_RACE_REFERENCE_PACK (wariant undead_dark, werewolf jako robocza nazwa Worgena). Nie oznacza akceptacji powstałych modeli ani koncepcji. Otwarte grupy w raporcie U01: U01-RACE-HUMAN, U01-RACE-ORC, U01-RACE-UNDEAD, U01-RACE-WEREWOLF, U01-BIOME, U01-DUNGEON-EXT, U01-DUNGEON-INT, U01-WORLD, U01-GEAR-LIGHT, U01-GEAR-MEDIUM, U01-GEAR-HEAVY, U01-GEAR-WEAPONS, U01-GEAR-PROGRESSION, U01-PUBLISH-REFS.

## U02 · zlecenie „Living Characters, Race Expansion & Modular Equipment” · 07.12.2026
Właściciel zlecił U02: produkcyjną bazę orka, rig i animacje, personalizację i modularny ekwipunek, kolejne rasy, kamerę i testy wydajności. W trakcie dodał: „porozstawiać wszystkie postacie na planszy w unity… najlepiej stojące koło siebie” (scena `Scenes/Lab/U02_Lineup.unity`). Zlecenie nie oznaczało akceptacji powstałych modeli.

## U02 · STOP & QUALITY RECOVERY · 07.12.2026
Właściciel i Game Director odrzucili jakość modeli U02 („postacie z U01 mają piękne praktycznie idealne modele, U02 mają zdeformowane kształty”) i wstrzymali rozszerzanie zakresu: kolejne rasy, warianty płci, pancerze, fryzury, skalowanie populacji, animacje, rozbudowę Character Lab. Polecili audyt przyczyn, jednego orka jako punkt odniesienia i bramki GATE 1–6 (referencja 2D → surowy model 3D → geometria i materiały → rig i animacja → modularne części → kamera i wydajność); każda bramka wymaga zatwierdzenia jakości. GD dostarczył sześć plansz z oznaczonymi uwagami (DS_U02_Visual_Feedback). Modele U02 pozostają w repozytorium jako materiał roboczy odrzucony jakościowo.

## D-013 · kierunek techniczny produkcji postaci · 07.12.2026
Game Director po audycie U02-RECOVERY zatwierdził: zachowanie oryginalnej siatki Pixal3D, zachowanie oryginalnych UV i tekstur, rezygnację z metody remesh + QuadriFlow + ponowny bake, rezygnację z geometrycznego prostowania ramion, rigging z wykorzystaniem siatki pomocniczej i transferu wag oraz optymalizację LOD jako niezależny etap. Polecił nie generować nowych referencji 2D przez FLUX — GD przygotuje osobne referencje produkcyjne neutralnych ras. Produkcja zatrzymana na GATE 1 do czasu zatwierdzonych grafik. Otwarte w raporcie U02-RECOVERY: U02R-POC-U01 (rola testowego orka U01) i U02R-AUTORIG (ocena lokalnego auto-riggingu).

## U03 · zlecenie „Race production: neutralne bazy od zera + modularne postacie” · 08.12.2026
Właściciel przekazał DS_RACE_REFERENCE_PACK_V2 i zlecił 24 neutralne bazy (12 ras × M/F) etapami, bez pytania o drobne kroki. Brief jawnie dopuszcza przygotowanie lokalnie osobnych, szczegółowych obrazów jednej postaci jako wejścia dla Pixal3D (bez agresywnego img2img z denoise 0,86) — to zastępuje dla U03 wcześniejsze „nie generuj referencji przez FLUX” z D-013; pozostałe punkty D-013 (oryginalna siatka, UV i tekstury, brak remesh/QuadriFlow/re-bake, brak prostowania ramion, wagi przez proxy, LOD osobno) obowiązują. Zlecenie nie oznacza akceptacji powstałych baz; statusy w raporcie U03 to ocena wykonawcy. Otwarte grupy w raporcie U03: U03-BASES (odbiór baz), U03-FACES (proceduralne warianty twarzy), U03-BLOCKED (sposób odblokowania baz BLOCKED_REFERENCE).

## U03 FINAL RECOVERY · zlecenie właściciela i uzupełnienie jakości · 08.12.2026
Właściciel zlecił U03 FINAL RECOVERY (cel 24/24 baz bez BLOCKED; P0: trolle — 3 palce dłoni z kciukiem i 2 palce u stóp, długie przedramiona, kły z dolnej szczęki, niebieska skóra, lekkie pochylenie, trollica nie jak niebieska elfka; taureni — masywni, bydlęcy pysk, futro, rozszczepione kopyta, ogon do animacji, grzywa/warkocze/broda jako moduły, bez obręczy i biżuterii; wilkołaki, ogrzyca). Uzupełnienie krytyczne: jakość U01 to minimum; zachować technikę U03; nie przerysowywać FLUX-em dobrych referencji; neutralna baza bez stałego ekwipunku, fryzury i zarostu, ale z detalem; bez masowej produkcji przed dowodem jakości na modelach reprezentatywnych.
**Wznowienie F2 (08.12.2026):** właściciel zatwierdził wznowienie F2 i autonomiczną realizację troll M → trollica → tauren M → taurenka, jedna postać naraz, z monitorowaniem RAM/VRAM, checkpointem po etapie, bez remeshu, QuadriFlow i geometrycznego prostowania ramion; po dwóch nieudanych próbach model do osobnego backlogu; eksport do Unity tylko po kontroli technicznej i wizualnej, z zachowaniem poprzednich wersji; 0 zł. Zlecenie nie oznacza akceptacji modeli: bazy F2 mają approved=false. Otwarte grupy w raporcie U03F: U03F-F2 (odbiór modeli), U03F-TAIL (ogon taurenów), U03F-NEXT (następny krok).

## U03F · decyzje Game Directora po odbiorze paczki U03 FINAL · 08.12.2026
GD przeanalizował `DUNGEON_SOVEREIGN_U03_FINAL_REVIEW.zip`. **U03F-F2: ACCEPT_TROLLS_TAUREN_M** — troll M, trollica i tauren M F2 przyjęte jako bazy robocze do dalszego wykorzystania (nie jako assety gotowe do wydania); taurenka do poprawy (neutralna baza bez fryzur i warkoczy). **U03F-TAIL: MODULAR_TAIL** — ogon taurenów jako osobna siatka z własnymi kośćmi. **U03F-NEXT: WEREWOLF_OGRE**.
Zlecenie „U03 — FINAL CHARACTER COMPLETION”: dokończyć atlas 12 ras × 2 płcie (priorytet: wilkołak, wilkołaczka, ogr, ogrzyca, neutralna taurenka; potem zbiorczy przegląd pozostałych baz bez regeneracji dobrych modeli), pipeline F2 bez remeshu, QuadriFlow i prostowania ramion, bez niskorozdzielczych wycinków atlasów V2 jako wejść Pixal3D; test modularnego ogona taurena i oddzielnej fryzury i zarostu trolla; weryfikacja wariantów twarzy; ocena potrzeb szkieletu per rodzina ras; Final Race Lab z 24 bazami; macierz 24 baz (8 kategorii, PASS/REVISE/BLOCKED/NOT RUN); raport `CHARACTER_ATLAS_REVIEW.zip`; przygotowanie (bez startu) sprintu modularnego środowiska lochów. Wysoka wartość HF nie jest akceptacją artystyczną.
**Animation Quality (GD):** obecne 7 klipów przyjęte wyłącznie jako techniczny test szkieletu i deformacji; jakość artystyczna odrzucona. Status klipów: **TECHNICAL PLACEHOLDER**, nie PRODUCTION READY. Zlecony audyt metod (darmowe legalne biblioteki, retargeting Humanoid, Blender, IK, dodatkowe kości, lokalny mocap i generowanie) z weryfikacją licencji, bez zakupów, oraz reprezentatywny test na orku: Idle z oddechem, Walk, Run, atak jednoręczny, atak dwuręczny, zaklęcie ofensywne, zaklęcie lecznicze, trafienie, śmierć; nagrania BEFORE/AFTER z Unity, także w kamerze 2.5D. Bez masowej przebudowy szkieletów przed potwierdzeniem metody.

## U03-ATLAS · decyzje Game Directora po odbiorze CHARACTER_ATLAS_REVIEW · 08.12.2026
GD przeanalizował `CHARACTER_ATLAS_REVIEW.zip` i `DUNGEON_SOVEREIGN_U03-ATLAS_REVIEW.zip`. **ATLAS-BASES: ACCEPT_WORKING** — 23 istniejące bazy, ich źródła i system modularności zostają jako bazy robocze; to nie jest akceptacja jakości finalnej. **ANIM-METHOD: LIB_CC0** — animacje z bibliotek CC0 z retargetingiem. **WEREWOLF-F: OWNER_BOARD** — wilkołaczka czeka na tablicę referencyjną właściciela. **MODULES: ACCEPT** jako rozwiązanie techniczne, bez finalnej akceptacji artystycznej. Etap masowego generowania baz postaci zamknięty; atlasu nie regenerujemy. Wszystkie obecne animacje pozostają TECHNICAL PLACEHOLDER. Backlog postaci: wilkołaczka, neutralna taurenka bez włosów, orczyca, twarze elfów, zdeformowane dłonie, tekstury, warianty twarzy zmieniające anatomię, materiały skóry i futra, produkcyjne fryzury, kości właściwe dla anatomii ras.

## U04 · zlecenie „Modular Dungeon Environment & Animation Integration” · 08.12.2026
Właściciel przekazał zlecenie GD. **Animacje:** zatwierdzone pobranie darmowych wersji Standard Quaternius Universal Animation Library 1 i 2 (CC0) z weryfikacją licencji i zapisem pochodzenia; system retargetingu i katalog animacji niezależny od ras; próba na człowieku, orku, trollu, krasnoludzie, taurenie i wilkołaku; bez ręcznego ustawiania przypadkowych kątów kości; bez publikacji assetów o niezgodnej licencji. **Środowisko:** produkcja modularnego środowiska 3D, pierwszy biom — kamienna krypta fantasy inspirowana DI-2 (U01); stylizowane heroic fantasy, malarskie tekstury, monumentalna architektura, mroczny, ale czytelny klimat; nie odtwarzać generycznej planszy low poly z Godota. Modularny zestaw architektoniczny (posadzki, ściany, narożniki, zakończenia, kolumna, łuk, portal, drzwi, brama, schody, podest bossa, ruiny, przejścia) ze standardem wymiarów, pivotów, orientacji, snapowania i kolizji; bez komnat jako jednego modelu. Obiekty otoczenia (pochodnie, paleniska, skrzynie, beczki, sztandary, kryształy, sarkofagi, ołtarze, kraty, dekoracje ścienne, pułapka mechaniczna i magiczna), każdy z referencją, modelem źródłowym, prefabem i materiałem. Materiały URP bez plastikowego połysku, ciepłe światła lokalne i chłodne cienie. Scena prezentacyjna: wejście, korytarz, mniejsza komnata, komnata bossa, miejsce dla 5-osobowej drużyny z istniejącymi postaciami; bez systemu walki i ekonomii. Kamera 2.5D: obrót 360°, płynny zoom, przesuwanie, nachylenie, ukrywanie zasłaniających ścian, bez ograniczania zoomu. Raport U04 i `U04_REVIEW.zip`; 0 zł. Grafika z wiadomości właściciela (zrzuty z Warcraft) to inspiracja wizualna, nie assety projektu. Zlecenie nie oznacza akceptacji powstałych assetów (approved=false, bramki ART-004).

## U05 · decyzje GD po odbiorze U04 i zlecenie „Dungeon Architect, Room Synergies, Encounter Design & Legendary Sovereigns” · 08.12.2026
Właściciel przekazał decyzje GD po raporcie U04:
- **CRYPT-STYLE: REVISE**: krypta U04 jest technicznie poprawna, ale zbyt generyczna. Brakuje monumentalności, tożsamości kulturowej i warstw historii.
- **CRYPT-KIT: ACCEPT_TECH**: 31 modułów zostaje jako fundament techniczny.
- **CRYPT-CAMERA: ACCEPT_TECH**.

Decyzje projektowe:
- **BUILD-SYSTEM: HYBRID**: gracz buduje z segmentów (szablonów pomieszczeń) złożonych wewnętrznie z modułów. Segmenty rozbudowuje i modyfikuje.
- **ROOM-SYNERGIES: ENABLED**, **ROOM-SPECIALIZATIONS: ENABLED**.
- Struktura wyprawy należy do gracza:
  - **DUNGEON-PROGRESSION: USER_DEFINED**;
  - **BOSS-COUNT: USER_DEFINED**, bez zaszytej liczby bossów;
  - **DUNGEON-LAYOUT: USER_DEFINED**.
- **RAID-DESIGN: PLANNED**: fundament danych i dokumentacja, bez pełnej implementacji.
- **LEGENDARY-CHARACTERS: ENABLED**, **LEGENDARY-DUNGEON-LORDS: ENABLED**, **LEGENDARY-BOSSES: ENABLED**. Tożsamość postaci jest oddzielona od jej bieżącej roli.
- **CHARACTER-HANDS: REVISE**, **CHARACTER-FACES: REVISE**.
- **ANIM-METHOD: LIBRARY_AND_RETARGETING**.
- **PRODUCTION-PHILOSOPHY: QUALITY_FIRST**: jakość ponad tempo, dowody ponad deklaracje, prototypy wyraźnie oznaczone.

D-010 HYBRID (poziomy trudności) i wcześniejsze decyzje obowiązują nadal.

Gra to odwrócony MMORPG: gracz jest władcą, projektantem dungeonów i raidów, dowódcą potworów i uczestnikiem polityki świata. Uniwersum jest oryginalne, bez kopiowania modeli, postaci, nazw, historii i symboliki Blizzard. Archetypy legendarnych postaci (Król Śmierci, Wygnany Łowca, Król Wojownik, Wódz Żywiołów, Pradawny Arcydruid, Wielki Wódz Plemion, Królowa Wyklętych, Wielka Arcymagini) to robocze opisy funkcji fabularnej, nie nazwy finalne. Zlecenie nie oznacza akceptacji powstałych assetów: approved=false, obowiązują bramki ART-004.

### U05 · propozycje wyborów do importu (z raportu, NIE zatwierdzone)
Raport `reports/U05/index.html` zawiera otwarte wybory. Żaden nie jest jeszcze decyzją:
- CRYPT-DIRECTION (A, B, C lub MIX);
- LEG-DEATHKING, LEG-HUNTER, LEG-WARKING (V1–V3 albo REGENERATE);
- ARCHITECT-CORE (ACCEPT_TECH lub REVISE);
- CONCEPTS-RESUME (RESUME lub LATER);
- CHARACTER-FIX (OGRE_ORC_FIRST lub ALL_URGENT).

Wykonawca przyjął rutynowe decyzje techniczne bez pytania (brief: „nie pytaj o każdą rutynową decyzję techniczną”):
- pakiet AI Navigation 2.0.17 (Unity, darmowy);
- promień agenta Humanoid 0,25 m;
- ruiny ścian tylko w salach ≥ 4×4;
- surowe koncepcje i zrzuty PNG zostają lokalnie, a w Git są tylko skompresowane media raportu.

## U06 · VISUAL FIRST · 08.12.2026
Brief GD/właściciela: Death Sovereign jako najwyższy priorytet, potem środowiska, koncepcje, pakiet dialogów i głos. Nie robimy teraz pętli rozgrywki, AI bohaterów, walki ani backendu. Zasady: jakość ponad ilość i żadnych kopii 1:1 assetów Blizzarda.

Decyzje właściciela (rzeczywiste odpowiedzi w sesji):
- **DS-VARIANT (runda 1): MIX.** Składniki: `DS-B-HALO_s2` (baza) + dzwon z `DS-A-BELL` (przy glewii i jako klamra pasa). Wersja złożona: `reports/U06/concepts/ds_mix/DS-MIX_FINAL.png`.
- **DS-MIX: ART-004 REVISE.** Model 3D nie jest zatwierdzony do produkcji. Uwagi właściciela:
  - usunąć dzwony, brodę i odsłoniętą czaszkę;
  - zamknięty monumentalny hełm zintegrowany z koroną, świecące lodowoniebieskie oczy;
  - oryginalny dwuręczny miecz runiczny zamiast glewii;
  - szersze barki, więcej masy;
  - aureola tylko jako opcjonalny efekt mocy;
  - naturalna, dominująca postawa;
  - czytelność z kamery strategicznej.
  Inspiracja: monumentalność i militarna sylwetka Arthasa jako Lich Kinga (WotLK), przy własnym projekcie hełmu, miecza, ornamentów i symboliki. Warianty: A Frozen Death King, B Eternal Undead Emperor, C Dread Sovereign. **Produkcja modelu 3D wstrzymana do zatwierdzenia nowej planszy.**
  - Uwaga: to polecenie zastępuje dla Króla Śmierci listę „unikamy” z docs/LEGENDS.md (mroźny motyw, kolczasty hełm, runiczny miecz). Nadal unikamy nazwy „Mroźny/Zimowy Tron”, nazwy runicznego miecza z istniejącej franczyzy, Helm of Domination i cytatów.
- **Chatterbox Multilingual: zatwierdzona lokalna instalacja i konfiguracja** po weryfikacji licencji i kompatybilności. Wynik: kod MIT, wagi modelu MIT (karta modelu ResembleAI/chatterbox). Osobny venv, torch 2.8 cu128 zamiast przypiętego 2.6, bez gradio (UI zbędne).
- **Głos:** Qwen3-TTS (VoiceDesign 1.7B → Base 1.7B) dla EN, Chatterbox dla PL. Teksty pisze wykonawca, zgodnie z charakterem postaci. Ciężki TTS nigdy nie działa równolegle z grafiką ani 3D.

### U06 · propozycje wyborów do importu (z raportu, NIE zatwierdzone)
- DS2-VARIANT (A rekomendowany, B, C, MIX, REVISE);
- ENV-U06 (GATE, THRONE, BRIDGE, BELL, CRYPT_ISO);
- VOICE-ORTHAN (ACCEPT, OTHER_CANDIDATE, REVISE_PL);
- CHARACTER-FIX (OGRE_ORC_FIRST, DS_FIRST).

Rutynowe decyzje wykonawcy:
- referencja głosu `orthan_voice_cand0` wybrana pomiarem (najniższa i najstabilniejsza mediana F0, 66 Hz), nie odsłuchem;
- znak wodny Perth w wyjściu Chatterboxa zostaje (oznacza audio jako wygenerowane przez AI);
- pseudo-podpisy FLUX przycinam, bo inpainting Schnella wpisuje w maskę nowy tekst;
- `gpu_guard.py` zastępuje brakujący w repo GPU_RESOURCE_MANAGER.

## U07 · VISUAL PRODUCTION, DEATH SOVEREIGN & AUDIO IDENTITY · 08.12.2026
Decyzje właściciela (brief U07, rzeczywiste odpowiedzi):
- **DS2-VARIANT: C jako baza** + lodowobłękitna kolorystyka i efekty magiczne z A.
- **DS2-DARKNESS: INCREASE** (stal bliższa czerni, srebrne krawędzie, ograniczona poświata, czarna mgła, aureola tylko przy mocy).
- **ENV-U06: wszystkie koncepcje przyjęte jako koncepcje.**
- **ART-004: produkcja dozwolona** (referencja, model, środowiska, wyposażenie, animacje); akceptacja gotowego modelu przed sceną pozostaje osobną bramką.
- **VOICE-ORTHAN: REVISE PL i EN** — głos U06 „zbyt zwyczajny, monotonny i nudny”; nowe tożsamości A/B/C, bez masowego dubbingu przed wyborem.
- **COST_TRACKING i GPU_RESOURCE_MANAGER: obowiązkowe** (AGENTS.md).
- Nie wracamy do odrzuconych wariantów (odsłonięta czaszka, broda, dzwony na pancerzu, glewia).

### U07 · propozycje wyborów do importu (z raportu, NIE zatwierdzone)
- VOICE-U07 (A, B rekomendacja pomiarowa, C, REVISE); VOICE-POST (GAMEPLAY, CINEMATIC, DRY);
- DS3-REF (ACCEPT, REVISE, REJECT); ENV-U07 (ACCEPT_ART, REVISE); EQUIP-U07 (ACCEPT_ART, REVISE);
- ANIM-SOURCE (QUATERNIUS, MIXAMO, OTHER).

Rutynowe decyzje wykonawcy:
- wyposażenie sztywne proceduralnie w Blenderze zamiast image-to-3D (przedmioty Pixal3D z U02 odrzucone za jakość);
- odstępstwa DS2 (czerwień → granat, złoto → srebro) nałożone deterministyczną korektą kolorów, bo FLUX Schnell img2img ich nie usuwa;
- podest tronu: 4 stopnie po 0,3 m (walka fazy 3 na podeście dostępna dla drużyny);
- w repo tylko WebP i wybrane MP3; PNG z Unity, pełne wersje głosów i pliki Suno lokalnie;
- `/free` ComfyUI przed zadaniem FLUX, gdy kolejka pusta, a model z poprzedniego zadania zajmował VRAM.

## U08 · ART OVERHAUL & VISUAL QUALITY RECOVERY · 09.12.2026
Decyzje właściciela i GD (brief U08, rzeczywiste odpowiedzi; nie pytać ponownie):
- **DS3-MASTER: ACCEPT.** **DS-3D-PRODUCTION: AUTHORIZED** (master `DS3-FINAL_s2_RC` jako podstawa; niespójne widoki front/bok/tył nie blokują produkcji).
- **ENV-U07: REJECT_ART / KEEP_TECH.** **EQUIP-U07: REJECT_ART / KEEP_TECH** (systemy slotów, socketów, definicji i loot zostają; warstwa artystyczna do przebudowy).
- **CHARACTER-ATLAS: REVISE.** **DUNGEON-SCALE: MAJOR_INCREASE.** **DECORATIONS: MAJOR_REWORK.** **ART-PIPELINE: OVERHAUL.**
- **VOICE-DEATH-SOVEREIGN: B (Ancient Death Emperor)**; A zachowany jako alternatywny profil; C do archiwum; nie mieszać A i B w kwestiach Króla Lisza.
- **VOICE-POST:** GAMEPLAY w rozgrywce, CINEMATIC w dialogach i scenach, POWER przy aktywacji mocy, DRY jako master źródłowy.
- **OTHER-CHARACTER-VOICES: PRODUCTION ENABLED.** **ANIMATIONS: PRODUCTION ENABLED.**
- **COST_TRACKING, GPU_RESOURCE_MANAGER: MANDATORY.** **ADDITIONAL PAID API: NOT AUTHORIZED.**
- Styl: stylizowane heroic fantasy na poziomie jakości Warcrafta (proporcje, architektura, atmosfera), bez kopiowania IP; nie fotorealizm, nie low-poly, nie grafika mobilna.

Addendum U08 (WORLD STRUCTURE & CHARACTER PRODUCTION), decyzja właściciela:
- Trzy strony konfliktu: odpowiednik Przymierza, odpowiednik Hordy, Crypt Lords. Legendarne postacie nie są czwartą frakcją; przynależność oddzielona od roli.
- Kategorie produkcji: UNIQUE_FIXED, CREATURE_VARIANTS, MODULAR_HERO (opis w GDD). Pełna modularność głównie dla bohaterów MMORPG.

### U08 · decyzja właściciela (09.12.2026): referencje rekwizytów, HumanMale
- Referencje drugiego zestawu rekwizytów zatwierdzone roboczo do produkcji 3D: przęsło ściany s1, kolumna nawy s2, kosz z ogniem s0, sarkofag s0, ołtarz s0, kryształ dusz s2. Ostateczna jakość artystyczna nie jest zatwierdzona (modele pozostają ART REVIEW REQUIRED).
- Problem prawej nogi `HumanMale` należy naprawić u źródła; klipy `UndeadMale` dla tanka i łowcy to tylko obejście tymczasowe.
- Praca U08 kontynuowana autonomicznie: jedna ciężka generacja GPU naraz, monitoring pamięci, checkpointy. Grafika jest absolutnym priorytetem. U08 nie zostaje zamknięty przed pozostałymi zadaniami, testami i raportem kosztów w PLN.

## U09 · MONUMENTAL WORLD, CHARACTER PRODUCTION & VISUAL IDENTITY · 09.12.2026
Decyzje Game Directora i właściciela (brief U09, rzeczywiste; nie pytać ponownie):
- **DS-V1-MODEL: ACCEPT_BASE / POLISH.** **DS-RIG: PRODUCE.** **DS-ANIMATIONS: PRODUCE.**
- **ENV-U08-PROPS: ACCEPT_DIRECTION.** **ENV-U08-COMPOSITION: MAJOR_REVISE.** **HALL-U08: REBUILD_ART / KEEP_TECH.** **ROOMS-U08: REVISE.**
- **PARTY-U08: ACCEPT_BASE / MODULARIZE.** **CHARACTER-ATLAS: CONTINUE_IMPROVEMENTS.** **TRELLIS.2: CONTINUE.**
- **ANIMATION-SOURCE: QUATERNIUS / VERIFIED ALTERNATIVES** (darmowe pliki z oficjalnych źródeł bez logowania i opłat).
- **WORLD-STRUCTURE: THREE_MAIN_SIDES.** **UNIQUE_FIXED_CHARACTERS, CREATURE_VARIANTS: ENABLED.** **MODULAR_HEROES: REQUIRED.**
- **VOICE-DEATH-SOVEREIGN: B.** **OTHER-VOICES: CONTINUE.** **GPU_RESOURCE_MANAGER, COST_TRACKING: MANDATORY.** **ADDITIONAL PAID API: NOT AUTHORIZED.**
- Nadrzędne referencje środowisk: plansze GD-ENV-001 Gate of Fallen Kings, GD-ENV-002 Throne of Eternal Winter, GD-ENV-003 Bridge of Mourners, GD-ENV-004 Royal Ossuary Rotunda (kompozycja, architektura, monumenty, materiały, skala, atmosfera). Wymiary na planszach są koncepcyjne.
- Wygnany Łowca (archetyp Illidana) to postać męska: tragiczny antybohater z zakazaną magią, niezależny lub pograniczny Crypt Lord. Interpretacja U08 (łowczyni leśna) zostaje odrzucona.
- QUALITY FIRST: brak presji czasu; U09 nie zamyka się sztucznie.

Decyzje techniczne wykonawcy (odwracalne, U09A):
- Oryginały plansz GD lokalnie w `.local/reference/gd/` (poza repozytorium publicznym), sha256 w `art/manifest.json`, w raporcie tylko WebP.
- Unikalne monumenty: referencja wycięta z panelu detalu planszy GD, czyszczona FLUX img2img (denoise 0,45–0,62) do izolowanego obiektu, potem TRELLIS.2. Powtarzalna architektura: kit proceduralny Blender na siatce 8 m / 2 m / 1,2 m.
- Plan: docs/U09_PRODUCTION_PLAN.md.

### U09 · decyzje właściciela (09.12.2026, druga wiadomość)
- Zgoda na wznowienie kolejki TRELLIS dla 11 monumentów na pierwszym planie i na **autonomiczne wznawianie kolejnych zadań produkcyjnych U09** bez pytania, pod warunkiem bezpiecznego zarządzania zasobami (bez wyłączania ochrony przed OOM, bez zamykania programów właściciela).
- Zgoda na czyszczenie lokalnych ścieżek w bieżących i przyszłych plikach. **Przepisywanie historii Git i force-push: NIE zatwierdzone.** Problem udokumentowany w docs/REPO_PRIVACY.md.
- Pytać tylko o wydatki, zmiany nieodwracalne, ryzykowną ingerencję w system i istotną zmianę zatwierdzonego kierunku artystycznego.
- **Nowy stały standard raportowania (U09 Addendum: Production Intelligence & Game Director Reporting Standard)** obowiązuje od U09 dla Claude Code i Codexa; opis w docs/REPORTING_STANDARD.md.

Decyzje techniczne wykonawcy (odwracalne, U09 kolejka B i sceny):
- TRELLIS uruchamiany jako `tools/local_ai/u09_mesh_next.py`: **jeden model na wywołanie** na pierwszym planie (< 10 min), checkpoint w `reports/U09/data/mesh_queue_b.jsonl`, kontrola pamięci commit ≥ 9 GB przed startem, przy braku zwolnienie modeli ComfyUI (`/free`) i odroczenie zadania (bez obniżania jakości).
- **Bramka geometrii** w łańcuchu: siatka o stosunku min/max wymiaru < 0,08 nie trafia do Unity (płaska karta). Wizualna kontrola arkusza obowiązkowa (bramka nie wykrywa wtopionej płyty tła).
- Efekty z referencji wypalone przez TRELLIS w geometrię (duch, płomień) usuwane po kolorze tekstury: `tools/blender/u09_color_cut.py`.
- Gdy TRELLIS dwukrotnie zawodzi dla obiektu o prostej, architektonicznej formie (tron GD2, kosz z koroną GD1), obiekt powstaje proceduralnie w kicie NK zamiast kolejnych prób.
- LOD monumentów: wbudowany Mesh LOD Unity 6 (`ModelImporter.generateMeshLods`), 13–14 poziomów w jednej siatce, bez osobnych prefabów LOD.
- Lód NK v2: nieregularne kryształy z kamiennym korzeniem i półprzezroczysty materiał URP (v1 heksagonalne pręty, nieprzezroczyste — odrzucone wewnętrznie jako sztuczne).
- Skala lokacji: etykiety wymiarów z plansz (posągi 120 m, szczyt bramy 220 m) traktowane jako nastrój; skala grywalna: posągi Bramy 37 m, brama 35 × 36 m, posągi ~20× wzrostu bohatera.

### U09 · decyzje właściciela (09.12.2026, addendum „Character Quality, Rigging & Production Continuation”)
- U09 trwa; **U10 nie rozpoczynać**.
- **DS-CAPE: REWORK (wysoki priorytet).** Peleryna zlana z ciałem nie jest rozwiązaniem produkcyjnym.
  - Oddzielić lub odtworzyć pelerynę jako osobny model w istniejącym stylu i teksturach; uzupełnić odsłonięte powierzchnie ciała.
  - Niezależne kości peleryny, wagi, secondary motion, ograniczenie przenikania.
  - Sprawdzić stany idle, walk, run, attack, cast, hit, sit i stand.
  - Źródło nienaruszone. Rozwiązanie „smug” (reguła bocznych paneli) odrzucone.
  - Gameplay: kości. Symulacja tkaniny: opcja dla cinematiców.
- **DS-SWORD: REWORK (wysoki priorytet).**
  - Miecz jako niezależna sztywna geometria; pivot w chwycie; socket; poprawna orientacja; kontakt dłoni.
  - Drugi punkt chwytu, two-handed IK, zmiana chwytu zależnie od animacji, brak przenikania, możliwość niezależnej animacji broni.
  - Regenerować sam miecz tylko przy wadliwej geometrii. Nie regenerować całego DS bez uzasadnienia.
- **DS-BOSS-ANIMATIONS: PRODUCE.** Klipy UndeadMale to tylko tymczasowy punkt wyjścia; nie przyspieszać ich i nie przedstawiać jako dedykowanych.
  - Lista: majestatyczny idle, ciężki marsz, miecz oparty o posadzkę, podniesienie miecza, ataki dwuręczne, postawa bojowa, przywołanie nieumarłych, magia lodu i dusz, aura, siedzenie na tronie, wstawanie, przemowa, zwycięstwo, porażka.
- **HUMANMALE-LEG: ACCEPT_TECH_PENDING_REVIEW.** Diagnoza (artefakt podglądu edytora) przyjęta. Rigu nie zmieniać. Zachować nagranie; dodać powtarzalny test regresji idle, walk i run.
- **LEGENDS / MOBS / ELITES: PRODUCE.**
  - Legendy (oryginalne archetypy, bez nazw, wyglądu i IP Warcrafta): Król Wojownik, Wódz Żywiołów, Pradawny Czarnoksiężnik, Wygnany Łowca (mężczyzna, antybohater).
  - Moby: szkielet wojownik, szkielet łucznik, ghoul, nieumarły mag, nekromanta, duch, rycerz śmierci, gargulec, abominacja, kamienny kolos.
  - Legendy i moby mogą mieć stałe modele z wyposażeniem. Pełna modularność dotyczy symulowanych bohaterów MMORPG.
  - Trzy strony świata: Przymierze, Horda, Crypt Lords. Legendy nie są osobną frakcją.
- **CLASS-FRAMEWORK: DESIGN ONLY (GDD).**
  - Klasy: Warrior, Paladin, Hunter, Rogue, Priest, Shaman, Mage, Warlock, Druid. Death Knight, Demon Hunter i Monk to propozycje rozszerzenia.
  - Każda klasa: specjalizacje, talenty, zasoby, zdolności, rotacje AI, preferowane wyposażenie i BiS.
  - Systemu walki teraz nie implementować.
- **ENV:** relief Bramy, emblematy Mostu i Ossuarium, klify i dolne poziomy, atmosfera, wykończenie, światło, przerwa NavMesh 0,75 m, połączenie lokacji w jeden reprezentatywny dungeon.
- **AUDIO:** profil B DS w scenie tronu; demo: wstanie z tronu, kwestia, aktywacja mocy, muzyka. Kontynuować głosy legend i ras PL/EN.
- **CINEMATIC-READINESS:** trailera teraz nie produkować. Zachowywać źródła wysokiej jakości (modele, tekstury, rigi, animacje, niezależną geometrię ruchomych elementów) do wspólnego użycia w gameplayu i cinematicach.
- **Raport końcowy U09 wymaga dodatkowo:**
  - przed/po miecza i peleryny; filmy DS; demo broni dwuręcznej i peleryny; nagranie HumanMale;
  - nowe postaci i moby; porównania 4 lokacji z planszami GD; demo modularności bohaterów;
  - wydajność dla 5 i 40 jednostek; testy regresji Unity; samodzielny build;
  - SESSION_BOOTSTRAP; pełna paczka ZIP.

## U09 · przegląd pośredni Game Directora i korekta krytyczna animacji (09.12.2026, decyzje właściciela)
Decyzje z przeglądu pośredniego. Korekta krytyczna wydana tego samego dnia zastępuje decyzje o pelerynie, animacji i mieczu.
- **DS:**
  - DS-RIG: ACCEPT_TECH;
  - DS-SWORD: REVISE;
  - DS-CAPE-V2: **REJECT_ART / REWORK** (peleryna V3, warianty A: rig + secondary motion i B: cloth, z porównaniem jakości i wydajności);
  - DS-ANIMATION: **REJECT_ART** (animacje V2 dla ciężkiego wojownika z mieczem dwuręcznym).
  - DS ma być wyprostowany i majestatyczny. Usunąć ciemny blok geometrii między nogami. Nie regenerować całego modelu bez uzasadnienia.
- **Animacje (globalnie):**
  - CHARACTER-ANIMATIONS: GLOBAL_REVIEW;
  - ANIMATION_PIPELINE: REWORK, wymagany pełny audyt (modele, topologia, rest/bind pose, kości, rigging, wagi, retarget, Avatar, root motion, IK, Animator, przejścia, wyposażenie, tkaniny, kolizje).
  - Animation Quality Gate przed masową produkcją: DS (boss dwuręczny), Warrior (modularny humanoid), Mage (szata, magia).
  - Źródła ruchu: zbadać Quaternius, Mixamo, mocap o właściwych licencjach, Blender NLA, Unity Animation Rigging i lokalne generatory. Bez płatnych usług bez zgody, bez bezmyślnej instalacji narzędzi.
- **HUMANMALE:** ACCEPT_TECH na podstawie dowodów z Play Mode.
- **Środowisko:**
  - GD-ENV-001, 002 i 003: REVISE (kompozycja, posadzki, ściany, ornamenty, światło, odległa architektura, klify i głębia, lód, czytelność z kamery strategicznej). Most nie może wisieć nad pustką. Brama potrzebuje reliefu i wykończonego placu. Sala tronowa jest zbyt ciemna i zbyt niebieska.
  - GD-ENV-004: ACCEPT_DIRECTION / POLISH.
  - MONUMENTS: ACCEPT_DIRECTION.
  - Połączyć lokacje w dungeon zgodny z Dungeon Architect.
- **Postacie:** podział UNIQUE_FIXED, CREATURE_VARIANTS i MODULAR_HERO. Legendy priorytetowe: Król Wojownik, Wódz Żywiołów, Pradawny Czarnoksiężnik, Wygnany Łowca. Klasy bazowe: Hunter, Mage, Warlock, Druid, Rogue, Priest, Shaman, Paladin, Warrior.
- **Świat:** trzy główne strony konfliktu: odpowiednik Przymierza, Hordy i Crypt Lords. Legendy nie są czwartą frakcją. Nowe strony polityczne tylko decyzją właściciela.
- **Raportowanie:** REVISE_DATA_CONSISTENCY:
  - jedno źródło prawdy dla statusów;
  - walidator sprzeczności, nieaktualnych podsumowań i brakujących dowodów;
  - znacznik czasu i commit w każdym raporcie;
  - ręczny tekst nie może nadpisywać aktualnych wyników.
- **Testy:** rzeczywista wydajność (pusta scena, 5 bohaterów, 5 bohaterów i moby, 40 jednostek, aktywne VFX), pełne testy regresji, samodzielny build.
- **Ogólne:** nie deklarować ACCEPT_ART na podstawie tego, że animacja się odtwarza. Nie zamykać U09 przed rozliczeniem tych problemów.

## U09 · kontynuacja: profesjonalne animacje, świat, postacie (09.12.2026, decyzje właściciela)
Zastępują wcześniejsze pytania o pelerynę i biblioteki.
- **DS:**
  - DS-MODEL: ACCEPT_BASE / POLISH;
  - DS-CAPE-V2: REJECTED;
  - DS-CAPE-V3-A: ARCHIVE / PERFORMANCE_FALLBACK;
  - **DS-CAPE-V3-B (Unity Cloth): SELECTED.** Zatwierdza kierunek techniczny, nie końcowy odbiór artystyczny;
  - DS-POSTURE: ACCEPT_DIRECTION;
  - DS-LEG-BLOCK: FIX ACCEPTED;
  - DS-SWORD: REVISE GRIP / IK / ANIMATION;
  - DS-ANIMATION-PLACEHOLDERS: REJECT_ART;
  - VOICE-DEATH-SOVEREIGN: B.
- **Animacje:**
  - PROFESSIONAL-ANIMATIONS: ENABLED. Podstawą są biblioteki pobrane przez właściciela do `.local/anim_sources/`: Quaternius UAL 1 i 2, KayKit, KinemIQ (CC0) oraz pakiety Mixamo;
  - AVATAR-TPOSE: VALIDATE AND CONTINUE PER ANATOMICAL FAMILY;
  - CHARACTER-ANIMATIONS: GLOBAL_REVIEW;
  - Quality Gate: DS, Warrior, Mage w Play Mode.
- **Produkcja:**
  - CHARACTER-ATLAS: CONTINUE;
  - ENVIRONMENT: MAJOR_POLISH;
  - MONUMENTS: ACCEPT_DIRECTION;
  - LEGENDARY-CHARACTERS, CREATURES: PRODUCTION ENABLED;
  - MODULAR-HEROES: REQUIRED.
- **Świat:** THREE_MAIN_SIDES: REQUIRED.
- **Zasady stałe:**
  - CINEMATIC_READINESS, COST_TRACKING, PRODUCTION_INTELLIGENCE, GPU_RESOURCE_MANAGER: obowiązkowe;
  - dodatkowe płatne API: NOT AUTHORIZED.
- **Licencje animacji (decyzja wykonawcza, odwracalna):**
  - Surowe pliki Mixamo oraz klipy z nich wyprowadzone pozostają lokalnie, w ignorowanym przez Git `Assets/DungeonSovereign/Art/Animation/Library/`. Do publicznego repozytorium trafia katalog i narzędzia do odtworzenia importu. Powód: Mixamo zezwala na użycie w grze, ale nie na redystrybucję plików animacji jako samodzielnych zasobów.
  - Klipy CC0 mogą być wersjonowane.
- **Animacje DS V2 (decyzje wykonawcze, odwracalne, bez ACCEPT_ART):**
  - Klipy Mixamo Great Sword odtwarzane z lustrzanym odbiciem, bo zatwierdzony koncept trzyma miecz w lewej dłoni. Wyjątek: zaklęcie lodowe (`standing 1H cast spell 01`) bez odbicia, więc wolna prawa dłoń rzuca czar, a miecz zostaje w lewej. Odrzucono przykucnięty `great sword casting`, bo łamał zatwierdzoną wyprostowaną postawę.
  - Chwyt miecza wyliczany ze szkieletu źródłowego, nie z dłoni DS. Retargeting Humanoid przenosi rotacje, więc na masywnym DS pięści rozjeżdżają się o około 0,6 m. Oś miecza pochodzi z dwuręcznych klatek źródła, a druga dłoń trafia na rękojeść przez IK z wagą z krzywej per stan.
  - Tryb `Rest`: przy mowie, rozkazach i przywołaniu miecz zostaje wbity obok lewej nogi, a obie dłonie gestykulują. Przejście trwa około 0,3 s (blend). Docelowo potrzebny klip odłożenia i podniesienia.
  - Odrzucono klipy idące do tyłu (`great sword walk (2)`, `great sword run`) wybrane w pierwszej wersji. Odrzucono też `great sword idle (5)`, bo puszcza rękojeść i miecz sterczy w bok.
  - Rig DS v3 (v4 w manifeście): usunięte resztki przy podłodze przypięte do bioder (ornament za piętą, odłamki starej skorupy). Pierwsza reguła usunęła stopy i została wycofana jako nieudana próba.

## U09 · korekta krytyczna siatki Death Sovereigna (09.12.2026, decyzja właściciela i GD po `ds_v2_reel_4view.mp4`)
- **DS-CAPE-V3-B: REJECT_ART.** Mimo Unity Cloth fragmenty tkaniny wyglądają na przyklejone do nóg i rąk, najwyraźniej w atakach, biegu i przy podnoszeniu ręki.
- **DS-CAPE-V4: REQUIRED.** Nowa, niezależna peleryna (własna topologia, UV i materiał). Mocowanie wyłącznie przy barkach. Dolne i boczne fragmenty nie mogą być przypięte do kości nóg ani rąk. Bez maskowania problemu nadmiernym usztywnieniem.
- **Wymagane dowody:**
  - test izolacji bez peleryny;
  - audyt geometrii w Blenderze;
  - demonstracje A (bez peleryny), B (sama peleryna z ograniczeniami Cloth), C (ruch), D (ręce, ataki, zaklęcia, obroty);
  - każda demonstracja z bliska, z przodu, boku i tyłu;
  - porównanie BEFORE/AFTER.
- **Dodatkowo:** sprint, chwyt miecza, płynne odkładanie i podnoszenie broni, przenikanie miecza, postawa bojowa, deformacje pancerza, dłonie.
- **Standard globalny:** obowiązkowa kontrola niezależnej geometrii broni, peleryn, szat i ruchomych elementów dla wszystkich przyszłych modeli.
- **Kryterium odbioru:** rzeczywisty efekt wizualny w animacji, nie metryki.
- **Wykonanie (09.12.2026, Claude Code, decyzje wykonawcze i odwracalne, bez ACCEPT_ART):**
  - **Przyczyna:** test A bez peleryny pokazał, że tkanina siedzi w ciele. Były to płaty z ramion przewiązane w V2 do ud i łydek, stara skorupa peleryny dociągnięta w V2 do kapsuł nóg, płachty przy kostkach, boczne płaty oraz kolec przy bucie. Unity Cloth nie był przyczyną.
  - **Ciało v4:** klasyfikacja i usunięcie tych ścian; stopy, dłonie, głowa i nakolanniki chronione. Tył nóg i pasa odtworzony lokalnie (lustro przedniego pancerza segmentu i gładka płyta, wagi tylko kości segmentu).
  - **Peleryna V4:** nowa siatka, nic z oryginału image-to-3D. Wagi tylko Spine2 i łańcuchy, górny brzeg pod naramiennikami.
  - **Unity Cloth:** kapsuły tułowia dopasowane do spoczynkowej peleryny w `CapeClothRig`.
  - **Bieg:** „Standing Run Forward”, pochylenie 17,7° zamiast 30,1°.
  - **Nieudane próby w raporcie:**
    - pierwszy przebieg przeciął lewy nakolannik (reguła „hanging”);
    - reguła skrawków podziurawiła naramienniki;
    - pas przypięcia liczony w złej przestrzeni zsunął pelerynę na bok.
  - **Standard globalny:** `docs/CHARACTER_GEOMETRY_STANDARD.md`, wpis w AGENTS.md.

## U09 · reset pipeline'u produkcji postaci (09.12.2026, decyzja właściciela i GD po nagraniach DS V4)
- **Statusy:**
  - DS-BODY-V4: REJECT_ART;
  - DS-CAPE-V4: REJECT_ART;
  - ANIMATION-FACTORY: RETAIN;
  - UNITY-CLOTH: RETAIN_TECH;
  - DS-WEAPON: RETAIN_AND_POLISH;
  - DS-CHARACTER-CONCEPT: RETAIN_DIRECTION.
- **Zakaz:** kolejnej iteracji usuwania fragmentów starej siatki. Nie chcemy DS V5 jako łaty starego modelu.
- **Nowy DS od podstaw:**
  1. Czyste referencje FLUX/ComfyUI: bez peleryny, miecza, tarczy, płatów, łańcuchów, podstawki i VFX. Poza A lub T, spójne widoki front/back/left/right/¾.
  2. Kilku kandydatów image-to-3D (TRELLIS.2, Pixal3D, inne lokalne) i porównanie.
  3. Character Geometry Gate przed riggingiem.
  4. Rig humanoidalny z palcami; pancerz sztywny.
  5. Testy ekstremalnych póz.
  6. Animacje: najpierw bez wyposażenia, potem z mieczem, potem z peleryną.
- **Peleryna:**
  - osobny concept art (królewski krój, granat, grafit lub fiolet, srebrne obszycia, ornamenty, runy, fałdy, mocowania przy barkach);
  - osobna siatka pod Cloth;
  - dopasowanie dopiero po zakończeniu ciała.
- **Miecz:** osobny model (socket, pivot, grip points, chwyt palców, IK oburęczne, podnoszenie i odkładanie).
- **DS V4:** archiwum (fallback i porównanie), nie usuwać.
- **Character Factory V2** obowiązuje wszystkie przyszłe postacie: concept → czysta referencja ciała → generacja ciała → bramka geometrii → rigging → test animacji ciała → niezależne wyposażenie → Cloth i IK → kompletna postać → końcowa bramka jakości.
- **Pozostałe prace U09 trwają. U09 nie zamykamy. Bez dodatkowych wydatków.**

## U09 · Character Factory V2: pierwszy przebieg nowego DS (09.12.2026, wykonawczo, odwracalne)
- **Referencje:**
  - arkusz sześciu widoków z jednej generacji FLUX Schnell (8 kroków) na przewodniku pozy, czyli manekinie U03F;
  - dodane nośniki tożsamości: hełm-korona i naramienniki;
  - po rigu kandydata C poza A przewodnika poszerzona o 20° (`--arms 20`), bo pancerz wypełniał pachę, a TRELLIS zrastał ramię z tułowiem.
- **Kandydaci 3D:** 12 kandydatów (A–L: TRELLIS.2, Pixal3D z jednego widoku, Pixal3D multi-view), plansza `reports/U09/review/dsn/DSN_candidates_board.png`.
  - Bramka automatyczna z jawnymi progami:
    - ręce oddzielone w co najmniej 70% wierszy;
    - nogi w co najmniej 95%;
    - stopa ≤ 0,22 H;
    - jedna szczelna powłoka;
    - brak płaskich wysp przy ziemi;
    - nic nie wisi za łydkami.
  - Werdykt wizualny jest nadrzędny: B i D przeszły automat, ale mają szponiaste stopy.
- **Wybór techniczny:** DSN-I (TRELLIS.2, ziarno 7, arkusz W8 d86 s1). ART REVIEW REQUIRED, ACCEPT_ART nadaje tylko właściciel.
- **Rig (`tools/blender/u09_dsn_rig.py`):**
  - 52 kości: kręgosłup, szyja, głowa, obojczyki, ręce, 30 kości palców (Mixamo), nogi, palce stóp;
  - stawy: prior z manekina dociągany do środka przekrojów;
  - wagi: segmentacja geodezyjna po powierzchni z wąskimi przejściami (pancerz sztywny), zamiast wag euklidesowych na proxy wokselowym, przez które przeciekały między dłonią a fartuchem;
  - kręgosłup prowadzony jako pionowa linia.
- **Unity:**
  - awatar Humanoid z palcami;
  - referencja w pozie T prostuje nogi, ręce i dłonie, ale nie kręgosłup (`AvatarTPose.Options.hands`, spine=false dla DSN);
  - tekstury 2K w repo (4K w `.local`); mapa glTF metallic-roughness przeliczona na URP metallic-smoothness.
- **Paleta B** (`tools/art/u09_dsn_palette.py`): jasne płyty na ciemną stal, złoto na srebro. Osobny materiał `M_DSN_v1_PaletteB`; oryginał A pozostaje. Wybór należy do właściciela.
- **Znane ograniczenia DSN v1 (do oceny właściciela):**
  - mniej detalu i szczuplejsza sylwetka niż V4;
  - tył zrekonstruowany z jednego widoku;
  - rozciąganie przy pachach w pozach powyżej ok. 110°; naramienniki jadą z tułowiem;
  - palce rękawic częściowo zrośnięte, więc artykulacja palców jest przybliżona;
  - krótki przedni płat pancerza.

## U09 · NOCNA PRODUKCJA · MESHY PREMIUM (10.12.2026)
Źródło: dyrektywa właściciela „U09 — AUTONOMOUS NIGHT PRODUCTION” i dopisek o bibliotece referencji. Decyzje właściciela są oznaczone **[WŁAŚCICIEL]**. Wybory techniczne agenta są oznaczone **[AGENT · techniczne]**; właściciel może je odwrócić.
- **[WŁAŚCICIEL] Death Sovereign:** MESHY BODY, MESHY CAPE, MESHY FROSTBLADE = ACCEPT_ART_SOURCE (źródła, nie gotowe assety gry). Tych trzech assetów nie generujemy ponownie.
- **[WŁAŚCICIEL] Archiwum:** DS V4 = ARCHIVE, DSN v1 = ARCHIVE. Animation Factory = RETAIN, Unity Cloth = RETAIN.
- **[WŁAŚCICIEL] Biblioteka `.local/referencyjne_obrazy_utworzone`:** koncepty referencyjne, nie grafiki zatwierdzone. Wymagania:
  - jeden kierunek artystyczny: heroic dark fantasy;
  - własne referencje produkcyjne dla pojedynczych obiektów, bez podawania całych atlasów do 3D;
  - adaptacja tego, co niezgodne z lore lub heraldyką.
- **[WŁAŚCICIEL] Heraldyka:** Wolne Królestwa: kość słoniowa, szmaragd, morski, złoto; gryf + korona. Zjednoczone Plemiona: ciemna zieleń, ochra, brąz; rogata czaszka. Lordowie Krypty: fiolet, srebro, lodowy błękit.
- **[AGENT · techniczne] Potok Meshy dla postaci:**
  1. referencja przód + tył (nano-banana-pro, poza T, bez broni, peleryny i długiej tkaniny);
  2. `multi_image_to_3d` (meshy-7, PBR, t-pose);
  3. remesh 80–100k (trójkąty);
  4. `check_rigging` → `rig_model` (biped, Mixamo, palce tam, gdzie Meshy je znajdzie);
  5. import do Unity: `AgentScripts/U09LDR.cs` (Humanoid, łańcuchy palców bez luk, URP Lit z map PBR 2K).
  - Gdy rig z palcami gubi kości ramion: ponowny rig bez palców (CRYPT-005, CRE-STONE-CONSTRUCT).
- **[AGENT · techniczne] Potok Meshy dla rekwizytów:**
  1. wycinek z planszy biblioteki → `image_to_image` (czysta referencja);
  2. `image_to_3d` (meshy-7.1 + meshy-7 PBR), remesh 10–30k;
  3. `AgentScripts/U09ARM.cs`: rozmiar realny (ESTIMATE), pivot u podstawy, punkt `Grip` (ESTIMATE).
- **[AGENT · techniczne] Licencja:** binaria Meshy (FBX, tekstury, prefaby, sceny) zostają lokalnie i są w `.gitignore`, dopóki właściciel nie potwierdzi warunków komercyjnych i redystrybucji w publicznym repo. Nie zakładamy CC0. Do repo trafiają skrypty, ledger (`reports/U09/data/meshy/meshy_ledger.jsonl`) i dowody.
- **[AGENT · techniczne] Adaptacje IP i heraldyki:**
  - tarcza Królestw: lew na niebiesko-złotym polu → gryf + korona w palecie Królestw;
  - tank drużyny U08: z niebiesko-złotego na paletę Królestw;
  - łowca U08: skóra z fioletowej na naturalną;
  - przywódcy: nazwy Bullkin i Werewolf; ork ma sylwetkę bliską znanemu wodzowi, więc emblemat trzeba zróżnicować.
- **[AGENT · techniczne] Geometria (U09, obowiązkowe):** szaty i spódnice w siatkach Meshy są zrośnięte z ciałem, więc mają status NEEDS_CLOTH_SEPARATION:
  - LDR-HELF, LDR-WELF, LDR-UNDEAD, CRYPT-002, CRYPT-004, ARM-SHOULDERS;
  - bohaterowie mają referencje bez długiej tkaniny; tkanina zostanie dodana jako osobna siatka.
- **Status wszystkich assetów nocy:** ART REVIEW REQUIRED. ACCEPT_ART nadaje wyłącznie właściciel.
- **[AGENT · techniczne · 10.12.2026] Integracja DSM (checkpoint 19):**
  - DS Meshy składany w Blenderze: peleryna HP zdecymowana (UV i haft zachowane) i skinowana na szkielet ciała. Ciało, peleryny ani ostrza nie regenerujemy.
  - Kontakt z podłożem przez komponenty runtime zamiast edycji klipów:
    - `GroundContact`: Death i uniesienie bioder per stan;
    - `FootPlant`: IK stóp;
    - `WeaponGrip.plantWorldLock`: miecz wbity w świecie.
  - Scena tronu z DSM jest osobna i lokalna. Śledzona scena zostaje z DS v2, bo asset Meshy jest poza publicznym repo.
  - DSM używa `AOC_U09_DSM` (autorskie wstanie zamiast statycznego klipu „Sitting”); wspólny kontroler AC_U09_DS_V2 bez zmian.
  - `BossIntroSequence` liczy crossfade w sekundach. Zmienia to też długość przejść w śledzonym demie DS v2 (wcześniej czas znormalizowany).
- **[AGENT · techniczne · 10.12.2026] Krytyczna poprawka GD: dopasowanie peleryny DSM i bramka jakości animacji (CP020):**
  - Peleryna DSM: lokalny refit w Blenderze ze źródła Meshy, bez generowania od nowa (`tools/blender/u09_dsm_cape_refit.py`).
    - Kołnierz z klamrami opiera się na barkach i szyi. Peleryna schodzi pod naramienniki i jest odchylona do tyłu poniżej bioder.
    - Mapa swobody Cloth jest zapisana w kolorze wierzchołków i wypiekana do prefabu.
  - DSM dostaje własny kontroler `AC_U09_DSM`. Wspólny `AC_U09_DS_V2` (DS V4, DSN) zostaje bez zmian, a `AOC_U09_DSM` nie ma już nadpisań.
  - **Bramka jakości animacji:** każdy klip DSM oceniamy artystycznie, technicznie i prezentacyjnie. Pomiary na klatkę: chwyt, poślizg miecza, kolana/stopy, poślizg stóp, skok bioder.
    - **REJECT:**
      - tryb Rest (teleport miecza);
      - statyczny klip „Sitting” (kolana się rozchodzą);
      - blocking (2) i (3);
      - bieg z paczki magicznej;
      - DrawSword (brak pochwy);
      - PlantedOneHand w przywołaniu.
    - **Zamiast tego:**
      - Meshy Chair Sit Idle oraz Sit to Stand / Stand to Sit (Animation Library na rigu DSM, 9 kredytów);
      - great sword blocking;
      - chód ×1,6;
      - przywołanie z mieczem w dłoni.
  - `WeaponGrip`:
    - `plantHandLock`: dłoń niesie miecz przy wbijaniu i podnoszeniu;
    - `plantFollowKnees`: miecz wbity przy kolanach, osiągalny na siedząco;
    - osobne przesunięcia dla trybów Planted i PlantedOneHand: przy przemowie miecz stoi obok dłoni głównej, a twarz pozostaje czytelna;
    - `Snap()` przy cięciu.
  - Status: IMPLEMENTED · ART REVIEW REQUIRED. Bieg zastąpiony ciężkim chodem to propozycja do decyzji GD.
- **[GD · dyrektywa · 10.12.2026] GLOBAL CHARACTER EQUIPMENT STANDARD: niezależna geometria wyposażenia.**
  - Hełmy i nakrycia głowy są osobnymi siatkami RIGID na `Head` socket. Pod hełmem jest kompletna głowa. Obowiązuje equip / unequip / swap.
  - Wyposażenie klasyfikujemy jako RIGID, SKINNED albo CLOTH; każda klasa ma własną integrację.
  - Istniejące modele naprawiamy bez automatycznej regeneracji: najpierw Blender, a Meshy tylko wtedy, gdy hełmu nie da się wydzielić bez straty jakości.
  - Podział na elementy planujemy już na etapie referencji Meshy.
  - Przed dalszą produkcją postaci obowiązuje bramka EQ-GATE.
  - „Metal ma zachowywać się jak metal, tkanina jak tkanina, a ciało jak ciało.”
- **[AGENT · techniczne · 10.12.2026] Wdrożenie standardu wyposażenia (CP021):**
  - Dokumentacja i komponenty:
    - `docs/CHARACTER_GEOMETRY_STANDARD.md`, sekcja EQ: klasy, nakrycia głowy, progi EQ-GATE, kolejność napraw, produkcja Meshy;
    - `HeadgearMount`, `VisorHinge`, `EquipmentRigidity`;
    - QA: `HeadTurnProbe`.
  - Audyt 35 modeli Meshy (`tools/blender/u09_equipment_audit.py`): żadne nakrycie RIGID nie przechodzi progu < 1 %. Najlepszy wynik ma CRYPT-006 (2,1 %), a naramienniki rozciągają się o 10–41 %.
  - Demo HERO-TANK:
    - Próba w Blenderze: wycięcie hełmu zostawia pustą skorupę bez czaszki (FAIL, dowód w raporcie). Dlatego przeszliśmy na niezależny hełm i głowę przez Meshy.
    - Generacja ciała bez hełmu z dwóch widoków dała skorupę hełmu z tyłu czaszki (FAIL), więc powtórzyliśmy ją z jednego widoku.
    - Hełm to izolowany rekwizyt meshy-7.1, dopasowany w Blenderze testem przecięć trójkątów (`tools/blender/u09_helmet_fit.py`).
  - Status: IMPLEMENTED · ART REVIEW REQUIRED.
  - Głowa bez hełmu (fryzura, twarz) to nowy element wizualny i wymaga akceptacji koncepcji przez właściciela (ART-004).
- **[GD · review · 10.12.2026] GAME DIRECTOR REVIEW – CP021.**
  - HERO-TANK-B pozostaje kandydatem do oceny artystycznej.
  - Niezależna geometria hełmów, koron i naramienników jest standardem docelowym, także dla legend i bossów; naprawy samymi wagami są tymczasowe.
  - Naprawić globalną deformację czaszki i twarzy przy ruchu głowy; zweryfikować wspólny kontroler, retargeting, pozy spoczynkowe i pochylenie głowy.
  - Zweryfikować wysokości i proporcje wszystkich ras w finalnych prefabach (wspólna plansza, skala metrowa).
  - Mimika, szczęka i lip-sync wchodzą do standardu produkcji modeli.
  - Bez masowej regeneracji 35 modeli; zautomatyzowany pipeline w Blenderze i Unity; Meshy tylko tam, gdzie brakuje geometrii.
- **[AGENT · techniczne · 10.12.2026] Wdrożenie GD REVIEW CP021 (CP022):**
  - `AC_U09_Hero_Shared` zamiast `AC_DS_Humanoid_Test` na prefabach Meshy: stary kontroler odtwarzał klipy orka (głowa 38–47° w dół). Klipy UAL mają obrót ciała ~180°, więc kontroler używa kopii `.anim` z wypalonym rootem.
  - `HeadPosture` (LateUpdate, −20…+12°, 40 % na szyję). Humanoid look-at IK testowane i odrzucone (pogorszyło do 30–46°).
  - Wysokość mierzona z wypalonej siatki; korekta skali 35 prefabów do tabeli danych ras.
  - `RigidRegionRepair`: naprawa wagami jako krok tymczasowy, assety `_EQR` obok źródeł, wizualne QA ma pierwszeństwo przed metryką (HERO-TANK i LDR-DWARF: naprawa głowy odrzucona).
  - Status: IMPLEMENTED · ART REVIEW REQUIRED.
  - **Decyzja potrzebna (GD/właściciel):** która tabela wysokości ras jest kanoniczna.
- **[GD · review · 10.12.2026] GAME DIRECTOR REVIEW CP022 (ocena 7/10).**
  - Zachowujemy poprawki postawy i skali. Naprawa wyposażenia i rigu nie jest zakończona.
  - HERO-TANK-B jest preferowanym zastępstwem dawnego HERO-TANK. Hełm ma przestać przebijać się przy pochyleniu głowy (dopasowanie, pivot, wagi, osłona karku, broda, włosy); samo oddzielenie hełmu nie wystarcza.
  - Zweryfikować `rig_repair.json` (twarz gorsza w 31/35 modelach). Wadliwą naprawę głowy wycofać z zachowaniem poprawnych elementów; korona nie może być naprawiona kosztem twarzy.
  - Przenieść źle osadzone stawy głowy (krasnolud, gargulec, lodowy konstrukt); sprawdzić rig dwugłowego ogra.
  - **Kanoniczna tabela wysokości ras** (dorosły M/K, m): Human 1,82/1,72 · Orc 2,10/1,95 · Undead 1,80/1,72 · Werewolf 2,20/2,05 · Troll 2,35/2,20 · Dwarf 1,45/1,38 · High Elf 1,92/1,85 · Dark Elf 1,88/1,80 · Goblin 1,20/1,12 · Bullkin 2,50/2,30 · Gnome 1,05/1,00 · Ogre 2,90/2,70 · Wood Elf 1,90/1,82 (tylko jeśli jest w rosterze). Death Sovereign: boss 3 m. Wzrost anatomiczny bez hełmu, korony, broni i rogów; wysokość wizualną raportujemy osobno. Jedno źródło prawdy dla Blendera, Unity, generatorów, prefabów i raportów.
  - `HeadPosture` nie może blokować ruchu głowy w walce, dialogu i interakcji; profile animacji dla ras, klas, bossów i stworów.
  - Repozytorium raportów jest publiczne decyzją właściciela (`tools/reports_repo.json`).
- **[WŁAŚCICIEL · dyrektywa · 10.12.2026] Mr. Mak: LATEST ONLY.** Jeden aktualny raport sprintu, zastępowany w całości. Na górze „Co nowego”, potem „Aktualny stan projektu”. Każdy asset raz, w najnowszej wersji; BEFORE/AFTER tylko dla zmian bieżącego checkpointu; historia wyłącznie na GitHubie. Obowiązuje oba agenty (AGENTS.md, CLAUDE.md, `docs/REPORTING_STANDARD.md`).
- **[AGENT · techniczne · 10.12.2026] Wdrożenie GD REVIEW CP022 (CP023):**
  - **Wycofanie wadliwej naprawy głowy CP022.** Przyczyny regresji twarzy: wygładzanie Laplace'a przypinało tylko koronę (sztywność „wyciekała” z twarzy); rigi Meshy ważą żuchwę i dolną twarz na obojczyki i Spine1, które chroniła reguła barków; promień 0,75 długości głowy był za mały dla wysuniętych twarzy. Poprawki w `RigidRegionRepair` (przypięcie wszystkich wierzchołków sztywnych, tryb 3 z promieniem 1,1, ochrona tylko ramienia, bez kości `*_twin`).
  - **Bramka v3 (`tools/unity/u09/U09RIG2.cs`).** Strefy sztywne (korona, górna i dolna twarz, głowa, barki, płyty) nie mogą się pogorszyć (> przed × 1,10 + 0,01 = odrzucenie). Szyja może przejąć zgięcie tylko, jeśli jej szczyt nie przekracza szczytu sprzed naprawy. Wynik: 0/35 modeli z gorszą twarzą lub koroną (CP022: 31/35). Głowa: 19 zastosowanych, 13 odrzuconych przez bramkę (zostają na wagach źródłowych), 2 niepotrzebne, 1 pominięta. Płyty: 10 zastosowanych.
  - **HERO-TANK-B hełm:** maska podhełmowa + pas przejściowy szyi (`U09HELM.cs`, siatka `SK_HERO_TANK_B_HLM`). Przebicia widoczne w czterech pozach 36/47/30/36 → 0. Wada znana: rąbek naramiennika i fałdy napierśnika podążają za głową w skrajnych pozach (zrośnięta geometria; wymaga osobnych siatek, P0-4).
  - **Stawy głowy:** LDR-DWARF, CRE-GARGOYLE, CRE-ICE-CONSTRUCT przeniesione w Blenderze (`tools/blender/u09_rig_head_fix.py`), oryginały w kopii zapasowej. LDR-OGRE: dwie głowy jako kości `HeadL_twin`/`HeadR_twin` + `MultiHeadRig` (runtime, test EditMode).
  - **Wysokości: jedno źródło prawdy** `Data/Races/race_heights.json` (tabela GD) → `RaceHeightTable` (runtime), `RaceHeightSync` (dane ras, buildery), `tools/local_ai/u03_produce.py`, `U09LDR`/`U09HGT2`. Prefaby zgodne ±2 %; wyjątki ESTIMATE (CRYPT, elity z hełmem bez referencji bez hełmu), DS (decyzja GD: 3 m anatomicznie czy wizualnie), BODY-Dwarf (praca innego agenta, nietknięta).
  - **HeadPosture nie blokuje ruchu:** profile `HeadPostureProfile` (Humanoid, SmallFolk, Brute, Creature, Boss) przypisane do 36 prefabów; w stanach Attack/Cast/Hit/Death lub z tagiem `HeadFree` korekta wygasa (0,2 s); API `Hold`/`Release` dla dialogu i interakcji. Kontrolery per archetyp (AnimatorOverrideController) – kolejny krok.
  - Status: IMPLEMENTED · ART REVIEW REQUIRED. ACCEPT_ART należy do właściciela.
- **[GD · review · 10.12.2026] GAME DIRECTOR REVIEW CP023 (ocena 8/10).**
  - Death Sovereign: 3,00 m wzrostu anatomicznego, bez korony i wyposażenia; wysokość wizualną raportować osobno. Po przeskalowaniu sprawdzić tron, IK, pelerynę, miecz, NavMesh i intro.
  - HERO-TANK-B jest preferowanym modelem (twarz i kierunek hełmu zachować). Zachować rig dwugłowego ogra, `race_heights.json` jako jedyne źródło prawdy i LATEST ONLY.
  - Nie raportować bezwarunkowo „0 regresji”, jeśli oznacza to tylko brak regresji ponad tolerancję. Ponownie zmierzyć zapisane prefaby (odchylenia > 2 % w CSV CP023). Poprawić płeć przywódczyń w `race_heights.json`.
  - P0: rzeczywista separacja wyposażenia; najpierw kompletny HERO-TANK-B jako wzorzec (hełm, naramienniki, napierśnik i płyty, broda i włosy, rękawice i karwasze, pas, broń i tarcza; pełna anatomia pod spodem). Trzy stany: bez zbroi, częściowy, pełny. Następnie 13 odrzuconych głów, kości szczęki i oczu, biblioteki animacji per archetyp.
  - ACCEPT_ART należy do właściciela; nie blokować produkcji oczekiwaniem.
- **[AGENT · techniczne · 10.12.2026] Wdrożenie GD REVIEW CP023 (CP024):**
  - **DS 3,00 m:** `estimate_race: human` w `race_heights.json`; prefaby DSM przeskalowane (1,4648 → 1,6186), anatomicznie 3,000 m (ESTIMATE, k = 1,148), wizualnie 3,027 m. Tron: stopy na stopniu, miednica 0,11–0,16 m wyżej, dłoń–ostrze 0,22–0,36 m; DS nie ma NavMeshAgent (statyczny boss); intro przechodzi wszystkie stany.
  - **Wysokości ponownie zmierzone z zapisanych prefabów** (`heights_ssot_cp024`): 31 PASS, 15 PASS (ESTIMATE), 7 ESTIMATE (wymagają referencji bez hełmu), 4 LOCKED. CSV CP023 pokazywał wartości sprzed zastosowania skali.
  - **Płeć przywódczyń:** LDR-GOBLIN, LDR-HELF, LDR-TROLL, LDR-UNDEAD, LDR-WELF = `f` (sprawdzone na referencjach LDR-*_FRONT).
  - **Uczciwa metryka bramki v3** (`rig_repair_v3_audit`): 0/35 regresji ponad tolerancję, ale surowy wzrost w co najmniej jednej strefie sztywnej w 18/35 (maks. +0,036), szersza metryka „face” CP022 wyższa w 9/35, szyja przejęła zgięcie w 15/35. Klasy: 10 bez zmian, 7 poprawa, 18 mieszane. Stwierdzenie CP023 „0 regresji” bez zastrzeżenia tolerancji było błędne.
  - **Modularny HERO-TANK-B (wzorzec):** 15 osobnych części na szkielecie ciała bazowego (Meshy HERO-TANK-B-BASE, 45 kredytów), maska ciała per część, `ModularOutfit` (Equip/Unequip/Swap/SetSlot/SetLoadout), kości Jaw/LeftEye/RightEye w awatarze, młot i tarcza w dłoniach (dopasowanie ESTIMATE). Hełm na nową głowę nie jest jeszcze dopasowany. Status: IMPLEMENTED · ART REVIEW REQUIRED.

## U09 · GD-2026-12-15-003-A · trzech agentów i zakładki Mr. Mak (15.12.2026, dyrektywa GD przekazana przez właściciela)
- Role: Claude = Core Engineering, Gameplay & World, integracja `main`; Codex = Character & Graphics Factory; Grok w Cursorze = Audio & Support Factory. Agent nie wykonuje zadań przypisanych innym.
- Integracja pracy Groka tylko przez osobną gałąź integracyjną; **scalenie z main wymaga zgody właściciela** (zgoda udzielona w U09-CP032; scalone jako 0c40326).
- Mr. Mak: stały pasek Przegląd · CLAUDE · CODEX · GROK · PRODUCTION · GDD · DECISIONS · BACKLOG · ARCHIWUM; stare karty sprintów tylko w ARCHIWUM (nic nie usuwamy); publikacja nie tworzy zakładek; EXE Mr. Mak bez zmian.
- Atlas v2 (z pracy Groka) jest materiałem referencyjnym — nie zastępuje bieżącego grafu `docs/production/`.
- Wykonane w CP031 (2d4b317, cc5c6e9). Wartości balansu w `CombatTuning` są strojeniem wykonawczym w ramach zatwierdzonego modelu D-010 (N/H/M + osobna warstwa Mythic+), nie nową decyzją projektową.

## U09 · CP032 · decyzje właściciela/GD i wykonawcze (15.12.2026)
- **Właściciel/GD (U09-CP032 i RESUME):** zgoda na scalenie `integration/ops-cleanup-001` (cce086d → 0c40326); usunięcie Meshy MCP, Unity MCP i Blender MCP z konfiguracji Cursora (Grok) z możliwością przywrócenia; rotacja klucza Meshy wykonywana przez właściciela, nowego klucza nie zapisujemy w repo ani raportach; izolacja Unity MCP Codexa od projektu Claude'a.
- **Wykonawcze (Claude, w ramach dyrektywy):**
  - Przerwania: model przydziału z czasem reakcji, cooldownami, priorytetem i koordynacją; bez losowego procentu porażki. Casty bossa w szale są nieprzerywalne.
  - Strojenie CP031 (`CombatTuning`) zostaje bez zmian – próby wyrównania parzystości (uptime 0,92/0,88, dodge bias) przestawiały kierunek w innych komórkach.
  - Kontrakt audio v1.1: okno preferowane + limit bezwzględny; decyzje dla DURATION_EXCEPTIONS (przyjęte/odrzucone) w `docs/production/contracts/AUDIO_EVENTS_CONTRACT.md` §7.
  - Licencja SFX `INTERNAL_PROTOTYPE_ONLY`: pliki tylko lokalnie (gitignorowane), publiczne filmy i Release bez SFX; wersja z SFX lokalnie do odsłuchu właściciela. Zmiana wymaga decyzji właściciela.
  - Światło sali tronowej: używamy istniejącej grupy świateł walki B (CP019) w trakcie walki + cieplejszy ambient pokoju; bez przebudowy sceny. ACCEPT_ART – właściciel.

## U09 · CP041 · parzystość świat/symulacja (16.12.2026, wykonawczo, odwracalne)
- **Wykonawczo (Claude):** jedna reguła doświadczenia, bossa i woli Władcy dla świata (PartyRunner/EncounterView) i symulacji (ExpeditionRunner): `ExpeditionRunner.Tier/IsBoss/AutoLord`. Wartość XP – skalibrowana (każda walka poza bossem = poziom 2), bo na niej oparto zatwierdzony balans CP028–CP033. Zmiana jednej linii, odwracalna.
- **Otwarte:** PD-011 (poziom XP zwykłej grupy) – do decyzji GD/właściciela; PD-009 uzupełnione o różnicę areny (uzasadnione uproszczenie).
- Dowody: `reports/U09/data/parity_cp041.json`, `docs/production/PARITY_CP041.md`.

## U09 · OPERATION VISUAL OVERHAUL (16.12.2026, dyrektywa GD przekazana przez właściciela)
- **GD/właściciel:** wstrzymanie rozwoju nowych mechanik rozgrywki (zamrożone: balans, ekonomia, trudność, AI, symulacja, mechaniki bossów, klasy, wyprawy, łupy; wyjątek – poprawki krytyczne). Claude = Lead Core Engineer & Technical Art Lead: 40% UI/UX, 40% modele/animacje/wsparcie Codexa, 15% światło/środowisko/materiały/VFX, 5% regresja i integracja. Codex = Character Factory, Grok = Audio, SAVITAR = niezależne QA, właściciel = ACCEPT_ART.
- **UI:** 10 koncepcji właściciela (Grafiki.zip, tylko lokalnie w `.local/vis01/`) to materiał analityczny – nie kopiujemy ich, nie używamy jako tła HUD i nie traktujemy przedstawionych mechanik jako zatwierdzonych. Trzy strukturalnie różne prototypy: A CLASSIC STRATEGY, B DUNGEON OVERLORD, C SOVEREIGN TACTICAL, na wspólnym systemie komponentów i trzech motywach frakcji (Władcy Krypty, Związek Wolnych Królestw, Zjednoczone Plemiona). Dotychczasowe motywy HUD A/B/C (CP030/CP036) stają się archiwalne; **PD-003 pozostaje otwarta** do wyboru właściciela spośród nowych prototypów.
- **Zakresy VIS-01…VIS-15** to etykiety zakresu na istniejącej roadmapie i numeracji CP U09 – nie osobny graf.
- **Wykonawczo (Claude):** HUD V2 (`SovHud`) jest prototypem wyłączonym domyślnie; dotychczasowy `DsHud` pozostaje domyślnym HUD (zero regresji); F4 przełącza układ (stary → A → B → C), F5 frakcję. Prototyp pokazuje wyłącznie istniejące dane i komendy (CombatSim.Intervene, auto Władcy, pauza, kamera). Władca nie ma modelu – w prototypie B jego ramka zawiera pieczęć, nie twarz innej postaci.
- **Wykonawczo (Claude):** ikony i materiały UI z lokalnego FLUX.1-schnell (Apache-2.0, 0 PLN, `tools/local_ai/vis_ui_icons.py`), ramki 9-slice frakcji generowane proceduralnie (`tools/ui/vis_frames.py`). Wybór wariantów ikon przez Claude to wybór techniczny (`art/source/ui/vis/picks.json`), nie ACCEPT_ART.
- **Bez zmian:** U09 otwarty, U10 nierozpoczęty; wydatki Meshy wymagają potwierdzenia budżetu; rotacja klucza Meshy wymaga potwierdzenia właściciela.

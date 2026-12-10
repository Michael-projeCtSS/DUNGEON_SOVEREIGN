# Art bible — direction approved; assets not yet approved

> Od U00 silnik docelowy to Unity 6 URP. Zasady ART-004 (dwie bramki: koncepcja, potem model w silniku) obowiązują bez zmian; „import do Godota” czytaj jako import do Unity.
## ART-001 · porównanie z S00

Galeria w `reports/SPRINT-00/index.html`, sekcja „Galeria i decyzje”. Wariant A ma ciepły kamień i turkusowy ogień, B ostrołuki i fioletowe płomienie, C jasną modularną posadzkę i miedziane światło. Wszystkie powstały lokalnie w FLUX.1 Schnell FP8 z seedem 42851, 1024 × 1024. Kamera wynika ze wspólnego opisu i seedu. Nie jest skalibrowaną kamerą 3D. Rekomendacja wykonawcy: C. Drużyna, pułapka i czytelność sylwetek pozostają do sprawdzenia w silniku po decyzji właściciela. Oryginały, prompty, czasy i źródła wskazuje `art/manifest.json`.

Stylized fantasy, slightly dark and rich colour accents, chunky expressive shapes, clear role silhouettes, hand-painted feel, Warcraft III/WoW inspiration without copied content. Original alternative-world designs, names, icons and models. Camera isometric/orthographic initially proposed; compare readable silhouettes at actual gameplay zoom. Avoid photorealism, generic low-poly-only look or excessively dark visibility. Use three local concepts (procedural Blender render, optionally ComfyUI after hardware check), consistent angle/light/scale. Compare wall/floor/boss/hero/readability; show true source and render status. Owner may choose, combine or reject. No final art before explicit approval. GLB, metres, Godot Y-up via exporter, Blender Z-up, consistent pivots, collision, material count, triangle count measured, rigs/animations validated at gameplay zoom. Save editable blend, scripts, reference and licence provenance. Use CC0/appropriately licensed assets; never assume downloaded models are free. All UI in Polish for initial build, labels concise; no clutter. Final style guide grows from approved renders.

## Wybór właściciela · 05.12.2026
C + A. Budujemy regularną posadzkę i czytelną kompozycję C z ciepłymi światłami, stylizacją i kontrastową magią A. B pozostaje odniesieniem dla przyszłych mrocznych biomów. ART-002 i modele S01 podlegają osobnemu odbiorowi.

## ART-002 · wykonanie do odbioru
Jeden obraz FLUX powstał z pikseli referencji C (70%) i A (30%) oraz nowego opisu, z denoise 0,73. Natywna scena używa oryginalnych modułów GLB, zmienności pigmentu łupka i ciepłych palenisk. Przegląd przed/po i status akceptacji znajdują się w SPRINT-01.

## ART-003 · Obserwatorium Ćmy
Właściciel skierował ART-002 i oprawę S01 do poprawy. C + A obowiązuje. ART-003 łączy oryginalne odgięte żebra i mosiężne skrzydła z chłodną płytą łupkową i czerwienią chorągwi. Oficjalne kadry Black Rook Hold i Darkheart Thicket służyły analizie grupowania cieni, przewężonych sylwetek i skali podpór. Referencje prowadzą do serwera wydawcy. Lokalny FLUX przygotował odrębne projektowe referencje dla Pixal3D. W grze działa sześć statycznych postaci. Przed animacją potrzebują rozdzielenia części, przeglądu topologii i riggingu. Rzeczywiste porównania dostępne są w reports/SPRINT-01A/index.html.

## ART-004 · tożsamość miejsca i modularny bohater
Właściciel skierował do przeprojektowania grafikę, postacie i rozplanowanie komnaty S01A. Działający prototyp stanowi punkt odniesienia dla mechanik i kamery. Aktualny odbiór obejmuje wyłącznie 2D. Arkusze A, B i C są propozycjami kultur, a ich wyposażenie można oceniać oddzielnie. Pełna analiza dostarczonych referencji i różnice między rodzinami są w reports/ART-004/analiza.md.

Sylwetkę budujemy od rasy. Proporcja głowy do tułowia, długość przedramienia, rozstaw barków, budowa stóp i żuchwa powinny przetrwać zmianę uzbrojenia. Wygląd indywidualny obejmuje rysy, włosy, zarost, blizny, tatuaże oraz warianty barwy skóry. Klasa wpływa na postawę, animacje i charakter magii. Kultura wpływa na stop metalu, splot, krój i zdobienia. Rola tank/healer/DPS opisuje zadanie w drużynie. Tę samą rasę można obsadzić w różnych klasach i po różnych stronach wyprawy.

Arkusz ras pokazuje odsłoniętą twarz, dłonie i kończyny w prostym stroju. Arkusze pancerzy, uzbrojenia i postaci pokazują odpowiednio części, osobne przedmioty i efekt złożenia. Przykład progresji ma zachować tę samą twarz i budowę ciała. Z jakością zmieniają się grubość osłon, podział płyt, sposób mocowania, obrys i wykończenie. Magia wyróżnia się własną plamą światła. Kolor rzadkości jest dodatkiem.

Każdy projekt przechodzi kolejno analizę, koncepcję, wybór właściciela, indywidualne referencje, model, Blender, import, porównanie z konceptem, akceptację modelu i dopiero potem zabudowę sceny. Porównanie obejmuje sylwetkę, proporcje, twarz, materiał, liczbę części, skalę oraz odczyt z gry.

## ART-005 · kalibracja kierunku
Przy ocenie orka należy porównać obrys żuchwy, kark, masę rąk i długość nóg z poprzednią bazą. Ciężar wojownika niosą łopatkowe płyty barków i powracający motyw piasty. U nieumarłych sprawdzamy oczodoły, mostek i proporcje kończyn. Dzwon, łuk i obciążniki stanowią projekt tożsamości regenta. Widok strategiczny pokazuje powiązanie pięciu wnętrz. Wszystkie te decyzje artystyczne pozostają propozycjami.

W ośmiokrokowym Schnell wartość denoise 0,915 w parze kontrolnej wyeliminowała obserwowalny wpływ szczegółu wejścia. Przy 0,74 pełne wejście zachowało rysunek, a pole 18 × 14 utraciło twarz i dłonie. Przy kolejnych zadaniach wymagających zgodności badaj wybrany graf, seed i zakres odszumiania. [Raport ART-005](../reports/ART-005/index.html)

## U01 · bazy ras i koncepcje świata oraz sprzętu · 07.12.2026
Styl obowiązujący: inspiracja Warcraftem bez kopiowania IP, oryginalne uniwersum, mocne proporcje ras, charakterystyczne sylwetki, ręcznie malowane heroic fantasy, duże czytelne kształty. Bez generycznych wróżek, przypadkowych stworów i low poly jako kierunku finalnego.

**Bazy ras (Unity).** Źródło: DS_RACE_REFERENCE_PACK/02_front_inputs (human, orc, undead_dark, werewolf). Pipeline: oczyszczenie marginesu kadru → Pixal3D (ComfyUI, workflow pixal3d_chest_api.json, 30k trójkątów, tekstury 1024) → Blender 5.3 w tle (`tools/blender/u01_race_bases.py`: spawanie wierzchołków, usuwanie drobnych wysp, skala do wysokości rasy, pivot między stopami, pakowanie ORM → MetallicSmoothness z metal=0 dla ciała, pomiar pozy) → FBX → Unity (postprocessor, URP Lit, prefab, staging). Wysokości robocze: człowiek 1,85 m, ork 2,20 m, nieumarły 1,80 m, wilkołak 2,35 m. Ograniczenia: włosy, zarost i przepaska są zlane z ciałem; tył i bok są rekonstrukcją generatora z jednego przodu; topologia trójkątna po remeshu, bez pętli pod deformację; albedo ciemniejsze od referencji; brak szkieletu i wag. Modele są bazą do retopologii i riggingu, nie gotowymi postaciami.

**Koncepcje.** Lokalny FLUX.1 Schnell FP8, 4 kroki, 1344×768 (świat) i 1024×1024 (sprzęt). Nazwy własne w promptach powodowały wpisywanie tekstu na obraz, dlatego kolejne prompty opisują obiekt bez nazw. Progresję jakości budujemy z czterech osobnych renderów tego samego elementu przy wspólnym seedzie, a nie z jednego kadru „czterech wersji”. Zestawy pancerzy rozpisano na sloty z TDD. Szczegóły i odrzucone próby: reports/U01/index.html, reports/U01/data/concepts.json.

**Oświetlenie oceny.** Staging Unity używa neutralnego światła (klucz 2,0 ciepłobiały, słaby chłodny kontur, ambient szary). Pierwsza wersja z mocnym niebieskim konturem zafałszowała barwę wilkołaka; porównanie z referencją robimy wyłącznie w świetle neutralnym.

## U02-RECOVERY · audyt regresu i nowy standard · 07.12.2026
Modele U02 odrzucone jakościowo. U01 jest minimalnym punktem odniesienia, nie maksimum. Nie akceptujemy generycznego low poly, koślawej anatomii, widocznych artefaktów AI, rozmytych tekstur, deformacji w animacji, utraty jakości przy optymalizacji ani maskowania wad oddaleniem kamery — postacie muszą dobrze wyglądać z bliska.

**Przyczyny regresu (dowody w reports/U02-RECOVERY).** (1) Retopologia voxel 7 mm → QuadriFlow 9k → relax zatarła twarz, dłonie i mięśnie; przy tym samym budżecie 16,5k zwykła decymacja collapse zachowuje formę, więc przyczyną jest metoda, nie budżet. (2) Geometryczne prostowanie ramion o 69° wyciągnęło barki. (3) Neutralna referencja z FLUX img2img (denoise 0,86) wprowadziła czerwone dłonie i stopy, płaskie cieniowanie i fałszywy podpis; generator dorobił turkusowe plecy; ponowny bake na 384 wyspy Smart UV (~80% atlasu) i zmiana odcienia dały plamy. (4) Import Unity identyczny dla U01 i U02 — nie jest przyczyną.

**Pipeline zatwierdzony (D-013).** Referencja produkcyjna 2D od GD (GATE 1) → Pixal3D (target generatora 30–50k albo 120k i lekka decymacja collapse z zachowaniem UV) → oryginalne UV i tekstury generatora bez re-bake i bez zmiany odcienia → szkielet i wagi przez siatkę pomocniczą (etap `keep`) → korekta wag barków → LOD osobno, LOD0 nietknięty. Porównania zawsze w identycznych warunkach (`tools/blender/u02_audit_render.py`). Wymagania bazy orka: masywna anatomia, poprawne dłonie i stopy, wyrazista twarz i kły, neutralna głowa bez włosów i zarostu, prosty ubiór, bez wbudowanego wyposażenia, T- lub A-pose, spójna kolorystyka, malarskie tekstury.

## U03 · neutralne bazy ras V2 · 08.12.2026
**Referencje.** Dla każdej brakującej bazy osobny obraz jednej postaci: wycinek figury z planszy GD `01_RASY/<rasa>/01_T_pose_pair_CONCEPT_ONLY.png` (zamalowany tytuł, emblemat i legenda; emblematy przypominające cudze frakcje nie trafiają do kadru) → powiększenie 4× → maska BiRefNet → szare tło → opcjonalne lustro czystszej połowy → FLUX Schnell img2img denoise 0,80 (wilkołak 0,85, minotaur 0,86 przy drugiej próbie), 8 kroków, 1024. Prompt: neutralna łysa głowa, bez zarostu, blizn i ozdób, prosty ubiór, bose stopy, T/A-pose. Bazy ludzi z dużych wejść V2 bez zmian. Atlasów ani ich małych wycinków nie podajemy do Pixal3D. Odrzucone ścieżki: txt2img (brak T-pose), img2img z kandydata człowieka (zostaje człowiekiem), doszlifowanie 1536 (posteryzacja).
**Generacja i obróbka.** Pixal3D 30k / 1024 (jak U01), siatka i UV generatora bez zmian (spawanie 1e-5, usunięte drobne wyspy). Generator pakuje ORM z metalicznością ≈0,7 — w Unity i w renderach QA metaliczność = 0 (skóra i futro matowe). Paleta: maska skóry (odległość Lab od koloru skóry z referencji) + URP Lit detail albedo ×2 — 6 tonów na rasę z `05_PALETY/palettes.json`; oczy, zęby i ubiór poza maską. Warianty twarzy: 5 proceduralnych blend shapes (szczęka, łuk brwiowy, nos, policzki, podbródek) na topologii bazy — robocze, nie rzeźba.
**Znane wady generatora (nie poprawiamy destrukcyjnie):** dodane włosy (wysoka elfka, orczyca, trollica), pięści zamiast palców (trolle), czarne dłonie (krasnoludka), artefakty przy dłoniach (nieumarła), obręcze na rogach (minotaur), owijki na łydkach zlane z nogą (krasnoludy, gnom M), miękka tekstura twarzy w zbliżeniu (atlas 1024). Każda wymaga nowej referencji lub nowej generacji, nie retuszu siatki.

## U03F · bazy F2 (trolle, taureni) · 08.12.2026
**Referencja.** Plansza właściciela w pełnej rozdzielczości, bez globalnego przerysowania FLUX. Ramiona odsunięte od tułowia w 2D: warstwa ramienia (składowa poniżej linii pachy z punktem dłoni) obrócona wokół barku o 22–24°, czapa barku zostaje na miejscu; kontrola: ramię nie może objąć > 25 % figury. Anatomia pikselowa (`u03f_anatomy.py`): dwa palce u stóp trolli z lustrzanego odbicia oryginalnego palucha i cień rozwidlenia; łuki stropu pach i usunięcie progów po obrocie. FLUX nie trzyma liczby palców (próby dawały 3–5), więc palce nie są inpaintowane.
**Siatka.** Pixal3D 30k, rzutowanie referencji z bake 2048 po dopasowaniu IoU (0,91–0,95). Artefakty generatora (halucynowany ogon trolla, grzebień na plecach trollicy) usuwane lokalnie: kasowanie ścian w pudełku, zamknięcie otworu, wygładzenie pierścieni; reszta siatki, UV i tekstur bez zmian. Kontrola topologii przed riggingiem: dłonie muszą być osobnymi składowymi od ud.
**Wynik.** Detal całej postaci 2,04–2,41 (U03 0,97–1,24; U01 ork 2,63). Trolle: 3 palce dłoni z kciukiem, 2 palce u stóp, kły z dolnej szczęki, długie uszy i nos. Taureni: kopyta rozszczepione, futro; taurenka z włosami w bazie (backlog), ogon bez kości (backlog).

## U03-ATLAS · 24 bazy, moduły, animacje · 08.12.2026
- Odświeżenie F2 (bez nowych obrazów): człowiek M/K, orczyca, nieumarły M/K, krasnoludka, gnom M/K. Wysokie elfy zostają w U03, bo F2 nie było lepsze; potrzebują nowej referencji (twarz, wtopione włosy elfki).
- „Pudełkowe” usta z raportów U03 i U03F to nie wada modeli, tylko import: Unity ustawiał wszystkie 5 wariantów twarzy na 100. Naprawione; zrzuty U03-ATLAS pokazują twarz Standard.
- **Atlas** to jedna scena Unity z 24 slotami w identycznym świetle. Każda baza ma status z macierzy wykonawcy (PASS/REVISE/BLOCKED/NOT RUN). Nic nie jest zatwierdzone przez właściciela ani GD.
- **Moduły wyglądu:**
  - Ogon bykoluda to osobna geometria z własnymi kośćmi, przypięta do Hips.
  - Irokez i broda trolla to osobne siatki na kości Head.
  - Ciała pozostają neutralne. Nie powstają pełne ciała dla kombinacji wyglądu. Kolory wyglądu realizują parametry materiału: maska skóry i 6 tonów.
- **Warianty twarzy (blend shapes)** są lokalne, ale zbyt słabe, żeby różnicować anatomię. Do zastąpienia landmarkami per rodzina lub modułami twarzy.
- **Animacje:**
  - 7 klipów U03/U03F to TECHNICAL PLACEHOLDER.
  - Test metody na orku pokazuje czytelne fazy ataku i czaru, pięść na broni i otwarte dłonie przy czarach. Nadal nie jest to jakość produkcyjna.
  - Rekomendacja i audyt licencji: `docs/ANIMATION_AUDIT.md`.
- Wilkołaczka BLOCKED: brak referencji. Zakaz generowania „kobiet z wilczą głową”.

## U04 · krypta DI-2, modularne lochy · 08.12.2026
- Kierunek: U01 DI-2 „Galeria krypty”, stylizowane heroiczne fantasy z malarskimi teksturami, inspiracja stylem bez cudzych assetów i emblematów. Paleta: chłodny niebieskoszary granit z mchem, ciemne żelazo, stary dąb, ciepłe płomienie, turkusowa magia.
- 37 referencji FLUX (lokalnie, 0 zł): moduły, rekwizyty, materiały, plansze nastroju. Odrzucone: MAT-STONE (sygnatura), MAT-METAL (kamień), MAT-CLOTH (artefakty).
- Malarski wygląd bez ręcznego malowania: detal z referencji materiałów × zmienność kamień po kamieniu × AO × rozjaśnione krawędzie × mech → bake BaseColor + Normal. Smoothness 0,14 (bez plastiku).
- Bramki ART-004: referencje i modele krypty powstały w trybie autonomicznym zlecenia GD i NIE zostały wybrane przez właściciela przed modelowaniem. Obie bramki są otwarte (wybory CRYPT-STYLE i CRYPT-KIT w raporcie U04).
- Różnice referencja ↔ model zapisane w raporcie: płomienie (bryły emisyjne zamiast VFX), mniej kryształów, prostsze okucia drzwi, łuk bez szczytu. Standard modułów: docs/ENVIRONMENT.md.

## U05 · koncepcje po CRYPT-STYLE: REVISE, VFX, audyt postaci · 08.12.2026
- 36 z 49 plansz FLUX (lokalnie, 0 zł, `tools/local_ai/u05_factory.py`, dziennik z uwagami `reports/U05/data/concepts.json`):
  - krypta w kierunkach A (monumentalna nekropolia), B (lodowy grobowiec) i C (złoty pałac pogrzebowy);
  - 14 kultur, 6 monumentów i 10 koncepcji postaci legendarnych.
  - Status: ART REVIEW REQUIRED. Generację przerwał system (brak RAM).
- Ryzyka IP:
  - Kierunek B i kultura lodu zbliżają się do motywu „lodowego króla”, więc nie proponuję ich dla domeny Króla Śmierci.
  - Król Śmierci V1 ma kolczastą koronę i topór; V3 ma rogi. Oba nie spełniają briefu korony-dzwonu.
  - Kilka plansz ma pseudo-podpisy do wycięcia.
- VFX: 7 efektów cząsteczkowych (ogień, dym, kurz, mgła, iskry, runy, nekromancja), proceduralnych i bez cudzych assetów. Ocena: ART REVIEW REQUIRED.
- Audyt dłoni i twarzy 37 baz: `docs/CHARACTER_AUDIT_U05.md`. Poprawki (ogr, ork) NOT RUN.
- Bramki ART-004: żadnej koncepcji U05 nie wybrał właściciel. Modele 3D postaci legendarnych nie powstały (zgodnie z briefem).

## U06 · Death Sovereign po REVISE, środowiska · 08.12.2026
- FLUX Schnell lokalnie (0 zł). Hi-res: Lanczos ×1,5 w pikselach + VAE encode + 4 kroki przy denoise 0,4, bez schodkowych krawędzi latentnego upscalingu. Dziennik: `reports/U06/data/concepts.json`.
- Runda 1: DS-A-BELL, DS-B-HALO, DS-C-KEY (9 ujęć każdy) i MIX `DS-MIX_FINAL` (B + dzwon A, paint-over). Decyzja właściciela: REVISE.
- Runda 2 (`DS2_BOARD`):
  - A Frozen Death King `DS2-A-FROZEN_s0` (rekomendacja);
  - B Eternal Undead Emperor `DS2-B-EMPEROR_s0`;
  - C Dread Sovereign `DS2-C-DREAD_s0_C`;
  - zbliżenia hełmów (crop + img2img 0,42), key arty, `DS2-A-POWER_s0_C` (aureola jako efekt), `DS2-A-TOPDOWN_s1`.
  - Status: ART REVIEW REQUIRED.
- Ryzyko IP: archetyp świadomie bliski Lich Kinga (polecenie właściciela). Odrębność opiera się na hełmie (A ma metalową, czaszkopodobną zasłonę i koronę z kolców), mieczu (lodowy jelec, kula w głowicy, bez czaszki i skrzydeł znanego runicznego miecza z istniejącej franczyzy) i symbolice Popielnego Dzwonu. Wymaga oceny człowieka.
- Środowiska (`ENV_BOARD`): ENV-GATE_s0, ENV-THRONE_s1, ENV-BRIDGE_s1_C, ENV-BELL_s0, ENV-CRYPT-ISO_s1. Status: ART REVIEW REQUIRED.
- Pseudo-podpisy (FLUX odtwarza znaki wodne z danych treningowych): wykluczam takie ujęcia albo je przycinam; inpainting wpisuje nowy tekst.

## U07 · produkcja: DS3, sala tronowa, wyposażenie · 09.12.2026
- DS3 (referencja produkcyjna Death Sovereigna): `reports/U07/media/DS3_BOARD.webp`. MASTER = `DS3-FINAL_s2_RC` (img2img z DS2-C + korekta kolorów `tools/art/u07_ds_recolor.py`). Paleta: stal #14171d / #232a35, srebro #a9b3bf, granat #101a33, czerń #0b0c0f, lód #5fc8ff, oczy #9fe6ff. Widoki txt2img (front/bok/tył) mają inny hełm: tylko proporcje. ART REVIEW REQUIRED.
- Środowiska U07: kit `tools/blender/u07_throne_kit.py` (szczegóły w docs/ENVIRONMENT.md). Zimne światło przy tronie, ciepły ogień tylko przy wejściu.
- Wyposażenie U07F: `tools/blender/u07_arms_kit.py`, konwencje w docs/EQUIPMENT.md. Bez motywów czaszek i bez cudzego IP.
## U08 · ART OVERHAUL · 09.12.2026
- Decyzje: ENV-U07 i EQUIP-U07 mają REJECT_ART / KEEP_TECH, a ART-PIPELINE: OVERHAUL. Audyt strat jakości: docs/ART_PIPELINE_AUDIT_U08.md; audyt ras: docs/RACE_AUDIT_U08.md; plan Nekropolii: docs/NECROPOLIS_VS_U08.md.
- Pipeline U08 (`tools/local_ai/u08_mesh.py`): TRELLIS.2 upsample 1536, remesh 1024 / 2 przebiegi wygładzania, mesh gry 60k–250k ścian z atlasem 4096, mapy bakowane z mastera, master GLB zawsze zapisany lokalnie. Pixal3D tylko do porównań kolorów.
- Materiały URP (`tools/art/u08_tex_urp.py`): metal z kanału B mapy ORM. Gładkość odbudowana z detalu albedo, bo stała chropowatość generatora dawała wygląd plastiku.
- Kategorie produkcji:
  - UNIQUE_FIXED: kompletny model, broń osobno przy animacji; obejmuje legendy i bossów, np. Death Sovereign.
  - CREATURE_VARIANTS.
  - MODULAR_HERO: drużyny i rajdy do 40 osób, stałe ID części.
- Death Sovereign v0 (UNIQUE_FIXED, 3,0 m): `Art/Characters/Unique/DeathSovereign`, `PF_U08_DeathSovereign_v0`, scena `U08_DeathSovereignStudio`. Status: ART REVIEW REQUIRED, nie ACCEPT_ART.
- Referencje (FLUX Schnell): `tools/local_ai/u08_refs.py`, rejestr `reports/U08/data/refs.json`.
  - Bohaterowie: img2img na sylwetce bazowego ciała danej rasy (szary manekin), żeby pancerz pasował do bazy.
  - Rekwizyty monumentalne: osobna referencja dla każdego obiektu.
- Oświetlenie: key / fill / rim, ciepła pochodnia kontra zimny lód, bez płaskiego niebieskiego.
- Death Sovereign v1 (UNIQUE_FIXED): ciało bez miecza wycięte z siatki TRELLIS (`tools/blender/u08_split_region.py`) i miecz jako osobny asset (`u08_weapon_align.py`, `SM_DS_Sword_v1`) na sockecie `Socket_Weapon_R`, który odtwarza pozę mastera (`u08_socket_from_cut.py`). Prefaby `PF_U08_DeathSovereign_v1_NoSword`, `_Armed`, `PF_U08_DS_Sword_v1`.
- Rekwizyty monumentalne (osobne referencje, TRELLIS.2, `tools/art/u08_prop_chain.sh`):

  | Rekwizyt | Wymiary |
  |---|---|
  | posąg króla | 12 m |
  | tron | 9 m |
  | brama | 25 × 18 m |
  | filar | 18 m |

  Prefaby `PF_U08_*_v1` mają collider i flagi statyczne. Wszystkie: ART REVIEW REQUIRED.
- Wielka Sala (36 × 60 m, sklepienie 24 m): scena testowa `U08_Necropolis_HallTest`. Architektura ścian i sklepienia to wciąż BLOCKOUT; referencje modułów (przęsło ściany, kolumna nawy) są w kolejce.
  - Światło: ciepłe kosze z ogniem i iskrami (VFX U05, KEEP_TECH) kontra chłodne kontry na posągach, mgła przy posadzce i świecący kryształ tronu.
  - Post: ACES, bez split toningu, który dawał płaski błękit.
- Drużyna (MODULAR_HERO, krok 1: kompletna postać): tank, healer, łotrzyk, mag, łowca, gwardia DS. Źródło: FLUX img2img na szarych manekinach baz ras, potem TRELLIS.2 (`tools/art/u08_hero_chain.sh`). Prefaby `PF_U08_Hero*_v1`, scena `U08_Lineup`.
- U08I · rig ubranych postaci (`tools/blender/u08_autoskin.py`): wagi przenoszone z powierzchni ciała bazowego U03F w pozie A, szkielet skalowany do wzrostu bohatera (`--keep-height`). Import Humanoid przez `CharacterArtPostprocessor` (pliki `Unique/**/*_Rig.fbx`), kontroler rasy U03F, prefaby `PF_U08_Hero*_v1_Rig`.
  - Spoczynek: pierwsza klatka Idle. `--fit-legs` obraca uda tak, żeby kostki szkieletu stanęły nad stopami siatki (szeroka poza bazowa U03F).
  - Test klipów w Unity (`reports/U08/unity/anim/party_clips.png`): łotrzyk, tank, healer, łowca i gwardia deformują się poprawnie.
  - Prawa noga `HumanMale` (wyjaśnione i naprawione 09.12.2026): w grze nie było błędu. Animator z kontrolerem `AC_U03F_HumanMale` gra klipy poprawnie (`live_HumanMaleBody_*.png`, obie stopy na 0,11 m). Zgiętą nogę dawała wyłącznie moja uprząż podglądu: `AnimationMode.SampleAnimationClip` oraz surowy `PlayableGraph` dla klipów HumanMale. Naprawa: arkusze klipów renderowane ścieżką gry (Animator, kontroler rasy, `Play` i `Update`), a tank i łowca wrócili do własnych klipów `HumanMale`. Zastępcze klipy `UndeadMale` usunięte. Dowody: `humanmale_fixed.png`, `party_clips.png`.
  - Mag (`--skirt`): wierzchołki szaty odległe od kości nóg idą za biodrami z płynnym przejściem do ud, więc panel między nogami już się nie rozciąga (`mage_skirt.png`). Przy rąbku zostaje drobny pas; pełne rozwiązanie to kości spódnicy albo cloth.
  - Klipy U03F to testowe animacje o małej amplitudzie. Docelowa biblioteka jest BLOCKED do czasu pobrania pakietu CC0 przez właściciela.
- Drugi zestaw rekwizytów (referencje zatwierdzone roboczo do 3D 09.12.2026, bez akceptacji jakości):

  | Rekwizyt | Wymiar | Uwagi |
  |---|---|---|
  | przęsło ściany | 12 m (szer. 7,3 m) | moduł kafelkowany |
  | kolumna nawy | 18 m | |
  | kosz z ogniem | 1,9 m | |
  | sarkofag z efigią | 1,6 m | |
  | ołtarz-relikwiarz | 2,0 m | |
  | kryształ dusz | 3,6 m | |

  Kryształy dostały mapę emisji z maski niebieskich partii albedo (świeci tylko kryształ). Prefaby `PF_U08_*_v1`, ART REVIEW REQUIRED, przegląd: `reports/U08/review/env2_review.png`.
- Sale (scena `U08_Necropolis_Rooms`, `AgentScripts/U08Rooms.cs`):
  - Rotunda rytualna: średnica 32 m, 14 przęseł, 8 kolumn, krąg run, kryształ dusz, ołtarz, kosze.
  - Krypta królewska: 24 × 40 m na poziomie −4,8 m, 10 sarkofagów, relikwiarz.
  - Kopuła (półsfera skierowana do wnętrza), sklepienie krypty, posadzki i ściana szczytowa to BLOCKOUT.
  - NavMesh (NavMeshSurface z colliderów fizycznych): wszystkie trzy ścieżki testowe PathComplete:
    - rotunda, wejście → ołtarz: 20,6 m;
    - rotunda, obejście kryształu: 12,2 m;
    - krypta, wejście → relikwiarz: 33,7 m.
  - Znaleziony błąd: spłaszczony prymityw `Cylinder` zachowuje `CapsuleCollider`, który staje się kulą o promieniu 18 m. Zastąpiony `MeshCollider`.
- Wielka Sala: produkcyjne kosze z ogniem zamiast blockoutu oraz 2 × 4 przęsła ścian w skali 2 (24 m) przed blokami tła. Drużyna U08 stoi w sali na rigach Humanoid w idle, przez ścieżkę Animatora gry (`hall_hero_entrance`, `hall_party_front`). Sklepienie i posadzka to nadal BLOCKOUT.

## U09 · Visual Style Guide · jeden świat, jeden język wizualny · 10.12.2026
Status: przewodnik roboczy agenta oparty na dyrektywie nocnej i bibliotece właściciela. Właściciel może go zmienić. Nie oznacza akceptacji assetów (ART REVIEW REQUIRED).

**Kierunek**
- Heroic dark fantasy, premium MMORPG.
- Ręcznie malowany realizm o czytelnych, nieco przerysowanych proporcjach: duże dłonie, naramienniki i broń.
- Materiały PBR bez plastikowego połysku. Metal z wyraźnym zużyciem i złotym lub brązowym detalem.
- Ciepłe światła lokalne, chłodne cienie.

**Paleta frakcji (heraldyka obowiązkowa)**
- **Wolne Królestwa:** kość słoniowa, szmaragd, morski, złoto; gryf i korona. Bez niebiesko-złotej heraldyki znanej marki.
- **Zjednoczone Plemiona:** ciemna zieleń, ochra, brąz; rogata czaszka. Bez czerwono-czarnej heraldyki znanej marki.
- **Lordowie Krypty / Nekropolia:** fiolet, srebro, lodowy błękit; czaszka, kolce, filigran, pęknięcia z lodową poświatą.

**Sylwetka i skala**
- Wysokości ras według danych U09LDR: człowiek 1,85; krasnolud 1,35; gnom 1,05; wysoki elf 1,95; ork 2,2; troll 2,4; ogr 2,9; Bullkin 2,5.
- Broń i wyposażenie w realnej skali (U09ARM, ESTIMATE).
- Przy porównaniach stawiamy w kadrze bazę U03F jako miarę.

**Geometria**
- Peleryny, szaty, spódnice i broń to osobne siatki (U09, `docs/CHARACTER_GEOMETRY_STANDARD.md`).
- Referencje bohaterów i baz robimy bez długiej tkaniny.

**Referencje**
- Każdy obiekt dostaje własną referencję produkcyjną: przód, a dla postaci także tył; neutralne szare tło, równe światło, bez tekstu.
- Całych atlasów nie podajemy do 3D.
- Odrzucone modele i placeholdery nie wyznaczają stylu.

**Weryfikacja**
- Każdy asset sprawdzamy w Unity obok istniejących modeli, tą samą kamerą i światłem.
- Plansze GD: referencja | Meshy | Unity (`reports/U09/review/meshy/gd_compare/`).

**Biblioteka referencji właściciela (`.local/referencyjne_obrazy_utworzone`, tylko lokalnie)**
- Pakiety: ENVIRONMENT_REFERENCE_ATLAS (domeny DS, Void, Crypt Empress, Iron Forge, Blood Court i inne), FAUNA_FLORA, FREE_KINGDOMS (rasy), UNITED_TRIBES (orkowie, trolle, Bullkin, gobliny, ogry, nieumarli), WORLD_REFERENCE_ATLAS (nekropolia, dzikie stwory, lochy, budynki, architektura modularna, rekwizyty, biomy, broń i zbroje).
- Wykorzystane w U09:
  - 08_WEAPONS_AND_ARMOR, plansza B: 17 referencji zbrojowni;
  - 01_NECROPOLIS_CREATURES: 12 stworów;
  - plansze GD przywódców.
- Ograniczenia: wycinki mają ok. 90×120 px (CONCEPT_ONLY_NEEDS_HIRES), więc referencje produkcyjne generujemy od nowa i odnotowujemy w ledgerze.

## ONE GAME · ONE ART STYLE · ONE QUALITY STANDARD (GD, 10.12.2026)
**Kategorie postaci.** Te same nazwy w katalogach, galeriach, nagraniach, prefabach i raportach:
- RACIAL_LEADERS;
- CRYPT_LORDS;
- LEGENDARY_CHARACTERS;
- MMORPG_HEROES;
- BASE_RACES (obie płcie);
- CREATURES;
- ELITES;
- BOSSES;
- FAUNA;
- EQUIPMENT.

Kategoria nie tworzy nowej tożsamości: jeden byt ma jedno ID. Crypt Lord pełniący rolę bossa ma w BOSSES tylko odwołanie do swojego ID z CRYPT_LORDS. Dotychczasowe etykiety `leaders_CREATURES` / `leaders_HEROES` / `leaders_LEADERS` są wycofane.

**Bazowe modele ras:**
- Stare bazy (m.in. HumanMale U03) odstają od Meshy: twarz, anatomia, skóra, proporcje. Pozostają LEGACY / TECHNICAL PLACEHOLDER (skala, testy rigu) i nie definiują stylu.
- Audyt obejmuje wszystkie rasy i obie płcie.
- Nowe bazy powstają pod modularne wyposażenie, fryzury i warianty twarzy, w standardzie jakości przywódców ras.

**Jakość:** zwykły bohater w legendarnym wyposażeniu ma wyglądać jak przywódca. Różnicę tworzą wyposażenie, sylwetka i tożsamość, a nie inny standard grafiki.

**Plansze porównawcze:**
- każda postać ma podpis: ID, kategorię, wysokość i status;
- stare modele tylko w jawnych porównaniach LEGACY vs NEW albo jako odniesienie skali.

## GLOBAL CHARACTER EQUIPMENT STANDARD · niezależna geometria wyposażenia (GD, 10.12.2026)
**Metal zachowuje się jak metal, tkanina jak tkanina, a ciało jak ciało.** Pełna specyfikacja: `docs/CHARACTER_GEOMETRY_STANDARD.md`, sekcja EQ.
- **Klasy geometrii:**
  - RIGID: hełmy, korony, maski, naramienniki, płyty, tarcze, broń, klamry; mocowanie w sockecie lub na jednej kości;
  - SKINNED: ubrania i skórzany pancerz;
  - CLOTH: peleryny, szaty, tabardy.
- **Hełmy i nakrycia głowy:**
  - zawsze osobna siatka na `Head` socket;
  - pod spodem kompletna głowa z włosami przy skórze;
  - wymiana przez `HeadgearMount`, przyłbica przez `VisorHinge`.
- **Meshy:**
  - Referencję ciała generujemy bez hełmu; hełm, naramienniki i broń dostają osobne referencje izolowanych rekwizytów.
  - Koncept jest celem wizualnym, a nie jedną nierozdzielną siatką.
  - Hełm z jednego obrazu (meshy-7.1) wychodzi czysty i pusty w środku.
  - Ciało z dwóch widoków (multi-image) potrafi wygenerować skorupę hełmu z tyłu czaszki: każdą głowę sprawdzamy z tyłu, zanim trafi do riggingu.
- **Audyt (10.12.2026, 35 modeli Meshy):**
  - Wszystkie nakrycia głowy RIGID są wtopione w głowę i rozciągają się przy obrocie głowy: korona p95 od 2 do 43 %, przy progu PASS < 1 %.
  - Wszystkie naramienniki rozciągają się przy ruchu ręki: p95 od 10 do 41 %.
  - Lista napraw: `reports/U09/data/equipment_audit.csv`.

## Rig, skala i postawa głowy (GD REVIEW CP021, CP022 · 10.12.2026)
- **Postawa:** postacie humanoidalne używają `AC_U09_Hero_Shared` i `HeadPosture` (głowa −20…+12°). Klipy orka tylko dla orków.
- **Skala:** wysokość mierzymy z wypalonej siatki (`tools/unity/u09/U09HGT.cs`), tolerancja ±3 %; plansze `reports/U09/review/scale/`.
- **Sztywne strefy:** czaszka, korona i metalowe płyty barków nie mogą się rozciągać. Naprawa wagami (`RigidRegionRepair`) jest tymczasowa; docelowo osobne siatki.
- **Twarz:** nowe postacie przygotowujemy pod mimikę (kość Jaw, kości oczu, 15 wizemów, podstawowe emocje). Szczegóły w `docs/CHARACTER_GEOMETRY_STANDARD.md`.

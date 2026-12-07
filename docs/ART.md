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

# Handoff · ART-005 / pojedynczy ork · 06.12.2026

Codex zakończył jedną próbę Pixal3D z przekazanego orc.png. Szczegóły lokalne w reports/ART-005-PILOT/REVIEW.md i report.json. Surowy GLB i Blender w .local/orc-pilot. Izolowany Godot w .local/orc-pilot/godot. Cztery zdjęcia przeszły kontrolę wizualną. 30 000 trójkątów, eksport 4296172 B, trzy tekstury 1024 × 1024, 46.579 s generacji, koszt 0 zł. PASS import Blender/Godot. FAIL ścisła T-pose i rozdzielenie części. NOT RUN rigging i animacje.

Właściciel zatwierdził tylko próbę orka. Zestaw DS_RACE_REFERENCE_PACK zastępuje wcześniejsze losowe referencje baz rasowych. Produkcja kolejnych ras wymaga decyzji. Priorytet werewolf i undead_dark. Zachować wilczy pysk, grzywę i digitigrade wilkołaka oraz wychudzoną, mroczną anatomię nieumarłego. Model bazowy orka zawiera zlane włosy, zarost i ubiór. Wymaga ręcznej korekty topologii i pozy przed dalszym etapem.

Paczka lokalna exports/review/ART-005_PILOT_REVIEW.zip zawiera REVIEW, wyniki i cztery natywne zdjęcia. Materiały wejściowe i pochodne zachowano lokalnie, ich prawa publicznej dystrybucji wymagają potwierdzenia. Baza Git przed pilotem 8c0662f. Zmienione pliki to skrypt pojedynczej generacji, kontrola Blendera, gitignore, decyzje, backlog i handoff. S01A zachowuje działającą scenę. Następny krok to ocena orka przez właściciela.

## Wcześniejszy stan

# Handoff · ART-005 / Kalibracja stylu

**Codex, 06.12.2026. Sześć koncepcji czeka na decyzję właściciela.** Game Director pozytywnie ocenił proces, raporty i architekturę postaci w ART-004. Grafika okazała się zbyt bliska przyziemnemu średniowiecznemu RPG. Punkt odniesienia atlasu to `44150ab78d9e1fd674656a817a7610cea64225ae`. Grywalną komnatę i kamerę zachowano na wersji S01A.

## Odbiór

W Mr. Mak otwórz **ART-005 · Kalibracja stylu**. Raport kanoniczny to `reports/ART-005/index.html`. Sześć bezstratnych obrazów jest w `reports/ART-005/concepts/`, zaś `baselines/` zawiera wyłącznie zestawienia i wycinki poprzednich plansz. W raporcie kliknij dowolny obraz, aby go powiększyć. Można wskazać całą planszę lub jej element, dopisać uwagę i przekazać JSON albo zaznaczony tekst do rozmowy.

Paczka dla Game Directora to `exports/review/ART-005_REVIEW.zip`. Po rozpakowaniu otwórz `index.html`. GIT_INFO.md wskazuje dokładny commit zamknięcia i porównanie ze zdalną gałęzią main przy eksporcie. [Repozytorium projektu](https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN)

## Wyniki

- 25 lokalnych wywołań 2D na FLUX.1 Schnell FP8, łącznie 293,054 s czasu serwera. Liczba obejmuje poprawki, fragmenty złożonego widoku lochu i diagnostykę. Sześć końcowych tematów. Koszt płatnych API 0 zł.
- **PASS** dla testu przy stałym seedzie. Przy ośmiu krokach i denoise 0,915 szkic pełny i zredukowany do 18 × 14 dały identyczne obrazy. Przy 0,74 utrzymanie szczegółu wejścia pozwoliło zachować rysunek twarzy oraz dłoni. W drugiej parze średnia bezwzględna różnica kanałów RGB wyniosła odpowiednio 24,025, 21,560 i 24,430 poziomu w skali 0–255.
- **PASS** dla sześciu par porównawczych, identyfikatorów, źródeł i zgodności pikseli twarzy Ruka w oknie 82 × 54 px. Występują różnice obrysu płyt między arkuszem a ubranym wojownikiem. Skała obrzeża i progi przejść na widoku strategicznym pozostają uproszczone.
- **PASS** dla importu i 120 klatek smoke istniejącej sceny Godota. Badanie nie obejmowało integracji nowych modeli ani testu rozgrywki przez człowieka.
- **PASS** dla galerii i decyzji w ramce Chrome oraz rozpakowanego HTML. Ręczna obsługa w natywnym oknie Mr. Mak pozostaje **NOT RUN**.
- **NOT RUN** dla Redux, ControlNet, USO, IP-Adapter i Klein. Sprawdzono rzeczywiste wagi i wejścia loaderów. Alternatywy z rozmiarami i wymaganiami opisano w `reports/ART-005/analiza.md`. Nie instalowano dodatkowych wag.

## Źródła i dalszy krok

Źródłami technicznymi są `tools/local_ai/art005_*.py`, receptury i wyniki w `reports/ART-005/generacje.json`, kontrola w `kontrola.json`, szablon raportu oraz `art/manifest.json`. Referencje właściciela i szkice robocze pozostają prywatne. ART-004 zachowuje poprzednie obrazy i swój oddzielny formularz.

1. Właściciel ocenia Ruka bez wyposażenia i w pancerzu, nieumarłego, regenta, komplet uzbrojenia oraz pięciokomnatowy kompleks. Dla MIX podaje identyfikatory oraz sposób połączenia.
2. Następna sesja zapisuje jawne wybory w docs/DECISIONS.md. Indywidualne referencje produkcyjne dotyczą wybranych składników. Osobnej zgody wymaga próba z nowymi wagami.
3. Bramka zatwierdzenia modelu po porównaniu w Godocie nadal obowiązuje. S02 pozostaje odłożony.

# Handoff · S01A / Obserwatorium Ćmy

**Codex, 05.12.2026. Iteracja korekcyjna gotowa do odbioru.** Właściciel skierował oprawę ART-002 i kamerę S01 do poprawy. Końcowy odbiór grywalności zależy od oceny S01A.

## Uruchomienie

Otwórz `project.godot` w Godot 4.7.2 i naciśnij **F5**. Scena startowa to `scenes/room/first_room.tscn`. WASD i strzałki przesuwają względem kamery, Q/E obraca, przeciąganie środkowym przyciskiem zmienia azymut i nachylenie. PgUp/PgDn zmieniają kąt, kółko reguluje zoom, R resetuje. 1 buduje, 2 rozbiera, LPM wybiera krawędź lub mur, Z cofa, Esc lub PPM anuluje. Stan konstrukcji dotyczy jednego uruchomienia.

## Przegląd dla właściciela i Game Directora

- Raport `reports/SPRINT-01A/index.html`. Osobna karta Workspace **Obserwatorium Ćmy** oraz zakładka **Dungeon Sovereign → SPRINT-01A**. Galeria i klip z silnika są w podkatalogu native, ART-003 i szczegółowe metryki generowania w art.
- Paczka `exports/review/DUNGEON_SOVEREIGN_S01A_REVIEW.zip`. Rozpakuj całość i otwórz index.html. REVIEW.md zawiera rekomendację i pytania do właściciela. GIT_INFO.md podaje dokładny commit zamknięcia oraz wynik odczytu zdalnej gałęzi w chwili eksportu.
- Poprzednie raporty SPRINT-00 i SPRINT-01 zachowano. Baza S01 to `2ba583ddc22105870efc22495ef76a6750ea9afe`. Checkpoint sceny, modeli i dowodów S01A to `e458cf1b8b2b458e4e2f7cef1c224bc587ae73d9`. Handoff oraz eksporter należą do następującego po nim commitu zamknięcia. Publiczny origin to https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN, gałąź main.

## Zmiany i dowody

16 GLB w assets/generated/s01a, wyjściowe siatki i materiały w art/manifest.json. Osiem modeli AI obejmuje przęsło, skrzynię i sześć postaci. Osiem modułów proceduralnych obejmuje płytę, ścianę, filar, bramę, pochodnię, podest, sztandar i pułapkę. Generator lokalny to tools/local_ai/s01a_factory.py. Obróbka i generatory są w tools/blender. Obce kadry referencyjne wskazano linkami do wydawcy.

- PASS dla czystego importu z indeksu Git, 120 klatek smoke, 17 testów logiki oraz 30 prób wejścia i kamery w rzeczywistej scenie. Wykonano syntetyczne zdarzenia w viewporcie, w tym obrót o 409,5°, dwie projekcje i cztery strony. Kontroler i cutaway są w scenes/room, skrypty testów i filmu w tools/godot. Na stanowisku właściciela nie przeprowadzono odbioru przez człowieka.
- RTX 5080, 1920 × 1080 z odczytu bufora, VSync wyłączony. Compatibility z limitem 240 przez 20 s po 2 s rozgrzewki osiągnął 240,04 FPS, p99 4,233 ms. Przy wyłączonym limicie uzyskano 829,60 FPS, p99 1,835 ms. Forward+ w osobnym procesie osiągnął 240,04 FPS, p99 4,217 ms. Pamięć RAM procesu, estymacja alokacji silnika, pamięć całej karty, liczby prymitywów i wywołań rysowania są w trzech plikach perf-*.json. VRAM procesu według sterownika pozostaje NOT RUN.
- Klip trwa 12,625 s i zawiera 303 klatki w 1280 × 720. Galerię, formularz, widoczny tekst wyborów i zgodność pobranego JSON przetestowano w Chrome w osadzonej ramce. Rozpakowany raport otwarto także z dysku. Ręczne kliknięcie w aplikacji Mr. Mak i niezależny odbiór pozostają NOT RUN.
- Lokalna fabryka wykonała 11 obrazów i 7 nowych modeli w 299,169 s czasu serwera łącznie. Skrzynia wykorzystuje wcześniej wygenerowany obiekt właściciela. Płatne API 0 zł. TRELLIS.2 nie był potrzebny do tej próby.

## Ograniczenia i kolejny krok

Postacie mają statyczne pozy. Przed animacją wymagają przygotowania siatek, broni i riggu. Niektóre cienkie części uzbrojenia tracą ostrość z bliska. W widoku strategicznym tank i łucznik mają niewielki kontrast względem podłogi. Obniżanie ścian odsłania grę, ale spłaszcza widoczny profil ozdób. Powtarzalność obrysu sali i przęseł jest wyraźniejsza niż w ART-003.

1. Właściciel ocenia osobno S01A-VISUAL, S01A-CHARACTERS, S01A-CAMERA i S01A-PLAYABLE. Formularz początkowo pozostawia wszystkie wybory puste.
2. Następna sesja zapisuje rzeczywiste wybory w docs/DECISIONS.md. S02 wymaga osobnego zlecenia. Obowiązują D-001–011 i ART-001 C + A.
3. Na początku sesji sprawdź blokadę, status, fetch i zdalną gałąź. Na zakończenie publikuj kartę i paczkę według docs/PRODUCTION.md. ZIP pozostaje poza Git.

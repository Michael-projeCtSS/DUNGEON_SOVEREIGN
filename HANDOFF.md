# Handoff · S00 / ART-001

Codex, 5 grudnia 2026. **Etap oczekuje na decyzję właściciela i Game Directora.** Git na gałęzi master, bez pierwszego HEAD. Pierwotna paczka i praca właściciela pozostają w drzewie roboczym. S01 oczekuje na zgodę.

## Otwórz wynik

- Raport i formularz: `reports/SPRINT-00/index.html`, sekcja „Galeria i decyzje”.
- Obrazy 1024 × 1024 i metadane poszczególnych zadań: `reports/SPRINT-00/ART-001/`.
- Karta Mr. Mak: Dungeon Sovereign → SPRINT-00. Kopia w `workspace/2026-12-05_dungeon-sovereign/SPRINT-00/index.html`.

## Zweryfikowany stan

- PASS · Godot MCP 0.1.2 odczytał stan edytora 4.7.2, projekt i drzewo DungeonStarter. Blender MCP odczytał Camera, Cube i Light; po eksporcie końcowy odczyt był identyczny. Edytor Godota zakończył test na main.tscn, bez uruchomionej gry i niezapisanych scen.
- PASS · Blender 5.3.0 wyeksportował próbkę czterech płyt. Pierwszy eksport zachował jasnoszary materiał domyślny. Po poprawce Base Color w Principled BSDF Godot pokazał łupek. GLB ma 31 728 B, 432 trójkąty i materiał Slate. Import + smoke (120 iteracji) po poprawce trwały 3,96 s. W raporcie są natywne ujęcia przed i po oraz siatka startowa. Próba w sandboxie zgłosiła ograniczenia katalogu danych Godota i magazynu certyfikatów; końcowe testy przeszły ze standardowym dostępem procesu.
- PASS · Ścieżki Godot/Blender, porty 6520/9876/8188, doctor dla FLUX i Pixal3D. Jedna dodatkowa próba zebrania doctor zwróciła WinError 10054; kolejne wywołania przeszły. RTX 5080, 15,89 GiB VRAM widoczne w API, 31,14 GiB RAM. ComfyUI 0.47.0. Blokada sesji uzyskana standardowym poleceniem; Claude Code nieuruchamiany.
- PASS · 3/3 generacje FLUX.1 Schnell FP8. Jeden seed 42851, cztery kroki, trzy opisy stylu. Czas serwera A/B/C odpowiednio 23,424 / 11,116 / 5,600 s. Płatne API 0 zł. Oddzielne wcześniejsze pomiary właściciela: FLUX 1024 × 768 w 22,58 s oraz skrzynia Pixal3D 5 028 972 B w Blenderze; brak oceny tej skrzyni w grze.
- PASS · Formularz karty w Chrome w lokalnej ramce z sandbox i CSP: wybór jednej grupy przy otwartej drugiej, uwagi, cofnięcie, ręczne kopiowanie zaznaczonego JSON i pobranie identycznego pliku. 23 odnośniki, sześć obrazów w szerokim i wąskim układzie. Kopiowanie ręczne sprawdzono do etapu pełnego zaznaczenia tekstu.
- NOT RUN · Kliknięcie i pobranie w natywnym oknie Mr. Mak: automatyzacja okna nie dostała uprawnienia. Test właściciela: wybrać wariant, dopisać uwagę, kliknąć „Kopiuj do rozmowy” i sprawdzić treść po wklejeniu. Alternatywy: Ctrl+C z widocznego pola, pobranie JSON w przeglądarce lub identyfikator z uwagą w rozmowie. NOT RUN także klient Claude, odrębny test TRELLIS.2, gameplay, FPS, szczyty zużycia pamięci i niezależny review.

## Zmienione pliki

- `tools/report.py`, `tools/report-template.html`, `tools/test-godot.ps1`, `tools/blender/generate_tile.py`, `tools/godot/s00_capture.gd` z UID.
- `art/manifest.json`, `art/source/test_tile.blend`, `art/source/ART-001/`, `assets/generated/test_tile.glb` z ustawieniami importu. Pliki .gdignore w art/source, reports i workspace.
- Raport, źródłowy JSON i dowody w `reports/SPRINT-00/`, lokalna publikacja w `workspace/`. Surowe joby Asset Factory w `reports/generated/asset_reviews/ART-001-*/`. Do checkpointu przewidziano kanoniczne PNG, metadane i raport. Surowe duplikaty, kopie ustawień i stan Mr. Mak objęto .gitignore.
- `docs/ART.md`, `docs/TDD.md`, `docs/INTEGRATIONS.md`, `docs/ASSET_FACTORY_QUICKSTART.md`, `docs/PRODUCTION.md`, `docs/BACKLOG.md`, `docs/DECISIONS.md`, `HANDOFF.md`.

## Następne kroki

1. Właściciel z Game Directorem wybierają A/B/C/REJECT lub modyfikację. Rekomendacja wykonawcy: C za regularną, jasną posadzkę. Pięć czytelnych ról i oznaczenie pułapki pozostają do oceny. D-010 HYBRID jest osobną propozycją.
2. Po otrzymaniu faktycznej decyzji zapisać jej treść, datę, zakres i wpływ. Proponowany pierwszy checkpoint po uzgodnieniu: `S00: integracje, dowody natywne i trzy koncepcje ART-001`. Bez dodawania całego wcześniejszego, nieśledzonego drzewa w ciemno.
3. Dopiero po zgodzie wejść w mały S01: jedna komnata, jedna ściana, cofnięcie i kontrola przejścia przy dwóch ustawieniach zoomu.

## Przejęcie S01 · 05.12.2026
Codex uzyskał blokadę i potwierdził zgodę właściciela na C + A, HYBRID i checkpoint S00. Aktualne decyzje zastępują zapis oczekiwania powyżej. GitHub CLI uwierzytelniony; historia lokalna przed checkpointem była pusta.

# Koordynacja agentów · od 14.12.2026

Dyrektywa GD-2026-12-15-002 REV.2 (15.12.2026) doprecyzowuje role i nie kasuje wcześniejszych decyzji właściciela. Szczegóły i granice: `docs/ops/OPS-CLEANUP-001/HANDOFF_FOR_CLAUDE.md`. Kanoniczne ścieżki dokumentów: `docs/SOURCES_OF_TRUTH.md`.

| Pion | Kto | Zakres |
|---|---|---|
| Core Engineering, Gameplay & World, integracja na `main` | Claude | symulacja, świat, UI gry, integracja, ustawienia globalne Unity |
| Character & Graphics Factory | Codex w `DS_CF_U09` | postacie, rig, animacja, modele |
| Support & Audio Factory | Grok / Cursor na osobnej gałęzi | porządek repo, dokumentacja, skille, przygotowanie Mirli |
| Niezależna kontrola jakości | SAVITAR | odczyt i dowody, bez ACCEPT_ART |

Cursor nie dostaje osobnego klonu w tym checkpointcie (`DS_CURSOR_U09` nadal nie istnieje). Nie pisze w otwartym drzewie `main`, gdy edytor Unity Claude’a jest uruchomiony, i nie pisze w klonie Codexa. Integrację z `main` robi Claude.

Saldo Meshy **362** z 14.12.2026 jest historyczne. Rejestry z audytu 15.12.2026 (`op: balance`) podają **270**. Przed kolejną generacją i tak trzeba wykonać `get_balance`. Ten checkpoint nie wydaje kredytów.

Blokada GPU w kodzie (`tools/local_ai/gpu_guard.py`) bierze jednocześnie `PROJEKTY_AI/.ds_shared/gpu_heavy.lock` i `.local/gpu_heavy.lock` rodzeństwa. Zdanie niżej o samej kopii lokalnej jest starszym skrótem.

Decyzja właściciela z 14.12.2026 zostaje: produkcja równoległa, **BUILD THE GAME FIRST**. Cinematici, trailery i filmowe intro są wstrzymane.

## Podział z 14.12.2026 (historia; role z 15.12 są w tabeli na górze)
| | Claude Code — GAMEPLAY & WORLD FACTORY | Codex Astra — CHARACTER & GRAPHICS FACTORY |
|---|---|---|
| Repozytorium | `DUNGEON_SOVEREIGN`, gałąź `main` | klon `DS_CF_U09`, gałąź `codex/u09-character-factory` (origin = lokalne repo główne) |
| Checkpointy | `U09-CPnnn` (Mr. Mak U09) | `U09-CF CPnnn` |
| Zakres | spatial AI, walka, Dungeon Architect, Władca Lochu, klasy/spec, loot, progresja, ekonomia, frakcje i gildie, świat i architektura, integracja modeli Codexa w grze, globalne ustawienia grafiki Unity, wydajność, buildy Windows | Meshy (postacie), bazy ras, modularne wyposażenie, tekstury 2K–4K, PBR, Blender/UV/rig/skin, jakość i optymalizacja modeli (w tym krasnolud C, głowy, przywódcy) |

## Zasady
- Nie nadpisujemy plików, gałęzi ani blokad drugiego agenta. Claude nie uruchamia Codexa (uruchamia go właściciel).
- Integracja modeli Codexa do `main`: dopiero po jego checkpoincie, przez merge/cherry-pick z możliwością powrotu; integracja = działanie w grze (skala, rig, animacje, chwyt, NavMesh, walka, LOD, materiały w scenie), nie sam import.
- Globalne ustawienia (`ProjectSettings/*`, URP asset, `QualitySettings`) zmienia Claude na `main`; Codex zgłasza potrzebne zmiany. Konflikt przy merge rozstrzygamy na korzyść `main` i ponownie weryfikujemy wygląd.
- **Meshy — wspólny budżet** (zapis historyczny: 362 kr. na 14.12.2026; aktualny odczyt rejestru 15.12.2026: 270, patrz akapit na górze). Przed każdą generacją: `get_balance`, odczyt obu rejestrów (`reports/U09/data/meshy/meshy_ledger.jsonl` na `main` i `reports/U09-CF/data/meshy/meshy_ledger.jsonl` w klonie Codexa), wpis rezerwacji z uzasadnieniem i Task ID. Zero zakupów kredytów i abonamentów.
- Raporty oznaczają wyraźnie prace Claude i Codexa.
- GPU: ciężkie zadania tylko przez `gpu_guard.heavy_job`; blokada `.local/gpu_heavy.lock` obowiązuje w obu kopiach na tej samej maszynie (sprawdzać także w klonie).

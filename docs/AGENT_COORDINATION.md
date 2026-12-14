# Koordynacja agentów · od 14.12.2026

Decyzja właściciela: produkcja równoległa dwóch agentów. **BUILD THE GAME FIRST**. Cinematici, trailery i filmowe intro są wstrzymane.

## Podział
| | Claude Code — GAMEPLAY & WORLD FACTORY | Codex Astra — CHARACTER & GRAPHICS FACTORY |
|---|---|---|
| Repozytorium | `DUNGEON_SOVEREIGN`, gałąź `main` | klon `DS_CF_U09`, gałąź `codex/u09-character-factory` (origin = lokalne repo główne) |
| Checkpointy | `U09-CPnnn` (Mr. Mak U09) | `U09-CF CPnnn` |
| Zakres | spatial AI, walka, Dungeon Architect, Władca Lochu, klasy/spec, loot, progresja, ekonomia, frakcje i gildie, świat i architektura, integracja modeli Codexa w grze, globalne ustawienia grafiki Unity, wydajność, buildy Windows | Meshy (postacie), bazy ras, modularne wyposażenie, tekstury 2K–4K, PBR, Blender/UV/rig/skin, jakość i optymalizacja modeli (w tym krasnolud C, głowy, przywódcy) |

## Zasady
- Nie nadpisujemy plików, gałęzi ani blokad drugiego agenta. Claude nie uruchamia Codexa (uruchamia go właściciel).
- Integracja modeli Codexa do `main`: dopiero po jego checkpoincie, przez merge/cherry-pick z możliwością powrotu; integracja = działanie w grze (skala, rig, animacje, chwyt, NavMesh, walka, LOD, materiały w scenie), nie sam import.
- Globalne ustawienia (`ProjectSettings/*`, URP asset, `QualitySettings`) zmienia Claude na `main`; Codex zgłasza potrzebne zmiany. Konflikt przy merge rozstrzygamy na korzyść `main` i ponownie weryfikujemy wygląd.
- **Meshy — wspólny budżet** (saldo 362 kr. na 14.12.2026). Przed każdą generacją: `get_balance`, odczyt obu rejestrów (`reports/U09/data/meshy/meshy_ledger.jsonl` na `main` i `reports/U09-CF/data/meshy/meshy_ledger.jsonl` w klonie Codexa), wpis rezerwacji z uzasadnieniem i Task ID. Zero zakupów kredytów i abonamentów.
- Raporty oznaczają wyraźnie prace Claude i Codexa.
- GPU: ciężkie zadania tylko przez `gpu_guard.heavy_job`; blokada `.local/gpu_heavy.lock` obowiązuje w obu kopiach na tej samej maszynie (sprawdzać także w klonie).

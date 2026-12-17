# DUNGEON SOVEREIGN STUDIO · organizacja produkcji (od U09-CP059)

Decyzja właściciela z 18.12.2026: wszystko w jednym katalogu `DUNGEON_SOVEREIGN`, a podział pracy jak w profesjonalnym studiu. `STUDIO/` to warstwa organizacyjna: kontrakty, backlogi, raporty i handoffy. Assety gry zostają w `Unity/DUNGEON SOVEREIGN/Assets` i nie są przenoszone, bo zależą od ścieżek, `.meta` i GUID. Projekt Unity nie jest powielany.

```
DUNGEON_SOVEREIGN/
  STUDIO/
    00_DIRECTION/                kierunek: dyrektywy GD, kolejka produkcji, przydziały (Technical Director)
    01_3D_ART_DEPARTMENT/        subagent studio-3d-art
    02_ANIMATION_DEPARTMENT/     subagent studio-animation
    03_GAMEPLAY_DEPARTMENT/      subagent studio-gameplay
    04_AUDIO_DEPARTMENT/         audio: Grok (zewnętrzny) + integracja zdarzeń przez Gameplay
    05_EXTERNAL_AGENTS/CODEX|GROK/  skrzynki INBOX, stan powrotu, odzyskane materiały (WORK, gitignore)
    06_INTEGRATION/              kolejka integracji do main, worktree DS_INTEGRATION
    07_QUALITY_ASSURANCE/        bramki QA, macierz testów, wyniki
    08_LEGACY_ARCHIVE/           archiwum Legacy Purge (archive/ gitignore, manifesty w docs/production/legacy_manifests)
    09_BACKUPS/                  migawki workspace_guard (snapshots/ gitignore)
    10_HANDOFFS/                 przekazania między działami
  .worktrees/                    worktree i klony agentów (gitignore): DS_AUDIO_FACTORY, DS_OPS_CLEANUP, DS_INTEGRATION, DS_CF_U09
  .claude/agents/                konfiguracje subagentów działów
  Unity/  tools/  docs/  reports/   bez zmian
```

Każdy dział ma `CONTRACT.md` z instrukcjami, zakresem, ścieżkami, kontraktem jakości, Git i definicją ukończenia (DoD). Do tego ma `backlog.json` (backlog i bieżące zadania, jedno źródło), `REPORTS/` (raporty zadań, w git), `HANDOFFS/` oraz `WORK/` i `OUTPUT/` (materiały robocze i wyniki, poza git).

## Cykl produkcyjny (każde zadanie)
1. Przydzielenie zadania przez TD: wpis w `backlog.json` ze stanem `ASSIGNED`.
2. Analiza istniejącego stanu.
3. Implementacja, z `studio_lock.py claim` i blokadami zasobów.
4. Weryfikacja rzeczywistego rezultatu: Unity, prawdziwe klipy, ta sama kamera.
5. Testy działu.
6. Kontrola jakości TD (`qa` w raporcie zadania).
7. Integracja, którą wykonuje TD.
8. Checkpoint: commit, raport, Mr. Mak, publikacja.
9. Następne zadanie.

Zadanie zablokowane decyzją GD lub właściciela dostaje stan `BLOCKED` z powodem. Dział przechodzi wtedy do następnego zadania.

Stany: `QUEUED · ASSIGNED · IN PROGRESS · QA · DONE · BLOCKED · DROPPED`. Statusy artystyczne zgodne z AGENTS.md. ACCEPT_ART nadaje wyłącznie właściciel.

## Raport zadania · `ds-dept-task/1` (`STUDIO/<dział>/REPORTS/<ID>.json`)
```json
{"schema": "ds-dept-task/1", "task": "3D-002", "department": "01_3D_ART_DEPARTMENT", "agent": "studio-3d-art",
 "title": "…", "state": "QA|DONE|BLOCKED|PARTIAL", "started_utc": "…", "finished_utc": "…",
 "done": ["…"], "changed": ["ścieżka (rzeczywiście zmieniony plik)"], "evidence": ["reports/U09/review/cpNNN/X.jpg"],
 "tests": [{"name": "…", "result": "PASS|FAIL|NOT RUN", "detail": "…"}], "issues": ["…"], "blocked": ["…"],
 "handoffs": ["STUDIO/10_HANDOFFS/…"], "status_art": "ART REVIEW REQUIRED|NOT APPLICABLE",
 "qa": {"by": "TD", "verdict": "PASS|REWORK|REJECT", "note": "…", "utc": "…"}}
```
Pole `qa` wypełnia wyłącznie TD. Mr. Mak (zakładka CLAUDE, sekcja „Działy studia”) pokazuje raporty bez `qa` jako „czeka na kontrolę TD”.

## Zasoby i równoległość
- `python tools/ops/studio_lock.py status`: blokady, rezerwacje (claims), wolny RAM i VRAM.
- Jeden edytor Unity w danej chwili wykonuje tylko jedną operację (`run unity`) i jedno ciężkie zadanie Blendera (`run blender`). Rendery GPU idą przez `gpu_guard`.
- Przy wolnym RAM < 3 GB blokady czekają. TD ogranicza wtedy równoległość do 2 lub 1 działu, a pozostałe zadania czekają w kolejce w `backlog.json`.
- Działy nie commitują i nie zmieniają gałęzi. Pracują w drzewie `main` (projekt Unity nie jest powielany) na rozłącznych ścieżkach z `claim`. Commity robi TD po QA.

## Bezpieczeństwo danych
- `python tools/ops/workspace_guard.py check` oraz `snapshot`: na początku i końcu każdej sesji.
- Nigdy `git worktree prune`, `git gc --prune` ani usuwanie gałęzi bez kopii zdalnej.
- Raport z odzyskiwania: `docs/ops/RECOVERY_CP058.md`.

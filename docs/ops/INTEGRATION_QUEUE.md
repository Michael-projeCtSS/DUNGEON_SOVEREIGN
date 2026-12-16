# Kolejka integracji do `main` (prowadzi Claude)

Procedura: `docs/ops/AGENT_WORKSPACES.md` §6. Bramka: `tools/ops/check_branch_scope.py`, `tools/sync-skills.py --check`, `tools/production/graph.py check`, testy Unity jeśli zmiana dotyka Unity, akceptacja właściciela tam, gdzie wymaga jej dyrektywa. Wpis zamyka się hashem merge na `main`.

| # | Źródło | Agent | Gałąź integracyjna | Stan | Bramka | Co blokuje |
|---|---|---|---|---|---|---|
| 1 | `ops/cleanup-001` @ 7a3b07b (OPS-CLEANUP-001/002) | GROK | `integration/ops-cleanup-001` @ cce086d (origin), worktree `DS_INTEGRATION`, baza `main` 2d4b317 | **SCALONE** `0c40326` (15.12.2026, zgoda właściciela/GD; merge --no-ff) | prywatność 0 (squash z oczyszczonymi ścieżkami; surowa gałąź miała 47 FAIL), zakres: tylko pliki grafu Claude’a (przejęte świadomie), `sync-skills --check` OK (29), `graph.py check` 0 ERROR (116 węzłów), brak zmian Unity/.meta/ProjectSettings, `check-kit` PASS na main | — (zamknięte; synchronizacja klonów: `docs/ops/SYNC_PLAN_CP032.md`, zlecenia: `docs/ops/REQUESTS_CP033.md`) |
| 2 | `codex/u09-cf-cp004` @ d1483b9 (U09-CF CP004) | CODEX | — | OCZEKUJE | zakres 0 FAIL, prywatność 0 (stan 15.12); baza CP026 (4657bdd) → wymaga merge `main` w gałęzi Codexa | CF-01 NEEDS REPAIR (ubiór zespolony), Codex pracuje nad CP005; integracja portretu CF-02 po jego checkpoincie |

## Synchronizacja agentów po integracji #1
- Codex: w swoim klonie, w bezpiecznym momencie: `git fetch origin && git merge --no-ff origin/main`, potem `python tools/sync-skills.py --check`. Commit synchronizacyjny = hash merge #1 (wpisany po akceptacji).
- Grok: worktree `DS_OPS_CLEANUP` po merge przełącza się na nową gałąź `grok/<zadanie>` od `main` (stara `ops/cleanup-001` zostaje jako historia lokalna; nie publikować jej na origin – zawiera prywatne ścieżki).

# Bezpieczna synchronizacja workspace'ów z main · U09-CP032

Stan sprawdzony 15.12.2026 przez Claude'a (tylko odczyt: `git fetch` i `git merge-tree`). Żadne drzewo robocze Codexa ani Groka nie zostało zmienione.
Baseline `main`: `0c40326` i nowsze commity CP032.

## Zasady (obie gałęzie)
1. Najpierw zapisz własną pracę: `git status`. Jeśli są niezacommitowane zmiany, zrób commit na swojej gałęzi albo `git stash push -u -m "przed sync CP032"`. Nie używaj `git reset --hard`, `git checkout -- .` ani force-push.
2. Synchronizuje właściciel workspace'u, czyli Codex w `DS_CF_U09` i Grok w `DS_AUDIO_FACTORY`. Claude nie pisze w cudzych drzewach.
3. Po synchronizacji uruchom `python tools/sync-skills.py --check` i `python tools/ops/check_branch_scope.py <AGENT> <gałąź>`.

## Codex · `DS_CF_U09` · `codex/u09-character-factory`
- Stan: 29 niezacommitowanych plików, 19 commitów za `main`.
- Zwykłe `git merge origin/main` daje 18 konfliktów: `CombatSim.cs`, `LordPlan.cs`, `Loot.cs`, `PartyRunner.cs`, `PartyExpedition.cs`, `NecropolisDirector.cs`, `OcclusionFader.cs`, `U09_Necropolis_World.unity`, `U09SpatialCombatTests.cs`, HANDOFF, BACKLOG, DECISIONS, AGENT_COORDINATION, `.gitignore`, `ds-visual-review`, `gpu_guard.py`.
- Przyczyna: commit `e7d2b25` „Sync Unity runtime, tests and coordination from CP027 (4657bdd) in isolated lab” skopiował pliki Claude'a z CP027 jako nowe pliki. `main` od tamtej pory je zmienił (CP028–CP031).
- **Nie scalaj `main` do tej gałęzi.** Bezpieczna ścieżka:
  ```
  git stash push -u -m "przed sync CP032"          # lub commit własnej pracy
  git switch -c codex/u09-cf-cp005 origin/main      # nowa gałąź od aktualnego main
  git checkout codex/u09-character-factory -- <tylko ścieżki CF z docs/ops/path_ownership.json>
  python tools/ops/check_branch_scope.py CODEX codex/u09-cf-cp005
  git stash pop                                     # jeśli stash dotyczył ścieżek CF
  ```
- Kod rozgrywki (Combat/, Architect/View/, Cameras/, scena świata) zawsze bierz z `main`. To pliki Claude'a, a kopie z CP027 są nieaktualne.
- Integracja paczek Codexa do `main` przechodzi przez `docs/ops/INTEGRATION_QUEUE.md`: tylko ścieżki CF, z możliwością cofnięcia.

## Grok · `DS_AUDIO_FACTORY` · `audio/factory-001`
- Stan: 0 niezacommitowanych plików, 7 commitów za `main`.
- Konflikty dotyczą tylko plików, które przeszły przegląd na gałęzi integracyjnej i są już w `main`: `.cursor/rules/00,10`, `.cursor/commands/ds-start-audit`, `ds-start-premium`, `.cursor/skills/ds-project-skills`, `ds-session-handoff`, `ds-zero-budget-audio` (mirrory) i `.gitignore`.
- Bezpieczna ścieżka:
  ```
  git merge origin/main
  # przy konfliktach weź wersje z main dla plików z przeglądu:
  git checkout --theirs .cursor/ .agents/skills/ .claude/skills/
  # .gitignore: zachowaj oba zestawy reguł (ręcznie, bez usuwania wpisów main)
  python tools/sync-skills.py && python tools/sync-skills.py --check
  git add -A && git commit
  ```
- Własne pliki fabryki (`audio/factory/**`, `reports/agents/GROK/**`) nie mają konfliktów.

## Mr. Mak
Zakładka GROK czyta raporty z `.worktrees/DS_AUDIO_FACTORY/reports/agents/GROK` (oraz starsze OPS z `.worktrees/DS_OPS_CLEANUP`), konfiguracja w `tools/mrmak_sources.json`. Raportów nie kopiuje się między workspace'ami.

Raport AUDIO-CP018 nie ma pola `commits` (kontrakt ds-agent-report/1). Poprawka należy do Groka.

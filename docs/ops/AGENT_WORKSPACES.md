# Trzech agentów na jednej maszynie · workspace, własność, zasoby, integracja (od U09 CP031)

Dyrektywa GD-2026-12-15-003-A. Role: **Claude** = Core Engineering, Gameplay & World, integracja `main` i infrastruktura produkcyjna · **Codex** = Character & Graphics Factory · **Grok (Cursor)** = Audio & Support Factory. Nikt nie wykonuje zadań innego pionu. Szczegóły ról: `docs/AGENT_COORDINATION.md`.

## 1. Workspace i gałęzie (osobne drzewa, nigdy wspólne)
| Agent | Katalog (od CP059 wewnątrz `DUNGEON_SOVEREIGN`, `.worktrees/`) | Gałęzie | Unity |
|---|---|---|---|
| Claude | `DUNGEON_SOVEREIGN` | `main`, `integration/*` (worktree `DS_INTEGRATION`), `claude/*` | edytor projektu `DUNGEON_SOVEREIGN\Unity\DUNGEON SOVEREIGN` |
| Codex | `.worktrees/DS_CF_U09` (klon, origin = repo główne; odtwarza Codex) | `codex/*` | własny edytor w klonie |
| Grok | `.worktrees/DS_OPS_CLEANUP` + `.worktrees/DS_AUDIO_FACTORY` (worktree repo głównego) | `ops/*`, `grok/*` | brak pracy w Unity |

Zasady: nie piszemy w drzewie innego agenta (także „naprawczo”), nie przełączamy jego gałęzi, nie zwalniamy jego blokad. Dane dla innego agenta przekazujemy commitem na własnej gałęzi + wpisem w kolejce integracji (pkt 6).

## 2. Własność plików
Jedno źródło: `docs/ops/path_ownership.json` (pierwsza pasująca reguła). Bramka: `python tools/ops/check_branch_scope.py <AGENT> <gałąź>` — zakres ścieżek, zmiany `.meta`/GUID, dane prywatne w dodanych liniach, pliki > 20 MB. FAIL zakresu na pliku Claude’a (np. `docs/production/roadmap.json`) oznacza: Claude przejmuje zmianę świadomie przy integracji albo ją odrzuca. Globalne ustawienia Unity (`ProjectSettings/`, URP) zmienia tylko Claude; inni zgłaszają potrzebę.

## 3. Izolacja MCP
Kontrola (tylko odczyt, bez wypisywania sekretów): `python tools/ops/check_mcp_isolation.py`.
- **Unity MCP / Unity CLI:** każdy agent steruje wyłącznie edytorem projektu we własnym drzewie (`--project-path`). Jeden folder projektu = jeden edytor. Grok nie ma Unity MCP.
- **Blender MCP:** jedna sesja Blendera z dodatkiem MCP; właściciel Codex. Claude i Grok używają `blender -b` (tło, własny proces) przez `gpu_guard`, nie interaktywnej sesji Codexa.
- **Meshy MCP:** tylko Claude i Codex, po `get_balance` i odczycie obu rejestrów (`reports/U09/data/meshy/meshy_ledger.jsonl`, `reports/U09-CF/data/meshy/meshy_ledger.jsonl` w klonie). Klucz API nie może leżeć jawnym tekstem w konfiguracji klienta.
- **Mirli (soundbox MCP, `127.0.0.1:17494`):** produkcja audio = Grok. Claude i Codex nie generują dźwięku produkcyjnego.

Stan 15.12.2026 (audyt CP031): Codex ma Unity MCP wskazujący `…\DUNGEON_SOVEREIGN\Unity` (projekt Claude’a, katalog nadrzędny); Cursor ma Unity MCP na projekcie Claude’a, Meshy MCP i klucz Meshy jawnym tekstem w globalnej konfiguracji. Zmiana globalnych konfiguracji klientów = decyzja właściciela (agent ich nie edytuje).

## 4. GPU
Jedna blokada maszynowa `DUNGEON_SOVEREIGN/.local/shared/gpu_heavy.lock` + kopie lokalne wszystkich worktree (`tools/local_ai/gpu_guard.py`).
- Skrypt Python: `with gpu_guard.heavy_job(kind, tag): …`
- Narzędzie zewnętrzne (Mirli, interaktywny Blender, ComfyUI UI): w osobnym terminalu `python tools/local_ai/gpu_guard.py hold mirli <tag> 30`, render, potem Ctrl+C.
- Kto trzyma: `python tools/local_ai/gpu_guard.py status`. Zajęte = czekaj albo rób pracę CPU; nigdy nie usuwaj cudzej blokady (wygasa sama po śmierci procesu).

## 5. Raportowanie
Każdy agent ma zakładkę w Mr. Mak (CLAUDE / CODEX / GROK) i publikuje według `docs/ops/AGENT_REPORT_CONTRACT.md` (skill `ds-agent-reporting`). Dane raportu tylko we własnym drzewie; publikacja `tools/mrmak_agents.py publish --agent <A>` pod wspólną blokadą.

## 6. Kolejka integracji do `main`
`docs/ops/INTEGRATION_QUEUE.md`. Integruje wyłącznie Claude, w osobnej gałęzi `integration/<źródło>` (worktree `DS_INTEGRATION`), po bramce z pkt 2, `sync-skills.py --check`, `graph.py check`, testach Unity jeśli dotyczy, i za zgodą właściciela tam, gdzie dyrektywa jej wymaga. Gałęzie innych agentów z prywatnymi ścieżkami wchodzą jako squash z oczyszczonymi liniami (historia publicznego `origin` zostaje czysta). Bez force-push, bez resetów cudzych gałęzi.

## 7. Aktualizacja Codexa i Groka po zmianach na `main`
Nie piszemy w ich drzewach. Procedura dla agenta (wykonuje ją on sam w bezpiecznym momencie, bez otwartego procesu zapisującego):
```
git fetch origin                       # Codex: origin = repo główne; Grok: worktree widzi gałęzie repo bezpośrednio
git merge --no-ff origin/main          # Codex: w swojej gałęzi codex/*; konflikt -> zachowaj obie wersje i zgłoś
python tools/sync-skills.py --check    # biblioteka skilli po aktualizacji
```
Commit synchronizacyjny dla agenta: ostatni zweryfikowany `main` (hash w HANDOFF i w kolejce integracji).

## 8. Pozostałości Godota (stan CP031)
Prototyp Godota (`project.godot`, `scenes/`, `scripts/`, `assets/`, `addons/`) zostaje na miejscu. Zależności sprawdzone:
- `tools/check-kit.py` – walidator pakietu S00; wymaga plików startowych Godota. Od CP031 akceptuje je w korzeniu albo w `archive/godot/` (bezpieczne przeniesienie później).
- `tools/local_ai/asset_factory.py doctor` – sprawdzał tylko obecność `project.godot` jako znacznika projektu; od CP031 akceptuje projekt Unity. Moduł jest importowany przez fabryki ART-002…U03 (stała `ROOT`), bez innych zależności od Godota.
Przeniesienie do `archive/godot/` = osobny krok przy zamkniętym edytorze, po decyzji właściciela; nic nie zostało usunięte.

## 8. Ochrona przed utratą workspace (od U09-CP058)
Po utracie katalogów obok repo 17.12.2026 (raport `docs/ops/RECOVERY_CP058.md`):
- rejestr workspace i archiwów: `tools/ops/workspaces.json`;
- na początku i końcu sesji: `python tools/ops/workspace_guard.py check` oraz `python tools/ops/workspace_guard.py snapshot` (bundle commitów spoza remote + zip plików niezacommitowanych i cennych ignorowanych; `.local/backups`, druga kopia `--dest`);
- nigdy `git worktree prune`, `git gc --prune` ani usuwanie gałęzi bez kopii zdalnej, dopóki `check` zgłasza `prunable`/brak katalogu;
- archiwum Legacy w `.local/legacy_archive` (poza Assets), manifesty w git `docs/production/legacy_manifests/`.

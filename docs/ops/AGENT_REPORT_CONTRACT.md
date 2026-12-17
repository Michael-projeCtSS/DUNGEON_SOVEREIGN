# Kontrakt raportu agenta · `ds-agent-report/1` (od U09 CP031)

Dyrektywa GD „MR MAK WORKSPACE UPDATE” (15.12.2026). Obowiązuje Claude Code, Codex i Grok/Cursor. Nie jest to drugi system raportowania: zakładki agentów w Mr. Mak buduje `tools/mrmak_agents.py`, wywoływany przez `tools/publish-workspace.py` i przez `report_intel.py --all`.

## Główny pasek Mr. Mak (stały)
Przegląd projektu · CLAUDE · CODEX · GROK · PRODUCTION · GDD · DECISIONS · BACKLOG · ARCHIWUM.
Publikacja raportu **nie dodaje zakładki**. Zakładka agenta pokazuje najnowszy raport i całą historię jego raportów. Raporty sprintów (ART-004 … U09) są dostępne w ARCHIWUM; żaden plik nie jest usuwany.

## Kiedy agent publikuje
Po każdym znaczącym checkpoincie oraz obowiązkowo na koniec każdej sesji pracy.

## Gdzie agent zapisuje dane (tylko we własnym drzewie)
| Agent | Drzewo | Raport |
|---|---|---|
| CLAUDE | `DUNGEON_SOVEREIGN` (`main`) | strony checkpointów `reports/U09/mrmak/CPnnn/` z `report_intel.py` (pola kontraktu w `intel/latest.json`) albo `reports/agents/CLAUDE/<ID>/report.json` |
| CODEX | `DS_CF_U09` | `reports/U09-CF/mrmak/CPnnn/` z `report_intel.py` albo `reports/agents/CODEX/<ID>/report.json` |
| GROK | `DS_OPS_CLEANUP` (gałęzie `ops/*`, `grok/*`) | `reports/agents/GROK/<ID>/report.json` + media w tym samym folderze |

Źródła czyta konfiguracja `tools/mrmak_sources.json` (tylko odczyt). Nikt nie pisze do drzewa innego agenta.

## Publikacja
```
python <ścieżka do main>/tools/mrmak_agents.py publish --agent GROK --who grok
python <ścieżka do main>/tools/mrmak_agents.py check
```
Narzędzie pisze wyłącznie w `workspace/<karta>/{AGENTS,PRODUCTION,ARCHIWUM}/`, w pasku agentów panelu projektu i w liście zakładek karty. Zapis jest chroniony blokadą `DUNGEON_SOVEREIGN/.local/shared/mrmak_publish.lock` (jeden publikujący naraz, blokada martwego procesu wygasa) i zasadą compare-and-swap na `workspace/workspace.json` (tak jak w samym Mr. Mak): jeśli ktoś zmienił rejestr w trakcie, zapis jest powtarzany na świeżych danych, a nie nadpisywany.

## `report.json` (wymagane pola oznaczone *)
```json
{
 "schema": "ds-agent-report/1",            *
 "agent": "GROK",                            *  CLAUDE | CODEX | GROK
 "id": "OPS-CLEANUP-002",                    *  unikalny, [A-Za-z0-9._-]
 "sprint": "U09", "checkpoint": "OPS-002",   *
 "date": "2026-12-15", "updated_utc": "2026-12-15T18:00:00+00:00",
 "title": "…",                               *
 "goal": "…",
 "branch": "ops/cleanup-001",                *
 "commits": ["7a3b07b"],                     *  lub [] z wyjaśnieniem w coordination
 "current_task": {"title": "…", "state": "IN PROGRESS", "nodes": ["AUD-04"]},   *
 "done": ["…"],                              *  wykonane zadania
 "changed": ["…"],                              zmodyfikowane elementy gry / repo
 "media": [{"file": "media/x.jpg", "title": "…", "kind": "image|video|audio"}],
 "tests": [{"name": "sync-skills --check", "result": "OK"}],   *  rzeczywiste wyniki; brak = "NOT RUN"
 "issues": ["…"],                               wykryte problemy
 "meshy": {"credits_used": 0, "balance": 270, "note": "get_balance 15.12"} | null,
 "next": ["…"],                              *
 "status": {"technical": "TECH_PASS|PARTIAL|IN PROGRESS|BLOCKED|FAILED", "art": "NOT APPLICABLE|ART_REVIEW|ACCEPT_ART"},  *
 "owner_decision": "…",                         wymagane, gdy status.art = ACCEPT_ART (nadaje tylko właściciel)
 "coordination": "…",                           stan współpracy z pozostałymi agentami
 "cost": "…"                                    koszt w PLN wg AGENTS.md
}
```
Media: pliki leżą w folderze raportu (ścieżka względna). Obrazy PNG/JPEG/WebP, filmy MP4 (normalna prędkość, z dźwiękiem jeśli dotyczy), audio MP3/WAV/OGG z odtwarzaczem w zakładce. Bez surowych modeli Meshy/Mixamo i bez danych prywatnych (nazwy użytkownika Windows, pełne ścieżki, klucze).

## Raport checkpointu z `report_intel.py`
Claude i Codex mogą zamiast `report.json` używać stron checkpointów. Pola kontraktu dopisują w `intel/latest.json`: `branch`, `commits`, `current_task`, `status_tech`, `status_art`, `changed`, `coordination`. Brakujące pola są wyliczane z istniejących (`highlights`, `new_problems`, `next`, `tests_note`, `meshy`) i oznaczane NOT AVAILABLE, nie zgadywane.

## Zasady
- TECH_PASS ≠ ACCEPT_ART. ACCEPT_ART tylko z `owner_decision`; `check` odrzuca raport bez niej.
- Wyniki testów tylko z bieżącej wersji (nie z historycznych checkpointów).
- Statusy węzłów zapisuje się dodatkowo w grafie (`tools/production/graph.py`).

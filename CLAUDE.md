@AGENTS.md

Claude: przed każdą pracą zapoznaj się z HANDOFF.md. Role po GD-2026-12-15-002 REV.2 i granice integracji: `docs/AGENT_COORDINATION.md` oraz `docs/ops/OPS-CLEANUP-001/HANDOFF_FOR_CLAUDE.md`. Główny silnik to Unity 6 URP (`Unity/DUNGEON SOVEREIGN`); Godot jest archiwum. Do sterowania edytorem używaj Unity CLI (skill unity-pipeline, `tools/test-unity.ps1`), MCP tylko pomocniczo. Jeśli import AGENTS.md nie został wczytany, odczytaj plik ręcznie. Nie uruchamiaj Codexa.

Workflow Git oraz audyt publikacji wynikają z AGENTS.md i decyzji D-011. Przed przejęciem pracy sprawdź HANDOFF.md i blokadę.

Przy zamknięciu każdego sprintu lub korekty stosuj procedurę paczki Game Directora z AGENTS.md i docs/PRODUCTION.md.

## Bramka artystyczna
Stosuj dziesięć kroków ART-004 z AGENTS.md. Zapisuj decyzje dla poszczególnych plansz i elementów. Właściciel zatwierdza koncepcję przed referencją produkcyjną oraz gotowy model przed włączeniem do sceny.

## COST_TRACKING · GPU_RESOURCE_MANAGER
Przy zamknięciu każdej sesji i sprintu uruchom `python tools/cost_tracking/cost_report.py --current <Uxx>`. W raporcie i handoffie podaj w PLN: hipotetyczną wartość tokenów według cennika API, faktyczny dodatkowy koszt API i wartość kumulatywną (zasady w AGENTS.md). Ciężkie zadania GPU uruchamiaj tylko przez `gpu_guard.heavy_job`.

## Production Intelligence (od U09)
Raport sprintu buduj wyłącznie według `docs/REPORTING_STANDARD.md`, wspólnym generatorem `python tools/report_intel.py <Uxx> --all` (Mr. Mak + REPORT.html + MD/JSON/CSV + REVIEW.zip + statystyki kumulatywne z tych samych danych). Każdy sprint i istotny checkpoint musi dać się wyeksportować; formalne zamknięcie wymaga aktualnego raportu w Mr. Mak, samodzielnego HTML, kompletnego REVIEW.zip, rozliczenia wymagań, tokenów w PLN, wyników testów i handoffu. Dane, których nie da się zmierzyć, uzupełniaj w `reports/<Uxx>/intel/*.json`. Braki oznaczaj NOT AVAILABLE / NOT RUN / ESTIMATE. Nie przerywaj produkcji z powodu raportu.

## GitHub Reports (od U09 CP019, obowiązkowe)
Po każdym checkpoincie wykonaj: commit produkcyjny → `python tools/report_intel.py <Uxx> --all` (0 ERROR w `PACKAGE CONSISTENCY`) → commit danych raportu → `python tools/publish_review.py <Uxx> CPnnn`.

- Teksty (MD/JSON/CSV), galerie JPEG, koszty i manifesty trafiają do repo `Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS` (widoczność według decyzji właściciela w `tools/reports_repo.json`; agent jej nie zmienia).
- Archiwa ZIP, filmy, raport nocny HTML, podglądy 480p i `SHA256SUMS.txt` trafiają do GitHub Release `<Uxx>-CPnnn`.
- Skrypt weryfikuje publikację na GitHubie i podaje linki do LATEST.md, galerii i Release.
- Nie publikuj surowych modeli Meshy/Mixamo ani danych prywatnych. Nie zmieniaj widoczności repo gry.

## Mr. Mak: jeden checkpoint = jedna zakładka (od U09 CP025, decyzja właściciela 11.12.2026)
Każdy checkpoint dostaje własną stronę `<Uxx>-CPnnn` (od CP031 w zakładce CLAUDE, nie w głównym pasku; kontrakt `docs/ops/AGENT_REPORT_CONTRACT.md`) z najwyżej sześcioma sekcjami (Overview, New Content, Improvements, Gameplay, Review & Next Steps, Technical Details – zwinięte); puste sekcje pomijamy. Karta sprintu: 3 najnowsze checkpointy, archiwum sprintu, raport techniczny. Pierwsza zakładka projektu to panel projektu (roadmapa, stan produkcji, problemy, wizualna biblioteka modeli z renderami Unity przód/bok/tył/3/4, koszty, saldo Meshy). Ten sam generator `report_intel.py` (moduł `tools/report_mrmak.py`). VISUAL FIRST, bez surowych tabel na pierwszym planie. Szczegóły: `docs/REPORTING_STANDARD.md`.

## LATEST ONLY (od U09 CP023, obowiązkowe dla Claude Code i Codexa; od CP025 dotyczy panelu projektu, biblioteki i statusów)
Mr. Mak, REPORT.html, LATEST.md/LATEST.json i galeria pokazują tylko stan bieżący: jeden raport sprintu, zastępowany w całości przy każdej publikacji. Na górze „Co nowego” z `reports/<Uxx>/intel/latest.json` (checkpoint, data, wykonane prace, nowe materiały, naprawy, nowe problemy, decyzje właściciela, koszt checkpointu, następne zadania), potem „Aktualny stan projektu”. Każdy asset raz, w najnowszej wersji; nowe media mają pole `cp`; zastąpione wersje wpisuj do `intel/media_policy.json` albo `status` w `media.json`. BEFORE/AFTER tylko dla zmian bieżącego checkpointu. Historia wyłącznie na GitHubie (checkpoints/, Releases). Szczegóły: `docs/REPORTING_STANDARD.md`.

## Technical Director studia (od CP059)
Claude prowadzi trzy działy-subagenty (`.claude/agents/studio-*.md`), przydziela zadania w `STUDIO/<dział>/backlog.json`, wykonuje QA (pole `qa` w raportach `ds-dept-task/1`), integruje, commituje i publikuje. Kolejka i równoległość: `STUDIO/00_DIRECTION/PRODUCTION_PLAN.md`; zasoby: `tools/ops/studio_lock.py status`. Mr. Mak: sekcja „Działy studia” w zakładce CLAUDE (`tools/mrmak_agents.py`).

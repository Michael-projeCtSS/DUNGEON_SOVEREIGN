# Ustalenia audytu wobec tego checkpointu

| ID | Co zrobiono |
|---|---|
| AUD-0001 | Nie ruszono żywego `main`. Praca jest na `ops/cleanup-001`. Klonu `DS_CURSOR_U09` nie zakładano, bo Unity Claude’a jest otwarte i drugi klon Unity to zadanie z oknem bez edytora. |
| AUD-0002 | MCP i Blender nietknięte. Reguła Cursora każe sprawdzić ścieżkę projektu przed zapisem. |
| AUD-0003 | Gałęzie Claude/Codex nie były łączone. |
| AUD-0004 | ProjectSettings i URP nietknięte. |
| AUD-0005 | Snapshot Atlasu v2 w `docs/atlas/v2-snapshot`. Żywy graf zostaje `docs/production`. |
| AUD-0006 | ISS-001 zostaje OPEN. Brak nowego dowodu z gry. |
| AUD-0007 | ISS-004 zostaje. Tekstu issue nie zmieniano, bo to stan grafu. |
| AUD-0008 | 15 skilli warsztatowych weszło do `skills/`. Sześć skilli CP030 już jest na tej gałęzi (pochodzi z `main`) i nadal ich nie ma w klonie Codexa, dopóki Claude nie zintegruje. |
| AUD-0009 | Locków nie zmieniano. |
| AUD-0010 | Gitignore audytu dopisany na gałęzi. Modeli Meshy nie ruszano. |
| AUD-0011–0013 | Bez zmian w HUD, scenach i CombatSim. |
| AUD-0014 | Liczba 270 zapisana jako odczyt rejestru, 362 oznaczone jako historia. |
| AUD-0015 | Port 8082 nietknięty. |
| AUD-0016 | Testów Unity nie uruchamiano. |
| AUD-0017 | Etykieta ready/partial opisana jako zalecenie, bez zmian w `graph.py`. |
| AUD-0018 | `CURSOR_LATEST` nie dodany. To zmiana Mr. Mak dla Claude’a. |
| AUD-0019 | Niezacommitowany krasnolud i QG zostały w `main` i w kopii zapasowej. |
| AUD-0020 | `mcp.json` nietknięty. |

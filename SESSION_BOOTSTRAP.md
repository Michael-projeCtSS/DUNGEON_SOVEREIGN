# SESSION_BOOTSTRAP · DUNGEON SOVEREIGN

Minimalny start sesji dla Claude Code lub Codexa, bez transkrypcji poprzednich rozmów. Szczegóły: AGENTS.md, HANDOFF.md, docs/PRODUCTION.md, docs/REPORTING_STANDARD.md.

## 1. Zanim cokolwiek zmienisz
1. Przeczytaj `HANDOFF.md`: bieżący sprint, ostatni checkpoint, blockery i następne kroki.
2. `python tools/session.py start claude` (albo `codex`). Jeśli istnieje `.local/session.lock` innego agenta, zatrzymaj się. Lock po awarii usuwa właściciel.
3. Wykonaj `git status`, `git log -5 --oneline`, `git fetch origin` i porównaj `main` z `origin/main`. Cudzych niezapisanych zmian nie commituj ani nie nadpisuj. Dotyczy to obecnie WIP Dwarf/Troll i materiałów `M_U07_ARM_*`.
4. `unity command --project-path "Unity/DUNGEON SOVEREIGN" editor status` powinno zwrócić `ready`. Przy stanie `starting` sprawdź ukryte okno licencji Unity Hub.

## 2. Silnik i narzędzia
- Unity 6 (6000.6.12f1) URP: projekt `Unity/DUNGEON SOVEREIGN`. Kod w `Assets/DungeonSovereign/` (asmdef Runtime/Editor/Tests). Godot to archiwum.
- Skrypty budujące uruchamia `unity command ... script run --file AgentScripts/X.cs --entry X.M`. `AgentScripts/` jest ignorowany, więc wersjonowane kopie trzymaj w `tools/unity/<sprint>/`.
- Testy: `tools/test-unity.ps1` (kompilacja, EditMode, PlayMode, konsola). Przed uruchomieniem otwórz czystą scenę.
- Blender 5.3 CLI, ComfyUI lokalnie. Ciężkie zadania GPU uruchamiaj tylko przez `gpu_guard.heavy_job(kind, tag)`, jedno naraz.

## 3. Raport i paczka: w każdej chwili sprintu
```
python tools/report_intel.py <Uxx> --all
```
Jeden generator, jedne dane: `reports/<Uxx>/intel/*.json` oraz dane automatyczne (manifest, git, koszty, GPU, testy). Polecenie:
- buduje `reports/<Uxx>/package/` (REPORT.html z 21 sekcjami, ocenami i decyzjami, pliki MD, JSON i CSV, media);
- publikuje zakładkę sprintu i kartę z sekcjami w Mr. Mak (`workspace/`);
- tworzy `exports/review/DUNGEON_SOVEREIGN_<Uxx>_REVIEW.zip` i go weryfikuje (CRC, SHA-256, odnośniki, prywatne dane);
- aktualizuje `reports/history/` (migawka sprintu i statystyki kumulatywne).

Raporty specjalne mają własne generatory: na przykład nocna produkcja Meshy przez `python tools/meshy/night_production_data.py <Uxx>` i `python tools/meshy/night_report.py <Uxx>`. Wynik w `reports/<Uxx>/review/night/*.html` i `data/night/` trafia do paczki przez `report_intel`. Generatory uruchom przed `report_intel`.

Raport pośredni oznaczaj w `intel/summary.json` polem `"report_stage": "INTERIM / IN PROGRESS"` (albo `--stage`). Koszty odśwież przed raportem: `python tools/cost_tracking/cost_report.py --current <Uxx>`.

## 4. Zasady, których nie wolno pominąć
- Bez drugiego agenta, płatnych API, trybów bypass permissions ani pobierania i uruchamiania obcego kodu bez zgody.
- ART-004: koncepcja, wybór właściciela, referencja, model, Unity, porównanie, akceptacja. ACCEPT_ART nadaje tylko właściciel.
- Prywatność: przed commitem przeszukaj staged diff (nazwa użytkownika Windows, e-mail, konta usług). Muzyka o nieustalonych prawach zostaje lokalnie (`.local/`, `Audio/*/Local/`). Nie trafia do repo ani do ZIP.
- Git: logiczne commity z trailerem współautora, zwykły push do origin (D-011), weryfikacja przez `git ls-remote`. Bez force-push i przepisywania historii.
- Raporty i komunikacja po polsku. Brak danych oznaczaj NOT AVAILABLE, brak pomiaru NOT RUN, szacunek ESTIMATE.

## 5. Zamknięcie sesji lub sprintu
1. Czysta scena, potem `tools/test-unity.ps1`.
2. `python tools/cost_tracking/cost_report.py --current <Uxx>`.
3. `python tools/report_intel.py <Uxx> --all`, potem sprawdzenie ZIP.
4. Aktualizacja `HANDOFF.md` i tego pliku, jeśli zmienił się proces. Commit i push.
5. `python tools/session.py end claude`.

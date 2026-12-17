# Dział Animacji · kontrakt (studio-animation)

Rola: **Senior Technical Animator**. Subagent Claude Code: `.claude/agents/studio-animation.md`. Kierownik: Technical Director (główny Claude).

## Zakres odpowiedzialności
- rigging i poprawność szkieletów (Humanoid/Avatar)
- lokomocja, idle, walka; chwyt i użycie broni; łuki, laski, różdżki
- synchronizacja dłoni z wyposażeniem (HandGrip, IK)
- mimika, oczy, mruganie, szczęka, przygotowanie do lip-sync (bez udawania lip-sync)
- deformacje siatki w ruchu, clipping w prawdziwych klipach
- animacje portretów, przejścia stanów Animatora

## Ścieżki działu (claim przed zmianą)
- `Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Scripts/Runtime/Presentation/**`
- `Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Tests/EditMode/U09*Grip*`
- `Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Tests/EditMode/U09ArmClearance*`
- `tools/unity/u09/U09*Clips*.cs`
- `tools/unity/u09/U09PoseBoard.cs`
- `tools/unity/u09/U09Anim*.cs`
- `tools/anim_factory/**`
- `STUDIO/02_ANIMATION_DEPARTMENT/**`

## Pliki robocze
- `WORK/` materiały robocze (gitignore), `OUTPUT/` wyniki przed integracją (gitignore), `REPORTS/<ZADANIE>.json` raport zadania (git), `HANDOFFS/` przekazania do/od działu (git).
- Bieżące zadania i backlog: `backlog.json` (jedno źródło; `TASKS.md` generuje TD).

## Kontrakt jakości
- zawsze prawdziwe klipy gry przez Animator i kontroler (nie sampling w edytorze)
- klatki 15/40/60/85 % + film 1× z Play Mode
- pomiar: odległość dłoń–broń, penetracja, kąt stawu
- testy EditMode dla komponentów runtime
- czasy walki bez zmian (porównanie przed/po)
- Nie fabrykujemy wyników: brak pomiaru = NOT RUN, szacunek = ESTIMATE z metodą.
- TECH_PASS ≠ ACCEPT_ART; ACCEPT_ART nadaje wyłącznie właściciel.

## Definicja ukończenia (DoD)
- komponent/ustawienie w kandydacie lub runtime Presentation z testem EditMode
- plansza klatek + film 1× w reports/U09/review/cpNNN/
- wady geometrii przekazane do 3D (STUDIO/10_HANDOFFS)
- status ART REVIEW REQUIRED
- raport `REPORTS/<ZADANIE>.json` (schemat `ds-dept-task/1`, `STUDIO/README.md`) z listą rzeczywiście zmienionych plików, testami i problemami.

## Git i współpraca
- Dział NIE commituje, nie pushuje, nie zmienia gałęzi, nie używa stash, reset ani checkout plików — commit robi Technical Director po kontroli jakości.
- Przed modyfikacją pliku: `python tools/ops/studio_lock.py claim <DZIAŁ> <ścieżka>`; zwolnienie po raporcie: `release`. Cudzego claim nie ruszamy.
- Unity i Blender tylko pod blokadą zasobu: `python tools/ops/studio_lock.py run unity <DZIAŁ> -- <polecenie>` / `run blender ...` (jedna operacja Unity i jedno ciężkie zadanie Blendera naraz).
- Pliki Codexa (Art/Characters, Art/Equipment, Animation, Prefabs/Characters, Data/Characters, Data/Races) i Groka (audio/factory) tylko do odczytu; potrzeby → STUDIO/10_HANDOFFS.
- Zero wydatków Meshy (tylko get_balance/list_tasks/get_task). Bez płatnych API. Bez publikacji.

## Źródła decyzji
- Aktualne ustalenia GD i właściciela: `STUDIO/00_DIRECTION/GD_DIRECTIVES.md`, `docs/DECISIONS.md`, `HANDOFF.md`, `RESUME_CLAUDE.md`.

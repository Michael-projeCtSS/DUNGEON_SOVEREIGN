# Plan produkcji · Technical Director (od CP059)

Kolejka GD (Consolidation CP051–CP065), przypisana do działów. Numeracja checkpointów jest niezależna od ID zadań.

| Pozycja GD | Dział | Zadania | Stan |
|---|---|---|---|
| Rekonstrukcja postaci (CP053–CP057, poprawki) | 3D | 3D-002, 3D-003, 3D-004 | aktywne |
| Purge / jakość aktywnego pipeline | 3D | 3D-001 | aktywne |
| Wspólny pipeline CF z Codexem (race-aware) | TD + Codex | po powrocie Codexa | czeka na Codexa |
| Macierz animacji bohaterów, wspólny kontroler, filmy 1× | ANIM | ANIM-001…004 | aktywne / ANIM-004 BLOCKED |
| Bossowie (DS v4, Król Śmierci, Pan Kości) | 3D | 3D-005 (plan) | w kolejce |
| Przegląd IP (DS_FROSTBLADE, DS_BODY, LDR-TROLL) | 3D | w 3D-005 | w kolejce |
| Żywe portrety 5/20/40, renderBudget, wydajność | GAMEPLAY | GP-001, GP-002 | aktywne |
| UI A/B/C w walce | GAMEPLAY | GP-005 | w kolejce |
| Test drużyny, build Windows 1080p/1440p | GAMEPLAY | GP-002 → build | w kolejce |
| Przegląd końcowy CP065 (statystyki purge, DECISIONS) | TD | — | na końcu |

Równoległość: przy wolnym RAM ≥ 8 GB trzy działy naraz (Unity i Blender nadal pojedynczo). Przy 4–8 GB pracują dwa działy, przy < 4 GB jeden. Wolny RAM sprawdza `python tools/ops/studio_lock.py status`.

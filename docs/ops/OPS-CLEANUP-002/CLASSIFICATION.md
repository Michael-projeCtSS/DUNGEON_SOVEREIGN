# Klasyfikacja katalogów

Nic z tej listy nie zostało skasowane.

| Ścieżka | Klasa | Dlaczego zostaje |
|---|---|---|
| `Unity/` | aktualna gra | zakaz przenosin i GUID |
| `docs/GDD.md`, `DECISIONS.md`, `TDD.md`, `production/` | kanoniczne | źródła prawdy |
| `docs/U05_PLAN.md`, `U09_PRODUCTION_PLAN.md`, `*_AUDIT*.md`, `NECROPOLIS_VS_U08.md` | historyczne | cytowane przez HANDOFF i raporty; przeniesienie zrywa linki |
| `reports/` | dowody | publisher i HANDOFF używają tych ścieżek |
| `workspace/2026-12-05_dungeon-sovereign/` | powielone raporty | ten sam rozmiar U08 co `reports/U08` w audycie; nie kasować przy otwartych sesjach |
| `project.godot`, `addons/`, `scenes/`, `scripts/`, `assets/`, `art/` | archiwum Godota w miejscu | `check-kit.py`, `asset_factory.py` |
| `third-party/stefan/` | vendored, częściowo nieaktualne linki | osobne drzewo, nie nasz kanon |
| `docs/atlas/v2-snapshot/` | propozycja, nie stan | żywy graf to `docs/production` |
| `archive/skills/atlas-v2-proposed/` | archiwum propozycji | już w 001 |
| `.local/` (tylko na dysku main, gitignore) | cache i surowce | poza tą gałęzią |
| `PELEN_AUDYT_MR_MAK_PROJEKTU/` | paczka audytu | gitignore z 001, nie w tym worktree |

# Wykrywanie skilli przez Cursor

## Co jest napisane w dokumentacji Cursora

Skill `create-skill` w instalacji Cursora mówi, że skill projektu ma leżeć w `.cursor/skills/<nazwa>/SKILL.md`. Katalog `~/.cursor/skills-cursor/` jest zarezerwowany i nie wolno tam dokładać skilli projektu.

## Co widać w tej sesji

Otwarty workspace to `%USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN` (gałąź `main`), nie worktree `DS_OPS_CLEANUP`. Katalog skilli wstrzyknięty na starcie tej sesji to `.claude/skills` tego głównego drzewa. Są tam skille `ds-*` i warsztatowe, które na `main` były już przed OPS-CLEANUP-001.

Ta sesja nie załadowała `.cursor/rules` ani `.cursor/skills` z gałęzi `ops/cleanup-001`, bo tych plików nie ma w otwartym worktree `main`. Nie wolno więc napisać, że nowy indeks został wykryty. Nie został.

## Co z tego wynika

Sam katalog `skills/` nie jest, według przewodnika Cursora, miejscem wykrywania. Lustra `.claude/skills` są miejscem, które ta sesja realnie dostała na `main`. Dlatego kanon zostaje w `skills/`, sync uzupełnia `.claude/skills` i `.agents/skills`, a w `.cursor/skills/` jest tylko indeks `ds-project-skills`, bez kopii pozostałych 28 treści.

Sprawdzenie po fakcie, którego ten czat nie może zrobić sam: otworzyć `DS_OPS_CLEANUP` jako osobny workspace i zobaczyć, czy katalog skilli zawiera `ds-project-skills` oraz ścieżki `.claude/skills`. Dopóki workspace to `main`, gałąź cleanup jest niewidoczna dla reguł Cursora.

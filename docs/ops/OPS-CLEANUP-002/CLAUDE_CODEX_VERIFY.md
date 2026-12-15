# Weryfikacja skilli Claude’a i Codexa bez wchodzenia w ich drzewa

Nie uruchamiać tego w `DUNGEON_SOVEREIGN` na `main` ani w `DS_CF_U09`, dopóki tamte procesy piszą.

Na gałęzi, w `DS_OPS_CLEANUP`:

```
python tools/sync-skills.py --check
```

Oczekiwane: `Skills check: OK`. To znaczy, że każdy folder w `skills/` ma `SKILL.md`, `name` równa się nazwie folderu, opis nie jest pusty, a treść po normalizacji CRLF jest taka sama w `.claude/skills` i `.agents/skills`.

Claude Code czyta `.claude/skills`. Codex czyta `.agents/skills`. Oba zobaczą poprawkę dopiero, gdy Claude wciągnie tę gałąź do `main`, a Codex dostanie ją osobnym przekazaniem. Do tego czasu ich żywe katalogi mają starą treść i nie wolno ich nadpisywać z zewnątrz.

Sześć skilli CP030 (`ds-roadmap-execution`, `ds-living-portraits`, `ds-voice-events`, `ds-render-regression`, `ds-content-contracts`, `ds-character-integration-gate`) jest na tej gałęzi, bo gałąź wyszła z `main`. W klonie Codexa ich nie ma, bo jego historia rozchodzi się na CP026. To nie jest brak synca na tej gałęzi.

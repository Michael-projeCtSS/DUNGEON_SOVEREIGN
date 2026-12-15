# Sprzeczności skilli

Przeczytane kanoniczne `skills/*/SKILL.md`. Poprawione w tym commicie. Reszta zostaje jako ograniczenie, nie jako drugi system.

| Gdzie | Sprzeczność | Co zrobiono |
|---|---|---|
| `3d-production-routing` | Tabela kierowała na `fal-ai-generation`, `higgsfield-workflow`, `img2threejs`. Tych skilli nie ma w `skills/`. `AGENTS.md` zabrania fal.ai i Higgsfield. | Dopisany zakaz. Tabela źródłowa zostaje, żeby nie zgubić mapy warsztatu. |
| `image-reference-workflow`, `motion-reference-workflow`, `materials-to-game`, `character-sheet-pipeline` | Linki do fal/Higgsfield i wzmianka Nano Banana / GPT Image. | Wywołania oznaczone jako niedozwolone. Procedura edycji i arkusza zostaje. |
| `ds-local-assets` | Kazał sprawdzać import w Godocie. Silnik projektu to Unity. | Zdanie poprawione na Unity. Reszta pipeline U08 zostaje. |
| `video-watch` | Link `../../../knowledge/video-watch.md` z `skills/video-watch` wychodzi nad repo. Z `.agents/skills` i `.claude/skills` trafiał w korzeń. | Link to `docs/knowledge/video-watch.md`. Plik przeniesiony. |
| `ds-godot-test` kontra `ds-unity-test` | Dwa silniki. | Godot zostaje LEGACY. Nie scalano, bo procedura Godota jest archiwum, nie duplikat Unity. |
| `ds-visual-review` kontra `gameplay-visual-review` | Oba mówią o dowodzie wizualnym. | Rozdział już dopisany w 001: raport kontra odbiór zmiany w grze. |
| `game-ui-workflow` kontra `ds-living-portraits` | UI i portrety. | Odsyłacz z 001. Jeden HUD. |
| `plan`, `feature-handoff`, `ds-session-handoff` | Trzy wejścia w przekazanie pracy. | Odsyłacze z 001. Nie scalano w jeden plik, bo triggery są inne: plan, przekazanie zadania, start/koniec sesji. |
| `ds-session-handoff` | Nadal pisze „both agents”, a dyrektywa ma trzy piony. Lock GPU jest opisany poprawnie (wspólny i lokalny). | Zostawione. Pełne przepisanie sesji należy do Claude’a, jeśli zechce zmienić `session.py`. |
| `ds-zero-budget-audio` kontra `game-audio-workflow` | Generacja kontra bank zdarzeń. | Uzupełniają się. Mirli jest tylko w pierwszym. Masowej produkcji nie ma. |

Jakość wspólna: frontmatter ma `name` równe folderowi. `sync-skills.py --check` kończy się OK.

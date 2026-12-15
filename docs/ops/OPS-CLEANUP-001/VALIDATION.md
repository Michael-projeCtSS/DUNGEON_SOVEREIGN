# Walidacja

Wykonane w `DS_OPS_CLEANUP` przed commitem.

| Sprawdzenie | Wynik |
|---|---|
| `python tools/sync-skills.py --check` | OK (frontmatter: nazwa folderu = `name`, opis niepusty) |
| Trzy kopie każdego skilla | 28 nazw, jeden hash na nazwę (`SKILL_MIRROR_CHECK.txt`) |
| Diff nie zawiera `Unity/`, `ProjectSettings/`, scen, `.meta` | potwierdzone: jedyny `roadmap.json` w zmianie to kopia Atlasu w `docs/atlas/v2-snapshot/`, nie `docs/production/roadmap.json` |
| `docs/production/state.json` i `docs/production/roadmap.json` | brak w diffie |
| Sekrety | brak nowych `.env`, kluczy i tokenów w dodanych plikach tekstowych |
| Mirli | katalogi utworzone, generacji brak |
| GUID | brak edycji plików `.meta` |

Testów Play Mode nie uruchamiano. Edytor Unity był zajęty przez główne drzewo.

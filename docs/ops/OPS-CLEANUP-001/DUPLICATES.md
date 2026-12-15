# Duplikaty

Wykryte hashem treści, nie nazwą. Nic nie skasowano.

## Lustra skilli

Po synchronizacji każdy z 28 skilli ma trzy kopie (`skills/`, `.agents/skills`, `.claude/skills`) o tym samym SHA-256. To jest zamierzone. Kontrola: `SKILL_MIRROR_CHECK.txt` w tym katalogu.

## Poza tym commitem (z audytu, zostawione)

| Zestaw | Dowód | Decyzja |
|---|---|---|
| `workspace/2026-12-05_dungeon-sovereign/U08` i `reports/U08` | ten sam rozmiar 1175870107 B w audycie | nie przenosić w trakcie otwartego Unity |
| Assets Codexa identyczne z main | 1510 plików o tym samym SHA w audycie | klon Codexa nietknięty |
| Surowe Meshy i import w Unity | ten sam materiał w dwóch miejscach, część gitignorowana | nie ruszać GUID |

Bezpieczna archiwizacja tych par wymaga osobnego okna, gdy edytor jest zamknięty, i listy referencji. Nie jest w tym commicie.

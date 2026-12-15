# Przygotowanie środowiska Cursor — Windows

Proponowana lokalizacja `%USERPROFILE%\Documents\PROJEKTY_AI\DS_CURSOR_U09` i gałąź `cursor/u09-flex-production`.
Jeżeli już istnieje bezpieczny, osobny katalog Cursora, wykorzystaj go zamiast tworzenia nowego. Nie uruchamiaj Cursor z uprawnieniami zapisu w głównym katalogu, gdy Claude ma tam aktywną sesję.

## Opcjonalny skrypt
Otwórz PowerShell i wykonaj (z katalogu rozpakowanego Atlas v2):
```powershell
.\06_Operations\Setup-CursorWorkspace.ps1
```
Domyślnie pokazuje plan i nie tworzy klonu. Po sprawdzeniu ścieżek:
```powershell
.\06_Operations\Setup-CursorWorkspace.ps1 -Apply
```
Jeżeli masz inną lokalizację, podaj `-MainRepo`, `-CursorRepo` i `-Branch`.
Skrypt nie instaluje aplikacji, nie pobiera tokenów, nie uruchamia Unity/Blendera, nie resetuje gałęzi i nie kopiuje nieśledzonych źródeł. Zaczyna od aktualnego lokalnego commitu main (wyświetla jego hash). Nie pobiera automatycznie LFS ani submodułów; agent sprawdza istniejące zasady repo i zależności. Nie używa cudzych plików roboczych. Nie wykonuje push. Duży projekt może wymagać miejsca na dysku.

Otwórz w Cursorze osobny katalog. MCP już podłączone według właściciela, ale przed zapisami sprawdź:
- Unity: `project-path` musi wskazywać projekt w DS_CURSOR_U09, nie main;
- Blender: czy serwer nie wskazuje instancji używanej przez innego agenta;
- Meshy: ten sam budżet, połączenie odczytowe, nie klonować tokenów.
Nie edytować globalnej konfiguracji MCP automatycznie. Jeśli nie można bezpiecznie odseparować edytora, realizować niezależne zadania kodowe lub audyt, zamiast wymuszać zapis przez MCP.

## Rejestr rezerwacji
`claim_registry.py` jest opcjonalną lokalną warstwą uzgodnień. Wszyscy używają **tej samej ścieżki registry**, np. `%USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN\.local\ds_coordination\claims.json`.
Nie używać trzech osobnych kopii rejestru. Nie zastępuje istniejącego `tools/session.py`, GPU guard, ledger ani kontroli Git.
Jeśli repo posiada już równoważny mechanizm, koordynator integruje zasady zamiast uruchamiać konkurencyjne rejestry.
Pełna instrukcja: `CLAIMS_GUIDE.md`.

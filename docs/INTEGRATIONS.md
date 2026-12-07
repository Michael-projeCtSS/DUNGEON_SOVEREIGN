# Integracje — bez nowych opłat
## Unity (od U00 · 07.12.2026)
**Stan lokalny potwierdzony 07.12.2026.** Unity Hub, edytor 6000.6.12f1 (Personal), URP, projekt `Unity/DUNGEON SOVEREIGN`. Unity CLI 1.3.0 (`unity`, Microsoft Store) z pakietem com.unity.pipeline 1.0.1: serwer edytora na porcie 7800–7849. Zawsze podawaj `--project-path` albo uruchamiaj z katalogu projektu (bez skanowania procesów). Podstawowe polecenia: `unity command editor status`, `script recompile` + `script recompile_status`, `script eval`, `test run`, `editor.playmode start|stop`, `capture game_view`, `console status`. Smoke: `tools/test-unity.ps1`.

**Unity MCP** (`unity mcp`, serwer unity-editor-mcp, zakres użytkownika). 07.12.2026 wpis wskazywał katalog `Unity\` zamiast projektu i zwracał „Not a Unity project”. Poprawny wpis: `claude mcp add --transport stdio --scope user unity-editor-mcp -- unity mcp --tool-groups --project-path "<repo>\Unity\DUNGEON SOVEREIGN"`. Po zmianie wymagany restart sesji Claude Code. MCP jest wsparciem; Unity CLI jest tańsze w tokenach.

**Git i prywatność.** Po klonowaniu uruchom `tools/setup-git-filters.ps1` (filtr czyszczący identyfikatory konta Unity w ProjectSettings.asset). Library, Temp, Logs, UserSettings, csproj/sln i AgentScripts są ignorowane.

**Launcher.** `DS_Studio_Launcher.cmd` odnajduje projekt Unity po ProjectVersion.txt, uruchamia edytor, Blender, ComfyUI i Mr. Mak, pomija działające usługi i sprawdza Unity Pipeline, port Blendera 9876 i API ComfyUI 8188.

## Godot (archiwum, MCP wyłączony w U00)
Godot MCP wyłączono w `.mcp.json`, `.claude/settings.local.json` (disabledMcpjsonServers) i `.codex/config.toml` (zakomentowany blok). Kopie przed zmianą: `.local/mcp-disabled/`. Przywrócenie: skopiuj pliki z tej kopii z powrotem i zrestartuj klienta. Poniższy opis dotyczy archiwalnego prototypu.
**Stan lokalny 05.12.2026.** Studio jest skonfigurowane. Zachować bezpośredni start serwera przez node.exe. Codex odczytał stan żywego edytora, dane projektu i drzewo sceny Godota 4.7.2. Poniższe polecenia instalacyjne dotyczą wyłącznie nowego środowiska.

Zainstaluj Node.js LTS (22+) https://nodejs.org/. `npx -y @shin2344234/godot-mcp init --agents claude-code,codex --no-agents-md --no-claude-md` z katalogu gry. Sprawdź dry-run i źródło https://github.com/shin2344234/godot-mcp/blob/main/docs/setup.md. Projektowa `.mcp.json` i `.codex/config.toml` mogą zawierać ścieżki lokalne; nie commituj. Jeśli potrzeba, ustaw `GODOT_PATH` w odpowiednim wpisie serwera. Po restarcie edytora, osobno `/mcp` w Claude i `codex mcp list` w terminalu (lub `/mcp` w sesji). Poproś o `godot_status`, listę scen i screenshot. Nie uruchamiaj obu sesji naraz. CLI Godota działa niezależnie od MCP.

## Blender Lab
**Stan lokalny 05.12.2026.** Połączenie przez pełną ścieżkę uv.exe działa. W bieżącej sesji Blender MCP odczytał scenę i trzy obiekty. Blender 5.3.0 wyeksportował próbkę w osobnym procesie. Claude jest odłożony. Zachować istniejące konfiguracje klientów.

Sprawdź rzeczywisty stan dodatku i port localhost:9876; screenshot nie potwierdza działania klienta. Jeśli nie ma warstwy pośredniej, `winget install --id astral-sh.uv -e`, otwórz ponownie PowerShell. Następnie (w wybranym folderze bez spacji):
```
git clone https://projects.blender.org/lab/blender_mcp.git C:\blender_mcp
uv --directory C:\blender_mcp\mcp sync
claude mcp add --transport stdio --scope user blender -- uv --directory C:\blender_mcp\mcp run blender-mcp
codex mcp add blender -- uv --directory C:\blender_mcp\mcp run blender-mcp
```
Jeśli wpis już istnieje, sprawdź `claude mcp list` / `codex mcp list` zamiast dodawać drugi. Dokumentacja https://projects.blender.org/lab/blender_mcp/wiki/Setup. Nie otwieraj portu w sieci. Test: poproś o odczyt bieżącej sceny (bez edycji), potem utworzenie testowej kopii sceny. Blender headless jest alternatywą: `tools/build-assets.ps1`.

## Stefan — skills i natywny Workspace
W paczce 20 pełnych oryginalnych skilli z przesłanego ZIP, 15 aktywnych kopii dla obu agentów; 5 tylko archiwum. MIT i odrębne notices zachowane. Nie uruchamiaj płatnych ścieżek. `third-party/stefan/README.md` opisuje pochodzenie. Nie uruchamiaj importera z poprzedniej paczki.
Pobierz instalator Windows x64 z https://github.com/witnesstodark/mr-mak-workspace/releases/latest . Uruchom i wybierz katalog gry jako workspace (zawiera `workspace/workspace.json`); otwórz nowy chat w tym samym katalogu. Zależnie od wydania, jeśli aplikacja wymaga pełnego repo, rozpakuj swój `mr-mak-workspace-main.zip` osobno i użyj jego Start Mr. Mak.cmd, a katalog gry wybierz jako working folder czatu. Raporty można zawsze otworzyć w przeglądarce z reports. Nie kopiuj instrukcji AGENTS z obcego repo nad nasze. `python tools/publish-workspace.py` aktualizuje kartę projektu w katalogu gry; w razie konieczności użyj `--workspace-root C:\...\mr-mak-workspace-main` aby skopiować raport do wybranego Workspace, nie nadpisując istniejących kart. Bez API key, bez voice coordinatora i auto approve. Użyj zwykłych kont Claude Code i Codex, tylko jeden aktywny naraz. Nie instaluj aplikacji ze źródeł, jeśli gotowy instalator działa.

## Dalsze narzędzia (opcjonalne, NIE automatycznie instalowane)
- ComfyUI https://github.com/Comfy-Org/ComfyUI — lokalne generowanie obrazów, API localhost; dobierz model do GPU/VRAM i licencji; bez płatnych custom nodes. Agent przygotowuje workflow JSON i wywołuje lokalne API.
- TripoSR https://github.com/VAST-AI-Research/TripoSR lub TRELLIS.2 https://github.com/microsoft/TRELLIS.2 — lokalne image-to-3D, wybór po GPU i licencji. Nie zakładaj, że każda wersja działa na Windows bez WSL lub CUDA.
- GdUnit4 https://github.com/godot-gdunit-labs/gdUnit4 — testy GDScript. Wprowadź po pierwszym imporcie i doborze kompatybilnej wersji.
- Audacity https://www.audacityteam.org/ i FFmpeg https://ffmpeg.org/ — montaż, pomiary, konwersja. Proceduralne SFX przez Python, nagrania CC0 po weryfikacji. Suno: istniejący plan, ręczny eksport, zapisz datę i warunki licencji; brak potwierdzonego darmowego oficjalnego API, bez nieoficjalnych integracji. https://help.suno.com/en/articles/9601665-what-rights-do-i-have-with-a-paid-subscription
- Quaternius https://quaternius.com/ i Kenney https://kenney.nl/assets — używaj tylko pakietów z jasno dozwoloną licencją.
- GitHub CLI `gh` — opcjonalnie prywatne repo; lokalne Git wystarcza. Nie używaj Git LFS bez zrozumienia limitów i ewentualnych kosztów.

## Zasada minimalizacji
Najpierw Godot + Blender MCP + Git + Workspace; dopiero potem ComfyUI. Nie trzeba osobnego MCP do każdego narzędzia: terminal/CLI i skrypty są wystarczające dla FFmpeg, Blender batch, testów i Git.

## GitHub
PowerShell i gh korzystają z istniejącego keyringu. Sprawdź gh auth status, gh api user i tożsamość origin. Oczekiwany projekt to Michael-projeCtSS/DUNGEON_SOVEREIGN, main, public. D-011 reguluje publikację. Po wysłaniu porównaj git rev-parse HEAD z git ls-remote origin refs/heads/main.

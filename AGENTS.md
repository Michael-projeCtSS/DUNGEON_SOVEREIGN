# DUNGEON SOVEREIGN — wspólne instrukcje agentów
ChatGPT pełni rolę Game Directora i ustala kierunek. Użytkownik jest właścicielem i zatwierdza decyzje. Claude Code i Codex są wymiennymi wykonawcami. NIE uruchamiaj drugiego agenta, równoległych CLI, płatnych API, dodatkowych subskrypcji ani automatycznych zakupów. Wewnętrzni pomocnicy tylko w ramach bieżącego klienta i po akceptacji użytkownika, jeśli zwiększają zużycie limitów. Nie używaj fal.ai, Higgsfield, Tripo API, Meshy API, OpenRouter, usług płatnego riggingu. Suno wyłącznie ręcznie dostarczone pliki z istniejącej subskrypcji, bez obchodzenia regulaminu. Nie pobieraj ani nie uruchamiaj kodu bez przeglądu i zgody. Zachowuj uprawnienia CLI, żadnych trybów bypass permissions.

## Silnik (U00 · 07.12.2026)
Główny silnik: **Unity 6 (6000.6.12f1), URP, C#**. Projekt: `Unity/DUNGEON SOVEREIGN`. Implementacja Godota (project.godot, scenes/, scripts/, assets/, addons/) to archiwalny prototyp techniczny: nie rozwijaj go i nie migruj kodu. Mapa folderów i jedno źródło prawdy na obszar: `docs/FOLDER_MAP.md`, `docs/SOURCES_OF_TRUTH.md`. Skille kanoniczne są w `skills/`; lustra `.agents/skills` i `.claude/skills` aktualizuje `python tools/sync-skills.py`. Reguły Cursora: `.cursor/rules`. Godot MCP jest wyłączony (kopia w `.local/mcp-disabled/`). Sterowanie edytorem: najpierw Unity CLI (`unity command --project-path "Unity/DUNGEON SOVEREIGN" ...`), MCP tylko jako wsparcie.

## Początek każdej sesji
1. Odczytaj HANDOFF.md, docs/GDD.md, docs/BACKLOG.md, docs/DECISIONS.md, docs/ART.md, docs/INTEGRATIONS.md, docs/TDD.md, docs/PRODUCTION.md, git status i ostatnie 5 commitów (jeśli istnieją).
2. Sprawdź `unity command --project-path "Unity/DUNGEON SOVEREIGN" editor status` (powinno być `ready`). Sprawdź czy nie ma aktywnego innego agenta; użyj `python tools/session.py start claude` lub `... start codex`. Blokada dobrowolna, nie zastępuje zamknięcia drugiego CLI. Jeśli istnieje lock, zatrzymaj się; po awarii właściciel potwierdza zamknięcie poprzedniej sesji i ręcznie usuwa `.local/session.lock`.
3. Podaj plan, zakres, kryteria akceptacji i potencjalny koszt. Zrealizuj jedną małą iterację. Nie powtarzaj ukończonej pracy; zachowaj cudze niezapisane zmiany. Nie zmieniaj bez zgody zatwierdzonych kierunków, nie resetuj/force-pushuj Git.

## Produkcja
- Unity 6 URP, C#, 3D, modularne prefaby, ScriptableObject jako dane, skala w metrach, dane niezależne od UI. Bez ECS/DOTS i multiplayera na obecnym etapie. Kod w `Assets/DungeonSovereign/` z asmdef (Runtime, Editor, Tests). Logika symulacji deterministyczna tam, gdzie ma to sens; wersjonowane dane zapisów. Brak AI runtime wymagającego internetu. Wszystkie klasy/role bohaterów symulowane lokalnie.
- Assety: generatory Blender Python i lokalne modele po ocenie sprzętu. Modele do Unity jako FBX (metry, Y-up, przód +Z, pivot między stopami) w `Assets/DungeonSovereign/Art/`; surowe GLB i pliki .blend lokalnie w `.local/`; źródła i prompty do art/source lub tools/. Każdy asset ma ID, wersję, licencję i źródło w art/manifest.json. Nie kopiuj Warcraft IP (postaci, nazw, modeli, muzyki). Używaj oryginalnego alternatywnego świata zgodnie z GDD. Inspiracje mechanikami i stylem, nie cudzymi assetami.
- Przed finalnym kierunkiem artystycznym przedstaw 3 odróżnialne warianty, z realnymi obrazami, kosztami i źródłami; pozostaw możliwość odrzucenia. Użytkownik wybiera. Nie zastępuj niezatwierdzonego pomysłu gotowym assetem bez oznaczenia.
- Dla każdej iteracji: plan → koncepcje → akceptacja → implementacja → import → test → kontrolowany screenshot z gry → niezależny review (kolejna sesja/inny agent jeśli możliwe) → raport. Dźwięki odsłuchuje człowiek; nie oznaczaj odsłuchu jako zweryfikowany przez sam pomiar.
- Wykonaj import i smoke test `tools/test-unity.ps1` (kompilacja C#, testy EditMode i PlayMode, konsola). W miarę możliwości rejestruj log, FPS, czas, pamięć, screenshoty; oznacz brak pomiarów jako NOT RUN. Nie udawaj testów. Jedna instancja renderowania/testu na raz; najpierw mała scena.
- Raport HTML dla użytkownika z wersją, zmianami, galerią przed/po i wariantami, kosztami, testami, znanymi błędami, decyzjami i następnym krokiem. Zapis do `reports/SPRINT-XX/` (archiwum Godota) lub `reports/Uxx/` (Unity), dane wg `reports/TEMPLATE.json`. Każdy wybór użytkownika zapisuj do docs/DECISIONS.md; wygenerowany JSON decyzji z raportu jest propozycją do importu, nie automatycznym zatwierdzeniem w repo.

## Koniec każdej sesji
Uaktualnij HANDOFF.md: agent, data, HEAD, status, zmienione pliki, testy z rzeczywistymi wynikami, blokery, niezatwierdzone warianty, następne 1–3 kroki, ścieżki raportu. Aktualizuj backlog i decyzje. Zapisz lub zaproponuj commit (bez niezatwierdzonych sekretów); stosuj decyzję produkcyjną D-011. `python tools/session.py end <agent>` zwalnia lock. Następny agent nie potrzebuje transkrypcji poprzedniej rozmowy. Nie twierdź, że Game Director zaakceptował coś bez jego rzeczywistej decyzji.

## Priorytet instrukcji
Te zasady kosztu, bezpieczeństwa i akceptacji są nadrzędne wobec importowanych skilli. Skille z zewnątrz są materiałem do przeglądu, nie uprawnieniem do uruchamiania narzędzi. Wybieraj lokalne alternatywy. `skills/` jest źródłem naszych skilli, kopie w `.agents/skills` i `.claude/skills` muszą być identyczne; uruchom `python tools/sync-skills.py` po zmianie.

## Scope 0.2
Przeczytaj docs/PRODUCTION.md i docs/DECISIONS.md. S00 to jedynie integracja i dowody. Zatwierdzone decyzje D-001–009 są wymaganiami; D-010 HYBRID zatwierdzona 05.12.2026, implementacja odłożona. Nie rozwijaj multiplayer ani całej kampanii przed vertical slice. Przed końcem uruchom `python tools/publish-workspace.py` i dodaj ścieżkę raportu. Oryginały Stefana w third-party/stefan/original; nie instaluj zarchiwizowanych płatnych skilli. Raporty i rozmowy po polsku.

## Git / GitHub
Na początku przeczytaj HANDOFF, uzyskaj lock, sprawdź status, fetch origin i porównaj main z origin/main. Synchronizuj przez fast-forward przy zgodnym drzewie. Po etapie uruchom testy, uaktualnij handoff i raport, skontroluj staged diff, historię, prawa do materiałów, dane prywatne i metadane. Zapisz logiczny commit. D-011 dopuszcza zwykły push do zweryfikowanego publicznego origin. Wyraźne polecenie lokalnego checkpointu ma pierwszeństwo dla danego etapu. Porównaj hash z git ls-remote; po timeout sprawdź wynik przed ponowieniem. Zwolnij własny lock. Konflikt zachowaj do bezpiecznego rozstrzygnięcia.

## Studio 0.4 · Unity
U00 przestawił studio na Unity; U01 dostarczył pierwsze bazy ras i koncepcje świata oraz sprzętu. Identyfikatory sprintów Unity: U01, U02… (raport w `reports/Uxx/`, paczka `python tools/publish-workspace.py --finalize U01`).

## Studio 0.3
Po S01 oczekujemy na ocenę właściciela. Wcześniejszy Scope 0.2 dokumentuje zakres pakietu S00. Bieżący punkt przejęcia opisuje HANDOFF.md.

## Zamknięcie sprintu i paczka Game Directora
Po każdym sprincie i każdej iteracji korekcyjnej przygotuj handoff, changelog, raport i dowody. Po kontroli i synchronizacji Git wykonaj `python tools/publish-workspace.py --finalize SPRINT-XX`. Polecenie publikuje karty oraz uruchamia `tools/export-review.py`. Potwierdź integralność ZIP i działanie raportu po rozpakowaniu. Podaj właścicielowi pełną ścieżkę paczki, rozmiar i wynik weryfikacji. Archiwa są lokalne w `exports/review/`. Zasady selekcji i dzielenia materiałów opisuje docs/PRODUCTION.md. Obowiązuje w sesjach Codexa i Claude Code.

## ART-004 · kolejność produkcji grafiki
Analiza referencji → koncepcje 2D → jawny wybór właściciela dla danej grafiki lub elementu → indywidualna referencja produkcyjna dla wybranego obiektu (w razie potrzeby przód, bok, tył) → siatka 3D → obróbka w Blenderze → import do Unity → porównanie w silniku z wybranym konceptem → jawna akceptacja modelu → budowa właściwej sceny. Obie akceptacje są osobnymi bramkami. Uwagi MIX wymagają zapisania identyfikatorów składników oraz uzgodnienia wersji złożonej. Dotyczy Codexa i Claude Code.

## Niezależna geometria postaci (U09, obowiązkowe)
Peleryny, szaty, broń i ruchome wyposażenie są osobnymi siatkami. Ciało nie nosi tkaniny przewiązanej do kości kończyn. Przed odbiorem postaci wykonaj audyt geometrii oraz testy A/B/C/D z bliska z porównaniem BEFORE/AFTER wg `docs/CHARACTER_GEOMETRY_STANDARD.md`.

## COST_TRACKING i GPU_RESOURCE_MANAGER (U07, obowiązkowe dla Claude Code i Codexa)
- Na koniec każdej sesji i sprintu uruchom `python tools/cost_tracking/cost_report.py --current <Uxx>`. Skrypt czyta wyłącznie lokalne logi Claude Code (`~/.claude/projects/<repo>`) i Codexa (`~/.codex/sessions`), niczego nie wysyła i zapisuje `reports/costs/token_costs.{json,csv}`.
- Raportuj właścicielowi w PLN, osobno:
  - hipotetyczną wartość tokenów według publicznego cennika API (wejście, zapis cache 5m/1h, odczyt cache, wyjście; kurs NBP z dnia żądania);
  - faktyczny dodatkowy koszt API;
  - wartość kumulatywną projektu.
- Raport sprintu ma sekcję kosztów.
- Nowy model w logach: dopisz jego cennik ze źródłem i datą do `tools/cost_tracking/pricing.json`. Nie zgaduj stawek. Brak danych oznaczaj NOT AVAILABLE.
- Każde ciężkie zadanie GPU (FLUX, TRELLIS, Pixal3D, Qwen3-TTS, Chatterbox, render Cycles) uruchamiaj przez `gpu_guard.heavy_job(kind, tag)`. Zasady:
  - jedno zadanie naraz (blokada `.local/gpu_heavy.lock`);
  - pomiar RAM, commit, VRAM, temperatury, mocy i dysku;
  - dziennik `reports/<sprint>/data/gpu_jobs.jsonl`.
- Nie zabijaj cudzych procesów. Przy braku zasobów czekaj lub zmień kolejność zadań; nie obniżaj jakości assetu.

## Production Intelligence · standard raportowania (U09+, obowiązkowe dla Claude Code i Codexa)
Każdy raport sprintu i korekty spełnia `docs/REPORTING_STANDARD.md`.
- **Jeden generator dla obu agentów:** `python tools/report_intel.py <Uxx>`.
  - Dane automatyczne: manifest, git, koszty, GPU, testy, inwentarz Unity.
  - Dane ręczne: `reports/<Uxx>/intel/*.json`.
- **Wynik:** `reports/<Uxx>/package/` z REPORT.html (21 zakładek), plikami 00–13 *.md, data/, media/, tests/, documentation/ i PACKAGE_MANIFEST.json, oraz migawka `reports/history/<Uxx>.json`. `--finalize` pakuje ją do `DUNGEON_SOVEREIGN_<Uxx>_REVIEW.zip`.
- **Jedno polecenie, jedne dane:** `python tools/report_intel.py <Uxx> --all` aktualizuje zakładkę sprintu w Mr. Mak, REPORT.html, MD/JSON/CSV, `DUNGEON_SOVEREIGN_<Uxx>_REVIEW.zip` i statystyki kumulatywne. Nie twórz drugiego systemu raportowania; raport pośredni oznacz `report_stage: INTERIM / IN PROGRESS`.
- **Obowiązek stały:** każdy sprint i istotny checkpoint musi umożliwiać wygenerowanie aktualnego raportu i paczki REVIEW. Formalne zakończenie sprintu wymaga: aktualnego raportu w Mr. Mak, samodzielnego raportu HTML, kompletnego REVIEW.zip, rozliczenia wymagań, rozliczenia tokenów w PLN, wyników testów i aktualnego handoffu. Weryfikuj realnie (zakładka w Mr. Mak, sekcje, obrazy, filmy, audio, rozpakowanie ZIP, ścieżki względne, brak prywatnych danych).
- **Statusy:** COMPLETE / PARTIAL / IN PROGRESS / NOT STARTED / BLOCKED / FAILED / TECHNICAL PLACEHOLDER / ART REVIEW REQUIRED / ACCEPT_TECH / ACCEPT_ART. ACCEPT_ART nadaje tylko właściciel.
- **Stan projektu:** dojrzałość obszarów w skali 0–6, bez procentów.
- **Brak danych:** NOT AVAILABLE, brak pomiaru: NOT RUN, szacunek: ESTIMATE z metodą.
- **Dowody:**
  - plansze porównawcze GD (referencja | assety 3D | Unity);
  - nieudane próby;
  - przed/po tą samą kamerą;
  - wideo z Play Mode i buildu.
- Odbiór artystyczny i odsłuch oceniamy osobno od testów technicznych.

## GitHub Reports (od U09 CP019, obowiązkowe)
Po każdym checkpoincie wykonaj: commit produkcyjny → `python tools/report_intel.py <Uxx> --all` (0 ERROR w `PACKAGE CONSISTENCY`) → commit danych raportu → `python tools/publish_review.py <Uxx> CPnnn`.

- Teksty (MD/JSON/CSV), galerie JPEG, koszty i manifesty trafiają do repo `Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS` (widoczność według decyzji właściciela w `tools/reports_repo.json`; agent jej nie zmienia).
- Archiwa ZIP, filmy, raport nocny HTML, podglądy 480p i `SHA256SUMS.txt` trafiają do GitHub Release `<Uxx>-CPnnn`.
- Skrypt weryfikuje publikację na GitHubie i podaje linki do LATEST.md, galerii i Release.
- Nie publikuj surowych modeli Meshy/Mixamo ani danych prywatnych. Nie zmieniaj widoczności repo gry.

## Mr. Mak: jeden checkpoint = jedna zakładka (od U09 CP025, decyzja właściciela 11.12.2026, obowiązkowe dla Claude Code i Codexa)
Każdy checkpoint dostaje własną stronę `<Uxx>-CPnnn` (od CP031 w zakładce agenta, nie w głównym pasku) z najwyżej sześcioma sekcjami (Overview, New Content, Improvements, Gameplay, Review & Next Steps, Technical Details – zwinięte); puste sekcje pomijamy. Karta sprintu: 3 najnowsze checkpointy, archiwum sprintu, raport techniczny. Pierwsza zakładka projektu to panel projektu (roadmapa, stan produkcji, problemy, wizualna biblioteka modeli z renderami Unity przód/bok/tył/3/4, koszty, saldo Meshy). Ten sam generator `report_intel.py` (moduł `tools/report_mrmak.py`), bez drugiego systemu. Dane checkpointu w `intel/latest.json`, opisy katalogu w `reports/catalog/catalog_meta.json`, rendery `U09CAT.cs`. Szczegóły: `docs/REPORTING_STANDARD.md`.

## Production Atlas (od U09 CP030, obowiązkowe dla Claude Code i Codexa)
Żywy plan produkcji: `docs/production/` (roadmap.json = definicje i zależności, state.json = status/CP/commity/dowody, decisions.json, issues.json; widok Production_Graph.html i STATUS.md). Narzędzie: `python tools/production/graph.py` (check, ready --owner CLA|COD, blocked, set, evidence, block, add, render); skill `ds-roadmap-execution`.
- Każdy CP: wybierz 1–3 węzły gotowe w swoim zakresie, ustal odbiór, wykonaj, zbierz dowody, `set`/`evidence`, `check` (0 ERROR) i `render` przed commitem raportu.
- Numeracja CP jest niezależna od ID węzłów. TECH_PASS ≠ ACCEPT_ART; ACCEPT_ART tylko z `--decision` właściciela.
- Codex aktualizuje węzły COD w swoim klonie; przy integracji state.json łączy się per węzeł, wygrywa właściciel węzła. Konflikt z zatwierdzoną decyzją = węzeł z otwartą decyzją, produkcja trwa.

## Trzech agentów · zakładki raportów w Mr. Mak (od U09 CP031, GD-2026-12-15-003-A, obowiązkowe dla Claude Code, Codexa i Groka/Cursora)
- Role: Claude = Core Engineering, Gameplay & World, integracja `main`; Codex = Character & Graphics Factory (`DS_CF_U09`); Grok/Cursor = Audio & Support Factory (`DS_OPS_CLEANUP`). Workspace, własność plików (`docs/ops/path_ownership.json`), izolacja MCP, blokady GPU/Meshy/Mirli i kolejka integracji: `docs/ops/AGENT_WORKSPACES.md`.
- Pasek karty projektu jest stały: Przegląd projektu · CLAUDE · CODEX · GROK · PRODUCTION · GDD · DECISIONS · BACKLOG · ARCHIWUM. Publikacja raportu nie tworzy zakładki; checkpoint trafia do zakładki agenta (najnowszy + historia), starsze raporty sprintów do ARCHIWUM.
- Każdy agent publikuje raport po znaczącym checkpoincie i na koniec każdej sesji wg `docs/ops/AGENT_REPORT_CONTRACT.md` (skill `ds-agent-reporting`, narzędzie `tools/mrmak_agents.py`). Nie edytuj ręcznie `workspace/workspace.json` ani pliku EXE Mr. Mak.

## LATEST ONLY (od U09 CP023, obowiązkowe dla Claude Code i Codexa; od CP025 dotyczy panelu projektu, biblioteki i statusów)
Mr. Mak, REPORT.html, LATEST.md/LATEST.json i galeria pokazują tylko stan bieżący: jeden raport sprintu, zastępowany w całości przy każdej publikacji. Na górze „Co nowego” z `reports/<Uxx>/intel/latest.json` (checkpoint, data, wykonane prace, nowe materiały, naprawy, nowe problemy, decyzje właściciela, koszt checkpointu, następne zadania), potem „Aktualny stan projektu”. Każdy asset raz, w najnowszej wersji; nowe media mają pole `cp`; zastąpione wersje wpisuj do `intel/media_policy.json` albo `status` w `media.json`. BEFORE/AFTER tylko dla zmian bieżącego checkpointu. Historia wyłącznie na GitHubie (checkpoints/, Releases). Szczegóły: `docs/REPORTING_STANDARD.md`.

## Studio · jeden katalog projektu (od U09 CP059, decyzja właściciela 18.12.2026, obowiązkowe dla wszystkich agentów)
- Wszystkie workspace, archiwa i kopie są wewnątrz `DUNGEON_SOVEREIGN`; nie twórz katalogów projektu obok niego.
  - Worktree i klony: `.worktrees/` (Codex `DS_CF_U09`, Grok `DS_AUDIO_FACTORY` i `DS_OPS_CLEANUP`, integracja `DS_INTEGRATION`).
  - Organizacja: `STUDIO/` (działy, kontrakty, backlogi, QA, archiwum Legacy, kopie, handoffy). Opis: `STUDIO/README.md`.
  - Wspólne blokady: `.local/shared/`.
- Claude jest Technical Directorem i ma działy-subagenty w `.claude/agents/`: `studio-3d-art`, `studio-animation`, `studio-gameplay`. Działy nie commitują. Koordynacja: `python tools/ops/studio_lock.py` (blokady Unity i Blendera, rezerwacje plików).
- Na początku i końcu sesji: `python tools/ops/workspace_guard.py check` oraz `snapshot`. Nigdy `git worktree prune`, `git gc --prune` ani usuwanie gałęzi bez kopii zdalnej. Ścieżki narzędzi: `tools/ops/studio_paths.py`.

# Standard raportowania · Production Intelligence & Game Director Reporting

Obowiązuje od U09 (decyzja właściciela z 09.12.2026), na stałe, dla Claude Code i Codexa. Raport służy właścicielowi i niezależnemu Game Directorowi: musi pokazać rzeczywisty stan projektu na dowodach. Nie może być opisem sukcesu.

## Zasady
- **Dowody zamiast deklaracji.** Każde stwierdzenie wskazuje plik, ujęcie, log, test lub commit.
- **Brak danych:**
  - `NOT AVAILABLE` — danych nie ma;
  - `NOT RUN` — pomiaru lub testu nie wykonano;
  - `ESTIMATE` — szacunek, zawsze z metodą.
  Nie zgaduj liczb. Nie podawaj procentów ukończenia gry.
- **Statusy wymagań:** COMPLETE, PARTIAL, IN PROGRESS, NOT STARTED, BLOCKED, FAILED, TECHNICAL PLACEHOLDER, ART REVIEW REQUIRED, ACCEPT_TECH, ACCEPT_ART.
  - ACCEPT_ART nadaje wyłącznie właściciel.
  - ACCEPT_TECH wykonawca może nadać tylko jako ocenę techniczną i musi ją tak opisać.
- **Dojrzałość obszaru (0–6):**
  - 0 NOT STARTED;
  - 1 DESIGN ONLY;
  - 2 PROTOTYPE;
  - 3 FUNCTIONAL FOUNDATION;
  - 4 INTEGRATED SYSTEM;
  - 5 PRODUCTION READY;
  - 6 FINAL POLISH / OWNER ACCEPTED.
- **Odbiór artystyczny i rozgrywka są oceniane osobno od testów technicznych.** Głosy akceptuje człowiek po odsłuchu, nigdy same metryki.
- **Nieudane próby bieżącego checkpointu są w raporcie** (`media/failed_attempts`); wcześniejsze zostają w historii GitHub. Porównania przed/po robimy tą samą kamerą.
- **Koszty w PLN, osobno:**
  - hipotetyczna wartość tokenów;
  - faktyczny dodatkowy koszt API;
  - wartość kumulatywna.
  Zasady COST_TRACKING są w AGENTS.md.
- **Prywatność.** Żadnych ścieżek lokalnych, adresów e-mail ani loginów. Materiały o nieustalonych prawach tylko lokalnie. Generator zamienia ścieżki profilu na `<LOCAL>`, a export-review odrzuca paczkę z danymi prywatnymi.

## LATEST ONLY · jeden aktualny raport (od U09 CP023, obowiązkowe)
Decyzja GD z 10.12.2026. Mr. Mak, `REPORT.html`, `LATEST.md`, `LATEST.json` i galeria w repozytorium raportów pokazują **wyłącznie stan bieżący**. Historia checkpointów zostaje w repozytorium raportów (`checkpoints/<Uxx>/CPnnn/`, Releases, historia Git). Nie usuwamy historii Git, źródłowych modeli, danych kosztowych ani archiwalnych dowodów produkcji.
- **Jeden raport sprintu w Mr. Mak.** `publish-workspace.py` zastępuje kartę w całości (folder i kroki). Nic z poprzednich publikacji nie zostaje.
- **Pierwsza zakładka „Co nowego”** (`00_WHATS_NEW.md`, pierwsza sekcja `LATEST.md`), z danych `reports/<Uxx>/intel/latest.json`:
  - numer checkpointu, data i godzina aktualizacji;
  - co wykonano od poprzedniego checkpointu;
  - nowe modele, grafiki i nagrania (media z `"cp": "<CPnnn>"`);
  - naprawione błędy, nowo wykryte problemy, regresje i odrzucone próby;
  - decyzje właściciela;
  - koszt ostatniego checkpointu (liczony automatycznie z `reports/<Uxx>/data/checkpoints.json`);
  - następne zadania.
- **Druga zakładka „Aktualny stan projektu”:** aktualne wersje postaci, środowisk, wyposażenia i animacji, otwarte zadania, wyniki testów, roadmapa, koszty kumulatywne.
- **Każdy asset raz, w najnowszej wersji.** Generator pomija:
  - folder `X`, gdy istnieje `X_v2` (i starsze `X_vN`);
  - wzorce z `intel/media_policy.json` (zarchiwizowane modele, zastąpione wersje);
  - wpisy `media.json` ze `"status": "superseded" | "rejected" | "legacy" | "archived"`;
  - porównania BEFORE/AFTER i nieudane próby z wcześniejszych checkpointów.
  Lista pominiętych materiałów z powodem trafia do `data/media_legacy.json`.
- **Każdy nowy wpis w `media.json`** ma pole `cp`. Porównanie BEFORE/AFTER pokazuje tę samą pozę, kamerę, światło i porównywalną skalę. Pokazujemy także przypadki nieudane i regresje bieżącego checkpointu.
- **Statusy muszą być aktualne:** problem rozwiązany nie może figurować jako otwarte zadanie, odrzucony model nie może wyglądać na aktualny. Listy `summary.json` opisują stan bieżący, a nie historię.
- **Bramki QA:** metryka poprawiona kosztem innej (np. korona kosztem twarzy) to regresja, a nie sukces. Każda bramka raportuje wszystkie mierzone strefy razem z wynikiem BEFORE/AFTER.
- **Widoczność repozytorium raportów** wynika z decyzji właściciela zapisanej w `tools/reports_repo.json` (od 10.12.2026: PUBLIC). Agent jej nie zmienia. Nie publikujemy surowych komercyjnych assetów, sekretów ani danych prywatnych.

## Jeden mechanizm dla obu agentów
`python tools/report_intel.py <Uxx>` (opcja `--no-media` daje szybki podgląd danych). `--all` (= `--publish --zip`) z tych samych danych dodatkowo aktualizuje zakładkę sprintu i kartę z 22 sekcjami w Mr. Mak (LATEST ONLY: „Co nowego”, „Aktualny stan projektu”, …) (`tools/publish-workspace.py`), tworzy i weryfikuje `exports/review/DUNGEON_SOVEREIGN_<Uxx>_REVIEW.zip` (`tools/export-review.py`). Zawsze aktualizuje też statystyki kumulatywne w `reports/history/cumulative/`. Etap raportu: `report_stage` w `intel/summary.json` albo `--stage` (np. `INTERIM / IN PROGRESS`), widoczny w banerze, tytule karty i danych.

**Interfejs REPORT.html:**
- tabele z wyborem kolumn, rozwijaniem wierszy, filtrem, sortowaniem i stronicowaniem (bez zagnieżdżonego przewijania);
- galeria z filtrami kategorii i powiększaniem;
- karty „Oceń” (ACCEPT / REVISE / REJECT / MIX, ocena 1–5, uwagi) przy obrazach, filmach, nagraniach i planszach lokacji, decyzje dla całych kategorii, wybór wariantów w pytaniach GD;
- panel „Decyzje i oceny” zapisuje stan w przeglądarce i eksportuje JSON (kopiuj do rozmowy / pobierz). Import do `docs/DECISIONS.md` wykonuje agent po potwierdzeniu właściciela.

**Dane automatyczne:**
- art/manifest.json;
- git (commity sprintu, statystyki kodu);
- `reports/costs/token_costs.json`;
- `reports/*/data/gpu_jobs.jsonl`;
- `reports/<S>/data/`:
  - test-unity.json, tests_raw_*.json;
  - perf*.json, build*.json;
  - mesh_queue_*.jsonl;
  - unity_inventory.json: karty techniczne prefabów i ich sceny, z `tools/unity/u09/U09Inventory.cs`;
- ujęcia z `reports/<S>/unity/` i arkusze z `reports/<S>/review/`.

**Dane ręczne** (`reports/<S>/intel/*.json`, jedno źródło prawdy dla tego, czego nie da się zmierzyć):
- summary (w tym answers dla GD);
- requirements, project_status;
- risks, roadmap, decisions;
- gd_questions, next_sprint;
- tech, qa, production;
- characters, animations, voices, gameplay;
- lore, comparisons, equipment, performance, media.

**Wynik:** `reports/<S>/package/` (gitignorowany, odtwarzalny) oraz migawka historyczna `reports/history/<S>.json` (w repo), na której opierają się porównania między sprintami.

Przy zamknięciu sprintu `python tools/publish-workspace.py --finalize <S>` uruchamia export-review. Ten pakuje `reports/<S>/package/` do `exports/review/DUNGEON_SOVEREIGN_<S>_REVIEW.zip` z manifestem SHA-256 i weryfikuje archiwum.

## Wymagana zawartość (25 sekcji briefu U09)

| Sekcja | Zawartość | Źródło |
|---|---|---|
| 1 | Executive Summary: cel, stan przed i po, osiągnięcia, niepowodzenia, regresje, niewykonane, decyzje | intel/summary |
| 2 | Tabela śledzenia wymagań: ID, cel, zakres, priorytet, status, prace, pliki, commity, dowody, testy, ograniczenia, pozostało, zależności | intel/requirements + git |
| 3 | Globalny stan projektu, około 42 obszarów, skala 0–6, historia dojrzałości | intel/project_status + history |
| 4 | Zgodność z wizją gry (GDD) | summary.vision_alignment |
| 5 | Raport produkcji grafiki: karty assetów, kategorie, etapy | manifest + inwentarz Unity |
| 6 | Materiały wizualne: widoki assetu, widoki środowiska, plansze GD (referencja, assety 3D, Unity), nieudane próby, przed/po | media/, comparisons |
| 7 | Atlas postaci | intel/characters |
| 8 | Świat, frakcje, lore: zatwierdzone osobno od propozycji; legendy nie są czwartą frakcją | intel/lore |
| 9 | Animacje z rzeczywistymi wideo; diagnostyka HumanMale i rigu DS | intel/animations + media/videos |
| 10 | Audio: metryki dubbingu, próbki MP3, status odsłuchu | intel/voices + media/audio |
| 11 | Rozgrywka: co działa i jak to uruchomić, wideo Play Mode i z buildu | intel/gameplay |
| 12 | Wydajność: scenariusze pusta / 5 / 5+moby / 40 / więcej animacji / FX / cały loch, z metrykami | intel/performance + data/perf*.json |
| 13 | Analityka GPU i RAM na każde zadanie | gpu_jobs.jsonl, kolejki |
| 14 | Koszty: weryfikacja bazy U08 = 1 146,26 PLN, wykresy | token_costs.json |
| 15 | Kod i dług techniczny | git + intel/tech |
| 16 | QA: EditMode, PlayMode, standalone, surowe wyniki | test-unity.json + tests/ |
| 17 | Rejestr ryzyk | intel/risks |
| 18 | Roadmapa i mapa zależności | intel/roadmap |
| 19 | Rejestr decyzji | intel/decisions + docs/DECISIONS.md |
| 20 | Pytania do Game Directora: warianty, wpływ, rekomendacja, skutek odłożenia | intel/gd_questions |
| 21 | Propozycja następnego sprintu | intel/next_sprint |
| 22 | REPORT.html: 21 zakładek, filtrowanie i sortowanie, wykresy SVG, lightbox, odtwarzacze, ścieżki względne, działa offline | generator |
| 23 | ZIP: pliki 00–13 *.md, HANDOFF.md, REPORT.html, data/, media/, tests/, documentation/, PACKAGE_MANIFEST.json | generator + export-review |
| 24 | Automatyzacja: jeden generator, odtwarzalność, migawki historyczne | ten dokument |
| 25 | Odpowiedzi na pytania końcowe GD | summary.director_answers |

## Media
Ujęcia trafiają do paczki jako WebP o szerokości do 1600 px. Źródłowe PNG zostają w `reports/<S>/unity` (gitignorowane).

**Plansze porównawcze** (`media/comparisons/<GD>_comparison.webp`) mają stały układ:
- referencja GD z lewej;
- główne ujęcie Unity z prawej;
- cztery ujęcia Unity w drugim rzędzie;
- arkusze assetów 3D w trzecim rzędzie;
- listy „zgodne” i „brakuje”.

Wideo (MP4 lub WebM) i audio (MP3) wpisujemy w `intel/media.json` (`file`, `cat`, `title`, `note`).

## GitHub Reports · publikacja checkpointu (od U09 CP019)
Kanał przekazania raportów Game Directorowi to repozytorium `Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS` (widoczność według `tools/reports_repo.json`, decyzja właściciela).

**Repozytorium:**
- `README.md`;
- `LATEST.md`: najpierw „Co nowego”, potem sekcje 00–14 stanu aktualnego, z nagłówkiem: commit, testy, spójność, koszty, saldo Meshy, linki;
- `LATEST.json`: stan maszynowy;
- `HANDOFF.md`;
- `checkpoints/<Uxx>/CPnnn/`: MD/JSON/CSV paczki, testy, `GIT_INFO.md`, `VIDEO_COMPANION.json`, `consistency*.json`;
- `galleries/<Uxx>/`: wyłącznie stan aktualny (folder przebudowywany przy każdej publikacji), JPEG 1280 px oraz plansze 6 klatek każdego filmu;
- `costs/` z historią per checkpoint;
- `manifests/`.

**Release `<Uxx>-CPnnn`:**
- `REVIEW.zip` i `REVIEW_VIDEOS.zip`;
- raport nocny HTML;
- filmy kluczowe z `reports/<Uxx>/intel/publish.json`;
- podglądy 480p;
- `SHA256SUMS.txt`.

Pliki powyżej 1,9 GB są dzielone na części.

**Procedura:**
1. Testy: `tools/test-unity.ps1 -Out reports/<Uxx>/data/test-unity.json`.
2. Koszty.
3. Commit produkcyjny.
4. `report_intel <Uxx> --all`. Paczka zapisuje `git.production_commit`, GIT_INFO podaje ten sam commit. Kontrola archiwów (`consistency_check.check_package`) sprawdza:
   - testy nowsze niż ostatnia zmiana C#;
   - ten sam commit w manifeście i w ZIP;
   - VIDEO_COMPANION = zawartość REVIEW_VIDEOS.zip (lista i SHA-256);
   - odnośniki w MD.
5. Commit danych raportu.
6. `publish_review.py <Uxx> CPnnn` albo `report_intel <Uxx> --all --github CPnnn`.

**Zasady `publish_review.py`:**
- Każdy ERROR spójności zatrzymuje publikację; `--force` oznacza wynik w LATEST.
- Skanuje prywatność: ścieżki użytkownika, e-mail, podpisy URL, tokeny, id konta Meshy.
- Odrzuca surowe modele.
- Weryfikuje widoczność PRIVATE oraz SHA plików i rozmiary assetów Release na GitHubie.
- Zapisuje `reports/<Uxx>/data/publish_CPnnn.json`.

Działa tak samo w sesjach Codexa (wymaga `gh auth`, git, ffmpeg, Pillow).

**Kontrola treści (consistency_check):**
- sprzeczności intel ↔ fakty, także w polach opisowych (`state_after`, `director_answers`; zdania „nie rozpoczęte / brak / do zrobienia”);
- sekcje historycznych sprintów w HANDOFF.md (archiwum: `docs/handoff/`).

# Wspólny pion — model pracy v2

## Role (nie są przypisaniem konkretnego klienta do wszystkich zadań)
| Pion | Odpowiedzialny | Wykonawcy |
|---|---|---|
| CLA Gameplay & World / Presentation | Claude, koordynacja main | Claude Code i Cursor PREMIUM |
| COD Character & Graphics | Codex, kontrakt CF | Codex i Cursor PREMIUM po uzgodnieniu przekazania |
| QA | SAVITAR, niezależna ocena | SAVITAR, Cursor AUDIT_ONLY, FCC (wsparcie) |
| WSP | Claude, uzgodnienia z Codexem i Cursorem | wyznaczony pojedynczy wykonawca |
| GD | właściciel | właściciel, Game Director rekomenduje |

Cursor jest niezależnym stanowiskiem, nie osobnym działem art/UI. Gdy Claude jest dostępny równolegle, dzielą rozłączne zadania i zakresy plików. Gdy Claude kończy limit, Cursor może kontynuować przekazane zadanie po uzgodnieniu stanu. Przy dostępności mocnych modeli Cursor może także wykonywać zadania modelowania, animacji, riggingu i tekstur z CF. Codex pozostaje właścicielem kontraktu CF. Nie przejmować jego aktywnych zadań bez przekazania.

## Tryby Cursora
**PREMIUM** — właściciel potwierdził rzeczywiście wybrany model Fable 5.2 High lub GPT-6.3 Astra (albo inny jawnie zatwierdzony mocny model). Dozwolona implementacja, testowanie, Blender, Unity, generowanie tylko w zatwierdzonym budżecie i przy zachowaniu rezerwacji.
**HANDOFF** — przed zmianą modelu/wyczerpaniem limitu: zatrzymaj start nowych prac, zapisz stan, testy, zakres plików, commit roboczy na własnej gałęzi jeśli bezpieczny, blokady, rezerwacje, następny krok. Nie twórz fikcyjnego checkpointu PASS. Jeżeli sesja została przerwana, kolejny mocny model najpierw ustala stan i właściciela blokady; nie zakłada, że cudzy proces zakończył się.
**AUDIT_ONLY** — Grok, niepotwierdzony routing/model lub brak dostępnego premium. Dozwolone wyłącznie odczyty kodu, Git, istniejących logów, raportów, skilli, obrazów i dokumentów. Zapytania MCP tylko read-only i niekolidujące z aktywnym edytorem. Nie uruchamiaj testów/buildów/importów, które zapisują pliki lub zajmują zasoby; nie modyfikuj kodu, skilli, scen, konfiguracji, stanów grafu i rezerwacji; bez commit/push, generacji i wydatków. Raport w rozmowie lub zatwierdzonym odrębnym miejscu audytowym. Każde ustalenie P0–P3 z dowodem. Nie nadaje ACCEPT_ART.

Model wybiera właściciel w kliencie; agent nie udaje, że zna routing lub pozostały limit. Nie zmieniaj planów, kont ani ustawień rozliczeń, nie obchodź limitów. Zalecenie organizacyjne: rozpocznij handoff, gdy użytkownik widzi mały zapas limitu lub planuje zakończenie sesji; nie zakładaj przewidywalnego czasu resetu.

## Planowanie pojedynczej iteracji
1. Odczytaj rzeczywisty HANDOFF i git status/HEAD własnego katalogu oraz odczytowo stan pozostałych (bez zmian). Sprawdź task registry, istniejący session lock i zasoby.
2. Wybierz 1–3 małe odblokowane węzły na checkpoint. Każdy ma jednego wykonawcę i manifest dotykanych folderów/plików w ścieżkach repo. Rezerwuj szeroki zakres, jeżeli pliki Unity generują powiązane GUID/metadane. Nie omijaj zależności.
3. Wykonawcy w różnych katalogach pracują tylko na swoich gałęziach. Wspólny rejestr obejmuje nawet rozłączne klony: konflikt plików pozostaje konfliktem przy merge.
4. Zapisuj kontrakty zdarzeń/danych, wejścia i wyjścia, kryteria odbioru. Producent i konsument mają jawnie rozdzielone pliki. Aktualizacja kontraktu wymaga uzgodnienia.
5. Testy i dowody, handoff i kontrolowana integracja. Zwolnij wyłącznie własne rezerwacje po zapisaniu stanu. Integrację main prowadzi Claude. Przy kontynuacji niedokończonego zadania wykonawca przyjmuje dokładny commit i zakres; nie powtarza pracy.
6. Zaktualizuj raport oraz stan węzłów. Nie utożsamiaj TECH_PASS i ACCEPT_ART. Akceptacja artystyczna należy wyłącznie do właściciela.

## Współdzielone zasoby
- Main Claude: `DUNGEON_SOVEREIGN`; Codex: `DS_CF_U09`; proponowany Cursor: `DS_CURSOR_U09`. Oddzielne Unity Library i cache; nie kopiować ich.
- Globalne ProjectSettings / URP / QualitySettings i kanoniczny graf: pojedynczy właściciel integracji na main.
- GPU przez istniejący wspólny `gpu_guard.heavy_job`; zweryfikuj, że faktycznie blokuje wszystkie trzy środowiska. Jeśli nie, nie wykonuj równoległych ciężkich zadań do uzgodnienia poprawki.
- Blender MCP może prowadzić do tego samego procesu/portu. Przed zapisem potwierdź konkretną instancję/scenę i brak cudzej aktywnej pracy. Nie zakładaj izolacji tylko dlatego, że Cursor ma własny klon.
- Unity MCP: sprawdź ścieżkę projektu i instancję edytora przed każdym działaniem zapisowym. Jeśli MCP prowadzi do głównego projektu, Cursor nie używa go do zapisu.
- Meshy: ten sam budżet; przed generacją wspólny ledger, saldo, rezerwacja Task ID, autoryzacja kosztu; brak zakupu kredytów. Uzgodnić trzeci dziennik z istniejącym schematem, nie zakładać aktualnego salda.
- Nie kopiuj tokenów/API keys, nie publikuj lokalnych prywatnych źródeł. Nie modyfikuj innych aktywnych sesji.

## Raporty
Zachować dotychczasowe CP Claude i Codex; Cursor proponowane `U09-CUR-CPnnn` (numer ustalić na podstawie stanu). Nie resetować liczników. Osobny wskaźnik `CURSOR_LATEST.md` po uzgodnieniu z istniejącym publisherem; nie nadpisuj `LATEST.md` ani `CODEX_LATEST.md`. Audit Cursor oznaczyć jako AUDIT, nie checkpoint produkcyjny. Raport musi zawierać agent, rzeczywisty model jeśli potwierdzony, węzły, commit, testy, materiał 1×, Meshy, koszt faktyczny vs hipotetyczny, regresje, blokady i następne kroki. Jeden checkpoint = jedna aktualna zakładka; archiwalne materiały w wydaniach wg istniejącego standardu.

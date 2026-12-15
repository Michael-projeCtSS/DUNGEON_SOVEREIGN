# Production graph · źródło prawdy planu produkcji

Role z GD-2026-12-15-002 REV.2 opisuje `TEAM_ROLES_GD002.md`. Ten checkpoint nie zmienia `state.json`, statusów ani identyfikatorów węzłów. Kod właściciela `SUP` (Grok/Cursor, Audio & Support Factory) jest w schemacie od U09 CP031; pierwszy węzeł SUP: AUD-08 (partia SFX wg `contracts/AUDIO_EVENTS_CONTRACT.md`).

Wdrożone w U09 CP030 na podstawie Production Atlas v1 (Game Director, 15.12.2026) i decyzji właściciela PD-001.
Roadmapa jest żywym planem. Zatwierdzone decyzje z `docs/DECISIONS.md` i GDD mają pierwszeństwo. Węzeł sprzeczny z decyzją
dostaje wpis w `decisions.json` (status OPEN) i nie blokuje pozostałej produkcji.

| Plik | Zawartość | Kto zmienia |
|---|---|---|
| `roadmap.json` | definicja: węzły, faza, właściciel (CLA/COD/QA/GD/WSP), zależności, rezultat, bramka odbioru | agent przez `graph.py add` + uzasadnienie w HANDOFF; zmiany zakresu za zgodą właściciela |
| `state.json` | status, wykonawca, checkpointy, commity, dowody, blokady | wykonawca węzła przez `graph.py set/evidence/block` |
| `decisions.json` | decyzje właściciela powiązane z węzłami (APPROVED / OPEN / CONSTRAINT) | agent zapisuje pytanie; status zmienia tylko decyzja właściciela |
| `issues.json` | problemy P0–P3 z węzłem i źródłem | każdy agent / QA |
| `Production_Graph.html`, `STATUS.md` | widoki generowane (`graph.py render`) | nie edytować ręcznie |

Identyfikatory węzłów (np. `UI-01`) są niezależne od checkpointów (`U09-CP030`, `U09-CF-CP004`). Jeden checkpoint może
zamknąć kilka małych węzłów, jeden węzeł może trwać kilka checkpointów. Historyczna numeracja CP pozostaje bez zmian.

## Cykl checkpointu (Claude i Codex)
1. `python tools/production/graph.py mine --agent claude` oraz `ready --owner CLA` (Codex: `--agent codex`, `--owner COD`).
2. Wybierz 1–3 gotowe węzły, `set <ID> ACTIVE --cp <CP> --assignee <agent>`.
3. Załaduj skille (`ds-roadmap-execution` i specjalistyczne), ustal kryteria odbioru z pola `acceptance`.
4. Implementacja, testy, ocena rzeczywistego wyniku, dowody.
5. Commit produkcyjny → `set <ID> TECH_PASS|PARTIAL --commit <sha>` + `evidence <ID> <ścieżki>` → `check` (0 ERROR) → `render`.
6. Raport (`report_intel.py`, `publish_review.py`), HANDOFF z listą węzłów i `unlocks`.

Statusy: PLANNED, READY, ACTIVE, BLOCKED, PARTIAL, TECH_PASS, ART_REVIEW, ACCEPT_ART, DEFERRED, BASELINE_REPORTED.
Zależność jest spełniona przy TECH_PASS / ART_REVIEW / ACCEPT_ART / BASELINE_REPORTED albo PARTIAL z `contract_ready`
(gotowy kontrakt, nie cała dziedzina). ACCEPT_ART wymaga `--decision` z identyfikatorem decyzji właściciela.

Codex pracuje w klonie `DS_CF_U09`: aktualizuje stan swoich węzłów w swojej gałęzi tym samym narzędziem; przy integracji
`state.json` scala się per węzeł (właściciel węzła wygrywa). Claude nie edytuje stanu węzłów COD poza zapisem odczytu.

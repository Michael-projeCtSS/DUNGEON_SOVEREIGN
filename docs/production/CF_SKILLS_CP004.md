# Atlas v1 • wspólny przegląd skilli

CODEX U09-CF CP004, 15.12.2026. Sprawdzone 8 propozycji względem 22 lokalnych skilli w obu klientach i roboczej gałęzi Claude’a. Nie instalujemy drugiego zestawu.

| Propozycja | Wspólne miejsce |
|---|---|
| ds-roadmap-execution | Integracja stanu per węzeł u Claude’a |
| ds-content-contracts | Katalog ID i wersji. Przykład CF_PORTRAIT_CP004 |
| ds-character-integration-gate | Wspólna bramka gry, po CF-03 |
| ds-living-portraits | Możliwości modelu i jawny fallback. Obsługa widoku po stronie Claude’a |
| ds-render-regression | Standard wspólnych ustawień i ekspozycji |
| ds-voice-events | Zdarzenia po stronie klienta. Brak sterowania ustami tych baz |
| ds-evidence-checkpoint | Wspólny ds-visual-review i generator raportu |
| ds-resource-coordination | ds-session-handoff oraz współdzielone blokady i rejestr |

Do scalenia wyłącznie końcowy akapit „Character Factory regression” w skills/ds-visual-review/SKILL.md. Zachować równoległy wpis Claude’a o dowodach. Po scaleniu uruchomić python tools/sync-skills.py. W klonie Codexa obie kopie zsynchronizowano. Nie zmieniano globalnych skilli ani narzędzi innych autorów. SAVITAR ocenia wynik niezależnie.
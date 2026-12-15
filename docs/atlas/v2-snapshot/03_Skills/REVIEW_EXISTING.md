# Skill Pack — propozycja integracji, nie instalacja

W drzewie `main` odnaleziono 22 nazwane skille z powtórzonymi katalogami `.agents/skills` i `.claude/skills`. To **inwentaryzacja repozytorium**, nie pełny audyt instalacji lokalnej. Odczytano treść `game-ui-workflow`, `ds-session-handoff`, `3d-production-routing`; reszta wymaga porównania przed zmianami. Nie twierdzimy, że dwa katalogi są bajtowo identyczne.

## Zasada
Odczytaj rzeczywiste lokalne skille i dostępny raport niezależnego audytu FCC/Cursor Grok. Nie blokuj produkcji, jeśli raport jeszcze nie istnieje. Porównaj pliki, hash i triggery. Przyjmij jeden zatwierdzony kanoniczny zestaw (propozycja `.agents/skills`) i synchronizuj do `.claude/skills` zgodnie z mechanizmem istniejącym w repo. Nie zmieniaj globalnych `~/.claude` ani `~/.codex`. Nie instaluj blind-copy, symlinków ani pluginów automatycznie. Jeśli skill już istnieje, przygotuj diff/merge zamiast dublowania. Codex dostaje zatwierdzone zmiany poprzez własny handoff, nie przez modyfikację jego aktywnego klonu.

## Propozycje zmian istniejących skilli

| Skill | Zmiana | Uzasadnienie |
|---|---|---|
| `game-ui-workflow` | Dodać link do ds-living-portraits, zasady reverse-MMORPG, ograniczenia wiedzy gracza i pojedynczy HUD. | Aktualny skill już opisuje komponenty, 9-slice, RenderTexture i input; zachować jego dobrą treść. |
| `ds-session-handoff` | Odsyłacz do ds-roadmap-execution i ds-resource-coordination; zweryfikować guard między klonami. | Nie zastępować istniejących poleceń, raportów i zasad blokad. |
| `3d-production-routing` | Dodać odsyłacze do portrait, voice i integration gate; nie dublować ogólnych workflow. | Kierować według rezultatu i dostępności narzędzi. |
| `ds-visual-review` / `gameplay-visual-review` | Po lekturze obu odróżnić wizualny odbiór od regresji technicznej, podpiąć ds-render-regression. | Nie tworzyć dwóch identycznych checklist. |
| `ds-godot-test` | Sprawdzić, czy oznaczony jako legacy; nie aktywować na Unity. | Archiwum Godot nie jest bieżącym silnikiem. |
| `ds-mmo-simulation` | Po lekturze uzupełnić o kontrakty stable ID, widoczność i idempotencję, odesłać do ds-content-contracts. | Unikać nowego konkurencyjnego systemu instrukcji. |
| `game-audio-workflow` / `ds-zero-budget-audio` | Dodać odsyłacz do voice event director; zachować licencje i zero-budget. | Głosy zależą od realnych zdarzeń. |
| `plan` / `feature-handoff` | Zintegrować identyfikatory DAG i checkpoint; nie powielać planera. | Ograniczyć kontekst i powtarzanie pracy. |

## Odbiór pakietu
Właściciel zatwierdza listę, Claude przygotowuje diff i test czy oba agenty widzą właściwe skille, Codex weryfikuje je w swoim kontekście po bezpiecznej synchronizacji. Sprawdź, czy nazwa folderu = frontmatter name, krótkie description i brak sekretów. Uruchom po jednym read-only zadaniu aktywującym każdy nowy skill. Nie zmieniaj hooków, uprawnień ani narzędzi automatycznie.

## V2
Dwa dodatkowe kandydaty: `ds-agent-mode-handoff` i `ds-readonly-audit`. Przejrzeć istniejące `ds-session-handoff`, `ds-resource-coordination` i skille Cursor, aby nie dublować triggerów. Jeden koordynator wdraża zaakceptowane zmiany projektowe; Cursor i Codex przekazują propozycje, pobierają zsynchronizowane wersje przy bezpiecznym handoff. Nie modyfikuj globalnych rules ani MCP. Użyj natywnego mechanizmu projektowego klienta Cursor po weryfikacji, nie zakładaj automatycznego wykrycia SKILL.md.

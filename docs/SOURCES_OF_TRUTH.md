# Jedno źródło prawdy na obszar

Stan na OPS-CLEANUP-001. Decyzje właściciela w `docs/DECISIONS.md` są ważniejsze niż ten indeks. Historyczne checkpointy w `reports/` zostają.

| Obszar | Kanoniczny plik | Nie używać jako stanu bieżącego |
|---|---|---|
| Wizja i decyzje | `docs/GDD.md`, `docs/DECISIONS.md` | streszczenia w raportach sprintów |
| Graf produkcji | `docs/production/roadmap.json` + `state.json` | `docs/atlas/v2-snapshot/` (112 węzłów, bez COM-11 i SIM-10) |
| Role agentów | `docs/AGENT_COORDINATION.md` (tabela z 15.12.2026 na górze) | sam Atlas v2, sam podział z 14.12 |
| Skille | `skills/` | ręczne edycje `.agents/skills` albo `.claude/skills` |
| Reguły Cursora | `.cursor/rules`, `.cursor/commands` | brak katalogu `.cursor` w starym `main` sprzed tej gałęzi |
| Raport bieżący Claude | `reports/U09/intel/latest.json` | starsze zakładki jako historia |
| Raport Codexa | klon `DS_CF_U09`, `HANDOFF.md` i `docs/production/CODEX_*.json` tam, po integracji | nie nadpisywać z tej gałęzi |
| Blokada sesji | `.local/session.lock` w danym drzewie | zdania w historycznym HANDOFF |
| Blokada GPU | `tools/local_ai/gpu_guard.py` | skrót „tylko .local” w starszym akapicie koordynacji |
| Meshy | oba `meshy_ledger.jsonl` plus świeży `get_balance` | liczba 362 z 14.12.2026 |
| Gra | `Unity/DUNGEON SOVEREIGN` | prototyp Godota w korzeniu (`project.godot`) |
| Audio warsztatowe | `audio/factory/` | gitignorowane `Audio/Music/Local` i `Audio/Voice/Local` (zostają na miejscu) |

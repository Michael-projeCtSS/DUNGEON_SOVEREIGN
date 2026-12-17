---
name: ds-roadmap-execution
description: Pick and execute dependency-ready Dungeon Sovereign roadmap nodes, map them to checkpoints and record status, commits and evidence in docs/production via tools/production/graph.py.
---
# ds-roadmap-execution

Source of truth: `docs/production/` (roadmap.json definition, state.json execution, decisions.json, issues.json; read README.md once). Session start and locks stay in `ds-session-handoff`.

1. `python tools/production/graph.py mine --agent <claude|codex>` and `ready --owner <CLA|COD>`; `show <ID>` for one node (no need to open the whole JSON).
2. Choose 1–3 ready nodes of your own scope. PLANNED is not READY; a dependency counts only as TECH_PASS / ART_REVIEW / ACCEPT_ART / BASELINE_REPORTED or PARTIAL with `contract_ready`. Owner directives may order work ahead of the graph: record that in the node note.
3. `set <ID> ACTIVE --cp U09-CPnnn --assignee <agent>`. Node IDs never replace checkpoint IDs. Split an oversized node with `add` (new ID, deps) instead of silently reducing scope.
4. Acceptance = the node's `acceptance` field plus the owner's current directive. Implement, test (`ds-unity-test`), capture native evidence (`ds-visual-review`).
5. After the production commit: `set <ID> TECH_PASS|PARTIAL --commit <sha> --note "..."`, `evidence <ID> <paths>`, `block <ID> "reason"` for real blockers, `check` (must print 0 ERROR), `render`. Report `unlocks <ID>` in HANDOFF.
6. Conflicts with docs/DECISIONS.md or GDD: add an OPEN entry to decisions.json for that node and continue other work. Only the owner sets ACCEPT_ART (`--decision <id>` required).
7. Codex edits state of COD nodes in its clone; never edit another agent's node state or worktree.

Character/model nodes (CHR-*, CF-*): run the canonical registry gate first (`python tools/production/canon.py gate <CHAR> --agent CLA|COD`, then `reserve`); see ds-character-integration-gate. A node never picks an ARCHIVE_ONLY / PURGE_CANDIDATE / LEGACY_REFERENCE_ONLY model as its source.

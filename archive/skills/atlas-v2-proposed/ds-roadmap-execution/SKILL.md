---
name: ds-roadmap-execution
description: Select and execute dependency-ready Dungeon Sovereign roadmap nodes, map them to checkpoints, and maintain evidence without duplicating session-handoff.
---

# ds-roadmap-execution

1. Read AGENTS.md, HANDOFF.md, docs/AGENT_COORDINATION.md and the approved roadmap JSON. If the atlas is not approved, treat it as proposals; do not make it the source of truth.
2. Check local and remote Git, agent ownership and locks using the existing ds-session-handoff skill. Never acquire or release a lock owned by someone else.
3. Select 1–3 nodes with demonstrably satisfied dependencies and owned by this agent. Mark missing contracts BLOCKED, including evidence. Do not equate PLAN with READY.
4. Map node IDs to the real next checkpoint ID; roadmap IDs are stable and never replace U09-CP / U09-CF IDs. Split oversized nodes. Declare touched folders, expected result and rollback.
5. Implement, run the relevant existing test skills and collect real native evidence. Stop dependent work on P0; independent ready work may continue.
6. Record node state, commit, evidence paths, test environment, open limitations, and next unblocked nodes. Publish via existing reporting workflow.
7. For changes to scope or dependencies, propose a patch and validate graph acyclicity. Only owner sets ACCEPT_ART.

**Acceptance:** no cycles, no silently skipped dependency, no fake tests or premature close. One checkpoint may complete multiple small nodes, or one node may span multiple checkpoints.
**Tooling:** local Git, existing session.py, existing report scripts; inspect exact commands and paths. No new network spending.

**V2 execution:** Read `ds-agent-mode-handoff`. Cursor premium can take a CLA node or explicitly delegated COD node with a single write claim. Cursor Grok/unknown uses `ds-readonly-audit` only. Claude/main owns shared integration; confirm actual model and tools, never override another agent's lock.

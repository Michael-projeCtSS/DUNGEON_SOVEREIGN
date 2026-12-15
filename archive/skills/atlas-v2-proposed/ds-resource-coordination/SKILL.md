---
name: ds-resource-coordination
description: Enforce safe cross-agent GPU and Meshy budgets, read-only diagnostics and reproducible local resources in Dungeon Sovereign.
---

# ds-resource-coordination

1. Read docs/AGENT_COORDINATION.md and current HANDOFF. Locate actual guard implementation and all applicable agent ledgers; verify ownership, paths and whether the lock is machine-wide.
2. Before heavy GPU work, acquire through existing gpu_guard.heavy_job; do not manually delete another process's lock. If blocked, select CPU/read-only tasks or mark BLOCKED.
3. Before any Meshy generation, verify live balance, all applicable agent ledgers, reservations, task ID, estimated spend and owner authorization. No automatic purchases, no unbounded retry.
4. Record reservation, actual cost and outcome in the existing ledger schema; reconcile unknown charges before retrying. Do not equate API estimates to actual billed cost.
5. Keep tokens, OAuth, private source assets and credentials out of reports and git. Audit agent may read approved public/local project evidence but must not mutate.
6. Report blocked resources accurately. Never claim access to MCP from configuration alone; prove with read-only call when safe.

**Acceptance:** no unauthorized spend, double reservation or lost lock; exact source and time of verified balances; privacy preserved.
**Tools:** existing gpu_guard, session.py, ledger, Meshy read-only balance; no new dependencies.

**V2 execution:** Read `ds-agent-mode-handoff`. Cursor premium can take a CLA node or explicitly delegated COD node with a single write claim. Cursor Grok/unknown uses `ds-readonly-audit` only. Claude/main owns shared integration; confirm actual model and tools, never override another agent's lock.

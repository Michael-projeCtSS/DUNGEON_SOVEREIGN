---
name: ds-session-handoff
description: Start or end an agent session; maintain a shared handoff and prevent concurrent work.
---
# ds-session-handoff

Read AGENTS.md and HANDOFF.md. Acquire the local lock with tools/session.py; inspect Git. On exit update handoff, backlog, decisions and report, release only own lock. Never start another CLI.

Before closing a session or sprint run `python tools/cost_tracking/cost_report.py --current <sprint>` and put the hypothetical API value of tokens (PLN, NBP rate), the actual additional API charges and the cumulative project value into HANDOFF.md and the report. Heavy GPU work only through `tools/local_ai/gpu_guard.heavy_job` (one job at a time, logged to reports/<sprint>/data/gpu_jobs.jsonl).

Shared resources (Claude, Codex and Grok/Cursor on one machine; workspaces in `docs/ops/AGENT_WORKSPACES.md`): read `docs/AGENT_COORDINATION.md`. GPU lock is shared across clones (`../.ds_shared/gpu_heavy.lock` + local locks) – if busy, pick CPU/read-only work or mark the node BLOCKED; never delete another agent's lock. Meshy: before any generation run read-only `get_balance`, read both ledgers (`reports/U09/data/meshy/meshy_ledger.jsonl` here, `reports/U09-CF/data/meshy/meshy_ledger.jsonl` in the Codex clone), write a reservation with reason and task ID, then the actual cost; no purchases, no unbounded retries; record verified balances as `op: balance`. Keep tokens and private paths out of git. Roadmap work: `ds-roadmap-execution`.
<!-- ops-cleanup-001 -->
## Related
Roadmap edits go through `ds-roadmap-execution` and `docs/production`. Team roles after GD-2026-12-15-002 REV.2 are in `docs/AGENT_COORDINATION.md`. `tools/local_ai/gpu_guard.py` already takes both `DUNGEON_SOVEREIGN/.local/shared/gpu_heavy.lock` and each sibling `.local/gpu_heavy.lock`. Never delete another agent's lock. A support task does not write the live main workspace or the Codex clone.

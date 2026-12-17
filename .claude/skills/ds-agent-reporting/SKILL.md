---
name: ds-agent-reporting
description: Publish this agent's Dungeon Sovereign report to its own Mr. Mak tab (CLAUDE, CODEX or GROK) after a significant checkpoint and at the end of every session, following the shared report contract.
---

# Agent report in Mr. Mak

Contract: `docs/ops/AGENT_REPORT_CONTRACT.md` (schema `ds-agent-report/1`). Workspaces and ownership: `docs/ops/AGENT_WORKSPACES.md`.

The project card has a fixed tab bar (Przegląd projektu, CLAUDE, CODEX, GROK, PRODUCTION, GDD, DECISIONS, BACKLOG, ARCHIWUM). A report never adds a tab: it becomes the newest entry of your agent tab, older ones stay in its history and in ARCHIWUM.

1. Write report data only in your own tree:
   - Claude/Codex with `tools/report_intel.py`: fill `intel/latest.json` incl. `branch`, `commits`, `current_task`, `status_tech`, `status_art`, `changed`, `coordination`, then `python tools/report_intel.py <Uxx> --all` (it publishes the tabs).
   - Otherwise (Grok/Cursor, or any agent without a sprint report): `reports/agents/<AGENT>/<ID>/report.json` + media files in the same folder.
2. Content: sprint and checkpoint, date, done tasks, current task and its state, changed game elements, images/renders, gameplay/animation videos at normal speed, audio with a player when relevant, real test results of this version (else NOT RUN), problems, Meshy credits when used, branch and commits, next steps, technical and artistic status. ACCEPT_ART only with the owner's decision.
3. Publish from the main repository's tool (it only reads your tree): `python <main>/tools/mrmak_agents.py publish --agent <AGENT> --who <agent>`; then `python <main>/tools/mrmak_agents.py check` must print OK.
4. Never edit another agent's report folder, the Mr. Mak executable, or `workspace/workspace.json` by hand. The tool serialises writers with `DUNGEON_SOVEREIGN/.local/shared/mrmak_publish.lock` and compare-and-swap; if it reports the lock busy, wait and retry.
5. Keep private data out: no Windows user names or absolute user paths, keys, e-mails, raw Meshy/Mixamo models.

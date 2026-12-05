---
name: ds-session-handoff
description: Start or end an agent session; maintain a shared handoff and prevent concurrent work.
---
# ds-session-handoff

Read AGENTS.md and HANDOFF.md. Acquire the local lock with tools/session.py; inspect Git. On exit update handoff, backlog, decisions and report, release only own lock. Never start another CLI.

# Support and audio factory

Use this when the session is Grok/Cursor under GD-2026-12-15-002 REV.2.

1. Read `docs/AGENT_COORDINATION.md`, `HANDOFF.md` and `docs/ops/OPS-CLEANUP-001/HANDOFF_FOR_CLAUDE.md` if that cleanup checkpoint exists.
2. Stay on an isolated branch. Do not write the live main workspace while Claude's Unity editor is open, and do not write `DS_CF_U09`.
3. Audio files go to `audio/factory/`. Read `ds-zero-budget-audio` and `game-audio-workflow`. Do not download Mirli models again. Do not batch-render until organization work for that session is finished.
4. Do not merge to main. Hand the branch to Claude for review.

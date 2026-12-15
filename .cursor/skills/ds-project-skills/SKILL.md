---
name: ds-project-skills
description: Index of Dungeon Sovereign project skills. Use when choosing a project skill, checking which copy is canonical, or verifying that Cursor can see the library.
---

# Project skill index

Canonical bodies live in `skills/<name>/SKILL.md`. `python tools/sync-skills.py` copies them to `.claude/skills` and `.agents/skills`. Do not edit the mirrors. Do not duplicate the bodies into `.cursor/skills`.

This file exists because Cursor's own skill guide looks for `.cursor/skills/<name>/SKILL.md`. The full procedures are one level up in `skills/`. If a session's catalog lists `.claude/skills` paths, those mirrors are valid only after a clean sync check.

There are 28 project skills. Audio factory work uses `ds-zero-budget-audio` and `game-audio-workflow`. Godot tests use `ds-godot-test` only as a legacy label; new work uses `ds-unity-test`. fal.ai and Higgsfield are not available.

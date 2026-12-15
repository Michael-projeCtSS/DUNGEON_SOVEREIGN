---
name: ds-character-integration-gate
description: Gate Codex character/animation packages into Dungeon Sovereign main - package checklist for Codex, in-game verification and reversible integration for Claude.
---
# ds-character-integration-gate

Codex (package, in its clone): category (UNIQUE_FIXED / CREATURE_VARIANTS / MODULAR_HERO), scale and axes, Avatar/rig, LODs, slots and masks, materials, GUIDs, clip map, licence, commit, known defects, portrait fields from `docs/production/contracts/PORTRAIT_CONTRACT.md`. No global ProjectSettings/URP/Quality edits; request them from Claude. Standards: `docs/CHARACTER_GEOMETRY_STANDARD.md`.

Claude (main): integrate only after the Codex checkpoint and the owner gate required by ART-004; isolated merge/cherry-pick, keep rollback; preserve GUIDs. Verify in the real game, not a T-pose: scale against existing heroes, silhouette, hair/headgear, fingers, jaw/eyes, grip, feet, clipping, root motion at 1×, NavMesh, combat events, portrait, LOD, 5/20/40 heroes. Report regressions; revert only your own integration. TECH_PASS is never ACCEPT_ART.

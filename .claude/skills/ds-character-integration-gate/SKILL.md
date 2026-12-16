---
name: ds-character-integration-gate
description: Gate Codex character/animation packages into Dungeon Sovereign main - package checklist for Codex, in-game verification and reversible integration for Claude.
---
# ds-character-integration-gate

Codex (package, in its clone): category (UNIQUE_FIXED / CREATURE_VARIANTS / MODULAR_HERO), scale and axes, Avatar/rig, LODs, slots and masks, materials, GUIDs, clip map, licence, commit, known defects, portrait fields from `docs/production/contracts/PORTRAIT_CONTRACT.md`. No global ProjectSettings/URP/Quality edits; request them from Claude. Standards: `docs/CHARACTER_GEOMETRY_STANDARD.md`.

Claude (main): integrate only after the Codex checkpoint and the owner gate required by ART-004; isolated merge/cherry-pick, keep rollback; preserve GUIDs. Verify in the real game, not a T-pose: scale against existing heroes, silhouette, hair/headgear, fingers, jaw/eyes, grip, feet, clipping, root motion at 1×, NavMesh, combat events, portrait, LOD, 5/20/40 heroes. Report regressions; revert only your own integration. TECH_PASS is never ACCEPT_ART.

ONE GAME — ONE VISUAL QUALITY STANDARD (owner, 16.12.2026, binding for Claude, Codex and future agents): one level of execution across the game.
- Compare every target model with its category reference in `docs/production/VISUAL_GOLD_STANDARD.md`, under the same light and cameras (`tools/unity/u09/U09CharStudio.cs`).
- Historical generations (U03/U07/U08...) are LEGACY_REFERENCE_ONLY. They never return to the game for convenience: a rig, more clips, separate parts or fewer bugs are not reasons. Reuse ideas only after reconstruction.
- A target model needs:
  - real eyeballs, eyelids (Blink) and a jaw (bone or shapes);
  - separate hair, beard and equipment;
  - PBR skin that is not plastic;
  - clean UV, normals and skinning;
  - readability from the game camera and close up.
- Keep the model statuses distinct: LEGACY_REFERENCE_ONLY / CURRENT_CANDIDATE / RECONSTRUCTION_IN_PROGRESS / TECH_PASS / ART_REVIEW_REQUIRED / REJECTED_ART / ACCEPT_ART (owner only) / INTEGRATED.
- Meshy: check paid tasks (MCP list_tasks/get_task, `docs/production/MESHY_CATALOG.md`) and `.local/meshy` before any new generation. New credits need an order and an approved budget.
- Full rules: `docs/CHARACTER_GEOMETRY_STANDARD.md` § ONE GAME.


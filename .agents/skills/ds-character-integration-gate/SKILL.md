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


ONE CANONICAL PRODUCTION MODEL PER CHARACTER (owner, CP051, binding for Claude, Codex and future agents). The registry is the `characters` section of `reports/catalog/catalog_meta.json` (also the Mr. Mak library), tool `tools/production/canon.py`. Registry statuses: ACTIVE_PRODUCTION (exactly one per character: the model really used in the U09 world) / CURRENT_CANDIDATE / ART_REVIEW_REQUIRED / LEGACY_REFERENCE_ONLY / ARCHIVE_ONLY / PURGE_CANDIDATE.

Pre-work gate, before ANY edit of a character model (face, hair, outfit, rig, skinning, animation set, portrait):
1. Read the registry: `python tools/production/canon.py gate <CHAR> --agent CLA|COD`.
2. Verify the asset ID and GUID it prints against the live `.meta` (the gate flags GUID MISMATCH).
3. Check the latest Character Factory state it prints (Codex clone branch, HEAD, uncommitted work touching the same files, files newer in the clone).
4. Check that no other agent works on the same fix (`docs/production/reservations.json`, latest CODEX/CLAUDE report).
5. Establish the real source model (`auto.source_models`); never start from an ARCHIVE_ONLY, PURGE_CANDIDATE or LEGACY_REFERENCE_ONLY model, and never from an older model when a newer candidate exists.
6. Reserve the scope: `python tools/production/canon.py reserve <CHAR> --agent CLA|COD --scope "..."` (release with `--release`).
7. Only then edit, on an isolated candidate (Claude: Art/Reconstruction + Prefabs/Reconstruction; Codex: its clone).
After the work: add/refresh the candidate entry, `canon.py build` and `canon.py check` (0 ERROR) before the checkpoint commit. A newer model does not become ACTIVE_PRODUCTION by being newer: only owner ACCEPT_ART + integration does.

Legacy Purge (CP052): obsolete assets leave the active Unity tree in verified batches - dependency audit `tools/report/dep_audit.py` + Unity `U09DepClosure` / `U09PurgePlan` (exclusive dependencies only), backup `python tools/ops/legacy_archive.py archive|verify|delete|restore` into `../DS_LEGACY_ARCHIVE/<batch>/` (files + .meta + SHA-256 + reason + successor + RESTORE.md, outside Assets), then `tools/ops/guid_check.py` (no new missing references) and tests. Never delete a model used in the game before an accepted successor is integrated, and never touch uncommitted Codex work.

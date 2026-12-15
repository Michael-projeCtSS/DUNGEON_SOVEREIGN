---
name: ds-character-integration-gate
description: Audit Codex asset packages and integrate accepted character/animation content into Dungeon Sovereign main without overwriting shared settings.
---

# ds-character-integration-gate

1. Read character geometry, equipment, hair/beard standards, coordination docs, package manifest and owner review state. Confirm category UNIQUE_FIXED / CREATURE_VARIANTS / MODULAR_HERO.
2. Codex or explicitly delegated Cursor PREMIUM: produce asset package with scale, axes, rig/Avatar, LODs, slot/masks, material maps, GUID, clip mapping, licensing, commit and known defects. Use existing character-sheet/Blender skills.
3. Check identical baseline and new model in neutral and world lighting; verify silhouette, headgear/hair, fingers, jaw, weapon grip, feet, clipping, skinning, root motion and animation in real speed. Static T-pose is insufficient.
4. Do not modify global ProjectSettings/URP/QualitySettings in Codex or Cursor worktree; request changes from Claude.
5. Claude: only integrate after package checkpoint and owner approval required by coordination docs. Use isolated merge/cherry-pick, retain rollback path. Preserve GUIDs and dependencies.
6. Verify real game 5/20/40, NavMesh, hit/cast events, portraits, LOD, materials and save identity. Report any regression; reject or revert only owned integration.

**Acceptance:** evidence in both package and integrated game, no unauthorized global setting changes, no implied ACCEPT_ART.
**Tools:** Blender, Unity, Git, existing visual-review and animation integration skills. Meshy requires reservation and budget guard.

**V2 execution:** Read `ds-agent-mode-handoff`. Cursor premium can take a CLA node or explicitly delegated COD node with a single write claim. Cursor Grok/unknown uses `ds-readonly-audit` only. Claude/main owns shared integration; confirm actual model and tools, never override another agent's lock.

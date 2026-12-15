---
name: ds-render-regression
description: Diagnose and prevent Dungeon Sovereign world/UI rendering regressions, especially CP029 geometry, normals, occlusion, lighting and AA. Use alongside ds-visual-review.
---

# ds-render-regression

1. Establish exact baseline commit, scene, camera path, resolution, AA, render scale, lighting profile, hardware and frame timing. Never compare different settings as an equal benchmark.
2. Separate geometry z-fighting from temporal aliasing, shadow acne, incorrect normal import, mip/anisotropy, material emission and overlapping VFX. Use geometry audits and frame-by-frame evidence.
3. Inspect CP029 world fix, environment postprocessor, camera near plane and semantic fader before changing them. Fix kit/source assets rather than concealing defects via camera or offsets alone.
4. Keep walkable stairs, bridges, platforms and floors visible. Test traversal both directions and hysteresis near edges. Check new modules in multiple assemblies.
5. Confirm normals/maps use correct import type/color space; evaluate aniso/mips, AA and render scale using repeatable captures. Separate world and portrait light.
6. Compare normal-speed 1080p/1440p builds; log avg FPS, 1% lows, frame times, settings and screenshots. Treat untested GPU targets as unknown. Do not alter global URP from Codex or Cursor branch.

**Acceptance:** no new geometry conflict, missing navigation surface, saturated boss silhouette or incorrect material import; evidence of changes in native build.
**Tools:** existing render audit tools, Unity, Blender, video-watch, ds-unity-test.

**V2 execution:** Read `ds-agent-mode-handoff`. Cursor premium can take a CLA node or explicitly delegated COD node with a single write claim. Cursor Grok/unknown uses `ds-readonly-audit` only. Claude/main owns shared integration; confirm actual model and tools, never override another agent's lock.

---
name: ds-render-regression
description: Diagnose and prevent Dungeon Sovereign world rendering regressions (z-fighting, normal-map import, occlusion of walkable surfaces, lighting, AA/render scale) with repeatable audits and captures.
---
# ds-render-regression

Baseline: U09 CP029 (`reports/U09/data/zfight_audit_cp029.json`, `aa_compare_cp029.json`, `perf_build_cp029.json`).

1. Fix a fixed comparison first: same scene, camera path, resolution, AA, render scale, lighting profile. Different settings are not a benchmark.
2. Geometry: `tools/unity/u09/U09RenderAudit.cs` (coplanar overlap < 12 mm, duplicates); repair with `U09WorldFix.cs` or in the kit source, never with camera offsets alone.
3. Textures: `EnvironmentArtPostprocessor` (normal maps by `_Normal` name, data maps linear, aniso 16/8); check new folders against it.
4. Occlusion: `OcclusionFader` + `OcclusionClass` – floors, stairs, platforms, bridges never hide; test traversal both directions (`U09OcclusionTests`, `U09FlickerRec.cs`).
5. AA/scale: `GraphicsProfile` per camera (no global URP change from the Codex branch); compare with `U09AARec.cs`; performance via `tools/perf/build_perf.py --cp <cp> --res 1920x1080,2560x1440` under the GPU guard.
Pass = no new conflict pairs, no hidden walkable surface, no over-exposed characters, build numbers recorded.

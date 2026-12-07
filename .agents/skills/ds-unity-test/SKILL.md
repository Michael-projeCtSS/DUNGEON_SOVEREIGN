---
name: ds-unity-test
description: Implement modular Unity 6 URP content for Dungeon Sovereign and validate compilation, imports, tests, Play Mode and native captures through the Unity CLI.
---
# ds-unity-test

Unity 6 (6000.6.12f1) URP project lives in `Unity/DUNGEON SOVEREIGN`. Prefer the Unity CLI (`unity command --project-path "<project>" ...`, package com.unity.pipeline) over MCP: it is cheaper in tokens. Unity MCP is a fallback.

1. Check `unity command editor status` (must be `ready`). A modal dialog blocks commands; ask the owner to close it.
2. Edit C# on disk in `Assets/DungeonSovereign/` (asmdefs: Runtime, Editor, Tests.EditMode, Tests.PlayMode). Scratch scripts go to `AgentScripts/` (gitignored), never into Assets.
3. Recompile: `script recompile`, poll `script recompile_status` until `completed`; read `errors` on failure.
4. Run `powershell -NoProfile -ExecutionPolicy Bypass -File tools/test-unity.ps1 -Out reports/<ID>/data/test-unity.json`. It records editor, compile, EditMode, PlayMode and console as PASS/FAIL/NOT RUN.
5. Art imports: FBX in metres, Y-up, front +Z, pivot between the feet; textures `_BaseColor`, `_Normal`, `_MetallicSmoothness` (R metal, G occlusion, A smoothness). `CharacterArtPostprocessor` sets import rules; `RaceStagingBuilder` builds URP materials, prefabs and the staging scene.
6. Native evidence: `RaceStagingBuilder.CaptureAll(<dir>)` renders URP frames; `capture game_view` during Play Mode. Label captures as engine renders, not concept art.
7. Never mark a model rig-ready or owner-approved without the actual skeleton/weights and the owner's words (ART-004 gates). Distinguish process smoke pass from visual and human acceptance.

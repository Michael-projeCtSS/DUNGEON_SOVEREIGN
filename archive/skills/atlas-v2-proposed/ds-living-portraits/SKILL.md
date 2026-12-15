---
name: ds-living-portraits
description: Build and verify reusable animated 3D portraits for Dungeon Sovereign characters, raids and speaking heads. Use with game-ui-workflow and game-animation-integration.
---

# ds-living-portraits

1. Inspect runtime HeroId/appearance contract, supported avatar bones/blendshapes, headgear, shaders and current UI. Use existing accepted assets first; never generate new Meshy content merely to demonstrate the renderer.
2. Derive a portrait descriptor from authoritative identity. Isolate portrait rigs, lights, camera and layer from world objects; never animate the actual gameplay actor just to drive UI.
3. Reuse framing by anatomy family, crop and FOV. Define Idle, Combat, Casting, Speaking, Hit, LowHealth, Death and Victory states; implement only verified states and expose a still fallback.
4. Pool portrait render targets and instances; bound refresh rate, visibility, active count and lifetime. Prioritize selected unit and speaker, compact inactive raid rows. Avoid full 40-camera renders.
5. For speech, use the actual audio playhead/viseme metadata if present. Jaw amplitude is a prototype, not verified lip-sync. Do not animate unsupported bones blindly.
6. Test same hero in world, dossier and raid UI, gear/head changes, hide/show, pause, death, 5/20/40 and memory cleanup. Capture 1× build with audio where relevant.

**Acceptance:** stable identity and crop, no leaked instances, measurable CPU/GPU cost, fallback for missing rig. Art status remains owner-controlled.
**Tools:** Unity, Blender read/approved asset integration as appropriate; no assumed MCP capabilities.

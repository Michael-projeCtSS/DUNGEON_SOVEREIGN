---
name: ds-living-portraits
description: Build or verify Dungeon Sovereign animated 3D portraits (party frames, raid rows, talking heads) rendered from the real character identity into pooled RenderTextures.
---
# ds-living-portraits

Runtime: `Scripts/Runtime/UI/Portraits/` (PortraitStudio = pooled clone rigs on layer 31, PortraitIdentity = tag added at spawn in PartyRunner; UI side DsPortrait/DsTalkingHead in `UI/Hud/DsElements.cs`). Contract with Codex: `docs/production/contracts/PORTRAIT_CONTRACT.md`.

1. Derive the portrait from the authoritative identity (HeroId / combatant id → the same prefab or appearance the world uses). Never invent a face; never spend Meshy credits to demo the renderer.
2. Render a separate clone on an isolated layer with its own camera and lights; never move or animate the gameplay actor for the UI. World lighting must not leak in, portrait lighting must not leak out.
3. Frame by anatomy (head bone if present, else renderer bounds), stable crop per family. Pool RenderTextures and clones; hidden panels stop rendering; non-focused rows render at a reduced rate.
4. States: Idle (breathing/head sway), Hit, Death, Speaking. Speaking uses the real audio playhead amplitude; jaw motion is a prototype, never claim lip-sync. Missing bones/blendshapes → still fallback, no blind bone animation.
5. Prove: same hero in world and frame, hide/show, death, pooling (no leaked instances after the encounter), 1080p/1440p capture, cost measured.
Art status stays owner-controlled; pair with `game-ui-workflow`.

ONE QUALITY STANDARD (16.12.2026): a live portrait renders exactly the same character version as the game. The only allowed differences are declared presentation settings (e.g. helmet visibility per portrait). Never hide a bad face by framing or lighting.

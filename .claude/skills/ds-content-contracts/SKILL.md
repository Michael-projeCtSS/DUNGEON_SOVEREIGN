---
name: ds-content-contracts
description: Design and verify versioned data contracts across Dungeon Sovereign systems (hero identity, combat events, encounters, rooms, loot, portraits, save) before integrating them.
---
# ds-content-contracts

1. Find the existing authority first (CombatSim, HeroWorld, Loot, LordPlan, BossDef, NecropolisWorld); extend it rather than adding a parallel schema.
2. Separate authored data, mutable simulation state, presentation view and persistence. Stable string IDs, units, defaults, validation, version field and migration note.
3. Producers and consumers are explicit: UI, audio and portraits observe events, they never deal damage, start timers of their own or mutate progression.
4. Validate: unknown/duplicate IDs, illegal role/spec, missing assets (fallback, not exception), stale events from an older encounter generation, deterministic replay with the same seed.
5. Contracts crossing Claude/Codex ownership live in `docs/production/contracts/` and change only with a note in both handoffs. Record schema changes in the roadmap node.
Use `ds-mmo-simulation` for simulation algorithms.

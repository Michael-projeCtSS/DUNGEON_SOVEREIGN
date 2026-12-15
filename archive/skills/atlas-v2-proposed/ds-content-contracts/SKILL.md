---
name: ds-content-contracts
description: Design and verify versioned data contracts for Dungeon Sovereign encounters, rooms, heroes, item pools and save state. Use for cross-system gameplay integration.
---

# ds-content-contracts

1. Read GDD, TDD, current code and applicable decisions. Identify authoritative IDs and who owns mutation. Do not introduce a new schema without checking existing equivalents.
2. Separate immutable authored data, mutable simulation state, presentation view and persistence. Use explicit stable IDs, units, defaults, validation and migration rules.
3. Document producer/consumer contracts for events and assets. UI and audio observe, they do not create damage or progression; avoid duplicate timers.
4. Validate legal role/spec combinations, encounter/room links, gear slots, loot eligibility and ownership. Version changes; test old save fixtures and idempotent transactions.
5. Use deterministic inputs/seeds where applicable. Build tests for invalid/missing data, duplicate IDs, stale events, replay and save/load.
6. Record schema changes and downstream effects in roadmap and HANDOFF. Coordinate changes crossing Claude/Codex/Cursor ownership before modifying them.

**Acceptance:** stable identity, deterministic replay where promised, round-trip saves and clear failure modes; no hidden rules in UI.
**Tools:** existing Unity test framework, local fixtures and Git. Reuse ds-mmo-simulation for simulation-specific algorithms.

**V2 execution:** Read `ds-agent-mode-handoff`. Cursor premium can take a CLA node or explicitly delegated COD node with a single write claim. Cursor Grok/unknown uses `ds-readonly-audit` only. Claude/main owns shared integration; confirm actual model and tools, never override another agent's lock.

---
name: ds-mmo-simulation
description: Design persistent MMO heroes, item incentives, tactical encounters and seeded simulations for Dungeon Sovereign.
---
Read docs/GDD.md, docs/DECISIONS.md and docs/TDD.md. Separate persistent hero state from combat instance. Evaluate gear against class/spec/talents and slots, not generic item level alone. Enforce role slots, preserve hero identity, ensure deterministic seeded tests; verify rewards idempotent and upgrades affect real derived stats. NPC decision making local, no paid calls. Show combat trace and why AI chose each important action. Tune through observed tests, not arbitrary certainty. Distinguish approved and proposed rules; no new balance commitments without owner approval. Report a counterexample and exploit test for each economy change.
<!-- ops-cleanup-001 -->
## Related
Stable IDs, visibility and event contracts live in `ds-content-contracts`. Do not create a second contract format.

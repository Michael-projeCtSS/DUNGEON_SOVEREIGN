---
name: ds-visual-review
description: Create reports and visual choices for art, UI, level design and game iterations.
---
# ds-visual-review

Generate 3 distinct real variants when a design choice is needed. Use identical camera and scale for comparisons. Store media in the sprint report folder; mark missing renders as NOT RUN. Fill reports/TEMPLATE.json, run tools/report.py, show the user the HTML. Record actual decision JSON into docs/DECISIONS.md after explicit approval.

Every sprint report has a cost section from reports/costs/token_costs.json: tokens per model and category, hypothetical API value in PLN, actual additional API charges, cumulative project value, GPU job time and measured energy.

From U09 every sprint/correction report follows docs/REPORTING_STANDARD.md (Production Intelligence): fill reports/<S>/intel/*.json, refresh reports/<S>/data/unity_inventory.json (tools/unity/u09/U09Inventory.cs), run `python tools/report_intel.py <S> --all` (one generator, same data: Mr. Mak tab + 21-section sprint card, standalone REPORT.html with owner ratings/decisions and JSON export, MD/JSON/CSV, DUNGEON_SOVEREIGN_<S>_REVIEW.zip, reports/history cumulative stats; interim exports carry report_stage INTERIM / IN PROGRESS). Mandatory at every sprint close and significant checkpoint: current Mr. Mak report, standalone HTML, complete REVIEW.zip, requirements, PLN token costs, test results, handoff; verify for real (tab visible, sections, images, video, audio, unzip, relative paths, no private data). Check REPORT.html and the GD comparison boards (reference | 3D assets | Unity), keep failed attempts, same-camera before/after. Statuses COMPLETE…ACCEPT_ART (ACCEPT_ART owner only), maturity 0–6, NOT AVAILABLE / NOT RUN / ESTIMATE, no fake percentages. Art review and listening are separate from technical tests.

## Character Factory regression

For a lid change compare the same open, partial and closed pose (0/55/100), profile and a 1× blink. Check colour, normal and mask diffs outside the intended UV islands. Retain the failed sample and the rollback prefab.
For fingers, measure each chain and its neighbours in isolation and inspect the deformed mesh in motion. Bone displacement alone cannot certify grip.
Replay one HeroId on two instances. Change a slot on one, reject a mismatched ID and check the other. Repeat on an inactive portrait copy after removing its gameplay scripts. Record unavailable channels and fallbacks.

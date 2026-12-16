---
name: ds-visual-review
description: Create reports and visual choices for art, UI, level design and game iterations.
---
# ds-visual-review

Generate 3 distinct real variants when a design choice is needed. Use identical camera and scale for comparisons. Store media in the sprint report folder; mark missing renders as NOT RUN. Fill reports/TEMPLATE.json, run tools/report.py, show the user the HTML. Record actual decision JSON into docs/DECISIONS.md after explicit approval.

Every sprint report has a cost section from reports/costs/token_costs.json: tokens per model and category, hypothetical API value in PLN, actual additional API charges, cumulative project value, GPU job time and measured energy.

From U09 every sprint/correction report follows docs/REPORTING_STANDARD.md (Production Intelligence): fill reports/<S>/intel/*.json, refresh reports/<S>/data/unity_inventory.json (tools/unity/u09/U09Inventory.cs), run `python tools/report_intel.py <S> --all` (one generator, same data: Mr. Mak tab + 21-section sprint card, standalone REPORT.html with owner ratings/decisions and JSON export, MD/JSON/CSV, DUNGEON_SOVEREIGN_<S>_REVIEW.zip, reports/history cumulative stats; interim exports carry report_stage INTERIM / IN PROGRESS). Mandatory at every sprint close and significant checkpoint: current Mr. Mak report, standalone HTML, complete REVIEW.zip, requirements, PLN token costs, test results, handoff; verify for real (tab visible, sections, images, video, audio, unzip, relative paths, no private data). Check REPORT.html and the GD comparison boards (reference | 3D assets | Unity), keep failed attempts, same-camera before/after. Statuses COMPLETE…ACCEPT_ART (ACCEPT_ART owner only), maturity 0–6, NOT AVAILABLE / NOT RUN / ESTIMATE, no fake percentages. Art review and listening are separate from technical tests.

Checkpoint evidence (U09 CP019+): production commit → `report_intel.py <S> --all` (0 ERROR) → report-data commit → `publish_review.py <S> CPnnn`; one Mr. Mak tab per checkpoint, LATEST ONLY. Label every image: concept, editor capture, development build or release build. Gameplay evidence at 1× speed, voice evidence with audio, comparisons with the same camera and settings. Separate measured values from estimates and from the source report; untested = NOT RUN. Link node IDs (`docs/production`) and commits in `intel/latest.json`. QA (SAVITAR) stays independent and read-only.
<!-- ops-cleanup-001 -->
## Related
Render-setting regressions use `ds-render-regression`. A change already running in the game is reviewed with `gameplay-visual-review`. This skill stays the report and evidence checklist.

ONE GAME — ONE VISUAL QUALITY STANDARD (16.12.2026): every character board compares the model with its category reference in docs/production/VISUAL_GOLD_STANDARD.md under the same light and cameras. Mark historical models LEGACY_REFERENCE_ONLY, and keep the model statuses distinct (docs/CHARACTER_GEOMETRY_STANDARD.md § ONE GAME). Never present a lab shot as in-world integration.

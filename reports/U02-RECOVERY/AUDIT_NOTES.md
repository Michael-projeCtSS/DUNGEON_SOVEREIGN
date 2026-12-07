# U02-RECOVERY — notatki audytu (robocze, przed raportem HTML)

Data: 2026-12-07 · agent: Claude Code · koszt: 0 zł · produkcja U02 WSTRZYMANA (polecenie właściciela/GD).
Plansze GD: 01–06 (Pobrane); README_DLA_CLAUDE.txt nie został znaleziony.

## Dowody (lokalnie, prywatne — pochodne prywatnej referencji, tylko ZIP)
- `.local/u02/recovery/stages/` — rendery etapów w identycznych warunkach (ortho, 3 słońca, EEVEE, Standard):
  A_U01 (clean.glb), B_U02raw (raw.glb Pixal3D), C_U02final (LOD0 po pipeline), D_U02dec16500/30000
  (zwykła decymacja collapse surowego U02 z oryginalnym UV/teksturą), E_trellis (TRELLIS.2), wersje `_clay`.
  Widoki: front/side/back + face, face_side, shoulder, shoulder_back, hand, legs.
- `.local/u02/recovery/sheets/stages_full.png`, `stages_close.png`, `method_budget.png`.
- `.local/u02/recovery/deform/` — deformacje: OrcMale (obecny) vs PocU01Orc (test bez upraszczania), wagi.
- Narzędzia: `tools/blender/u02_audit_render.py`, `tools/local_ai/u02_audit_sheet.py`,
  etap `keep` + `skin_by_proxy` w `tools/blender/u02_character.py`, `--tex` w `u02_deform_sheet.py`.

## Diagnoza (na podstawie dowodów)
1. **Główna przyczyna utraty formy: mój etap retopologii** (voxel remesh 7 mm → QuadriFlow 9k ścian →
   shrinkwrap/relax). Surowy Pixal3D U02 (120k) ma dobrą anatomię: twarz, kły, palce, mięśnie. Po retopo
   twarz jest gładką bryłą, dłoń „rękawicą”, mięśnie zatarte (C_U02final_clay). Normal map 2048 tego nie odtwarza.
   Przy **tym samym budżecie 16,5k** zwykła decymacja collapse zachowuje twarz, kły, palce (D_U02dec16500_clay)
   → budżet trójkątów NIE jest przyczyną; przyczyną jest metoda.
2. **Prostowanie ramion** (geometryczny obrót ramienia o 69° przed riggingiem) wyciąga bark w „rurę”,
   tworzy płaty na barkach i nienaturalnie długie ramiona.
3. **Tekstura**: (a) słabsza referencja neutralna U02 (FLUX img2img, denoise 0.86): czerwone dłonie/stopy,
   płaski cel-shading, przesycony żółty, fałszywy podpis; generator przenosi te kolory, a plecy wymyśla
   turkusowe; (b) ponowny bake na Smart UV (384 wyspy, ~80% pokrycia atlasu) + przesunięcie odcienia → plamy.
   U01 używa atlasu generatora 1024 (100% pokrycia) i wygląda lepiej mimo mniejszej rozdzielczości.
4. **Unity nie jest przyczyną**: import U01 i U02 identyczny (normalne importowane, brak kompresji, 4 kości).
5. **Wykrywanie barku**: gałąź A-pose uruchamiała się dla T-pose (bark w przedramieniu) — psuła trolla t5
   i pierwszą próbę PoC. Poprawione: gałąź tylko dla opadu ramion > 20°.

## Test wykonalności: szkielet dla oryginalnego modelu U01 bez upraszczania
`keep poc_u01_orc PocU01Orc 2.2 --nosym --debug`: 30k trójkątów generatora, UV i tekstury bez zmian,
wagi: heat diffusion na wokselowym proxy → DATA_TRANSFER na oryginał (limit 4). Bez retopo, bez re-bake,
bez prostowania. Wynik: Idle/Walk/Run/Attack/Cast/Hit zachowują pełny detal U01 i opuszczone ramiona
(`deform/deform_PocU01Orc_*`). Do oceny: lekkie wybrzuszenia barków przy ruchu, kosmyki włosów skinowane
do głowy. To NIE jest gotowy asset (ork U01 ma włosy i brodę; brief wymaga neutralnej głowy).

## Rekomendacja metody (propozycja do decyzji, niezatwierdzona)
Referencja 2D wysokiej jakości (GATE 1) → Pixal3D z docelową liczbą ścian generatora 30–50k (jak U01)
lub 120k + lekka decymacja collapse → zachowanie UV i tekstur generatora (bez re-bake, bez zmiany odcienia)
→ szkielet + wagi przez proxy (etap `keep`) → poprawki wag ręczne/półautomatyczne w barkach → LOD jako
osobny etap z LOD0 nietkniętym. Retopologia QuadriFlow i geometryczne prostowanie ramion — wycofać.
Opcjonalnie do oceny (bez instalacji bez zgody): UniRig (auto-rig/skin, lokalnie na GPU; licencję i wymagania
potwierdzić przed instalacją). GPU: RTX 5080 16 GB.

## Pozostało (następna sesja)
- 3 nowe referencje neutralnego orka (łysy, bez zarostu, prosty ubiór, T-pose z ramionami w bok, poprawne
  dłonie, malarski detal na poziomie U01) → GATE 1: decyzja właściciela/GD. STOP do decyzji.
- Raport HTML `reports/U02-RECOVERY/` (porównania U01/U02, przyczyny, pipeline), wpisy w DECISIONS/BACKLOG/
  HANDOFF, commit niezakończonej pracy U02 (zachować, nie cofać), push, ls-remote, paczka GD, zwolnienie locka.
- Ujęcia Unity U01 vs U02 w identycznym świetle (opcjonalne; Unity import wykluczony jako przyczyna).

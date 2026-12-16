# RESUME · Claude (Core Engineering + Technical Art Lead / Character Co-Producer, integracja main)

Stan na 16.12.2026, koniec sesji „OPERATION CHARACTER RECONSTRUCTION” (CP046). Wcześniej: VISUAL OVERHAUL (CP043–CP045), U09 FINALIZATION (CP041–CP042).
- U09 jest **otwarty**.
- Gameplay zamrożony: bez AI, balansu, ekonomii i nowych systemów.
- Podział pracy według GD: 40% modele, 35% rig i animacja, 15% UI i portrety, 5% materiały, 5% testy.

1. **Czytaj:**
   - `HANDOFF.md` (sekcja CP046 na górze listy CP);
   - `docs/production/CHARACTER_SOURCE_AUDIT.md` (aktorzy w grze, najlepsze warianty, przyczyna twarzy Borina);
   - `docs/production/VIS_CODEX_SUPPORT.md`;
   - `docs/production/STATUS.md` (węzeł CHR-01).
2. **Dyrektywa GD z 16.12 była wklejona niekompletnie:** urywa się w D1 Alda na „Ruch rąk podczas lec…”. Jeśli właściciel wklei resztę, wykonaj fazę D według niej.
3. **Czeka na właściciela (ART REVIEW):**
   - czy kandydat Borina `PF_U09_BORIN_RECON_v2` zastępuje TANK-C-MOD w świecie;
   - hełm zamknięty czy z odsłoniętą twarzą;
   - Król Śmierci: DSM czy DS v4;
   - Pan Kości: rycerz mrozu czy wariant kościany;
   - wcześniejsze: PD-003 HUD V2, F6 i reakcje portretów.
4. **Następne zadanie (dokładnie):**
   - **Borin v3:**
     - osobne włosy;
     - matowy, cieplejszy materiał skóry;
     - czyste UV krawędzi powiek (bez smug z namalowanych rzęs);
     - jaśniejsza tęczówka w Unity.
   - Potem **faza D: Alda**:
     - tożsamość uzdrowicielki: strój i sprzęt jako osobne siatki;
     - twarz U09 z oczami, powiekami i szczęką tą samą metodą;
     - następnie Kesh, Sylwen, Ilmar.
5. **Odtwarzanie kandydata Borina** (pliki wyjściowe lokalne, w gitignore jak źródła Meshy):
   1. `blender -b --factory-startup --python tools/blender/u09_borin_head.py -- <C fbx> <B fbx> .local/borin/recon1`
   2. `blender ... tools/blender/u09_borin_face.py -- .local/borin/recon1/BORIN_RECON_v1.blend .local/borin/recon2`
   3. Skopiuj `SK_BORIN_RECON_v2.fbx` i `T_BORIN_EYE_Iris.png` do `Assets/DungeonSovereign/Art/Reconstruction/Borin/`.
   4. W Unity uruchom `U09BorinRecon.Import("v2")`, potem `U09BorinRecon.Build("v2")`.
   - Dowody: `U09CharStudio` (flagi `#nohelm #blink #turn #game`), `U09BorinClips`, `python tools/report/borin_c4.py`.
   - Środki oczu zmierzono na renderze z `tools/blender/u09_borin_ortho_face.py`.
6. **Pułapki:**
   - Pozycje kości oczu trzeba skopiować do prefabu (bind pose). Robi to `Build`.
   - Otwarcie szczęki: w Blenderze obrót +X, w Unity obrót wokół prawej osi postaci.
   - Brodę TANK-B trzeba zespawać i dać jej gradient wag, inaczej się rwie.
   - Submesh ciała mapuj po nazwie materiału `BODY__<piece>`, bo eksport zmienia ich kolejność.
7. **Granice:**
   - Pliki Codexa na main (Art/Characters, Art/Equipment, Animation, Prefabs/Characters, Data/Characters) tylko do odczytu.
   - Kandydaci Claude trafiają do `Art/Reconstruction` i `Prefabs/Reconstruction`.
   - Klon `../DS_CF_U09` (codex/u09-cf-cp005, CF-CP005 w toku) i `../DS_AUDIO_FACTORY` tylko do odczytu.
   - Używaj headless Blendera, nie GUI Blendera Codexa.
   - Meshy MCP tylko do odzyskiwania modeli; kredyty dopiero po zatwierdzeniu budżetu.
8. **Raport każdego CP:**
   1. Commit produkcyjny.
   2. `.local/cp0NN/spec.json` + `python .local/tools/cp_update.py`.
   3. Graf: `tools/production/graph.py set/evidence/check/render` (statusy: ACTIVE/PARTIAL/TECH_PASS/ART_REVIEW…).
   4. `python tools/report_intel.py U09 --all`
   5. `python tools/mrmak_agents.py publish --agent CLAUDE --who claude`
   6. `sh .local/tools/commit_data.sh CPnnn "msg"`
   7. `python tools/publish_review.py U09 CPnnn`
   8. `python tools/cost_tracking/cost_report.py --current U09`
9. Nie zamykaj U09, nie zaczynaj U10, nie uruchamiaj Codexa. ACCEPT_ART nadaje wyłącznie właściciel.

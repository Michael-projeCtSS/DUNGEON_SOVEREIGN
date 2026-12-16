# RESUME · Claude (Core Engineering + Technical Art Lead / Character Co-Producer, integracja main)

Stan na 16.12.2026, koniec sesji „OPERATION CHARACTER RECONSTRUCTION — GLOBAL VISUAL QUALITY STANDARD — REV.3” (CP047–CP050). Wcześniej: CP046 (Borin v2 + audyt źródeł), VISUAL OVERHAUL (CP043–CP045).
- U09 jest **otwarty**. Gameplay zamrożony (bez AI, balansu, ekonomii i nowych systemów).
- Zasada REV.3: ONE GAME — ONE VISUAL QUALITY STANDARD; modele U03/U07/U08 = LEGACY_REFERENCE_ONLY; TECH_PASS ≠ ART_PASS.

1. **Czytaj:** `HANDOFF.md` (sekcje CP047–CP050), `docs/production/VISUAL_GOLD_STANDARD.md` (rejestr statusów postaci), `docs/production/MESHY_CATALOG.md`, `docs/production/CHARACTER_SOURCE_AUDIT.md` („Zmiany po audycie”), `docs/production/STATUS.md` (CHR-00, CHR-01).
2. **Kolejność dyrektywy REV.3 i postęp:** standard + katalog (CP047 ✔) → Borin v3 (CP048 ✔) → Alda (CP049 ✔ v1) → Kesh (CP050 ✔ v1) → **Sylwen → Ilmar** → animacje bohaterów → bossowie → portrety na prawdziwych modelach → UI → pełny przegląd wizualny.
3. **Czeka na właściciela (ART REVIEW):** Borin v3 (włosy A/B, hełm A/B/C), Alda v1, Kesh v1 zamiast modeli w świecie; wzorce Gold Standard; ryzyko IP (DS_FROSTBLADE/DS_BODY = Król Śmierci, LDR-TROLL); Król Śmierci DSM vs DS v4; Pan Kości.
4. **Następne zadanie (dokładnie):**
   - **Sylwen** (`PF_U09_HERO_HUNTER`, HERO-HUNTER): ortho (`u09_hero_ortho.py <fbx> <out> <cz> 0.12` + siatka cm), głębia oka promieniem (y powierzchni + 1,07·rad), `face_cfg/sylwen.json`, face → face_tex → (hair, jeśli kolor włosów odróżnia się od stroju) → `U09AldaRecon.Import/Build("…","SYLWEN")`; łuk, kołczan, strzały, cięciwa (F6 `loadoutHUNTER`); prawdziwa sekwencja strzału bez zmiany czasów mechaniki.
   - **Ilmar** (`PF_U09_HERO_MAGE`): to samo + laska w dłoni zamiast na plecach (socket/oś/IK), szata warstwowo.
   - Drobne: smuga na prawym policzku Kesha (diagnoza), ocieplenie skóry Aldy, różdżka Aldy schowana w torbie w idle (potrzebny idle z uniesioną dłonią albo kabura).
5. **Pipeline twarzy (ogólny):** `tools/blender/u09_hero_prep.py` (import CF FBX, punkty twarzy) → `FACECFG=tools/blender/face_cfg/<hero>.json u09_borin_face.py` (gałki, powieki Blink, LeftEye/RightEye/Jaw) → `u09_hero_face_tex.py` (namalowana twardówka) → `u09_hero_hair.py` (włosy jako `SK_<P>_HAIR` + łaty otworów) → kopia do `Art/Reconstruction/<Hero>/` → Unity `U09AldaRecon.Import(hero)` + `Build("original", hero)`. Skrypty budowy: `u09_alda_v1_build.sh`, `u09_kesh_v1_build.sh`, `u09_borin_v3_build.sh`.
   - Dowody: `U09CharStudio` (flagi `#blinkNN #gazeL/R/U/D #jawNN #nohair #loadoutXXX #game #turn`), `U09BorinClips`, `HERO=… PFX=… CLS=… WEAPON=… python tools/report/alda_boards.py`.
6. **Pułapki:**
   - Rig SmartRig/Meshy: eksport FBX z `fbx_scale: FBX_SCALE_ALL`, inaczej armatura ×100 w Unity.
   - Awatar kandydata z mapowaniem Jaw/Eyes zapada pozę pod kontrolerem gry – zostaw awatar CF, oczy/szczękę steruj kośćmi po nazwie.
   - `U09CharStudio` z `#loadout…` ustawia statyczne `ClassLoadouts.On`; skrypt już je zeruje, ale gdy test `LoadoutsAreOffByDefault` padnie, uruchom `AgentScripts/U09LoadoutOff.cs`.
   - Siatki Meshy z włosami zrośniętymi ze strojem: wycięcie zostawia otwory – `u09_hero_hair.py` je zamyka (holes_fill + triangle_fill).
   - Pliki cfg: ścieżki względne do repo (bez `C:/Users`).
7. **Granice:** pliki Codexa na main (Art/Characters, Art/Equipment, Animation, Prefabs/Characters, Data/Characters, Data/Races) tylko do odczytu; kandydaci w `Art/Reconstruction` i `Prefabs/Reconstruction` (lokalnie, gitignore); klony `../DS_CF_U09`, `../DS_AUDIO_FACTORY` tylko do odczytu; headless Blender. Meshy MCP: przed `download_model` zapytaj właściciela; nowe generacje tylko po zatwierdzonym budżecie (saldo 270); nie publikuj surowych modeli Meshy/Mixamo ani prywatnych zadań z lipca 2026.
8. **Raport każdego CP:** commit produkcyjny → `.local/cp0NN/spec.json` + `python .local/tools/cp_update.py` → `graph.py set/evidence/check/render` → `report_intel.py U09 --all` (0 ERROR) → `mrmak_agents.py publish --agent CLAUDE --who claude` → `sh .local/tools/commit_data.sh CPnnn "msg" <ścieżki>` → `publish_review.py U09 CPnnn` → `cost_report.py --current U09`.
9. Nie zamykaj U09, nie zaczynaj U10, nie uruchamiaj Codexa. ACCEPT_ART nadaje wyłącznie właściciel.

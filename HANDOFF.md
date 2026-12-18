## CODEX • U09 CP060–062 • 18.12.2026 • PARTIAL

Gałąź `codex/u09-engineering-060`, worktree `.worktrees/DS_CF_U09`, baza f6515c3. Główny katalog ma blokadę Claude i zmiany CP059, zachowane osobno. Bez merge i bez zgody artystycznej.

- d2c8cd1 • PartyRunner rozróżnia odwrót od utknięcia. Wyczerpanie prób kończy walkę przed odrodzeniem. Każdy powrót ma kontrolę dotarcia i limit czasu. Zmienione HUD i odbiorniki wyniku. Cztery konfiguracje .codex/agents, walidatory tools/qa.
- 16da405 • w HUD Sovereign Shift+V rezerwuje automatyczne interwencje do bossa wymaganego przez End. V przełącza zwykłe Auto. Serie w tools/simulation/results, instrukcja w tools/simulation/README.md. 1000 par bez areny, Auto 985 ukończeń, Finał 973. Domyślne Auto bez zmian.
- 0e44cf1 • AUD-07, tylko lokalne WAV. Uruchom python tools/audio/amb_gate.py --tag cp062, potem python tools/audio/ritual_gate.py --stage-local i U09AmbienceBank.Build na kompletnej kopii. P01 zgodny z SHA handoffu. Żadnego C1. Import Unity i odsłuch NOT RUN. Stały profil, Mono 10 000 aktualizacji, alokacje 2 000 000 → 0 B.
- Roslyn z plikami odpowiedzi Unity 6000.6.12f1, kompilacja Runtime i zestawów testów, 10 przypadków Mono wyprawy + 4 audio, Python 5+2. Nie uruchomiono pełnego Unity Test Runnera, profilu GPU, nowego buildu ani nagrań. Skrypty robocze kompilacji i testów są lokalnie w .local/cp060.
- Raporty reports/agents/CODEX/U09-CP06{0,1,2}/report.json. API 0 zł, Meshy 0, bez odczytu salda. Cennik Astry niedostępny.
- Następne kroki po zwolnieniu edytora przez właściciela. Zweryfikować scenę U09_Necropolis_World po ostatniej porażce oraz zgubionej ścieżce, odtworzyć parytet z areną i sprawdzić HUD. Następnie GP-001 w Play Mode i miks rytuału. U09 otwarty.

# Handoff · U09 (W TOKU) · MONUMENTAL WORLD, CHARACTER PRODUCTION & VISUAL IDENTITY · 16.12.2026

**Agent:** Claude Code (Opus 5.5).

**Stan:** sprint w toku; NIE zamknięty. Lock sesji: `claude`.

**Checkpointy (wypchnięte, origin/main zweryfikowany):**
- `dae784f` (1);
- `b91da2e` (2);
- `8ca461a` (3: standard raportowania);
- `2d7e865` (4: atmosfera);
- `493fd8d` (5: rig DS);
- `3fd9bdc` (6: wideo Play Mode);
- `897e7e9` (7: peleryna DS v2, greatsword v2, WeaponGrip IK);
- `8f106b3` (8: 16 animacji bossa);
- `cdefa3f` (9: testy regresji HumanMale i DS, poprawka IK miecza wbitego);
- `41c9eed` (10: DS na tronie, BossIntroSequence, głos B w scenie);
- `0c3d673` (korekta raportowania: Mr. Mak, jeden generator, REVIEW.zip INTERIM);
- `f141b52` (11: audyt animacji, AvatarTPose dla DS, decyzje właściciela);
- `5184af7` (12: peleryna V3 A/B, usunięty blok między nogami, rig v3);
- `7bcb92a` (13: Animation Factory, animacje DS V2, chwyt miecza ze szkieletu źródłowego);
- `663b327` (14: korekta siatki DS, ciało v4 i peleryna V4);
- `e89d9fe` (15: Character Factory V2, DSN v1);
- `028d7d3` (16: Meshy, przywódcy i Crypt Lords z rigiem, stwory);
- `cc61a86` (17: zbrojownia i drużyna Meshy, neutralne światło);
- `d58e6f4` (18: Void Lord, raport nocny, hook paczki);
- `31da5fa` (19: integracja DSM — materiał, peleryna Cloth, miecz, Death, Sala Tronowa);
- `ee241f4` (20: krytyczna poprawka GD — dopasowanie peleryny DSM i bramka jakości animacji) + `cbf511a` (dane raportu CP020);
- `973e0ab` (21: globalny standard wyposażenia — niezależna geometria, HeadgearMount, audyt 35 modeli, demo HERO-TANK) + `a9f9477` (dane raportu CP021).
- `e00a050` (22: GD REVIEW CP021 — wspólny kontroler bohaterów, HeadPosture, korekta skali 35 prefabów, automatyczna naprawa sztywnych stref) + `eb90caf` (dane raportu CP022).
- `f465b4f` (23: GD REVIEW CP022 — wycofanie wadliwej naprawy głowy i bramka v3, hełm HERO-TANK-B, stawy głowy, dwugłowy ogr, jedno źródło wysokości, profile HeadPosture, raporty LATEST ONLY) + `e774892` (dane raportu CP023).
- `7f8d25b` (24: GD REVIEW CP023 — modularny wzorzec HERO-TANK-B, ModularOutfit, DS 3 m, ponowny pomiar wysokości, płeć przywódczyń, uczciwy audyt bramki v3) + `db7b9a4` (dane raportu CP024).
- `f5a230b` (25 cz. 1: przebudowa Mr. Mak — jeden checkpoint = jedna zakładka, panel projektu, biblioteka modeli) + `1c7af69` (25: modularny HERO-TANK-C z niezależnymi częściami, broda i włosy Meshy, hełm chowa włosy, żuchwa LowerFace, LOD, AOC bojowy tanka, audyt 312 klipów, naprawa U05) + `88a98cd`/`9c0e39f` (dane raportu CP025).
- `1239128` (26: GD REVIEW CP025 — pierwszy vertical slice: 5 autonomicznych bohaterów w połączonej nekropolii, zagrożenie/leczenie/przerwania, fazy bossów, wola Władcy, łup; krasnolud C z masą B, metal, LOD ciała w ModularOutfit, profil młota, strażnik klipów) + `36400f6` (dane raportu CP026).
- `4ea0ca6` (27: monumentalna połączona nekropolia `U09_Necropolis_World`, przestrzenne AI walki — ArenaGrid/LOS/strefy, dwa poziomy symulacji, 9 klas / 23 specjalizacje, łup z BiS, LordPlan z trudnością, PartyRunner w trybie świata) + `41985db` (dane raportu CP027).
- `0982572` (28: żywy świat bohaterów HeroWorld, trudności Normal/Heroic/Mythic + Mythic+, balans zależny od gracza, ekonomia Władcy, fantasy HUD, build Windows z pomiarem 5/20/40, wspólna blokada GPU) + `16e8024` (dane raportu CP028).
- `352db94` (29: GD REVIEW CP028 — naprawa grafiki świata: z-fighting u źródła −98%, kontrakt importu tekstur (normalne liniowe, aniso 16), OcclusionFader semantyczny z histerezą, GraphicsProfile SMAA ×1,5, światło −0,25 EV, pomiar buildu 1080p/1440p) + `3c31902` (dane raportu CP029).
- `3279b8b` (30: PRODUCTION ATLAS V1 — żywy graf produkcji docs/production + graph.py, przegląd skilli, jeden HUD UI Toolkit (DsHud) z 3 motywami A/B/C, żywe portrety 3D, Voice Event Director, Talking Head bossa) + `29fc638` (dane raportu CP030).
- `2d4b317` (31 ops: koordynacja trzech agentów, zakładki agentów w Mr. Mak, kontrakt zdarzeń audio) + `cc5c6e9` (31 rozgrywka: audyt ról w walce, boss bez bezczynności i kitingu, zestaw healera, leczenie skalowane ekwipunkiem, balans N/H/M i M+) + `d4b86b3` (dane raportu CP031).

**Ostatnia publikacja:** GitHub Reports `U09-CP031` PASS (`LATEST.md`, `checkpoints/U09/CP031`, Release `U09-CP031` z filmem `CP031_DEATH_KING_ROLES_1x_1080p.mp4` + podgląd 480p, REVIEW.zip 29,1 MB / 284 pliki, VIDEOS.zip 279,2 MB). `report_intel` PACKAGE CONSISTENCY 0 ERROR / 0 WARN; `mrmak_agents.py check` OK. Kolejność przy każdym checkpoincie: commit produkcyjny → `report_intel.py U09 --all` → commit danych → `publish_review.py U09 CPnnn`; przed commitem danych `graph.py check` + `render`. Klucz filmu Release: `reports/U09/intel/publish.json` (`key_videos`) — zmieniaj przy każdym CP.

**Plansze GD:** lokalnie w `.local/reference/gd/` (GD-ENV-001..004), poza repo.

## PODZIAŁ PRACY CLAUDE / CODEX (dyrektywa właściciela 14.12.2026) — CZYTAJ NAJPIERW
- **Claude = Gameplay & World Factory** na `main` (rozgrywka, AI bohaterów, walka, Architekt, Władca, świat i architektura, klasy, łup, ekonomia, symulacja MMORPG, integracja modeli Codexa, testy i wydajność całej gry, ustawienia grafiki).
- **Codex (GPT-6.3 Astra) = Character & Graphics Factory** w klonie `../DS_CF_U09`, gałąź `codex/u09-character-factory` (sprint U09-CF). Nie nadpisuj, nie usuwaj jego plików ani blokad. Integracja z main dopiero po jego checkpoincie (merge/cherry-pick z możliwością cofnięcia).
- Plan produkcji (od CP030): `docs/production/` + `tools/production/graph.py` — Claude prowadzi główny graf; Codex zgłasza stan węzłów COD w swoim klonie (`docs/production/CODEX_*.json`), Claude scala per węzeł.
- Zasady: `docs/AGENT_COORDINATION.md`. Wspólny budżet Meshy (saldo 270 zweryfikowane `get_balance` 15.12 w CP029 i wpisane do rejestru main; panel czyta ostatni wpis `op: balance`): przed generacją `get_balance` + oba dzienniki (`reports/U09/data/meshy/meshy_ledger.jsonl` i `reports/U09-CF/data/meshy/meshy_ledger.jsonl` w klonie).
- Klon Codexa ma niezacommitowane zmiany w ProjectSettings/QualitySettings/URP → możliwy konflikt z moim audytem ustawień grafiki; uzgadniać przed zmianą.
- Właściciel: BUILD THE GAME FIRST; kinematyki i trailery wstrzymane.


## STAN SESJI CLAUDE · 17.12.2026 (CHARACTER FACTORY CONSOLIDATION, CP051–CP056) — punkt kontrolny
- **Agent / HEAD:** Claude Code (Opus 5.5); po CP056 dane raportu `a4039d3` (produkcja `ff352b3`), origin/main zweryfikowany; Release U09-CP051…CP056 PASS.
- **Wykonane:** CP051 rejestr kanoniczny + bramka 7 kroków; CP052 Legacy Purge (kopia poza repo: `../DS_LEGACY_ARCHIVE`); CP053 Sylwen v1 (łuk z żywą cięciwą, kołczan, sekwencja strzału 1×); CP054 Ilmar – laska w lewej pięści (HandGrip, StaffHandIK, StaffBalance); CP055 Borin v3.1 (wagi brody 0–100 % szczęki, obrót głowy bez rozdarcia); CP056 Kesh v1.1 (smuga, włosy osobną siatką, sztylety w klipach gry) + Alda v1.1 (ciepła skóra, dłoń na różdżce, ArmClearance – różdżka poza torbą).
- **Testy (ostatnie, CP056):** test-unity PASS – EditMode 200/200, PlayMode 5/5, konsola 0. Build Windows i portrety 5/20/40: NOT RUN w tej serii.
- **Otwarte:** Alda – łaty po warkoczach przy kołnierzu i postawa (NOT DONE); Kesh – lekki cień pod prawym okiem; tożsamość Ilmara (elfka w HERO-MAGE vs „Ilmar, Człowiek” w danych).
- **Czeka na właściciela:** ACCEPT_ART kandydatów (Sylwen v1 + łuk A/B, Ilmar laska, Borin v3.1 + hełm A/B/C + włosy A/B, Alda v1.1, Kesh v1.1); Król Śmierci / DSM v4; Pan Kości; IP (CP061).
- **Kandydaci są lokalni** (`Art/Reconstruction`, `Prefabs/Reconstruction` – gitignore) i NIE są w grze; ClassLoadouts.asset, czasy walki i postaci w świecie bez zmian.
- **Następne:** CP057 modularność bez dziur (kontrakty ModularOutfit), potem CP058–CP065 wg dyrektywy; szczegóły w `RESUME_CLAUDE.md`.

## KONIEC SESJI CLAUDE · 16.12.2026 (CHARACTER RECONSTRUCTION REV.3, CP047–CP050)
- **Agent / HEAD:** Claude Code (Opus 5.5); po CP050 dane raportu `59eebd3` (produkcja `9ec4b3b`), origin/main zweryfikowany.
- **Stan:** U09 otwarty; gameplay zamrożony. CP047 (standard jakości + Gold Standard + katalog Meshy), CP048 (Borin v3 + twardy limit portretów), CP049 (Alda RECON v1), CP050 (Kesh RECON v1) – wypchnięte i opublikowane (Release U09-CP047…CP050 PASS).
- **Testy (ostatnie):** test-unity PASS, EditMode 193/193, PlayMode 7/7, konsola 0. Build Windows 1080p/1440p, nagranie walki 1× i test portretów na prawdziwych modelach: NOT RUN.
- **Czeka na właściciela (ART REVIEW):** Borin v3 (włosy A/B, hełm A/B/C), Alda v1, Kesh v1; wzorce Gold Standard; ryzyko IP (DS_FROSTBLADE/DS_BODY, LDR-TROLL); Król Śmierci DSM vs DS v4; Pan Kości; wcześniejsze PD-003…PD-011.
- **Meshy:** saldo 270 kredytów, wydano 0; w CP048 pobrano bez kredytów surowy GLB HERO-TANK-C-HAIR (lokalnie, nie publikowany).
- **Następne zadanie:** Sylwen (łuk, kołczan, sekwencja strzału), potem Ilmar (laska w dłoni) – ten sam pipeline twarzy; szczegóły w `RESUME_CLAUDE.md`.
- **Nie commitowane, nie moje:** AC_U09_QG_*, PF_U09_QG_*, Body/Race Dwarf, U09_ModularGate_C, zmodyfikowane materiały/ProjectSettings/URP, reports/U08 jsonl – pozostawione bez zmian.
- **Lock:** zwolniony (`python tools/session.py end claude`).

## KONIEC SESJI CLAUDE · 16.12.2026 (OPERATION VISUAL OVERHAUL, CP043–CP045)
- **Stan:** U09 otwarty; gameplay zamrożony. CP043 (HUD V2 A/B/C + zestaw UI), CP044 (podgląd wyposażenia klas F6), CP045 (żywe portrety) – wypchnięte i opublikowane (Release U09-CP043/044/045 PASS).
- **Testy (ostatnie):** test-unity 191/7/0, konsola 0. Build HUD V2 i wideo Play Mode: NOT RUN.
- **Czeka na właściciela:** PD-003 (HUD V2), ART REVIEW CP043–CP045, PD-004…PD-011.
- **Następne zadanie:** nagranie Play Mode walki z Królem (HUD V2 A/B/C + F6 + portrety) i pomiar HUD V2 w buildzie 1080p/1440p; potem VIS-A7 ekrany. Szczegóły: `RESUME_CLAUDE.md`.
- **Nie commitowane, nie moje:** AC_U09_QG_*, PF_U09_QG_*, Body/Race Dwarf, U09_ModularGate_C, zmodyfikowane materiały/ProjectSettings/URP – pozostawione bez zmian.
- **Lock:** zwolniony (`python tools/session.py end claude`).

## CP058 · Odzysk + studio (Claude, 18.12.2026)
- Raport: docs/ops/RECOVERY_CP058.md; studio: STUDIO/README.md; worktree w .worktrees/.

## CP057 · Modularność bez dziur (Claude, 17.12.2026)
- `U09ModHoles.Run(prefab, outDir, 512, rings)` (rings -1 = wartość z prefabu) i `U09ModAudit.Run(prefab, json)`; `ModularOutfit.borderRings` (0 w grze, 2 w kandydacie Borin v3.1).

## CP056 · Kesh v1.1 + Alda v1.1 (Claude, 17.12.2026)
- Kesh: `u09_hero_face_normals.py -- .local/kesh/r1/KESH_RECON_v1.blend .local/kesh/r0/KESH_RECON_v0.blend .local/kesh/r1_1 tools/blender/face_cfg/kesh.json`, potem `u09_hero_hair_hue.py` (… r1_1/KESH_RECON_v1_1.blend → KESH_RECON_v1_1h.blend), eksport FBX z v1_1h → `U09AldaRecon.Import/Build("KESH","v1_1")`.
- Alda: `u09_hero_skin_warm.py` → T_ALDA_BaseColor_v1_1.png; FBX = kopia v1; `U09AldaRecon.Build("original","ALDA","v1_1")` (HandGrip + ArmClearance).

## CP055 · Borin v3.1 (Claude, 17.12.2026)
- `blender -b --python tools/blender/u09_borin_v3_polish.py -- .local/borin/recon3/BORIN_RECON_v3.blend .local/borin/recon3_1 16` → kopia SK_BORIN_RECON_v3_1.fbx do Art/Reconstruction/Borin → `U09BorinRecon.Import/Build("v3_1")`. Dowody: `U09BorinClips` z `#nohelm#jawmax16`.

## CP054 · Ilmar laska (Claude, 17.12.2026)
- Kandydat `PF_U09_ILMAR_STAFF_v1` (lokalny): `U09MageKit.Run(..., mode "grip", side "L")` na PF_U09_HERO_MAGE + ARM-ARCANE_STAFF; kontroler `AC_U09_ILMAR_GAME` (klipy z gry, `U09MageKit.IkPass`). Dowody: `U09PoseBoard.Run`, `U09ShotSeq.Record` (widoki mfront/mside), `tools/report/pose_media.py`.
- Runtime: `HandGrip`, `StaffHandIK`, `StaffBalance` (Presentation) + testy U09HandGripTests / U09StaffBalanceTests.
- Twarz/włosy maga = Codex CF-MERIDIAN. W grze nadal ORRERY na plecach.

## CP053 · Sylwen RECON v1 (Claude, 17.12.2026)
- Kandydat `PF_U09_SYLWEN_RECON_v1` (lokalny, Prefabs/Reconstruction): `sh tools/blender/u09_sylwen_v1_build.sh` → Unity `U09AldaRecon.Import/Build("original","SYLWEN")` → `python tools/blender/u09_bow_live.py` (łuk/strzała/kołczan) → `U09SylwenKit.Run` (łuk w pięści, kołczan, BowString). Kontroler demo strzału: `U09ShotSeq.Controller`, nagranie `U09ShotSeq.Record`, kalibracja `U09ShotSeq.Calibrate`.
- Runtime: `Presentation/BowString.cs` (test `U09BowStringTests`); `ClassLoadouts.AutoGrip` – ścieżka kostek tylko dla dłoni z łańcuchem Bone_ pod kością dłoni (kandydaci), świat bez zmian.
- W grze nadal PF_U09_HERO_HUNTER; podmiana po ACCEPT_ART.

## CP052 · Legacy Purge B/B2/C (Claude, 17.12.2026)
- Partie CP052-B (sceny lab + Borin v1/v2 prefaby), B2 (siatki Borin v1/v2), C (13 baz U03) w `../DS_LEGACY_ARCHIVE/`; verify PASS; odzysk `python tools/ops/legacy_archive.py restore <BATCH>`.
- Build Settings 12 → 4. Testy EditMode 190/190, PlayMode 5/5 (5 testów scen lab usuniętych razem ze scenami – lista w docs/production/LEGACY_PURGE.md).
- Commit c8af3b6.

## CP051 · Rejestr kanoniczny + Legacy Purge A (Claude, 17.12.2026)
- Rejestr: sekcja `characters` w `reports/catalog/catalog_meta.json`; `python tools/production/canon.py build|check|gate <CHAR> --agent CLA|COD|reserve`. Rezerwacje `docs/production/reservations.json` (SYLWEN, ILMAR = CLA).
- Purge: `docs/production/LEGACY_PURGE.md` (metoda, partie, zablokowane z powodami). Partia CP052-A usunięta (38 plików, 51,4 MB), kopia `../DS_LEGACY_ARCHIVE/CP052-A` verify PASS, odzysk `python tools/ops/legacy_archive.py restore CP052-A`.
- Nowe: `tools/report/dep_audit.py`, `tools/unity/u09/U09DepClosure.cs`, `U09PurgePlan.cs`, `tools/ops/legacy_archive.py`, `tools/ops/guid_check.py` (linia bazowa: 2 pliki URP Settings z brakami sprzed partii).
- Otwarte: niezgodność tożsamości Ilmara (model elfki vs człowiek w danych).
- Testy: 193/193, 7/7. Commit 865bd77.

## CP050 · Kesh RECON v1 (Claude, 16.12.2026)
- Kandydat `Prefabs/Reconstruction/PF_U09_KESH_RECON_v1.prefab` (lokalny, gitignore; GUID 96271dc6458e88741811330b84570c02). Odbudowa: `sh tools/blender/u09_kesh_v1_build.sh` → Unity `U09AldaRecon.Import("KESH")` + `U09AldaRecon.Build("original","KESH")`.
- Nowe opcje cfg twarzy: `region_skin_only` (grzywka przed okiem), `lid_uv_island`, `lid_uv_scale` (szew UV przy kąciku), `fbx_scale` (FBX_SCALE_ALL dla SmartRig). Głębię oka mierzyć promieniem (powierzchnia y przy oku + 1,07·rad).
- Plansze: `HERO=Kesh PFX=KESH CLS=ROGUE WEAPON=dagger python tools/report/alda_boards.py <studio> <clips> <dir> <out>`.
- Znane: jasna smuga na prawym policzku pod okiem (do diagnozy), włosy niewydzielone, strój jedną siatką.
- Testy: test-unity PASS, EditMode 193/193, PlayMode 7/7. Commit 9ec4b3b.

## CP049 · Alda RECON v1 (Claude, 16.12.2026)
- Kandydat `Prefabs/Reconstruction/PF_U09_ALDA_RECON_v1.prefab` (lokalny, gitignore; GUID a82c89c72d83cc647a8ae3ba50e1eea5). Odbudowa: `sh tools/blender/u09_alda_v1_build.sh` → Unity `U09AldaRecon.Import` + `U09AldaRecon.Build` (AgentScripts ← tools/unity/u09).
- Narzędzie twarzy ogólne: `FACECFG=tools/blender/face_cfg/<hero>.json` dla `u09_borin_face.py` (Borin: bez zmiennej = stare wartości). Nowa postać: `u09_hero_prep.py` (punkty twarzy) → cfg → face → `u09_hero_face_tex.py` → `u09_hero_hair.py` (fbx_scale FBX_SCALE_ALL dla rigów Meshy/SmartRig).
- Awatar CF zostaje (awatar kandydata z Jaw/Eyes zapada pozę pod kontrolerem gry); oczy/szczęka sterowane kośćmi po nazwie.
- Znane: ślady łat na szacie bez włosów; różdżka w torbie w idle (przed i po); chłodna skóra; strój jedną siatką.
- Testy: test-unity PASS, EditMode 193/193, PlayMode 7/7. Commit f3bf018.

## CP048 · Borin v3 + limit portretów (Claude, 16.12.2026)
- Kandydat `Prefabs/Reconstruction/PF_U09_BORIN_RECON_v3.prefab` (lokalny, gitignore; GUID ba04a9aedf865c048a6c7b6698a02036). Odbudowa: `sh tools/blender/u09_borin_v3_build.sh` → Unity `U09BorinRecon.Import/Build("v3")` (AgentScripts ← tools/unity/u09).
- Wymaga lokalnie: `.local/borin/recon1/BORIN_RECON_v1.blend` (u09_borin_head.py) i `.local/meshy/heroes/tank_c/hair/HERO-TANK-C-HAIR_meshy.glb` (pobrany przez Meshy MCP, 0 kredytów; nie publikować).
- Warianty: włosy A (aktywne) / B (obiekt nieaktywny), hełm `HELM` (zamknięty) / `HELM_OPEN` (ModularOutfit, niezałożony) / bez hełmu.
- Portrety: `PortraitStudio.Step` twardy limit renderBudget; `PortraitHandle.SetHelmetVisible`, `PortraitIdentity.portraitHelmet`.
- Znane: drobne przerwy brody przy dużym otwarciu szczęki, odłamki zębów w kącikach ust, twarz w hełmie ciemna (cień hełmu – diagnoza w BORIN_ARMOR_DIAG).
- Testy: test-unity PASS, EditMode 193/193, PlayMode 7/7. Commit e707da5.

## CP047 · ONE GAME – ONE VISUAL QUALITY STANDARD (Claude, 16.12.2026)
- Standard jakości postaci: `docs/CHARACTER_GEOMETRY_STANDARD.md` § ONE GAME + skille ds-character-integration-gate / ds-visual-review / ds-living-portraits (sync-skills OK).
- Wzorce: `docs/production/VISUAL_GOLD_STANDARD.md` (+ rejestr statusów postaci slice), plansza `reports/U09/review/cp047/VISUAL_GOLD_STANDARD.jpg`.
- Katalog Meshy: `docs/production/MESHY_CATALOG.md` (105 zadań projektu, saldo 270, 0 kredytów wydanych; zadania prywatne z 07.2026 pominięte).
- Ryzyko IP do decyzji: DS_FROSTBLADE/DS_BODY (DSM), LDR-TROLL.
- Commity: 422dd2b, 2dbc6b5.

## CP046 · REKONSTRUKCJA POSTACI – audyt + Borin (16.12.2026, Claude, OPERATION CHARACTER RECONSTRUCTION)
- **Co:** audyt źródeł 137 prefabów (`docs/production/CHARACTER_SOURCE_AUDIT.md/.json`); izolowany kandydat `Prefabs/Reconstruction/PF_U09_BORIN_RECON_v2.prefab` (lokalny, gitignore jak źródła Meshy; odtwarzalny: `tools/blender/u09_borin_head.py` → `u09_borin_face.py` → `tools/unity/u09/U09BorinRecon.cs` Import/Build).
- **Dowód:** `reports/U09/review/cp046/BORIN_*.jpg/.mp4`, `A2_*.jpg`.
- **Braki:** v2 – smugi powiek, pęknięcia brody, skóra szara, krótkie włosy w siatce; nie w świecie (ART-004); dyrektywa urwana w D1.
- **Testy:** 191/7/0. **Commit:** ee45038. **Koszt:** ≈ 55,01 PLN (ESTIMATE), API 0, Meshy 0.

## CP045 · ŻYWE PORTRETY – VIS-05 (16.12.2026, Claude, OPERATION VISUAL OVERHAUL)
- **Co:** `PortraitStudio` – reakcje (low-HP, cast, śmierć, spojrzenie), mruganie tylko dla modeli z powiekami, kadr z animowanej pozy (tank), budżet `renderBudget` = 8 renderów/klatkę, animator klonu krokowany tylko przy renderze. A/B: `PortraitStudio.reactions`.
- **Dowód:** `reports/U09/review/cp045/CP045_LIVE_PORTRAITS_BEFORE_AFTER.jpg`; pomiar rajdu `reports/U09/data/portraits_cp045*.txt` (edytor, ESTIMATE).
- **Braki:** brak powiek/szczęki u bohaterów slice (Codex); build NOT RUN; siła reakcji – ocena właściciela.
- **Testy:** 191/7/0. **Commit:** 804ae4b. **Koszt:** ≈ 9,04 PLN, API 0, Meshy 0.

## CP044 · PODGLĄD WYPOSAŻENIA KLAS – VIS-D/E (16.12.2026, Claude, OPERATION VISUAL OVERHAUL)
- **Co:** `Presentation/ClassLoadouts` – broń U07 w gniazdach + klasowe klipy przez runtime AOC dla uzdrowicielki, łotrzycy, łowczyni i maga. **F6** przełącza, domyślnie OFF. Tank bez zmian.
- **Dane:** `Resources/Presentation/ClassLoadouts.asset`, przebudowa: AgentScripts/U09BuildLoadouts.cs `U09BuildLoadouts.Run` (po `python tools/anim_factory/install_library.py`). Klipy Mixamo tylko lokalnie.
- **Dowód:** `reports/U09/review/cp044/CP044_CLASS_LOADOUT_BEFORE_AFTER.jpg` (sonda U09LoadoutProbe Play → Arm(dir) → loadout.txt).
- **Granice:** pliki Codexa (Prefabs/Characters, Animation, Art/Equipment) nietknięte; podział per model i problemy potoku: `docs/production/VIS_CODEX_SUPPORT.md`.
- **Braki:** cięciwa/strzała, block/dodge/turn/stagger (brak stanów w kontrolerze Codexa), ujęcie z kamery gry 1080/1440 i wideo NOT RUN.
- **Testy:** 190/7/0. **Commit:** 7584e8a. **Koszt:** ≈ 28,75 PLN, API 0, Meshy 0.

## CP043 · VIS-01–04 HUD V2 (16.12.2026, Claude, OPERATION VISUAL OVERHAUL)
- **Dyrektywa:** zamrożenie mechanik; Claude = Technical Art Lead (DECISIONS.md, sekcja OPERATION VISUAL OVERHAUL). VIS-xx = etykiety na istniejącej roadmapie (UI-02/04/06).
- **HUD V2:** `SovHud` (układy A/B/C, frakcje crypt/kingdoms/tribes), `SovElements` (komponenty). Domyślnie wyłączony – `DsHud` bez zmian; F4 układ, F5 frakcja. USS w `Resources/UI/V2/`.
- **Kit:** ikony `python tools/local_ai/vis_ui_icons.py gen|pick id=B …` (FLUX przez gpu_guard, surowe lokalnie), ramki `C:/AI/ComfyUI_windows_portable/python_embeded/python.exe tools/ui/vis_frames.py` (numpy/scipy) → PNG + `SovHud_Kit.uss`.
- **Dowody:** sonda `U09VisHud` (Play → Arm(dir,"boss:death_king",45,6) → czekaj na vis_hud.txt; status hosta nie działa między przebiegami skryptu – sprawdzaj plik), plansze `tools/report/vis_hud_board.py <cap> reports/U09/review/cp043`.
- **Otwarte:** PD-003 (wybór właściciela), wydajność HUD V2 w buildzie NOT RUN, film Play Mode, font OFL (zgoda).
- **Testy:** 189/7/0. **Commit:** 5894162. **Koszt:** ≈ 21,25 PLN, API 0, Meshy 0.

## CP042 · PRZYCIĘCIA KLATEK – ISS-007 (16.12.2026, Claude, OPERATION U09 FINALIZATION)
- **Przyczyna:** `PortraitStudio` klonował Króla Śmierci z pelerynę PhysX `Cloth` (CapeClothRig) → `ClothScene.Update` 48–65 ms w 1. klatce walki, w każdym przebiegu buildu.
- **Naprawa:** `Strip()` usuwa `Cloth` z klonu portretu (flaga A/B `PortraitStudio.portraitCloth`). 1440p >50 ms 7 → 0, max 147 → 22/31 ms; 1080p pik przy Królu zniknął.
- **Narzędzia:** build `-dsProfile <dir>` (WalkPerf, okna 3 s), `build_perf.py --walk 900 --profile --no-sample`, `U09ProfileHitches`, `U09PortraitCloth` (Play → Arm(dir) → Status), `tools/report/hitch_board.py`.
- **Otwarte:** ISS-013 (P3) pik startowy 5–8 s i losowe oczekiwania sterownika. Średnie FPS AFTER zaniżone obciążeniem maszyny – przy wolnej maszynie warto powtórzyć walk 1440p.
- **Testy:** 189/7/0. **Commit:** 6935fbb. **Koszt:** ≈ 72,79 PLN, API 0, Meshy 0.

## CP041 · PARZYSTOŚĆ ŚWIAT/SYMULACJA – ISS-006 (16.12.2026, Claude, OPERATION U09 FINALIZATION)
- **Przyczyna:** XP zwykłej grupy: świat 1 (120), `ExpeditionRunner` 2 (240) → poziom 10 vs 11 przy Królu. „0/3” = stały seed sceny 26.
- **Naprawa:** `ExpeditionRunner.IsBoss/Tier/AutoLord` używane przez runner, `PartyRunner` i `EncounterView`; wartość skalibrowana (2). Świat 18/20, symulacja 165/200, 1× seed 26 zwycięstwo 157 s. Ekonomia 8 światów i M+4 bez zmian. Wariant XP 1 = **PD-011** (otwarte).
- **Narzędzia:** `U09ParityAudit.Matrix(seeds, base)`; `U09WorldParity` (Play → Arm(dir, "seedy", timeScale) → Status; zapis przy onFightStart, powtórki R1/R2/R3).
- **Testy:** 189/7/0; test ekonomii na 8 światach. **Commit:** b733069. **Dane:** `parity_cp041.json`, `docs/production/PARITY_CP041.md`. **Koszt:** ≈ 33,21 PLN, API 0, Meshy 0.

## CP040 · PRZEGLĄD RC (16.12.2026, Claude) – U09 OTWARTY
- `docs/production/RC_REVIEW_CP040.md`: werdykt RC TECHNICAL PASS z otwartymi decyzjami; P0 brak; rozliczenie dyrektywy CP033–CP040; warunki zamknięcia U09 dla GD (§4). Testy RC 187/7/0. **Commit:** 73cc7c7.
- **Sesja CP033–CP040 (16.12.2026, Claude):** 8 checkpointów opublikowanych (U09-CP033…CP040 w zakładce CLAUDE). Koszt sesji ≈ 162,62 PLN hipotetycznej wartości tokenów (3228,88 − 3066,26), API 0 PLN, Meshy 0; kumulatywnie 3228,88 PLN. Klucz Meshy: rotacja NIEPOTWIERDZONA. Wznowienie: `RESUME_CLAUDE.md`.

## CP039 · PEŁNY PRZEBIEG 1×, WYDAJNOŚĆ, P0–P3 (16.12.2026, Claude, faza G)
- **Przebieg 1×:** `tools/unity/u09/U09Playthrough.cs` (Play → Arm(dir, maxMinutes) → Status) – Cleared 10,3 min, konsola 0; dane `reports/U09/data/playthrough_cp039.json`.
- **Build:** `python tools/perf/build_perf.py --cp cp039` (pod gpu_guard) – 560/451/420 FPS (5/20/40), bez regresji vs CP029; `perf_build_cp039.json`; build lokalnie `.local/builds/U09_CP039`.
- **Próba balansu:** `U09KingSample.Run(seeds, seedBase)` (ExpeditionRunner, reguły świata, ~0,1 s/wyprawę) – Król Śmierci pierwsza próba 166/200; w świecie 0/3 → ISS-006 (P1), bez strojenia.
- **Lista:** `docs/production/RC_P0_P3_CP039.md`, `docs/production/issues.json` (ISS-006..012 otwarte, ISS-001 zamknięty).
- **Testy:** bez zmian kodu gry – test-unity CP038 (187/7/0). **Commit:** 602ef36. **Koszt:** ≈ 12,85 PLN, API 0, Meshy 0.
- **Następne:** CP040 – przegląd RC bez zamykania U09.

## CP038 · BRAMKI INTEGRACJI: PARTIA 2 SFX, CODEX NA SUCHO (16.12.2026, Claude, faza F)
- **SFX partia 2:** `SfxDirectorCore.Map` – Phase/Enrage/Summon/Victory/Wipe/telegraf + trafienia strzałą i w ciało; `FootFor` (kości dla nieumarłych; naprawa: jednostki lochu mają domyślną rolę Tank → wcześniej ciężkie kroki); `Fallback` dla nowych kluczy. Mapa `tools/audio/sfx_bank_map.json`, `python tools/audio/sfx_gate.py --tag cp038` (17/17 PASS), potem `U09SfxBank.Build`. Sonda `tools/unity/u09/U09SfxProbe.cs` (Play → Arm(dir, explore) → Status).
- **Codex:** `docs/ops/CP038_CODEX_GATE.md` – CF CP004 dae190f: zakres 0 FAIL, API bez dryfu, 4 konflikty (gpu_guard → main; ds-visual-review → połączyć). Lokalna referencja `refs/gate/codex-cf-cp004` (do usunięcia po integracji). INT-01 BLOCKED do pakietu CF-04 i akceptacji właściciela.
- **Znalezisko:** Wipe z Królem Śmierci w scenie świata drugi raz (181,8 s) – CP039, bez zmian balansu przed próbą.
- **Testy:** test-unity PASS – EditMode 187/187, PlayMode 7/7, konsola 0. **Commit:** 77e611f. **Koszt:** ≈ 15,66 PLN, API 0, Meshy 0.
- **Następne:** CP039 – pełny przebieg 1×, wydajność, lista P0–P3.

## CP037 · AMBIENT SAL, ŚWIATŁO SALA PO SALI (16.12.2026, Claude, faza E)
- **Ambient:** `Scripts/Runtime/Audio/Ambience` – `AmbienceProfiles` (nazwa sali → warstwy), `AmbienceCore` (przejście 2,5 s, −5 dB w walce, nakładka pętli 1,5 s o stałej mocy), `AmbienceDirector` (dodawany przez NecropolisDirector), `AmbienceBank` → `Resources/Audio/AMB_Necropolis.asset`. Klipy lokalne: `python tools/audio/amb_gate.py` (kopiuje z `../DS_AUDIO_FACTORY` do gitignorowanego `Audio/Ambience/Local`), potem `U09AmbienceBank.Build`. Kontrakt 7.3b.
- **Światło:** `tools/unity/u09/U09RoomLightTune.cs` (stare → nowe wartości w skrypcie). Dowód: `U09RoomWalk.cs` (Play → Arm(dir, settle) → Status; ten sam kadr ze starymi/nowymi wartościami) → `reports/U09/data/room_light_cp037.json`, plansza `tools/report/room_light_board.py`.
- **Pułapki:** edycja .cs w Assets podczas sondy przeładowuje domenę (przebieg tracony); Status musi szukać hosta przez `GameObject.Find` + refleksję (inny zestaw na każde wywołanie). Audyt w trybie edycji nie odpowiada grze.
- **Problemy do CP039:** płaska nieoteksturowana płaszczyzna widoczna z mostu; Plac/Schody nie zmierzone; sprzeczne statusy AMB_* u Groka.
- **Testy:** test-unity PASS – EditMode 185/185, PlayMode 7/7, konsola 0. **Commit:** 9a6164d. **Koszt:** ≈ 23,64 PLN, API 0, Meshy 0.
- **Następne:** CP038 – bramka integracji Codexa.

## CP036 · KAMERA WALKI V2, HUD A/B/C (16.12.2026, Claude, faza D)
- **Przyczyna:** w walce kamera liczyła środek drużyny z `runner.heroes` (agenci nawigacji), a walczące postacie przesuwa `EncounterView` – ognisko nad pustą posadzką.
- **`NecropolisDirector` (framingV2, domyślnie ON; false = CP032):** żywi aktorzy walki, marginesy x 0,06–0,94, wyśrodkowanie zbyt wysokiej drużyny, oddalenie do `MaxZoomOut` 1,7×, `SafeAreaForTheme` (B: lewa kolumna 0,22, bez dolnego paska).
- **Pomiar:** `tools/unity/u09/U09CamProbe.cs` (Play → Arm(dir, v2, 125) → Status; potem StopPlay.Run/Save), `tools/report/camera_board.py`. Motyw A: poza obszarem 76,5% → 2,6%, poza ekranem 68,4% → 0%. Uwaga: ścisły próg na granicy pasa liczy klatki „na krawędzi” (regulator trzyma tam najniższego bohatera) – używać `clear_*` (tolerancja 0,02). Dwa przebiegi „przed” różniły się mocno (4,5% vs 68% poza ekranem) – zależnie od tego, gdzie stanęli agenci.
- **HUD:** `U09HudCompare` (CP030) na bieżącej klatce → `CP036_HUD_THEMES_ABC.jpg`. PD-003 otwarta. Typografia (drobny dziennik/przyciski) odłożona do wyboru motywu.
- **Testy:** test-unity PASS – EditMode 182/182, PlayMode 7/7, konsola 0. **Commit:** 8cb38ad. **Koszt:** ≈ 14,44 PLN, API 0, Meshy 0.
- **Następne:** CP037 – świat i światło sala po sali, ambient.

## CP035 · TELEGRAFY, PANCERZ WIARY A/B/C, WŁÓCZNIA (16.12.2026, Claude, faza C)
- **Telegrafy:** `EncounterView.OutlineMesh` – kontur 0,16 m na promieniu (stożki z bokami), puls w ostatnich 25% castu; `EncounterView.telegraphOutline=false` = CP032. Kolor przez `MaterialPropertyBlock` tworzony leniwie (statyczny inicjalizator łamał EncounterView w Play Mode – test `CombatViewTypesInitialise`).
- **Pancerz wiary:** `CombatVfx.wardStyle` A (CP032) / B (pieczęć + smugi) / C (tarcze + pierścień), domyślnie A – **PD-010 otwarta, nie wybierać**. Materiał na osłonę, światło jako dziecko (wcześniej przesuwało osłonę do (0,1.2,0)). `PreviewWard` do dowodów.
- **Włócznia:** `SfxCue.delay`; trafienie po `SfxDirectorCore.SpearFlight` = 0,45 s (VFX używa tej samej stałej). Test `TheBoneSpearHitSoundsWhenTheProjectileLands`.
- **Dowody:** `tools/unity/u09/U09Cp035Vfx.cs` (Play → Arm(dir) → Status; zamraża walkę przy telegrafie ≥ 80%) + `tools/report/vfx_boards.py <dir> reports/U09/review/cp035`. Po nagraniach: `StopPlay.Run`, a po wyjściu z Play `StopPlay.Save` (inaczej timeScale 0 trafia do TimeManager).
- **Testy:** test-unity PASS – EditMode 182/182, PlayMode 7/7, konsola 0. **Commit:** 4b2e7eb. **Koszt:** ≈ 13,29 PLN, API 0, Meshy 0.
- **Następne:** CP036 – kamera (drużyna przy krawędzi kadru), HUD A/B/C (PD-003 bez zatwierdzania), typografia.

## CP034 · MIKS WALKI V2, AUDYT DŹWIĘKU, NAGRANIE A/B (16.12.2026, Claude, faza B)
- **Audyt (CP032):** `tools/audio/sfx_mix_audit.py <rec> <out.json> [--timeline] [--duck]` – z osi czasu dźwięków granych przez grę: gęstość, polifonia, powtórzenia, szczyt/RMS (mono 24 kHz, bez ważenia K), energia kategorii, czytelność sygnałów kluczowych (energia 400 ms vs reszta). CP032: 17/19 zamaskowanych, zamachy+trafienia 64% energii, +5 dBFS przed limiterem (identyczne pliki w jednym ticku).
- **Miks V2 (`SfxDirectorCore`, domyślnie ON, `SfxDirector.mixV2=false` = CP032):** trymy kategorii, duck −8 dB pod ostrzeżeniem / −6 dB pod głosem (atak 30 ms, puszczenie 250 ms, także na grających źródłach), ten sam klucz ≤ 2× w 30 ms (drugi +25 ms, `PlayDelayed`). Telegraf → `sfx.telegraph.warn` (kontrakt v1.1) z `Fallback` → `cast.shadow`. Liczniki: requested, droppedGap/Voices/Coincident, stolen, missing. CPU 0,015 ms/klatkę. Kontrakt §7.3a = tabela priorytetów.
- **Nagranie A/B:** `tools/unity/u09/U09Cp034Rec.cs` (Play → Arm(abs dir,"death_king",9000,8) → Status; `StopPlay.cs` wychodzi z Play i zapisuje `runInBackground=0`). Rdzeń‑cień z miksem CP032 widzi te same zdarzenia/pliki/jitter → `sfx_timeline.json` (V2) + `sfx_timeline_v1.json` + `sfx_duck.json`. Wynik: mediana −4,7 → +5,1 dB, zamaskowane 18/23 → 7/23, > −1 dBFS 0,025% → 0,002%.
- **Mux:** `py -3.12 tools/audio/mux_sfx_timeline.py <rec> <out.mp4> [--timeline ...] [--duck sfx_duck.json] [--voice-only <pub.mp4>]` – ścieżka `audioop` (45 s zamiast ~45 min; zgodna z wolną ±1 LSB). Lokalnie: `.local/cp034/CP034_DEATH_KING_SFX_{V1,V2}_LOCAL_1x_1080p.mp4` (do odsłuchu). Publicznie: `reports/U09/review/cp034/CP034_DEATH_KING_1x_1080p.mp4` (głos).
- **Walka w nagraniu:** porażka po szale (152 s; tank padł 153,7 s), druga faza wcześniej niż w CP032 (118,7 vs 122,2 s) – krawędź szału, pojedyncza próba; balans bez zmian. VFX w prawdziwej walce: 2 włócznie, 1 Pancerz, 2 modlitwy.
- **Problemy:** 3/23 sygnałów < 0 dB (telegraf przy 41,4 s zbiega się z kwestią bossa); włócznia: rzut −13,5 dB i trafienie jednocześnie (obrażenia natychmiastowe) → CP035 opóźni trafienie o lot 0,45 s; 5 kluczy z 1 plikiem; kadr w 120 s – drużyna przy górnej krawędzi, środek pusty (CP036).
- **Testy:** test-unity PASS – kompilacja, EditMode 180/180, PlayMode 7/7, konsola 0 (`test-unity-cp034.json`). Odsłuch NOT RUN.
- **Commit:** 1617c3f. **Koszt:** od raportu CP033 ≈ 39,23 PLN (hipotetycznie), API 0 PLN, Meshy 0.

## CP033 · PARZYSTOŚĆ KRÓLA ŚMIERCI, AI POZA NOWĄ, M+4 NA 60 SEEDACH (16.12.2026, Claude, dyrektywa GD „OPERATION VERTICAL SLICE MASTERY”, faza A)
- **Sesja:** osierocona blokada `claude` z 10.12 przejęta (`session.py end` + `start`; kopia `.local/session.lock.prev_2026-12-10.json`; jedyny `claude.exe` = bieżąca sesja). main = origin/main = 2b91363 na starcie. Codex aktywny we własnym klonie (Unity MCP → DS_CF_U09) – nie ruszany.
- **„M23” w raportach** = Mythic przy ekwipunku ilvl 23 (U09Parity), nie Mythic+23.
- **Diagnoza (U09ParityDiag, 120 sparowanych seedów):** Heroic 10%/43% (S/D) wynika z trzech reguł modelu uproszczonego: rampa ucieczki 0,8 s (na arenie ucieczka to próg: decyzja + droga ≈ 1,8 s; Nowa trafia łotrzyka 0,14 na N/H i 0,41 na M, rampa dawała 0,14/0,27/0,46), Rozpłatanie łotrzyka z rzutu backstabu (0,19 vs zmierzone 0,04), brak powrotu walczących wręcz po ucieczce. Krzywa zwycięstw to urwisko: 1 ilvl = 18–38 pp. Hipoteza „boss natychmiast zmienia cel na dystansowych” odrzucona – ciosy w dystansowych padają po śmierci tanka (faza wipe'u), reguła podejścia usunięta.
- **Konflikt z ekonomią (PD-009):** reguły kandydackie (`CombatTuning.simplifiedParity`, domyślnie **OFF**) dają Heroic 43/43, N10 37/33, M23 82/53, ale zrównoważony Władca < pasywny na 8 światach (2366 < 2525; z regułą podejścia 2046 < 2639). Model uproszczony domyślnie = CP032 bit w bit (22/10/0/1/66). Dane: `parity_diag_cp033_{before,parity_false,parity_true}.json`, wykres `review/cp033/CP033_PARITY_DEATH_KING.jpg`.
- **AI areny (COM-05):** `CombatSim` – dystansowi i kapłan trzymają się poza promieniem Nowej (`KeepOut` = 8,5 + ciało + 1,2 m, `InPointBlank`/`OutsidePointBlank`, `RefreshPointBlank` w `Move`), kapłan/mag nie zaczynają castu w promieniu (chyba że ktoś < 40% HP). Kapłan w zasięgu przy żywym tanku: 9,9% → 5,2% czasu (6 seedów M20), audyt 4 poziomów: 4,5–8,6% → 1,1–3,7%. Przełącznik sond `CombatTuning.pointBlankAwareness`. Audyt zachowań `U09AiBehavior`: bezczynność < 0,6%, brak celu < 0,6%, skupianie ~1,5%, kolejność zabijania 100%. Plansza `review/cp033/CP033_NOVA_POSITIONS_BEFORE_AFTER.jpg` (U09NovaMap + `tools/report/nova_map.py`).
- **M+4 (decyzja GD: większa próba):** U09CombatAudit 60 seedów – pozycjonowanie CP032 46/60 (77%; „8/12” było szumem), z poprawką 54/60 (90%). Balans bez zmian. Pliki `combat_audit_cp033_60{,_nokeepout}.json`.
- **Ekonomia:** model uproszczony bez zmian → test 4 światów PASS. Każda zmiana poziomu uproszczonego wymaga `U09EcoTune` na 8 światach (`[18,1,1,8,parity]`).
- **Koordynacja:** `docs/ops/REQUESTS_CP033.md` (Grok: R03 trafienia włóczni ≤ 0,5 s – jedyny FAIL CP032 to `SFX_BOSS_BONE_SPEAR_HIT_R02.wav` 0,8605 s; `commits` w AUDIO-CP018; partia 2; warianty; licencja per plik; sync. Codex: nowa gałąź od main, animacje z eventami). Kolejka integracji #1 zamknięta (0c40326). Grok HEAD 0d46fd3 (AUDIO-CP023 najnowszy raport), Codex HEAD d1483b9 (CF CP004, 29 plików niezacommitowanych).
- **Testy (rzeczywiste):** test-unity PASS – kompilacja, EditMode 177/177 (nowe `U09ParityTests` ×2), PlayMode 7/7, konsola 0 (`reports/U09/data/test-unity-cp033.json`). Wcześniejsze przebiegi: FAIL ekonomii przy włączonych regułach parzystości; FAIL nowego testu (liczył fazę po śmierci tanka) → przepisany na porównanie przed/po.
- **Commit:** 545715a (produkcja CP033).
- **Koszt:** CP033 ≈ 37,11 PLN hipotetycznej wartości tokenów do chwili raportu (3103,37 − 3066,26); API 0 PLN; Meshy 0 (saldo nie mierzone – NOT RUN). Korekta: CP032 = 94,07 PLN (opublikowano 77,80).
- **Następne (CP034, faza B):** audyt audio SfxDirector (zgłoszone/odtworzone/odrzucone, polifonia śr./maks., powtórzenia próbek, clipping/true peak, ostrzeżenia bossa), priorytety i kategorie miksu, nagranie walki przed/po miksie (lokalnie z SFX, publicznie bez SFX) – pokaże też poprawkę AI.

## CP032 · SCALENIE OPS, MCP, PRZERWANIA, DŹWIĘK WALKI, ŚWIATŁO, KADR, VFX (15.12.2026, Claude, U09-CP032 + RESUME)
- **Scalenie (zgoda GD/właściciela):** `integration/ops-cleanup-001` @ cce086d → `main` jako `0c40326` (merge --no-ff). Kopie: tagi lokalne `backup/main-before-cp032-merge` (ff20fc6) i `backup/integration-ops-cleanup-001` (cce086d). Konflikt tylko w wygenerowanym Production_Graph.html → ponowny render; graf 116 węzłów 0 ERROR; skille 29/29/29 OK; stany CP031 zachowane; skan sekretów czysty.
- **MCP:** Cursor (Grok, `~/.cursor/mcp.json`) ma tylko Mirli/soundbox; usunięte meshy, unity-editor-mcp, blender (do przywrócenia z `~/.cursor/mcp.removed_for_grok_2026-12-15.json`, klucz NIE zapisany — stary klucz Meshy właściciel unieważnia i generuje nowy). Codex (`~/.codex/config.toml`, kopia `.bak_cp032`): Unity MCP → `DS_CF_U09/Unity/DUNGEON SOVEREIGN` (było: projekt Claude'a). `python tools/ops/check_mcp_isolation.py` = OK.
- **Mr. Mak:** GROK czyta `../DS_AUDIO_FACTORY/reports/agents/GROK` (+ starsze OPS z `../DS_OPS_CLEANUP`), najnowszy AUDIO-CP023, 9 raportów; strony checkpointów Codexa mają raport techniczny (`r/tech/REPORT.html` + jego filmy); 226 linków / 0 zepsutych; 24 WAV + 9 MP4 poprawne (ffprobe). Otwarte: AUDIO-CP018 bez `commits` (do poprawy przez Groka).
- **Synchronizacja klonów:** `docs/ops/SYNC_PLAN_CP032.md` — Codex NIE scala main (18 konfliktów: kopie plików rozgrywki z CP027 w e7d2b25), tylko nowa gałąź od main + ścieżki CF; Grok: merge main z wersjami main dla plików z przeglądu.
- **Przerwania (COM-03/04):** `CombatSim.AssignInterrupt` przy starcie castu przydziela jednego kopiącego (gotowy cooldown, potem reakcja, potem id; w zasięgu +2 m), drugi tylko przy słabej koordynacji drużyny; casty priorytetu 1 przy jednym gotowym kopiącym są oszczędzane; `ResolveInterrupts` (po `React`) obsługuje zajętych (+0,25 s), spóźnionych, zmarnowane, nietrafione (fumble), przekazanie rezerwowemu. `InterruptDelay` = rozpoznanie 0,5–2,2 s (reakcja, wiedza o bossie) + własny cast (nowicjusze kończą) + podzielona uwaga. Cooldowny: kopnięcie 15 s, kontrzaklęcie 24 s, uciszenie 20 s. Szał bossa = casty nieprzerywalne. Pomiar (U09CombatAudit 12 wypraw): nowicjusze 67–86%, domyślni 88–93%, weterani 96–100% (było 98–100%). Testy `U09InterruptTests` (4).
- **Parzystość (COM-07/08):** `tools/unity/u09/U09Parity.cs` (pierwsza próba, ta sama drużyna/seed na obu poziomach; 9 komórek): wrogowie, Krąg i Pan Kości ±2 pp. Król Śmierci (120 seedów) uproszczony/szczegółowy: N10 22/22, H15 10/43, M17 0/0, M20 1/1, M20 s0,8 46/56, M23 66/43. Stare „100% vs 58%” = wyprawa 3 prób + 12 seedów. Strojenie CP031 bez zmian. Dane `reports/U09/data/parity_cp032*.json`.
- **Dźwięk (AUD-07):** `Scripts/Runtime/Audio/Sfx/` (SfxDirectorCore – mapowanie i budżet, SfxDirector – pula 32 źródeł, SfxBank), bank `Resources/Audio/SFX_Necropolis.asset` (budowa: `tools/unity/u09/U09SfxBank.cs` z gitignorowanego `Audio/Sfx/Local/`, wypełnianego przez `python tools/audio/sfx_gate.py` z DS_AUDIO_FACTORY wg `tools/audio/sfx_bank_map.json`). Bramka 57/58 PASS. Licencja `INTERNAL_PROTOTYPE_ONLY` → publiczne filmy BEZ SFX. Kontrakt v1.1 (§7 AUDIO_EVENTS_CONTRACT.md): okno preferowane + limit bezwzględny, decyzje DURATION_EXCEPTIONS, 28 kluczy, prośba o partię 2. Testy `U09SfxDirectorTests` (2).
- **Światło (ENV-02/OPS-04):** `Architect/View/CombatLighting.cs` przenika grupę `W_Throne/Lights_B_Combat` (zbudowaną w CP019, nigdy nie używaną) na czas walki w Sali Tronowej; ambient pokoju w scenie 0,26/0,28/0,32 → 0,34/0,33/0,32. Jasność kadru gry 0,058 → 0,174 (`tools/unity/u09/U09ThroneLight.cs`, Shot before/after).
- **Kadr (UI-04):** `NecropolisDirector.KeepPartyInSafeArea` (pas 27–86% wysokości), kamera skłania się tylko ku bossowi/elitom. W nagraniu bohater w pasie HUD 2,7% klatek.
- **VFX:** `Architect/View/CombatVfx.cs` (proceduralne URP Unlit + cząstki, nie podpinane pod aktorów – portrety ich nie klonują): włócznia + smuga + błysk + odłamki, złota osłona 5 s (krycie 0,12), filar modlitwy + błysk many. Dowód: `CP032_VFX_KIT_STAGED_*` = INSCENIZACJA (zdarzenia wstrzyknięte w prawdziwą walkę, `tools/unity/u09/U09VfxShowcase.cs`), bo w nagranej walce nie padła włócznia ani Pancerz.
- **Nagranie:** `tools/unity/u09/U09Cp032Rec.cs` (Play → Arm(dir,"death_king",9000,8)) + `python tools/audio/mux_sfx_timeline.py <dir> <z_sfx.mp4> --voice-only <publiczny.mp4>` (czysty Python, bez numpy; ~45 min przy obciążonym CPU). Wersja z SFX tylko lokalnie: `.local/cp032/CP032_DEATH_KING_SFX_LOCAL_1x_1080p.mp4` (do odsłuchu właściciela). Publiczna: `reports/U09/review/cp032/CP032_DEATH_KING_1x_1080p.mp4` (172 s, głos). Dane: `reports/U09/data/cp032_recording.json`, `cp032_recorded_fight_events.txt`.
- **Ekonomia Władcy (regresja testu i naprawa):** po przerwaniach z reakcją `U09WorldTests.TheEconomyRewards…` padał (2 światy 3/11: zrównoważony 478 < pasywny 530). Sondy `tools/unity/u09/U09EcoTune.cs` (`CombatTuning.normalCast`, `reactionScale` – domyślnie 1, tylko do sond): wynik na 2 światach jest niemonotoniczny (reakcja ×0,65 FAIL, ×0,8 PASS, ×1 FAIL) = szum; 8 światów (seedy 10..59): 3287 > 2649 > −977, odwiedziny 159 > 71 > 35. Test liczy teraz 4 światy (seedy 10/17/24/31: 1494 > 1264 > −454; ~2 min, Timeout 600 s); 8 światów trwa ~5–14 min, za długo dla suite. Dowód: `reports/U09/data/economy_probe_cp032.txt`.
- **Uwaga:** status nagrywarki po nazwie GameObject + refleksja (typy script-run są per przebieg); FrameRecorder po zakończeniu jest zniszczony (`rec` == null).
- **Testy (rzeczywiste):** test-unity PASS – kompilacja, EditMode 175/175 (nowe: 4 `U09InterruptTests`, 2 `U09SfxDirectorTests`; ekonomia na 4 światach), PlayMode 7/7, konsola 0 (`reports/U09/data/test-unity-cp032.json`). Pierwszy przebieg: 1 FAIL ekonomii (szum 2 światów) → pomiar, nie strojenie. runInBackground przywrócone na false (ProjectSettings bez zmian).
- **Commity:** 0c40326 (merge OPS), 3a91288 (Mr. Mak GROK/sync), 461229c (produkcja CP032), 59e5ba5 (dane raportu), + commit handoffu. Push zweryfikowany `git ls-remote`.
- **Raport:** `report_intel U09 --all` 0 ERROR / 0 WARN; Mr. Mak CLAUDE → U09-CP032 (2 filmy, 4 obrazy, 0 zepsutych linków); GitHub PASS: LATEST https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS/blob/main/LATEST.md · Release https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN_REPORTS/releases/tag/U09-CP032 (filmy publiczne bez SFX). Graf: COM-03/04/07, AUD-07, UI-04, ENV-02 = PARTIAL z U09-CP032 + dowody; 0 ERROR / 0 WARN.
- **Koszt:** CP032 ≈ 94,07 PLN hipotetycznej wartości tokenów (3066,26 − 2972,19); faktyczny dodatkowy koszt API 0 PLN; Meshy 0; kumulatywnie 3066,26 PLN (claude-fable-5-2 i gpt-6.3-astra bez cennika – NOT AVAILABLE).
- **Otwarte problemy:** (1) Król Śmierci parzystość H15 10/43 %, M23 66/43 % (krawędź many healera; uproszczony ma więcej śmierci od ciosów bossa); (2) M+4 domyślne 10/12 → 8/12 po przerwaniach – strojenie albo akceptacja; (3) w nagranej walce brak włóczni i Pancerza (VFX pokazane inscenizacją); (4) złota osłona mocno świeci w bloomie; (5) odsłuch SFX/głosów NOT RUN (lokalny film z SFX: `.local/cp032/CP032_DEATH_KING_SFX_LOCAL_1x_1080p.mp4`); (6) licencja SFX → publikacja tylko bez SFX do decyzji właściciela; (7) rotacja klucza Meshy (właściciel); (8) AUDIO-CP018 Groka bez `commits` (jedyny problem `mrmak_agents check`); (9) synchronizacja klonów Codexa/Groka czeka na nich (`docs/ops/SYNC_PLAN_CP032.md`); (10) test ekonomii trwa ~2 min.
- **Następne (CP033):** 1) COM-01 kontrakt zdarzeń walki (odblokowuje AUD-07 → TECH_PASS) + test aggro reset; 2) Król Śmierci: mana healera / dtps pod parzystość H15/M23 i decyzja M+4 (U09Parity, U09CombatAudit, U09EcoTune 4 światy po każdej zmianie); 3) COM-02 animacje rzutu włóczni i modlitwy; po dostawie Groka partia 2 SFX → `sfx_gate.py` → `U09SfxBank` → nagranie.
- **Wznowienie:** `python tools/session.py start claude` → `unity command --project-path "Unity/DUNGEON SOVEREIGN" editor status` → przeczytaj tę sekcję. Nagranie: `AgentScripts/U09Cp032Rec.cs` (kopie w `tools/unity/u09/`, AgentScripts gitignorowane). Przed test-unity zawsze CleanScene.

## CP031 · TRZECH AGENTÓW + PRAWDZIWE ROLE W WALCE (15.12.2026, Claude, dyrektywa GD-2026-12-15-003-A + MR MAK WORKSPACE UPDATE)
- **Role agentów:** Claude = Core Engineering, Gameplay & World, integracja `main`; Codex = Character & Graphics Factory (`../DS_CF_U09`); Grok/Cursor = Audio & Support Factory (`../DS_OPS_CLEANUP`, rola SUP). Workspace, własność plików, izolacja MCP, GPU/Meshy/Mirli, kolejka: `docs/ops/AGENT_WORKSPACES.md`, `docs/ops/path_ownership.json`, `docs/ops/INTEGRATION_QUEUE.md`. Kontrola gałęzi: `python tools/ops/check_branch_scope.py <AGENT> <branch>`; MCP: `python tools/ops/check_mcp_isolation.py` (maskuje sekrety).
- **Integracja Groka czeka na właściciela:** `integration/ops-cleanup-001` @ `cce086d` (worktree `../DS_INTEGRATION`, wypchnięta) = squash `ops/cleanup-001` na `2d4b317` + poprawki (prywatne ścieżki → `%USERPROFILE%` w 21 plikach, reguła 00 Cursora, instalator reguł, kolor SUP, AUD-07 SfxDirector (CLA) i AUD-08 pierwsza partia SFX (SUP) w grafie: 116 węzłów, 0 ERROR). NIE scalać bez zgody właściciela. Na main graf ma 114 węzłów.
- **Mr. Mak:** stały pasek 9 zakładek (`tools/mrmak_agents.py`, źródła `tools/mrmak_sources.json`, kontrakt `docs/ops/AGENT_REPORT_CONTRACT.md`, skill `ds-agent-reporting`); stare karty sprintów zarchiwizowane (ARCHIWUM, nic nie usunięte); `publish-workspace.py`/`report_intel` nie dodają zakładek. Blokada `PROJEKTY_AI/.ds_shared/mrmak_publish.lock` + CAS rejestru. EXE nietknięty.
- **Kontrakt audio dla Groka:** `docs/production/contracts/AUDIO_EVENTS_CONTRACT.md` (klucze sfx.*, formaty WAV 48 kHz, limity, pierwsza partia). Implementacja SfxDirector = AUD-07 (Claude) po scaleniu.
- **Walka (cc5c6e9):** audyt `tools/unity/u09/U09CombatAudit.cs` (12 wypraw × N/H/M/M+4 na arenie) znalazł: `BossAbility` kończył się na pierwszej zdolności wręcz poza zasięgiem → boss bezczynny i kitowany do limitu czasu (43 walki); healer bez many 26–31% walki; leczenie stałe niezależne od ekwipunku → M+4 0%. Naprawy w `CombatSim.cs`: `continue` zamiast `return false`; Kościana włócznia bossa po 2,5 s poza zasięgiem (LOS, `reachLostAt`); healer: oszczędzanie <45% many z priorytetem tanka, Pancerz wiary (tank <45%, −50% 5 s, cd 40 s), Modlitwa skupienia (+40 many, cd 75 s), `HealScale` = moc/moc bazowa. `CombatTuning`: mob 1,15/1,1, boss 1,8/1,25, uptime 1,0, heroicPower 1,26, mythicPower 1,58, keyPower 0,06 (LordPlan czyta je stąd). Wynik: 0 walk na limit czasu, OOM 4–10%, M+4 83%, drabina N/H/M (balance_matrix_cp031_tuned.json), zgodność poziomów (level_agreement_cp031_tuned.json), ekonomia aktywny > bierny > rzeźnik (economy_probe_cp031.txt).
- **Uwaga przy strojeniu:** ekonomia Władcy (U09WorldTests) zależy od „wywalczonych” wipe'ów na Normal i od mocy mobów; każdą zmianę balansu sprawdzaj `U09EcoProbe` + `U09Tune.ProbeProfiles` + `U09MPlusProbe`; `U09Balance.MatrixTagged/AgreementTagged` z własnym tagiem (nie nadpisuj dowodów CP028).
- **Testy:** test-unity PASS — EditMode 169/169 (5 nowych `U09RoleCombatTests`), PlayMode 7/7, konsola 0. Nagranie gry: `CP031_DEATH_KING_ROLES_1x_1080p.mp4` (167 s, 1×, `U09HudRec` Arm(dir,"Król",5400,6)) + dziennik `reports/U09/data/cp031_recorded_fight_events.txt` (`U09FightLog.cs`). runInBackground przywrócone (ProjectSettings bez zmian).
- **Graf:** COM-03, COM-05, COM-07, COM-08, ECO-02 → PARTIAL z U09-CP031, commitem i dowodami.
- **Otwarte problemy:** przerwania 98–100% skuteczne (za łatwe); Mythic szczegółowy łatwiejszy niż uproszczony dla regularnej drużyny (100% vs 58%); włócznia/Pancerz/Modlitwa bez animacji i VFX; sala tronowa ciemna, kamera w 122 s gubi drużynę pod HUD; izolacja MCP (Codex → projekt Claude'a; Cursor → Unity MCP Claude'a + Meshy MCP z kluczem jawnym tekstem w swojej konfiguracji — rekomendacja: rotacja klucza i usunięcie Meshy z Cursora; nie edytować cudzych konfiguracji bez decyzji).
- **Koszt:** CP031 ≈ 87,80 PLN hipotetycznej wartości tokenów; faktyczny dodatkowy koszt API 0 PLN; Meshy 0 (saldo 270, `get_balance` 15.12); kumulatywnie 2972,19 PLN.
- **Następne (CP032):** 1) przerwania z czasem reakcji i rotacją + test aggro reset (COM-03/COM-04), COM-01 kontrakt zdarzeń; 2) po zgodzie właściciela: scalenie integracji Groka i AUD-07 SfxDirector V1; 3) OPS-04/ENV-02 światło sali tronowej + UI-04 kadr kamery na drużynę.

## CP030 · PRODUCTION ATLAS V1 AKTYWNY: JEDEN HUD, PORTRETY 3D, GŁOS ZDARZENIOWY, TALKING HEAD (15.12.2026, Claude)
- **Production Atlas (czytaj przed każdym CP):**
  - Źródło prawdy: `docs/production/` (README, roadmap.json, state.json, decisions.json, issues.json, STATUS.md, Production_Graph.html, UI_DESIGN_SYSTEM.md, contracts/PORTRAIT_CONTRACT.md).
  - Narzędzie: `python tools/production/graph.py ready --owner CLA`, `show ID`, `set ID STATUS --cp U09-CPnnn --commit h --note ...`, `evidence ID pliki`, `check`, `render`. Skill `ds-roadmap-execution`. Reguła w AGENTS.md.
  - Atlas 112 węzłów + COM-11 (D-005) i SIM-10 (D-006). Decyzje otwarte: PD-003 kierunek HUD, PD-004 AA, PD-005/006, PD-007 odsłuch głosów; PD-008 ograniczenie: bez heraldyki Przymierza/Hordy z makiet Atlasu.
  - Stan po CP030: OPS-02, OPS-03, UI-01, UI-03, AUD-01 = TECH_PASS; UI-02, AUD-02 = ART_REVIEW; UI-06 = PARTIAL (fundament motywów na polecenie właściciela mimo GATE-01). Gotowe dla Claude: UI-04, AUD-03, COM-01, OPS-04.
  - Codex: CF-01 PARTIAL (NEEDS REPAIR), CF-02 PARTIAL contract_ready — stan scalony z `../DS_CF_U09/docs/production/CODEX_CF_CP004.json` (właściciel węzła wygrywa). Nie edytowałem klonu.
- **Skille:** nowe `ds-roadmap-execution`, `ds-living-portraits`, `ds-voice-events`, `ds-render-regression`, `ds-content-contracts`, `ds-character-integration-gate`; scalone: koordynacja zasobów → `ds-session-handoff`, dowody checkpointu → `ds-visual-review`; `ds-godot-test` = LEGACY. Kanon `skills/`, kopie przez `python tools/sync-skills.py` (`--check` = 0 dryfu).
- **HUD (UI-01/02/06):**
  - `Scripts/Runtime/UI/Hud/DsHud.cs` (UI Toolkit, PanelSettings w kodzie 1920×1080 match height), `HudModel.cs` (tylko odczyt runtime), `DsElements.cs` (komponenty). `NecropolisDirector` dodaje DsHud i VoiceDirector zamiast FantasyHud; `DsHud.ExclusiveHud` wyłącza FantasyHud / EncounterView.showHud / DungeonDemoHud. W grze 0 IMGUI / 1 UIDocument.
  - Motywy: `Resources/UI/DsHud_Common.uss` + `Themes/DsHud_Theme{A,B,C}.uss` + ramki `Themes/{A,B,C}/*.png` (`tools/ui/gen_hud_frames.py`, TECHNICAL PLACEHOLDER). Klawisze: Tab, F2, C, F3 motyw, L napisy PL/EN.
  - `DsHud.PointerOverUi` używane przez zoom kamery; test pick A/B/C PASS (`tools/unity/u09/U09UiPick.cs`).
- **Portrety (UI-03):** `UI/Portraits/PortraitStudio.cs` klonuje aktora ze świata na warstwę 31 (bez skryptów, kolizji, NavMesh, audio), pula RT, 1 rig/aktor, Normal co 2. klatkę, High co klatkę, Hidden = 0. `PortraitIdentity` dodawany w `PartyRunner` (bohaterowie, wrogowie, bossy). Kontrakt v1 + uzgodnienie z CF_PORTRAIT_CP004 Codexa (Blink LOD0, oczy Eye_L/R, szczęka wyłączona).
- **Głos (AUD-01/02):** `Audio/Voice/VoiceDirectorCore.cs` (czysta logika), `VoiceDirector.cs` (most zdarzeń CombatSim, AudioSource Dialogue, duck muzyki, zegar deltaTime/timeScale), `VoiceBank.cs`; dane `Resources/Voice/necropolis_lines.json` + `VB_Necropolis.asset` (budowa: `tools/unity/u09/U09VoiceBank.cs`; klipy w gitignorowanym `Audio/Voice/Local/`, w tym `Heroes/` skopiowane z reports/U08/audio/voices). `BossIntroSequence.playOnStart` wyłączany przez NecropolisDirector.
- **Dowody:** `reports/U09/review/cp030/` — HUD A/B/C/bez HUD na tej samej klatce (1080p, 1440p), Talking Head sekwencja, zbliżenie portretów, film `CP030_BOSS_VOICE_HUD_1x_1080p.mp4` (90 s, 1×, dźwięk w klatkach zdarzeń: intro 0 s, faza 38,5 s, przywołanie 64,7 s; symulacja deterministyczna — te same klatki w dwóch przebiegach). Nagranie: `U09VoiceRec.cs` (Play → Arm(dir, "death_king", 2700, 4)) + `tools/audio/mux_voice_timeline.py`.
- **Testy:** EditMode 164/164 (10 nowych `U09VoiceHudTests`), PlayMode 7/7, konsola 0 błędów. Odsłuch NOT RUN. PlayerSettings.runInBackground przywrócone na false po nagraniach.
- **Znane braki:** ramki i czcionka placeholder; mowa portretu = kiwnięcie (nie lip-sync); tylko Borin/Sylwen mają nagrania barków; jedna kwestia fazy z nagraniem; dużo pasków wrogów przy falach przywołań; sala tronowa ciemna; Painter2D (radialny cooldown) nie rysował — zastąpiony zasłoną.
- **Koszt:** CP030 ≈ 73,60 PLN hipotetycznej wartości tokenów; faktyczny dodatkowy koszt API 0 PLN; Meshy 0; kumulatywnie 2884,39 PLN (claude-fable-5-2 i gpt-6.3-astra bez cennika – NOT AVAILABLE).
- **Następne (CP031):** 1) UI-04 obserwacja 5 bohaterów; 2) AUD-03 rejestr profili głosu + linie dla całej drużyny (napisy bez nagrań do czasu PD-007); 3) COM-01 kontrakty zdarzeń walki → odblokowuje ARCH/COM. Po PD-003: UI-06 ramki/ikony produkcyjne. Osobny tor: OPS-04/ENV-01 światło sali tronowej.

## CP029 · KRYTYCZNA NAPRAWA GRAFIKI ŚWIATA (15.12.2026, Claude)
- **Z-fighting – przyczyna w geometrii:**
  - `tools/unity/u09/U09RenderAudit.cs` (`Run`) robi audyt trójkątów: pary powierzchni o tym samym zwrocie i Δd < 12 mm.
  - Przed: 2171 par / 3366 m². Po: 98 / 61 m².
  - Naprawa: `tools/unity/u09/U09WorldFix.cs`. Kolejność po każdej przebudowie sceny: `Geometry(true)` ×3, `Separate(true)` do zera, potem `Lighting()` i `HallRelight()`.
  - Metoda: graf konfliktów z kolorowaniem (poziom L → L×1,3 cm). Schody są nieruchome. 298 modułów przesuniętych (maks. 11,6 cm), 1 duplikat `PF_NK_Chain20` usunięty.
  - Pozostały przenikające się segmenty `Vault` oraz kilka `WallWindow`/`Balustrade`. Do przebudowy modułu w kicie.
  - Kamera: near 0,3 → 1,0 m.
  - Dane: `reports/U09/data/zfight_audit_cp029.json`.
- **Tekstury:**
  - `Scripts/Editor/EnvironmentArtPostprocessor.cs` rozpoznaje mapy normalnych po nazwie `*_Normal` z dowolnym rozszerzeniem. Wcześniej mapy NecroKit `.jpg` wchodziły jako sRGB Default.
  - Mapy danych (`_MS`, `_ORM`, `_Mask`, `_Occlusion`…) są liniowe. Anizotropia: 16 dla Floor/Stone/Trim/Marble, 8 dla pozostałych.
  - Reimport objął 218 tekstur.
- **Okluzja:**
  - `Cameras/OcclusionFader.cs` (przepisany) + `Cameras/OcclusionClass.cs`. Klasyfikacja: komponent → nazwa → geometria.
  - FLOOR/STAIRS/WALKABLE_PLATFORM/BRIDGE nigdy nie są ukrywane. Ukrywanie ma histerezę: `showMargin` 1,5 m, `hideDelay` 0,08 s, `showDelay` 0,45 s.
  - Nowy moduł, który klasyfikuje się źle, oznacz komponentem `OcclusionClass`.
  - Testy: `U09OcclusionTests` (5).
  - Ukrywanie jest natychmiastowe (ShadowsOnly), bez ditheringu.
- **AA:**
  - `Cameras/GraphicsProfile.cs` na Main Camera: SMAA High przy Render Scale 1,5. Zmienia asset URP tylko w runtime i przywraca go w `OnDestroy`. Plik `PC_RPAsset.asset` na dysku jest bez zmian (jego diff to dane prefiltra shaderów, nie moje).
  - Porównanie: `tools/unity/u09/U09AARec.cs`, dane `reports/U09/data/aa_compare_cp029.json`.
  - TAA jest najmiękkie i ma drganie jittera. MSAA wygładza tylko geometrię. Wybór AA czeka na decyzję właściciela.
- **Światło:**
  - Wolumeny Gate/Bridge/Rotunda: −0,25 EV, bloom ×0,55, próg 1,1. Światła architektury i efektów odbarwione.
  - Wielka Hala: `HallRelight` (wypełniacz 170, ciepłe 14, dusze 28). Balans ciepłe/niebieskie to decyzja artystyczna właściciela.
  - Profil tronu DSM (`U09_ThroneOfEternalWinter_DSM/…_Post.asset`) jest w `.gitignore`, więc zmiana tylko lokalna.
- **Wydajność:**
  - Polecenie: `python tools/perf/build_perf.py --cp cp029 --res 1920x1080,2560x1440`. Profil SMAA ×1,5, build development.
  - 1080p: 5 → 481 FPS (1% 218), 20 → 434 (204), 40 → 402 (182).
  - 1440p: 335 / 315 / 279 FPS.
  - GPU 1,6–2,7 ms, CPU ≈ 2 ms. 1% low lepsze niż w CP028.
- **Nagrania:** `tools/unity/u09/U09FlickerRec.cs`. Przed nagraniem: `Application.runInBackground = true` przez `script eval`. Po nim PlayerSettings przywrócone do 0 (sprawdzone).
- **Testy:** EditMode 154/154, PlayMode 7/7, konsola 0 błędów. Build PASS.
- **Codex:**
  - Stan: CP003 (`28d34f6`), lock `codex` aktywny w klonie.
  - Ork i trollka NIE są zintegrowane na main.
  - Warunki integracji: CP004 (osobny ubiór, palce, powieki), test w nekropolii, akceptacja modelu przez właściciela (ART-004).
  - Moje zmiany grafiki nie ruszają globalnych ustawień Quality/URP (profil per kamera).
- **Następne (Claude):**
  1. Sala modelowa w wysokim standardzie: trim sheets, ornamenty, nowe moduły Vault/Floor bez przenikania, według koncepcji właściciela.
  2. Dithering okluzji. Prześwietlenie pozostałych sal pod poprawne normalne. Optymalizacja cieni i LOD.
  3. HUD: ikony, portrety, mapa.

## CP028 · ŻYWY ŚWIAT, TRUDNOŚCI, EKONOMIA WŁADCY, HUD, BUILD (15.12.2026, Claude)
- **Świat:** `Combat/HeroWorld.cs`. Zawiera 120 bohaterów, 2 frakcje, 8 gildii, kolejki, drużyny z rolami, runy gildyjne, blokady tygodniowe oraz 3 lochy: gracza i 2 rywali. Bohater wybiera loch po szansie, łupie, prestiżu, reputacji i opinii. `HeroWorld.Standard(cat, plan)`. W scenie świat działa przez `View/WorldSimDriver.cs` (dzień na wątku roboczym co 20 s, HUD czyta wyłącznie migawki).
- **Trudność:**
  - `LordPlan.DifficultyRules` obejmuje Normal/Heroic/Mythic, klucze Mythic+ i afiksy. Bramki odblokowań są w `LordDomain.CheckUnlocks`.
  - Stałe balansu są w `CombatTuning` (`CombatSim.cs`). Zmieniaj je tylko z pomiarem `tools/unity/u09/U09Balance.cs`: `Matrix`, `Season` i `Agreement`.
  - Dane: `reports/U09/data/{balance_matrix,lord_season,level_agreement}_cp028.json`.
- **Ekonomia Władcy:** przychód = esencja odwiedzających + dusze poległych. Koszty: utrzymanie i wydany łup (`PartyExpedition.lootSouls`). Reputacja zależy od jakości wyzwania (`LordReport.Reputation`). Wynik sezonu 28 dni: zrównoważony ≈ 500 dusz, bierny 360 (8% ruchu), rzeźnik −218.
- **HUD:** `View/FantasyHud.cs` (IMGUI, proceduralne tekstury 9-slice, układ 1920×1080 skalowany do wysokości). `NecropolisDirector` sam dodaje HUD i świat. Klawisze: Tab = HUD, F2 = świat, C = kronika. Stary HUD `EncounterView` jest wyłączany, gdy działa `FantasyHud`. Kamera ustawiona na 20 m.
- **Wydajność:**
  - Pomiar: `Dev/PerfHarness.cs` uruchamiany w buildzie z `-dsPerf N -dsSeconds S -dsOut plik`.
  - Polecenie: `python tools/perf/build_perf.py [--skip-build] [--long 600]` (build do `.local/builds/U09_CP028`, wspólna blokada GPU, nvidia-smi i licznik procesu).
  - Wynik (development, 1080p): 5 → 569 FPS (1% 160), 20 → 449 (141), 40 → 416 (136).
  - Ograniczeniem jest CPU (≈ 2 ms). Cienie dają ≈ 800 draw calls, a scena ma 7–15 M trójkątów.
  - Sesja 10 min z 40 bohaterami: 439 FPS, pamięć stabilna. Ten przebieg wykonano starszym harnessem, więc czas GPU z niego jest nieważny.
- **Blokada GPU:** `tools/local_ai/gpu_guard.py` bierze `../.ds_shared/gpu_heavy.lock` (wspólna z klonem Codexa) oraz lokalne blokady obu kopii. Zwalnia wyłącznie blokady z własnym PID.
- **Testy:**
  - test-unity: EditMode 149/149, PlayMode 7/7, konsola 0 błędów.
  - `U09WorldTests` (6 testów) trwa ok. 30 s; jego `SetUp` resetuje `CombatTuning`.
- **Nie commitowane (nie moje):** zmiany URP/Graphics/UnityConnect w ProjectSettings i Settings, materiały Troll/U07/VFX, krasnolud, QG Mage/Warrior, U09_ModularGate_C, U08 jsonl. `runInBackground` w PlayerSettings przywrócony do 0.
- **Codex:** U09-CF CP003 (`28d34f6` w klonie). Bazy orka i trollki z Meshy, 92 kredyty, saldo **270**. Na main niezintegrowane. Problemy według Codexa: ubiór w siatce, palce, powieki.
- **Następne (Claude):**
  1. CP029 World Quality: sala modelowa (Wielka Sala lub Krypta) w wysokim standardzie, materiały PBR, trim sheets, światło bez maskowania; audyt URP uzgodniony z Codexem.
  2. Optymalizacja według pomiaru: cienie, LOD monumentów, instancing; potem ponowny `build_perf.py`.
  3. HUD: ikony zdolności, portrety z modeli, panel budowania, mapa świata; synchronizacja zdarzeń walki z animacją.

## CP027 · MONUMENTALNA NEKROPOLIA + PRZESTRZENNE AI (14.12.2026, Claude)
- **Świat:** `Scenes/Dungeon/U09_Necropolis_World.unity` (+ `_NavMesh.asset`), budowany skryptem `tools/unity/u09/U09Necropolis.cs` (`U09Necropolis.Build(render)`). Scala 4 sceny U09 (Brama na początku układu; Most (0, 4.8, 140); Rotunda (0, 4.8, 426.7); Tron (102, 4.8, 426.7) obrót 90°) oraz nowe sale: Wielka Hala (y 9.6, z 35–111), skrzydło Ossuarium (x −74..−34), Przedsionek, Sanktuarium (kopuła żebrowa) i łączniki. NavMesh: wszystkie 10 sal osiągalne, plac→tron 568 m. Bramy w `NecropolisWorld.gates` (zamknięte obiekty i przeszkody wycinające NavMesh).
- **Runtime:** `NecropolisWorld` (sale z nazwami z layoutu, bramy z blokad, skórki przeciwników Meshy, mgła i światło per sala, streaming), `NecropolisDirector` (start wyprawy, kamera 2.5D, zoom kółkiem, Q/E obrót, Spacja pauza, 1/2/4 tempo, Tab HUD), `Cameras/OcclusionFader`, `PartyRunner` w trybie świata (`world`, `catalog`, `prefabs`, `lordPlan`).
- **Walka:** `Combat/ArenaGrid.cs` (siatka z NavMesh i kolizji, A*, LOS, strefy), `CombatSim` z poziomem szczegółowym (`UseArena`) i uproszczonym (wspólne reguły `DecisionDelay`, `ErrorChance`, `DodgeChance`), `EncounterView.spatial` (ruch postaci z pozycji symulacji, kształty telegrafów), `HeroClasses.cs` (9 klas, 23 specjalizacje), `Loot.cs` (165 przedmiotów, BiS, need/greed), `LordPlan.cs` (plany, trudność, LordReport).
- **Wyniki:** Play Mode — wyprawa Cleared (324 s czasu gry, 640 m). Porównanie Władcy `reports/U09/data/lord_strategies_cp027.json`: Normal za łatwy (0 porażek przy każdym planie), Heroic pokazuje naukę (xxW), na Mythic Król Śmierci jest nie do pokonania. Ekonomia dusz faworyzuje plan bierny → do strojenia.
- **Testy:** EditMode 143/143 (nowe `U09SpatialCombatTests`, 8 testów), PlayMode PASS, konsola 0 błędów.
- **Zastępcze / znane braki:** HUD OnGUI (TECHNICAL PLACEHOLDER); Pan Kości = FROST_KNIGHT ×1,45; skórki Meshy lokalne (gitignore) → na innej kopii modele zastępcze; build Windows 5/20/40 NOT RUN; brak nagrania ręcznych decyzji Władcy.
- **Następne kroki (Claude):** (1) balans trudności i ekonomii Władcy + nagranie ręcznych decyzji; (2) build Windows 5/20/40 w nekropolii z pomiarami; (3) fantasy HUD i dźwięk; potem symulacja świata MMORPG (roster, gildie, wybór lochu według reputacji) i audyt ustawień grafiki uzgodniony z Codexem.
- **Koszty CP027:** ≈ 109,52 PLN hipotetycznej wartości tokenów (kumulatywnie 2671,49 PLN), faktyczny dodatkowy koszt API 0 PLN, Meshy 0 kredytów (saldo 362).

## GD REVIEW CP025 · VERTICAL SLICE, KRASNOLUD C → B, MATERIAŁY, ANIMATION FACTORY (11.12.2026, checkpoint 26)
- **Dyrektywa:** GD REVIEW CP025 (7/10): produkcja równoległa (CHARACTER / WORLD / GAMEPLAY), pierwszy reprezentatywny vertical slice, krasnolud C bliżej masy i twarzy B bez nowego „D”, mniej wydatków Meshy (CP026: 0 kredytów, saldo 362), bez dokupowania kredytów.
- **Vertical slice „Nekropolia”** (Architekt → przycisk „Vertical slice”, scena `U05_DungeonArchitect`):
  - układ `ArchitectDemoLayouts.VerticalSlice` – 10 połączonych pomieszczeń, blokady: dźwignia `gate_open`, Ossuarium, pieczęć, pokonanie Pana Kości;
  - `Scripts/Runtime/Combat/CombatSim.cs` (deterministyczny, Dt 0,1 s): zagrożenie (mnożnik tanka 4,5, prowokacja), mana uzdrowicielki, przerwania, uniki przed telegrafami, fazy, wściekłość po 150 s, przywołania, wola Władcy (budżet wyprawy 3: posiłki / wzmocnienie / pułapka);
  - `PartyExpedition.cs`: drużyna 5 (Borin, Alda, Kesh, Sylwen, Ilmar), łup need-before-greed (moc +1,2 %, HP +1 % na ilvl), porażka → odpoczynek → powtórka (maks. 3, reakcje +0,14);
  - `Architect/View/EncounterView.cs` – walka w Play Mode, telegrafy półprzezroczyste, HUD (boss z paskiem rzucania, drużyna z maną, panel Władcy, dziennik); `PartyRunner.simulateCombat`, bohaterowie slice = prefaby U09 (TANK_C_MOD, HEALER, ROGUE, HUNTER, MAGE);
  - nagranie: `tools/unity/u09/U09SlicePlay.cs` (`Open`, `Record(outDir, timeScale)`), wynik Cleared 211,7 s, deterministyczne;
  - testy: `Tests/EditMode/U09CombatTests.cs` (6).
- **Krasnolud C:**
  - masa B: `u09_tankc_assemble.py` krok `apply_mass` (zmienna `MASS`, użyto 1,5 → maks. 4,2 cm; głowa/dłonie/stopy bez zmian); wynik `.local/u09/cp026/tankc`, `U09MODC.Src` wskazuje cp026;
  - metal: `tools/art/u09_metal_wear.py <dir> T_HERO_TANK_C_` (idempotentny, oryginały `*_orig.png`; dla hełmu/naramienników szacowana maska metalu) – uruchamiać po każdym buildzie asemblera, przed `U09MODC.Import`;
  - `ModularOutfit` zachowuje wszystkie poziomy Mesh LOD ciała (`BodyLodCount`, test EditMode);
  - atak młotem: `U09HammerProfile.cs` → `reports/U09/data/anim_qa/profile_hammer_shield.json` (wybrany „sword and shield slash (4)”, OVERHEAD, PASS; combo unosi tarczę – do oceny);
  - wspólny kontroler: bieg `UAL_Jog_Fwd_Loop` (WARN) → `Jog_Fwd_Loop` z UAL1_Standard (PASS); osierocony override tanka naprawiony (`U09AocJogFix.cs`), mapowanie w `U09MODC.TankClips`;
  - strażnik klipów `U09AnimGuard.cs` → `controller_guard.json`: 51 kontrolerów, 0 FAIL, 8 WARN (DS/DSM/QG – cudze lub do naprawy klipów).
- **Koszt renderowania:** `U09Perf.cs` → `reports/U09/data/perf/CP026_tank_c_crowd.json` (ok. 70 draw calli i 0,77 mln trójkątów z cieniami na postać; 40 postaci 25,6 ms w edytorze) → potrzebny atlas materiałów.
- **Standard:** `docs/HAIR_BEARD_FITTING_STANDARD.md` (punkty charakterystyczne, procedura, progi odbioru; stan wdrożenia).
- **Testy:** EditMode 135/135, PlayMode 7/7, konsola 0 błędów.
- **Koszt:** CP026 ≈ 68,87 PLN hipotetycznej wartości tokenów; faktyczny dodatkowy koszt API 0 PLN; kumulatywnie 2561,97 PLN; Meshy 0 kredytów (saldo 362).

## GD REVIEW CP024 · MODULARNY HERO-TANK-C, ANIMATION FACTORY, MR. MAK (11.12.2026, checkpoint 25)
- **Dyrektywa:** GD REVIEW CP024 (7,5/10): ModularOutfit przyjęty technicznie, cięty pancerz i broda nie są wzorcem. Nowa kolejność: koncept → niezależne referencje → ciało bazowe → niezależne części → dopasowanie w Blenderze → rig/skin/sockety → animacje → LOD → art review.
- **HERO-TANK-C MOD** (ART REVIEW REQUIRED; prefab `Prefabs/Characters/Heroes/PF_U09_HERO_TANK_C_MOD`, scena `Scenes/Characters/U09_ModularGate_C.unity` – obie lokalne):
  - ciało bazowe Meshy (przeszywanica, spodnie, buty) z rigiem: `.local/meshy/heroes/rig/HERO-TANK-C-BASE.fbx`;
  - części Meshy (napierśnik, taszki, naramienniki, karwasze, rękawice, nagolenniki, trzewiki, broda, włosy) w `.local/u08/mesh/TANKC-*`; hełm z CP023 w `.local/u09/cp025/helm`;
  - asembler `tools/blender/u09_tankc_assemble.py ... fit|build [ONLY] [SKIP]` (wynik `.local/u09/cp025/tankc`, logi fit/build.log); import i stany `tools/unity/u09/U09MODC.cs` (Import, Lod, Anim, Stills);
  - broda: skala 1,25 × szerokość żuchwy, otwór ust na Hd.z + 0,23·hl, `drop_light` usuwa szare płaty; włosy: skala per oś, warkocz obrócony do tyłu, `hair_cap` (czepiec skóry);
  - `ModularOutfit.Piece.hides` – hełm chowa włosy (test EditMode);
  - **żuchwa = `mixamorig:LowerFace`**: importer Humanoid automatycznie mapował kość „Jaw” i klipy bez krzywych szczęki opuszczały podbródek o 10,29°; po zmianie nazwy 0,00°. Lip-sync budować na LowerFace bez mapowania Humanoid;
  - włosy/broda bez mapy normalnych (plamy w Unity), Metallic 0, Smoothness 0,22;
  - LOD: Unity Mesh LOD z importera (LOD0 137 318 → 1 045); ciało pod ModularOutfit traci LOD (jedna podsiatka z LOD0) – do poprawy;
  - AOC `Animation/U09/AOC_U09_HeroTank_SS.overrideController` (idle, chód, bieg, cios, czar, trafienie, śmierć; klipy miecz+tarcza dla młota – tymczasowo).
  - **Znane problemy:** sylwetka mniej masywna niż B i inna twarz (decyzja właściciela), ząbki czepca przy uszach, szczelina bokobrodów.
- **Animation Factory:** `tools/unity/u09/U09AnimQA.cs` + `tools/anim_factory/qa_report.py` → `reports/U09/data/anim_qa/` – 312 klipów: PASS 274 / WARN 36 / FAIL 2.
- **U05 flaky naprawiony:** `PartyRunner` ustawia `Time.maximumDeltaTime = 0,1 / timeScale` w trakcie wyprawy (limit dotyczy czasu nieskalowanego); test nekropolii 180 s; diagnoza `reports/U09/data/qa/U05_flaky_diagnosis.json`.
- **Mr. Mak:** jedna zakładka na checkpoint, panel projektu `reports/overview`, biblioteka modeli (`reports/catalog`, rendery `U09CAT.cs`; z argumentem `only` zapisuje `tech_partial.json` – scal ręcznie do `tech.json`, format jedna linia na model).
- **Meshy:** CP025 180 kredytów, saldo 362 (get_balance 11.12.2026), rejestr zgodny.
- **Testy:** EditMode 128/128, PlayMode 7/7, konsola 0 błędów.
- **Koszt:** CP025 ≈ 172,83 PLN hipotetycznej wartości tokenów; faktyczny dodatkowy koszt API 0 PLN; kumulatywnie 2493,10 PLN.

## NOCNA PRODUKCJA MESHY (10.12.2026, checkpointy 16–18)
- **Zakres:** Meshy Premium przez MCP w ramach kredytów subskrypcji (bez doładowań, bez płatnego API poza abonamentem). Każde zadanie trafia do `reports/U09/data/meshy/meshy_ledger.jsonl`.
- **Wynik:** 55 assetów, wszystkie ART REVIEW REQUIRED, bez ACCEPT_ART.
  - Przywódcy ras: 12 (`LDR-*`).
  - Crypt Lords: CRYPT-002..007, w tym Void Lord z ref6.
  - Stwory: 12 (`CRE-*`).
  - Zbrojownia: 17 rekwizytów (`ARM-*`).
  - Drużyna U08 jako bohaterowie Meshy: 5 (`HERO-*`).
  - Stan w Unity: zobacz `reports/U09/data/night/NIGHT_PRODUCTION_RESULTS.json` i `ASSET_MANIFEST.csv`.
- **Potoki:**
  - Postacie: referencje nano-banana-pro (przód i tył, T-pose, bez broni i długiej tkaniny) → `multi_image_to_3d` meshy-7 PBR → `check_rigging` → `rig_model` (mixamo, palce) → `tools/blender/u09_meshy_rig_extract.py` → `tools/unity/u09/U09LDR.cs` (`ImportKind`).
  - Rekwizyty: `image_to_3d` meshy-7.1 + tekstura meshy-7 → `tools/unity/u09/U09ARM.cs`.
- **Licencja:** wyniki Meshy nie są CC0. Źródła są w `.local/meshy/`, a binaria w Unity są w gitignore (`Art|Prefabs/Characters/{Leaders,Creatures,Heroes}`, `Art|Prefabs/Equipment/U09`). Warunki komercyjne sprawdza właściciel.
- **Raport nocny:**
  - `python tools/meshy/night_production_data.py U09` tworzy `reports/U09/data/night/*`;
  - `python tools/meshy/night_report.py U09` tworzy samodzielny HTML w `reports/U09/review/night/`;
  - `report_intel` kopiuje oba wyniki do paczki REVIEW.
- **Do zrobienia (backlog):**
  - separacja szat i peleryn jako osobnych siatek Cloth (LDR-HELF/WELF/UNDEAD, CRYPT-002/004/007, ARM-SHOULDERS);
  - sockety broni;
  - rig wraitha;
  - skrzydła gargulca;
  - palce TANK (kości bez nazw).

## KONTYNUACJA U09 · INTEGRACJA DSM (10.12.2026, checkpoint 19)
- **Dyrektywa:** „U09 CONTINUATION: INTEGRATION, ART POLISH & LIVING WORLD” (P0 Death Sovereign Meshy). Bez regeneracji ciała, peleryny i ostrza DS (0 kredytów Meshy w tym etapie; saldo 723).
- **DSM = jeden prefab `PF_U09_DSM_Armed`** (lokalny, gitignore):
  - ciało Meshy 150k z rigiem mixamo i palcami;
  - peleryna HP zdecymowana do 14k: UV i haft 4K zachowane, skin na szkielet DSM (`tools/blender/u09_dsm_assemble.py`), Unity Cloth (`CapeClothRig`) z kapsułami ciała i sferą podłogi;
  - miecz Meshy 24k + LOD1 na `WeaponGrip` (chwyt z klipów źródłowych);
  - materiał v2 (`tools/art/u09_dsm_textures.py`): ciemna królewska stal, granat, srebrny ornament, lodowa emisja.
- **Death:** `GroundContact` (runtime) skinuje na CPU próbkę wierzchołków ciała tylko w stanie Death i podnosi biodra do podłogi. Pomiar: min y ciała −0,04 m (przed: −0,30 m). Peleryna ląduje na podłodze (wcześniej znikała: Cloth bez kolizji). Dowód: `reports/U09/review/meshy/ds/DSM_v3_*`.
- **Sala Tronowa z DSM:** lokalna scena `Scenes/Dungeon/U09_ThroneOfEternalWinter_DSM.unity` (gitignore; śledzona scena tronu zostaje z DS v2). Buduje ją `tools/unity/u09/U09ThroneDSM.cs` (`Setup(0.29, 53.26, 52.85, 0.3, 0.62)`).
  - Siad: `GroundContact.lifts` unosi biodra o 0,29 m (tron wyższy niż krzesło klipu); `FootPlant` (IK dwóch kości) stawia stopy na stopniu.
  - Wstanie: autorski `Boss_ThroneStand.anim` przez `AOC_U09_DSM.overrideController` (klip biblioteczny „Sitting” był statyczny). Koniec wstawania przechodzi w blokadę stóp, biodra 13,45 m = Idle, bez skoku. Miecz zostaje wbity (`WeaponGrip.plantWorldLock`), a korzeń schodzi 0,31 m na stopień.
  - `BossIntroSequence`: nowe pola kroków `activate`/`deactivate`/`summon`/`moveTo`; crossfade w sekundach (`CrossFadeInFixedTime`).
  - Timeline 36 s: 3 kwestie PL/EN (INTRO, PHASE, SUMMON), muzyka OST-003 z duckingiem, aura lodu, przywołanie 4 nieumarłych (`SummonGroup`, wynurzenie + błysk), Command, CombatStance.
  - VFX: `PF_VFX_U09_FROSTAURA`, `PF_VFX_U09_SUMMON` (proceduralne, `U09ThroneDSM.BuildFrostVfx`).
  - Filmy: `reports/U09/review/meshy/ds/DSM_throne_intro_{PL,EN}.mp4` i plansza `DSM_throne_intro_board.jpg`.
- **Raportowanie (sekcja 9):**
  - `tools/consistency_check.py` wykrywa sprzeczności intel ↔ fakty; wynik trafia do `report_intel` (`data/consistency.json`, tabela w 14_OPEN_TASKS);
  - etapy assetów: source/optimized/imported/rigged/animated/tested/art;
  - nazwa znanego miecza zastąpiona neutralnym określeniem w aktualnych dokumentach (bez przepisywania historii Git).
- **Znane ograniczenia DSM:**
  - na początku wstawania kolana unoszą się (~0,5 s);
  - w szerokich ujęciach jasne światło sceny rozjaśnia zbroję;
  - peleryna na neutralnej scenie szaroniebieska; do decyzji przyciemnienie bazy.
- **Status:** ART REVIEW REQUIRED. ACCEPT_ART nadaje właściciel.

## GD REVIEW CP023 · MODULARNY HERO-TANK-B, DS 3 m, WYSOKOŚCI (10.12.2026, checkpoint 24)
- **Ocena GD CP023: 8/10.** Wpisy GD + AGENT CP024 w `docs/DECISIONS.md`, checklista w `docs/BACKLOG.md` („U09 CP024 · modularny bohater”), standard w `docs/CHARACTER_GEOMETRY_STANDARD.md` („Modularny bohater: separacja wyposażenia”).
- **Wzorzec modularny HERO-TANK-B MOD** (`tools/blender/u09_modular_hero.py`, Blender CLI; wejście: rig HERO-TANK-B + ciało bazowe HERO-TANK-B-BASE z `.local/meshy/heroes/rig/`, wyjście `.local/u09/cp024/mod/`):
  - kompletne ciało (skóra, koszula, spodnie, buty) + 15 osobnych części pancerza na wspólnym szkielecie: CUIRASS, PAULDRON_L/R, MAIL_L/R, BRACER_L/R, GAUNTLET_L/R, BELT_TASSETS, CUISSES, GREAVE_L/R, SABATON_L/R; broda jako osobna siatka;
  - segmentacja: dominująca kość + kopuła naramiennika; cięcie naramiennik/napierśnik po złotym obszyciu (mapa metallic, region growing); scalanie wysp < 40 ścian, usuwanie odpadów < 12;
  - spaw szwów UV przed decymacją 0,5 (inaczej kolce); naramienniki ważone Shoulder 0,55 / Arm 0,45 (sztywne);
  - maska zakrytego ciała: promień 6 cm na zewnątrz / 5 cm wstecz, erozja 3 pierścienie względem ciała bazowego;
  - `parts.json`: `body_slots` (dopasowanie submeshy po liczbie trójkątów), `left_x_sign`, tekstury BODY/ARMOR (BaseColor, Normal, MetallicSmoothness).
- **Unity:** `Runtime/Characters/ModularOutfit.cs` (Equip/Unequip/Swap/SetSlot/SetLoadout; widoczne ciało jako jeden submesh); import `tools/unity/u09/U09MOD.cs` (`Import`, `Stage`, `Stills`, `Record`) → `PF_U09_HERO_TANK_B_MOD` (gitignore, Meshy). Awatar Humanoid 55 kości, Jaw + LeftEye/RightEye. Scena `U09_ModularGate.unity` (gitignore). Testy `U09ModularOutfitTests` 3/3.
  - Trójkąty widocznego ciała: bez zbroi 60 000 / częściowy 41 307 / pełny 17 254; cała postać 115 614 (brak LOD).
- **Dowody:** `reports/U09/review/modular/CP024_MODULAR_TANK_B_{three_states,closeups,segmentation}.jpg`, wideo `CP024_MODULAR_TANK_B_states.mp4` (ruch + zmiana części na żywo).
- **Tymczasowe:** młot i tarcza osadzone statycznie (ESTIMATE, docelowo WeaponGrip); hełm `SM_HERO_TANK_HELM` niedopasowany do głowy MOD; brak LOD.
- **Znane wady:** poszarpany brzeg brody (wycięta z ciała); szczelina naramiennik–kołnierz przy opuszczonym ramieniu; nacięcie maski pod pachą (stan częściowy); cienkie „płetwy” na końcach kołnierza.
- **DS 3 m:** 3,000 m anatomicznie (wizualnie 3,027 m); tron, IK dłoni, peleryna, miecz, NavMesh, intro sprawdzone (`U09DS3M.cs`, plansza `reports/U09/review/ds3m/DS_3m_throne_BEFORE_AFTER.jpg`).
- **Wysokości:** pomiar z zapisanych prefabów (`U09HGT2.cs`, `heights_ssot_cp024.*`): 31 PASS / 15 PASS (ESTIMATE) / 7 ESTIMATE / 4 LOCKED. Płeć `f` dla LDR-GOBLIN, HELF, TROLL, UNDEAD, WELF; DS `estimate_race: human`.
- **Uczciwy audyt bramki v3** (`rig_repair_v3_audit.*`): 0/35 ponad tolerancję, ale surowy wzrost w strefie sztywnej 18/35 (maks. +0,036), szersza metryka twarzy wyższa w 9/35. Raport nie podaje już „0 regresji” bez zastrzeżenia.
- **Testy CP024:** test-unity PASS (EditMode 128/128, PlayMode 7/7, konsola 0). Pierwszy pełny przebieg: FAIL flaky `U05ArchitectPlayTests.PartyClearsTheNecropolisThroughTheSecretPassage` (TIMEOUT) — przechodzi osobno i w ponownym pełnym przebiegu; zapis w `qa.json`, log `.local/u09/cp024/test-unity_run1_flaky.json`.
- **Koszty:** CP024 ≈ 98,18 PLN (hipotetycznie wg cennika API); faktyczny dodatkowy koszt API 0 PLN; projekt kumulatywnie 2320,27 PLN. Meshy: 45 kredytów, saldo 542.
- **Publikacja:** produkcja `7f8d25b`, dane raportu `db7b9a4`; `report_intel` 0 ERROR / 0 WARN (REVIEW.zip 26,8 MB / 251 plików, VIDEOS.zip 68,4 MB); GitHub Reports `U09-CP024` PASS (Release z REVIEW.zip, VIDEOS.zip, raportem nocnym, wideo CP024 + 480p, SHA256SUMS). Raport nocny bez filmu CP023 (LATEST ONLY).
- **Status:** ART REVIEW REQUIRED. Właściciel ocenia kierunek podziału części i proporcje ciała bazowego przed powieleniem na 9 klas. ACCEPT_ART nadaje tylko właściciel.

## GD REVIEW CP022 · BRAMKA V3, HEŁM TANK-B, STAWY GŁOWY, WYSOKOŚCI, LATEST ONLY (10.12.2026, checkpoint 23)
- **Ocena GD CP022: 7/10.** Wymagania P0 i tabela wysokości w `docs/DECISIONS.md` (wpis GD + wpis AGENT CP023).
- **Wycofanie wadliwej naprawy głowy CP022.** Twarz była gorsza w 31/35 modeli. Trzy przyczyny w `Editor/RigidRegionRepair.cs`:
  - wygładzanie przypinało tylko koronę;
  - żuchwa i dolna twarz Meshy są ważone na obojczyki i Spine1 (chronione regułą barków);
  - promień 0,75 długości głowy był za mały.
  Poprawki: przypięcie wszystkich sztywnych wierzchołków, tryb 3 (R 1,1), ochrona tylko łańcucha ramienia, bez kości `*_twin`.
- **Bramka v3** (`tools/unity/u09/U09RIG2.cs`): żadna strefa sztywna nie może się pogorszyć (> przed × 1,10 + 0,01); szyja przejmuje zgięcie tylko bez wzrostu szczytu.
  - Wynik: 0/35 gorsza twarz lub korona. Głowa: 19 zastosowanych, 13 odrzuconych (wagi źródłowe), 2 niepotrzebne, 1 pominięta (GARGOYLE – fałszywe wykrycie). Płyty: 10.
  - Mediany: korona 0,088 → 0,047, górna twarz 0,260 → 0,218, dolna 0,297 → 0,232.
  - Dane `reports/U09/data/pose/rig_repair_v3.json`; plansze `CP023_RIG_GATE_V3_headturn_{1,2,3}of3.jpg` (źródło | CP022 | CP023).
- **HERO-TANK-B hełm** (`tools/unity/u09/U09HELM.cs`, siatka `SK_HERO_TANK_B_HLM`, gitignore): maska podhełmowa + twarz sztywne z głową, pas szyi 0,30, ochrona barków i metalu.
  - Przebicia widoczne (obrót A/B, −35°, +30°): 36/47/30/36 → 0. Dane `helmet_tank_b.json`.
  - **Wada znana:** rąbek naramiennika i fałdy napierśnika podążają za głową w skrajnych pozach (zrośnięta geometria → osobne siatki, P0-4).
- **Stawy głowy:** `tools/blender/u09_rig_head_fix.py` (move/twin) dla LDR-DWARF, CRE-GARGOYLE, CRE-ICE-CONSTRUCT; kopie oryginałów w `.local/u09/rigfix/backup/`. Twarz krasnoluda nadal pęka na nosie (broda zrośnięta; naprawa głowy odrzucona przez bramkę).
  - LDR-OGRE: kości `HeadL_twin`/`HeadR_twin` + `Runtime/Characters/MultiHeadRig.cs` (25 % ruchu na głowie głównej, rozsynchronizowanie); test `U09MultiHeadRigTests`.
- **Wysokości – jedno źródło prawdy:** `Data/Races/race_heights.json` → `RaceHeightTable` (runtime), `RaceHeightSync` (`Sync`, `For`; buildery `RaceStagingBuilder`, `U02CharacterBuilder`), `tools/local_ai/u03_produce.py`, `U09LDR`, `U09HGT2`.
  - Dane ras zsynchronizowane (bez `Race_Dwarf` – praca innego agenta). Prefaby ±2 %; ESTIMATE: CRYPT-002…006, CRE-ARMORED-ELITE, CRE-UNDEAD-GUARD; DS bez zmian (decyzja GD); BODY-Dwarf nietknięty.
  - Dane `heights_ssot_cp023.{csv,json}`; plansze `SCALE_{races,units}_CP023_BEFORE_AFTER.jpg`.
- **HeadPosture:** `HeadPostureProfile` (Humanoid, SmallFolk, Brute, Creature, Boss) w `Data/Characters/HeadPosture/`, przypisane do 36 prefabów (`U09HPP.cs`). Korekta wygasa w Attack/Cast/Hit/Death i tagu `HeadFree`; `Hold`/`Release` dla dialogu. Testy `U09HeadPostureProfileTests` 3/3.
- **Raporty LATEST ONLY:** `intel/latest.json`, pola `cp`/`status` w `media.json`, `intel/media_policy.json`, `data/checkpoints.json`; aliasy kategorii mediów; raport nocny wskazuje bieżące filmy. Link ART-005 naprawiony; różnica 0,02 PLN = suma zaokrąglonych wierszy (2130,22) vs total (2130,20), teraz brana z total.
- **Wideo:** `reports/U09/review/rigrepair/CP023_BEFORE_AFTER_helmet_heads_posture.mp4` (Play Mode, BEFORE góra / AFTER dół; TANK-B, LDR-OGRE, LDR-HUMAN, CRE-FROST-KNIGHT; `U09CP23VID.cs`).
- **Testy CP023:** test-unity 5/5 PASS (EditMode 125, PlayMode 7, konsola 0). Koszty: U09 1061,79 PLN (Opus) + 0,02 PLN (Haiku); CP023 ≈ 91,89 PLN; projekt 2222,09 PLN; faktyczny dodatkowy koszt API 0 PLN; Meshy 0 kredytów (saldo 587).
- **Status:** ART REVIEW REQUIRED. ACCEPT_ART należy do właściciela.

## GD REVIEW CP021 · RIG, POSTAWA GŁOWY, SKALA, SZTYWNE STREFY (10.12.2026, checkpoint 22)
- **Kredyty Meshy (9):** saldo końcowe CP020 (723) odczytano o 09:38:12Z, 2 s przed trzema zadaniami `animate_model` DSM (Sit to Stand, Stand to Sit, Chair Sit Idle, 3 × 3 kredyty). Rejestr `reports/U09/data/meshy/meshy_ledger.jsonl` kończył się na CP019; uzupełniony o CP020 i CP021 (CP021 127 kredytów, saldo 587). CP022 nie użył Meshy.
- **Pochylenie głowy:**
  - Przyczyna: `AC_DS_Humanoid_Test` odtwarzał klipy `SK_OrcMale` na wszystkich ludzkich postaciach (głowa 38–47° w dół). Pozy bind są poprawne.
  - Nowy `Animation/U09/AC_U09_Hero_Shared.controller` (te same stany i parametry) z kopiami klipów Quaternius UAL (CC0) w `Animation/U09/HeroShared/` z wypalonym rootem (oryginały obracają ciało o ~180°).
  - `Runtime/Characters/HeadPosture.cs`: LateUpdate, zakres −20…+12°, 40 % korekty na szyję; testy `U09HeadPostureTests` 4/4.
  - Wynik (17 postaci): Idle 38,3° → 11,8°, Attack 47,2° → 9,9°. Audyt: `tools/unity/u09/U09POSE.cs`, dane `reports/U09/data/pose/pose_audit_*.json`.
  - Kontroler i `HeadPosture` przypisane do 35 prefabów Meshy (gitignore); `HeadPosture` także w DSM (kontroler DSM bez zmian). `U09LDR` robi to automatycznie przy imporcie.
- **Skala:** `U09LDR` liczył wysokość z `Renderer.bounds` (AABB importera ~1,2× za duży), więc prefaby Meshy były za niskie o 6–47 %. `tools/unity/u09/U09HGT.cs` mierzy wypaloną siatkę (`Audit`, `FixScale`, `Board`); po korekcie odchyłka 0,0 %. Plansze `reports/U09/review/scale/SCALE_*_{BEFORE,AFTER}.jpg`.
  - **Do decyzji:** dwie tabele wysokości (dane ras / `U09LDR` kontra M/K w `tools/local_ai/u03_produce.py`).
- **Sztywne strefy:** `Editor/RigidRegionRepair.cs` + `tools/unity/u09/U09RIG.cs` (`Run`, `RunGate`, `RunHeadOff`), stills `U09RIGVIS.cs`.
  - Wynik w `SK_<prefab>_EQR.asset` obok FBX; FBX nietknięte; idempotentne.
  - Korona p95 mediana 0,102 → 0,000 (28/35 < 1 %); głowa 0,302 → 0,224; płyty barków (18 modeli) 0,236 → 0,090.
  - Wizualne QA: naprawa głowy odrzucona dla HERO-TANK (broda) i LDR-DWARF (staw głowy przy szyi); oba mają naprawę barków. Dane `reports/U09/data/pose/rig_repair.json`.
- **Dowody** (`reports/U09/review/rigrepair/`, gitignore): `CP022_BEFORE_AFTER_rig_head_scale.mp4` + `_contact.png` (Play Mode, BEFORE góra / AFTER dół), `RIG_REPAIR_heads_{1,2,3}of3.jpg`, `RIG_REPAIR_shoulders_{1,2}of2.jpg`, `RIG_REPAIR_closeups_BEFORE_AFTER.jpg`, `attempts/` (FAIL brody). Scena wideo `U09_RigRepairGate.unity` jest lokalna (`U09CP22VID.Stage/Record`).
- **Standard:** `docs/CHARACTER_GEOMETRY_STANDARD.md`: naprawy wagami TYMCZASOWE; sekcje: naprawa sztywnych stref, kontrole rigu/skali/animacji, twarz (Jaw, oczy, 15 wizemów, `face_rig`).
- **Testy CP022:** test-unity 5/5 PASS (EditMode 106, PlayMode 7, konsola 0). Koszty U09 969,90 PLN (Opus) + 0,02 PLN (Haiku); CP022 ≈ 50,7 PLN; projekt łącznie 2130,20 PLN; faktyczny dodatkowy koszt API 0 PLN.
- **Status:** ART REVIEW REQUIRED (ruch, naprawy, skala); HERO-TANK-B nadal kandydat.

## GLOBAL CHARACTER EQUIPMENT STANDARD · niezależna geometria wyposażenia (10.12.2026, checkpoint 21)
- **Standard:** `docs/CHARACTER_GEOMETRY_STANDARD.md`, sekcja EQ.
  - Klasy RIGID / SKINNED / CLOTH.
  - Nakrycia głowy: osobna siatka na `Head` socket i kompletna głowa pod spodem.
  - Progi EQ-GATE, kolejność napraw, podział elementów w produkcji Meshy, narzędzia.
  - Wpisy także w ART.md, BACKLOG (lista napraw P1–P3) i DECISIONS.
- **Runtime:**
  - `HeadgearMount`: `Equip` / `Unequip` / `Swap`, `conflicts` (pełna część kontra wariant pod hełmem), `IsRigid`;
  - `VisorHinge`;
  - `EquipmentRigidity`;
  - `Dev/HeadTurnProbe` (QA, opcja `restBase`).
  - Testy `U09HeadgearTests` 4/4.
- **Audyt (35 rigów Meshy):** `tools/blender/u09_equipment_audit.py` (Blender 5.3, `-- <out> <fbx...>`) i `tools/art/u09_equipment_classify.py`.
  - Wynik: `reports/U09/data/equipment_audit.{csv,json}`, plansza `reports/U09/review/equipment/EQ_audit_head_board.jpg`.
  - Nakrycia RIGID: 15 FAIL, 1 NEAR-RIGID (CRYPT-006 2,1 %), 0 PASS.
  - Naramienniki: 17 FAIL (p95 10–41 %).
- **Demo HERO-TANK:**
  - **Próba w Blenderze** (FAIL): pod hełmem nie ma czaszki.
  - **Ciało bez hełmu, v1** (multi-image): FAIL, skorupa hełmu z tyłu głowy. Plik v1 zachowany w `.local/meshy/equipment/HERO-TANK/`.
  - **Ciało v2** (meshy-7.1, przód): referencja `.local/meshy/heroes/refs/HERO-TANK_nohelm_front.png`, rig `.local/meshy/heroes/rig/HERO-TANK-B.fbx`.
  - **Hełm:** rekwizyt meshy-7.1 (`HELM_TANK_meshy.glb`), dopasowany przez `tools/blender/u09_helmet_fit.py` (0 przecięć, pitch 4°, mediana szczeliny 3,3 cm).
  - **Unity:** `U09LDR.ImportKind("Heroes", …, "HERO-TANK-B")`, potem `U09EQ.Import`. Powstają `PF_U09_HERO_TANK_B` (z `HeadgearMount`) i `PF_U09_HELM_TANK`, wszystko w gitignore.
  - **Scena:** `U09EQ.Stage`, następnie `Stills` i `Record`; `U09_EquipmentGate.unity` jest lokalna.
  - **Koszt Meshy:** 3 × image-to-image, multi-image, 2 × image-to-3d, 2 × rig. Razem 127 kredytów z planu (saldo 714 → 587); nic nie dokupiono.
- **Dowody** (`reports/U09/review/equipment/`):
  - `EQ_HERO-TANK_BEFORE_AFTER_rest.jpg`, `EQ_HERO-TANK_BEFORE_AFTER_headturn.jpg`;
  - `EQ_HERO-TANK_gate.mp4` i `_contact.png`;
  - `attempts/` (2 × FAIL), `audit/` (rendery per model), `stills/`.
- **Ograniczenia:**
  - Mimika: NOT AVAILABLE (brak blendshape'ów i kości szczęki w modelach Meshy).
  - HERO-TANK nie ma przyłbicy; `VisorHinge` sprawdzony tylko w teście.
  - Naramienniki HERO-TANK-B nadal są wtopione (backlog P2).
  - Wspólny `AC_DS_Humanoid_Test` na bohaterach Meshy mocno pochyla głowę w Idle / Attack / Cast. Błąd retargetu istniał wcześniej; segment obrotu głowy w wideo startuje dlatego z pozy spoczynkowej.
  - Skala prefabów bohaterów z `U09LDR` liczona jest z bounds SkinnedMeshRenderer w edytorze (h0 2,0–2,25 zamiast 1,64), więc bohaterowie są niżsi niż `H`. Ten błąd też istniał wcześniej.
- **Testy CP021:** test-unity 5/5 PASS (EditMode 102, PlayMode 7, konsola 0); `report_intel` 0 ERROR / 1 WARN (stary odnośnik ART-005); koszty U09 919,22 PLN (Opus) + 0,02 PLN (Haiku), łącznie projekt 2079,53 PLN, faktyczny dodatkowy koszt API 0 PLN.
- **Status:** ART REVIEW REQUIRED. Właściciel akceptuje głowę bez hełmu (nowy element, ART-004), hełm RIGID oraz decyzję o zastąpieniu starego HERO-TANK.

## KRYTYCZNA POPRAWKA GD · PELERYNA DSM + BRAMKA ANIMACJI (10.12.2026, checkpoint 20)
- **Peleryna (bez regeneracji Meshy):** `tools/blender/u09_dsm_cape_refit.py` (Blender 5.3, `-- <body_rig.fbx> <cape_hp.fbx> <out> --theta_panel 104 --theta_hem 92`), wynik r3 → `Art/Characters/Unique/DeathSovereignM/SK_DSM_Full_Rig.fbx` (gitignore; poprzedni w `.local/u09/cape_refit/before/`).
  - Kołnierz z klamrami na barkach i szyi, peleryna pod naramiennikami, panele poniżej bioder odchylone do tyłu, 14k tri.
  - Mapa swobody Cloth (kolor R wierzchołków) wypiekana per unikalna pozycja cząstki (`tools/unity/u09/U09CapeRefit.cs` Reimport → Apply): 6798 cząstek, 1068 przypiętych, błąd kolejności 0,0000 (`U09CapeProbe`).
  - `CapeClothRig`: kapsuły ramion (`armColliders`), `fitLimbs` (kapsuły kończyn nie zawierają spoczynkowych cząstek), `freedom`/`freedomPos`.
- **Animacje:** własny kontroler `Animation/U09/AC_U09_DSM.controller` (`tools/unity/u09/U09DSMAnim.cs`: `Build`, `ImportMeshy`, `Finalize`, `GripKnees(0.10, 0.18, 0.34, 0.05)`); `AC_U09_DS_V2` bez zmian; `AOC_U09_DSM` bez nadpisań.
  - Meshy Animation Library na rigu DSM (zadanie rigu `01a25d70…`, akcje 53/57/33, 9 kredytów): `Art/Animation/Library/Meshy/DSM/` (gitignore), źródła `.local/meshy/Death_Sovereign/anim/`, strip `tools/blender/u09_anim_strip.py`.
  - ACCEPT_TECH: ThroneSit = Chair Sit Idle, ThroneStand = Sit to Stand, ThroneSitDown = Stand to Sit, Block = great sword blocking, bieg = chód ×1,6, Summon = OneHand, Speech/Command = PlantedOneHand.
  - REJECT (z powodami w intel `animations.json`): Rest (teleport), statyczny „Sitting” (kolana), blocking (2)/(3), bieg z paczki magicznej, DrawSword (brak pochwy), PlantedOneHand w Summon.
  - `WeaponGrip`: `plantHandLock`, `plantFollowKnees` + `plantKneeRef`, `plantOffset` / `plantOneHandOffset`, `plantBlendSpeed` 2,4, `Snap()`; `BossIntroSequence` snap chwytu przy cięciu, stan przemowy to `Speech` (wcześniej błędne `Boss_Speech`).
  - Sala Tronowa: `U09ThroneDSM.Setup(0.25, 53.45, 52.97, 0.22, 0.42)`; korzeń przechodzi nad stopy w 4,05–5,6 s (stopy dryf <0,1 m).
- **Bramka:** `tools/unity/u09/U09AnimGate.cs` (scena `U09DSN.Stage` → Play → `Run` → `Status`), arkusze `python tools/anim_gate_sheet.py <dir>`; wyniki g1–g4 w `.local/u09/anim_gate/`.
- **Dowody** (`reports/U09/review/meshy/ds/`): `DSM_cape_fit_AB.jpg`, `DSM_cape_fit_closeups.jpg`, `DSM_beauty_seated_standing.jpg`, `DSM_stand_v4_v5_AB.jpg`, `DSM_throne_intro_v5_{PL,EN}.mp4`, `DSM_anim_review_reel.mp4`. Skrypty ujęć: `U09DSMShots.cs`, `U09DSMReel.cs`.
- **Testy CP020:** test-unity 5/5 PASS (editor, kompilacja, EditMode, PlayMode, konsola); `report_intel` 0 ERROR / 1 WARN (stary odnośnik ART-005 w migawce ART).
- **Ograniczenia:** metryka `knee_over_feet` myli stopy złączone z rozchodzeniem kolan (ocena wzrokowa na planszy AB); skoki harnessu na granicach segmentów; przejście wstanie→przemowa obniża biodra ~7 cm.
- **Status:** ART REVIEW REQUIRED (peleryna r3, lista animacji, intro v5). ACCEPT_ART nadaje właściciel.

## Zrobione w U09
- **Necropolis Kit i biblioteka kamienia CC0:**
  - 9 monumentów TRELLIS z izolowanych referencji;
  - cztery lokacje GD: Gate v2, Throne v3 (warianty A/B/C), Bridge v2, Rotunda v2;
  - NavMesh, kamery strategiczne i bohaterskie;
  - przed/po tą samą kamerą w `reports/U09/unity/compare/`.
- **Standard Production Intelligence:**
  - `docs/REPORTING_STANDARD.md`;
  - generator `python tools/report_intel.py U09`;
  - dane ręczne w `reports/U09/intel/*.json`.
- **Death Sovereign:**
  - rig Humanoid: `tools/blender/u09_ds_rig.py` oraz `tools/unity/u09/U09DS.cs`;
  - prefaby `PF_U09_DeathSovereign_v1_Rig(_Armed)`;
  - animowany na tronie (Throne v3);
  - wideo Play Mode: `reports/U09/unity/ds_rig/`.
- **HumanMale:** wideo Play Mode potwierdza poprawne nogi. Zgięcie z U08 było artefaktem próbkowania edytora.
- **Git:** audyt sekretów w historii (wynik w intel U09-GIT). Historii nie przepisywano, zgodnie z decyzją właściciela.

- **Death Sovereign v2 (addendum):**
  - osobna peleryna na kościach (CapeSpring);
  - greatsword v2 z gripem, socketem i IK dwóch rąk (WeaponGrip, tryb Curve sterowany krzywymi klipów);
  - 16 dedykowanych klipów `Boss_*` + `Boss_Locomotion`;
  - DS siedzi na tronie w `U09_ThroneOfEternalWinter`; `BossIntroSequence`: wstaje → kwestia → moc → przywołanie, PL/EN.
  - Wideo: `reports/U09/unity/{ds_v2,ds_boss_anim,throne_demo}/`. Wersja z muzyką tylko w `.local/u09/throne_demo/` (prawa nieustalone).
- **Testy regresji PlayMode:** `U09CharacterRegressionPlayTests` 2/2 PASS.
- **Raportowanie (korekta właściciela):**
  - `python tools/report_intel.py U09 --all` aktualizuje Mr. Mak (zakładka U09 + karta z 21 sekcjami), REPORT.html, MD/JSON/CSV, ZIP i `reports/history/cumulative/`;
  - paczka INTERIM: `exports/review/DUNGEON_SOVEREIGN_U09_REVIEW.zip` + `_VIDEOS.zip`;
  - nowy plik `SESSION_BOOTSTRAP.md`.

- **Korekta krytyczna animacji (decyzje właściciela 09.12: DS-CAPE-V2 i DS-ANIMATION mają REJECT_ART):**
  - przyczyny i naprawy opisane w `docs/ANIMATION_AUDIT.md` (sekcja U09);
  - `AvatarTPose` (Editor): referencja Avatara w pozie T, bez ruszania siatki;
  - rig v3 (`SK_DeathSovereign_v3_Rig.fbx`, `--cape-v3 1`);
  - prefaby `PF_U09_DeathSovereign_v3` (A: `CapeChain`) i `_v3_ClothB` (B: `CapeClothRig`, Unity Cloth);
  - scena A/B `Scenes/Lab/U09_CapeAB.unity`; skrypt `tools/unity/u09/U09CapeAB.cs` (Build / Setup / Measure / Record);
  - dane `reports/U09/data/cape_v3_ab.json`; filmy i plansze `reports/U09/unity/cape_v3/`.
  - Scena tronu wciąż używa DS v2. Podmiana na v3 nastąpi po wyborze A/B przez właściciela i po animacjach V2.

- **Kontynuacja U09 (decyzje właściciela w `docs/DECISIONS.md`, sekcja „U09 · kontynuacja”):**
  - **Animation Factory:**
    - `tools/anim_factory/` obejmuje `scan_fbx.py` (Blender, wznawialny), `build_catalog.py` i `install_library.py`;
    - katalog: `art/animation_catalog.{json,csv}` oraz `_summary.json`, 713 klipów;
    - surowe archiwa właściciela leżą w `.local/anim_sources/` i nie były ruszane;
    - wypakowane pliki: `.local/anim_work/extracted/`.
  - **Biblioteka Unity:**
    - `Art/Animation/Library/` jest gitignorowana, bo Mixamo nie pozwala na redystrybucję;
    - na nowej maszynie odtwarza ją `python tools/anim_factory/install_library.py`;
    - stan: 202 FBX Humanoid, wszystkie Avatary poprawne.
  - **DS V2:**
    - kontroler `Animation/U09/AC_U09_DS_V2.controller` i prefab `PF_U09_DeathSovereign_v3_Anim` (wariant B, Unity Cloth);
    - budowa: `tools/unity/u09/U09DSAnimV2.cs` (`Build(base prefab)`);
    - wideo Play Mode z 4 widokami: `reports/U09/unity/ds_anim_v2/ds_v2_reel_4view.mp4`;
    - przegląd stanów: `U09StateSheet.cs`; rolka: `U09DSReel.cs` (Stage → playmode → Record → Status).
  - **Chwyt miecza:**
    - oś liczona ze szkieletu źródłowego (`reports/U09/data/ds_anim_v2_grip.txt`);
    - `WeaponGrip` dostał krzywą drugiej dłoni per stan oraz tryb `Rest`.
  - **Znane braki DS V2:**
    - brak klipu odłożenia i podniesienia miecza (przejście do `Rest` jest blendem 0,3 s);
    - śmierć z mieczem w dłoni;
    - bieg 5,86 m/s jest pochylonym sprintem;
    - Throne v3 i `BossIntroSequence` wciąż używają DS v2 (podmiana jest następnym krokiem).
- **Korekta krytyczna siatki DS (09.12.2026; DS-CAPE-V3-B REJECT_ART, DS-CAPE-V4 REQUIRED), checkpoint 14:**
  - **Przyczyna znaleziona testem A**, czyli DS bez peleryny i bez Cloth:
    - tkanina siedziała w ciele: płaty z ramion przewiązane w V2 do ud i łydek;
    - stara skorupa peleryny była dociągnięta do kapsuł nóg (ciemne „kapsuły”);
    - przy kostkach leżały płachty, a do tego boczne płaty i kolec przy bucie.
  - **Ciało v4** (`tools/blender/u09_ds_cape.py --cape-v4 1`):
    - audyt klas ścian w `.local/u09/ds_rig_v4/body_audit_v4.json`; usunięte ok. 40 tys. ścian;
    - stopy, dłonie, głowa i nakolanniki chronione;
    - tył nóg i pasa zrekonstruowany lokalnie.
  - **Peleryna V4:**
    - nowa siatka z własnym UV i proceduralną tkaniną;
    - wagi tylko Spine2 i łańcuchy;
    - Unity Cloth (`CapeClothRig`: kapsuły tułowia dopasowane do spoczynkowej peleryny, pas przypięcia w poprawnej przestrzeni).
  - **Prefaby:** `PF_U09_DeathSovereign_v4_Rig`, `_v4`, `_v4_ClothB`, `_v4_Anim` (`AC_U09_DS_V2`).
  - **Bieg:** Pro Magic „Standing Run Forward”, pochylenie 17,7° zamiast 30,1°.
  - **Dowody:** `reports/U09/unity/ds_mesh_fix/`
    - testy A/B/C+D przed i po (3 kamery z bliska);
    - `CMP_*_before_after.mp4`;
    - `BOARD_before_after_v3_v4.png`;
    - audyt Blendera.
  - **Narzędzia:** `tools/unity/u09/U09DSDiag.cs` (`Stage`/`RecordV`), `encode_reel.py`, `tools/blender/u09_ds_body_render.py`.
  - **Standard globalny:** `docs/CHARACTER_GEOMETRY_STANDARD.md` (wpis w AGENTS.md).
  - **Otwarte:**
    - odbiór artystyczny właściciela;
    - górny brzeg peleryny prosty;
    - kolor i krój peleryny proceduralne, bez konceptu;
    - brak klipu odkładania i podnoszenia miecza (przejście Rest 0,3 s);
    - przy śmierci miecz zostaje w dłoni;
    - dłonie: rig DS bez kości palców;
    - scena tronu i `BossIntroSequence` nadal na DS v2.
- **RESET pipeline'u postaci (decyzja właściciela 09.12.2026, `docs/DECISIONS.md`):**
  - Statusy: DS-BODY-V4 i DS-CAPE-V4 mają REJECT_ART. Animation Factory, Unity Cloth, miecz i kierunek konceptu zostają.
  - DS V4 jest w archiwum: fallback i porównanie, pliki i GUID nienaruszone.
  - **Character Factory V2:** etapy i narzędzia opisane w `docs/CHARACTER_GEOMETRY_STANDARD.md`.
- **Nowy DS (DSN v1), Character Factory V2, ART REVIEW REQUIRED:**
  - **Referencje:**
    - `tools/local_ai/u09_dsn_refs.py` na przewodniku pozy `tools/blender/u09_dsn_guide.py` (`--arms 20` = szersza poza A);
    - plansza `reports/U09/review/dsn/refs/`.
  - **Kandydaci:**
    - 12 kandydatów 3D (A–L), `tools/local_ai/u09_dsn_mesh.py`;
    - bramka `tools/blender/u09_geometry_gate.py` (spawanie szwów UV, automatyczne progi);
    - plansza `reports/U09/review/dsn/DSN_candidates_board.png`, werdykty w `reports/U09/intel/dsn/candidates.json`.
    - Wybrany kandydat: I (TRELLIS.2, ziarno 7).
  - **Rig `tools/blender/u09_dsn_rig.py`:**
    - 52 kości, w tym 30 kości palców, wagi geodezyjne, pionowy kręgosłup;
    - pozy ekstremalne: `tools/blender/u09_dsn_posetest.py`, dowody w `reports/U09/review/dsn/pose/`.
  - **Unity:**
    - builder `tools/unity/u09/U09DSN.cs` (kopia w AgentScripts): Import / Stage / Record / Compare / PaletteB / Arm / RecordSword;
    - assety w `Art/Characters/Unique/DeathSovereignN/` (tekstury 2K; 4K w `.local/u09/dsn/rig/DSN-I/_4k_*`);
    - prefaby `PF_U09_DSN_v1_Body` (bez wyposażenia), `_ArmedBase`, `_Armed` (miecz v2 + WeaponGrip + RootMotionPolicy).
  - **Chwyt miecza na nowym ciele:**
    - `U09DSAnimV2.BuildKeepCtrl`: solver chwytu bez przebudowy kontrolera `AC_U09_DS_V2`, bo DS V4 trzyma referencję do jego GUID;
    - raport `reports/U09/data/dsn_v1_grip.txt`.
  - **Dowody:** `reports/U09/review/dsn/`
    - `unity/DSN_v1_body_anim_no_equipment.mp4`;
    - `unity/sword_v1` (test z mieczem);
    - `compare/` (V4 kontra DSN, paleta A/B);
    - `cape/DSN_cape_concepts_board.png` (12 koncepcji peleryny, ID N0F…V1B).
  - **Ograniczenia (do oceny właściciela):**
    - mniej detalu niż V4, tył z jednego widoku;
    - rozciąganie pach w pozach powyżej ok. 110°;
    - palce rękawic częściowo zrośnięte;
    - krótki przedni płat.
  - **Czeka na właściciela:**
    - (1) ACCEPT_ART ciała DSN v1 albo kolejny przebieg referencji;
    - (2) paleta A lub B;
    - (3) wybór konceptu peleryny (ID z planszy). Siatkę Cloth peleryny buduje się dopiero po wyborze (ART-004).
- **Quality Gate Warrior/Mage (W TOKU, niezweryfikowane wizualnie):**
  - `tools/unity/u09/U09QualityGate.cs` (`BuildAll`) zbudował `PF_U09_QG_Warrior` (HeroTank, miecz i tarcza) i `PF_U09_QG_Mage` (HeroMage, kostur) oraz kontrolery `AC_U09_QG_{Warrior,Mage}`;
  - chód i bieg są wybierane według zmierzonej prędkości do przodu: Warrior 1,63/3,73 m/s, Mage 1,74/3,95 m/s;
  - rigi U08 nie mają kości palców, więc chwyt broni pochodzi z przybliżenia (oś dłoni). Wymaga sprawdzenia na arkuszu `.local/anim_work/qg_{Warrior,Mage}/states_00.png` i korekty;
  - rekwizyty U07 (EQUIP-U07 REJECT_ART) pełnią wyłącznie rolę TECHNICAL PLACEHOLDER;
  - nic z tego nie jest jeszcze zacommitowane w Unity (prefaby i kontrolery QG).
- **Historyczne (stan sprzed checkpointu 16):** DSN v1 i DS V4 zarchiwizowane decyzją właściciela; ich decyzje nie są już otwarte.

## BIEŻĄCE NASTĘPNE KROKI (po checkpoint 26, 11.12.2026)
0. **Po GD REVIEW CP025 (każdy CP: postać + świat + rozgrywka równolegle):**
   - slice: dedykowani przeciwnicy nekropolii (moby, elity, bossowie z biblioteki), ręczne decyzje Władcy w nagraniu, dźwięk walki, kamera reżyserowana; pomiar w buildzie;
   - krasnolud C: twarz B i krótsze nogi lokalnie (Blender), czepiec/ucho/bokobrody wg `docs/HAIR_BEARD_FITTING_STANDARD.md` z pomiarami do `fit.json`, atlas materiałów 17 → 3 i LOD cieni;
   - klipy młota (Blender) i profile animacji per rasa/klasa/broń; naprawa 8 użyć klipów WARN;
   - 13 głów odrzuconych przez bramkę v3 + lip-sync na kości LowerFace; mimika i oczy;
   - świat: monumentalna architektura nekropolii, posągi, ornamenty, flora/fauna z atlasów; bazy ras obu płci, 9 klas, Crypt Lords, przywódcy.
1. **DSM:** czeka na ocenę właściciela/GD (peleryna r3, ACCEPT/REJECT animacji, intro v5, decyzja o biegu). Ewentualnie: rozkloszowanie peleryny po biegu/HeavyStrike, puszczenie ostrza przy śmierci, LOD1–3.
2. **P1:**
   - Void Lord i Crypt Lords z indywidualnym wyposażeniem i szatami Cloth;
   - MODULAR_HERO z 9 klasami i drużyną 5;
   - potwory i elity z AI;
   - połączona nekropolia.
3. **Postacie (ONE ART STYLE):**
   - audyt bazowych modeli ras (obie płcie) w porównaniu z Meshy, z kategoriami RACIAL_LEADERS / CRYPT_LORDS / LEGENDARY_CHARACTERS / MMORPG_HEROES / BASE_RACES / CREATURES / ELITES / BOSSES / FAUNA / EQUIPMENT;
   - nowe bazy tam, gdzie stare odstają; stare modele tylko jako LEGACY.
4. **P2:**
   - świat z atlasów referencyjnych;
   - wydajność 5/40;
   - build Windows.
- **Nie ruszać:** WIP Dwarf/Troll i QG Warrior/Mage (niezacommitowane pliki).
- **Checkpoint i zamknięcie** (każdy checkpoint):
  1. czysta scena → `powershell -File tools/test-unity.ps1 -Out reports/U09/data/test-unity.json`;
  2. `python tools/cost_tracking/cost_report.py --current U09`;
  3. commit produkcyjny i push;
  4. `python tools/report_intel.py U09 --all`: paczka, Mr. Mak, ZIP i kontrola spójności archiwów (`PACKAGE CONSISTENCY` musi mieć 0 ERROR);
  5. commit danych raportu;
  6. `python tools/publish_review.py U09 CPxxx`: prywatne repo raportów i GitHub Release;
  7. HANDOFF;
  8. `session.py end claude` tylko na końcu sesji.

## Uwagi techniczne
- **Wideo Play Mode:** `tools/unity/u09/U09PlayVideo.cs`, ffmpeg z WinGet.
- **Ręczny `cam.Render` w Edit Mode:** wymaga `SkinnedMeshRenderer.forceMatrixRecalculationPerRender`.
- **Niezwiązane zmiany do pominięcia w commitach:** w drzewie zostają zmiany `M_U07_ARM_*.mat` (Unity auto `_MainTex`) i Troll `.mat`. Nie commitować ich.

---

## Archiwum handoffów
Poprzednie sprinty (historyczne, nie bieżące zadania): `docs/handoff/HANDOFF_U08.md` i wcześniejsze w historii Git.

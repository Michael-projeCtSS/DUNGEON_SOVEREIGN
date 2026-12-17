# CHARACTER SOURCE AUDIT · OPERATION CHARACTER RECONSTRUCTION (U09-CP046, 16.12.2026, Claude)

Faza A dyrektywy GD z 16.12.2026. Dane maszynowe (137 prefabów, GUID, SHA1 źródeł, rig, twarz, zadania Meshy):
`docs/production/CHARACTER_SOURCE_AUDIT.json` (generator `tools/report/char_source_audit.py`, sondy
`tools/unity/u09/U09CharInventory.cs`, `U09BossActors.cs`, `U09CharStudio.cs`). Plansze: `reports/U09/review/cp046/A2_*.jpg`.
Statusy artystyczne: ART REVIEW REQUIRED. ACCEPT_ART nadaje tylko właściciel; poniższe rekomendacje nie są decyzją.

## Jak sprawdzono
- **main** (`Unity/DUNGEON SOVEREIGN`): 137 prefabów w `Prefabs/Characters`. W świecie U09 jest 35 z nich (zależności sceny `U09_Necropolis_World` i rejestrów `Resources`).
- **Aktorzy w grze:** sonda `U09BossActors` w Play Mode przeszła wyprawę (6×) i zapisała prefab każdego aktora przy obu bossach. Ujęcia z kamery gry: `.local/charaudit/bosses/`.
- **Klon Codexa `DS_CF_U09`** (tylko do odczytu, bez ingerencji): gałąź `codex/u09-cf-cp005`, HEAD `2b91363`, 69 pozycji niezacommitowanych (CF-CP005 w toku: CFTravel, Prefabs/Characters/Travel, VisualIdentity/IdentityBinding, skrypty `tools/blender/cf*.py`).
  - Rozwiązanie twarzy CF09 dla orka i trolla, wyłącznie lokalne (`.git/info/exclude`): oczy z osobnych sfer, powieki z kształtem `Blink`, kształt `JawFlex`, kontrakt `CF_PORTRAIT_CP004`.
  - Nie jest to model żadnego z bohaterów slice. **Gotowej naprawy Borina, Aldy, Kesha, Sylwen ani Ilmara w klonie nie ma.**
- **Meshy:** dziennik `reports/U09/data/meshy/meshy_ledger.jsonl` (ID zadań w JSON). Lokalne pliki: `.local/meshy/heroes/{rig,tex,tank_c}`.
  - Meshy MCP nie został użyty: nie wydano kredytów ani nie pobrano modeli.
- **Źródła Blendera i FBX:** `Art/Characters/Heroes/*` (FBX z rigiem, tekstury CF). Do porównania użyto headless Blendera, bez GUI Blendera Codexa (PID z jego sesji).

## Aktorzy slice: odpowiedzi na sześć pytań A1

| Postać | Model w świecie | Model w portrecie | Najnowszy | Najlepszy wizualnie (rekomendacja) | Najnowszy = najlepszy? | Gotowa naprawa w klonie Codexa? |
|---|---|---|---|---|---|---|
| **Borin** (tank) | `PF_U09_HERO_TANK_C_MOD` (CP026, 18 rendererów, brak Jaw/Eyes w awatarze, 0 kształtów) | ten sam aktor (klon) | TANK-C-MOD (FBX 11.12 17:05) | **TANK-B (twarz)**. Właściciel w CP023 wskazał ją jako preferowaną; przy TANK-C „twarz B nie przeniesiona”. Najlepsza krasnoludzka twarz w repo to **LDR-DWARF** (korona, broda zrośnięta z twarzą, rig 41 kości). | **NIE** | NIE |
| **Alda** (healer) | `PF_U09_HERO_HEALER` (1 siatka, 80k) | ten sam | U09 HERO-HEALER | twarz U09 (czytelna). Sylwetka U08 była mocniejsza (rude warkocze, szal, ciemna szata), ale twarz U08 słabsza. | częściowo: twarz tak, strój nie | NIE |
| **Kesh** (rogue) | `PF_U09_HERO_ROGUE` (1 siatka) | ten sam | U09 | twarz U09; kaptur i płaszcz U08 lepiej czytają klasę | częściowo | NIE |
| **Sylwen** (hunter) | `PF_U09_HERO_HUNTER` (1 siatka) | ten sam | U09 | **U09**. U08 miała fioletową skórę: ryzyko skojarzenia z cudzym IP. | TAK | NIE |
| **Ilmar** (mage) | `PF_U09_HERO_MAGE` (1 siatka) | ten sam | U09 | twarz U09; sylwetka szaty U08 (niebieska, długa) lepiej czyta maga | częściowo | NIE |
| **Król Śmierci** | `PF_U09_DSM_Armed` („archetyp roboczy”). Dane symulacji wskazują `PF_U03F_HumanMale`. | ten sam | DS v4 (09.12 21:17) | **do decyzji właściciela**. Kandydaci: DSM (w grze) i DS v4 (świecące oczy, peleryna, mocniejsza sylwetka). DSN v1 jest słabszy. | NIE (v4 nieużywany) | NIE |
| **Pan Kości** | `PF_U09_CRE_FROST_KNIGHT`. Dane symulacji wskazują `PF_U03F_UndeadMale`. | ten sam | – | **niezgodność nazwy i modelu**: rycerz mrozu nie jest „kościany”. Semantycznie pasuje CRE-SKEL-SWORD lub wariant szkieletu ze zbroją (decyzja właściciela). | – | NIE |
| Dodatki (przywołania) | `PF_U03_UndeadMale` | – | – | baza U03 (30k, 5 kształtów twarzy) | – | – |

## Bazy ras
- **U03/U03F** (Human, Dwarf, Elf, Orc, Troll, Undead): 30k trójkątów, 22 kości, 5 kształtów twarzy (np. `Face_JawWide`). Bez osobnych oczu i powiek. W świecie są Dwarf, Orc i Undead (U03) oraz Human i Undead (U03F).
- **BODY-Dwarf** (`Art/Characters/Bodies/Dwarf`, praca Codexa): w main niezacommitowane i nietknięte.
- **Ork i troll CF09** (klon Codexa, lokalnie): jedyne modele w projekcie z prawdziwymi oczami, powiekami i mrugnięciem. Ich metodę wykorzystano w kandydacie Borina (współrzędne zmierzone od nowa, nie skopiowane).

## Borin: przyczyna źródłowa (C1)
| Obszar | Ustalenie |
|---|---|
| Siatka źródłowa | Głowa TANK-C należy do łysego ciała Meshy: ogólna ludzka twarz, mały nos, nie krasnolud. Ciało ma 49 412 wierzchołków i 32 330 krawędzi niemanifoldowych (zupa trójkątów na szwach), stąd fasetowanie bez mapy normalnych. |
| Broda / włosy | Broda to blok TRELLIS `SK_HERO_TANK_C_BEARD` (970 krawędzi niemanifoldowych, maska na ustach). Włosy to skorupa `SK_HERO_TANK_C_HAIR` (612 krawędzi niemanifoldowych). |
| Hełm | `SM_HERO_TANK_C_HELM` jest sztywny (MeshRenderer na kości Head), ma 4288 krawędzi niemanifoldowych. W grze zasłania oczy (kamera RTS widzi głównie hełm). |
| Rig | 69 kości Mixamo, są LeftEye/RightEye, **brak kości Jaw**. Awatar nie mapuje Jaw ani Eyes. Oczy są namalowane na skórze, bez gałek i powiek, więc mrugnięcie jest niemożliwe. |
| Materiał | Skóra szara i błyszcząca, w Unity ciemniejsza niż w Blenderze. Czarne artefakty na zbroi pochodzą od cieni w szczelinach Meshy (do potwierdzenia w kolejnym kroku). |
| Portret | Klonuje aktora ze świata (`PortraitStudio`), więc wady twarzy przenoszą się 1:1. |
| Animacja | Postawa z tarczą obraca tułów (combat idle). Nie powoduje zniekształceń twarzy. |

## Borin: kandydat rekonstrukcji (C2/C3), izolowany
- **Źródło:** twarz TANK-B (decyzja właściciela z CP023) przeszczepiona na ciało TANK-C (ten sam szkielet Mixamo), z osobną brodą TANK-B.
- **Narzędzia:** `tools/blender/u09_borin_head.py` (przeszczep, cięcie szyi w kołnierzu, kość Jaw) i `tools/blender/u09_borin_face.py` (oczy, powieki, Blink, wagi szczęki).
- **Ścieżki (wyłącznie Claude, lokalne):**
  - `Art/Reconstruction/Borin/SK_BORIN_RECON_v2.fbx`
  - `Prefabs/Reconstruction/PF_U09_BORIN_RECON_v2.prefab` (GUID `9539d1be…`)
  - Pliki Codexa, ich GUID i prefab w świecie pozostają **bez zmian**.
- **Twarz:**
  - spawanie zupy trójkątów głowy: 5793 → 4819 wierzchołków;
  - wycięte oczodoły (zagęszczona siatka) i osobne gałki oczne z tęczówką proceduralną, zważone na LeftEye/RightEye; kości przeniesione na środki oczu, Humanoid mapuje Eyes;
  - powieki z kształtem **`Blink`** (czyta go `PortraitStudio.CanBlink`, więc portret zacznie mrugać);
  - kość **`mixamorig:Jaw`** zmapowana w Humanoid, z gładkim gradientem wag brody (wcześniej broda rwała się na dwie wyspy).
- **Dowody C4:** `BORIN_BEFORE_AFTER_FACE/PROFILE/ARMOR`, `BORIN_HEAD_TURN`, `BORIN_BLINK`, `BORIN_JAW`, `BORIN_COMBAT_IDLE`, `BORIN_GAME_CAMERA` (JPG i MP4 z Unity, Blender pomocniczo).
- **Znane wady v2:**
  - smugi tekstury na krawędzi powieki (UV obrzeża z namalowanych rzęs);
  - małe pęknięcia brody TRELLIS;
  - tęczówka w Unity ciemna;
  - skóra nadal szara i błyszcząca (materiał B);
  - w hełmie oczy są zasłonięte rondem (hełm bez zmian, kierunek z CP023);
  - włosy są częścią siatki głowy (krótkie), więc osobne włosy to następny krok;
  - szczęka 9° widoczna głównie w brodzie (usta zasłonięte wąsem).
- **Status:** TECHNICAL PASS kandydata · **ART REVIEW REQUIRED**. Zgodnie z ART-004 właściciel akceptuje model przed włączeniem go do świata.

## Rekomendacje (bez ACCEPT_ART)
1. **Borin:** zastąpić w świecie TANK-C-MOD kandydatem RECON (po ocenie właściciela). Następnie osobne włosy, materiał skóry (matowy, cieplejszy), opcjonalnie hełm z otwartą twarzą (decyzja: kierunek hełmu z CP023).
2. **Alda / Kesh / Ilmar:** zachować twarze U09 i odbudować tożsamość klasy w stroju jako osobne siatki (faza D). Sylwetki U08 to referencje.
3. **Król Śmierci / Pan Kości:** właściciel wybiera model (DSM vs DS v4; frost knight vs wariant kościany). Przy wyborze warto sprawdzić dystans wizualny od znanego IP.

## Zmiany po audycie (aktualizowane tylko o rzeczywiste zmiany)
- **CP048 (16.12.2026):** Borin – nowy izolowany kandydat `PF_U09_BORIN_RECON_v3` (Prefabs/Reconstruction, GUID ba04a9aedf865c048a6c7b6698a02036; lokalny, poza gitem jak v2). Źródła: TANK-C body + TANK-B head/beard (jak v2) + surowe włosy Meshy HERO-TANK-C-HAIR (task 01a26286-76b7, pobrane w CP048, 0 kredytów) + hełm TANK-C z wyciętą zasłoną twarzy (wariant B). Świat gry bez zmian: w grze nadal `PF_U09_HERO_TANK_C_MOD`. Pozostałych 136 aktorów nie zmieniono.
- **CP049 (16.12.2026):** Alda – nowy izolowany kandydat `PF_U09_ALDA_RECON_v1` (Prefabs/Reconstruction, GUID a82c89c72d83cc647a8ae3ba50e1eea5; lokalny, poza gitem). Źródło: wyłącznie `SK_HERO_HEALER_Rig.fbx` (CF, tylko odczyt) – twarz U09 zachowana; dodano gałki oczne, powieki (Blink), kości LeftEye/RightEye/Jaw, osobną siatkę włosów; awatar CF bez zmian. Świat gry bez zmian: w grze nadal `PF_U09_HERO_HEALER`. Pozostałych aktorów nie zmieniono.
- **CP050 (16.12.2026):** Kesh – nowy izolowany kandydat `PF_U09_KESH_RECON_v1` (Prefabs/Reconstruction, GUID 96271dc6458e88741811330b84570c02; lokalny, poza gitem). Źródło: wyłącznie `SK_HERO_ROGUE_Rig.fbx` (CF, tylko odczyt) – twarz U09 zachowana; dodano gałki oczne, powieki (Blink), kości LeftEye/RightEye/Jaw; awatar CF bez zmian. Świat gry bez zmian: w grze nadal `PF_U09_HERO_ROGUE`.
- **CP053 (17.12.2026):** Sylwen – nowy izolowany kandydat `PF_U09_SYLWEN_RECON_v1` (Prefabs/Reconstruction, GUID adfbb0f927548254793aae5fb4ee14e3; lokalny, poza gitem). Źródło: wyłącznie `SK_HERO_HUNTER_Rig.fbx` (CF, tylko odczyt) – twarz U09 zachowana; gałki oczne, powieki (Blink), kości LeftEye/RightEye/Jaw. Naprawa rigu SmartRig (bez kości palców): łańcuch dłoni/palców `Bone_025/024` i `Bone_020/019` był podpięty pod przedramię – przeniesiony pod kość dłoni (bind pose bez zmian), palce lewej dłoni zgięte na majdanie. Łuk: wariant U07 `BOW_TRACKER` z wyjętą cięciwą (`SM_BOW_TRACKER_LIVE`, zaczepy NOCK_TOP/NOCK_BOTTOM) + komponent `BowString`; osobny kołczan `SM_QUIVER_TRACKER` (7 strzał) i strzała `SM_ARROW_TRACKER` (`tools/blender/u09_bow_live.py`, proceduralne, 0 PLN). Meshy ARM-BOW sprawdzony jako pierwszy: jedna siatka z cięciwą, 1,9 m – wariant B do decyzji właściciela. Świat gry bez zmian: w grze nadal `PF_U09_HERO_HUNTER` (atak = wspólny klip miecza).
- **CP054 (17.12.2026):** Ilmar – bramka: kandydat Codexa CF-MERIDIAN (DS_CF_U09, `Art/CFMesh/Court`: tęczówki Iris, zdejmowane włosy Sunweave, diadem Meridian; skrypty `cf_mage.py`/`cf_sunweave.py`) obejmuje twarz/oczy/włosy HERO-MAGE → Claude ich nie powiela. Nowy izolowany kandydat `PF_U09_ILMAR_STAFF_v1` (GUID 77b9251243b38054fa572202de802ca4; lokalny): HERO-MAGE (CF, tylko odczyt) + Meshy ARM-ARCANE_STAFF (zbrojownia U09, 0 kredytów) 1,75 m w lewej pięści; runtime `HandGrip` (palce przez mięśnie Humanoid), `StaffHandIK` (IK ręki + nadgarstek, wymaga IK Pass), `StaffBalance` (luźna pięść). Klipy = te same co w grze (Magic Locomotion idle/chód/bieg, Pro Magic 1H Attack). Świat gry bez zmian: w grze nadal ORRERY na plecach (prezentacja klasy F6). Niezgodność tożsamości (elfka vs „Ilmar, Człowiek”) – do decyzji właściciela.
- **CP055 (17.12.2026):** Borin – izolowany kandydat `PF_U09_BORIN_RECON_v3_1` (GUID 25d756873d5f668469d9d7b68c369926; lokalny) z `tools/blender/u09_borin_v3_polish.py` na `BORIN_RECON_v3.blend` (v3 bez zmian). Wagi: Jaw brody wygładzone po krawędziach i między płytkami (KD-tree 6 mm), opadanie pod brodą; osierocona grupa `Bone_016` (rig TANK-B, brak kości w TANK-C – Blender i Unity ją pomijały i renormalizowały resztę) przeniesiona do Head/Neck; wagi barków na przodzie twarzy → Head. Pomiary w `v3_1_report.json`. Kolizja brody z kołnierzem (submesh CUIRASS) – 0 wierzchołków wewnątrz przy 16°, bez zmian.
- **CP056 (17.12.2026):** Kesh – kandydat `PF_U09_KESH_RECON_v1_1` (GUID 1b22caa7bd28ddf4e8ac4f923f8ad00c): `tools/blender/u09_hero_face_normals.py` (podział krawędzi przecinających pierścień oczodołu + normalne z v0 poniżej linii oczu) i `tools/blender/u09_hero_hair_hue.py` (włosy niebieska czerń vs kaptur fioletowa czerń → `SK_KESH_HAIR`; ciało zachowuje skórę głowy w slocie `Material_0_SCALP`). Alda – kandydat `PF_U09_ALDA_RECON_v1_1` (GUID 3586f8ea9565b5e4eb883f4ce88471a8): ta sama siatka co v1, `tools/blender/u09_hero_skin_warm.py` → `T_ALDA_BaseColor_v1_1.png` + `M_ALDA_SKIN_v1_1`, HandGrip (P/L) i nowy komponent prezentacji `ArmClearance`. Zasoby kandydatów lokalne (Art/Reconstruction, Prefabs/Reconstruction – gitignore); v1 obu postaci bez zmian.
- **CP057 (17.12.2026) · modularność bez dziur:** `tools/unity/u09/U09ModAudit.cs` (krawędzie brzegowe ciała po spawaniu pozycji, per stan stroju) i `U09ModHoles.cs` (tylne ściany ciała w magencie, 8 kamer × 15 stanów). HERO-TANK-C_MOD: nagie ciało zamknięte (0 nowych krawędzi), ale w pełnym stroju 730 px widocznego wnętrza (szczeliny pach/łokci, bioder, nagolenników) – ukryta podsiatka kończy się przy krawędzi płyty. `ModularOutfit.borderRings` (domyślnie 0 = bez zmian w grze) zostawia pierścienie skóry ukrytej strefy: 2 → 164 px (−78 %), 3 → 64 px (−91 %, ale przebicia skóry z tyłu ud). Kandydat Borin v3.1 = 2 (744 → 164 px). Prefab TANK-C_MOD (Codex) nietknięty; wartość dla gry = decyzja właściciela A/B/C.

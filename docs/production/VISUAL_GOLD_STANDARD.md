# VISUAL GOLD STANDARD · ONE GAME — ONE VISUAL QUALITY STANDARD (U09-CP047, 16.12.2026)

Zasady: `docs/CHARACTER_GEOMETRY_STANDARD.md` § ONE GAME (dotyczy Claude, Codexa i przyszłych agentów).

Plansza: `reports/U09/review/cp047/VISUAL_GOLD_STANDARD.jpg`
- render Unity URP w jednym studiu `tools/unity/u09/U09CharStudio.cs`;
- generator: `tools/report/gold_board.py`.

Referencje wyznaczają **poziom wykonania**, a nie tożsamość postaci. Nie kopiujemy twarzy, korony ani stroju przywódcy na bohatera. Wybór jest roboczy (Claude) i czeka na ocenę właściciela. Nie wygenerowano żadnych nowych assetów.

## Referencje (najlepsze istniejące assety)
| Kategoria | Referencja | Prefab / źródło | Co jest wzorcem |
|---|---|---|---|
| Twarz krasnoluda | LDR-DWARF | `PF_U09_LDR_DWARF` (Meshy) | duży nos, ciężkie łuki brwiowe, szerokie policzki, ciepła skóra, broda z pasmami |
| Twarz człowieka | LDR-HUMAN | `PF_U09_LDR_HUMAN` | proporcje, zarost, naturalne oczodoły |
| Twarz elfa | LDR-HELF | `PF_U09_LDR_HELF` | delikatne rysy, uszy, włosy z pasmami |
| Twarz orka | LDR-ORC | `PF_U09_LDR_ORC` | masywna żuchwa, kły, faktura skóry |
| Twarz trolla | LDR-TROLL | `PF_U09_LDR_TROLL` | anatomia i faktura. **Ryzyko:** niebieska skóra + kły + irokez – przed użyciem sprawdzić dystans od znanego IP |
| Oczy i powieki (technika) | CF09 orc / troll (Codex, lokalnie w `DS_CF_U09`) | `SK_CF09_MOD_*` | prawdziwe gałki, powieki z `Blink`, `JawFlex` |
| Skóra (tekstura) | LDR-DWARF | jw. | matowa, ciepła, zróżnicowana; nie plastik i nie metal |
| Zbroja | LDR-DWARF | jw. | płyty, nity, ornament, czytelne warstwy |
| Metal | LDR-HUMAN | jw. | napierśnik, złocenia, kontrolowany połysk |
| Broń | ARM-HAMMER | `PF_U09_ARM_HAMMER` | proporcje, detal głowicy, owijka trzonka |
| Przeciwnik | CRE-ARMORED-ELITE | `PF_U09_CRE_ARMORED_ELITE` | czaszka, ciemny metal, monumentalna sylwetka |
| Boss | Death Sovereign v4 (nieużywany), DSM (w grze) | `PF_U09_DeathSovereign_v4`, `PF_U09_DSM_Armed` | sylwetka, peleryna, broń – decyzja właściciela. **Ryzyko IP:** miecz DS_FROSTBLADE i hełm-korona są bliskie rozpoznawalnemu wzorowi z innej gry – wzorzec poziomu wykonania, nie projektu |

Każdy nowy model porównuj z referencją swojej kategorii w tym samym studiu. Różnice rasy, klasy i charakteru są pożądane, różnice poziomu wykonania nie.

## Statusy postaci slice (rejestr, aktualizowany przy każdym CP)
| Postać | Model | Status | Uwagi |
|---|---|---|---|
| Borin | `PF_U09_HERO_TANK_C_MOD` | INTEGRATED · REJECTED_ART (twarz, ocena GD 16.12) | twarz Meshy-ogólna, oczy namalowane, brak szczęki |
| Borin | `PF_U09_BORIN_RECON_v2` (CP046) | TECH_PASS · ART_REVIEW_REQUIRED | punkt odniesienia; według GD nie jest finalny |
| Borin | `PF_U09_BORIN_RECON_v3` (CP048) | TECH_PASS · ART_REVIEW_REQUIRED | proporcje krasnoluda, powieki bez smug, broda z fartuchami, ciepła skóra, włosy A/B, hełm A/B/C; izolowany, nie w grze |
| Alda | `PF_U09_HERO_HEALER` | INTEGRATED · RECONSTRUCTION_IN_PROGRESS | twarz U09 zostaje, strój do przebudowy |
| Alda | `PF_U09_ALDA_RECON_v1` (CP049) | TECH_PASS · ART_REVIEW_REQUIRED | prawdziwe gałki oczne, powieki z Blink (bez smug), kość Jaw, warkocze jako osobny `SK_ALDA_HAIR`; strój, różdżka i odcień skóry bez zmian; izolowany, nie w grze |
| Kesh | `PF_U09_HERO_ROGUE` | INTEGRATED · RECONSTRUCTION_IN_PROGRESS | twarz U09 zostaje |
| Kesh | `PF_U09_KESH_RECON_v1` (CP050) | TECH_PASS · ART_REVIEW_REQUIRED | prawdziwe gałki oczne, powieki z Blink, kość Jaw; dwa sztylety w pięściach (F6); włosy nie wydzielone (ten sam kolor co kaptur); izolowany, nie w grze |
| Sylwen | `PF_U09_HERO_HUNTER` | INTEGRATED · CURRENT_CANDIDATE | |
| Ilmar | `PF_U09_HERO_MAGE` | INTEGRATED · CURRENT_CANDIDATE | |
| Wszyscy bohaterowie U08 / U07 | `PF_U08_*`, `PF_U07_*` | LEGACY_REFERENCE_ONLY | wyłącznie koncepcja ubioru i sylwetki |
| Bazy U03 / U03F | `PF_U03*` | LEGACY_REFERENCE_ONLY | dodatki (przywołania) w grze do czasu wymiany |
| Król Śmierci | `PF_U09_DSM_Armed` | INTEGRATED · ART_REVIEW_REQUIRED | porównanie z DS v4 – decyzja właściciela |
| Death Sovereign v4 | `PF_U09_DeathSovereign_v4` | CURRENT_CANDIDATE | Death Sovereign i Król Śmierci mają mieć odrębne tożsamości |
| Pan Kości | `PF_U09_CRE_FROST_KNIGHT` | INTEGRATED · REJECTED_ART (charakter, ocena GD 16.12) | nie komunikuje „kościanego lorda” |
| Pan Kości | CRE-ARMORED-ELITE (baza) | CURRENT_CANDIDATE | najlepszy istniejący kandydat (czaszka, ciemny metal); wymaga wariantu bossa |

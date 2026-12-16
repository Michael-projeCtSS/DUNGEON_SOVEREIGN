# U09-CP039 · Lista problemów P0–P3 po pełnym przebiegu 1×

Data: 16.12.2026 · Claude · stan `main` po CP038. Źródła pomiarów: `reports/U09/data/playthrough_cp039.json` (przebieg 1×, edytor 1080p), `perf_build_cp039.json` (build Windows, 5/20/40 bohaterów), próba 200 wypraw (`tools/unity/u09/U09KingSample.cs`), audyty CP036–CP038. Priorytet: P0 blokuje kandydata do wydania, P1 – poważny, naprawić przed zamknięciem U09, P2 – istotny, P3 – kosmetyka / decyzja.

## P0
Brak. Przebieg 1× ukończony (Cleared, 10,3 min), konsola 0 błędów / 0 wyjątków / 0 ostrzeżeń; build 0 błędów; testy 187/7/0.

## P1
| ID | Problem | Dowód | Co dalej |
|---|---|---|---|
| ISS-006 | Król Śmierci w scenie świata: pierwsza próba przegrana 3/3 obserwacji (CP034 152 s, CP038 181,8 s, CP039 170,2 s; wygrywa ponowienie). Bez grafiki (te same reguły, otwarta arena) pierwsza próba 166/200 (83%), wszystkie porażki po szale 150 s, mediana walki 164 s. Walka rozstrzyga się na limicie szału; w świecie (arena z NavMesh, stały seed 26) zawsze po złej stronie. | `playthrough_cp039.json`, `king_sample_cp039.txt` | Próba w świecie na kilku seedach (każda ~10 min) i pomiar różnic areny przed zmianą balansu – zgodnie z dyrektywą bez strojenia procentów. Decyzja GD: czy pierwsza porażka z bossem jest zamierzona (ponowienie jest częścią pętli). |
| ISS-004 | (Codex) bazy orka/trollki: ubiór w siatce, palce, powieki – integracja wstrzymana; INT-01 BLOCKED. | `docs/ops/CP038_CODEX_GATE.md` | Codex CF CP005 + pakiet CF-04 + akceptacja właściciela. |

## P2
| ID | Problem | Dowód |
|---|---|---|
| ISS-007 | Przycięcia klatek przy przejściach: Brama 116 ms, Sala Tronowa 107 ms, Most 65 ms (średnio 3,7–4,6 ms). Hipoteza: strumieniowanie zawartości sal (SetActive) – do sprawdzenia profilerem w buildzie. | `playthrough_cp039.json` |
| ISS-008 | Most nad otchłanią: z kamery gry widać dużą płaską, nieoteksturowaną płaszczyznę (szary prostokąt). | `CP037_ROOM_LIGHT_BEFORE_AFTER.jpg` |
| ISS-009 | Braki pomiarowe: światło Placu i Schodów, stinger startu walki z bossem w grze, 1440p i słabszy sprzęt – NOT RUN. | CP037–CP039 |
| ISS-010 | Sprzeczne metadane Fabryki Audio (AMB_*: `cp035_qa` TECH_PASS / `assets.jsonl` TECH_FAIL) – prośba do Groka. | `amb_gate_cp037.json` |
| ISS-002, ISS-003, ISS-005 | bez zmian (sklepienia, profil postprocesu DSM, odsłuch głosów). | issues.json |

## P3
| ID | Problem |
|---|---|
| ISS-011 | Typografia HUD: dziennik walki i przyciski Władcy ok. 9–10 px w 1080p – po decyzji PD-003 (motyw). |
| ISS-012 | Kamera V2 oddala się średnio ×1,34 – postacie mniejsze; ocena właściciela (ew. limit 1,5×). |

## Zamknięte w tym przeglądzie
- ISS-001 (stary HUD IMGUI równolegle z nowym): w grze działa jeden HUD (CP036: `huds 0 imgui / 1 uitk`), przebieg 1× bez błędów – RESOLVED.

## Wydajność (build Windows, development, RTX 5080, 1920×1080)
| Bohaterowie | FPS CP029 → CP039 | 1% low | p99 ms | Walki |
|---|---|---|---|---|
| 5 | 481 → 560 | 218 → 313 | 4,6 → 3,2 | 4/4 |
| 20 | 434 → 451 | 204 → 207 | 4,9 → 4,8 | 9/9 |
| 40 | 402 → 420 | 182 → 211 | 5,5 → 4,7 | 19/19 |
Bez regresji. Pamięć bez zmian (2,9–3,5 GB). 1440p i słabszy sprzęt: NOT RUN.

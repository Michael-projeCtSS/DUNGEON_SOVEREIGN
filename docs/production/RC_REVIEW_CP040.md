# U09-CP040 · Przegląd kandydata do wydania (RC) – vertical slice U09

Data: 16.12.2026 · Claude (Core Engineering, integracja `main`) · **U09 NIE jest zamknięty** – zamyka właściciel/GD.
Werdykt techniczny: **RC TECHNICAL PASS z otwartymi decyzjami** – brak P0; 2 × P1 (jeden zależny od Codexa); odbiory artystyczne i odsłuchy należą do właściciela (TECH_PASS ≠ ACCEPT_ART).

## 1. Dowody stanu (main)
| Obszar | Wynik | Źródło |
|---|---|---|
| Testy | test-unity: kompilacja PASS, EditMode 187/187, PlayMode 7/7, konsola 0 (CP040) | `reports/U09/data/test-unity-cp040.json` |
| Pełny przebieg 1× | Cleared w 10,3 min, konsola 0 błędów / 0 wyjątków / 0 ostrzeżeń | `playthrough_cp039.json` |
| Build Windows | 0 błędów; 5/20/40 bohaterów 560/451/420 FPS, bez regresji vs CP029 | `perf_build_cp039.json` |
| Balans wyprawy | 200 wypraw: ukończone 199/200; Król Śmierci 1. próba 83%; w świecie 0/3 (ISS-006) | `king_sample_cp039.txt` |
| Kamera | bohater poza bezpiecznym obszarem 76,5% → 2,6% klatek | `camera_probe_cp036_*.json` |
| Audio | SFX 38 kluczy ze zdarzeń, braki w banku 0; ambient 10 sal; miks V2 (czytelność +5,1 dB) | CP034, CP037, CP038 |
| Światło | 4 sale poprawione (czerń Sanktuarium 71% → 37%) | `room_light_cp037.json` |
| Integracja Codexa | suchy przebieg: 0 FAIL, 4 konflikty z planem; nie scalono (brak CF-04 i akceptacji) | `docs/ops/CP038_CODEX_GATE.md` |
| Publikacje | U09-CP033 … CP038: GITHUB REPORTS PASS; CP039/CP040 – zob. raport | `reports/U09/data/publish_CP0xx.json` (lokalnie) |

## 2. Rozliczenie dyrektywy „OPERATION VERTICAL SLICE MASTERY”
| CP | Zakres | Status | Uwagi |
|---|---|---|---|
| CP033 | Jakość walki, parzystość, Mythic 23, audyt AI | PARTIAL | parzystość: PD-009 (reguły kandydujące psują ekonomię na 8 światach); M+4 46/60 → 54/60 |
| CP034 | Audio i miks walki, nagranie 1× przed/po | COMPLETE (tech) | odsłuch V1/V2 – właściciel; materiał INTERNAL lokalnie |
| CP035 | Feedback wizualny, Faith Ward A/B/C, telegrafy | COMPLETE (tech) | PD-010 otwarte (bez wyboru przez Claude) |
| CP036 | Kamera, HUD A/B/C (PD-003), typografia, UX | PARTIAL | kamera COMPLETE; PD-003 otwarte; typografia po PD-003 (ISS-011) |
| CP037 | Świat i światło sala po sali, ambient | PARTIAL | 8/10 sal zmierzone; Plac/Schody NOT RUN; odbiór właściciela |
| CP038 | Bramka Codexa, zdarzenia animacji/audio | BLOCKED (Codex) / COMPLETE (audio) | INT-01 BLOCKED do CF-04 + ART-004 |
| CP039 | Pełny przebieg 1×, wydajność, P0–P3 | COMPLETE | `docs/production/RC_P0_P3_CP039.md` |
| CP040 | Przegląd RC bez zamykania U09 | COMPLETE | ten dokument |

## 3. Otwarte decyzje właściciela/GD (nie rozstrzygane przez Claude)
PD-003 (HUD A/B/C) · PD-004 (AA i Render Scale) · PD-005 (kontrola bossa) · PD-006 (pojmanie bohaterów) · PD-007 (głosy) · PD-009 (parzystość poziomu uproszczonego) · PD-010 (Pancerz wiary A/B/C) · ISS-006: czy przegrana pierwsza próba z Królem Śmierci w świecie jest zamierzona · odsłuchy: miks V1/V2, ambient, partia 2 SFX · odbiór światła 4 sal · rotacja klucza Meshy (niepotwierdzona – nie deklarujemy wykonania) · licencja materiałów SFX INTERNAL_PROTOTYPE_ONLY (zostają lokalnie).

## 4. Warunki zamknięcia U09 (propozycja dla GD)
1. Decyzje PD-003 i PD-010 (wpływają na HUD i VFX w kadrze).
2. ISS-006: próba w świecie na kilku seedach i decyzja o zamierzonej trudności.
3. Integracja pierwszych baz Codexa (INT-01) albo świadome przeniesienie do U10.
4. Odsłuch właściciela (SFX/ambient) i odbiór światła.
5. P2 ISS-007 (przycięcia) – profiler w buildzie.

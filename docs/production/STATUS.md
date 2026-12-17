# Production graph · stan 2026-12-17

Generowane przez `python tools/production/graph.py render`. Nie edytuj ręcznie; zmieniaj state.json poleceniami CLI.

Statusy: ART_REVIEW 4 · BASELINE_REPORTED 1 · BLOCKED 1 · PARTIAL 22 · PLANNED 85 · TECH_PASS 5

## Aktywne / częściowe
```
OPS-01    WSP PARTIAL           Kontrakt agentów  [U09-CP028]
OPS-04    CLA PARTIAL           Odtwarzalny profil renderowania  [U09-CP039,U09-CP042]
ENV-02    CLA PARTIAL           Kontrakt materiałów i oświetlenia  [U09-CP032,U09-CP037]
CF-01     COD PARTIAL           Audyt i domknięcie baz orka i trollki  [U09-CF-CP003,U09-CF-CP004]
CF-02     COD PARTIAL           Kontrakt tożsamości wizualnej  [U09-CF-CP004]
INT-01    CLA BLOCKED           Integracja pierwszych baz  [U09-CP038]
UI-04     CLA PARTIAL           Obserwacja 5 bohaterów  [U09-CP043,U09-CP044]
UI-06     CLA PARTIAL           System motywów i ikon  [U09-CP030,U09-CP043]
COM-01    CLA PARTIAL           Kontrakty zdarzeń walki  [U09-CP026,U09-CP027]
COM-03    CLA PARTIAL           Threat i role  [U09-CP031,U09-CP032]
COM-04    CLA PARTIAL           Mechaniki bossów jako dane  [U09-CP032,U09-CP035]
SIM-01    CLA PARTIAL           Tożsamość trwała bohatera  [U09-CP028]
SIM-02    CLA PARTIAL           Model klas/spec i statystyk  [U09-CP027]
SIM-03    CLA PARTIAL           Dane przedmiotów i BiS  [U09-CP027,U09-CP028]
SIM-04    CLA PARTIAL           Formowanie drużyn  [U09-CP028]
COM-05    CLA PARTIAL           Taktyka przestrzenna V2  [U09-CP031,U09-CP033]
COM-07    CLA PARTIAL           Budżet trudności N/H/M  [U09-CP033,U09-CP041]
COM-08    CLA PARTIAL           Mythic+ overlay  [U09-CP031,U09-CP033]
SIM-05    CLA PARTIAL           Popyt na wyprawy  [U09-CP028]
SIM-06    CLA PARTIAL           Gildie i relacje  [U09-CP028]
ECO-02    CLA PARTIAL           Ekonomia Władcy V2  [U09-CP028,U09-CP031]
PERF-01   CLA PARTIAL           Profilowanie wieloskalowe  [U09-CP028,U09-CP029]
AUD-07    CLA PARTIAL           SFX Event Director V1  [U09-CP037,U09-CP038]
```

## Gotowe do realizacji
```
QA-01     QA  PLANNED           Linia bazowa dowodów
OPS-04    CLA PARTIAL           Odtwarzalny profil renderowania  [U09-CP039,U09-CP042]
CF-01     COD PARTIAL           Audyt i domknięcie baz orka i trollki  [U09-CF-CP003,U09-CF-CP004]
UI-04     CLA PARTIAL           Obserwacja 5 bohaterów  [U09-CP043,U09-CP044]
AUD-03    CLA PLANNED           Voice Profile Registry
COM-01    CLA PARTIAL           Kontrakty zdarzeń walki  [U09-CP026,U09-CP027]
```

## Zaliczone (TECH_PASS / ART_REVIEW / ACCEPT_ART)
```
OPS-02    CLA TECH_PASS         Rejestr zależności  [U09-CP030]
OPS-03    WSP TECH_PASS         Przegląd skilli  [U09-CP030]
UI-01     CLA TECH_PASS         Fundament HUD CP030  [U09-CP030]
UI-02     CLA ART_REVIEW        Komponenty HUD  [U09-CP030,U09-CP043]
UI-03     CLA TECH_PASS         Portret 3D V1  [U09-CP030,U09-CP045]
AUD-01    CLA TECH_PASS         Voice Event Director V1  [U09-CP030]
AUD-02    CLA ART_REVIEW        Talking head V1  [U09-CP030]
CHR-01    CLA ART_REVIEW        Rekonstrukcja postaci slice (Borin, potem 4 bohaterów)  [U09-CP055,U09-CP056]
CHR-00    CLA ART_REVIEW        ONE GAME – ONE VISUAL QUALITY STANDARD: kontrakt jakości postaci, Visual Gold Standard, katalog Meshy  [U09-CP047]
```

## Otwarte decyzje właściciela
- PD-003 [UI-01, UI-06] Kierunek wizualny głównego HUD: A Konsola / B Złocone karty / C Żelazna szyna (porównanie na tym samym kadrze w raporcie CP030). Żadna koncepcja atlasu nie jest zatwierdzona.
- PD-004 [OPS-04, ENV-02] AA i Render Scale: rekomendacja SMAA ×1,5 (CP029); alternatywy TAA / MSAA.
- PD-005 [COM-11] Koszt, cooldown i kwalifikacja bezpośredniej kontroli bossa.
- PD-006 [SIM-10] Ryzyko i koszt pojmania/uwięzienia/korupcji bohaterów.
- PD-007 [AUD-02, AUD-03] Głosy bossa i bohaterów użyte w Talking Head są placeholderami do odsłuchu; wybór profilu głosu należy do właściciela.
- PD-009 [COM-07, ECO-02] Reguły parzystości poziomu uproszczonego (Rozpłatanie łotrzyka 0,04 zmierzone na arenie, okno uniku 0,45 s, powrót walczących wręcz po ucieczce) usuwają rozbieżność Heroic Króla Śmierci (uproszczony/szczegółowy 10%/43% → 43%/43%, 120 sparowanych seedów), ale zasada ekonomii Władcy (zrównoważony > pasywny) przestaje obowiązywać na 8 światach (2366 < 2525 dusz), bo ekonomia była strojona na zbyt surowym uproszczonym Heroic. Do wyboru: A) włączyć reguły i przestroić ekonomię (nowy dowód na 8 światach), B) pozostawić model CP032 i rozbieżność Heroic jako znaną różnicę modeli. Domyślnie: B (przełącznik wyłączony). CP041 (uzupełnienie, bez zmiany znaczenia): symulacja bez grafiki używa otwartej areny zamiast geometrii sali; przy tych samych regułach świat 25/40 vs otwarta arena 20/40 zwycięstw z Królem za pierwszym razem (różnica w granicach szumu), kluczowe momenty walki zgodne – uzasadnione uproszczenie modelu.
- PD-010 [COM-04] Wybór wyglądu Pancerza wiary: A = półprzezroczysta złota osłona (CP032, krycie 0,12, zasłania model), B = pieczęć na ziemi i smugi światła (model odsłonięty), C = trzy krążące tarcze i pierścień. Domyślnie A do decyzji; możliwy MIX (zapisać składniki). ACCEPT_ART tylko po wyborze właściciela i porównaniu w silniku.
- PD-011 [COM-07, ECO-02] Doświadczenie za zwykłą grupę mobów (ISS-006). Świat dawał poziom 1 (120 XP), symulacja żywego świata poziom 2 (240 XP) – drużyna świata przychodziła do Króla Śmierci poziom niżej (10 vs 11). CP041 ujednolica obie ścieżki na regule skalibrowanej (2): zatwierdzony balans CP028–CP033 bez zmian (ekonomia 8 światów 3287 > 2649 dusz, M+4 identyczne), Król za pierwszym razem ok. 83% w symulacji. Alternatywa B) poziom 1 w obu ścieżkach: Król ok. 50%, cała wyprawa 179/200, M+4 tyrania 91% → 66% (skill 0,6), margines ekonomii zrównoważony/pasywny +24% → +2–12% – wymaga przestrojenia. Domyślnie A (poziom 2).

## Otwarte problemy
- ISS-001 P1 [UI-01] Stary HUD (EncounterView.OnGUI) i FantasyHud mogą działać równocześnie; panele zasłaniają pole walki.
- ISS-002 P2 [ENV-01] Przenikające się segmenty sklepień (61 m² par) – przebudowa modułu Vault.
- ISS-003 P2 [OPS-04] Profil postprocesu sali tronowej DSM w prywatnym folderze; czysty checkout nie odtwarza CP029 w tej sali.
- ISS-004 P1 [CF-01] Bazy orka/trollki: ubiór w siatce, palce, powieki – integracja na main wstrzymana (Codex).
- ISS-005 P2 [AUD-02] Głosy U07/U08 bez odsłuchu właściciela; Talking Head używa ich jako placeholderów.
- ISS-006 P1 [COM-07] Król Śmierci w świecie: pierwsza próba przegrana 3/3 (szał 150 s); bez grafiki 166/200 wygranych – luka świat/otwarta arena; bez strojenia przed próbą w świecie. docs/production/RC_P0_P3_CP039.md
- ISS-007 P2 [OPS-04] Przycięcia klatek przy przejściach: Brama 116 ms, Sala Tronowa 107 ms, Most 65 ms (strumieniowanie sal? profiler w buildzie).
- ISS-008 P2 [ENV-02] Most nad otchłanią: płaska nieoteksturowana płaszczyzna widoczna z kamery gry.
- ISS-009 P2 [QA-01] Braki pomiarowe: światło Placu i Schodów, stinger startu bossa, 1440p i słabszy sprzęt – NOT RUN.
- ISS-010 P2 [AUD-07] Sprzeczne statusy pętli AMB_* w metadanych Fabryki Audio (prośba do Groka).
- ISS-011 P3 [UI-01] Typografia HUD 9–10 px w 1080p – po decyzji PD-003.
- ISS-012 P3 [UI-04] Kamera V2 oddala średnio ×1,34 – ocena właściciela.
- ISS-013 P3 [OPS-04] Pik startowy 84-134 ms w 5-8 s buildu (Plac nekropolii, pierwsze wejście) oraz rzadkie losowe oczekiwania Gfx.WaitForPresentOnGfxThread/DXGI 25-40 ms. Nie optymalizowano w ciemno - wymaga osobnego okna profilera na starcie.

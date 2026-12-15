# Dungeon Sovereign — graf produkcji v2

**Nowa polityka wykonania:** Claude i Cursor w jednym pionie, Codex prowadzi Character Factory. Cursor z modelem premium może pracować w obu pionach po rezerwacji; Grok/niepotwierdzony model = AUDIT_ONLY. Zachowano wszystkie 112 identyfikatorów i 226 krawędzi. Nie potwierdzono aktualnej gotowości zadań ani bieżących limitów. GDD/DECISIONS i obowiązujący HANDOFF są nadrzędne.

## Zasady wykonania

- Odczytaj aktualny Git, HANDOFF, statusy i rezerwacje. BASE jest raportowaną linią bazową, nie nowym testem.
- Wybierz 1–3 gotowe węzły; jedna aktywna rezerwacja zapisowa na węzeł i zakres plików. Rozdziel `owner` (pion) od `executor` (agent/model).
- Cursor premium nie ma stałego działu UI: może przejąć gameplay, UI, świat, modele lub animacje. CF wymaga uzgodnionego przekazania od Codexa; globalny URP/ProjectSettings, główny graf i integrację main prowadzi Claude, chyba że właściciel jawnie przekaże rolę.
- Przy kończącym się limicie zapisz stan i bezpiecznie przekaż zadanie. Grok nie kontynuuje zmian produkcyjnych; audyt tylko odczytowy i rekomendacje.
- Zależność oznacza dowód gotowości kontraktu, nie ukończenie całej dziedziny. Nie blokuj niezależnych gałęzi.
- Stany: PLANNED, READY, ACTIVE, BLOCKED, PARTIAL, TECH_PASS, ART_REVIEW, ACCEPT_ART, DEFERRED. Tylko właściciel nadaje ACCEPT_ART. BASELINE_REPORTED nie zastępuje walidacji.
- Placeholder jest jawny; nie jest finalną integracją. Każdy CP: commit, dowody, report_intel/publish_review według realnego HANDOFF, następne węzły. Bez cinematiców, bez zakupu kredytów, GPU przez istniejący guard.
- `CLA` to historyczny kod wspólnego pionu, a nie wyłączność Claude'a; `COD` to pion CF, nie wyłączność klienta Codex. Statusy produkcyjne utrzymuje koordynator, nie ten statyczny snapshot.

## Właściciele

- `CLA` — Pion wspólny Claude / Cursor — Gameplay, World, UI, Audio, integracja
- `COD` — Pion Character & Graphics — Codex, wsparcie premium Cursor po przekazaniu
- `QA` — SAVITAR — niezależny QA; Cursor Grok / FCC — audyt pomocniczy
- `GD` — Game Director + właściciel (decyzja)
- `WSP` — Koordynacja trzech środowisk; jeden wykonawca na zadanie

## Faza 0 — Stan i kontrola produkcji

### BASE — Punkt startowy CP029 (WSP)
- Zależności: —
- Rezultat: Odczyt HANDOFF, stan trzech środowisk (Cursor jeśli utworzony), aktualny ledger i bazowe buildy
- Bramka: Rozbieżności zapisane; nie nadpisano żadnego pliku; CP029 jako baseline raportowany, a nie nowy test.
- Status: BASELINE_REPORTED

### OPS-01 — Kontrakt agentów (WSP)
- Zależności: BASE
- Rezultat: Manifest zakresów, właścicieli plików, blokad i rezerwacji
- Bramka: Osobne katalogi, wspólne rezerwacje zadań, blokada GPU i procedura integracji sprawdzone bez ingerencji w cudzą sesję.
- Status: PLANNED

### OPS-02 — Rejestr zależności (CLA)
- Zależności: BASE
- Rezultat: Wersjonowany DAG, ID zadań, mapowanie do checkpointów
- Bramka: Brak cykli i osieroconych węzłów; wszystkie decyzje właściciela oznaczone.
- Status: PLANNED

### QA-01 — Linia bazowa dowodów (QA)
- Zależności: BASE
- Rezultat: Lista błędów P0–P3, zbiór referencji CP029 i CF-CP003
- Bramka: Każde ustalenie ma źródło, commit, warunki i ograniczenia.
- Status: PLANNED

### OPS-03 — Przegląd skilli (WSP)
- Zależności: OPS-01, OPS-02
- Rezultat: Porównanie SKILL.md, triggerów, narzędzi i reguł
- Bramka: Diff i uzasadnienie; wdrożenie skilli projektowych przez koordynatora po uzgodnieniu; brak zmian globalnych.
- Status: PLANNED

### OPS-04 — Odtwarzalny profil renderowania (CLA)
- Zależności: OPS-01, BASE
- Rezultat: Wersjonowana lub odtwarzalna konfiguracja postprocesu
- Bramka: Czysty checkout odtwarza profil CP029; bez publikacji prywatnych assetów.
- Status: PLANNED


## Faza 1 — Fundament prezentacji + bazy postaci

### UI-01 — Fundament HUD CP030 (CLA)
- Zależności: OPS-01, BASE
- Rezultat: Wybór uGUI/Toolkit/hybrydy, adaptery danych i pojedynczy aktywny HUD
- Bramka: Brak podwójnego HUD; UI czyta stan runtime; wybór technologii uzasadniony.
- Status: PLANNED

### UI-02 — Komponenty HUD (CLA)
- Zależności: UI-01
- Rezultat: Health, resource, castbar, status, selection, tooltip, cooldown
- Bramka: Testy 1080p i 1440p; kliknięcia UI nie wydają komend światu.
- Status: PLANNED

### UI-03 — Portret 3D V1 (CLA)
- Zależności: UI-01
- Rezultat: RenderTexture z rzeczywistej tożsamości postaci, pooling
- Bramka: Idle i reakcja na zdarzenie działają; ukryty panel nie renderuje bez potrzeby.
- Status: PLANNED

### AUD-01 — Voice Event Director V1 (CLA)
- Zależności: OPS-01, BASE
- Rezultat: Kolejka wypowiedzi, priorytet, TTL, speaker, kontekst
- Bramka: Brak losowego ucięcia; test start/faza/death i przerwanie jawnie kontrolowane.
- Status: PLANNED

### AUD-02 — Talking head V1 (CLA)
- Zależności: AUD-01, UI-03
- Rezultat: Panel, napisy PL/EN, zsynchronizowany portret
- Bramka: Nagranie 1× z dźwiękiem; panel znika po końcu, rozgrywka nie staje.
- Status: PLANNED

### ENV-01 — Naprawa modułu sklepień (CLA)
- Zależności: OPS-04, QA-01
- Rezultat: Kit bez nakładania segmentów, walidator geometrii
- Bramka: Audyt przed/po; schody i mosty nadal widoczne; brak nowych konfliktów.
- Status: PLANNED

### ENV-02 — Kontrakt materiałów i oświetlenia (CLA)
- Zależności: OPS-04
- Rezultat: Profile kamień/metal/mrok/ciepłe płomienie, limity VFX
- Bramka: Porównywalny kadr, brak przepaleń postaci; import normalnych liniowy.
- Status: PLANNED

### CF-01 — Audyt i domknięcie baz orka i trollki (COD)
- Zależności: OPS-01, BASE
- Rezultat: Palce, powieki, ubiór oddzielony, stabilna topologia
- Bramka: Test animacji, UV i rig; osobny zapis przed/po; nie oznaczaj ACCEPT_ART.
- Status: PLANNED

### CF-02 — Kontrakt tożsamości wizualnej (COD)
- Zależności: OPS-01
- Rezultat: Stable HeroId, wygląd, warianty głowy, attachment i maski
- Bramka: Zapis/odczyt zachowuje wygląd; brak generowania na żywo z AI.
- Status: PLANNED

### CF-03 — Rig i chwyt bazowy (COD)
- Zależności: CF-01
- Rezultat: Rig palców, dłonie, standard grip, test stóp
- Bramka: Chód, bieg, broń, blok, cast w 1×; brak skrajnych deformacji.
- Status: PLANNED

### CF-04 — Pakiet integracyjny baz ras (COD)
- Zależności: CF-02, CF-03
- Rezultat: Manifest, zależności, licencje, skala, GUID i klipy
- Bramka: Import w klonie, rollback i testy; przekazanie dopiero po checkpoincie.
- Status: PLANNED

### QA-02 — Odbiór prezentacji V1 (QA)
- Zależności: QA-01, UI-02, UI-03, AUD-02, ENV-01, ENV-02
- Rezultat: Raport HUD, portretu, audio i renderingu
- Bramka: Nagrania 1×, dowody z buildu, porównanie CP029; bez akceptacji art w imieniu właściciela.
- Status: PLANNED

### INT-01 — Integracja pierwszych baz (CLA)
- Zależności: CF-04, QA-01
- Rezultat: Warunkowy cherry-pick po przeglądzie właściciela, testy gry
- Bramka: Skala, ruch, chwyt, LOD, NavMesh i walka bez regresji; rollback gotowy.
- Status: PLANNED

### GATE-01 — Bramka fundamentów prezentacji (GD)
- Zależności: QA-02
- Rezultat: Decyzje dotyczące HUD, portretu i voice framework
- Bramka: TECHNICAL PASS oddzielony od ART REVIEW; otwarte braki w backlogu.
- Status: PLANNED


## Faza 2 — Komponenty produkcyjne i mechaniki bazowe

### UI-04 — Obserwacja 5 bohaterów (CLA)
- Zależności: UI-02, UI-03
- Rezultat: Panel drużyny, zaznaczenie, śledzenie kamerą
- Bramka: Tożsamość i zdrowie zgodne z runtime; brak bezpośredniej kontroli bohaterów.
- Status: PLANNED

### UI-05 — Raid HUD skalowalny (CLA)
- Zależności: UI-04
- Rezultat: Grupy 10–40, filtr roli, wybrany portret, limity aktualizacji
- Bramka: Test danych 5/20/40, brak przepełnienia i niewidocznego inputu.
- Status: PLANNED

### UI-06 — System motywów i ikon (CLA)
- Zależności: UI-02, GATE-01
- Rezultat: Style, 9-slice, stany interakcji, manifest assetów
- Bramka: Zamiana motywu bez zmiany logiki; właściciel wybiera kierunek art.
- Status: PLANNED

### UI-07 — Minimapa i selekcja świata (CLA)
- Zależności: UI-04, UI-06
- Rezultat: Wspólne zaznaczenie, widoczne cele i ograniczenia wiedzy
- Bramka: Klik minimapy działa; brak click-through i wszechwiedzy.
- Status: PLANNED

### AUD-03 — Voice Profile Registry (CLA)
- Zależności: AUD-02
- Rezultat: Profile postaci, locale, źródła, prawa i fallback
- Bramka: Brak plików bez licencji; 2–3 odróżnialne profile z wariantami kontekstowymi.
- Status: PLANNED

### AUD-04 — Audio Mixer i budżet głosów (CLA)
- Zależności: AUD-03
- Rezultat: Kanały, ducking, limity, ustawienia głośności
- Bramka: Test jednoczesnych SFX i dialogu; brak clippingu; suwaki działają.
- Status: PLANNED

### ENV-03 — Trim sheets i ornamenty (CLA)
- Zależności: ENV-01, ENV-02
- Rezultat: Próbka kitu z reliefami, filarami i posadzką
- Bramka: UV, skala i materiał zweryfikowane; co najmniej dwa układy modułów bez z-fightingu.
- Status: PLANNED

### ENV-04 — Sala modelowa V2 (CLA)
- Zależności: ENV-03
- Rezultat: Reprezentatywne pomieszczenie z nowym kitem
- Bramka: Build 1× i porównanie CP029; status PARTIAL do decyzji art.
- Status: PLANNED

### ENV-05 — Kontrakt room prefab (CLA)
- Zależności: ENV-03
- Rezultat: Kotwice drzwi, spawny, nav, occlusion i LOD
- Bramka: Dwa układy z tym samym prefabem działają bez ręcznych poprawek.
- Status: PLANNED

### COM-01 — Kontrakty zdarzeń walki (CLA)
- Zależności: BASE, OPS-01
- Rezultat: Stable entity ID, cast/hit/death/phase, czas symulacji
- Bramka: Replay tych samych wejść odtwarza kolejność zdarzeń, UI i audio są obserwatorami.
- Status: PLANNED

### COM-02 — Synchronizacja animacji bojowych (CLA)
- Zależności: COM-01
- Rezultat: Powiązanie cast, projectile, hit, cancel z animacją
- Bramka: Nagranie kilku zdolności w 1×; brak podwójnego damage i fałszywych trafień.
- Status: PLANNED

### COM-03 — Threat i role (CLA)
- Zależności: COM-01
- Rezultat: Threat, taunt, heal priority, aggro reset
- Bramka: Scenariusze tank/heal/DPS i utrata tanka z oczekiwanymi rezultatami.
- Status: PLANNED

### COM-04 — Mechaniki bossów jako dane (CLA)
- Zależności: COM-01
- Rezultat: Fazy, telegraph, adds, przerwania i enrage
- Bramka: Dwa encounter profile bez duplikacji logiki; czytelny telegraph.
- Status: PLANNED

### CF-05 — Modularne wyposażenie V2 (COD)
- Zależności: CF-02, CF-03
- Rezultat: Sloty, maski włosów, głowy, dłoni i pancerza
- Bramka: Zmiana zestawu w klonie bez clippingu w ruchu; GUID stabilne.
- Status: PLANNED

### CF-06 — Biblioteka ruchu V2 (COD)
- Zależności: CF-03
- Rezultat: Lokomocja, walk/cast/hit/death dla pierwszych baz
- Bramka: Klipy z metadanymi, pełna prędkość, test broni i stóp.
- Status: PLANNED

### CF-07 — Portretowy rig i mimika (COD)
- Zależności: CF-02, CF-03
- Rezultat: Jaw/eyes/blink i fallback na brak blendshape
- Bramka: Portret nie deformuje twarzy; nie deklaruj lip-sync bez dowodu.
- Status: PLANNED

### CF-08 — Pakiet modularny do integracji (COD)
- Zależności: CF-05, CF-06, CF-07
- Rezultat: Zestaw modeli, animatorów, portretów i manifest
- Bramka: Testy w klonie; review art właściciela, raport znanych wad.
- Status: PLANNED

### SIM-01 — Tożsamość trwała bohatera (CLA)
- Zależności: BASE, COM-01
- Rezultat: Hero ID, race/class/spec, historia i serializacja
- Bramka: Ten sam ID przy powrocie z wyprawy; brak duplikacji i utraty danych.
- Status: PLANNED

### SIM-02 — Model klas/spec i statystyk (CLA)
- Zależności: SIM-01
- Rezultat: Jawne kontrakty statów, buildów i zdolności
- Bramka: Zmiana gear/talent przelicza wartości; walidacja legalnych ról.
- Status: PLANNED

### SIM-03 — Dane przedmiotów i BiS (CLA)
- Zależności: SIM-01, SIM-02
- Rezultat: Budżet itemów, sloty, drop eligibility i porównanie buildów
- Bramka: Różne spec wybierają różne itemy; bez globalnego BiS dla wszystkich.
- Status: PLANNED

### SIM-04 — Formowanie drużyn (CLA)
- Zależności: SIM-01, SIM-02
- Rezultat: Role, relacje, dostępność, preferencje
- Bramka: 1 tank/1 healer/3 DPS dla pięciu; brak nielegalnych składów.
- Status: PLANNED

### ARCH-01 — Graf pomieszczeń (CLA)
- Zależności: ENV-05
- Rezultat: Room ID, wejścia, progresja, connectivity
- Bramka: Wykrywa niedostępne pomieszczenia i drogi; mapowanie do sceny.
- Status: PLANNED

### ARCH-02 — Edycja layoutu V1 (CLA)
- Zależności: ARCH-01
- Rezultat: Place, rotate, remove, preview i walidacja
- Bramka: Poprawne i błędne rozmieszczenie; undo i brak niszczenia istniejących danych.
- Status: PLANNED

### QA-03 — Audyt rzeczywistego gameplayu (QA)
- Zależności: UI-05, ENV-04, COM-02, AUD-04
- Rezultat: Porównanie CP029 i nowych systemów
- Bramka: Materiał 1× z normalnym dźwiękiem; wady klasyfikowane P0–P3.
- Status: PLANNED

### INT-02 — Integracja wyposażenia i portretów (CLA)
- Zależności: CF-08, UI-03, COM-02
- Rezultat: Pakiet Character Factory (Codex lub delegowany Cursor) w realnej scenie, kompatybilny event adapter
- Bramka: Po akceptacji art; 5/20/40 smoke test, bez regresji w main.
- Status: PLANNED

### GATE-02 — Bramka zintegrowanych fundamentów (GD)
- Zależności: QA-03, ARCH-02, SIM-04
- Rezultat: Ocena gotowości do rozbudowy mechanik
- Bramka: Nie wymaga art final; niespełnione zależności blokują tylko dotknięte gałęzie.
- Status: PLANNED


## Faza 3 — Pełna pętla reverse-MMORPG

### COM-05 — Taktyka przestrzenna V2 (CLA)
- Zależności: COM-03, COM-04
- Rezultat: LOS, unikanie stref, pozycje, przerwania
- Bramka: Scenariusze na różnych układach aren; AI nie zna ukrytych stref.
- Status: PLANNED

### COM-06 — Pamięć encounterów (CLA)
- Zależności: COM-05
- Rezultat: Wiedza zależna od doświadczenia, błędy i adaptacja
- Bramka: Powtórne próby zmieniają zachowanie bez omniscience.
- Status: PLANNED

### COM-07 — Budżet trudności N/H/M (CLA)
- Zależności: COM-04, COM-05
- Rezultat: Profile mechanik i statów, walidacja poziomów
- Bramka: Różnice nie ograniczają się do HP; wcześniejsze profile działają.
- Status: PLANNED

### COM-08 — Mythic+ overlay (CLA)
- Zależności: COM-07, COM-06
- Rezultat: Klucze, timer, afiksy, progresja
- Bramka: Osobna warstwa, klucz aktualizowany raz po rozstrzygnięciu.
- Status: PLANNED

### COM-09 — Duży raid runtime (CLA)
- Zależności: COM-05, UI-05
- Rezultat: Składy do 40, wydajne cele i planowanie ruchu
- Bramka: Deterministyczne smoke testy 10/20/40; pomiary CPU/GPU.
- Status: PLANNED

### ARCH-03 — Kreator encounterów (CLA)
- Zależności: ARCH-02, COM-04
- Rezultat: Spawny, pule obrońców, fazy, budżety
- Bramka: Dwa różne encountery zbudowane danymi, nie skryptami sceny.
- Status: PLANNED

### ARCH-04 — Pułapki i patrole (CLA)
- Zależności: ARCH-02, ENV-05
- Rezultat: Modułowe obiekty, warunki, trasy i koszty
- Bramka: Wykrywanie nielegalnych tras i rozstawień; test runtime.
- Status: PLANNED

### ARCH-05 — Plan Władcy (CLA)
- Zależności: ARCH-03, ARCH-04
- Rezultat: Dane layoutu, obrońców, trudności i uprawnień
- Bramka: Wersjonowany plan da się wczytać, legalność sprawdzona.
- Status: PLANNED

### SIM-05 — Popyt na wyprawy (CLA)
- Zależności: SIM-03, SIM-04
- Rezultat: BiS, reputacja, ryzyko, czas i konkurencja
- Bramka: Scenariusze pokazują zmiany wyboru przy modyfikacji loot i ryzyka.
- Status: PLANNED

### SIM-06 — Gildie i relacje (CLA)
- Zależności: SIM-04, SIM-01
- Rezultat: Trwałe grupy, historia, rekrutacja i współpraca
- Bramka: Bohaterowie zmieniają wybór przez relacje; save round-trip.
- Status: PLANNED

### SIM-07 — Cykl autonomicznej wyprawy (CLA)
- Zależności: SIM-05, COM-06
- Rezultat: Plan, podróż, próba, powrót, rozwój
- Bramka: Powracający bohater zachowuje ID, wiedzę i ekwipunek.
- Status: PLANNED

### SIM-08 — Symulacja szczegółowa/uproszczona (CLA)
- Zależności: SIM-07, COM-09
- Rezultat: Przełączanie poziomu szczegółów i kontrakt wyników
- Bramka: Uzgodniona tolerancja błędu na zbiorze seedów; brak duplikacji wyniku.
- Status: PLANNED

### ECO-01 — Księga łupów (CLA)
- Zależności: SIM-03, SIM-07
- Rezultat: Mint/award/claim, unikalny ID transakcji
- Bramka: Brak duplikacji po powtórzeniu zapisu lub zdarzenia.
- Status: PLANNED

### ECO-02 — Ekonomia Władcy V2 (CLA)
- Zależności: ECO-01, SIM-05
- Rezultat: Koszty, zasoby, utrzymanie, przepływy
- Bramka: Bilans odtwarzalny; unikanie arbitrażu i bezkosztowej pętli.
- Status: PLANNED

### ECO-03 — Reputacja i ryzyko (CLA)
- Zależności: ECO-02, COM-07
- Rezultat: Wpływ wizyt i wyników, atrakcyjność vs zagrożenie
- Bramka: Dungeon nie jest premiowany wyłącznie za wipe; scenariusze porównawcze.
- Status: PLANNED

### CF-09 — Bazy kolejnych ras A (COD)
- Zależności: CF-08
- Rezultat: Priorytety według GDD i akceptacji art, bez automatycznych zakupów
- Bramka: Każda baza przechodzi ten sam rig/UV/LOD/anim gate.
- Status: PLANNED

### CF-10 — Biblioteka głów i fryzur (COD)
- Zależności: CF-05, CF-09
- Rezultat: Warianty tożsamości z maskami
- Bramka: Portrety i full-body zgodne; różne hełmy bez clippingu.
- Status: PLANNED

### CF-11 — Animacje archetypów klas (COD)
- Zależności: CF-06, CF-09
- Rezultat: Melee, ranged, caster, heal, shield
- Bramka: Zestawy działają z profilem broni i skalą ras; 1× dowody.
- Status: PLANNED

### CF-12 — Pakiety wyposażenia i materiałów (COD)
- Zależności: CF-10, CF-11
- Rezultat: Odróżnialne zestawy, sloty, LOD i PBR
- Bramka: Próbki z dwóch ras; budżety jawne i bez regresji.
- Status: PLANNED

### UI-08 — Dungeon Architect UI (CLA)
- Zależności: UI-06, ARCH-02
- Rezultat: Paleta, podgląd, koszty, błędy i undo
- Bramka: Komendy wykonują istniejące działania; invalid placement czytelny.
- Status: PLANNED

### UI-09 — Kartoteka bohatera (CLA)
- Zależności: UI-06, SIM-01, SIM-03
- Rezultat: Obserwowany gear, historia, wiedza dostępna Władcy
- Bramka: Spójność z portretem i realnym wyposażeniem; brak edycji wroga.
- Status: PLANNED

### UI-10 — Panel ekonomii i łupów (CLA)
- Zależności: UI-06, ECO-02, ECO-03
- Rezultat: Bilans, popyt, pule nagród, ograniczenia
- Bramka: Pochodzenie liczb wskazane; zmiana puli ma realny efekt.
- Status: PLANNED

### UI-11 — Raport wyprawy (CLA)
- Zależności: UI-06, ECO-01, SIM-07
- Rezultat: Loot, wynik, nauka, zyski Władcy
- Bramka: Liczby wynikają z logu; wyraźnie oddzielone zwycięstwo bohaterów od Władcy.
- Status: PLANNED

### AUD-05 — Głosy bohaterów i czat (CLA)
- Zależności: AUD-04, COM-06, SIM-06
- Rezultat: Eventy, humor, cooldown i role
- Bramka: Bez ciągłego spamu; komunikaty wynikają z rzeczywistych wydarzeń.
- Status: PLANNED

### SAVE-01 — Wersjonowany zapis V1 (CLA)
- Zależności: SIM-01, ARCH-05, ECO-01
- Rezultat: Stan świata, layoutu, transakcji i bohaterów
- Bramka: Round-trip, backup, niepełny zapis wykrywany; migracja na test fixture.
- Status: PLANNED

### QA-04 — Audyt pętli gry (QA)
- Zależności: COM-09, ARCH-05, SIM-08, ECO-03, SAVE-01
- Rezultat: Test kilku wypraw, powrotów i zmiany planu
- Bramka: Porównanie seedów, logi, zapis/odczyt, jasne niezweryfikowane zakresy.
- Status: PLANNED

### INT-03 — Integracja rozszerzonego rosteru (CLA)
- Zależności: CF-12, INT-02, COM-09
- Rezultat: Prefab/animation mapping i wydajność w grze
- Bramka: Warunkowa akceptacja właściciela; 40 bohaterów i rollback.
- Status: PLANNED

### GATE-03 — Bramka pętli reverse-MMORPG (GD)
- Zależności: QA-04, UI-08, UI-11
- Rezultat: Ocena strategii, powracających bohaterów i ekonomii
- Bramka: Decyzje balansu, ryzyka i zakresu; brak deklaracji gotowego produktu.
- Status: PLANNED


## Faza 4 — Żywy świat i polityka

### WORLD-01 — Model regionów i podróży (CLA)
- Zależności: SIM-08, SAVE-01
- Rezultat: Region ID, połączenia, odległości, węzły dungeonów
- Bramka: Dwa regiony i podróż z utrwalonym stanem.
- Status: PLANNED

### WORLD-02 — Frakcje i niezależni Władcy (CLA)
- Zależności: WORLD-01, SIM-06
- Rezultat: Przynależność niezależna od roli, relacje, zdarzenia
- Bramka: Dwie strony bohaterów i niezależni Crypt Lords; brak sztucznego czwartego bloku.
- Status: PLANNED

### WORLD-03 — Rywalizacja dungeonów (CLA)
- Zależności: WORLD-02, SIM-05, ECO-03
- Rezultat: Alternatywne cele, popyt i strategie rywali
- Bramka: Wyprawy wybierają różne cele w zależności od danych.
- Status: PLANNED

### WORLD-04 — Wywiad i niepewność (CLA)
- Zależności: WORLD-02
- Rezultat: Scouting, zakres wiedzy, aktualność i koszty
- Bramka: Nieujawnione dane nie przeciekają przez UI ani logi.
- Status: PLANNED

### WORLD-05 — Dyplomacja V1 (CLA)
- Zależności: WORLD-03, WORLD-04
- Rezultat: Pakty, relacje, warunki i konsekwencje
- Bramka: Stan paktu wygasa i ma realny efekt; decyzje nie są dekoracyjne.
- Status: PLANNED

### WORLD-06 — Zdarzenia strategiczne (CLA)
- Zależności: WORLD-05, SAVE-01
- Rezultat: Przyczynowość, kalendarz, event log
- Bramka: Zapis odtwarza wynik; nie ma losowych zmian bez przyczyny.
- Status: PLANNED

### ENV-06 — Drugi kit biomu (CLA)
- Zależności: ENV-04, ENV-05
- Rezultat: Prototyp środowiska innego niż nekropolia
- Bramka: Ten sam kontrakt room prefab, odrębna stylistyka, dwie przykładowe sale.
- Status: PLANNED

### ENV-07 — Biblioteka architektury V2 (CLA)
- Zależności: ENV-06, ARCH-04
- Rezultat: Katalog kitów, walidacja skali, materiałów i kolizji
- Bramka: Zgodność systemowa; żadnej obietnicy pełnego świata.
- Status: PLANNED

### CF-13 — Bazy kolejnych ras B (COD)
- Zależności: CF-12
- Rezultat: Pozostałe zatwierdzone rodziny anatomiczne
- Bramka: Każda rasa ma bramkę jakości, bez kopiowania cudzych postaci.
- Status: PLANNED

### CF-14 — Unikalni bossowie i bestie (COD)
- Zależności: CF-13, CF-11
- Rezultat: Osobne kategorie UNIQUE_FIXED i CREATURE_VARIANTS
- Bramka: Różne sylwetki, klipy i dowody; niewymuszona modularność.
- Status: PLANNED

### CF-15 — Przywódcy i portrety fabularne (COD)
- Zależności: CF-12, CF-13
- Rezultat: Modele według zaakceptowanych referencji
- Bramka: Spójny styl i odrębne profile, bez cinematiców.
- Status: PLANNED

### UI-12 — Mapa świata (CLA)
- Zależności: UI-06, WORLD-01, WORLD-04
- Rezultat: Warstwy regionów, wpływów, wiedzy i podróży
- Bramka: Nie pokazuje ukrytej informacji, powiązana z runtime.
- Status: PLANNED

### UI-13 — Rada i dyplomacja (CLA)
- Zależności: UI-12, WORLD-05
- Rezultat: Portrety rozmówców, propozycje, konsekwencje
- Bramka: Wybory wywołują legalne komendy, nie sterują NPC bez uprawnień.
- Status: PLANNED

### UI-14 — Gildie i wywiad UI (CLA)
- Zależności: UI-09, SIM-06, WORLD-04
- Rezultat: Profile gildii, członkowie, wyprawy, niepewność
- Bramka: Dane filtrowane przez wiedzę gracza.
- Status: PLANNED

### UI-15 — Rozwój Władcy — koncepcja i prototyp (CLA)
- Zależności: UI-10, ECO-03, WORLD-06
- Rezultat: Graf odblokowań jako dane po decyzji GD
- Bramka: Brak automatycznego zatwierdzenia reguł z makiet; legalne prerequisites.
- Status: PLANNED

### QA-05 — Audyt świata i polityki (QA)
- Zależności: WORLD-06, ENV-07, UI-13, UI-14
- Rezultat: Scenariusze rywalizacji, dyplomacji i widoczności
- Bramka: Dowody z symulacji i gry; nieujawniona wiedza nie przecieka.
- Status: PLANNED

### GATE-04 — Bramka żywego świata (GD)
- Zależności: QA-05
- Rezultat: Zatwierdzenie kierunku świata i ekonomii
- Bramka: Decyzje dotyczące kolejnych biomów i mechanik kampanii.
- Status: PLANNED


## Faza 5 — Kampania i zawartość

### CAM-01 — Kampania jako graf stanów (CLA)
- Zależności: WORLD-06, GATE-04
- Rezultat: Cele, flagi, decyzje i przejścia, wersjonowanie
- Bramka: Rozgałęzienia mają warunki, save i testy; bez cutscenek.
- Status: PLANNED

### CAM-02 — Ścieżka dominacji (CLA)
- Zależności: CAM-01, WORLD-05
- Rezultat: Pierwszy odcinek kampanii i konsekwencje
- Bramka: Dwie decyzje wpływają na świat; cele i porażki czytelne.
- Status: PLANNED

### CAM-03 — Ścieżka ochronna (CLA)
- Zależności: CAM-01, WORLD-05, ENV-07
- Rezultat: Prototyp alternatywnej współpracy i obrony
- Bramka: Wspólne systemy, bez drugiego silnika i bez odwracania reguł AI.
- Status: PLANNED

### CAM-04 — Wspólne wydarzenia fabularne (CLA)
- Zależności: CAM-02, CAM-03
- Rezultat: Narracja, rada, postacie i reakcje zależne od stanu
- Bramka: Brak sprzecznych flag; scenariusze testowe obu ścieżek.
- Status: PLANNED

### COM-10 — Kolekcja encounterów V2 (CLA)
- Zależności: COM-08, COM-09, CF-14
- Rezultat: Zróżnicowane mechaniki, budżety, przegląd trudności
- Bramka: Każda mechanika posiada kontrę i telemetryczne dowody.
- Status: PLANNED

### ARCH-06 — Katalog dungeonów i szablonów (CLA)
- Zależności: ARCH-05, ENV-07, COM-10
- Rezultat: Warianty układów, encounterów i środowisk
- Bramka: Kilka odtwarzalnych szablonów, brak ręcznej zależności od jednej sceny.
- Status: PLANNED

### SIM-09 — Długoterminowa progresja (CLA)
- Zależności: SIM-08, WORLD-03
- Rezultat: Wzrost siły, odpoczynek, ryzyko, powtarzalność
- Bramka: Wielodniowe seedy bez runaway i bez utraty ID.
- Status: PLANNED

### ECO-04 — Balans gospodarki (CLA)
- Zależności: ECO-03, SIM-09
- Rezultat: Analiza popytu, kosztów i nagród w serii seedów
- Bramka: Brak dominującej bezkosztowej strategii w zestawie testowym.
- Status: PLANNED

### CF-16 — Spójność rosteru (COD)
- Zależności: CF-14, CF-15
- Rezultat: Audyt palety, skali, wyposażenia i animacji
- Bramka: Porównanie w tych samych warunkach; owner art review.
- Status: PLANNED

### INT-04 — Integracja rosteru V2 (CLA)
- Zależności: CF-16, ARCH-06
- Rezultat: Import wyłącznie zaakceptowanych pakietów
- Bramka: Czysty build, test animacji i obciążeń; dokumentacja rollbacku.
- Status: PLANNED

### AUD-06 — Dialogi kampanii i locale (CLA)
- Zależności: AUD-05, CAM-04, CF-15
- Rezultat: Kolejki, portrety, wybory, napisy i profile
- Bramka: Synchronizacja i lokalizacja w gameplayu; licencje w manifestach.
- Status: PLANNED

### UI-16 — Menu kampanii i zapisy (CLA)
- Zależności: UI-12, CAM-04
- Rezultat: Wybór kampanii, load/save, kontynuacja i ustawienia
- Bramka: Operacje na prawdziwych danych, obsługa błędnego zapisu.
- Status: PLANNED

### UI-17 — Dostępność i ergonomia (CLA)
- Zależności: UI-15, UI-16
- Rezultat: Skalowanie, kontrast, sterowanie, ograniczenie efektów
- Bramka: 1080p/1440p/4K/ultrawide; czytelne długie etykiety, remap.
- Status: PLANNED

### QA-06 — Audyt kampanii i powtarzalności (QA)
- Zależności: CAM-04, ECO-04, ARCH-06, AUD-06, UI-17
- Rezultat: Scenariusze obu ścieżek, progresja i balans
- Bramka: Materiał z realnych prób; osobne bugi od opinii art.
- Status: PLANNED

### GATE-05 — Bramka rozbudowanego prototypu (GD)
- Zależności: QA-06
- Rezultat: Ocena czytelności, zabawy i skalowalności
- Bramka: Właściciel wybiera dalszą produkcję; nie jest to finalny release.
- Status: PLANNED


## Faza 6 — Skala, stabilizacja i decyzja o następnym etapie

### PERF-01 — Profilowanie wieloskalowe (CLA)
- Zależności: GATE-05, INT-04
- Rezultat: CPU/GPU/RAM/VRAM, 5/20/40, różne profile
- Bramka: Porównywalne buildy, ustalone progi i najgorsze przypadki.
- Status: PLANNED

### PERF-02 — Optymalizacja assetów (COD)
- Zależności: CF-16, PERF-01
- Rezultat: LOD, atlas, skinning i budżety wg pomiarów
- Bramka: Porównanie wizualne i pomiar przed/po, bez regresji sylwetki.
- Status: PLANNED

### PERF-03 — Integracja optymalizacji (CLA)
- Zależności: PERF-01, PERF-02
- Rezultat: Streaming, batching, culling, portrety i symulacja
- Bramka: Pomiary po integracji; brak ukrywania gameplayu i regresji.
- Status: PLANNED

### QA-07 — Długie testy i kompatybilność (QA)
- Zależności: PERF-03, SAVE-01
- Rezultat: Soak test, save/load, błędy, regresje
- Bramka: Lista środowisk, seedów, logów; ograniczenia jawne.
- Status: PLANNED

### OPS-05 — Odtwarzalny build i dystrybucja (CLA)
- Zależności: QA-07
- Rezultat: Instrukcja builda, manifest wersji, zasady prywatności
- Bramka: Czysty checkout i build, brak sekretów i nieuprawnionych assetów.
- Status: PLANNED

### GATE-06 — Ocena gotowości kolejnego etapu (GD)
- Zależności: OPS-05, QA-07
- Rezultat: Decyzja o dalszych sprintach, scope i długu
- Bramka: Bez daty release; multiplayer i cinematics wymagają osobnej decyzji.
- Status: PLANNED

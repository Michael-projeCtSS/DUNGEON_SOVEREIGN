# Standard dopasowania włosów, brody i hełmu (od U09 CP026, obowiązkowy)

Źródło: Game Director, przegląd CP025 (§2). Standard obowiązuje Claude Code i Codexa.

Dotyczy każdej postaci z osobną siatką włosów, brody, wąsów, bokobrodów lub hełmu: bohaterów modularnych, ras obu płci, przywódców i Crypt Lords. Uzupełnia `docs/CHARACTER_GEOMETRY_STANDARD.md`. Włosy i broda są osobnymi siatkami. Nigdy nie są teksturą malowaną na ciele.

## 1. Punkty charakterystyczne głowy
Mierzone automatycznie na siatce ciała w pozie spoczynkowej (wzorzec: `tools/blender/u09_tankc_assemble.py`: `place_beard`, `hair_cap`, `place_hair`). Wartości zapisywane są do `fit.json` postaci.

| Punkt | Definicja | Zastosowanie |
|---|---|---|
| H0 | staw `Head`; `hl` = wysokość `Head → HeadTop_End` | jednostka wszystkich wysokości |
| Linia ust | H0 + 0,23 hl, przód warg na osi twarzy | wąsy, otwór ust brody |
| Szczęka | szerokość ciała na wysokości H0 + 0,30 hl | skala brody (1,25 × szczęka) |
| Linia włosów | przód: 0,62–0,68 hl nad H0 (ok. 2 palce nad łukiem brwiowym); skronie: 0,55 hl | krawędź czepca włosów |
| Ucho | najbardziej boczne punkty w paśmie 0,25–0,50 hl | wycięcie nad uchem, zasięg bokobrodów |
| Kość policzkowa | maksimum szerokości w paśmie 0,30–0,42 hl przed uchem | dolny koniec bokobrodu |
| Kark | tył szyi na wysokości `Neck` + 0,4 × (H0 − `Neck`) | dolna krawędź włosów z tyłu, start warkocza |
| Oczy | kości `LeftEye` / `RightEye` | zakaz zasłaniania przez hełm |

## 2. Procedura
1. **Czepiec (scalp cap):** pasmo skóry czaszki powyżej linii włosów, odsunięte o 2 mm wzdłuż normalnej. Krawędź czepca wygładzona: 3 iteracje Laplace'a wzdłuż konturu. Rozmycie koloru 6–10 mm od krawędzi do koloru skóry, bez twardej linii.
2. **Włosy:** rejestracja na czepcu (skala w osiach: szerokość i głębokość 1,12 × czaszka; wysokość od korony do karku). Bez wypychania pasm wzdłuż normalnych, bo to gniecie rzeźbę. Zamiast tego jednolite powiększenie wokół środka czaszki w krokach 1 % (do 8 %), aż mniej niż 4 % czepca leży głębiej niż 4 mm. Ściany głębiej niż 1 cm usuwamy.
3. **Skronie i uszy:** włosy nie wchodzą w ucho. Wierzchołki w kapsule ucha (promień 2,5 cm) zsuwamy nad i za ucho z wygaszeniem na 1,5 cm.
4. **Bokobrody:** dolny koniec na wysokości kości policzkowej, w odległości ≤ 3 mm od skóry policzka (shrinkwrap pasma 0,30–0,55 hl z wygaszeniem). Między włosami a brodą nie może być szczeliny ponad 4 mm.
5. **Broda i wąsy:**
   - skala 1,25 × szczęka;
   - przód wąsów 1,3 cm przed wargami, na linii ust;
   - otwór ust 8 % wysokości brody;
   - tylna część bloku (ponad 6 mm pod skórą) usunięta.
   Wąsy łączą się z twarzą: nie ma szczeliny ponad 3 mm między dolną krawędzią wąsów a górną wargą (pomiar na osi i ±1,5 cm).
6. **Deformacja z żuchwą:** broda poniżej linii ust ma wagi kości `LowerFace`: 1,0 na brodzie, gradient do 0 na linii ust. Wąsy i bokobrody idą za `Head`. Test: otwarcie żuchwy o 18° nie odsłania szczeliny broda–skóra ponad 5 mm.
7. **Hełm:**
   - sztywny na `Head`, 0 przecięć z czaszką (`u09_helmet_fit.py`);
   - dolna krawędź przodu ≥ 1,0 cm nad górną powieką;
   - pole widzenia: odcinek oko → punkt 1 m przed twarzą nie przecina hełmu w stożku ±20° w poziomie i ±12° w pionie;
   - włosy pod hełmem są ukryte (slot ModularOutfit `HAIR` ukrywany przez `HELM`), broda zostaje.
8. **Materiały:**
   - włosy i broda bez metaliczności i bez mapy normalnych z image-to-3D (rozbija pasma na plamy);
   - gładkość 0,18–0,26;
   - mapa alfa tylko z ręcznie zweryfikowaną krawędzią.

## 3. Kryteria odbioru (JSON w raporcie)
| Pomiar | Próg |
|---|---|
| czepiec głębiej niż 4 mm w skórze | < 4 % |
| szczelina wąsy–warga | ≤ 3 mm |
| szczelina bokobrody–policzek | ≤ 3 mm |
| szczelina broda–skóra przy 18° żuchwy | ≤ 5 mm |
| hełm – górna powieka | ≥ 10 mm |
| stożek widzenia | 0 przecięć |

Wizualnie: zbliżenia przód | bok | tył | 3/4 głowy w Unity (Play Mode, idle i mowa). Oceny artystycznej nie zastępuje pomiar: ACCEPT_ART nadaje tylko właściciel.

## 4. Inne głowy
Punkty są względne (`hl`, szerokość szczęki, kości), więc ta sama procedura działa dla:
- krasnoludów (krótka szyja, szeroka szczęka);
- ludzi i elfów (wyższa linia włosów, uszy elfów: kapsuła ucha wydłużona wzdłuż kości ucha, jeśli istnieje);
- orków i trolli (kły: otwór ust 12 %, wąsy nad kłami).

Fryzurę i brodę dobiera się do rasy i płci według danych w `Data/Characters`. Jedna siatka fryzury może trafić na różne głowy wyłącznie przez tę procedurę, bez ręcznego przesuwania.

## 5. Stan wdrożenia (CP026)
- Zrealizowane w asemblerze HERO-TANK-C: punkty 1, 2, 5, 6 (broda na `LowerFace`), 7 (0 przecięć, włosy ukryte pod hełmem), 8.
- Do wdrożenia (zadania CP027): wygładzenie krawędzi czepca i przejście koloru (1), kapsuła ucha (3), shrinkwrap bokobrodów (4), automatyczne pomiary szczelin i stożka widzenia (3, 7) zapisywane do `fit.json`.

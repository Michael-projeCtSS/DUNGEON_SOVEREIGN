# U08E · przegląd atlasu ras (09.12.2026)

Źródło: zrzuty z Unity z U03-ATLAS (`reports/U03-ATLAS/media/atlas_lineup_unity.webp`, `atlas_views_1..4.webp`, `face_variants.webp`) oraz modele w `Art/Characters/U03`, `U03F`. Ocena wykonawcy; ACCEPT_ART nadaje tylko właściciel.

| Rasa / płeć | Sylwetka i proporcje | Twarz i oczy | Dłonie | Nogi i stopy | Materiał | Decyzja U08 |
|---|---|---|---|---|---|---|
| Człowiek M | Poprawna, atletyczna, ale generyczna | **Rozmyta tekstura, oczy namalowane płasko, usta rozmazane**; morfy twarzy prawie niewidoczne | Spłaszczone, palce zlane | Nogi szeroko w pozie T | Skóra bez roughness, „plastik” | Twarz i dłonie: nowa geometria głowy + tekstura 4096; zachować tułów |
| Człowiek K | Poprawna | Jak M: rozmyte oczy i usta | Spłaszczone | Szeroko | Jak M | Jak M |
| Ork M | **Dobra, ciężka sylwetka** (U03 PASS) | Rozmyta tekstura, oczy w cieniu brwi, brak inteligencji w wyrazie | Grube, czytelne | Szeroko rozstawione | Zielony bez wariacji tonów | Zachować bryłę ciała; nowa głowa (inteligentny wojownik, nie bestia), oczy, tekstura |
| Ork K | Patykowata, za mało orcza | Elfia, rozmyta | Zdeformowane palce | Szeroko | Jak M | Nowa baza (masa, szczęka, kły) |
| Nieumarły M | Dobra, wychudzona (PASS) | Czytelna czaszkowa twarz | Długie palce, poprawne | Szeroko | Poprawny | Zachować; poprawić rozstaw nóg |
| Nieumarła K | Poprawna | Rozmyte oczy | **Zepsuta dłoń (czarne płaty)** | Szeroko | Poprawny | Naprawić dłoń, oczy |
| Troll M/K | **Zbyt patykowate, obce** (długie kończyny, brak masy barków) | Głowa dobra (kły, uszy) | Długie | Szeroko | Dobry | Wzmocnić barki i przygarbienie; zachować głowę |
| Ogr M | Dobra masa | Dobra | Dobre | Szeroko | Dobry | Zachować; brakuje **ogrzycy** (pusty slot w lineupie) |
| Bykolud M | **Najlepszy w atlasie** (futro, rogi, kopyta) | Dobra | Dobre | Szeroko | Dobry | Zachować; sprawdzić deformacje |
| Bykolud K | Dobra | Dobra | — | — | Dobry | Zachować |
| Wilkołak M | Dobra, drapieżna | Dobra (żółte oczy) | Szpony | Szeroko | Dobry | Zachować |
| Krasnolud M/K | Zwarte, ale za mało ciężkie; brak brody jako modułu w bazie | Rozmyte | Spłaszczone | Szeroko | Plastikowy | Masywniejszy tułów, broda/włosy jako moduły, nowa głowa |
| Gnom, Goblin | Poprawne proporcje | Gnomka: dobre oczy | Małe, poprawne | — | Poprawny | Zachować |
| Elfy (wysokie / nocne) | Poprawne, smukłe | Rozmyte | Spłaszczone | Szeroko | Fioletowy bez wariacji | Nowe głowy i oczy; zachować ciała |

## Wspólne problemy (źródło, nie objaw)
1. **Nogi szeroko rozstawione** we wszystkich bazach (hipoteza do weryfikacji pomiarem kątów ud w bind pose): referencje z U03 były w pozie T/A z szerokim rozkrokiem, a bind pose przejął ten rozkrok. W animacji Humanoid Unity stopy idą na zewnątrz. Poprawka: zmiana bind pose (obrót kości ud do środka o kąt z pomiaru i ponowne związanie wag), nie maskowanie kamerą ani wyposażeniem.
2. **Twarze rozmyte**: atlas 1024–2048 na całe ciało, twarz zajmuje <3% UV. Poprawka: osobny materiał/UV głowy (4096 dla głowy u bohaterów) i nowa geometria głowy z referencji twarzy.
3. **Dłonie spłaszczone**: image-to-3D nie odtwarza palców przy rozłożonych dłoniach. Poprawka: wspólny, ręcznie przygotowany moduł dłoni per rodzina anatomii.
4. **Krasnolud i troll U02** (`Art/Characters/Bodies/Dwarf`, `Troll`): pliki z U02 odrzucone w U02-RECOVERY; zmiana w `M_Troll.mat` to wyłącznie automatyczne przypisanie tekstury `_MainTex` przez Unity. Nie są używane przez atlas U03; zostają nietknięte do decyzji właściciela.

## Pomiar rozstawu nóg (09.12.2026, `tools/blender/u08_leg_audit.py`, dane `reports/U08/data/leg_audit.json`)
Hipoteza potwierdzona: szeroki rozstaw jest zapisany w **pozie bind** (siatka i szkielet U03F), a nie wynika tylko z animacji. Rozstaw środków stóp w stosunku do wzrostu:

| Ciało | Wzrost (m) | Rozstaw stóp (m) | Rozstaw / wzrost | Kostki / biodra |
|---|---|---|---|---|
| Człowiek, mężczyzna | 1,82 | 0,53 | 0,29 | 2,53 |
| Człowiek, kobieta | 1,72 | 0,49 | 0,28 | 2,35 |
| Ork, kobieta | 1,95 | 0,57 | 0,29 | 2,25 |
| Troll, mężczyzna | 2,35 | 0,61 | 0,26 | 3,86 |
| Wilkołak | 2,20 | 0,79 | 0,36 | 3,23 |
| Nieumarły, mężczyzna | 1,80 | 0,56 | 0,31 | 1,87 |
| Ogr, mężczyzna | 2,60 | 1,02 | 0,39 | 1,25 (szerokie biodra, naturalne) |

Naturalna postawa stojąca to około 0,12–0,15 wzrostu.

Źródłem są referencje A-pose z szeroko rozstawionymi stopami, przeniesione 1:1 do siatki i rigu.

Poprawka u źródła:
1. Nowe referencje ciał w pozie A z naturalnym rozstawem.
2. Albo w Blenderze: obrót kości ud do wewnątrz (cel: rozstaw około 0,14 wzrostu), zastosowanie pozy jako nowej pozy spoczynkowej dla ciała i wszystkich części skinowanych na tym samym szkielecie, ponowny eksport.

Animacje Humanoid (Unity) nie zależą od pozy spoczynkowej, więc nie wymagają zmian. Części modularne skinowane do starej pozy trzeba przenieść razem z ciałem.

Pliki WIP krasnoluda i trolla (`Bodies/Dwarf`, `Bodies/Troll`) nie zostały ruszone ani zmierzone.

### Prototyp poprawki (`tools/blender/u08_leg_fix.py`, kopia `SK_HumanMale`, wynik `reports/U08/review/legfix/`)
- Pliki SK U03F mają pozę spoczynkową T-pose oraz akcję, która ustawia A-pose. Skrypt usuwa akcję i pracuje na pozie spoczynkowej.
- Uda obrócone do wewnątrz o 7,9° i 8,4°, stopy skompensowane, więc podeszwa pozostaje płaska.
- Deformacja wypieczona także w 6 shape keyach; poza zastosowana jako nowa poza spoczynkowa.
- Kostki są teraz 0,128 m od osi zamiast 0,244–0,251 m; rozstaw wynosi 0,14 wzrostu. Ręce i twarz bez zmian.
- Assety Unity nie zostały zmienione. Zastosowanie dla wszystkich ciał wymaga przeniesienia skinowanych części modularnych na nową pozę spoczynkową; to następny krok U08E.

### Wdrożenie: decyzja wykonawcy (09.12.2026)
Pliki `SK_*.fbx` U03F zawierają osadzone klipy (Attack, Idle i inne). Kontrolery `Animation/U03F/AC_U03F_*.controller` odwołują się do nich przez fileID, który zależy od nazwy klipu. Typ importu to Humanoid.

Ponowny eksport z Blendera z nową pozą spoczynkową zmienia nazwy take'ów i niesie ryzyko zerwania tych referencji, a także zmiany samych klipów. To naruszałoby zasadę „nie psuj działających systemów”.

Plan:
1. Poprawkę stosować razem z nową biblioteką animacji (U08I, BLOCKED do czasu pobrania biblioteki CC0 przez właściciela). Przy Humanoidzie postawę w grze wyznaczają klipy w przestrzeni mięśni, a nowe klipy z naturalnym rozstawem usuną efekt w ruchu.
2. Pozę spoczynkową poprawić skryptem `u08_leg_fix.py` z zachowaniem nazw take'ów, z testem kontrolerów w Unity przed commitem.
3. Dla ogra skrypt ogranicza cel do szerokości bioder × 1,08, bo ogr ma naturalnie szerokie biodra.

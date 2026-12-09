# Audyt animacji · U09 korekta krytyczna · 09.12.2026

Decyzje właściciela: DS-ANIMATION i DS-CAPE-V2 mają status REJECT_ART, ANIMATION_PIPELINE status REWORK. Poniżej przyczyny ustalone pomiarem i stan napraw. Dane źródłowe:
- `reports/U09/data/anim_audit_ds.json`;
- `reports/U09/data/anim_audit_avatars.txt`;
- `reports/U09/data/cape_v3_ab.json`.

## Przyczyny (zmierzone)

| # | Problem widoczny | Przyczyna | Dowód |
|---|---|---|---|
| 1 | DS przykucnięty, garbaty | Avatary Humanoid budowane z pustym `humanDescription.skeleton`, więc Unity bierze pozę wiązania wygenerowanego modelu (TRELLIS/Pixal3D: ugięte kolana, pochylony tułów) jako pozę referencyjną retargetu. | Ten sam klip Idle HumanMale daje kolana: HumanMale 173°, DS 164/169°, OgreMale 132° (tułów 30° w przód). Kolano przy zerowych mięśniach: 80–123° zależnie od rasy. |
| 2 | Ruch sztuczny, bez ciężaru | Wszystkie klipy to klucze agenta (pozy), nie zapis ruchu. | U03 TECHNICAL PLACEHOLDER; brak biblioteki mocap w projekcie. |
| 3 | Peleryna przyklejona | CapeSpring ciągnie cząstki do pozy przypiętej do klatki (sztywność zależna od klatek), a v2 leżała 1,6 cm nad ciałem, więc spoczynek był konturem pleców i nóg. Tylko 5 segmentów, brzeg na podłodze. | Brzeg odchyla się od czystego skinningu o 13 cm w marszu i 27 cm przy obrocie. 14% wierzchołków leży w odległości do 5 cm od ciała. |
| 4 | Ciemny blok między nogami | Stara skorupa peleryny wciągnięta na kapsuły obu nóg tworzyła rozciągniętą pajęczynę ścian. | Plansza `cape_v3/leg_block_before_after.png`. |

Sprawdzone i poprawne:
- wagi peleryny: obce kości tylko w górnych rzędach (Spine2, zamierzone); ciało ma 0 wag na kościach peleryny;
- Animator nie nadpisuje kości peleryny (0 krzywych);
- Avatar valid / human.

## Naprawy w U09

- **AvatarTPose (Editor):** referencja Avatara budowana z własnych transformów modelu, ze wyprostowanymi nogami, pionowym kręgosłupem i szyją oraz poziomymi ramionami. Siatka i wagi bez zmian.
  - DS v2: Boss_Idle, kolana 160/164° → 178/180°, głowa nad biodrami.
  - Stosowane w rigu v3.
  - Rozszerzenie na pozostałe rasy: następny krok, z korektą per rodzina anatomiczna, nie jednym parametrem.
- **Peleryna V3:** swobodna draperia, 9×8 kości, brzeg 12 cm nad podłogą. Pajęczyna między nogami usunięta (2853 ściany), stara skorupa wciągnięta do podłogi.
- **Porównanie A/B:** ten sam ruch (idle, start i marsz, stop, obrót o 180°, uspokojenie), trzy widoki (tył, bok, przód).

| Wariant | Odchylenie brzegu w marszu (max/średnie) | Wierzchołki w ciele | CPU (Editor, Mono debug) | Ocena techniczna |
|---|---|---|---|---|
| v2 CapeSpring | 0,45 / 0,24 m | do 4% | ok. 0,2 ms | odrzucona przez właściciela |
| V3-A łańcuch kości (CapeChain) | 0,63 / 0,28 m | do 3% | ok. 1,0 ms (główny wątek) | zbyt sztywny, szeroki rozkład; rezerwa bez komponentu Cloth |
| V3-B Unity Cloth (CapeClothRig) | 0,56 / 0,34 m | 0% | ok. 0,25 ms główny wątek + 0,26 ms wątek roboczy | **rekomendacja techniczna**: naturalne fałdy, ciężar, brak przenikania |

Rekomendacja techniczna nie oznacza ACCEPT_ART: odbiór artystyczny należy do właściciela.

## Źródło ruchu: decyzja zależna od właściciela

Animacji DS nie da się naprawić samym retuszem kluczy ani zmianą prędkości. Potrzebny jest zapis ruchu.

| Źródło | Licencja | Dostęp | Do czego |
|---|---|---|---|
| Quaternius Universal Animation Library 1 i 2 (Standard) | CC0 | itch.io „name your price” (0 USD), pobiera właściciel | lokomocja, obroty, siadanie, śmierć, ciosy (UAL2: kombinacje broni) |
| Mixamo (Adobe) | darmowe w grach, bez redystrybucji surowych plików | konto Adobe, pobiera właściciel | Great Sword Pack (idle, marsz, obrót, ciosy 2H), siadanie, wstawanie, mowa, rzucanie czarów |
| CMU mocap (BVH, cgspeed) | dozwolone komercyjnie | pobranie danych | rezerwa; unikać pochodnych AMASS/HumanML3D (licencja niekomercyjna) |

Pipeline docelowy:
1. Klip z biblioteki.
2. Retarget Humanoid na Avatar z referencją w pozie T.
3. Korekta per klip:
   - waga i tempo: dłuższe przenoszenie, mniejsza amplituda ramion;
   - chwyt dwuręczny przez WeaponGrip / IK;
   - kontakt stóp.
4. Kontrola z trzech widoków.
5. Bramka Quality Gate: DS, Warrior, Mage.

---

# Audyt jakości animacji i metod · U03 ATLAS · 08.12.2026

Status obecnych 7 klipów U03/U03F (Idle, Walk, Run, Attack, Cast, Hit, Death): **TECHNICAL PLACEHOLDER**, nie PRODUCTION READY (decyzja Game Directora po U03 FINAL). Klipy służą tylko jako test szkieletu i deformacji.

## 1. Przegląd metod (koszt dodatkowy: 0 zł)

| Metoda | Licencja / dostęp | Zgodność z projektem | Ocena |
|---|---|---|---|
| Quaternius Universal Animation Library 1 i 2 | CC0, darmowy poziom standard, FBX/GLB, szkielet humanoidalny | Unity Humanoid retarget na nasze awatary: tak | **Zalecany kandydat do testu.** Pobranie wymaga kliknięcia przycisku na quaternius.com lub itch.io, więc pobiera właściciel ręcznie. Pobieranie automatyczne zostało zablokowane (OpenGameArt odpowiada 403). |
| Mixamo (Adobe) | darmowe do użycia wewnątrz gier komercyjnych, bez redystrybucji surowych plików; wymaga logowania Adobe | Humanoid retarget: tak (nazwy kości Mixamo są rozpoznawane przez auto-mapper) | Kandydat; pobiera właściciel ręcznie. Surowych plików nie wolno publikować w repo publicznym. |
| CMU Motion Capture (BVH, konwersje cgspeed) | darmowe, dozwolone w produktach komercyjnych, bez odsprzedaży danych | Wymaga retargetu BVH → FBX w Blenderze, dużo czyszczenia | Rezerwowy (lokomocja, reakcje); dużo pracy ręcznej |
| Kevin Iglesias „Human Spellcasting” (wersja darmowa) | licencja niezweryfikowana | — | **Nie używać** do czasu weryfikacji licencji |
| Unity Humanoid Avatar (retarget) | wbudowane | Wszystkie bazy U03/U03F importują się jako Humanoid; test U03F mapuje 52 kości, w tym 30 kości palców | **Potwierdzone technicznie**: jeden klip biblioteczny może napędzać wszystkie rasy |
| Blender: ręczne klucze na riggu kontrolnym z IK, zapiekanie do FK | lokalne | Test orka (sekcja 2) | **Potwierdzone**: działa, ale jakość zależy od ręki animatora i nakładu pracy na każdy klip |
| IK (nogi, ręka na broni dwuręcznej) | lokalne (Blender) | Stopy stoją podczas ciosów i czarów, lewa dłoń trzyma trzonek | Potwierdzone |
| Dodatkowe kości palców (5 × 3 na dłoń) | lokalne, segmentacja siatki | Humanoid mapuje wszystkie 30 kości palców | Potwierdzone na orku; wymaga rozdzielonych palców w siatce |
| Kości przedramienia/nadgarstka (twist) | lokalne | nie testowane | NOT RUN: potrzebne dopiero przy pancerzach na przedramieniu |
| Lokalny mocap / generacja ruchu z wideo | lokalne modele wymagają instalacji i zgody | nie testowane | NOT RUN: nie instaluję bez zgody właściciela |

Nic nie zostało kupione ani pobrane bez zgody właściciela.

## 2. Test reprezentatywny: ork, 9 klipów (metoda lokalna)

Skrypt `tools/blender/u03f_orc_anim.py`, wynik w Unity: `Assets/DungeonSovereign/Art/Characters/U03F/OrcMaleAnim/SK_OrcMaleAnim.fbx`, scena `Scenes/Lab/U03F_AnimLab.unity` (PRZED i PO obok siebie).

**Szkielet i chwyt**
- Kości palców: 5 łańcuchów po 3 kości na dłoń, wyznaczone z siatki. Kciuk jest osobną wyspą przy niskim progu, pozostałe palce to rozdzielone komponenty za linią knykci. Wszystkie 30 kości jest zmapowanych w Unity Humanoid.
- Zgięcie palca środkowego: spoczynek 32°, rozluźniona dłoń (Idle) 50°, pięść na rękojeści 152°, otwarta dłoń przy czarze 17°. Pomiar ma znak: + oznacza zgięcie do wnętrza dłoni.
- Broń do testu chwytu: miecz 0,94 m i topór 1,5 m, skinowane w 100% do RightHand. Lewa dłoń trzyma trzonek topora przez IK, 0,34 m nad prawą.

**Ruch**
- IK nóg: stopy nie ślizgają się w Idle (0,0 m). W ciosach i czarze ofensywnym jest zamierzony wykrok: lewa stopa przesuwa się o 0,42 m, prawa o 0,22 m.

**Klipy i fazy**
- Idle: oddech, przenoszenie ciężaru, 3 s pętli.
- Walk i Run: stopy wbite w podłoże w fazie podporu, łuk w fazie przenoszenia, ręce opóźnione o 10% cyklu. Ork ma ciężki krok: kołysanie barków, szeroki rozstaw.
- Attack1H: przygotowanie, zamach, cięcie, impakt, powrót.
- Attack2H: przygotowanie, zamach, cięcie, impakt, powrót.
- CastOffense: zbieranie energii, wyrzut otwartych dłoni z wyprostem nadgarstków, odrzut.
- CastHeal: spokojny, dłonie wnętrzem do góry, otwarcie ku górze.
- Hit: najpierw głowa, potem klatka; krok w tył.
- Death: ugięcie kolan, klęk, upadek; IK zwolnione na ziemi.

**Dowody**
- Nagrania z Unity: kamera bliska oraz docelowa kamera 2.5D (pochylenie 52°, 17 m), w `reports/U03-ATLAS/videos/`.

**Ograniczenia (uczciwie)**
- To test metody, a nie animacje produkcyjne.
- Pozy kluczowe ustawiał agent bez animatora. Timing i siła ciosu wymagają oceny człowieka.
- Broń to proste bryły.
- Nie testowano przejść ani przerywania akcji w gameplayu.
- Wykrok w ciosach nie ma root motion. Postać wraca do pozycji, a w grze wymaga to kompensacji.

**Wniosek**
- Lokalna metoda (Blender, IK, palce, zapiekanie) daje wyraźnie lepszą czytelność niż placeholdery.
- Ręczne kluczowanie każdego klipu dla 24 baz i 8 rodzin broni się nie skaluje.
- Rekomendacja: biblioteka CC0 (Quaternius UAL) lub Mixamo jako baza lokomocji i reakcji przez Humanoid retarget, z ręcznymi poprawkami w Blenderze dla ataków i czarów.
- Właściciel decyduje o pobraniu biblioteki. Masowa przebudowa szkieletów nie została wykonana (wymóg GD).

## 3. Rodziny broni (plan, bez implementacji)

| Rodzina | Specyfika ruchu | Szkielet |
|---|---|---|
| 1H (miecz, topór, buława) | cięcie z rotacją bioder, pięść zamknięta | palce |
| 2H (topór, młot, miecz dwuręczny) | długi zamach, lewa dłoń IK na broni | palce + IK ręki |
| miecz + tarcza | zasłona lewym przedramieniem, krótkie pchnięcia | palce, twist przedramienia (tarcza) |
| dual wield | naprzemienne cięcia, asymetria barków | palce |
| łuk | naciąg do policzka, lewa ręka wyprostowana, cięciwa | palce (pełne), IK cięciwy |
| kostur | oburącz, ciężar na końcu, uderzenie z obrotem | palce + IK ręki |
| różdżka | jedna ręka, precyzyjne gesty nadgarstka | palce, nadgarstek |
| magia bez broni | gesty obu dłoni, rozpostarte palce | palce |

Każda rodzina dostaje własny zestaw ataków. Nie ma jednego ataku dla wszystkich broni. Styl ruchu zależy od rasy: ork ciężki i szeroki, elf lekki, goblin nerwowy, bykolud masywny, wilkołak drapieżny.

## 4. Potrzeby szkieletu wg rodziny ras

| Rodzina | Bazy | Palce | Ogon | Nogi | Decyzja |
|---|---|---|---|---|---|
| Humanoidy (człowiek, ork, elfy, krasnolud, gnom, goblin, nieumarły) | 16 | **tak** (chwyt broni, czary), jeśli siatka ma rozdzielone palce | nie | plantigradowe, 22 kości OK | Dodać palce przy przejściu z placeholderów na produkcję, metodą z testu orka. |
| Troll | 2 | tak | nie | plantigradowe (pochylona postura) | j.w. |
| Ogr | 2 | tak (duże dłonie, palce częściowo zlane) | nie | plantigradowe | j.w.; segmentacja palców może wymagać ręcznej korekty |
| Bykolud (tauren) | 2 | tak (3–4 palce) | **moduł** (Tail1–4 na Hips, osobna geometria) | kopyta: stopa bez palców, wystarczy Foot + ToeBase | Ogon modułowy (test PASS), bez zmian w szkielecie bazowym. |
| Wilkołak | 1 (+1 BLOCKED) | tak (pazury) | brak w bazie | **digitigradowe**: obecny 22-kościowy szkielet zgina kolano w złym miejscu | Potrzebny dodatkowy segment stopy (metatarsus) lub IK z 3 segmentami. Test w kolejnym etapie. |

Masowa przebudowa nie została wykonana. Zmiany szkieletu wchodzą dopiero po akceptacji metody przez właściciela.

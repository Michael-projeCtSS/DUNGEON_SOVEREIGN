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

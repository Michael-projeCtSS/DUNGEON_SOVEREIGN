# Postacie legendarne i polityka świata (U05E)

Status: **dane i koncepcje 2D do oceny**. Imiona są robocze, a koncepcje mają status ART REVIEW REQUIRED (`conceptApproved = false`). Model 3D powstanie dopiero po wyborze referencji przez właściciela (ART-004).

## Model danych

- **Tożsamość ≠ rola.** `LegendaryCharacterDefinition` opisuje, kim jest postać: rasę, kulturę, frakcję, osobowość, cele, przekonania, sprzęt, zdolności, wagę polityczną i militarną oraz tożsamość wizualną. To, co postać robi w danym momencie, zapisuje `WorldState.roles` (`CharacterRoleAssignment`). Role to władca, boss, dowódca, sojusznik, rywal, więzień, przywódca frakcji, uczestnik wydarzenia, nieobecny i pokonany. Jedna postać ma w świecie jeden rekord: nie powielamy jej w systemach bossów i frakcji.
- **Domeny.** `DomainDefinition` należy do władcy i zawiera prawdziwe lochy i raidy (JSON Architekta), rodziny jednostek, unikatowe sale i synergie, badania, podległych bossów i zasoby. Pierwsza domena to Domena Popielnego Dzwonu z nekropolią demonstracyjną (`Data/World/Layouts/demo_necropolis.json`).
- **Relacje.** `Relation` (zaufanie, szacunek, strach w zakresie −100…100) przyjmuje stany: wrogość, rywalizacja, neutralność, nieufność, współpraca, pakt czasowy, sojusz strategiczny, podporządkowanie, wasalstwo, wojna i zdrada. Warunki paktu (`PactTerms`) określają wspólne jednostki, technologie i zdolności oraz czas wygaśnięcia.
- **Eskalacja interwencji.** `LordStanding.NextStage()` podnosi zagrożenie co najwyżej o jeden stopień naraz: nieznany → zauważony → analiza gildii → zainteresowanie frakcji → wyprawy specjalistów → interwencja legendarna → raid lub wydarzenie strategiczne. Postać legendarna nie pojawia się więc znikąd: zawsze poprzedzają ją widoczne sygnały.

## Osiem archetypów (robocze)

| Archetyp | Imię robocze | Kultura | Unikamy (cudze IP) |
|---|---|---|---|
| Król Śmierci | Orthan Bezgłośny, Król Popielnego Dzwonu | krypty | mroźny motyw, kolczasty hełm, runiczny miecz, nazwa „Mroźny/Zimowy Tron” |
| Wygnany Łowca | Kaela Krucze Pióro | leśne świątynie | bliźniacze ostrza-glewie, opaska na oczach, tatuaże, skrzydła, rogi |
| Król Wojownik | Haldor z Vessmarku | opuszczone miasta | lwie naramienniki, bliźniacze miecze |
| Wódz Żywiołów | Grombrak Skalna Burza | wulkaniczne kuźnie | orkowy szaman z młotem i wilkiem |
| Pradawny Arcydruid | Ylvar Korzeń Świata | leśne świątynie | poroże, sowa, nocny elf |
| Wielki Wódz Plemion | Ulgar Siwy Szczyt | orkowe fortece | rogi i cechy byka |
| Królowa Opuszczonych | Mirela z Porcelanowej Maski | opuszczone miasta | kaptur, łuk, elfka-banshee |
| Wielki Arcymag | Teodric Gwiezdny Zegar | elfickie pałace | rozpoznawalne postacie arcymagów |

Król Śmierci, Wygnany Łowca i Król Wojownik mają po trzy warianty (V1–V3). Król Śmierci ma ponadto plansze wyposażenia, broni, korony, sylwetki z góry, architektury i areny (`reports/U05/concepts/legends/`).

## Bramki

1. Właściciel wybiera wariant (albo MIX z zapisanymi identyfikatorami składników) dla każdej z trzech głównych postaci.
2. Dla wybranego wariantu powstaje referencja produkcyjna: przód, bok i tył (`character-sheet-pipeline`).
3. Dopiero potem siatka 3D, obróbka w Blenderze i import. Porównanie w silniku z koncepcją i osobna akceptacja modelu.

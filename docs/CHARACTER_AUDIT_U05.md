# U05F · audyt dłoni i twarzy baz ras

Metoda: neutralne studio w Unity (URP), zbliżenie głowy (¾ z przodu) i prawej dłoni każdego prefabu `Characters/U03` (22) i `Characters/U03F` (15), czyli 37 baz. Skrypt: `Unity/DUNGEON SOVEREIGN/AgentScripts/U05Audit.cs`, macierz: `reports/U05/unity/audit_matrix.jpg`, pojedyncze ujęcia: `reports/U05/unity/audit/`. Ocena jest wzrokowa (moja) i wymaga potwierdzenia właściciela: ART REVIEW REQUIRED.

Skala: **OK** (czytelne, gotowe do dalszej pracy) · **POPRAW** (widoczna wada przy kamerze bliskiej) · **PILNE** (wada widoczna także z kamery taktycznej albo zepsuta geometria lub tekstura).

## Dłonie

| Baza | Ocena | Uwagi |
|---|---|---|
| Human F/M (U03, U03F), HighElf F/M | OK | Pięć palców, czytelny kciuk. |
| DarkElf F/M | OK | Smukła dłoń. U DarkElfMale palce częściowo zlane. |
| Orc F (U03, U03F) | OK | Mała dłoń z pazurami. |
| Gnome F/M (U03, U03F) | POPRAW | Kciuk odstaje pod złym kątem, a palce mają kształt kiełbasek. |
| Dwarf M | POPRAW | Rękawica-mitenka, brak podziału palców. |
| Dwarf F (U03, U03F) | PILNE | Dłoń prawie czarna: tekstura lub ciemny materiał rękawicy, nieczytelna bryła. |
| Goblin M, Orc M (U03) | POPRAW | Gruba „łapa” bez podziału palców. |
| **Ogre M (U03), Ogre M/F (U03F)** | **PILNE** | Zniekształcone palce, długi kciuk jak pazur, dłoń zlana z nadgarstkiem. Wybrana do reprezentatywnej poprawki. |
| Troll F/M (U03, U03F) | POPRAW | Dwa grube palce i kciuk. Jeśli to stylizacja zamierzona, potrzebna decyzja; obecnie czyta się jak kikut. |
| Minotaur F/M (U03, U03F) | POPRAW | Kopytopodobna mitenka. Wymaga decyzji o anatomii (dłoń czy kopyto z kciukiem). |
| Undead F (U03, U03F) | PILNE | Czarne, płaskie „drzazgi” zamiast palców: błąd geometrii lub alfy. |
| Undead M (U03, U03F) | POPRAW | Szkieletowa dłoń czytelna, ale bardzo cienka przy nadgarstku. |
| Werewolf M (U03, U03F) | OK/POPRAW | Pazury czytelne, sierść zasłania nasadę dłoni. |

## Twarze

| Baza | Ocena | Uwagi |
|---|---|---|
| Human, HighElf, DarkElf, Gnome, Goblin, Dwarf (U03, U03F) | OK | Czytelne rysy i oczy. Gnome F (U03F) ma lekko rozjechane brwi. |
| Ogre F (U03F), Orc F | OK | Mocny charakter, kły czytelne. |
| **Orc M (U03)** | **PILNE** | Głowa wciśnięta w barki i pochylona, twarz niewidoczna z ¾. Wybrana do reprezentatywnej poprawki (szyja i pozycja głowy, bez remeshu ciała). |
| Ogre M (U03, U03F) | POPRAW | Spłaszczona, rozmazana twarz w zbliżeniu, głowa nisko. |
| Troll M (U03) | POPRAW | Asymetria oczu. |
| Minotaur F/M | POPRAW | Rogi dominują, a pysk jest nieczytelny przy tym oświetleniu. |
| Werewolf M | POPRAW | Kolce sierści zasłaniają twarz z ¾. |
| Undead F/M | OK | Zamierzona trupia stylizacja. |

## Reprezentatywne poprawki (brief: dłoń ogra, głowa orka)

Status: **NOT RUN**. Poprawek nie wykonałem w tej sesji. Nie chcę oznaczać prowizorki jako naprawy. Plan bez remeshu ciała:

1. **Dłoń ogra (Ogre M U03F):** w Blenderze wyciąć sam obszar dłoni (wierzchołki z wagą `hand.R/L` powyżej 0,5), zastąpić go dłonią z bazy referencyjnej (Human M, skalowaną do proporcji ogra) albo wyrzeźbić 4 palce i kciuk na istniejącej topologii. Następnie przenieść wagi z oryginału (Data Transfer, tylko dłoń), zachować UV nadgarstka, ponownie wyeksportować FBX i porównać BEFORE/AFTER w tym samym studiu.
2. **Głowa orka (Orc M U03):** korekta pozy spoczynkowej (wydłużenie szyi, podniesienie i odchylenie kości `neck`/`head` w rest pose), bez zmiany siatki tułowia. Potem rewizja wag szyi, eksport i porównanie ujęcia ¾ oraz z kamery taktycznej.

## Animacje

Status: **BLOCKED**. Pliki Quaternius (Universal Animation Library) nie zostały dostarczone: w repozytorium i w folderze pobranych nie ma ich śladu. Rodziny anatomii do retargetingu są już danymi (`AnatomyFamily` w jednostkach Architekta: SlenderHumanoid, StandardHumanoid, HunchedHumanoid, HeavyHumanoid…). W lochu drużyna i potwory używają obecnie pozy Idle i ślizgają się po NavMesh: TECHNICAL PLACEHOLDER.

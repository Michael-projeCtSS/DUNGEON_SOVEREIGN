# ART-004 · Co przenosimy z referencji

| Obraz właściciela | Obserwacja | Konsekwencja dla Dungeon Sovereign |
|---|---|---|
| W1 · obóz przy ogniu | Ciężar dużej, rogatej sylwetki niesie szeroki kark i niski środek masy. U siedzących postaci widać łokcie, dłonie i różne sposoby oparcia ciała. Ogień oświetla dolne płaszczyzny twarzy. Zimne drzewa układają się w coraz jaśniejsze warstwy. | Tank może być czytelny dzięki ustawieniu nóg i szerokości barków. Metal, futro i płótno dostają różne krawędzie światła. Lampy wyznaczają miejsca pracy, chłodniejsza część sali nadaje głębię. |
| W2 · wyprawa nad doliną | Linie grzbietów i zatok prowadzą wzrok do dwóch miast. Kopuły, pionowe wieże i powtórzenie jednej proporcji okna łączą budowle. Bohaterów na pierwszym planie różnią wzrost, konstrukcja pleców, długość kroku i sposób noszenia sprzętu. | Poziomy terenu, schody i spadek wody mają określać plan fortecy. Różnice rasowe powinny pozostać widoczne od tyłu po obrocie kamery. |
| W3 · nabrzeże | Pomost ma przyczółek i podpory. Na lądzie droga mija bramę i prowadzi w głąb warstw czerwonej skały. Kość, drewno i kamień są rozpoznawalne z daleka dzięki profilowi oraz dużym plamom barwnym. | Śluza A ma belki nad obciążonymi punktami, drogę transportu i miejsce obsługi koła. Krawędź komnaty łączy się z dalszym przejściem. Słoje, odłupania i żelazne ściągi pokazują sposób budowy. |
| W4 · zestawienie twarzy | Różnią się długość twarzoczaszki, łuki brwiowe, żuchwa, uszy, kark i szerokość barków. Krępa twarz z szerokim nosem czy wydłużona, zapadnięta twarz są czytelne także przy podobnym pancerzu. Sam portret nie pozwala ustalić wzrostu ani budowy nóg. | Osobny arkusz anatomii pokazuje całe postacie w lekkim ubraniu. Klasa dostaje własny rekwizyt i postawę. Ta sama rasa może wystąpić po obu stronach starcia w odmiennych rolach. |
| W5 · lodowy władca | Zanim oko rozpozna ornament, widać obszerny płaszcz, monumentalne barki, skupione światło pod hełmem i jedną dominującą broń. Duże ciemne pola rozdzielają srebrne krawędzie. | Władczyni B otrzymuje ciemny płaszcz. Młot pieczętny projektujemy jako odrębny przedmiot urzędu. Jej urząd określają tablice, pieczęcie i archiwum. Odrębny projekt głowy, broni i znaków pozwala rozpoznać jej funkcję. |
| W6 · figura w oświetleniu studyjnym | Widać, gdzie kończą się napierśnik, karwasz, rękawica i osłona uda. Między płytami zostają miękkie strefy zgięcia. Złota obwódka prowadzi po bryle, a splot tkaniny i drobny relief ujawniają się dopiero blisko. | Rozdzielamy sloty. Gruby rant i układ płyt muszą działać z góry. Szwy, klamry, pasy i ślady zużycia mają uzasadnienie dopiero w bliskim kadrze. Zdjęcie figurki pokazuje wykończenie powierzchni, nie daje pomiaru geometrii gry. |
| W7 · schemat właściciela | Ciało, ubiór, broń i efekt końcowy są odrębnymi etapami. | Bohater otrzymuje stałą tożsamość i wymienny sprzęt. Diagram posłużył do zaprojektowania arkuszy oraz kontraktu danych. |

## Trzy miejsca i ich mieszkańcy

**A · Warownia Czerwonego Jazu.** Orczy cech utrzymuje przeprawę i rozdziela zapasy. Ciężkie stropy, wciągarki i nacięcia miernicze uzasadniają architekturę i wyposażenie. Odcienie ochry i oksydowanego żelaza przełamuje czerwone płótno. Dowódca nadzoruje załogę z galerii operatorów.

**B · Kancelaria Zatopionych Przysiąg.** Nieumarli przechowują świadectwa i strzegą śluz archiwum. Pieczęć ma otwarty prostokąt z trzema nacięciami. Czarne płyty, cyna i zielone szkło wracają w oprawie latarni, tarcz i pulpitów. Podwyższone stanowisko sędzi jest związane z salą przesłuchań.

**C · Tarasy Pierwszego Deszczu.** Forteca dawnej cywilizacji zatrzymuje wodę i chroni nasiona. Rozwidlony kanał, mosiężny uchwyt i migdałowy profil powtarzają się w lampach, broni i kosturze. Roślinność skupia się przy dopływach i niszach ogrodników. Kustoszka pilnuje z galerii dostępu do zbiornika.

Każde miejsce dostało własny plan użytkowy i paletę. Wszystkie trzy korzystają z dużych, malarskich płaszczyzn cienia, czytelnych punktów styku wyposażenia i malejącej intensywności detalu w oddali. Układ ras i kultur pozostaje propozycją do odbioru.

## Metoda

Sześć obrazów wizualnych przechowywanych jest lokalnie. Workflow wykorzystuje wybrane obrazy każdej rodziny do stworzenia pól barwy o niskiej rozdzielczości. Łączy je z własnym rozkładem światła i mas, a następnie koduje obraz w VAE jako wejście FLUX. Kolejne szkice dostają próbkę ukończonego wnętrza. Ten sposób przenosi przede wszystkim ton, temperaturę i duże masy. Nazwane funkcje pomieszczeń, sylwetki, sprzęt i sposób montażu wynikają z projektu oraz kontroli wzrokowej. Model nie ma w tym grafie dedykowanego adaptera tożsamości.

Oryginały W1–W6 oraz diagram W7 pozostają w studiu. Do raportu trafiają projektowe plansze, parametry i analiza słowna. Wymiary modeli, zgodność szkieletów, topologię, wygląd po obrocie i kolizje ocenia się dopiero na późniejszych etapach.

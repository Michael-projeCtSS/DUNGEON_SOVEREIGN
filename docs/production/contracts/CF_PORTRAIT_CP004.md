# U09-CF CP004 • Przekazanie wyglądu do portretu

Pilotaż CF-02. Warianty orka i trollki pozostają NEEDS REPAIR. Bez integracji z główną mapą i bez ACCEPT_ART.

## Jeden zapis na bohatera

Symulacja nadaje trwały HeroId. VisualIdentity v1 zapisuje go razem z płcią, headId, materialId i istniejącym CharacterAppearance v1. To ostatnie zawiera rasę, stały bodyVariantId, seed, twarz, włosy, zarost, kolory oraz pary slot/przedmiot. Seed nie uruchamia losowania przy odczycie. Identyfikatory fixture.* dotyczą tylko testu. Rejestr prefabów wybiera wersję CP004 wskazaną w integration.json na podstawie bodyVariantId. Nie zapisuj ścieżek ani nazw obiektów jako HeroId.

1. Wywołaj VisualIdentity.Load(json, expectedHeroId). Błędna wersja, duplikat slotu lub pomyłka bohatera przerywają odczyt. Przy wadliwym JSON zachowaj ostatni poprawny stan.
2. Na nowej instancji prefabrykatu wywołaj IdentityBinding.TryApply(snapshot). false oznacza brak dopasowania. Nie podmieniaj modelu ani nie losuj zastępczych elementów. Jedna instancja pozostaje przypisana do jednego HeroId.
3. Obecnie dostępne są tylko głowa i skóra w wariancie 01, bez włosów i brody. Slot Wrists steruje parą LeftRidge i RightRidge, każdy na własnym przedramieniu. BodyCoverage.None. Brak przypiętego przedmiotu oznacza brak obu karwaszy. Reszta danych może przejść zapis, ale nie jest renderowana przez ten pilot. Nowe maski należy przypisywać do konkretnego wariantu i LOD w katalogu, nigdy do całej rasy.

## Portret bez skryptów rozgrywki

Wariant roboczy PortraitStudio klonuje aktora pod nieaktywnym rodzicem i usuwa MonoBehaviour. Przed klonowaniem pobierz Describe(0) oraz HeroId na obiekcie świata. Przepisz ten sam klucz do PortraitIdentity.heroId. Odtwórz kopię po zmianie wyglądu. Zachowaj skalę świata. Gdy klient używa osobnego prefabu, zastosuj ten sam zapis przed usuwaniem komponentów. Zmiana kopii nie może zmieniać oryginału.

- Animator Humanoid udostępnia Head i Neck. Dwa osobne obiekty Eye_L i Eye_R są dziećmi głowy. Obrót względem pierwotnego lokalnego ustawienia, bez sumowania obrotów. Bez aktywnego sterownika oczy pozostają nieruchome.
- Przy LOD0 ustaw blinkShape na Blink. Na kopii zapamiętaj BasePerformance.body przed usunięciem skryptów. Alternatywnie wyszukaj renderer zawierający Blink tylko raz. Przechowuj new PortraitBlink(renderer) poza klonem i wywołuj Sample(seconds) dla widocznego portretu. Brak kanału daje false. Przywróć otwarte oczy po uśpieniu. Portret używa LOD0, wyższe indeksy nie obiecują mrugania. Nie wywołuj BakeMesh w pętli.
- Jaw, visemes i mimika pozostają wyłączone. Mowa, trafienie, walka, czarowanie, niskie zdrowie i zwycięstwo korzystają z Idle do czasu osobnej walidacji. Śmierć lub brak głowy daje Still. Nie wymuszaj lipsync.
- Propozycja dla zbliżenia w metrach przy skali 1. Środek 0,165 poniżej ciemienia, wysokość kadru 0,48 dla orka i 0,53 dla trollki. Wysokie nakrycia głowy wymagają osobnego marginesu. Kamerę, RenderTexture i zdarzenia głosowe utrzymuje klient.

Testy IdentityTests odtwarzają również usuwanie skryptów na dwóch rzeczywistych prefabach. Nie zastępują próby z działającym UI w głównym projekcie. Wycofanie polega na powrocie do prefabów Bases z CP003 i odłożeniu ścieżki Atlas. Zachowaj starsze zapisy.
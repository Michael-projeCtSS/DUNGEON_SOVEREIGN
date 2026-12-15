# Walidacja pakietu
- Węzły 112, krawędzie 226; topologia identyczna z v1, sortowanie topologiczne poprawne.
- Pliki 01_UI porównane bajtowo z v1: bez zmian. JSON osadzony w grafie HTML jest zgodny z plikiem roadmap.json.
- 11 przypadków rejestru przeszło test na odrębnym, tymczasowym stanie: list, rezerwacja, odrzucenie duplikatu, odrzucenie nakładania ścieżek, odrzucenie Groka, odrzucenie CF bez transferu, akceptacja przekazanego CF, niezależne zadanie, odmowa cudzego release, poprawny release i ponowna rezerwacja. Testy wykonano bezpośrednio na funkcji main; pierwsza próba uruchamiania osobnych procesów została przerwana limitem środowiska.
- Nie wykonano skryptu PowerShell na Windows ani testów równoległych procesów, Unity, MCP czy rzeczywistego repo. Rejestr nie potwierdza modelu, zależności ani prawdziwości deklarowanej ścieżki/transferu; koordynator to weryfikuje.
- Nie zmieniono repozytoriów użytkownika.

# Dungeon Sovereign

Izometryczna strategia fantasy typu reverse MMORPG. Gracz projektuje loch z perspektywy jego władcy. Docelowo dobór pułapek, obrońców i nagród ma wpływać na to, jacy bohaterowie odwiedzą loch i jak silni wrócą po zwycięstwie.

## Stan projektu

Bieżącym etapem jest ART-005. Sześć koncepcji kalibruje anatomię, ekwipunek, sylwetkę bossa i skalę zarządzania lochem. [Porównaj ART-004 i ART-005](reports/ART-005/index.html)

ART-004 obejmuje wcześniejszy atlas. Właściciel skierował do przeprojektowania grafikę, postacie i układ S01A. Atlas zawiera 17 koncepcji komnat, wyposażenia i modularnych bohaterów. [Otwórz atlas ART-004](reports/ART-004/index.html)

Wersja S01A zawiera grywalną komnatę 9 × 9 pól. Gracz stawia i rozbiera ściany, cofa operacje oraz ogląda sześć testowych postaci z obrotowej kamery strategicznej. Gra chroni ostatnie przejście od wejścia do podestu bossa. Postacie służą ocenie skali i ról. Walka i trwała symulacja bohaterów są zaplanowane na kolejne iteracje.

![Komnata z działającej sceny Godota](reports/SPRINT-01A/native/ortho.webp)

[Obserwatorium Ćmy · raport i film S01A](reports/SPRINT-01A/index.html) · [Raport i nagranie S01](reports/SPRINT-01/index.html) · [Koncepcje i dowody S00](reports/SPRINT-00/index.html)

## Uruchomienie

Otwórz `project.godot` w Godot 4.7.2 Standard i naciśnij **F5**. Gra korzysta z renderera Compatibility oraz GDScript. Gotowe GLB i tekstury są częścią projektu. Modele pochodzą z lokalnego Pixal3D i z generatorów Blendera 5.3. ComfyUI, Blender oraz integracje MCP są narzędziami produkcji; uruchomienie sceny wymaga jedynie Godota. Raporty HTML otwierają się lokalnie w przeglądarce. `python tools/publish-workspace.py` odtwarza lokalne karty Mr. Mak.

### Sterowanie

WASD lub strzałki przesuwają względem kamery. Q/E obraca widok. Przytrzymaj środkowy przycisk i przeciągnij, aby obracać i zmieniać nachylenie. PgUp/PgDn zmieniają kąt, kółko przybliża i oddala, R przywraca widok. Wybierz 1 (ściana) lub 2 (rozbiórka) i kliknij lewym przyciskiem krawędź pola. Z cofa operację, Esc lub prawy przycisk anuluje narzędzie. Te same działania są dostępne w dolnym pasku.

## Roadmapa

1. S01 i S01A — działający prototyp techniczny komnaty i obrotowej kamery. ART-004 — wybór nowej oprawy w 2D przed indywidualnymi referencjami i modelami.
2. S02–S04 — trwała drużyna pięciu bohaterów, pierwsze starcie i powtórna wizyta po zdobyciu łupu.
3. Po ocenie vertical slice — gospodarka, rywalizujący władcy i rozgałęziona kampania. Multiplayer jest kierunkiem późniejszym.

[Projekt gry](docs/GDD.md) · [Decyzje właściciela](docs/DECISIONS.md) · [Roadmapa](docs/BACKLOG.md) · [Pochodzenie i prawa do materiałów](docs/SOURCES.md)

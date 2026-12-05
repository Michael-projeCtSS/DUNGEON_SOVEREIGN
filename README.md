# Dungeon Sovereign

Izometryczna strategia fantasy typu reverse MMORPG. Gracz projektuje loch z perspektywy jego władcy. Docelowo dobór pułapek, obrońców i nagród ma wpływać na to, jacy bohaterowie odwiedzą loch i jak silni wrócą po zwycięstwie.

## Stan projektu

Studio 0.2 ma działający projekt Godota, techniczną siatkę konstrukcji, proceduralny eksport GLB oraz trzy lokalne koncepcje komnaty. Właściciel wybrał regularną posadzkę wariantu C i ciepłą stylistykę A. [Raport S00](reports/SPRINT-00/index.html) zawiera pomiary i zrzuty.

## Uruchomienie

Otwórz `project.godot` w Godot 4.7.2 Standard i naciśnij **F5**. Gra korzysta z renderera Compatibility oraz GDScript. Modele GLB można odtworzyć z generatorów w Blenderze 5.3. ComfyUI, Blender oraz integracje MCP są narzędziami produkcji; uruchomienie sceny wymaga jedynie Godota. Raporty HTML otwierają się lokalnie w przeglądarce. `python tools/publish-workspace.py` odtwarza lokalne karty Mr. Mak.

## Roadmapa

1. S01 — interaktywna komnata, kamera strategiczna, konstrukcja i ocena skali postaci.
2. S02–S04 — trwała drużyna pięciu bohaterów, pierwsze starcie i powtórna wizyta po zdobyciu łupu.
3. Po ocenie vertical slice — gospodarka, rywalizujący władcy i rozgałęziona kampania. Multiplayer jest kierunkiem późniejszym.

[Projekt gry](docs/GDD.md) · [Decyzje właściciela](docs/DECISIONS.md) · [Roadmapa](docs/BACKLOG.md) · [Pochodzenie i prawa do materiałów](docs/SOURCES.md)

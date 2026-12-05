# Dungeon Sovereign

Izometryczna strategia fantasy typu reverse MMORPG. Gracz projektuje loch z perspektywy jego władcy. Docelowo dobór pułapek, obrońców i nagród ma wpływać na to, jacy bohaterowie odwiedzą loch i jak silni wrócą po zwycięstwie.

## Stan projektu

Studio 0.3 zawiera grywalną komnatę 9 × 9 pól. Gracz stawia i rozbiera ściany, cofa operacje oraz ogląda sześć testowych postaci z kamery ortograficznej. Gra chroni ostatnie przejście od wejścia do podestu bossa. Postacie służą ocenie skali i ról. Walka i trwała symulacja bohaterów są zaplanowane na kolejne iteracje.

![Komnata z działającej sceny Godota](reports/SPRINT-01/native/01-komnata.png)

[Raport i nagranie S01](reports/SPRINT-01/index.html) · [Koncepcje i dowody S00](reports/SPRINT-00/index.html)

## Uruchomienie

Otwórz `project.godot` w Godot 4.7.2 Standard i naciśnij **F5**. Gra korzysta z renderera Compatibility oraz GDScript. Modele GLB można odtworzyć z generatorów w Blenderze 5.3. ComfyUI, Blender oraz integracje MCP są narzędziami produkcji; uruchomienie sceny wymaga jedynie Godota. Raporty HTML otwierają się lokalnie w przeglądarce. `python tools/publish-workspace.py` odtwarza lokalne karty Mr. Mak.

### Sterowanie

Sterowanie w S01: WASD lub strzałki przesuwają kamerę, kółko zmienia zoom, R przywraca widok. Wybierz 1 (ściana) lub 2 (rozbiórka) i kliknij lewym przyciskiem krawędź pola. Z cofa operację, Esc lub prawy przycisk anuluje narzędzie. Te same działania są dostępne w dolnym pasku.

## Roadmapa

1. S01 — interaktywna komnata, kamera strategiczna, konstrukcja i ocena skali postaci.
2. S02–S04 — trwała drużyna pięciu bohaterów, pierwsze starcie i powtórna wizyta po zdobyciu łupu.
3. Po ocenie vertical slice — gospodarka, rywalizujący władcy i rozgałęziona kampania. Multiplayer jest kierunkiem późniejszym.

[Projekt gry](docs/GDD.md) · [Decyzje właściciela](docs/DECISIONS.md) · [Roadmapa](docs/BACKLOG.md) · [Pochodzenie i prawa do materiałów](docs/SOURCES.md)

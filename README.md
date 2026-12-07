# Dungeon Sovereign

Izometryczna strategia fantasy typu reverse MMORPG. Gracz projektuje loch z perspektywy jego władcy. Docelowo dobór pułapek, obrońców i nagród ma wpływać na to, jacy bohaterowie odwiedzą loch i jak silni wrócą po zwycięstwie.

## Stan projektu

**Od 07.12.2026 grę budujemy w Unity 6 URP** (`Unity/DUNGEON SOVEREIGN`). Wcześniejsza implementacja w Godocie była prototypem technicznym i pozostaje w repozytorium jako archiwum (S00–S01A, ART-001–005).

Bieżący etap to **U01**: cztery bazowe modele ras (człowiek, ork, nieumarły, wilkołak) zaimportowane do Unity z materiałami URP, prefabami i sceną staging, oraz 23 koncepcje świata, lochów i modularnego sprzętu. Wszystko czeka na odbiór właściciela. [Raport U01](reports/U01/index.html)

![Bazy ras w scenie staging Unity URP](reports/U01/native/lineup_front.webp)

[Kierunek świata U01](reports/U01/concepts/WD-0.webp) · [Progresja jakości sprzętu](reports/U01/concepts/EQ-P0.webp) · Archiwum: [ART-005](reports/ART-005/index.html) · [ART-004](reports/ART-004/index.html) · [S01A](reports/SPRINT-01A/index.html)

## Uruchomienie

Otwórz `Unity/DUNGEON SOVEREIGN` w Unity 6000.6.12f1 (Unity Hub) albo uruchom `DS_Studio_Launcher.cmd`, który startuje edytor, Blender, ComfyUI i Mr. Mak. Scena staging: `Assets/DungeonSovereign/Scenes/Staging/U01_RaceLineup.unity`. Testy: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/test-unity.ps1`. Po klonowaniu uruchom raz `tools/setup-git-filters.ps1`. Modele powstają lokalnie (ComfyUI z Pixal3D, Blender 5.3); gra nie wymaga internetu ani płatnych usług. `python tools/publish-workspace.py` odtwarza lokalne karty Mr. Mak.

Archiwalny prototyp Godota: `project.godot` w Godot 4.7.2, F5.

## Roadmapa

1. U00–U01 — studio Unity, bazy ras, koncepcje świata i sprzętu (odbiór). Następnie retopologia i rigging wybranych ras, pierwsza próba modularnego ekwipunku. (Archiwum: S01/S01A, ART-004/005 w Godocie.)
2. S02–S04 — trwała drużyna pięciu bohaterów, pierwsze starcie i powtórna wizyta po zdobyciu łupu.
3. Po ocenie vertical slice — gospodarka, rywalizujący władcy i rozgałęziona kampania. Multiplayer jest kierunkiem późniejszym.

[Projekt gry](docs/GDD.md) · [Decyzje właściciela](docs/DECISIONS.md) · [Roadmapa](docs/BACKLOG.md) · [Pochodzenie i prawa do materiałów](docs/SOURCES.md)

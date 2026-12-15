# Struktura docelowa

`TREE_BEFORE.txt` to katalogi w `fec24b7`. `TREE_AFTER.txt` to katalogi po tym checkpointcie (608 wobec 605). Różnica wykonana teraz: `knowledge/` i `processes/` zeszły do `docs/`, doszedł indeks `.cursor/skills/ds-project-skills/` oraz ten folder.

Docelowy układ, którego ten commit nie kończy, bo przeniesienie zepsułoby GUID, narzędzia albo historię raportów:

```
Unity/DUNGEON SOVEREIGN/     gra (zostaje)
skills/                      kanon skilli (jest)
.claude/skills/              lustro Claude (jest)
.agents/skills/              lustro Codex (jest)
.cursor/                     reguły, komendy, sam indeks skilli (jest)
docs/                        dokumentacja, knowledge, processes, production, atlas, ops (jest)
audio/factory/               warsztat Mirli, bez produkcji (jest)
archive/skills/              propozycje Atlasu, nie druga biblioteka (jest)
reports/                     dowody checkpointów (zostaje w miejscu)
tools/                       narzędzia (zostaje)
archive/godot-prototype/     NIE UTWORZONE — patrz niżej
```

## Zostaje w korzeniu celowo

`project.godot`, `addons/`, `scenes/`, `scripts/`, `assets/`, `art/` to prototyp Godota. `tools/check-kit.py` wymaga `project.godot` i `scenes/main.tscn` w korzeniu. `tools/local_ai/asset_factory.py` wymaga `project.godot`. `scripts/video-watch/extract.py` jest wołany z skillu `video-watch`. Przeniesienie bez równoległej zmiany tych narzędzi jest na liście Claude’a.

`reports/` i `workspace/` nie były ruszane. `workspace/2026-12-05_dungeon-sovereign` duplikuje część raportów (audyt: U08 co do bajta). Kasowanie przy otwartych sesjach jest zabronione.

`third-party/stefan/` zostaje. Jego linki `../../../knowledge` wskazują do środka drzewa Stefana, nie do dawnego korzenia repo, więc przeniesienie `docs/knowledge` ich nie naprawia i ich nie psuje.

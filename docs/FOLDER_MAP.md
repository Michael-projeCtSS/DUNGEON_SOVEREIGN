# Mapa folderów

OPS-CLEANUP-001 nie przenosi assetów Unity, scen, ProjectSettings ani URP. Nie zmienia GUID. Prototyp Godota zostaje w korzeniu, bo `tools/check-kit.py` i `tools/local_ai/asset_factory.py` oraz historyczne raporty wskazują te ścieżki. Przeniesienie Godota jest na liście dla Claude’a, nie w tym commicie.

| Folder | Rola |
|---|---|
| `Unity/DUNGEON SOVEREIGN` | gra |
| `skills/` | kanoniczne skille |
| `.agents/skills`, `.claude/skills` | lustra `sync-skills.py` |
| `.cursor/` | reguły i komendy Cursora |
| `docs/` | dokumentacja, w tym `production/`, `knowledge/`, `processes/` i `ops/` |
| `docs/knowledge/`, `docs/processes/` | notatki przeniesione z korzenia w OPS-CLEANUP-002 |
| `docs/atlas/v2-snapshot/` | tekst Atlasu v2, nie żywy graf |
| `tools/` | narzędzia, w tym `tools/cursor/` i `tools/production/graph.py` |
| `reports/` | dowody i checkpointy; nie kasować |
| `audio/factory/` | warsztat Mirli (puste katalogi + metadane) |
| `archive/skills/atlas-v2-proposed/` | propozycje skilli, które nie weszły jako druga biblioteka |
| `project.godot`, `addons/`, `scenes/`, `scripts/`, `assets/` | archiwum Godota w miejscu |
| `.local/` | cache, locki, surowce lokalne; gitignore |
| `PELEN_AUDYT_MR_MAK_PROJEKTU/` | paczki audytu; gitignore od tego checkpointu |

Duplikaty skilli między `skills/`, `.agents` i `.claude` są lustrem, nie śmieciem. Nie usuwać jednego z nich bez `sync-skills.py`.

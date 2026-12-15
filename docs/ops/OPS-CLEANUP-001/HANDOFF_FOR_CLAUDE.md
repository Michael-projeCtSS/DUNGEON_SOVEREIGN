# Handoff dla Claude’a

Checkpoint: OPS-CLEANUP-001  
Gałąź: `ops/cleanup-001`  
Katalog: `%USERPROFILE%\Documents\PROJEKTY_AI\DS_OPS_CLEANUP`  
Baza: `5de6e35` (main w momencie odgałęzienia)  
Nie zmergowano z `main`. Nie ruszano `DS_CF_U09`. Nie ruszano otwartego projektu Unity.

## Zrób przy review

1. Przeczytaj diff gałęzi wobec `5de6e35`. Nie powinno być plików pod `Unity/`, `ProjectSettings/` ani zmian `.meta`.
2. Uruchom `python tools/sync-skills.py --check` w tym worktree. Oczekiwane: OK, 28 skilli, trzy identyczne kopie.
3. Zdecyduj, czy mergować do `main` dopiero po zamknięciu edytora albo na czystym drzewie. W `main` leżą niezacommitowane materiały, URP i krasnolud. Kopia: `%USERPROFILE%\Documents\PROJEKTY_AI\DS_BACKUP_OPS_CLEANUP_001`.
4. Po merge: sześć skilli CP030 i piętnaście warsztatowych dotrze do historii `main`. Klon Codexa nadal ich nie ma, dopóki nie zrobisz kontrolowanego przekazania. Nie kopiuj ich do `DS_CF_U09`, gdy Codex ma otwarty proces.

## Zostawione Tobie

- Integracja `ops/cleanup-001` z `main`.
- Integracja gałęzi Codexa (rozjazd od CP026, commit `e7d2b25` to nie merge CP027).
- Kod właściciela `SUP` w `graph.py` i `roadmap.json`, bez zmiany statusów. Opis: `docs/production/TEAM_ROLES_GD002.md`.
- `CURSOR_LATEST` i publisher Mr. Mak.
- Przeniesienie prototypu Godota, jeśli `check-kit.py` i `asset_factory.py` mają wskazywać `archive/`.
- Archiwizacja duplikatu `workspace/2026-12-05` wobec `reports/`, gdy edytor jest zamknięty.
- ISS-001 i ISS-004: treść rejestru bez nowego dowodu z gry.
- Poprawka Unity MCP, który startuje ze ścieżką `...\Unity` zamiast `...\Unity\DUNGEON SOVEREIGN`.
- Etykieta „kontynuacja PARTIAL” kontra „nowy węzeł” w widoku `graph.py ready`.

## Czego nie ma w diffie

Gameplay, sceny, rig, modele, Meshy, URP, ProjectSettings, locki, `.mcp.json`.

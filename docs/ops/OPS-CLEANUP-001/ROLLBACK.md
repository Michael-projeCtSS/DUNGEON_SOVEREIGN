# Rollback

Gałąź: `ops/cleanup-001` w `%USERPROFILE%\Documents\PROJEKTY_AI\DS_OPS_CLEANUP`.
Baza: `5de6e35337a30070b16aa1cb122ac51ae1f661af` (`main` w chwili brancha).

Ta gałąź nie jest zmergowana z `main`. Cofnięcie integracji, której nie było, to usunięcie worktree bez ruszania `main`:

```
git -C %USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN worktree remove --force %USERPROFILE%\Documents\PROJEKTY_AI\DS_OPS_CLEANUP
git -C %USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN branch -D ops/cleanup-001
```

Rób to tylko wtedy, gdy nikt nie ma otwartego tego katalogu. Nie używaj `reset --hard` ani `clean` w drzewie `main`.

Kopia brudnych plików z chwili startu (main i Codex), z SHA-256, leży poza repozytoriami:

`%USERPROFILE%\Documents\PROJEKTY_AI\DS_BACKUP_OPS_CLEANUP_001\BACKUP_MANIFEST.json`

Oryginały nie były staszowane ani usuwane. Przywracanie z tej kopii jest potrzebne tylko wtedy, gdy ktoś później skasuje te same niezacommitowane pliki.

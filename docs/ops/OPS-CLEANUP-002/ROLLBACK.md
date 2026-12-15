# Rollback OPS-CLEANUP-002

Gałąź nadal nazywa się `ops/cleanup-001`. Ten checkpoint jest drugim commitem na niej. `main` nie jest zmergowany.

Cofnięcie tylko 002, zostawiając 001:

```
git -C %USERPROFILE%\Documents\PROJEKTY_AI\DS_OPS_CLEANUP reset --keep fec24b7
```

`--keep` nie rusza nieśledzonych plików. Nie używaj tego polecenia w drzewie `main`.

Cofnięcie całej gałęzi, gdy nikt nie ma otwartego `DS_OPS_CLEANUP`:

```
git -C %USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN worktree remove %USERPROFILE%\Documents\PROJEKTY_AI\DS_OPS_CLEANUP
git -C %USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN branch -D ops/cleanup-001
```

Kopia niezacommitowanej pracy Claude’a i Codexa z początku 001 zostaje w `%USERPROFILE%\Documents\PROJEKTY_AI\DS_BACKUP_OPS_CLEANUP_001`. Ten checkpoint jej nie nadpisuje.

# Kopie zapasowe

`python tools/ops/workspace_guard.py snapshot` zapisuje do `snapshots/<UTC>/`, bez git:
- `SNAPSHOT.json` ze stanem każdego workspace;
- bundle commitów bez kopii zdalnej;
- zip plików niezacommitowanych i cennych plików ignorowanych (`keep_ignored` w `tools/ops/workspaces.json`).

Druga kopia: `--dest <inny dysk>`. Kontrola: `workspace_guard.py check`, na początku i końcu sesji.

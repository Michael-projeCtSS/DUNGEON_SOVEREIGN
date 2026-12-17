# Archiwum Legacy Purge

- Kopie usuniętych assetów są w `archive/<BATCH>/Unity/...`, bez git i poza Assets, więc Unity ich nie importuje.
- Manifesty w git: `docs/production/legacy_manifests/<BATCH>.json`.
- Narzędzie: `python tools/ops/legacy_archive.py archive|verify|delete|restore`.
- CP052 odbudowany w CP059 z historii git (644 pliki). 30 lokalnych starych modeli niskiej jakości nie zostało odtworzonych (decyzja właściciela); ich źródła są opisane w manifestach.

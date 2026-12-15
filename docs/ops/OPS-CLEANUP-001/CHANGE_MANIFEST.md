# Manifest zmian OPS-CLEANUP-001

Wobec `5de6e35`. Pełna lista jest w `git diff` tej gałęzi. Skrót:

- Kanoniczne `skills/`: 15 skilli warsztatowych skopiowanych z `.agents/skills`, potem 10 skilli z dopisaną sekcją Related lub opisem Mirli.
- Lustra `.agents/skills` i `.claude/skills` zsynchronizowane tym samym tekstem.
- `.cursor/rules` i `.cursor/commands` z Cursor Patch v2 oraz komenda `ds-start-support`.
- `tools/cursor/` z instalatorem patcha (nieodpalonym na żywym main).
- `docs/atlas/v2-snapshot/` bez plansz PNG.
- `audio/factory/` z katalogami SFX, MUSIC, AMBIENCE, VOICE, SOURCE, REVIEW i pustym rejestrem.
- `archive/skills/atlas-v2-proposed/` jako kopia, nie jako druga biblioteka.
- Indeksy: `docs/SOURCES_OF_TRUTH.md`, `docs/FOLDER_MAP.md`, `docs/production/TEAM_ROLES_GD002.md`.
- Krótkie odsyłacze w `AGENTS.md`, `CLAUDE.md`, `docs/AGENT_COORDINATION.md`, `docs/production/README.md`.
- `.gitignore`: `/PELEN_AUDYT_MR_MAK_PROJEKTU/`.

Poza zmianą: `Unity/`, `ProjectSettings/`, sceny, `.meta`, `docs/production/state.json`, `docs/production/roadmap.json`, klon Codexa, locki, Meshy.

Przeniesione pliki: zero. Mapa: `PATH_MAP.md`.

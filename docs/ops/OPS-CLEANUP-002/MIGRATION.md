# Manifest migracji OPS-CLEANUP-002

| Stara ścieżka | Nowa ścieżka | Zależności sprawdzone | Wykonane |
|---|---|---|---|
| `knowledge/video-watch.md` | `docs/knowledge/video-watch.md` | skill `video-watch` w `skills/`, `.agents`, `.claude`; third-party ma własny, inny względny link | tak, `git mv` |
| `knowledge/voice-dictation.md` | `docs/knowledge/voice-dictation.md` | brak odwołania w skillach projektu; third-party linkuje swój `docs/../knowledge` | tak |
| `processes/creative-production.md` | `docs/processes/creative-production.md` | brak odwołania w skillach projektu | tak |
| `processes/workspace-authoring.md` | `docs/processes/workspace-authoring.md` | brak odwołania w skillach projektu; skill Stefana linkuje wewnątrz `third-party` | tak |

Innych przeniesień nie było. Unity, sceny, `.meta`, ProjectSettings, URP, modele, tekstury i animacje nie wchodzą do diffa.

Rollback pojedynczego pliku: `git mv` z powrotem albo `git checkout fec24b7 -- knowledge processes` na tej gałęzi, zanim commit zostanie zmergowany. Pełna procedura: `ROLLBACK.md`.

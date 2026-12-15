# Do interwencji Claude’a

1. Review i ewentualny merge `ops/cleanup-001` do `main`. Drugi commit to OPS-CLEANUP-002. Nie mergować, gdy Unity ma niescommitowane URP i materiały.
2. Po merge: `python tools/production/graph.py check` oraz `render`, żeby `STATUS.md` i `Production_Graph.html` pokazały etykiety CLA/COD/QA i kod SUP. `state.json` nie zmieniać przy samym renderze.
3. Nie przypisywać starych węzłów do SUP hurtem. Nowe węzły audio dodać `graph.py add` z właścicielem SUP, gdy produkcja dźwięku ma wystartować.
4. `CURSOR_LATEST` i publisher Mr. Mak.
5. Przeniesienie prototypu Godota (`project.godot`, `addons`, `scenes`, `scripts`, `assets`, `art`) dopiero razem z `tools/check-kit.py` i `tools/local_ai/asset_factory.py`. `scripts/video-watch/` zostawić albo zaktualizować skill.
6. Archiwizacja `workspace/2026-12-05_dungeon-sovereign` jako duplikatu `reports/`, gdy edytor jest zamknięty. Nie kasować w ciemno.
7. Integracja Codexa od CP026 i dostarczenie mu skilli. Nie kopiować ich do otwartego `DS_CF_U09`.
8. Unity MCP ze ścieżką `...\Unity` zamiast projektu.
9. ISS-001 i ISS-004 bez nowego dowodu z gry.
10. `ds-session-handoff` nadal mówi „both agents”. Przepisanie `session.py` pod trzy piony, jeśli ma być twarde, a nie tylko zdanie w dokumencie.

Poza tym: gameplay, rig, Meshy, sceny i GUID nie były ruszane i nie powinny być ruszane przy tym merge’u.

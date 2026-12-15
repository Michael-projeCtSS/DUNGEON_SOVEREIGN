# Role GD-2026-12-15-002 REV.2

To nie jest zmiana statusu węzłów.

Żywy graf ma 114 węzłów. Snapshot Atlas v2 ma 112. Różnica to `COM-11` i `SIM-10`, dopisane na main przy CP030 z decyzji D-005 i D-006. Identyfikatory się zgadzają poza tą parą. Statusów nie ruszano.

W `roadmap.json` kod `SUP` jest dopisany, a etykiety CLA, COD i QA używają nazw z dyrektywy REV.2. Żaden węzeł nie dostał właściciela SUP. Statusy w `state.json` nie były ruszane. `Production_Graph.html` i `STATUS.md` nie były przegenerowane, żeby nie nadpisać widoku bez polecenia Claude’a. `graph.py` mapuje `cursor` i `grok` na SUP; `mine` dla nich zwróci pustą listę, dopóki nie powstaną węzły.

## Zalecenie dla Claude’a

1. Kod `SUP` i mapowanie agentów są już na tej gałęzi. Po review uruchom `graph.py check` i `render`, żeby HTML i `STATUS.md` pokazały nową etykietę. Nie zmieniaj przy tym `state.json`.
2. Nie przepisywać istniejących węzłów CLA/COD na SUP bez osobnej decyzji przy każdym ID.
3. Nowe węzły audio dodawać przez `graph.py add` z właścicielem SUP.
4. Generator Mr. Mak nie zna `CURSOR_LATEST`. Osobny kanał Cursora zostaje przy Tobie.

Generator Mr. Mak (`tools/report_mrmak.py`) nie zna `CURSOR_LATEST`. Osobny kanał raportu Cursora wymaga zmiany publishera. To nie jest część tego checkpointu.

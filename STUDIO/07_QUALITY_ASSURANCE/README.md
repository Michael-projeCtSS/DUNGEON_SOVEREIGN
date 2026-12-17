# Kontrola jakości (TD)

Bramka QA przed integracją:
1. Raport zadania `ds-dept-task/1` z rzeczywistymi plikami i testami. Brak pomiaru = NOT RUN.
2. Dowód wizualny z Unity, tą samą kamerą przed i po. Animacja tylko w prawdziwych klipach przez Animator.
3. `git status`: zmiany tylko w ścieżkach z `claim` działu. Pliki Codexa i Groka nietknięte, GUID zachowane (`tools/ops/guid_check.py`).
4. Testy: `tools/test-unity.ps1` przy zmianach C#, testy działu, `graph.py check`, `report_intel` z 0 ERROR.
5. Statusy: TECH_PASS ≠ ACCEPT_ART. Kandydaci artystyczni zawsze ART REVIEW REQUIRED.
6. Werdykt w polu `qa` raportu: PASS, REWORK (powrót do działu) albo REJECT.

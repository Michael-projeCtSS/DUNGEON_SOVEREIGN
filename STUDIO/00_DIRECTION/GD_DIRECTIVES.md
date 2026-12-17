# Obowiązujące ustalenia Game Directora i właściciela (stan 18.12.2026)

Pełne decyzje: `docs/DECISIONS.md`. Stan sesji: `HANDOFF.md`, `RESUME_CLAUDE.md`. Ten plik streszcza to, co działy muszą znać przed pracą.

## 1. STUDIO REORGANIZATION, CP059+ (właściciel, 18.12.2026)
- **Struktura:** wszystko wewnątrz `DUNGEON_SOVEREIGN` (STUDIO/, .worktrees/, .claude/agents/).
- **Role:** Claude = Technical Director. Trzy działy-subagenty: 3D Art, Animation, Gameplay.
- **Cykl:** przydział → analiza → implementacja → weryfikacja → testy → QA TD → integracja → checkpoint.
- **Blokady:** zadanie zablokowane decyzją dostaje BLOCKED, a dział przechodzi do następnego.
- **Równoległość:** ograniczana przy braku RAM/VRAM. Nigdy kilka ciężkich instancji Unity, Blendera lub modeli AI naraz.
- **Raportowanie:** Mr. Mak, zakładka CLAUDE, osobne sekcje działów. Bez fikcyjnych wyników.
- **Odtwarzanie assetów:** nie odtwarzamy starych modeli niskiej jakości, jeśli istnieje nowszy odpowiednik w standardzie Meshy.
- **Agenci zewnętrzni:** Codex i Grok wracają w przyszłym tygodniu.

## 2. OPERATION CHARACTER FACTORY CONSOLIDATION, CP051–CP065 (GD)
- **Standard:** ONE GAME · ONE VISUAL STYLE · ONE QUALITY STANDARD · ONE CANONICAL PRODUCTION MODEL PER CHARACTER. Najlepsze modele Meshy są wzorcem jakości.
- **Gameplay freeze:** nie zmieniamy czasów walki, obrażeń ani cooldownów. Zadania gameplayowe nie są oznaczane jako zakończone bez rzeczywistego dowodu.
- **Użycie modeli:** nie usuwamy modeli używanych w grze, dopóki zaakceptowany następca nie zostanie zintegrowany. Borin, Alda i Kesh zostają w scenie mimo izolowanych kandydatów.
- **Wydatki:** zero nowych generacji Meshy bez budżetu (saldo 270). Pan Kości: najpierw przegląd katalogu Meshy.
- **IP (DS_FROSTBLADE, DS_BODY, LDR-TROLL):** flagować i przygotować warianty. Nie usuwamy na podstawie podejrzenia.
- **Publikacja:** nie publikujemy materiałów INTERNAL_PROTOTYPE_ONLY ani surowych modeli Meshy/Mixamo.
- **Lip-sync:** nie udajemy go bez rzeczywistego systemu.
- **Pozostała kolejka GD:** zmapowana na działy w `PRODUCTION_PLAN.md`.

## 3. Decyzje oczekujące u właściciela (zadania od nich zależne = BLOCKED)
- **Sylwen v1:** łuk A/B.
- **Ilmar:** strona laski; tożsamość (model elfki vs „Ilmar, Człowiek”).
- **Borin v3.1:** hełm A/B/C, włosy A/B.
- **Alda v1.1, Kesh v1.1:** ACCEPT_ART.
- **Modularność:** pierścienie brzegowe A 0 / B 2 / C 3 dla postaci w grze.
- **Bossowie:** Król Śmierci / Death Sovereign v4; Pan Kości.

## 4. Stałe zasady (AGENTS.md)
- **Usługi i agenci:** bez płatnych API, bez Meshy API poza MCP za zgodą, bez uruchamiania Codexa/Groka.
- **Pliki innych agentów:** pliki Codexa i Groka na main tylko do odczytu.
- **GPU:** ciężkie zadania przez `gpu_guard`.
- **Dane i raporty:** bez danych prywatnych w repo i raportach. Raporty po polsku.
- **Statusy:** TECH_PASS ≠ ACCEPT_ART.

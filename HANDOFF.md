# Handoff · Studio 0.3 / S01

**Codex, 05.12.2026. Pierwsza komnata jest gotowa do testu właściciela.** Zakończono zakres S01. Dalsza praca wymaga decyzji w raporcie.

## Uruchomienie i ocena

Otwórz projekt w Godot 4.7.2 i naciśnij F5. Scena startowa to `scenes/room/first_room.tscn`. W otwartym edytorze sprawdzono polecenie Start projektu i odczytano żywy węzeł FirstRoom. WASD/strzałki przesuwają kamerę, kółko zmienia zoom, R resetuje. 1 buduje, 2 rozbiera, LPM wskazuje krawędź, Z cofa, Esc/PPM anuluje. Stan budowy jest lokalny dla jednego uruchomienia.

Raport: `reports/SPRINT-01/index.html`. Karta Workspace **Pierwsza grywalna komnata**, również zakładka **Dungeon Sovereign → SPRINT-01**. Natywne obrazy, MP4 i pomiary są w `reports/SPRINT-01/native/`; ART-002 i parametry w `reports/SPRINT-01/art/`. Karty lokalne można odtworzyć przez `python tools/publish-workspace.py`.

## Git i źródła

Publiczny origin: https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN.git, main. S00 z decyzjami: `bcf3c8581950dd7b0a122649961d9eaf21df4c3e`. Checkpoint sceny S01 i dowodów: `e2229812895ed9e0385704edf675971c7b22c65e`. Końcowy commit dokumentacji zawiera ten handoff; jego identyfikator odczytaj przez `git rev-parse HEAD`. Po przejęciu uzyskaj lock, wykonaj fetch i porównaj z origin/main. Claude Code był wyłączony z prac; nie uruchamiano równoległego agenta.

Zmiany: modularne skrypty i shader w `scenes/room/`, scena główna w `project.godot`, 15 GLB i manifest, generator Blendera, dwuobrazowy skrypt Asset Factory, cztery skrypty prób w `tools/godot/s01_*.gd`, generator HTML i publikator Workspace, README, changelog i dokumentacja projektu. Audyt publikacji i źródła zewnętrzne opisano w `docs/SOURCES.md`. Modele AI, prywatne ustawienia oraz surowa skrzynia pozostały lokalne.

## Wyniki i ograniczenia

- PASS S01-T01–T15 w zakresie opisanym w tabeli raportu. Oddzielne dowody dla logiki, zdarzeń GUI/viewport, obrazu z silnika oraz przeglądarki. UAT właściciela, natywne kliknięcie w Mr. Mak i niezależny review: NOT RUN.
- RTX 5080, rzeczywisty odczyt bufora 1920 × 1080, VSync wyłączony, limit 240 FPS, 20 s po 2 s rozgrzewki. 4801 klatek, średnia 240,04 FPS, p99 4,237 ms. 11 budów i 10 cofnięć, bez błędów. W poprzednim przejściu odnotowano pojedynczą klatkę 48,223 ms. Szczegóły pamięci i liczników w performance.json.
- Pierwsze ujęcie ujawniło zbyt jasną podłogę i ciasny zoom. Finalna wersja ma shader kamienia, poprawione światło, sztandary i widoczne wejście w zbliżeniu. Figurki nadal są uproszczone. Surowa skrzynia AI: 29 992 trójkąty; proceduralna do gry: 328. Pełne porównanie w assets.json. Lokalny podgląd surowego pliku w `.local/chest-review/audit.png`.
- Jedna generacja ART-002 na podstawie C/A, 7,019 s na serwerze. Płatne API 0 zł. Przy preflight przejściowo wystąpił reset połączenia 10054. Kolejne wywołanie doctor oraz jedno zadanie generacji przeszły. Po testach edytor zatrzymano w trybie edycji.

## Decyzje i następny krok

1. Obowiązują ART-001 C + A, D-010 HYBRID i D-011 publiczny GitHub z regularnym push. Progi i balans trudności są otwarte.
2. Właściciel ocenia osobno S01-VISUAL, S01-CAMERA i S01-PLAYABLE. Formularz ma puste grupy i widoczny tekst do przekazania w rozmowie. Bieżące modele i ART-002 czekają na odbiór.
3. Po otrzymaniu uwag zapisać jego słowa w DECISIONS.md i uzgodnić kolejną iterację. S02 oczekuje na osobne zlecenie.

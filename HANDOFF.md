# Handoff · ART-004 / Atlas koncepcyjny

**Codex, 05.12.2026. Do decyzji właściciela.** Właściciel skierował do zmiany oprawę, postacie i rozplanowanie S01A. Punktem odniesienia dla działającej kamery i budowania jest commit `cf27bfe028064a3eb050687a4e44bd3edbb545b9`. ART-004 obejmuje wyłącznie koncepcje 2D oraz dokumentację. Decyzje D-001–011 i wcześniejszy wybór ART-001 C + A obowiązują.

## Materiał do odbioru

- W Mr. Mak otwórz kartę **ART-004 · Atlas koncepcyjny**. W repozytorium otwórz `reports/ART-004/index.html`. Wszystkie 17 plansz w pełnym rozmiarze jest w `reports/ART-004/concepts/`. Archiwalne raporty SPRINT-00, SPRINT-01 i SPRINT-01A pozostają dostępne.
- Paczka dla Game Directora to `exports/review/ART-004_REVIEW.zip`. Rozpakuj całość i otwórz `index.html`. Informacje o commicie i porównaniu ze zdalną gałęzią przy eksporcie zawiera `GIT_INFO.md`. Publiczne repozytorium korzysta z gałęzi main. [Repozytorium Dungeon Sovereign](https://github.com/Michael-projeCtSS/DUNGEON_SOVEREIGN)
- Najpierw porównaj trzy komnaty i widok rodzin. Siedem kategorii ma niezależne decyzje ACCEPT, REVISE, REJECT i MIX. Pod każdą planszą można wskazać składnik oraz wpisać uwagę. Formularz udostępnia tekst do rozmowy i plik JSON. Wszystkie decyzje właściciela są otwarte.

## Stan wykonania

Lokalny FLUX.1 Schnell FP8 wykonał 222 zadania 2D w 1011,995 s łącznego czasu serwera. Opłaty API wyniosły 0 zł. Rodziny obejmują orczy jaz, archiwum nieumarłych i warownię ogrodników. W każdej jest komnata z planem, arkusz obiektów i pięciu mieszkańców wraz z pięciorgiem przybyszy. Osobne plansze pokazują cztery bazy rasowe, trzy zestawy dziewięciu slotów pancerza, trzy zestawy broni i pięć poziomów sprzętu Orena. Sześć referencji wizualnych wykorzystano przez pola barwne obrazu wejściowego. Siódmy diagram służył projektowi modularności. Wszystkie materiały właściciela pozostają lokalne.

- **PASS** dla plików, rozdzielczości, identyfikatorów elementów, SHA-256 i kontroli źródeł plansz. W kolejnych wersjach stroju Orena sprawdzono identyczność wybranych obszarów twarzy, dłoni i buta. Uwagi wzrokowe do każdej planszy zawiera `reports/ART-004/kontrola.json`.
- **PASS** dla galerii i formularza w ramce Chrome z ograniczeniami Workspace, przy dwóch szerokościach. Sprawdzono uwagi do różnych elementów jednej planszy, decyzje kategorii i planszy, powiększenie, pobranie JSON i widoczny tekst do skopiowania. Kontrola pakietu obejmuje sumy kontrolne, odnośniki i otwarcie rozpakowanego HTML.
- **NOT RUN** dla nowego importu, pomiarów gry i testu użytkownika w aplikacji Mr. Mak. Sceny, modele i projekt Godota zachowano na wersji S01A. Historyczne wyniki znajdują się w `reports/SPRINT-01A/`.
- Źródła zmian obejmują `tools/local_ai/art004_*.py`, generator raportu i szablon, publikację Workspace i eksport ZIP, `art/manifest.json`, `docs/ART.md`, `docs/TDD.md` oraz wspólne instrukcje. Parametry i pochodzenie poszczególnych szkiców zapisano w `reports/ART-004/generacje.json`.

## Dalsze kroki

1. Właściciel wskazuje rodziny, konkretne elementy i zmiany w atlasie. Szczególnej uwagi wymagają sylwetka sędzi B oraz różnica budowy orka i człowieka.
2. Zapisz rzeczywiste wybory w `docs/DECISIONS.md`. W przypadku MIX uzgodnij połączenie wskazanych składników. Następny etap dla zaakceptowanego elementu to indywidualna referencja produkcyjna.
3. Po odrębnym etapie modelowania i imporcie porównaj model z zaakceptowanym konceptem. Przed zabudową sceny wymagana jest akceptacja modelu. S02 wymaga osobnego zlecenia.

Scenę odniesienia można samodzielnie uruchomić przez F5 po otwarciu `project.godot`. Główna scena to `scenes/room/first_room.tscn`. Sterowanie kamerą i budowaniem opisuje README.

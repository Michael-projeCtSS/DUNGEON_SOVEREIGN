# DUNGEON SOVEREIGN — Production Atlas v2
15.12.2026 · model elastycznej produkcji Claude / Codex / Cursor

## Start
1. Rozpakuj cały folder obok poprzedniej paczki:
   `%USERPROFILE%\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN\.local\Dungeon_Sovereign_Production_Atlas_v2`
2. Jeżeli Cursor nie ma własnego katalogu, zapoznaj się z `06_Operations/SETUP_WINDOWS.md` i uruchom opcjonalny skrypt. Nie przełączaj ani nie klonuj aktywnych sesji na siłę.
3. Przekaż każdemu agentowi jego prompt z `04_Agent_Orders/`. Przekazanie zadań następuje dopiero po uzgodnieniu stanu prac, blokad i zakresów plików.
4. Otwórz `02_Roadmap/Production_Graph.html` i `01_UI/Gallery.html` w przeglądarce.

## Nowa organizacja
- **Claude + Cursor PREMIUM:** jeden pion Gameplay & World, UI, audio, integracja. Cursor może niezależnie realizować także modelowanie/animacje po uzgodnionym przekazaniu zadania CF od Codexa. Nie ma stałego przydziału wyłącznie do UI.
- **Codex:** prowadzi Character & Graphics Factory; współpracuje z Cursor premium, nie dubluje jego zadań.
- **Cursor AUDIT_ONLY:** po wykorzystaniu limitu mocnych modeli, gdy dostępny jest tylko Grok, lub gdy model/routing nie został potwierdzony, wykonuje wyłącznie audyt odczytowy i rekomendacje. Nie wprowadza zmian do repozytorium i nie wykonuje generacji.
- **SAVITAR:** niezależny QA; Cursor audytowy go nie zastępuje. FCC pozostaje opcjonalnym wsparciem audytowym.
- **Claude/main:** koordynacja, kanoniczny graf, kontrolowane integracje; przekazanie tej roli wymaga osobnego uzgodnienia.

Nie wykorzystujemy równoległych klientów do obchodzenia limitów usług. Okno 5h jest informacją właściciela, nie gwarancją limitu, resetu ani dostępności konkretnego modelu. Cursor Fable 5.2 High i GPT-6.3 Astra są przyjętymi przez właściciela etykietami mocnych modeli; sprawdź bieżący wybór/routing. Nie potwierdzano ich niezależnie.

## Zawartość
- `01_UI/`: 6 plansz, 72 wycinki koncepcji, galeria, manifest. Przeniesione bez zmian z v1; statyczne, nie są gotowymi assetami Unity.
- `02_Roadmap/`: 112 tych samych węzłów i 226 tych samych krawędzi. JSON, CSV, MD, HTML, DOT/SVG i Mermaid. Kody CLA/COD pozostają stabilne; dodatkowe pola określają dopuszczonych wykonawców.
- `03_Skills/`: 8 propozycji z v1 z poprawkami koordynacji i 2 nowe skille: handoff trybów oraz audyt read-only. Integracja projektowa po porównaniu z istniejącymi skillami; nie instalować globalnie.
- `04_Agent_Orders/`: aktualne prompty dla Claude, Codexa, Cursor premium, Cursor Grok, SAVITAR/FCC oraz krótki prompt przełączenia modelu.
- `05_References/`: szkic właściciela z v1.
- `06_Operations/`: zasady ról, setup Windows, kontrakty przekazania, koordynacja, skrypt rezerwacji i szablony. Wszystkie są pakietem do wdrożenia, a nie już działającą integracją w projekcie.

## Źródła i ograniczenia
Bazą jest rzeczywisty Production Atlas v1, odczytany z poprzedniego ZIP. Zmieniono politykę wykonania, zachowując istniejące decyzje GDD i topologię grafu. Stan CP029 / CF-CP003 był stanem źródłowym v1, nie potwierdzeniem aktualnej głowy repozytoriów. Przy starcie odczytaj najnowszy HANDOFF i Git; nie cofaj pracy, która już się rozpoczęła. Nie wykonywano lokalnie Unity, Blender, Cursor ani MCP; nie instalowano skilli, nie zmieniano repozytoriów i nie wydawano kredytów. Skrypty operacyjne są propozycją wdrożenia i mają ograniczony zakres: rezerwacje zadań nie blokują fizycznie dostępu do plików, nie zastępują istniejącego GPU guard ani Meshy ledger. Nie publikować prywatnych referencji ani sekretów. GDD/DECISIONS i decyzje właściciela mają pierwszeństwo.

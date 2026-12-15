# Rejestr 28 skilli

Kanon: `skills/`. Trigger = pole `description` (to czyta klient, żeby wybrać skill). Po zmianach `sync-skills.py --check` jest OK, trzy kopie mają ten sam hash.

| Skill | Pion | Narzędzia | Zależy od | Kryterium jakości |
|---|---|---|---|---|
| plan | wspólny | brak | `ds-roadmap-execution`, `feature-handoff` | plan ma wynik, zależności i test odbioru; ID węzła ≠ CP |
| feature-handoff | wspólny | git | `ds-session-handoff` | przekazanie ma oba identyfikatory i zakres plików |
| ds-session-handoff | wspólny | `tools/session.py`, `gpu_guard`, ledgery Meshy | `docs/AGENT_COORDINATION.md` | własny lock, koszt w PLN, cudzy lock nietknięty |
| ds-roadmap-execution | Claude | `tools/production/graph.py` | `docs/production` | status tylko z dowodem; ACCEPT_ART tylko z decyzją |
| ds-content-contracts | Claude | kontrakty w `docs/production/contracts` | GDD, TDD | wersja kontraktu, producent i konsument rozdzieleni |
| ds-mmo-simulation | Claude | testy symulacji | `ds-content-contracts` | seed, idempotencja nagród, kontrprzykład ekonomii |
| ds-unity-test | Claude | Unity CLI, `tools/test-unity.ps1` | projekt Unity 6 | kompilacja, EditMode, PlayMode, zrzut natywny |
| ds-godot-test | archiwum | Godot | — | nie używać do nowej pracy |
| ds-render-regression | Claude | audyty U09, te same kamery | CP029 | z-fight, normalne, okluzja, AA; brak dowodu = NOT RUN |
| ds-visual-review | wspólny | `report_intel.py` | `ds-render-regression`, `gameplay-visual-review` | raport ma obrazy i status, nie sam opis |
| gameplay-visual-review | wspólny | zrzuty z gry | `ds-visual-review` | ten sam kadr i ustawienia; film 1× osobno od stopklatki |
| ds-living-portraits | Claude | PortraitStudio, RenderTexture | tożsamość z gry | portret z prawdziwego prefabu, bez Meshy na demo |
| ds-voice-events | Claude | VoiceDirector, lokalne klipy | zdarzenia walki | kolejka, PL/EN, odsłuch właściciela osobno |
| game-ui-workflow | Claude / wsparcie | UI Toolkit | `ds-living-portraits` | jeden HUD, dane z symulacji |
| game-vfx-workflow | Codex / Claude | silnik, referencja ruchu | `gameplay-visual-review` | czas zdarzenia, czytelność, nie sam render koncepcji |
| game-level-design | Claude | scena, nawigacja | zatwierdzony plan | współrzędne i sprawdzenie przejść |
| game-audio-workflow | Support | banki, zdarzenia | `ds-voice-events`, `ds-zero-budget-audio` | take przypięty do zdarzenia; audycja ludzka |
| ds-zero-budget-audio | Support | Mirli lokalnie, FFmpeg, `gpu_guard` | `audio/factory/` | brak nowego płatnego API; `audition: NOT RUN` do odsłuchu |
| ds-local-assets | Codex | Blender, `gpu_guard`, Unity | zakaz płatnych endpointów | skala, pivot, licencja, Unity nie Godot |
| ds-character-integration-gate | Claude | paczka Codexa | bramka ART-004 | integracja odwracalna, bez cichego merge |
| blender-game-animation | Codex | Blender | referencja ruchu | edytowalne źródło i eksport sprawdzony w grze |
| game-animation-integration | Codex / Claude | klipy w silniku | zatwierdzony klip | fazy chodu, przerwania, bez poślizgu jako „PASS” |
| character-sheet-pipeline | Codex | obraz już zaakceptowany | brak fal.ai | arkusz z zatwierdzonego obrazu, nie nowa generacja płatna |
| image-reference-workflow | Codex | lokalne obrazy | zakaz fal.ai | edycja nie przebudowuje tożsamości |
| motion-reference-workflow | Codex | lokalne wideo | `video-watch` | kontakt stóp i czas w sekundach; bez Higgsfield |
| materials-to-game | Codex | Blender / bake | zakaz fal | kanały, UV, siatka gry |
| video-watch | wspólny | `scripts/video-watch/extract.py` | `docs/knowledge/video-watch.md` | cytowane czasy; próbka nie jest obejrzeniem 1× |
| 3d-production-routing | wspólny | wybór skillu | `ds-*` zamiast fal/Higgsfield/img2threejs | trasa zapisana, koncept ≠ odbiór meshu |

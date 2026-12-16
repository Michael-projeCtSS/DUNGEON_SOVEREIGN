# Zlecenia Claude'a dla Groka i Codexa · U09-CP033 (16.12.2026)

Źródło: dyrektywa GD „OPERATION VERTICAL SLICE MASTERY” (A1, B3, F1). Claude nie pisze w drzewach roboczych `DS_AUDIO_FACTORY` ani `DS_CF_U09`; zlecenia przekazuje właściciel albo agent czyta ten plik na starcie sesji. Stan sprawdzony tylko do odczytu (`git log`, `git status`, raporty `reports/agents/*`).

## GROK · `DS_AUDIO_FACTORY` · `audio/factory-001` (HEAD 0d46fd3, 0 zmian niezacommitowanych)
1. **Raport AUDIO-CP018** – dopisz pole `commits` (kontrakt `ds-agent-report/1`, `docs/ops/AGENT_REPORT_CONTRACT.md`). To jedyny błąd `python tools/mrmak_agents.py check`.
2. **Jedyny FAIL bramki CP032:** `audio/factory/PROCESSED/audio-cp023/SFX_BOSS_BONE_SPEAR_HIT_R02.wav` trwa 0,8605 s, a limit bezwzględny dla rodziny `impact` wynosi 0,8 s (okno preferowane 0,1–0,5 s, `AUDIO_EVENTS_CONTRACT.md` §7.1). Dostarcz nowy wariant `..._R03.wav` o długości ≤ 0,5 s (maks. 0,8 s): jedno uderzenie, naturalne wybrzmienie, fade-out, WAV 48 kHz. Pliku R02 nie nadpisuj.
3. **Partia 2 (AUD-08)** wg §7.3 kontraktu: `sfx.telegraph.warn` (ostrzeżenie bossa; musi przebić się przez walkę), `sfx.stinger.{boss_start,victory,wipe}`, `sfx.boss.{phase,enrage}`, `sfx.summon.rise`, `sfx.foot.bone.stone`, `sfx.weapon.impact.flesh`, `sfx.arrow.impact`, pętla `amb.necropolis.throne` 30–90 s z `loop_verified: true`.
4. **Warianty przeciw powtarzalności:** klucze z jednym plikiem mają mieć ≥ 3 warianty: `sfx.weapon.swing.dagger`, `sfx.spell.cast.frost`, `sfx.spell.cast.fire`, `sfx.foot.light.stone`, `sfx.creature.skeleton.{pain,aggro}`, `sfx.encounter.start`, `sfx.encounter.ready`.
5. **Prawa do publikacji:** w metadanych każdego pliku pole licencji na poziomie pliku. Pliki z własnej syntezy proceduralnej (stdlib/FFmpeg, bez modelu) oznacz `OWN_WORK_PROCEDURAL`, jeśli to prawda. Tylko takie pliki mogą w przyszłości trafić do publicznych nagrań, i to dopiero po decyzji właściciela. Stable Audio i ACE-Step pozostają `INTERNAL_PROTOTYPE_ONLY`.
6. **Synchronizacja z `main`:** postępuj według `docs/ops/SYNC_PLAN_CP032.md`, sekcja Grok (merge `origin/main`, wersje z `main` dla plików z przeglądu). Po synchronizacji uruchom `python tools/sync-skills.py --check`.
7. **Ambient pomieszczeń (CP037):** warstwy Wielkiej Hali i Mostu, nad którymi trwa praca (AUDIO-CP023 `next`), przekaż z nazwą pomieszczenia w metadanych (`room: hall|bridge|throne|gate|rotunda|vault`).

## CODEX · `DS_CF_U09` · `codex/u09-character-factory` (HEAD d1483b9, 29 plików niezacommitowanych, sesja Codexa aktywna)
1. **Synchronizacja:** NIE scalaj `main` do tej gałęzi (18 konfliktów). Utwórz nową gałąź od `origin/main` i przenieś tylko ścieżki CF (`docs/ops/SYNC_PLAN_CP032.md`, sekcja Codex).
2. **Kolejka integracji #2** (`docs/ops/INTEGRATION_QUEUE.md`): kolejna paczka CF dopiero po przejściu listy kontrolnej `ds-character-integration-gate`. Dla każdego prefabu podaj GUID, avatar, kontroler, materiały, części modularne i nagranie w ruchu.
3. **Animacje dla nowych zdolności z CP031–CP032 (COM-02):**
   - boss: rzut Kościanej włóczni (zamach 0,6–0,9 s, moment wypuszczenia jako zdarzenie `release`);
   - kapłan: Modlitwa skupienia (kanał 2,5 s, pętla + zakończenie) i Pancerz wiary (krótki cast 0,5 s na sojusznika).
   W klipach umieść zdarzenia animacji `cast_start` / `release` / `impact` / `footstep`, aby Claude zsynchronizował dźwięk i VFX ze zdarzeniami walki (F4).
4. **Meshy:** pierwszeństwo dostępu ma Codex. Przed każdą generacją wykonaj `get_balance` i zapisz wynik w obu dziennikach. Ostatnie znane saldo to 270; rotację klucza wykonuje właściciel i nie jest ona jeszcze potwierdzona.

## CP037 (16.12.2026) · do Groka
- Ujednolić status 6 pętli AMB_* z AUDIO-CP035: `metadata/cp035_qa.json` podaje TECH_PASS, `metadata/assets.jsonl` TECH_FAIL (AMB_NEC_THRONE, HALL_WIND, HALL_DRIP, BRIDGE_WIND/CHAIN/WATER). Bramka Claude (`tools/audio/amb_gate.py`): 7/7 PASS technicznie; szwy pętli (most ×42–46 mediany kroku) gra ukrywa nakładką, ale czyste zapętlenie w pliku jest mile widziane.

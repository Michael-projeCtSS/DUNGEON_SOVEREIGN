# RESUME · Claude (Core Engineering, integracja main)

Stan na 16.12.2026, koniec sesji „OPERATION VERTICAL SLICE MASTERY” (U09-CP033 → CP040). U09 **otwarty**.

1. Czytaj: `HANDOFF.md` (sekcje CP033–CP040 na górze), `docs/production/RC_REVIEW_CP040.md`, `docs/production/RC_P0_P3_CP039.md`, `docs/production/STATUS.md`.
2. Czekaj na decyzje właściciela/GD: PD-003 (HUD), PD-010 (Pancerz wiary), PD-009 (parzystość), ISS-006 (Król Śmierci w świecie), odsłuchy, odbiór światła, akceptacja baz Codexa. Nie rozstrzygaj ich sam.
3. Gotowe do pracy bez decyzji: ISS-007 (przycięcia klatek – profiler w buildzie, `tools/perf/build_perf.py`), ISS-008 (płaszczyzna z mostu), ISS-009 (pomiar Placu i Schodów – `tools/unity/u09/U09RoomWalk.cs`, stinger startu bossa – `U09SfxProbe.cs`), próba ISS-006 w świecie (`U09Playthrough.cs`, różne `combatSeed`).
4. Integracja Codexa: dopiero po CF CP005 z pakietem CF-04 i akceptacji właściciela; plan konfliktów `docs/ops/CP038_CODEX_GATE.md`; lokalna referencja `refs/gate/codex-cf-cp004`.
5. Sondy Play Mode: nie edytuj .cs w Assets w trakcie (przeładowanie domeny); Status przez `GameObject.Find` + refleksję; po Play Mode `StopPlay.Run`, potem `StopPlay.Save`; `CleanScene` przed `tools/test-unity.ps1`.
6. Pliki lokalne (gitignore): `Audio/Sfx/Local`, `Audio/Ambience/Local` – odtwarzane przez `tools/audio/sfx_gate.py` i `tools/audio/amb_gate.py` z `../DS_AUDIO_FACTORY`.

---
name: ds-voice-events
description: Implement or audit Dungeon Sovereign event-driven speech: VoiceDirector queue, boss Talking Head, subtitles PL/EN and sync with real combat events.
---
# ds-voice-events

Runtime: `Scripts/Runtime/Audio/Voice/` (VoiceDirectorCore = pure arbitration, VoiceDirector = playback + combat bridge). Lines: `Resources/Voice/necropolis_lines.json` (speakers by unitId/hero; lines: id, speaker, trigger, priority, ttl, cooldown, interrupt, clipEN/PL keys, PL/EN text from art/source/dialogue). Clips: `Resources/Voice/VB_Necropolis.asset` (VoiceBank, built by AgentScripts/U09VoiceBank.cs from gitignored `Audio/Voice/Local/`); missing clip = subtitle-only. Clock = deltaTime/timeScale (pauses, follows captureFramerate).

1. Speech is triggered only by real events (encounter start, phase change, cast, death, victory, wipe) from CombatSim, never by a free-running timer.
2. One central queue: dedup key per event, priority, TTL (stale lines expire), cooldown per line/speaker, encounter generation (lines of an ended fight are dropped), interruption only by explicit policy (higher priority + `interruptible`).
3. Subtitles and portrait follow the actual AudioSource lifecycle; pause/time scale and destroyed speakers handled. Variants randomise only within the correct event.
4. EditMode tests with a fake clock: start / phase / death, competing speakers, interruption, TTL expiry, restart. Real capture at 1×: `tools/unity/u09/U09VoiceRec.cs` writes frames + voice_timeline.json, `tools/audio/mux_voice_timeline.py` muxes the clips at their frame times.
5. Voices are local TTS placeholders until the owner listens (manifest status art_review_required); record clip provenance, no paid services, no cloned actors.
Pair with `game-audio-workflow` and `ds-zero-budget-audio`.

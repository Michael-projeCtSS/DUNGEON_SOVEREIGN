---
name: ds-voice-events
description: Implement or audit Dungeon Sovereign event-driven dialogue, boss speech, subtitles, voice profiles and Talking Head synchronization.
---

# ds-voice-events

1. Read combat event and audio contracts, game-audio-workflow, GDD and current locale data. List existing clips and licensing provenance; do not expose secrets or buy services.
2. Define speaker ID, event ID, encounter generation/phase, context, priority, cooldown, TTL, interruption policy, dedup key, clip, subtitle key PL/EN and portrait state.
3. Use a central queue/arbitration service. Deduplicate repeated events, expire stale lines on phase or encounter end, allow interruption only by explicit policy, and tie subtitles/portrait to actual playback lifecycle.
4. Randomize only variants of the correct event. Prevent unrelated timer-driven boss chatter. Respect simulation time versus audio clock; handle pause/resume and destroyed speakers.
5. Test start, phase transition, enrage, defeat/death, competing speakers, no clip, interrupted line, encounter restart, and stale events. Document expected/actual queue transitions.
6. Capture unedited normal-speed playback with audible speech, subtitles and portrait. Record licensing; mark missing voice profiles as placeholder.

**Acceptance:** no random cut-offs, no stale clips, no duplicate playback for one event, no false lip-sync claims. Mixer ducking and concurrency measurable.
**Tools:** Unity editor/build, local audio assets; existing zero-budget audio skill when relevant.

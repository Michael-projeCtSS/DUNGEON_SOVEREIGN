---
name: ds-zero-budget-audio
description: Generate or integrate game sound without additional paid services.
---
# ds-zero-budget-audio

Use local synthesis, recording and properly licensed audio. Suno existing plan only via user supplied exports; record rights and date. FFmpeg/Audacity for trims and loops. Measure peaks but require human audition. Never call paid providers or unofficial Suno API.

<!-- ops-cleanup-001 -->
## Mirli (local, already installed)

Machine path: `%USERPROFILE%\Documents\AI_TOOLS\Mirli`. API base: `http://127.0.0.1:17494`. GPU: NVIDIA GeForce RTX 5080 16 GB.

Models already on disk, do not download them again:

- `audiocpp-stable-audio-3-sfx` for sound effects
- `audiocpp-stable-audio-3-small-music` for music
- `audiocpp-ace-step` for stepped music or arrangement passes

Project files live under `audio/factory/` (`SFX`, `MUSIC`, `AMBIENCE`, `VOICE`, `SOURCE`, `REVIEW`, `metadata`). One asset is one line in `metadata/assets.jsonl`. A take is not accepted until a person has listened; write `audition: NOT RUN` until then.

Before a Mirli render that uses the GPU, take `gpu_guard.heavy_job` so Claude, Codex and this factory do not render at once. Do not start a batch during OPS-CLEANUP. Suno remains manual exports from the existing subscription only. No new paid providers and no Meshy spend for audio.

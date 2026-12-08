# Handoff · U07 / VISUAL PRODUCTION: Death Sovereign, sala tronowa, wyposażenie, głos · 09.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `56fcc73` (koniec U06); checkpoint `8cee252`; commit zamykający i stan zdalny w GIT_INFO.md w paczce ZIP. **Status:** U07 **CZĘŚCIOWO** ukończony, do odbioru właściciela i GD. Statusy to ocena wykonawcy; ACCEPT_ART nadaje tylko właściciel. Rzeczywiste decyzje z briefu U07 zapisane w docs/DECISIONS.md.

## Odbiór
- Raport: `reports/U07/index.html` (karta „U07”): plansza `media/DS3_BOARD.webp`, zrzuty Unity `media/TH_*`, `media/DM_*`, `media/EQ_*`, reele głosu `audio/REEL_[ABC]_[EN|PL].mp3`, porównanie wersji `audio/*_DRY|GAMEPLAY|CINEMATIC|POWER.mp3`.
- Paczka GD: `exports/review/U07_REVIEW.zip`.

## Wynik
- **U07A referencja DS3:** 32 ujęcia FLUX (img2img z DS2-C, txt2img dla widoków, korekta 5 ujęć), korekta kolorów (czerwień → granat, złoto → srebro), plansza z paletą. MASTER `DS3-FINAL_s2_RC`. Widoki front/bok/tył mają inny hełm. ART REVIEW REQUIRED.
- **U07B model 3D DS:** NOT RUN (czeka na DS3-REF i spójny arkusz widoków).
- **U07C rig i animacje:** BLOCKED (`inbox/anim/quaternius` pusty; pobiera właściciel).
- **U07D sala tronowa:** 25 modułów (`tools/blender/u07_throne_kit.py`), scena `Scenes/Dungeon/U07_ThroneHall.unity` (524 moduły, 32 światła): arena z kręgiem run, schody do 3,6 m, tarasy z posągami, tron na podeście 4 × 0,3 m, ekran i Popielny Dzwon, NavMesh, `BossArena` (3 fazy, spawny, siedzisko, kamera intro). ART REVIEW REQUIRED.
- **U07E trasa domeny:** `Scenes/Dungeon/U07_DomainApproach.unity`: wielka brama, most nad otchłanią, sanktuarium Dzwonu, krypta królewska, NavMesh. ART REVIEW REQUIRED.
- **U07F wyposażenie:** 20 elementów sztywnych (`tools/blender/u07_arms_kit.py`, `U07ArmsContent`), dane loot/BiS, 9 zestawów ze statusem ART REVIEW REQUIRED, lineup `Scenes/Characters/U07_ArmsLineup.unity`. Pancerze skinned: PLANNED. Poprawki ras: NOT RUN (nie ruszałem WIP krasnoluda i trolla).
- **U07G głos:** A/B/C × 5 typów, EN (Qwen3-TTS VoiceDesign) i PL (Chatterbox), 120 wersji post. Rekomendacja pomiarowa **B** (spójność EN 0,88 / PL 0,82, rozpiętość tonu 10,8 st). Odsłuch NOT RUN, dubbing wstrzymany. Profil `art/source/voice/DS_voice_profiles_u07.json`, dialogi `art/source/dialogue/DS_orthan_pack_v2.json` (80 kwestii).
- **U07H:** Music Director (Runtime/Audio, `U07MusicContent`) gotowy i przetestowany, nie umieszczony w scenach; pliki Suno lokalnie (RIGHTS UNVERIFIED). VFX, film i cinematic: NOT RUN.
- **Koszty (PLN):** hipotetyczna wartość tokenów U07 111,65 PLN (cennik API, NBP 4,0913 z 08.12.2026); faktyczny dodatkowy koszt API 0 PLN; wartość kumulatywna projektu 981,47 PLN; subskrypcje NOT PROVIDED.

## Środowiska narzędzi (poza repo)
- ComfyUI: `C:\AI\ComfyUI_windows_portable`, FLUX Schnell fp8, 127.0.0.1:8188.
- Qwen3-TTS: `%USERPROFILE%\Documents\AI_TOOLS\Qwen3-TTS` (własny venv; modele Base, VoiceDesign, CustomVoice; Apache 2.0). Brak języka polskiego.
- Chatterbox: `%USERPROFILE%\Documents\AI_TOOLS\Chatterbox`:
  - osobny `.venv` (torch 2.8 cu128, chatterbox-tts 0.1.7, truststore);
  - wagi w `hf/` (3,0 GB, MIT);
  - uruchamiać z `HF_HOME=…\Chatterbox\hf HF_HUB_OFFLINE=1`.
  - Pobieranie z Hugging Face wymaga `truststore` (antywirus podmienia certyfikat TLS). Weryfikacji SSL nie wyłączam.
- Polecenia U07:
  - `"$QWEN/.venv/Scripts/python.exe" -I tools/local_ai/u07_voice_factory.py design A B C`;
  - `HF_HOME=$CB/hf HF_HUB_OFFLINE=1 "$CB/.venv/Scripts/python.exe" -I tools/local_ai/u07_voice_factory.py pl`;
  - `"$CB/.venv/Scripts/python.exe" -I tools/local_ai/u07_voice_post.py select|plselect|post|metrics`;
  - `python tools/local_ai/u07_ds_ref.py run [view…]` (ComfyUI; przy braku VRAM przy pustej kolejce: POST `/free`);
  - `blender -b --factory-startup --python tools/blender/u07_throne_kit.py -- all` oraz `u07_arms_kit.py -- all`;
  - Unity: `unity command --project-path "Unity/DUNGEON SOVEREIGN" script run --file AgentScripts/U07Env.cs --entry U07Env.Kit|Throne|Domain`, `AgentScripts/U07Arms.cs --entry U07Arms.Build|Lineup`, zrzuty `AgentScripts/U07Capture.cs`, `U07LineupShot.cs`, wydajność `U07Perf.cs`.
- Polecenia U06:
  - `"$QWEN/.venv/Scripts/python.exe" tools/local_ai/u06_tts_qwen.py design 3 | clone <ref.wav>`;
  - `"$CB/.venv/Scripts/python.exe" -I tools/local_ai/u06_tts_chatterbox.py <ref.wav> [ID…]`;
  - `"$CB/.venv/Scripts/python.exe" -I tools/local_ai/u06_audio_post.py <ref.wav> <ve.pt>`.

## Zmienione pliki
- Narzędzia: `tools/blender/u07_throne_kit.py`, `u07_arms_kit.py`, `tools/local_ai/u07_ds_ref.py`, `u07_voice_factory.py`, `u07_voice_post.py`, `gpu_guard.py`, `tools/art/u07_ds_recolor.py`, `tools/audio/u07_music_import.py`, `tools/cost_tracking/*`, `tools/report.py` (sekcja kosztów).
- Unity: `U07ThroneBuilder`, `U07DomainBuilder`, `U07ArmsContent`, `U07EquipmentContent`, `U07MusicContent`, `U04CryptBuilder` (parametry BuildPiece), `BossArena`, Runtime/Audio, `AttachmentSockets`, `ItemTaxonomy`, `EquipmentSetDefinition`, `StatWeightsDefinition`, `CharacterInstance`, `EquipmentDefinition`, `EquipmentSlot`; testy `U07*Tests`, `RaceBaseAssetTests` (slot Ammunition); asmdef Editor + Unity.AI.Navigation.
- Dane i dokumentacja: `art/manifest.json`, `art/source/voice`, `art/source/dialogue`, `art/source/music`, DECISIONS, BACKLOG, ART, ENVIRONMENT, EQUIPMENT (nowy), CHANGELOG, AGENTS/CLAUDE (koszty i GPU), skille handoff i visual-review.

## Testy (rzeczywiste, 09.12.2026)
- `tools/test-unity.ps1`: edytor, kompilacja, konsola PASS; **EditMode 97/97**; **PlayMode 5/5**.
- U07ThroneTests 9/9, U07DomainTests 5/5, U07ArmsTests 3/3, U07EquipmentTests 5/5, U07MusicTests 7/7, regresja U04CryptTests 10/10.
- Wydajność w edytorze (1080p, 120 klatek): tron 2,78 ms (p95 4,21), domena 1,89 ms, krypta 3,99 ms (`reports/U07/data/perf_editor.json`).
- GPU: 9 zadań, 0 równoległych, szczyt VRAM 15,1 GB, maks. 72 °C (`reports/U07/data/resources_summary.json`).
- NOT RUN: odsłuch, build gracza, film z rozgrywki, niezależny review, model 3D DS. BLOCKED: animacje.

## Znane problemy
- Broń w pozie A wisi ostrzem w dół (kalibracja chwytu z animacjami); hełm i naramienniki ogra odstają.
- Sala tronowa ~2 mln trójkątów bez LOD; światło monochromatyczne; posągi bryłowate.
- FLUX Schnell: brak aureoli, pseudo-podpisy, czerwień i złoto wracają w img2img; brzegi płaszcza w MASTER nadal lekko bordowe.
- B_anger EN: mediana F0 262 Hz (krzyk); DRY PL do -17 LUFS.

## Następne kroki
1. Decyzje z raportu U07: VOICE-U07, VOICE-POST, DS3-REF, ENV-U07, EQUIP-U07, ANIM-SOURCE → DECISIONS.
2. Po DS3-REF: spójny arkusz front/bok/tył → model 3D DS (części, UV, PBR, LOD, prefab) → porównanie i akceptacja; po pobraniu biblioteki animacji: rig i 15 animacji.
3. Dubbing wybranym głosem i import do Unity; VFX aureoli/mgły, Music Director w scenach, pancerze skinned, build i film.

## Lokalne (poza Git)
- `reports/U07/concepts/` (PNG FLUX i plansza), `reports/U07/unity/` (PNG z Unity), `reports/U07/audio/raw/` i `audio/post/` (WAV, 120 MP3), `Audio/Music/Local/` (Suno), `.local/u07/` (.blend).
- Nie ruszane: pliki krasnoluda U02 (`Art/Characters/Bodies/Dwarf`, `PF_Body_Dwarf`, `Race_Dwarf`, `Body_Dwarf`) oraz `M_Troll.mat`, `M_Troll_RawAlbedo.mat`.

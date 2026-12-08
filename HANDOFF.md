# Handoff · U06 / VISUAL FIRST: Death Sovereign, środowiska, głos władcy · 08.12.2026

**Agent:** Claude Code (Opus 5.5). **Baza Git:** `a2e3199` (koniec U05). Commit zamykający U06: hash i stan zdalny w GIT_INFO.md w paczce ZIP. **Status:** do odbioru właściciela i GD. Statusy to ocena wykonawcy. Rzeczywiste decyzje właściciela z U06 są w docs/DECISIONS.md (MIX → REVISE, zgoda na Chatterbox). Nic więcej nie zatwierdzono.

## Odbiór
- Raport: `reports/U06/index.html` (karta „U06”). Plansze `media/DS2_BOARD.webp` i `media/ENV_BOARD.webp`, próbki `audio/ORTHAN_REEL_EN.mp3` i `audio/ORTHAN_REEL_PL.mp3`.
- Paczka GD: `exports/review/U06_REVIEW.zip`.

## Wynik
- **Death Sovereign (A):**
  - runda 1: 3 kierunki i MIX B + dzwon A;
  - właściciel: **ART-004 REVISE** (zamknięty hełm-korona, oczy, miecz runiczny, szersze barki, aureola jako efekt; inspiracja Arthas/Lich King przy własnym projekcie);
  - runda 2: A Frozen Death King, B Eternal Undead Emperor, C Dread Sovereign, każdy z postacią, hełmem i key artem; dla A także efekt mocy i test kamery strategicznej;
  - rekomendacja: **A** (`DS2-A-FROZEN_s0`);
  - **model 3D wstrzymany** do zatwierdzenia planszy.
- **Środowiska (C):** 5 koncepcji (brama, sala tronowa, most żałobników, sanktuarium Dzwonu, krypta z kamery strategicznej). ART REVIEW REQUIRED.
- **Dialogi (E):** `art/source/dialogue/DS_orthan_pack_v1.json`, 22 kwestie × EN/PL (intro, prowokacje, fazy walki, zwycięstwo, porażka, władca). Postać: Orthan Bezgłośny, Król Popielnego Dzwonu.
- **Głos:**
  - EN: Qwen3-TTS VoiceDesign (3 kandydatów, wybrany cand0 pomiarem F0) → Base 1.7B, klon dla 22 kwestii;
  - PL: Chatterbox Multilingual z tej samej referencji;
  - FFmpeg: rezonans hełmu, pogłos, -16 LUFS;
  - podobieństwo mówcy do referencji: EN 0,93, PL 0,90;
  - **odsłuch NOT RUN**.
- **Postacie (B):** poprawki modeli **NOT RUN** w U06.
- **Zasoby:** `tools/local_ai/gpu_guard.py` zastępuje brakujący GPU_RESOURCE_MANAGER; wyniki w `reports/U06/data/resources_summary.json`. TTS uruchamiany wyłącznie po `/free` ComfyUI.

## Środowiska narzędzi (poza repo)
- ComfyUI: `C:\AI\ComfyUI_windows_portable`, FLUX Schnell fp8, 127.0.0.1:8188.
- Qwen3-TTS: `%USERPROFILE%\Documents\AI_TOOLS\Qwen3-TTS` (własny venv; modele Base, VoiceDesign, CustomVoice; Apache 2.0). Brak języka polskiego.
- Chatterbox: `%USERPROFILE%\Documents\AI_TOOLS\Chatterbox`:
  - osobny `.venv` (torch 2.8 cu128, chatterbox-tts 0.1.7, truststore);
  - wagi w `hf/` (3,0 GB, MIT);
  - uruchamiać z `HF_HOME=…\Chatterbox\hf HF_HUB_OFFLINE=1`.
  - Pobieranie z Hugging Face wymaga `truststore` (antywirus podmienia certyfikat TLS). Weryfikacji SSL nie wyłączam.
- Polecenia:
  - `"$QWEN/.venv/Scripts/python.exe" tools/local_ai/u06_tts_qwen.py design 3 | clone <ref.wav>`;
  - `"$CB/.venv/Scripts/python.exe" -I tools/local_ai/u06_tts_chatterbox.py <ref.wav> [ID…]`;
  - `"$CB/.venv/Scripts/python.exe" -I tools/local_ai/u06_audio_post.py <ref.wav> <ve.pt>`.

## Zmienione pliki
- Narzędzia: `tools/local_ai/gpu_guard.py`, `u06_factory.py`, `u06_clean.py`, `u06_mix_bells.py`, `u06_ds2.py`, `u06_tts_qwen.py`, `u06_tts_chatterbox.py`, `u06_audio_post.py`, `u06_report.py`.
- Dane: `art/source/dialogue/DS_orthan_pack_v1.json`, `art/manifest.json` (U06-DS-CONCEPTS, U06-ENV-CONCEPTS, U06-DLG-DS-ORTHAN, U06-VO-DS-ORTHAN).
- Dokumentacja: DECISIONS, ART, BACKLOG, CHANGELOG, HANDOFF, `.gitignore`.
- Raport `reports/U06/*`: media webp, audio mp3, data.
- Unity: bez zmian w U06.

## Testy (rzeczywiste, 08.12.2026)
- `tools/test-unity.ps1`: edytor, kompilacja i konsola (0 błędów) PASS; **EditMode 68/68 PASS**; **PlayMode 5/5 PASS** (Unity bez zmian, test regresji).
- TTS: 3 + 22 + 22 pliki wygenerowane, metryki w `reports/U06/data/voice_metrics.json`.
- NOT RUN:
  - odsłuch człowieka i ASR;
  - poprawki postaci;
  - scena środowiska w Unity;
  - niezależny review.
- BLOCKED: model 3D Death Sovereign (decyzja właściciela) i animacje (Quaternius).

## Znane problemy
- FLUX Schnell przy inpaintingu wpisuje w maskę nowy tekst, więc pseudo-podpisy przycinam. Część renderów ma znaki wodne z danych treningowych; takich ujęć nie wybieram.
- Wariant A ma metalową, czaszkopodobną zasłonę twarzy. Właściciel kazał usunąć „odsłoniętą czaszkę”, więc trzeba ocenić, czy zasłona jest dopuszczalna. C ma pazurzaste sabatony.
- W PL kilka kwestii ma wyższy ton (F0 > 110 Hz: AMBIENT_01, PHASE_02, TAUNT_01, TAUNT_03, VICTORY_03). Wymaga odsłuchu.
- Zbliżenia hełmów to crop + img2img, a nie nowe projekty; detal jest ograniczony rozdzielczością źródła.
- Z U05 pozostaje: walka w wyprawie jako pauza, UI IMGUI (TECHNICAL PLACEHOLDER).

## Następne kroki
1. Wybory z raportu: DS2-VARIANT, ENV-U06, VOICE-ORTHAN, CHARACTER-FIX. Zapis do DECISIONS.
2. Po wyborze DS2: referencja produkcyjna przód/bok/tył (`character-sheet-pipeline`), potem model 3D (TRELLIS.2 lokalnie + Blender) i osobna akceptacja modelu.
3. Po odsłuchu: import głosu do Unity (dane dialogów + AudioClip + wyzwalacze); wybrane środowisko do sceny; poprawka dłoni ogra i głowy orka.

## Lokalne (poza Git)
- `reports/U06/concepts/` (PNG FLUX, ok. 160 plików) i `reports/U06/audio/raw/` (WAV i kandydaci głosu).
- Nie ruszane, czekają na decyzję właściciela:
  - pliki krasnoluda U02 (`Art/Characters/Bodies/Dwarf`, `PF_Body_Dwarf`, `Race_Dwarf`, `Body_Dwarf`);
  - `M_Troll.mat` i `M_Troll_RawAlbedo.mat`.

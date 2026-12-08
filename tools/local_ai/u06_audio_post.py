"""U06 · post-processing and measurements for the Death Sovereign voice lines (run with the Chatterbox venv: librosa,
pyloudnorm and Chatterbox's VoiceEncoder are there).

1. ffmpeg chain from the pack's post_fx: low shelf +3 dB @120 Hz, low-pass 9 kHz, short metallic echo (helm), hall tail,
   then EBU R128 loudness to -16 LUFS; 48 kHz mono MP3 192k into reports/U06/audio/ (committed), WAV stays in raw/.
2. Measurements per line: duration, peak, integrated LUFS, median F0, and speaker similarity (cosine of VoiceEncoder
   embeddings) to the reference voice, so EN/PL identity consistency is a number, not a claim. Nobody has listened here:
   the human listening check stays REQUIRED.
"""
import json
import subprocess
import sys
from pathlib import Path

import librosa
import numpy as np
import pyloudnorm as pyln
from chatterbox.models.voice_encoder import VoiceEncoder
from safetensors.torch import load_file  # noqa: F401  (chatterbox dependency check)
import torch

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / 'reports/U06/audio/raw'
OUT = ROOT / 'reports/U06/audio'
FX = ('equalizer=f=120:t=h:w=200:g=3,lowpass=f=9000,aecho=0.8:0.6:40|60:0.25|0.18,'
      'aecho=0.8:0.5:180|340:0.18|0.10,loudnorm=I=-16:TP=-1.5:LRA=11')


def ve_model(ckpt):
    ve = VoiceEncoder()
    ve.load_state_dict(torch.load(ckpt, map_location='cpu', weights_only=True))
    return ve.eval()


def main(ref, ckpt):
    ve = ve_model(ckpt)
    emb = lambda y: (lambda e: e / np.linalg.norm(e))(ve.embeds_from_wavs([y], sample_rate=16000).mean(0))
    ref16, _ = librosa.load(ref, sr=16000)
    r = emb(ref16)
    rows = []
    for wav in sorted(RAW.glob('DS_*_*.wav')):
        mp3 = OUT / (wav.stem + '.mp3')
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', str(wav), '-af', FX, '-ar', '48000', '-ac', '1',
                        '-b:a', '192k', str(mp3)], check=True)
        y, sr = librosa.load(wav, sr=None)
        y16 = librosa.resample(y, orig_sr=sr, target_sr=16000)
        f0, _, _ = librosa.pyin(librosa.resample(y, orig_sr=sr, target_sr=22050), fmin=50, fmax=300, sr=22050)
        f0 = f0[~np.isnan(f0)]
        yp, spr = librosa.load(mp3, sr=None)
        rows.append(dict(id=wav.stem, lang=wav.stem[-2:], dur_s=round(len(y) / sr, 2), raw_lufs=round(pyln.Meter(sr).integrated_loudness(y), 1),
                         out_lufs=round(pyln.Meter(spr).integrated_loudness(yp), 1), out_peak_db=round(20 * np.log10(np.abs(yp).max() + 1e-9), 1),
                         f0_median_hz=round(float(np.median(f0)), 0) if len(f0) else None,
                         speaker_sim=round(float(emb(y16) @ r), 3), mp3=mp3.name, mp3_kb=round(mp3.stat().st_size / 1024)))
        print(rows[-1], flush=True)
    (ROOT / 'reports/U06/data/voice_metrics.json').write_text(json.dumps(rows, indent=1), encoding='utf-8')
    for lang in ('EN', 'PL'):
        s = [x['speaker_sim'] for x in rows if x['lang'] == lang]
        print(lang, 'speaker_sim mean %.3f min %.3f' % (np.mean(s), np.min(s)))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])

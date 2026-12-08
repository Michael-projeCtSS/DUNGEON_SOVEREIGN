"""U06 · English voice of the Death Sovereign with the owner's local Qwen3-TTS (run with that tool's own venv).

design : VoiceDesign 1.7B creates N candidate voices from the written voice direction, all speaking the same reference line.
clone  : Base 1.7B clones the chosen reference (ICL with its transcript) for every EN line, so the identity stays one voice.
Only one model is loaded per process; ComfyUI must have freed its VRAM first (no TTS beside image or 3D generation).

QWEN=%USERPROFILE%/Documents/AI_TOOLS/Qwen3-TTS
$QWEN/.venv/Scripts/python.exe tools/local_ai/u06_tts_qwen.py design 3
$QWEN/.venv/Scripts/python.exe tools/local_ai/u06_tts_qwen.py clone <ref.wav>
"""
import json
import os
import sys
import time
from pathlib import Path

import numpy as np
import soundfile as sf
import torch
from qwen_tts.inference.qwen3_tts_model import Qwen3TTSModel

ROOT = Path(__file__).resolve().parents[2]
QWEN = Path(os.environ['USERPROFILE']) / 'Documents/AI_TOOLS/Qwen3-TTS'
PACK = json.loads((ROOT / 'art/source/dialogue/DS_orthan_pack_v1.json').read_text(encoding='utf-8'))
RAW = ROOT / 'reports/U06/audio/raw'
LOG = ROOT / 'reports/U06/data/tts_log.jsonl'
REF_ID = 'DS_INTRO_01'
INSTRUCT = ('A very deep, slow, cold bass-baritone male voice of an ancient undead king. Quiet, absolute authority, never '
            'shouting. Measured pauses between phrases, crisp consonants, a dark and weary tone, majestic and ominous, '
            'slightly hollow as if speaking from inside a great iron helm.')


def line(lid):
    return next(l for l in PACK['lines'] if l['id'] == lid)


def log(**kw):
    LOG.parent.mkdir(parents=True, exist_ok=True)
    kw['vram_peak_gb'] = round(torch.cuda.max_memory_allocated() / 2**30, 2)
    with LOG.open('a', encoding='utf-8') as f:
        f.write(json.dumps(kw, ensure_ascii=False) + '\n')


def load(name):
    t = time.time()
    m = Qwen3TTSModel.from_pretrained(str(QWEN / 'models' / name), device_map='cuda:0', dtype=torch.bfloat16)
    print(name, 'loaded in', round(time.time() - t, 1), 's', flush=True)
    return m


def design(n):
    m = load('VoiceDesign')
    RAW.mkdir(parents=True, exist_ok=True)
    text = line(REF_ID)['en']
    for k in range(n):
        torch.manual_seed(6060 + k)
        t = time.time()
        wavs, sr = m.generate_voice_design(text=text, instruct=INSTRUCT, language='English', non_streaming_mode=True,
                                           do_sample=True, temperature=0.8, top_p=0.9)
        out = RAW / f'orthan_voice_cand{k}.wav'
        sf.write(out, np.asarray(wavs[0]), sr)
        dur = len(wavs[0]) / sr
        print(out.name, round(dur, 1), 's audio in', round(time.time() - t, 1), 's', flush=True)
        log(stage='design', file=out.name, seed=6060 + k, audio_s=round(dur, 2), gen_s=round(time.time() - t, 2), instruct=INSTRUCT)


def clone(ref):
    m = load('Base')
    prompt = m.create_voice_clone_prompt(ref_audio=str(ref), ref_text=line(REF_ID)['en'], x_vector_only_mode=False)
    for l in PACK['lines']:
        t = time.time()
        torch.manual_seed(7070)
        wavs, sr = m.generate_voice_clone(text=l['en'], language='English', voice_clone_prompt=prompt, non_streaming_mode=True)
        out = RAW / f"{l['id']}_EN.wav"
        sf.write(out, np.asarray(wavs[0]), sr)
        dur = len(wavs[0]) / sr
        print(out.name, round(dur, 1), 's audio in', round(time.time() - t, 1), 's', flush=True)
        log(stage='clone_en', file=out.name, ref=Path(ref).name, audio_s=round(dur, 2), gen_s=round(time.time() - t, 2))


if __name__ == '__main__':
    torch.cuda.reset_peak_memory_stats()
    if sys.argv[1] == 'design':
        design(int(sys.argv[2]) if len(sys.argv) > 2 else 3)
    else:
        clone(sys.argv[2])

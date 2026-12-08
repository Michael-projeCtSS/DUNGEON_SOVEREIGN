"""U06 · Polish voice of the Death Sovereign with Chatterbox Multilingual (local, MIT; run with its own venv).

The speaker reference is the same Qwen VoiceDesign clip that the English lines are cloned from, so PL and EN share one
voice identity. Cross-language reference: cfg_weight is lowered (0.3) to limit English accent transfer, as the Chatterbox
README advises; exaggeration 0.4 keeps the delivery calm. Weights load from the local cache only (HF_HUB_OFFLINE).
Chatterbox embeds an inaudible Perth watermark in every output (left in place; it marks the audio as AI-generated).

CB=%USERPROFILE%/Documents/AI_TOOLS/Chatterbox
HF_HOME=$CB/hf HF_HUB_OFFLINE=1 $CB/.venv/Scripts/python.exe -I tools/local_ai/u06_tts_chatterbox.py <ref.wav>
"""
import json
import os
import sys
import time
from pathlib import Path

import truststore
truststore.inject_into_ssl()
import soundfile as sf
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

ROOT = Path(__file__).resolve().parents[2]
PACK = json.loads((ROOT / 'art/source/dialogue/DS_orthan_pack_v1.json').read_text(encoding='utf-8'))
RAW = ROOT / 'reports/U06/audio/raw'
LOG = ROOT / 'reports/U06/data/tts_log.jsonl'
PARAMS = dict(exaggeration=0.4, cfg_weight=0.3, temperature=0.7)

if __name__ == '__main__':
    ref = sys.argv[1]
    torch.cuda.reset_peak_memory_stats()
    t = time.time()
    tts = ChatterboxMultilingualTTS.from_pretrained(device='cuda')
    print('Chatterbox loaded in', round(time.time() - t, 1), 's', flush=True)
    tts.prepare_conditionals(ref, exaggeration=PARAMS['exaggeration'])
    only = set(sys.argv[2:])
    for l in PACK['lines']:
        if only and l['id'] not in only:
            continue
        t = time.time()
        torch.manual_seed(8080)
        wav = tts.generate(l['pl'], language_id='pl', **PARAMS)
        out = RAW / f"{l['id']}_PL.wav"
        sf.write(out, wav.squeeze(0).numpy(), tts.sr)
        dur = wav.shape[-1] / tts.sr
        print(out.name, round(dur, 1), 's audio in', round(time.time() - t, 1), 's', flush=True)
        with LOG.open('a', encoding='utf-8') as f:
            f.write(json.dumps(dict(stage='chatterbox_pl', file=out.name, ref=Path(ref).name, audio_s=round(dur, 2),
                                    gen_s=round(time.time() - t, 2), params=PARAMS,
                                    vram_peak_gb=round(torch.cuda.max_memory_allocated() / 2**30, 2)), ensure_ascii=False) + '\n')

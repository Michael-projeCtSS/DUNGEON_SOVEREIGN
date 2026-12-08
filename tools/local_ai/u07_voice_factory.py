"""U07G · Voice Factory for the Death Sovereign: three designed identities, five emotional sample types, EN and PL.

The owner rejected the U06 voice as "too ordinary, monotone and boring" (VOICE-ORTHAN: REVISE PL AND EN). Changes:
  * three distinct identities (A Frozen Monarch, B Ancient Death Emperor, C Dread Sovereign), each one written description;
  * the emotion is designed into the reference itself: VoiceDesign gets the identity description PLUS an emotion clause,
    so every sample type has its own expressive reference, while the identity text stays the same (similarity is
    measured afterwards against the calm reference, not assumed);
  * PL is Chatterbox Multilingual conditioned on the EN reference of the same emotion, with exaggeration per type.
No mass dubbing: only the 5 sample lines per voice until the owner approves a voice.

Stages (one model per process, each one inside gpu_guard.heavy_job; never two heavy jobs at once):
  QWEN venv : python -I tools/local_ai/u07_voice_factory.py design [A B C]
  CB venv   : HF_HOME=$CB/hf HF_HUB_OFFLINE=1 python -I tools/local_ai/u07_voice_factory.py pl [A B C]
Outputs: reports/U07/audio/raw/<voice>/ (git-ignored masters) and reports/U07/data/voice_log.jsonl (provenance).
"""
import json
import os
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/local_ai'))
os.environ.setdefault('DS_SPRINT', 'U07')
import gpu_guard  # noqa: E402

PACK = json.loads((ROOT / 'art/source/dialogue/DS_orthan_pack_v2.json').read_text(encoding='utf-8'))
RAW = ROOT / 'reports/U07/audio/raw'
LOG = ROOT / 'reports/U07/data/voice_log.jsonl'

VOICES = {
    'A': dict(name='Frozen Monarch', name_pl='Zamarznięty Monarcha',
              identity='A deep, cold, crystalline male baritone of an ancient frozen king. Slow and regal, every word carved from ice, '
                       'a breath of frost on the consonants. Quiet menace that suddenly hardens; the pitch falls on threats and rises '
                       'with controlled fury, never flat. Spoken in a vast cold stone hall.'),
    'B': dict(name='Ancient Death Emperor', name_pl='Pradawny Cesarz Śmierci',
              identity='An extremely deep, resonant, ancient male bass, gravelly and aged by many centuries, with the weight of an '
                       'emperor. Slow, deliberate and sonorous like a cathedral, with long dramatic pauses. Theatrical and commanding, '
                       'with a wide dynamic range from a low murmur to a booming proclamation.'),
    'C': dict(name='Dread Sovereign', name_pl='Władca Grozy',
              identity='A dark, menacing male bass-baritone with a rough, metallic, gritty edge, as if speaking through a closed iron '
                       'helm. Intimidating and predatory; clipped consonants, controlled aggression, sudden bursts of fury and a cruel, '
                       'quiet calm in between. Strongly expressive, never monotone.'),
}

TYPES = {
    'calm':   dict(line='DS2_INTRO_01', seeds=3, exaggeration=0.35, cfg=0.30,
                   emotion='Calm, cold and contemplative; slow, with long pauses and a sense of ancient patience.'),
    'threat': dict(line='DS2_THREAT_01', seeds=2, exaggeration=0.50, cfg=0.30,
                   emotion='Quietly threatening, low and intimate, a slow sinister menace that tightens on the last words.'),
    'combat': dict(line='DS2_THREAT_04', seeds=2, exaggeration=0.65, cfg=0.35,
                   emotion='Battle begins: forceful, commanding and rising, controlled aggression, energetic.'),
    'anger':  dict(line='DS2_PHASE_04', seeds=2, exaggeration=0.85, cfg=0.40,
                   emotion='Furious, intense rage that builds steadily to a powerful shout on the final words, still perfectly clear.'),
    'power':  dict(line='DS2_ABIL_04', seeds=2, exaggeration=0.75, cfg=0.35,
                   emotion='Overwhelming power and majesty, booming, slow and enormous, as if releasing ancient magic.'),
}


def line(lid):
    return next(l for l in PACK['lines'] if l['id'] == lid)


def log(**kw):
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open('a', encoding='utf-8') as f:
        f.write(json.dumps(kw, ensure_ascii=False) + '\n')


def design(voices):
    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts.inference.qwen3_tts_model import Qwen3TTSModel
    qwen = Path(os.environ['USERPROFILE']) / 'Documents/AI_TOOLS/Qwen3-TTS/models/VoiceDesign'
    with gpu_guard.heavy_job('qwen3_tts', 'u07_voice_design', min_commit_gb=4.0, min_vram_gb=5.0,
                             meta=dict(model='Qwen3-TTS VoiceDesign 1.7B', voices=voices)) as job:
        torch.cuda.reset_peak_memory_stats()
        m = Qwen3TTSModel.from_pretrained(str(qwen), device_map='cuda:0', dtype=torch.bfloat16)
        n = 0
        for v in voices:
            (RAW / v).mkdir(parents=True, exist_ok=True)
            for typ, spec in TYPES.items():
                instruct = VOICES[v]['identity'] + ' ' + spec['emotion']
                text = line(spec['line'])['en']
                for k in range(spec['seeds']):
                    out = RAW / v / f'{v}_{typ}_EN_s{k}.wav'
                    if out.exists():                                  # resume without redoing finished takes
                        continue
                    seed = 7100 + ord(v) * 100 + list(TYPES).index(typ) * 10 + k
                    torch.manual_seed(seed)
                    t = time.time()
                    wavs, sr = m.generate_voice_design(text=text, instruct=instruct, language='English', non_streaming_mode=True,
                                                       do_sample=True, temperature=0.85, top_p=0.92)
                    sf.write(out, np.asarray(wavs[0]), sr)
                    n += 1
                    log(stage='design_en', voice=v, type=typ, file=str(out.relative_to(ROOT)).replace('\\', '/'), line_id=spec['line'],
                        text=text, instruct=instruct, seed=seed, temperature=0.85, top_p=0.92, model='Qwen3-TTS-12Hz-1.7B-VoiceDesign',
                        audio_s=round(len(wavs[0]) / sr, 2), gen_s=round(time.time() - t, 2),
                        vram_peak_gb=round(torch.cuda.max_memory_allocated() / 2**30, 2))
                    print(out.name, round(len(wavs[0]) / sr, 1), 's', round(time.time() - t, 1), 's gen', flush=True)
        job['meta']['clips'] = n


def pl(voices):
    import truststore
    truststore.inject_into_ssl()
    import soundfile as sf
    import torch
    from chatterbox.mtl_tts import ChatterboxMultilingualTTS
    pick = json.loads((ROOT / 'reports/U07/data/voice_picks.json').read_text(encoding='utf-8'))
    with gpu_guard.heavy_job('chatterbox', 'u07_voice_pl', min_commit_gb=4.0, min_vram_gb=4.0,
                             meta=dict(model='Chatterbox Multilingual 0.1.7', voices=voices)) as job:
        torch.cuda.reset_peak_memory_stats()
        tts = ChatterboxMultilingualTTS.from_pretrained(device='cuda')
        n = 0
        for v in voices:
            for typ, spec in TYPES.items():
                ref = ROOT / pick[v][typ]['en']
                tts.prepare_conditionals(str(ref), exaggeration=spec['exaggeration'])
                text = line(spec['line'])['pl']
                for k in range(2):
                    out = RAW / v / f'{v}_{typ}_PL_s{k}.wav'
                    if out.exists():
                        continue
                    seed = 9100 + ord(v) * 100 + list(TYPES).index(typ) * 10 + k
                    torch.manual_seed(seed)
                    t = time.time()
                    params = dict(exaggeration=spec['exaggeration'], cfg_weight=spec['cfg'], temperature=0.75)
                    wav = tts.generate(text, language_id='pl', **params)
                    sf.write(out, wav.squeeze(0).numpy(), tts.sr)
                    n += 1
                    log(stage='chatterbox_pl', voice=v, type=typ, file=str(out.relative_to(ROOT)).replace('\\', '/'), line_id=spec['line'],
                        text=text, ref=str(ref.relative_to(ROOT)).replace('\\', '/'), seed=seed, params=params,
                        model='Chatterbox Multilingual 0.1.7 (Perth watermark)', audio_s=round(wav.shape[-1] / tts.sr, 2),
                        gen_s=round(time.time() - t, 2), vram_peak_gb=round(torch.cuda.max_memory_allocated() / 2**30, 2))
                    print(out.name, round(wav.shape[-1] / tts.sr, 1), 's', round(time.time() - t, 1), 's gen', flush=True)
        job['meta']['clips'] = n


if __name__ == '__main__':
    stage, vs = sys.argv[1], (sys.argv[2:] or list(VOICES))
    {'design': design, 'pl': pl}[stage](vs)

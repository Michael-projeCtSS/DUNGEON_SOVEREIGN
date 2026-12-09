"""U08J · Death Sovereign dubbing: all 80 lines of art/source/dialogue/DS_orthan_pack_v2.json, EN and PL, voice B
(owner decision VOICE-DEATH-SOVEREIGN: B; A is the alternative profile, C archived).

Consistency: every line is CLONED from a fixed voice-B master of the matching mode (not re-designed per line, which drifts):
  EN : Qwen3-TTS Base 1.7B voice clone (ref audio + ref text), QWEN venv
  PL : Chatterbox Multilingual conditioned on the same EN master, CB venv
Reference per line: calm -> B calm; calm lines whose emotion is menace/threat -> B threat; power -> B power;
combat -> B combat, including the furious lines: the U07 B_anger take ran away upwards (F0 median 262 Hz), so anger is
anchored on the combat master and every EN take is measured: a take whose F0 median exceeds MAX_F0 is regenerated with
the next seed (up to 3 seeds); the best take is kept and the result is logged, never hidden.
Post (CB venv, CPU): DRY master + GAMEPLAY / CINEMATIC / POWER versions with tools/local_ai/u07_voice_post.build.

  QWEN: $Q/.venv/Scripts/python.exe -I tools/local_ai/u08_ds_dub.py en
  CB  : HF_HOME=$CB/hf HF_HUB_OFFLINE=1 $CB/.venv/Scripts/python.exe -I tools/local_ai/u08_ds_dub.py pl|post|metrics
Masters: reports/U08/audio/raw/DS_B (git-ignored), log: reports/U08/data/voice_log.jsonl, metrics: reports/U08/data/ds_dub_metrics.json.
Numbers describe signals; nobody listened here. The owner judges by ear.
"""
import json
import os
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/local_ai'))
os.environ.setdefault('DS_SPRINT', 'U08')
import gpu_guard  # noqa: E402

PACK = json.loads((ROOT / 'art/source/dialogue/DS_orthan_pack_v2.json').read_text(encoding='utf-8'))
PICKS = json.loads((ROOT / 'reports/U07/data/voice_picks.json').read_text(encoding='utf-8'))['B']
U07PACK = {l['id']: l for l in PACK['lines']}
REF_LINE = {'calm': 'DS2_INTRO_01', 'threat': 'DS2_THREAT_01', 'combat': 'DS2_THREAT_04', 'power': 'DS2_ABIL_04'}
RAW = ROOT / 'reports/U08/audio/raw/DS_B'
POST = ROOT / 'reports/U08/audio/post/DS_B'
LOG = ROOT / 'reports/U08/data/voice_log.jsonl'
MAX_F0 = 165.0
THREAT_WORDS = ('menac', 'threat', 'sinister', 'cruel', 'mock', 'contempt')


def ref_type(l):
    if l['mode'] == 'calm' and any(w in l.get('emotion', '').lower() for w in THREAT_WORDS):
        return 'threat'
    return l['mode']


def log(**kw):
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open('a', encoding='utf-8') as f:
        f.write(json.dumps(kw, ensure_ascii=False) + '\n')


def f0_median(path):
    import librosa
    import numpy as np
    y, sr = librosa.load(str(path), sr=22050)
    f0, _, _ = librosa.pyin(y, fmin=45, fmax=320, sr=sr)
    f = f0[~np.isnan(f0)]
    return float(np.median(f)) if len(f) else None


def en():
    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts.inference.qwen3_tts_model import Qwen3TTSModel
    base = Path(os.environ['USERPROFILE']) / 'Documents/AI_TOOLS/Qwen3-TTS/models/Base'
    RAW.mkdir(parents=True, exist_ok=True)
    with gpu_guard.heavy_job('qwen3_tts', 'u08_ds_dub_en', min_commit_gb=4.0, min_vram_gb=5.0,
                             meta=dict(model='Qwen3-TTS Base 1.7B voice clone', voice='B', lines=len(PACK['lines']))) as job:
        m = Qwen3TTSModel.from_pretrained(str(base), device_map='cuda:0', dtype=torch.bfloat16)
        n = 0
        for i, l in enumerate(PACK['lines']):
            out = RAW / f"{l['id']}_EN.wav"
            if out.exists():
                continue
            rt = ref_type(l)
            ref = ROOT / PICKS[rt]['en']
            ref_text = U07PACK[REF_LINE[rt]]['en']
            best = None
            # DUB_TRIES (redo pass): more seeds for any line whose take ran over MAX_F0
            for k in range(int(os.environ.get('DUB_TRIES', 0)) or (3 if rt == 'combat' else 1)):
                seed = 20800 + i * 10 + k
                torch.manual_seed(seed)
                t = time.time()
                wavs, sr = m.generate_voice_clone(text=l['en'], language='English', ref_audio=str(ref), ref_text=ref_text,
                                                  non_streaming_mode=True, do_sample=True, temperature=0.8, top_p=0.9)
                tmp = RAW / f"{l['id']}_EN_s{k}.wav"
                sf.write(tmp, np.asarray(wavs[0]), sr)
                f0 = f0_median(tmp)
                take = dict(seed=seed, f0=f0, file=tmp, audio_s=round(len(wavs[0]) / sr, 2), gen_s=round(time.time() - t, 2))
                if best is None or (f0 or 999) < (best['f0'] or 999):
                    best = take
                if f0 is not None and f0 <= MAX_F0:
                    break
            for p in RAW.glob(f"{l['id']}_EN_s*.wav"):
                if p != best['file']:
                    p.unlink()
            best['file'].rename(out)
            n += 1
            log(stage='u08_dub_en', voice='B', line_id=l['id'], mode=l['mode'], ref_type=rt, ref=PICKS[rt]['en'], text=l['en'],
                seed=best['seed'], f0_median_hz=round(best['f0'], 1) if best['f0'] else None, f0_ok=bool(best['f0'] and best['f0'] <= MAX_F0),
                audio_s=best['audio_s'], gen_s=best['gen_s'], model='Qwen3-TTS-12Hz-1.7B-Base (clone)',
                file=str(out.relative_to(ROOT)).replace('\\', '/'))
            print(l['id'], rt, best['audio_s'], 's', 'F0', round(best['f0'] or 0), flush=True)
        job['meta']['clips'] = n


def pl():
    import truststore
    truststore.inject_into_ssl()
    import soundfile as sf
    import torch
    from chatterbox.mtl_tts import ChatterboxMultilingualTTS
    EX = {'calm': (0.35, 0.30), 'threat': (0.5, 0.30), 'combat': (0.6, 0.35), 'power': (0.7, 0.35)}
    with gpu_guard.heavy_job('chatterbox', 'u08_ds_dub_pl', min_commit_gb=4.0, min_vram_gb=4.0,
                             meta=dict(model='Chatterbox Multilingual', voice='B', lines=len(PACK['lines']))) as job:
        tts = ChatterboxMultilingualTTS.from_pretrained(device='cuda')
        n, cur = 0, None
        for i, l in enumerate(sorted(PACK['lines'], key=ref_type)):
            out = RAW / f"{l['id']}_PL.wav"
            if out.exists():
                continue
            rt = ref_type(l)
            ex, cfg = EX[rt]
            if cur != rt:
                tts.prepare_conditionals(str(ROOT / PICKS[rt]['en']), exaggeration=ex)
                cur = rt
            best = None
            for k in range(int(os.environ.get('DUB_TRIES', 0)) or 1):
                seed = 30800 + PACK['lines'].index(l) + 1000 * k
                torch.manual_seed(seed)
                t = time.time()
                wav = tts.generate(l['pl'], language_id='pl', exaggeration=ex, cfg_weight=cfg, temperature=0.75)
                sf.write(out, wav.squeeze(0).numpy(), tts.sr)
                f0 = f0_median(out)
                if best is None or (f0 or 999) < (best[1] or 999):
                    best = (wav, f0, seed)
                if f0 is not None and f0 <= MAX_F0:
                    break
            wav, f0, seed = best
            sf.write(out, wav.squeeze(0).numpy(), tts.sr)
            n += 1
            log(stage='u08_dub_pl', voice='B', line_id=l['id'], ref_type=rt, ref=PICKS[rt]['en'], text=l['pl'], seed=seed,
                params=dict(exaggeration=ex, cfg_weight=cfg, temperature=0.75), model='Chatterbox Multilingual (Perth watermark)',
                audio_s=round(wav.shape[-1] / tts.sr, 2), gen_s=round(time.time() - t, 2), file=str(out.relative_to(ROOT)).replace('\\', '/'))
            print(l['id'], 'PL', round(wav.shape[-1] / tts.sr, 1), 's', flush=True)
        job['meta']['clips'] = n


def post():
    import subprocess
    import soundfile as sf
    import u07_voice_post as vp
    for l in PACK['lines']:
        for lang in ('EN', 'PL'):
            src = RAW / f"{l['id']}_{lang}.wav"
            if not src.exists():
                continue
            for ver in ('DRY', 'GAMEPLAY', 'CINEMATIC', 'POWER'):
                out = POST / ver / f"{l['id']}_{lang}_{ver}.mp3"
                if out.exists():
                    continue
                out.parent.mkdir(parents=True, exist_ok=True)
                wav = RAW / 'post' / f'{out.stem}.wav'
                wav.parent.mkdir(parents=True, exist_ok=True)
                sf.write(wav, vp.build(src, ver), vp.SR, subtype='PCM_24')
                subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(wav), '-c:a', 'libmp3lame', '-b:a', '160k', str(out)], check=True)
        print(l['id'], flush=True)


def metrics():
    import u07_voice_post as vp
    anchor = vp.emb(ROOT / PICKS['calm']['en'])
    rows = []
    for l in PACK['lines']:
        for lang in ('EN', 'PL'):
            f = RAW / f"{l['id']}_{lang}.wav"
            if f.exists():
                r = dict(line_id=l['id'], lang=lang, mode=l['mode'], ref_type=ref_type(l), **vp.measure(f))
                r['similarity_to_B_calm'] = round(float(vp.emb(f) @ anchor), 3)
                rows.append(r)
    import statistics as st
    summ = {}
    for lang in ('EN', 'PL'):
        rr = [r for r in rows if r['lang'] == lang]
        if rr:
            summ[lang] = dict(lines=len(rr), similarity_mean=round(st.mean(r['similarity_to_B_calm'] for r in rr), 3),
                              similarity_min=round(min(r['similarity_to_B_calm'] for r in rr), 3),
                              f0_median_of_medians=round(st.median(r['f0_median_hz'] for r in rr if r['f0_median_hz']), 1),
                              f0_over_limit=[r['line_id'] for r in rr if (r['f0_median_hz'] or 0) > MAX_F0],
                              audio_minutes=round(sum(r['duration_s'] for r in rr) / 60, 2))
    out = ROOT / 'reports/U08/data/ds_dub_metrics.json'
    out.write_text(json.dumps(dict(voice='B', max_f0_hz=MAX_F0, summary=summ, rows=rows, note='Pomiary sygnału; odsłuch właściciela NOT RUN.'),
                              ensure_ascii=False, indent=1), encoding='utf-8')
    print(json.dumps(summ, ensure_ascii=False, indent=1))


if __name__ == '__main__':
    {'en': en, 'pl': pl, 'post': post, 'metrics': metrics}[sys.argv[1]]()

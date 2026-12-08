"""U07G · pick takes by measurement, then build the four post versions of every sample (CPU only, Chatterbox venv).

select  : per voice, the calm take most typical of the identity (highest mean speaker similarity to all of the voice's
          takes) becomes the anchor; for every other type the take closest to the anchor wins (expressiveness breaks ties).
          Writes reports/U07/data/voice_picks.json (the PL stage reads it).
plselect: picks the PL take closest to the voice's EN anchor.
post    : DRY, GAMEPLAY, CINEMATIC and POWER ACTIVE versions of every picked EN/PL take, masters left untouched:
          EQ, formant lowering without pitch change (two rubberband passes), octave-down layer, "soul" layer (high,
          ghostly, chorused copy), dark convolution reverb (synthetic IR), compression, saturation, de-essing, loudness
          to a per-version target and a sample-peak ceiling of -1.5 dBFS (alimiter; true peak is measured, not limited).
metrics : speaker similarity EN/PL, F0, pitch spread, dynamics and loudness of every output -> voice_metrics.json.
Numbers describe signals; nobody listened here. The owner judges by ear.

CB=%USERPROFILE%/Documents/AI_TOOLS/Chatterbox ; $CB/.venv/Scripts/python.exe -I tools/local_ai/u07_voice_post.py <stage>
"""
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

import librosa
import numpy as np
import pyloudnorm as pyln
import soundfile as sf
import torch
from chatterbox.models.voice_encoder import VoiceEncoder
from scipy.signal import butter, fftconvolve, sosfilt

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / 'reports/U07/audio/raw'
POST = ROOT / 'reports/U07/audio/post'
DATA = ROOT / 'reports/U07/data'
VE = next((Path(os.environ['USERPROFILE']) / 'Documents/AI_TOOLS/Chatterbox/hf').rglob('ve.pt'))
TYPES = ['calm', 'threat', 'combat', 'anger', 'power']
SR = 48000

VERSIONS = {
    'DRY':       dict(formant=1.00, octave_db=None, soul_db=None, rt60=None, wet_db=None, ratio=1.8, drive=0.0, lufs=-16.0),
    'GAMEPLAY':  dict(formant=0.95, octave_db=-16, soul_db=None, rt60=1.0, wet_db=-15, ratio=3.0, drive=0.0, lufs=-16.0),
    'CINEMATIC': dict(formant=0.92, octave_db=-12, soul_db=-21, rt60=3.0, wet_db=-10, ratio=2.2, drive=0.6, lufs=-18.0),
    'POWER':     dict(formant=0.90, octave_db=-8, soul_db=-15, rt60=3.8, wet_db=-8, ratio=4.0, drive=1.6, lufs=-15.0),
}


# ------------------------------------------------------------------ measurement
_ve = None


def emb(path):
    global _ve
    if _ve is None:
        _ve = VoiceEncoder()
        _ve.load_state_dict(torch.load(VE, map_location='cpu', weights_only=True))
        _ve.eval()
    y, _ = librosa.load(str(path), sr=16000)
    e = _ve.embeds_from_wavs([y], sample_rate=16000).mean(0)
    return e / np.linalg.norm(e)


def measure(path):
    y, sr = librosa.load(str(path), sr=22050)
    f0, voiced, _ = librosa.pyin(y, fmin=45, fmax=320, sr=sr)
    f = f0[~np.isnan(f0)]
    rms = librosa.feature.rms(y=y)[0]
    db = 20 * np.log10(np.maximum(rms, 1e-6))
    loud = db > db.max() - 40
    yy, s2 = sf.read(str(path))
    lufs = pyln.Meter(s2).integrated_loudness(yy if yy.ndim == 1 else yy.mean(1))
    return dict(duration_s=round(len(y) / sr, 2), f0_median_hz=round(float(np.median(f)), 1) if len(f) else None,
                pitch_spread_st=round(float(12 * np.log2(np.percentile(f, 90) / np.percentile(f, 10))), 2) if len(f) > 10 else None,
                dynamics_db=round(float(np.percentile(db[loud], 95) - np.percentile(db[loud], 20)), 1),
                voiced_ratio=round(float(np.mean(voiced)), 2), lufs=round(float(lufs), 1),
                peak_dbfs=round(float(20 * np.log10(np.abs(yy).max() + 1e-9)), 2))


def words(text):
    return len(text.split())


def log_rows():
    p = DATA / 'voice_log.jsonl'
    return [json.loads(l) for l in p.read_text(encoding='utf-8').splitlines() if l.strip()]


def select():
    rows = [r for r in log_rows() if r['stage'] == 'design_en']
    picks, report = {}, {}
    for v in sorted({r['voice'] for r in rows}):
        vr = {r['file']: r for r in rows if r['voice'] == v}
        E = {f: emb(ROOT / f) for f in vr}
        M = {f: measure(ROOT / f) for f in vr}
        for f in vr:
            M[f]['words_per_s'] = round(words(vr[f]['text']) / max(0.1, M[f]['duration_s']), 2)
            M[f]['sane'] = 1.0 <= M[f]['words_per_s'] <= 3.6
        calm = [f for f in vr if vr[f]['type'] == 'calm' and M[f]['sane']] or [f for f in vr if vr[f]['type'] == 'calm']
        anchor = max(calm, key=lambda f: np.mean([float(E[f] @ E[g]) for g in vr if g != f]))
        picks[v] = {'calm': dict(en=anchor)}
        for typ in TYPES[1:]:
            c = [f for f in vr if vr[f]['type'] == typ and M[f]['sane']] or [f for f in vr if vr[f]['type'] == typ]
            f0a = M[anchor]['f0_median_hz'] or 100.0

            def drift(f):                                    # semitones above/below the calm anchor, beyond 5 st of headroom
                f0 = M[f]['f0_median_hz'] or f0a
                return max(0.0, abs(12 * np.log2(f0 / f0a)) - 5.0)
            best = max(c, key=lambda f: (float(E[f] @ E[anchor]) - 0.03 * drift(f), M[f]['pitch_spread_st'] or 0))
            picks[v][typ] = dict(en=best)
        for f in vr:
            M[f]['sim_to_anchor'] = round(float(E[f] @ E[anchor]), 3)
            M[f]['picked'] = any(p['en'] == f for p in picks[v].values())
            M[f]['f0_drift_st'] = round(float(12 * np.log2((M[f]['f0_median_hz'] or 100.0) / (M[anchor]['f0_median_hz'] or 100.0))), 1)
        report[v] = M
    (DATA / 'voice_picks.json').write_text(json.dumps(picks, indent=1), encoding='utf-8')
    (DATA / 'voice_select_en.json').write_text(json.dumps(report, indent=1), encoding='utf-8')
    for v, M in report.items():
        for f, m in M.items():
            print(v, Path(f).name, m['duration_s'], m['f0_median_hz'], m['pitch_spread_st'], m['dynamics_db'], m['words_per_s'],
                  m['sim_to_anchor'], '*' if m['picked'] else '')


def plselect():
    picks = json.loads((DATA / 'voice_picks.json').read_text(encoding='utf-8'))
    rows = [r for r in log_rows() if r['stage'] == 'chatterbox_pl']
    report = {}
    for v in picks:
        anchor = emb(ROOT / picks[v]['calm']['en'])
        for typ in TYPES:
            c = [r['file'] for r in rows if r['voice'] == v and r['type'] == typ]
            if not c:
                continue
            sims = {f: round(float(emb(ROOT / f) @ anchor), 3) for f in c}
            M = {f: measure(ROOT / f) for f in c}
            for f in c:
                M[f]['sim_to_en_anchor'] = sims[f]
            ok = [f for f in c if M[f]['duration_s'] > 1.0]
            best = max(ok or c, key=lambda f: sims[f])
            picks[v][typ]['pl'] = best
            report.update(M)
            print(v, typ, {Path(f).name: sims[f] for f in c}, '->', Path(best).name)
    (DATA / 'voice_picks.json').write_text(json.dumps(picks, indent=1), encoding='utf-8')
    (DATA / 'voice_select_pl.json').write_text(json.dumps(report, indent=1), encoding='utf-8')


# ------------------------------------------------------------------ post
def ff(y, *filters):
    with tempfile.TemporaryDirectory() as d:
        a, b = Path(d) / 'a.wav', Path(d) / 'b.wav'
        sf.write(a, y, SR, subtype='FLOAT')
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(a), '-af', ','.join(filters), '-ar', str(SR), str(b)], check=True)
        z, _ = sf.read(b)
    return z if z.ndim == 1 else z.mean(1)


def fit(z, n):
    return z[:n] if len(z) >= n else np.pad(z, (0, n - len(z)))


def db(x):
    return 10 ** (x / 20)


def formant(y, factor):
    if abs(factor - 1) < 1e-3:
        return y
    # pass 1 moves pitch and formants down, pass 2 restores pitch with formants preserved: net = formants * factor
    return fit(ff(ff(y, f'rubberband=pitch={factor}:formant=shifted'), f'rubberband=pitch={1 / factor:.6f}:formant=preserved'), len(y))


def ir(rt60, seed=11):
    rng = np.random.default_rng(seed)
    n = int(SR * (rt60 + 0.05))
    t = np.arange(n) / SR
    noise = rng.standard_normal(n) * np.exp(-6.91 * t / rt60)
    noise = sosfilt(butter(2, 3500, 'low', fs=SR, output='sos'), noise)
    noise[: int(0.03 * SR)] = 0                                          # 30 ms pre-delay
    return noise / np.sqrt(np.sum(noise ** 2))


def build(src, version):
    p = VERSIONS[version]
    y, sr = librosa.load(str(src), sr=SR, mono=True)
    y = sosfilt(butter(2, 70, 'high', fs=SR, output='sos'), y)
    y = ff(y, 'equalizer=f=120:t=q:w=1:g=3', 'equalizer=f=350:t=q:w=1.2:g=-2', 'equalizer=f=3200:t=q:w=1:g=1.5')
    dry = formant(y, p['formant'])
    mix = dry.copy()
    if p['octave_db'] is not None:
        mix += db(p['octave_db']) * fit(ff(dry, 'rubberband=pitch=0.5:formant=preserved', 'lowpass=f=2500'), len(dry))
    if p['soul_db'] is not None:
        soul = fit(ff(dry, 'rubberband=pitch=1.5:formant=preserved', 'highpass=f=1500', 'lowpass=f=7000',
                      'chorus=0.6:0.8:40|55|70:0.4|0.35|0.3:0.25|0.35|0.3:2|2.3|1.7'), len(dry))
        mix += db(p['soul_db']) * fftconvolve(soul, ir(p['rt60'] * 1.3, 5))[: len(dry)]
    if p['rt60']:
        tail = int(SR * p['rt60'] * 0.6)
        mix = np.pad(mix, (0, tail))
        mix = mix + db(p['wet_db']) * fftconvolve(mix, ir(p['rt60']))[: len(mix)]
    if p['drive'] > 0:
        mix = np.tanh(mix * (1 + p['drive'])) / np.tanh(1 + p['drive'])
    mix = ff(mix, f'acompressor=threshold=0.1:ratio={p["ratio"]}:attack=8:release=160:makeup=1', 'deesser=i=0.4:m=0.5:f=0.5')
    loud = pyln.Meter(SR).integrated_loudness(mix)
    mix = mix * db(p['lufs'] - loud)
    mix = ff(mix, 'alimiter=limit=0.8414:level=false:attack=3:release=60')   # -1.5 dBFS ceiling
    return mix.astype(np.float32)


def post():
    picks = json.loads((DATA / 'voice_picks.json').read_text(encoding='utf-8'))
    for v, types in picks.items():
        (POST / v).mkdir(parents=True, exist_ok=True)
        for typ, files in types.items():
            for lang, f in files.items():
                for ver in VERSIONS:
                    stem = f'{v}_{typ}_{lang.upper()}_{ver}'
                    out = POST / v / f'{stem}.mp3'
                    if out.exists():
                        continue
                    wav = RAW / v / 'post' / f'{stem}.wav'
                    wav.parent.mkdir(parents=True, exist_ok=True)
                    sf.write(wav, build(ROOT / f, ver), SR, subtype='PCM_24')
                    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(wav), '-c:a', 'libmp3lame', '-b:a', '192k', str(out)], check=True)
                    print(out.name, flush=True)


def metrics():
    picks = json.loads((DATA / 'voice_picks.json').read_text(encoding='utf-8'))
    out = {}
    for v, types in picks.items():
        anchor = emb(ROOT / types['calm']['en'])
        out[v] = {}
        for typ, files in types.items():
            for lang, f in files.items():
                row = measure(ROOT / f)
                row['sim_to_en_anchor'] = round(float(emb(ROOT / f) @ anchor), 3)
                row['master'] = f
                for ver in VERSIONS:
                    p = RAW / v / 'post' / f'{v}_{typ}_{lang.upper()}_{ver}.wav'
                    if p.exists():
                        m = measure(p)
                        row[ver] = dict(lufs=m['lufs'], peak_dbfs=m['peak_dbfs'], f0_median_hz=m['f0_median_hz'])
                out[v][f'{typ}_{lang.upper()}'] = row
    (DATA / 'voice_metrics.json').write_text(json.dumps(out, indent=1), encoding='utf-8')
    for v in out:
        en = [r['sim_to_en_anchor'] for k, r in out[v].items() if k.endswith('_EN')]
        pl = [r['sim_to_en_anchor'] for k, r in out[v].items() if k.endswith('_PL')]
        sp = [r['pitch_spread_st'] for r in out[v].values() if r['pitch_spread_st']]
        print(v, 'EN sim', np.round(np.mean(en), 3), 'PL sim', np.round(np.mean(pl), 3) if pl else '-', 'pitch spread', np.round(np.mean(sp), 2))


if __name__ == '__main__':
    {'select': select, 'plselect': plselect, 'post': post, 'metrics': metrics}[sys.argv[1]]()

"""Ambience integration gate (AUD-07 ambience, U09 CP037) - Audio Factory (Grok) -> Unity, read-only on the factory.

Checks the AUDIO-CP035 necropolis loops (contract AUDIO_EVENTS 7.3b): WAV 48 kHz stereo, 15-90 s, sample peak
<= -1 dBFS, RMS between -45 and -24 dBFS, licence OWN_WORK_PROCEDURAL in the factory QA, and measures the loop seam
(jump between the last and the first sample against the median sample step; the game hides the seam with a 1.5 s
equal-power overlap of two sources, so a seam is a WARN, not a FAIL). PASS files are copied to the gitignored
Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Audio/Ambience/Local/<key>.wav. Writes reports/U09/data/amb_gate_<tag>.json.

Usage: python tools/audio/amb_gate.py [--factory .worktrees/DS_AUDIO_FACTORY] [--tag cp037] [--dry-run]
"""
import argparse, hashlib, json, math, shutil, struct, sys, wave
from pathlib import Path

import sys as _sys; _sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools' / 'ops')); import studio_paths as SP  # noqa: E402 (CP059 studio layout)
ROOT = Path(__file__).resolve().parents[2]
LOCAL = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign' / 'Audio' / 'Ambience' / 'Local'
MAP = {
    'amb.necropolis.throne': 'AMB_NEC_THRONE_P01.wav',
    'amb.necropolis.hall.wind': 'AMB_HALL_WIND_P01.wav', 'amb.necropolis.hall.drip': 'AMB_HALL_DRIP_P01.wav',
    'amb.necropolis.hall.stone': 'AMB_HALL_STONE_P01.wav', 'amb.necropolis.bridge.wind': 'AMB_BRIDGE_WIND_P01.wav',
    'amb.necropolis.bridge.chain': 'AMB_BRIDGE_CHAIN_P01.wav', 'amb.necropolis.bridge.water': 'AMB_BRIDGE_WATER_P01.wav',
}
DIR = 'audio/factory/PROCESSED/audio-cp035'


def measure(p: Path):
    with wave.open(str(p), 'rb') as w:
        ch, sw, sr, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        raw = w.readframes(n)
    if sw == 3:
        vals = [int.from_bytes(raw[i:i + 3], 'little', signed=True) for i in range(0, len(raw), 3)]; full = 8388608.0
    elif sw == 2:
        vals = list(struct.unpack('<%dh' % (len(raw) // 2), raw)); full = 32768.0
    else:
        raise ValueError(f'unsupported sample width {sw}')
    mono = [sum(vals[i:i + ch]) / ch / full for i in range(0, len(vals), ch)]
    peak = max(abs(v) for v in vals) / full
    rms = math.sqrt(sum(v * v for v in mono) / len(mono))
    steps = sorted(abs(mono[i + 1] - mono[i]) for i in range(0, len(mono) - 1, 7))
    med = steps[len(steps) // 2] or 1e-9
    seam = abs(mono[0] - mono[-1])
    db = lambda x: round(20 * math.log10(max(x, 1e-9)), 1)
    return dict(channels=ch, sample_rate=sr, bits=sw * 8, duration_s=round(n / sr, 2), peak_dbfs=db(peak), rms_dbfs=db(rms),
                seam_ratio=round(seam / med, 1))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--factory', default=str(SP.AUDIO_FACTORY))
    ap.add_argument('--tag', default='cp037')
    ap.add_argument('--dry-run', action='store_true')
    a = ap.parse_args()
    fac = Path(a.factory)
    qa = {x['id']: x for x in json.load(open(fac / 'audio/factory/metadata/cp035_qa.json', encoding='utf-8'))['assets']}
    jl = {}
    for line in open(fac / 'audio/factory/metadata/assets.jsonl', encoding='utf-8'):
        d = json.loads(line); jl[d.get('id')] = d
    rows = []
    for key, name in MAP.items():
        p = fac / DIR / name; aid = name[:-4]
        row = dict(key=key, file=f'{DIR}/{name}', factory_qa=qa.get(aid, {}).get('status'), factory_assets_jsonl=jl.get(aid, {}).get('status'),
                   license=qa.get(aid, {}).get('license'))
        if not p.exists():
            row.update(verdict='FAIL', reasons=['missing']); rows.append(row); continue
        m = measure(p); row.update(m); row['sha256'] = hashlib.sha256(p.read_bytes()).hexdigest()
        fails, warns = [], []
        if m['sample_rate'] != 48000: fails.append('sample rate')
        if m['channels'] != 2: warns.append('not stereo')
        if not 15 <= m['duration_s'] <= 90: fails.append('duration')
        if m['peak_dbfs'] > -1: fails.append('peak')
        if not -45 <= m['rms_dbfs'] <= -24: fails.append('rms')
        if row['license'] != 'OWN_WORK_PROCEDURAL': fails.append('licence')
        if m['seam_ratio'] > 8: warns.append(f"loop seam x{m['seam_ratio']} (hidden by the 1.5 s overlap)")
        if row['factory_qa'] != row['factory_assets_jsonl']: warns.append(f"factory metadata disagree: cp035_qa {row['factory_qa']} / assets.jsonl {row['factory_assets_jsonl']}")
        row.update(verdict='FAIL' if fails else 'PASS', reasons=fails, warnings=warns)
        if not fails and not a.dry_run:
            LOCAL.mkdir(parents=True, exist_ok=True); shutil.copy2(p, LOCAL / f'{key}.wav')
        rows.append(row)
        print(f"{row['verdict']:4} {key:30} {m['duration_s']:5}s peak {m['peak_dbfs']} rms {m['rms_dbfs']} seam x{m['seam_ratio']} {'; '.join(fails + warns)}")
    out = ROOT / 'reports' / 'U09' / 'data' / f'amb_gate_{a.tag}.json'
    out.write_text(json.dumps(dict(tag=a.tag, factory_checkpoint='AUDIO-CP035', listening='NOT RUN', rows=rows), ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(out)
    return 0 if all(r['verdict'] == 'PASS' for r in rows) else 1


if __name__ == '__main__':
    sys.exit(main())

"""SFX integration gate (AUD-07, U09 CP032) - Audio Factory (Grok) -> Unity, read-only on the factory.

Reads tools/audio/sfx_bank_map.json (contract key -> factory files), checks every file against
docs/production/contracts/AUDIO_EVENTS_CONTRACT.md v1.1 section 4 (format, channels, duration with a PREFERRED
window and an ABSOLUTE limit, sample peak, leading silence) and copies PASS files to the gitignored
Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Audio/Sfx/Local/<key>/ (internal test material, never committed or
published - factory licence INTERNAL_PROTOTYPE_ONLY). Writes reports/U09/data/sfx_gate_<tag>.json.

Usage: python tools/audio/sfx_gate.py [--factory .worktrees/DS_AUDIO_FACTORY] [--tag cp032] [--dry-run]
"""
import argparse, hashlib, json, shutil, struct, sys, wave
from pathlib import Path

import sys as _sys; _sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools' / 'ops')); import studio_paths as SP  # noqa: E402 (CP059 studio layout)
ROOT = Path(__file__).resolve().parents[2]
LOCAL = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign' / 'Audio' / 'Sfx' / 'Local'
# contract v1.1: preferred window (min, max) and absolute limit (hard max); per family
WINDOWS = {
    'swing': (0.15, 0.40, 0.60), 'impact': (0.10, 0.50, 0.80), 'block': (0.20, 0.50, 0.70), 'cast': (0.40, 1.20, 1.60),
    'spell_impact': (0.30, 1.00, 1.40), 'heal': (0.50, 1.50, 2.00), 'foot': (0.08, 0.25, 0.35), 'vocal': (0.30, 1.50, 2.00),
    'death': (0.50, 2.00, 2.50), 'stinger': (2.0, 6.0, 8.0), 'ui': (0.03, 0.30, 0.50), 'short': (0.10, 0.60, 1.00),
}
POSITIONAL = {'swing', 'impact', 'block', 'cast', 'spell_impact', 'heal', 'foot', 'vocal', 'death', 'short'}


def read_wav(p: Path):
    with wave.open(str(p), 'rb') as w:
        ch, sw, sr, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        raw = w.readframes(n)
    if sw == 2:
        vals = struct.unpack('<%dh' % (len(raw) // 2), raw); full = 32768.0
    elif sw == 3:
        vals = [int.from_bytes(raw[i:i + 3], 'little', signed=True) for i in range(0, len(raw), 3)]; full = 8388608.0
    else:
        raise ValueError(f'unsupported sample width {sw}')
    mono = [max(abs(v) for v in vals[i:i + ch]) / full for i in range(0, len(vals), ch)]
    peak = max(mono) if mono else 0.0
    thr = 10 ** (-50 / 20)
    lead = next((i for i, v in enumerate(mono) if v > thr), len(mono)) / sr
    import math
    return dict(channels=ch, sample_rate=sr, bits=sw * 8, duration_s=round(n / sr, 4),
                peak_dbfs=round(20 * math.log10(peak), 2) if peak > 0 else -120.0, lead_silence_ms=round(lead * 1000, 1))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--factory', default=str(SP.AUDIO_FACTORY))
    ap.add_argument('--tag', default='cp032')
    ap.add_argument('--dry-run', action='store_true')
    a = ap.parse_args()
    fac = Path(a.factory)
    m = json.loads((ROOT / 'tools' / 'audio' / 'sfx_bank_map.json').read_text(encoding='utf-8'))
    rows, passed = [], 0
    for key, spec in m['keys'].items():
        fam = spec['family']; lo, hi, hard = WINDOWS[fam]
        for rel in spec['files']:
            p = fac / rel
            r = dict(key=key, file=rel, family=fam)
            if not p.is_file():
                r.update(gate='FAIL', reasons=['missing']); rows.append(r); continue
            info = read_wav(p); r.update(info); reasons, notes = [], []
            if info['sample_rate'] != 48000: reasons.append(f"sample_rate {info['sample_rate']} != 48000")
            if fam in POSITIONAL and info['channels'] != 1: reasons.append('positional effect must be mono')
            d = info['duration_s']
            if d > hard: reasons.append(f'duration {d}s > absolute limit {hard}s')
            elif d > hi or d < lo: notes.append(f'outside preferred {lo}-{hi}s, within absolute {hard}s (exception)')
            if info['peak_dbfs'] > -1.0: reasons.append(f"peak {info['peak_dbfs']} dBFS > -1")
            if info['lead_silence_ms'] > 5.0 and fam not in ('stinger',): notes.append(f"leading silence {info['lead_silence_ms']} ms > 5 ms (trimmed on import)")
            r['sha256'] = hashlib.sha256(p.read_bytes()).hexdigest()
            r.update(gate='FAIL' if reasons else 'PASS', reasons=reasons, notes=notes)
            if not reasons:
                passed += 1
                if not a.dry_run:
                    dst = LOCAL / key / p.name; dst.parent.mkdir(parents=True, exist_ok=True); shutil.copy2(p, dst)
            rows.append(r)
    out = dict(tool='tools/audio/sfx_gate.py', contract='docs/production/contracts/AUDIO_EVENTS_CONTRACT.md v1.1',
               licence='INTERNAL_PROTOTYPE_ONLY (factory metadata) - internal tests only, not committed, not published',
               audition='NOT RUN (owner)', files=len(rows), passed=passed, rows=rows)
    dst = ROOT / 'reports' / 'U09' / 'data' / f'sfx_gate_{a.tag}.json'
    dst.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding='utf-8')
    for r in rows:
        print(f"{r['gate']:4} {r['key']:28} {Path(r['file']).name:40} {r.get('duration_s','-')}s {r.get('channels','-')}ch {r.get('peak_dbfs','-')}dB {'; '.join(r.get('reasons', []) + r.get('notes', []))}")
    print(f'SFX GATE: {passed}/{len(rows)} PASS -> {dst.relative_to(ROOT)}')
    return 0


if __name__ == '__main__':
    sys.exit(main())

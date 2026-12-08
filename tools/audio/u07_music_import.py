"""U07H · import the owner's Suno OST takes into the Unity project as LOCAL-ONLY files and measure them.

Rights status: Suno output, the owner's existing plan; plan tier and terms at generation time NOT CONFIRMED in writing, so
every file stays out of Git (the folder Audio/Music/Local is ignored) and the catalog says RIGHTS UNVERIFIED.
The Suno account handle in the ID3 tags is personal data and is not copied into the catalog.
Measurements (integrated LUFS, LRA, true peak via FFmpeg ebur128; tempo, onset density and spectral centroid via librosa)
describe the signal only. Nobody listened here: the context mapping is a proposal for the owner to confirm by ear.

Run with the Chatterbox venv (it has librosa):
  %USERPROFILE%/Documents/AI_TOOLS/Chatterbox/.venv/Scripts/python.exe -I tools/audio/u07_music_import.py
"""
import hashlib
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

import librosa
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
SRC = Path.home() / 'Downloads'
DST = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Audio/Music/Local'
CATALOG = ROOT / 'art/source/music/ost_catalog.json'
TARGET_LUFS = -18.0          # music sits below dialogue (-16 LUFS) so voice stays on top without heavy ducking

TRACKS = [
    ('OST-001', 'Rise of the Sovereign', 'Dungeon Sovereign — Rise of the Sovereign', ['Menu', 'Exploration', 'Cinematic']),
    ('OST-002', 'The Last Judgment', 'Dungeon Sovereign — The Last Judgment', ['Boss']),
    ('OST-003', 'Crown of the Eternal Dead', 'Dungeon Sovereign — Crown of the Eternal Dead', ['Throne', 'Boss', 'Cinematic']),
    ('OST-004', 'Whispers Beneath', 'Dungeon Sovereign —Whispers Beneath', ['Dungeon', 'Exploration', 'Dialogue']),
]


def ebur(path):
    out = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', str(path), '-af', 'ebur128=peak=true', '-f', 'null', '-'],
                         capture_output=True, text=True, encoding='utf-8', errors='replace').stderr
    summ = out[out.rfind('Summary:'):]
    g = lambda k: float(re.search(k + r':\s+(-?[\d.]+)', summ).group(1))
    return dict(lufs=g('I'), lra=g('LRA'), true_peak_dbtp=g('Peak'))


def tags(path):
    out = subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration:format_tags=comment', '-of', 'json', str(path)],
                         capture_output=True, text=True, encoding='utf-8').stdout
    f = json.loads(out)['format']
    c = f.get('tags', {}).get('comment', '')
    m = re.search(r'created=([^;]+); id=([0-9a-f-]+)', c)
    return float(f['duration']), (m.group(1) if m else None), (m.group(2) if m else None)


def features(path):
    y, sr = librosa.load(str(path), sr=22050, mono=True)
    tempo = float(np.atleast_1d(librosa.beat.beat_track(y=y, sr=sr)[0])[0])
    onsets = librosa.onset.onset_detect(y=y, sr=sr)
    rms = librosa.feature.rms(y=y)[0]
    cent = librosa.feature.spectral_centroid(y=y, sr=sr)[0]
    db = 20 * np.log10(np.maximum(rms, 1e-6))
    return dict(tempo_bpm=round(tempo, 1), onsets_per_min=round(len(onsets) / (len(y) / sr) * 60, 1),
                rms_db_p10=round(float(np.percentile(db, 10)), 1), rms_db_p90=round(float(np.percentile(db, 90)), 1),
                spectral_centroid_hz=round(float(np.median(cent))), intro_quiet_s=round(float(np.argmax(db > db.max() - 20) * 512 / sr), 1))


def main():
    DST.mkdir(parents=True, exist_ok=True)
    out = []
    for tid, title, stem, ctx in TRACKS:
        files = sorted(SRC.glob(stem + '*.mp3'), key=lambda p: p.stat().st_mtime)
        for k, f in enumerate(files):
            take = f'{tid}_{chr(65 + k)}'
            dst = DST / f'{take}.mp3'
            if not dst.exists():
                shutil.copy2(f, dst)
            dur, created, suno_id = tags(f)
            m = ebur(f)
            row = dict(take_id=take, track_id=tid, title=title, file=str(dst.relative_to(ROOT)).replace('\\', '/'),
                       source_file=f.name, sha256=hashlib.sha256(f.read_bytes()).hexdigest(), duration_s=round(dur, 2),
                       suno_created_utc=created, suno_clip_id=suno_id, contexts_proposed=ctx, **m,
                       gain_db_to_target=round(TARGET_LUFS - m['lufs'], 2), **features(f))
            out.append(row)
            print(take, row['duration_s'], row['lufs'], row['true_peak_dbtp'], row['tempo_bpm'], row['onsets_per_min'], file=sys.stderr)
    CATALOG.parent.mkdir(parents=True, exist_ok=True)
    CATALOG.write_text(json.dumps(dict(
        schema='ds.music.v1', sprint='U07', target_lufs=TARGET_LUFS,
        rights=dict(status='RIGHTS UNVERIFIED', source='Suno, existing owner plan, manual export (D-008)',
                    rule='Local only: Assets/DungeonSovereign/Audio/Music/Local is git-ignored. Not in the public repository or the review ZIP '
                         'until the owner confirms the plan tier and terms at generation time.',
                    terms_reference='https://help.suno.com/en/articles/9601665-what-rights-do-i-have-with-a-paid-subscription'),
        mapping_note='Contexts are a proposal from the titles and measured energy; nobody has listened yet. The owner confirms by ear.',
        takes=out), ensure_ascii=False, indent=1), encoding='utf-8')


if __name__ == '__main__':
    main()

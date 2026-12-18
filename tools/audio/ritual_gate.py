"""Private staging for the approved procedural take only. No raw audio in Git."""
import argparse
import hashlib
import json
import subprocess
import tempfile
from pathlib import Path
from amb_gate import LOCAL, SP, measure

KEY = 'amb.necropolis.ritual'
ID = 'AMB_RITUAL_PROC_P01'
SHA = '2421cff1d8e5553c23e85faaae9cf2f3c32f4df872ad5adefdad64dedc8bc0dd'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--stage-local', action='store_true')
    args = parser.parse_args()
    base = SP.AUDIO_FACTORY / 'audio/factory'
    meta = json.loads((base / 'metadata/handoff_claude_audio_cp047.json').read_text('utf-8-sig'))['ritual']['use']
    src = base / 'PROCESSED/audio-cp047' / (ID + '.wav')
    if (meta['id'] != ID or meta['license'] != 'ORIGINAL_PROCEDURAL' or
            meta['sha256'] != SHA or hashlib.sha256(src.read_bytes()).hexdigest() != SHA):
        raise SystemExit('Unverified ritual take')
    # Resample the middle period with adjacent periods for filter context at the seam.
    before = measure(src)
    frames = round(before['duration_s'] * 48000)
    work = Path(__file__).resolve().parents[2] / '.local'
    work.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=work) as tmp:
        tmpfile = Path(tmp) / 'loop.wav'
        filters = f'aresample=48000,atrim=start_sample={frames}:end_sample={2*frames},volume=-2dB'
        subprocess.run(['ffmpeg', '-v', 'error', '-stream_loop', '2', '-i', str(src),
                        '-af', filters, '-map_metadata', '-1', '-c:a', 'pcm_s24le', str(tmpfile)], check=True)
        after = measure(tmpfile)
        if not (after['sample_rate'] == 48000 and after['channels'] == 2 and
                15 <= after['duration_s'] <= 90 and after['peak_dbfs'] <= -1 and
                -45 <= after['rms_dbfs'] <= -24 and after['seam_ratio'] <= 8):
            raise SystemExit(str(after))
        data = tmpfile.read_bytes()
        if args.stage_local:
            LOCAL.mkdir(parents=True, exist_ok=True)
            out = LOCAL / (KEY + '.wav')
            template = Path(__file__).with_name('ritual_import.meta.template').read_text('utf8')
            sidecar = out.with_suffix('.wav.meta')
            if sidecar.exists() and [s.rstrip() for s in sidecar.read_text('utf8').splitlines()] != template.splitlines():
                raise SystemExit('Existing importer differs. Check the bank GUID before integrating.')
            if not out.exists():
                with out.open('xb') as f:
                    f.write(data)
            if out.read_bytes() != data:
                raise SystemExit('Existing layer differs, review before replacing')
            if not sidecar.exists():
                with sidecar.open('x', encoding='utf8') as f:
                    f.write(template)
        print(json.dumps(dict(id=ID, source_sha256=SHA, output_sha256=hashlib.sha256(data).hexdigest(),
                              before=before, after=after, staged=args.stage_local, listening='NOT RUN',
                              license=meta['license'], clearance='OWNER_REVIEW_REQUIRED'), indent=2))


if __name__ == '__main__':
    main()

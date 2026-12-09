"""Encode a FrameRecorder frame folder into a labelled MP4 and a contact sheet (U09 review reels).
usage: python -I tools/unity/u09/encode_reel.py <work_dir with frames/ and chapters.txt> <out.mp4> "<title>" [contact times...]"""
import glob, os, shutil, subprocess, sys
from pathlib import Path
from PIL import Image

work, out, title = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
times = [float(t) for t in sys.argv[4:]]
ff = shutil.which('ffmpeg') or next(iter(glob.glob(os.path.expandvars(r'%LOCALAPPDATA%\Microsoft\WinGet\Packages\**\ffmpeg.exe'), recursive=True)), None)
rows = [l.split(' ', 1) for l in (work / 'chapters.txt').read_text(encoding='utf-8').splitlines()]
ts = [float(r[0].replace(',', '.')) for r in rows] + [9999]
font = "fontfile='C\\:/Windows/Fonts/arial.ttf'"
f = [f"drawtext={font}:text='{n.replace(',', '.')}':x=20:y=h-50:fontsize=30:fontcolor=white:box=1:boxcolor=black@0.55:enable='gte(t,{ts[i]})*lt(t,{ts[i + 1]})'" for i, (t, n) in enumerate(rows)]
f.append(f"drawtext={font}:text='{title.replace(':', chr(92) + ':')}':x=20:y=20:fontsize=26:fontcolor=white:box=1:boxcolor=black@0.55")
(work / 'labels.txt').write_text(',\n'.join(f), encoding='utf-8')
out.parent.mkdir(parents=True, exist_ok=True)
subprocess.run([ff, '-y', '-loglevel', 'error', '-framerate', '30', '-i', str(work / 'frames' / 'f_%04d.png'), '-/vf', str(work / 'labels.txt'),
                '-c:v', 'libx264', '-crf', '21', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', str(out)], check=True)
if times:
    ims = []
    for t in times:
        p = work / f'c_{t}.png'
        subprocess.run([ff, '-y', '-loglevel', 'error', '-ss', str(t), '-i', str(out), '-frames:v', '1', '-vf', 'scale=960:-1', str(p)], check=True)
        ims.append(Image.open(p))
    w, h = ims[0].size; cols = 2; rws = (len(ims) + 1) // 2
    S = Image.new('RGB', (w * cols, h * rws))
    for i, im in enumerate(ims): S.paste(im, ((i % cols) * w, (i // cols) * h))
    S.save(out.with_name(out.stem + '_contact.png'))
print(out, out.stat().st_size)

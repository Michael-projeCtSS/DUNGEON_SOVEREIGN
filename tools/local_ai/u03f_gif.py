"""U03 FINAL · assemble clip frames from tools/blender/u03f_anim.py into GIFs (ComfyUI embedded python, PIL).

python tools/local_ai/u03f_gif.py <out_dir> <Key> [--fps 12]
Reads <out_dir>/_frames/index.txt, writes <out_dir>/<Key>_<Clip>_<view>.gif, deletes the frame folders.
"""
import shutil
import sys
from pathlib import Path

from PIL import Image

out, key = Path(sys.argv[1]), sys.argv[2]
fps = int(sys.argv[sys.argv.index('--fps') + 1]) if '--fps' in sys.argv else 12
rows = [l.split('\t') for l in (out / '_frames' / 'index.txt').read_text(encoding='utf-8').splitlines() if l.strip()]
for clip, view, d in rows:
    frames = [Image.open(p).convert('RGB') for p in sorted(Path(d).glob('*.png'))]
    if not frames:
        continue
    pal = [f.quantize(colors=200, method=Image.Quantize.MEDIANCUT) for f in frames]
    dest = out / f'{key}_{clip}_{view}.gif'
    pal[0].save(dest, save_all=True, append_images=pal[1:], duration=int(1000 / fps), loop=0, optimize=True)
    print('GIF', dest.name, len(frames), 'frames')
shutil.rmtree(out / '_frames')
print('GIF_OK', len(rows))

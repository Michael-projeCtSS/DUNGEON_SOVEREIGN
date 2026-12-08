"""U04 · seamless detail textures from the FLUX swatches (luminance, mean 0.5) + procedural cloth weave.

python tools/local_ai/u04_detail.py   -> .local/u04/tex/detail_<name>.png (1024, tileable)
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
REF = ROOT / 'reports/U04/refs'
OUT = ROOT / '.local/u04/tex'
SRC = {'stone': 'MAT-STONE_t2', 'flag': 'MAT-FLAG', 'wood': 'MAT-WOOD', 'metal': 'MAT-METAL_t2'}


def seamless(a):
    """Blend the image with its half-shifted copy using a mask that is 0 at the borders (classic offset tiling)."""
    h, w = a.shape[:2]
    sh = np.roll(np.roll(a, h // 2, 0), w // 2, 1)
    y = np.abs(np.linspace(-1, 1, h))[:, None]; x = np.abs(np.linspace(-1, 1, w))[None, :]
    m = np.clip(1 - np.maximum(x, y), 0, 1) ** 0.6          # 1 in the centre, 0 at the edges
    m = m[..., None] if a.ndim == 3 else m
    return a * m + sh * (1 - m)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, src in SRC.items():
        im = Image.open(REF / f'{src}.png').convert('L').resize((1024, 1024), Image.LANCZOS)
        a = np.asarray(im, np.float32) / 255
        a = seamless(a)
        a = (a - a.mean()) / (a.std() + 1e-6) * 0.16 + 0.5      # normalized detail, mean 0.5
        Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(OUT / f'detail_{name}.png')
    rng = np.random.default_rng(4)                               # cloth: fine weave + soft noise
    yy, xx = np.mgrid[0:1024, 0:1024] / 1024
    weave = 0.5 + 0.08 * np.sin(xx * 2 * np.pi * 96) * np.sign(np.sin(yy * 2 * np.pi * 48)) + 0.08 * np.sin(yy * 2 * np.pi * 96)
    noise = np.asarray(Image.fromarray((rng.random((64, 64)) * 255).astype(np.uint8)).resize((1024, 1024), Image.BICUBIC), np.float32) / 255
    a = weave * 0.8 + (noise - 0.5) * 0.25 + 0.1
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)).save(OUT / 'detail_cloth.png')
    print('DETAIL_OK', sorted(p.name for p in OUT.glob('detail_*.png')))


if __name__ == '__main__':
    main()

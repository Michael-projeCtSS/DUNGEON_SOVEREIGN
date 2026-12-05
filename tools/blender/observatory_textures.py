"""Prepare mirrored, mipmap-friendly albedo swatches from the local FLUX studies."""
from pathlib import Path
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[2]
for source, output, size, quality in [('basalt', 'basalt', 768, 92), ('floor-paint', 'slate', 512, 94)]:
    with Image.open(ROOT / f'reports/SPRINT-01A/art/{source}.png') as image:
        swatch = image.convert('RGB')
    swatch.thumbnail((size, size))
    width, height = swatch.size
    tile = Image.new('RGB', (width * 2, height * 2))
    tile.paste(swatch)
    tile.paste(ImageOps.mirror(swatch), (width, 0))
    tile.paste(ImageOps.flip(tile.crop((0, 0, width * 2, height))), (0, height))
    tile.save(ROOT / f'assets/generated/s01a/{output}.webp', quality=quality)

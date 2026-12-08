"""U06 · remove pseudo-signatures and watermark-like text FLUX paints into corners.

Masked re-sample in ComfyUI: the box is pre-filled with a blur of its surroundings and re-sampled (denoise 0.55) for texture, then composited
back through a feathered mask, so every pixel outside the box stays identical to the original.
python tools/local_ai/u06_clean.py <file.png> x0,y0,x1,y1 [x0,y0,x1,y1 ...]   -> overwrites <file>_C.png next to it
"""
import shutil
import sys
from pathlib import Path
from uuid import uuid4
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from asset_factory import COMFY, exclusive, graph, submit
from gpu_guard import wait_for

FILL = ('Dark misty frozen stone floor with soft painterly shadows and faint frost, smooth seamless painted surface, '
        'matching the surrounding colours and brushwork.')


def clean(src, boxes, prompt=None, denoise=None, prefill=True, suffix='_C', feather=6):
    src = Path(src)
    im = Image.open(src).convert('RGB')
    mask = Image.new('L', im.size, 0)
    d = ImageDraw.Draw(mask)
    for b in boxes:
        d.rectangle(b, fill=255)
    mask = mask.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(feather))
    # pre-fill: the box becomes a heavy blur of its surroundings, so no letter strokes survive into the re-sample
    hard = Image.new('L', im.size, 0); ImageDraw.Draw(hard).rectangle(boxes[0], fill=255)
    for b in boxes[1:]:
        ImageDraw.Draw(hard).rectangle(b, fill=255)
    base = im.copy()
    for _ in range(3):
        blur = base.filter(ImageFilter.GaussianBlur(28))
        base = Image.composite(blur, im, hard.filter(ImageFilter.MaxFilter(15)))
    orig = im
    im = Image.composite(base, im, mask) if prefill else im
    tag = uuid4().hex[:8]
    inp = COMFY / 'input'
    im.save(inp / f'u06clean_{tag}.png'); mask.convert('RGB').save(inp / f'u06clean_{tag}_m.png')
    wf = graph('flux_concept_api.json')
    wf['2']['inputs']['text'] = prompt or FILL
    del wf['4']
    wf['20'] = {'class_type': 'LoadImage', 'inputs': {'image': f'u06clean_{tag}.png'}}
    wf['21'] = {'class_type': 'LoadImageMask', 'inputs': {'image': f'u06clean_{tag}_m.png', 'channel': 'red'}}
    wf['22'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['20', 0], 'vae': ['1', 2]}}
    wf['23'] = {'class_type': 'SetLatentNoiseMask', 'inputs': {'samples': ['22', 0], 'mask': ['21', 0]}}
    wf['5']['inputs'].update(latent_image=['23', 0], denoise=denoise or float(__import__('os').environ.get('U06_DENOISE', '0.55')), steps=4, seed=int(tag, 16) % 10**6)
    wf['24'] = {'class_type': 'ImageCompositeMasked', 'inputs': {'destination': ['20', 0], 'source': ['6', 0], 'x': 0, 'y': 0,
                                                                 'resize_source': False, 'mask': ['21', 0]}}
    wf['7']['inputs']['images'] = ['24', 0]
    prefix = f'DS_factory/U06/clean_{src.stem}_{tag}'
    wf['7']['inputs']['filename_prefix'] = prefix
    wait_for(1.5, 3.0, tag='clean ' + src.stem)
    files = submit(wf, prefix, 600, src.parent / '.last-clean.json')
    out = src.with_name(src.stem + suffix + '.png')
    shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
    (src.parent / '.last-clean.json').unlink(missing_ok=True)
    # proof that only the masked region changed
    diff = ImageChops.difference(orig, Image.open(out).convert('RGB')).convert('L').point(lambda v: 255 if v > 6 else 0)
    outside = ImageChops.multiply(diff, mask.point(lambda v: 255 if v == 0 else 0))
    print(out.name, 'changed px outside mask:', sum(1 for v in outside.getdata() if v), flush=True)
    return out


if __name__ == '__main__':
    boxes = [tuple(int(v) for v in b.split(',')) for b in sys.argv[2:]]
    with exclusive():
        clean(sys.argv[1], boxes)

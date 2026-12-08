"""U06 · Death Sovereign revision board (ART-004 REVISE, 08.12.2026): helm close-ups and corner clean-up for the picks.

Close-ups are not new designs: the helm crop of each chosen full-body concept is upscaled 2x and re-sampled by img2img
(denoise 0.42), so the close-up keeps that concept's helm, eyes and pauldrons and only gains painted detail.
python tools/local_ai/u06_ds2.py closeups | crop | board
"""
import json
import sys
from uuid import uuid4
from PIL import Image
from asset_factory import COMFY, ROOT, exclusive, graph, submit
from gpu_guard import wait_for

C = ROOT / 'reports/U06/concepts'
PICKS = {  # full-body pick -> helm crop box (full res 1248x1824)
    'DS2-A-FROZEN_s0': (368, 40, 880, 552),
    'DS2-B-EMPEROR_s0': (470, 30, 982, 542),
    'DS2-C-DREAD_s0': (380, 60, 892, 572),
}
HELM = ('Close-up concept painting of the closed royal war helm of an undead death king, fused with a crown, the face fully '
        'hidden, two intensely glowing ice-blue eyes inside the dark visor, engraved silver filigree on dark steel, heavy '
        'layered pauldron, cold rim light, stylized hand-painted heroic dark fantasy MMORPG concept art, crisp painterly detail.')
# FLUX painted new text into the masked inpaint here, so the pseudo-signatures are cropped off instead.
CROPS = {'ds2/DS2-C-DREAD_s0.png': (0, 0, 1248, 1752), 'ds2_extra/DS2-A-POWER_s0.png': (0, 0, 2016, 1095),
         'env/ENV-BRIDGE_s1.png': (0, 0, 2016, 1070)}
ENV_PICKS = [('Brama nekropolii', 'env/ENV-GATE_s0.png'), ('Sala tronowa', 'env/ENV-THRONE_s1.png'),
             ('Most żałobników', 'env/ENV-BRIDGE_s1_C.png'), ('Sanktuarium Popielnego Dzwonu', 'env/ENV-BELL_s0.png'),
             ('Krypta królewska · kamera strategiczna', 'env/ENV-CRYPT-ISO_s1.png')]
BOARD = [('A', 'Frozen Death King', 'ds2/DS2-A-FROZEN_s0.png', 'ds2_extra/DS2-A-FROZEN-HELMCU.png', 'ds2_extra/DS2-A-KEYART_s0.png'),
         ('B', 'Eternal Undead Emperor', 'ds2/DS2-B-EMPEROR_s0.png', 'ds2_extra/DS2-B-EMPEROR-HELMCU.png', 'ds2_extra/DS2-B-KEYART_s0.png'),
         ('C', 'Dread Sovereign', 'ds2/DS2-C-DREAD_s0_C.png', 'ds2_extra/DS2-C-DREAD-HELMCU.png', 'ds2_extra/DS2-C-KEYART_s1.png')]
EXTRA = [('A · aktywacja mocy: aureola lodu jako efekt', 'ds2_extra/DS2-A-POWER_s0_C.png'),
         ('A · czytelność z kamery strategicznej', 'ds2_extra/DS2-A-TOPDOWN_s1.png')]


def board():
    from PIL import ImageDraw, ImageFont
    font = ImageFont.truetype('arial.ttf', 30); small = ImageFont.truetype('arial.ttf', 22)
    W = 640
    fit = lambda rel, w: (lambda im: im.resize((w, round(w * im.height / im.width)), Image.LANCZOS))(Image.open(C / rel).convert('RGB'))
    cols = [[fit(full, W), fit(helm, W), fit(key, W)] for _, _, full, helm, key in BOARD]
    col_h = max(sum(t.height for t in c) for c in cols)
    extras = [fit(rel, 3 * W // 2) for _, rel in EXTRA]
    H = 60 + col_h + 50 + max(e.height for e in extras) + 20
    out = Image.new('RGB', (3 * W, H), (14, 18, 24))
    d = ImageDraw.Draw(out)
    for i, ((letter, name, *_), col) in enumerate(zip(BOARD, cols)):
        d.text((i * W + 14, 14), f'{letter} — {name}', font=font, fill=(200, 225, 255))
        y = 60
        for t in col:
            out.paste(t, (i * W, y)); y += t.height
    y = 60 + col_h + 50
    for j, ((label, _), e) in enumerate(zip(EXTRA, extras)):
        d.text((j * 3 * W // 2 + 14, y - 38), label, font=small, fill=(200, 225, 255))
        out.paste(e, (j * 3 * W // 2, y))
    dst = C / 'DS2_BOARD.jpg'
    out.save(dst, quality=90)
    print(dst, out.size)


def env_board(W=960):
    from PIL import ImageDraw, ImageFont
    font = ImageFont.truetype('arial.ttf', 26)
    tiles = [(label, Image.open(C / rel).convert('RGB').resize((W, round(W * 1152 / 2016)), Image.LANCZOS)) for label, rel in ENV_PICKS]
    th = tiles[0][1].height + 44
    out = Image.new('RGB', (2 * W, th * 3), (14, 18, 24))
    d = ImageDraw.Draw(out)
    for i, (label, t) in enumerate(tiles):
        x, y = (i % 2) * W, (i // 2) * th
        if i == 4:
            x = W // 2
        d.text((x + 12, y + 8), label, font=font, fill=(200, 225, 255))
        out.paste(t, (x, y + 44))
    out.save(C / 'ENV_BOARD.jpg', quality=90)
    print(C / 'ENV_BOARD.jpg', out.size)


def closeups(denoise=0.42):
    out_dir = C / 'ds2_extra'
    ledger = []
    for i, (pick, box) in enumerate(PICKS.items()):
        crop = Image.open(C / 'ds2' / f'{pick}.png').convert('RGB').crop(box).resize((1024, 1024), Image.LANCZOS)
        tag = uuid4().hex[:8]
        crop.save(COMFY / 'input' / f'u06helm_{tag}.png')
        wf = graph('flux_concept_api.json')
        wf['2']['inputs']['text'] = HELM
        del wf['4']
        wf['20'] = {'class_type': 'LoadImage', 'inputs': {'image': f'u06helm_{tag}.png'}}
        wf['22'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['20', 0], 'vae': ['1', 2]}}
        wf['5']['inputs'].update(latent_image=['22', 0], denoise=denoise, steps=4, seed=626000 + i * 17)
        prefix = f'DS_factory/U06/helm_{tag}'
        wf['7']['inputs']['filename_prefix'] = prefix
        wait_for(1.5, 3.0, tag='helm ' + pick)
        files = submit(wf, prefix, 600, out_dir / '.last.json')
        out = out_dir / f'{pick.split("_")[0]}-HELMCU.png'
        Image.open(next(f for f in files if f.suffix == '.png')).save(out)
        ledger.append(dict(id=out.stem, source=f'ds2/{pick}.png', crop=box, denoise=denoise, prompt=HELM))
        print(out.name, flush=True)
    (out_dir / '.last.json').unlink(missing_ok=True)
    (ROOT / 'reports/U06/data/ds2_closeups.json').write_text(json.dumps(ledger, indent=1), encoding='utf-8')


if __name__ == '__main__':
    with exclusive():
        if sys.argv[1] == 'closeups':
            closeups()
        elif sys.argv[1] == 'crop':
            for rel, box in CROPS.items():
                src = C / rel
                Image.open(src).crop(box).save(src.with_name(src.stem + '_C.png'))
        elif sys.argv[1] == 'board':
            board()
        elif sys.argv[1] == 'envboard':
            env_board()

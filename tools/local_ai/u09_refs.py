"""U09 · production references of unique monuments derived from the Game Director boards GD-ENV-001..004 (local FLUX.1 Schnell
fp8 in ComfyUI, one heavy job via gpu_guard). Paid API cost: 0.

The GD boards are the art authority for the necropolis (owner + GD, 09.12.2026). We do not invent new designs here: each unique
object is cut out of its board detail panel (crop), upscaled, and cleaned at moderate denoise into one isolated object on a plain
grey background, which is the input the image-to-3D stage (TRELLIS.2, with its own background removal) needs.

python tools/local_ai/u09_refs.py crops            writes .local/u09/crops/<ID>.png and .local/u09/crops/sheet.png (CPU only)
python tools/local_ai/u09_refs.py run [ID ...]      outputs .local/u09/refs/<ID>_s<k>.png, ledger reports/U09/data/refs.json
python tools/local_ai/u09_refs.py iso [ID ...]      v2 isolation pass: the crop is placed on a neutral grey 1024 canvas with a feathered
                                                     elliptical mask (board background faded out, room left for the full silhouette),
                                                     then FLUX i2i at denoise 0.78 -> .local/u09/refs/<ID>_v2_s<k>.png

v1 (run) kept the board background around the object; TRELLIS.2 turned such scenes into flat cards (GD2-GUARDIAN_u9, 09.12.2026),
so every non-relief monument goes through the v2 isolation before image-to-3D.
"""
import os
import shutil
import sys
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4

os.environ.setdefault('DS_SPRINT', 'U09')
sys.path.insert(0, str(Path(__file__).resolve().parent))
import gpu_guard  # noqa: E402
from asset_factory import ROOT, read, submit, write  # noqa: E402
from u08_refs import free_models, i2i_graph  # noqa: E402

GD = ROOT / '.local/reference/gd'
CROPS = ROOT / '.local/u09/crops'
OUT = ROOT / '.local/u09/refs'
LOG = ROOT / 'reports/U09/data'
B1, B2, B3, B4 = (GD / f for f in ('GD-ENV-001_GateOfFallenKings.png', 'GD-ENV-002_ThroneOfEternalWinter.png',
                                   'GD-ENV-003_BridgeOfMourners.png', 'GD-ENV-004_RoyalOssuaryRotunda.png'))

STYLE = (' Stylized heroic fantasy MMORPG environment art, hand-painted textures, bold readable silhouette, rich carved ornament, '
         'crisp painted detail, harmonious palette.')
ISO = (' One single isolated object, complete and fully visible, centred, three-quarter front view, plain flat medium grey '
       'background, nothing else in the image, even soft studio light.')

# id: (board, crop box x0,y0,x1,y1 on the 1672x941 board, denoise, prompt)
JOBS = {
    'GD1-KINGSTATUE': (B1, (1030, 50, 1300, 470), 0.62,
                       'A colossal grey stone statue of a bearded dead king wearing a tall gilded crown and carved plate armour '
                       'under a heavy stone mantle, both hands resting on the pommel of a huge stone greatsword planted point down '
                       'in front of him, stern noble face, gold inlaid trim on the armour.'),
    'GD1-CROWNBRAZIER': (B1, (55, 425, 210, 560), 0.6,
                         'A monumental stone pedestal brazier crowned by a huge gilded bronze crown-shaped fire bowl with tall '
                         'spiked points, burning with pale blue soul fire, square carved plinth with gold inlay.'),
    'GD1-RELIEF': (B1, (1386, 462, 1672, 652), 0.45,
                   'A pointed gothic arch stone relief panel carved in high relief with mourning robed royal figures kneeling '
                   'around a crowned queen with a radiant halo, ornate gilded frame, dark weathered stone.'),
    'GD2-THRONE': (B2, (5, 520, 392, 762), 0.55,
                   'A monumental gothic throne of eternal winter: tall spiked dark-steel and stone throne with deep blue velvet '
                   'seat, many tall gothic spires and gilded trim, surrounded by jagged glowing ice crystal formations, '
                   'standing on top of a wide flight of stone steps.'),
    'GD2-GUARDIAN': (B2, (1178, 520, 1406, 762), 0.6,
                     'A colossal stone guardian statue of an undead skeletal king with a spiked iron crown and a frost-covered '
                     'fur mantle over carved plate armour, both hands resting on a huge greatsword planted point down, icicles '
                     'hanging from the shoulders.'),
    'GD2-COLUMN': (B2, (398, 520, 612, 762), 0.5,
                   'A massive gothic stone column drum carved with stacked skeletal kings and robed figures in high relief, '
                   'dark metal gothic tracery bands with glowing blue ice crystal inlays, frost on the stone.'),
    'GD3-SOULBRAZIER': (B3, (1163, 607, 1366, 902), 0.5,
                        'An ornate gothic bronze soul brazier with tall curved spikes on a carved square stone pedestal, '
                        'burning with turquoise ghost fire and smoke.'),
    'GD3-MOURNER': (B3, (290, 0, 650, 470), 0.62,
                    'A colossal seated stone statue of a hooded mourning woman covering her face with both hands, long heavy '
                    'carved robes falling over a stone block, weathered grey stone with fine gold veins.'),
    'GD3-COLOSSUS': (B3, (548, 607, 830, 902), 0.62,
                     'The head and shoulders of a colossal chained stone giant looking up in anguish, cracked weathered grey '
                     'stone with glowing turquoise cracks, thick heavy iron chains wrapped across the shoulders and chest.'),
    'GD3-FUNERARY': (B3, (836, 607, 1158, 902), 0.45,
                     'A long carved stone bridge parapet panel with a row of hooded mourners in high relief and an ornate '
                     'gilded gothic rose-cross medallion, dark weathered stone with gold inlay.'),
    'GD4-SOULCRYSTAL': (B4, (176, 628, 412, 896), 0.5,
                        'A huge hanging soul crystal of glowing violet and ice-blue light, a long faceted elongated crystal '
                        'held by an ornate gilded gothic crown-shaped cage with a sorrowful face mask, hanging from heavy chains.'),
    'GD4-ALTAR': (B4, (414, 628, 710, 896), 0.5,
                  'A rich gothic ritual altar of pale marble with gold ornament, a winged skull emblem on the front, purple '
                  'and gold altar cloth, tall gothic spires behind, many lit candles, three marble steps.'),
    'GD4-SARCOPHAGUS': (B4, (714, 628, 1066, 896), 0.45,
                        'A royal marble sarcophagus carved with laurel wreaths, a crowned shield and lion heads at the corners, '
                        'a stone effigy of a crowned king lying on the lid holding a sword, a purple and gold cloth draped over it.'),
    'GD4-GUARDIAN': (B4, (262, 40, 420, 430), 0.6,
                     'A tall marble statue of a hooded royal guardian in long robes holding a greatsword point down in front, '
                     'a gilded radiant spiked halo behind the head, standing on a carved square plinth.'),
}


def crops():
    from PIL import Image, ImageDraw
    CROPS.mkdir(parents=True, exist_ok=True)
    tiles = []
    for i, (board, box, _, _) in JOBS.items():
        im = Image.open(board).convert('RGB').crop(box)
        w, h = im.size
        s = 1024 / max(w, h)
        big = im.resize((max(8, round(w * s / 16) * 16), max(8, round(h * s / 16) * 16)), Image.LANCZOS)
        big.save(CROPS / f'{i}.png')
        t = im.copy(); t.thumbnail((256, 256)); tiles.append((i, t))
    sheet = Image.new('RGB', (256 * 5, 280 * ((len(tiles) + 4) // 5)), (40, 40, 40))
    for n, (i, t) in enumerate(tiles):
        x, y = (n % 5) * 256, (n // 5) * 280
        sheet.paste(t, (x, y + 20)); ImageDraw.Draw(sheet).text((x + 4, y + 4), i, fill=(255, 255, 0))
    sheet.save(CROPS / 'sheet.png')
    print(CROPS / 'sheet.png')


# v2 layout: (object box inside the 1024 canvas as fractions x0, y0, x1, y1) - statues cut at the waist get room below
ISO_LAYOUT = {
    'GD1-KINGSTATUE': (0.22, 0.02, 0.78, 0.72), 'GD2-GUARDIAN': (0.18, 0.02, 0.82, 0.68), 'GD3-MOURNER': (0.12, 0.05, 0.88, 0.85),
    'GD2-THRONE': (0.06, 0.12, 0.94, 0.88), 'GD1-CROWNBRAZIER': (0.12, 0.08, 0.88, 0.78), 'GD2-COLUMN': (0.2, 0.04, 0.8, 0.96),
    'GD3-COLOSSUS': (0.08, 0.08, 0.92, 0.86), 'GD4-ALTAR': (0.06, 0.1, 0.94, 0.9), 'GD4-SOULCRYSTAL': (0.16, 0.02, 0.84, 0.96),
}
ISO2 = (' Exactly one object alone on a seamless plain flat neutral grey studio backdrop, the complete object from top to bottom '
        'including its base, no walls, no architecture, no floor scene, no other objects, no frame, soft even light, '
        'clean silhouette, three-quarter front view.')
FULL = {'GD1-KINGSTATUE': ' Full figure standing on a square carved stone plinth, legs and feet visible.',
        'GD2-GUARDIAN': ' Full figure standing on a square carved stone plinth, legs, armoured greaves and feet visible.',
        'GD3-MOURNER': ' The whole seated figure and the stone block it sits on.',
        'GD2-THRONE': ' Only the throne itself on a low three-step stone dais, ice crystals attached to the throne, no hall.',
        'GD2-COLUMN': ' One complete column with base and capital.', 'GD4-SOULCRYSTAL': ' The whole crystal and its cage, short chain stubs at the top.'}


def iso_canvas(i):
    from PIL import Image, ImageDraw, ImageFilter
    board, box, _, _ = JOBS[i]
    im = Image.open(board).convert('RGB').crop(box)
    x0, y0, x1, y1 = ISO_LAYOUT[i]
    W = H = 1024
    bw, bh = (x1 - x0) * W, (y1 - y0) * H
    s = min(bw / im.width, bh / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    ox = round(x0 * W + (bw - im.width) / 2); oy = round(y0 * H + (bh - im.height) / 2)
    canvas = Image.new('RGB', (W, H), (122, 122, 124))
    mask = Image.new('L', im.size, 0)
    ImageDraw.Draw(mask).ellipse((im.width * 0.08, im.height * 0.02, im.width * 0.92, im.height * 1.1), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(min(im.size) * 0.07))
    canvas.paste(im, (ox, oy), mask)
    CROPS.mkdir(parents=True, exist_ok=True)
    p = CROPS / f'{i}_iso.png'
    canvas.save(p)
    return p


# v3: smaller placement and stronger denoise for the two objects v2 could not separate from the board scene
ISO_V3 = {'GD2-GUARDIAN': ((0.3, 0.03, 0.7, 0.5), 0.86), 'GD2-COLUMN': ((0.32, 0.06, 0.68, 0.7), 0.84)}


def iso(ids, tag='v2'):
    if tag == 'v3':
        for i, (lay, _) in ISO_V3.items():
            ISO_LAYOUT[i] = lay
        ids = [i for i in ids if i in ISO_V3]
    ids = [i for i in ids if i in ISO_LAYOUT]
    OUT.mkdir(parents=True, exist_ok=True); LOG.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'refs.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    todo = [(i, k) for i in ids for k in range(2) if not (OUT / f'{i}_{tag}_s{k}.png').exists()]
    if not todo:
        print('nothing to do'); return
    srcs = {i: iso_canvas(i) for i in ids}
    with gpu_guard.heavy_job('flux', 'u09_refs_iso', min_commit_gb=3.0, min_vram_gb=6.0,
                             meta=dict(model='flux1-schnell-fp8', ids=ids, images=len(todo))) as job:
        for i, k in todo:
            board, box, _, prompt = JOBS[i]
            out = OUT / f'{i}_{tag}_s{k}.png'
            dn = ISO_V3[i][1] if tag == 'v3' else 0.78
            seed = (929000 if tag == 'v3' else 919000) + list(JOBS).index(i) * 1013 + k * 137
            full = prompt + FULL.get(i, '') + ISO2 + STYLE
            wf = i2i_graph(srcs[i], full, seed, dn)
            prefix = f'DS_factory/U09/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            t0 = time.time()
            files = submit(wf, prefix, 1200, LOG / 'last-job.json')
            shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
            rec = dict(id=out.stem, job=i, mode=f'i2i-iso-{tag}', model='flux1-schnell-fp8.safetensors', steps=4, seed=seed, denoise=dn,
                       prompt=full, source=f'{board.name} crop {list(box)} on grey canvas {list(ISO_LAYOUT[i])} (GD board, owner-provided)',
                       sha256=sha256(out.read_bytes()).hexdigest(), seconds=round(time.time() - t0, 1), paid_pln=0,
                       status='ART REVIEW REQUIRED')
            ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
            write(ledger_path, ledger)
            print(rec['id'], rec['seconds'], 's', flush=True)
        job['meta']['done'] = len(todo)
    (LOG / 'last-job.json').unlink(missing_ok=True)
    free_models()


def run(ids):
    OUT.mkdir(parents=True, exist_ok=True); LOG.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'refs.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    seeds = 2
    todo = [(i, k) for i in ids for k in range(seeds) if not (OUT / f'{i}_s{k}.png').exists()]
    if not todo:
        print('nothing to do')
        return
    with gpu_guard.heavy_job('flux', 'u09_refs', min_commit_gb=3.0, min_vram_gb=6.0,
                             meta=dict(model='flux1-schnell-fp8', ids=ids, images=len(todo))) as job:
        for i, k in todo:
            board, box, denoise, prompt = JOBS[i]
            src = CROPS / f'{i}.png'
            out = OUT / f'{i}_s{k}.png'
            seed = 909000 + list(JOBS).index(i) * 1013 + k * 137
            wf = i2i_graph(src, prompt + ISO + STYLE, seed, denoise)
            prefix = f'DS_factory/U09/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            t0 = time.time()
            files = submit(wf, prefix, 1200, LOG / 'last-job.json')
            png = next(f for f in files if f.suffix == '.png')
            shutil.copyfile(png, out)
            rec = dict(id=out.stem, job=i, mode='i2i', model='flux1-schnell-fp8.safetensors', steps=4, seed=seed, denoise=denoise,
                       prompt=prompt + ISO + STYLE, source=f'{board.name} crop {list(box)} (GD board, owner-provided)',
                       sha256=sha256(out.read_bytes()).hexdigest(), seconds=round(time.time() - t0, 1), paid_pln=0,
                       status='ART REVIEW REQUIRED')
            ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
            write(ledger_path, ledger)
            print(rec['id'], rec['seconds'], 's', flush=True)
        job['meta']['done'] = len(todo)
    (LOG / 'last-job.json').unlink(missing_ok=True)
    free_models()


if __name__ == '__main__':
    {'crops': lambda: crops(), 'run': lambda: run(sys.argv[2:] or list(JOBS)),
     'iso': lambda: iso(sys.argv[2:] or list(ISO_LAYOUT)), 'iso3': lambda: iso(sys.argv[2:] or list(ISO_V3), 'v3')}[sys.argv[1]]()

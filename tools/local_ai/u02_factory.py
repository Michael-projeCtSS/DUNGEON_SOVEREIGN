"""U02 · local generation for neutral race bases, production item references and culture concepts.

python tools/local_ai/u02_factory.py neutral [--only orc_m,troll] [--take 1]   FLUX img2img from the private race pack
python tools/local_ai/u02_factory.py mesh --only orc_m [--take 1]              Pixal3D from the selected neutral front
python tools/local_ai/u02_factory.py items [--only EQ-H2-CHEST]                FLUX item reference (isolated, front)
python tools/local_ai/u02_factory.py itemmesh --only EQ-H2-CHEST               Pixal3D from the item reference
python tools/local_ai/u02_factory.py concepts [--only CU-1]                    FLUX culture concepts (public)
python tools/local_ai/u02_factory.py da1fix                                    local repaint of the DA-1 gate symbol

Everything runs on the local ComfyUI (FLUX.1 Schnell FP8, Pixal3D). Paid API cost: 0.
Neutral fronts are derived from the private reference pack, so they stay in .local/u02 (never in Git).
Every call is recorded with seed, prompt, workflow, time and SHA-256.
"""
import argparse
import copy
import json
import shutil
from hashlib import sha256
from uuid import uuid4
from PIL import Image, ImageDraw, ImageFilter
from asset_factory import COMFY, ROOT, exclusive, graph, input_set, read, request, submit, validate, write

PACK = ROOT / '.local/refs/DS_RACE_REFERENCE_PACK/02_front_inputs'
LOCAL = ROOT / '.local/u02'
REPORT = ROOT / 'reports/U02'

BASE = ('full body character base model reference, single character, strict front view, symmetrical pose, '
        'shaved smooth bald scalp, clean-shaven smooth face, smooth unmarked even skin, bare wrists, bare forearms, '
        'bare ankles, bare feet, plain simple dark grey cloth shorts, open relaxed hands with separated fingers, '
        'neutral expression, even soft studio lighting, plain empty light parchment background, hand-painted '
        'heroic fantasy game art, strong readable silhouette, clean anatomy')
TPOSE = ', T-pose, both arms straight out horizontally at shoulder height, palms facing down'
APOSE = ', A-pose, arms straight and angled 40 degrees down away from the body, palms facing the thighs'

# key: (pack source, denoise, extra prompt, pose)
NEUTRAL = {
    'orc_m': ('orc.png', 0.86, 'adult male orc, olive green skin, massive heavy muscular build, very broad shoulders and '
              'thick neck, heavy brow ridge, short protruding lower tusks, small pointed ears', TPOSE),
    'orc_f': ('orc.png', 0.93, 'adult woman orc, female orc warrior woman, olive green skin, powerful athletic feminine body, '
              'breasts covered by a plain dark grey cloth chest band, narrow waist, wide hips, strong shoulders and arms, '
              'feminine face with full lips and small lower tusks, small pointed ears', TPOSE),
    # male orc re-composed from the neutral female A-pose (Pixal3D read the T-pose hands as reaching forward)
    'orc_m_a': ('@neutral/orc_f_t3.png', 0.80, 'adult male orc, olive green skin, massive heavy muscular male build, '
                'very broad shoulders, thick neck, flat muscular male chest, heavy brow ridge, short protruding lower '
                'tusks, small pointed ears, plain dark grey cloth shorts', APOSE),
    'troll': ('troll.png', 0.86, 'adult male troll, teal blue skin, very tall and lanky, long arms with large hands and '
              'long fingers, slightly hunched forward shoulders, long pointed ears swept sideways, long nose, large '
              'upward curved lower tusks, digitigrade-like big three-toed feet', TPOSE),
    'dwarf': ('dwarf.png', 0.88, 'adult male dwarf, ruddy tan skin, short and very stocky, enormous barrel chest, thick '
              'massive arms and huge hands, short thick legs, big round nose, beardless chin and bare chest, shaved bald head', TPOSE),
    'high_elf': ('human.png', 0.88, 'adult male high elf, fair warm skin, tall slender elegant athletic build, long '
                 'pointed ears swept back, high cheekbones, narrow refined face, lean defined muscles, noble posture, '
                 'not fairy-like', TPOSE),
    'dark_elf': ('ash_elf.png', 0.86, 'adult female dark elf, pale violet skin, tall athletic toned build, long pointed '
                 'ears, sharp angular face, high cheekbones, glowing pale eyes, plain dark grey cloth chest band', APOSE),
    'goblin': ('goblin.png', 0.86, 'adult male goblin, yellow-green skin, short and wiry, oversized head, huge long '
               'pointed ears, large hooked nose, wide grin with small sharp teeth, long thin fingers, skinny limbs, '
               'big feet', TPOSE),
}

# Hand-measured regions (source pixel coordinates) painted with sampled skin colour before img2img, so the sampler
# repaints a bald head / bare chin / bare wrists instead of copying hair, beards and wraps. (skin sample, ellipses, rects)
PREFILL = {
    'orc_m': ((312, 125), [(283, 36, 336, 96)], [(86, 166, 142, 212), (490, 166, 546, 212)]),
    'dwarf': ((150, 170), [(203, 34, 300, 92), (200, 96, 302, 252)], [(60, 140, 106, 190), (432, 140, 478, 190)]),
    'troll': ((410, 175), [(330, 58, 384, 236), (436, 58, 460, 200), (378, 56, 446, 100)], [(225, 160, 290, 200), (555, 160, 620, 200)]),
    'goblin': ((240, 175), [(193, 36, 292, 106)], [(110, 205, 150, 240), (390, 205, 430, 240)]),
    'high_elf': ((290, 160), [(248, 42, 320, 82), (246, 58, 266, 116), (302, 58, 322, 116), (268, 84, 302, 112)], [(96, 132, 136, 160), (440, 132, 480, 160)]),
}

ITEM = ('single isolated game equipment piece, production reference for 3D modeling, strict front orthographic view, '
        'centered, whole object visible, no character, no body, no mannequin, no text, no logo, plain flat light '
        'grey background, even studio lighting, hand-painted heroic fantasy game art, readable chunky shapes')
ITEMS = {
    'EQ-H2-CHEST': 'heavy orc breastplate armour torso piece only, hollow inside, green-patinated bronze plates with '
                   'riveted iron edges, thick leather straps at the sides, small horn spikes on the collar',
    'EQ-H2-CHEST-T1': 'crude orc breastplate armour torso piece only, hollow inside, rough dented plain iron plates '
                      'tied with leather cords, simple flat shape, few rivets',
    'EQ-H2-SHOULDER': 'one massive orc pauldron shoulder armour piece only, layered curved green-patinated bronze '
                      'plates with a short curved horn, riveted iron rim, seen from the front',
    'EQ-H2-HELM': 'orc war helmet only, hollow, green-patinated bronze dome with two short curved horns, iron '
                  'cheek guards, open face',
    # take 1 produced a mace-like stick without a blade; take 2 names the axe head shape explicitly
    'EQ-W1-AXE': 'single orc battle axe only, standing upright, a huge wide crescent-shaped steel axe head mounted '
                 'at the top of the handle and sticking out to the right side, short thick wooden handle wrapped '
                 'with red leather strips, iron pommel, flat side view of the whole axe',
    'EQ-W1-SHIELD': 'round orc shield only, front face, thick wooden planks bound by an iron rim, central iron boss '
                    'with a short spike, red leather trim, no emblem',
}

STYLE = ('. Hand-painted heroic fantasy strategy game concept art, painterly brushwork, chunky stylised '
         'architecture, strong silhouettes, warm key light and cool accent, readable shapes, no text, no letters, '
         'no logo, no watermark')
CONCEPTS = {
    'CU-1': 'Jungle troll settlement on stilts over a misty turquoise swamp, tall thatched huts with carved tusk '
            'ornaments, rope bridges, giant mangrove roots, ritual torches, wide establishing view',
    'CU-2': 'Dwarven mountain fortress carved into a granite cliff, enormous square gate with geometric bronze '
            'reliefs, forge chimneys glowing orange, snowy peaks, stone bridges over a chasm, wide establishing view',
    'CU-3': 'High elf city of white marble and gold, slender curved towers with leaf-shaped domes, crystal spires '
            'glowing soft blue, autumn red trees, elegant arched bridges over waterfalls, wide establishing view',
    'CU-4': 'Interior of a flooded dwarven deep-mine dungeon, massive square stone pillars with bronze bands, mine '
            'cart rails, collapsed forge machinery, orange lava light against cold blue water, top-down three '
            'quarter game view of a playable dungeon room',
}


DENOISE = None  # --denoise override for the neutral stage


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def nodes_for(run):
    found = {}
    for kind in sorted({n['class_type'] for n in run.values()}):
        found.update(request('/object_info/' + kind))
    return found


def seconds(job):
    events = dict(job['history']['status']['messages'])
    return (events['execution_success']['timestamp'] - events['execution_start']['timestamp']) / 1000


def flux(prompt, seed, size, prefix, record, image=None, denoise=1.0, steps=4):
    """txt2img, or img2img when image (a ComfyUI input token) is given."""
    run = graph('flux_concept_api.json')
    run['2']['inputs']['text'] = prompt
    run['5']['inputs'].update(seed=seed, steps=steps, denoise=denoise)
    if image:
        run['10'] = {'class_type': 'LoadImage', 'inputs': {'image': image}}
        run['11'] = {'class_type': 'ImageScale', 'inputs': {'image': ['10', 0], 'upscale_method': 'lanczos',
                                                            'width': size[0], 'height': size[1], 'crop': 'disabled'}}
        run['12'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['11', 0], 'vae': ['1', 2]}}
        run['5']['inputs']['latent_image'] = ['12', 0]
        del run['4']
    else:
        run['4']['inputs'].update(width=size[0], height=size[1])
    run['7']['inputs']['filename_prefix'] = prefix
    validate(run, nodes_for(run))
    files = submit(run, prefix, 600, record)
    return next(f for f in files if f.suffix == '.png'), read(record)


def fit16(w, h, long_side=1024):
    s = long_side / max(w, h)
    return int(w * s) // 16 * 16, int(h * s) // 16 * 16


def ledger_add(path, rec, key='id'):
    rows = read(path) if path.exists() else []
    rows = [r for r in rows if not (r[key] == rec[key] and r.get('take') == rec.get('take'))] + [rec]
    write(path, rows)


def neutral(only, take):
    out = LOCAL / 'neutral'
    out.mkdir(parents=True, exist_ok=True)
    for i, (key, (src, den, extra, pose)) in enumerate(NEUTRAL.items()):
        if only and key not in only:
            continue
        im = Image.open(LOCAL / src[1:] if src.startswith('@') else PACK / src).convert('RGB')
        if key in PREFILL and take in (4, 6, 7):
            (sx, sy), ellipses, rects = PREFILL[key]
            skin = im.crop((sx - 4, sy - 4, sx + 4, sy + 4)).resize((1, 1), Image.Resampling.BOX).getpixel((0, 0))
            mask = Image.new('L', im.size, 0)
            md = ImageDraw.Draw(mask)
            for b in ellipses:
                md.ellipse(b, fill=255)
            for b in rects:
                md.rectangle(b, fill=255)
            mask = mask.filter(ImageFilter.GaussianBlur(4))
            im = Image.composite(Image.new('RGB', im.size, skin), im, mask)
            im.save(out / f'{key}_t{take}_prefill.png')
        size = fit16(*im.size)
        token = f'DS_U02_{key}_{uuid4().hex[:8]}.png'
        im.save(COMFY / 'input' / token)
        seed = 820000 + i * 31 + take * 1000
        prompt = extra + ', ' + BASE + pose
        if key in PREFILL and take in (4, 6, 7):
            den = 0.72
        if DENOISE is not None:
            den = DENOISE
        png, job = flux(prompt, seed, size, f'DS_factory/U02/{key}_{uuid4().hex[:8]}', out / 'last-job.json',
                        image=token, denoise=den, steps=8)
        dest = out / f'{key}_t{take}.png'
        shutil.copyfile(png, dest)
        rec = dict(id=key, take=take, source=f'DS_RACE_REFERENCE_PACK/02_front_inputs/{src}',
                   mode='img2img+prefill' if (key in PREFILL and take in (4, 6, 7)) else 'img2img',
                   denoise=den, seed=seed, steps=8, size=list(size), prompt=prompt, model='flux1-schnell-fp8.safetensors',
                   seconds=seconds(job), sha256=digest(dest), paid_pln=0)
        ledger_add(out / 'neutral.json', rec)
        print(key, take, rec['seconds'], 's', flush=True)
    (out / 'last-job.json').unlink(missing_ok=True)


def pixal(src_png, work, tag, hq=False, trellis=False):
    work.mkdir(parents=True, exist_ok=True)
    token = f'DS_U02_{tag}_{uuid4().hex[:8]}.png'
    Image.open(src_png).convert('RGB').save(work / 'input.png')
    shutil.copyfile(work / 'input.png', COMFY / 'input' / token)
    run = graph('pixal3d_chest_api.json')
    input_set(run, '122', 'image', token, 'LoadImage')
    prefix = f'DS_factory/U02/{tag}_{uuid4().hex[:8]}'
    input_set(run, '322', 'filename_prefix', prefix)
    if trellis:  # plain TRELLIS2 conditioning (no MoGe pixel alignment): canonical limb depth for T-poses
        input_set(run, '316', 'value', True)
    if hq:  # 2048 atlas baked from the voxel colour field + dense 120k source for baking onto the retopo mesh
        input_set(run, '288', 'value', 2048)
        for node in ('261', '233', '224'):
            input_set(run, node, 'resolution', 2048)
        input_set(run, '186', 'target_face_count', 120000)
    validate(run, nodes_for(run))
    files = submit(run, prefix, 2400, work / 'job.json')
    shutil.copyfile(next(f for f in files if f.suffix == '.glb'), work / 'raw.glb')
    job = read(work / 'job.json')
    rec = dict(id=tag, workflow='pixal3d_chest_api.json', model='pixal3d_int8_convrot.safetensors',
               seconds=seconds(job), input_sha256=digest(work / 'input.png'), raw_sha256=digest(work / 'raw.glb'),
               raw_bytes=(work / 'raw.glb').stat().st_size, prompt_id=job['prompt_id'], paid_pln=0,
               texture=2048 if hq else 1024, target_faces=120000 if hq else 30000,
               conditioning='trellis2' if trellis else 'pixal3d')
    write(work / 'generation.json', rec)
    print(tag, rec['seconds'], 's', flush=True)
    return rec


def mesh(only, take, hq=False, trellis=False):
    for key in only:
        work = LOCAL / 'races' / (key + ('_trellis' if trellis else ''))
        pixal(LOCAL / 'neutral' / f'{key}_t{take}.png', work, key, hq, trellis)


def items(only, take):
    out = REPORT / 'items'
    out.mkdir(parents=True, exist_ok=True)
    for i, (key, text) in enumerate(ITEMS.items()):
        if only and key not in only:
            continue
        seed = 830000 + i * 29 + take * 1000
        png, job = flux(text + ', ' + ITEM, seed, (1024, 1024), f'DS_factory/U02/{key}_{uuid4().hex[:8]}',
                        LOCAL / 'last-job.json')
        dest = out / f'{key}.png'
        shutil.copyfile(png, dest)
        ledger_add(REPORT / 'data/items.json', dict(id=key, take=take, seed=seed, steps=4, size=[1024, 1024],
                   prompt=text + ', ' + ITEM, model='flux1-schnell-fp8.safetensors', seconds=seconds(job),
                   sha256=digest(dest), paid_pln=0))
        print(key, seconds(job), 's', flush=True)


def itemmesh(only, take):
    for key in only:
        pixal(REPORT / 'items' / f'{key}.png', LOCAL / 'items' / key, key)


def concepts(only, take):
    out = REPORT / 'concepts'
    out.mkdir(parents=True, exist_ok=True)
    for i, (key, text) in enumerate(CONCEPTS.items()):
        if only and key not in only:
            continue
        seed = 840000 + i * 23 + take * 1000
        png, job = flux(text + STYLE, seed, (1344, 768), f'DS_factory/U02/{key}_{uuid4().hex[:8]}',
                        LOCAL / 'last-job.json')
        dest = out / f'{key}.png'
        shutil.copyfile(png, dest)
        ledger_add(REPORT / 'data/concepts.json', dict(id=key, take=take, seed=seed, steps=4, size=[1344, 768],
                   prompt=text + STYLE, model='flux1-schnell-fp8.safetensors', seconds=seconds(job),
                   sha256=digest(dest), paid_pln=0))
        print(key, seconds(job), 's', flush=True)


def da1fix(only, take, box=(0, 0, 0, 0)):
    """Repaint only the region of DA-1 that holds the accidental symbol; the rest of the board is untouched."""
    src = ROOT / '.local/u01/concepts-png/DA-1.png'
    im = Image.open(src).convert('RGB')
    x0, y0, x1, y1 = json.loads((LOCAL / 'da1_box.json').read_text())['box']
    pad = 48
    crop_box = (max(0, x0 - pad), max(0, y0 - pad), min(im.width, x1 + pad), min(im.height, y1 + pad))
    crop = im.crop(crop_box)
    # fill the symbol with the surrounding wall colour so the sampler does not redraw it
    d = ImageDraw.Draw(crop)
    fill = crop.resize((1, 1), Image.Resampling.BOX).getpixel((0, 0))
    d.rectangle((pad, pad, crop.width - pad, crop.height - pad), fill=fill)
    crop = crop.filter(ImageFilter.GaussianBlur(6))
    size = (512, 512)
    token = f'DS_U02_da1_{uuid4().hex[:8]}.png'
    crop.resize(size).save(COMFY / 'input' / token)
    prompt = ('carved dark red basalt stone wall above a fortress gate, rough masonry blocks, warm lava glow, '
              'hand-painted heroic fantasy game art, no symbol, no cross, no emblem, no text')
    seed = 850000 + take
    png, job = flux(prompt, seed, size, f'DS_factory/U02/da1_{uuid4().hex[:8]}', LOCAL / 'last-job.json',
                    image=token, denoise=0.7, steps=8)
    patch = Image.open(png).convert('RGB').resize((crop_box[2] - crop_box[0], crop_box[3] - crop_box[1]))
    mask = Image.new('L', patch.size, 0)
    ImageDraw.Draw(mask).rectangle((pad // 2, pad // 2, patch.width - pad // 2, patch.height - pad // 2), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(pad // 3))
    im.paste(patch, crop_box[:2], mask)
    (REPORT / 'concepts').mkdir(parents=True, exist_ok=True)
    dest = REPORT / 'concepts/DA-1-v2.png'
    im.save(dest)
    ledger_add(REPORT / 'data/concepts.json', dict(id='DA-1-v2', take=take, base='U01 DA-1', region=list(crop_box),
               seed=seed, steps=8, denoise=0.7, prompt=prompt, model='flux1-schnell-fp8.safetensors',
               seconds=seconds(job), sha256=digest(dest), paid_pln=0))
    print('DA-1-v2', seconds(job), 's')


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('stage', choices=['neutral', 'mesh', 'items', 'itemmesh', 'concepts', 'da1fix'])
    p.add_argument('--only', default='')
    p.add_argument('--take', type=int, default=1)
    p.add_argument('--denoise', type=float, default=None)
    p.add_argument('--trellis', action='store_true', help='mesh stage: TRELLIS2 conditioning instead of Pixal3D')
    p.add_argument('--hq', action='store_true', help='mesh stage: 2048 atlas and 120k source faces')
    a = p.parse_args()
    only = [x.strip() for x in a.only.split(',') if x.strip()]
    DENOISE = a.denoise
    with exclusive():
        if a.stage == 'mesh':
            mesh(only, a.take, a.hq, a.trellis)
        else:
            globals()[a.stage](only, a.take)

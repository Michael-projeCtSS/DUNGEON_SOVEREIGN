"""U03 · neutral race bases: single-body production references (FLUX Schnell) and meshes (Pixal3D / TRELLIS.2).

python tools/local_ai/u03_factory.py tile  --base orc_m                       crop the GD concept figure (2D prep only)
python tools/local_ai/u03_factory.py ref   --base orc_m --mode tile|human|txt --seeds 4 [--denoise 0.72] [--take 1]
python tools/local_ai/u03_factory.py refine --base orc_m --src <png> [--denoise 0.3] [--seeds 2]
python tools/local_ai/u03_factory.py mesh  --base orc_m --src <png> [--faces 30000] [--tex 1024] [--trellis] [--tag t1]

Rules (U03 brief): concept tiles are never sent to Pixal3D; they only seed a separate full-body 2D reference.
U01 originals are not run through img2img. Neutral bases are generated bald, beardless, unmarked, in plain cloth.
Everything runs on the local ComfyUI (FLUX.1 Schnell FP8, Pixal3D, TRELLIS.2). Paid API cost: 0.
References derive from the private V2 pack, so all outputs stay in .local/u03 (never in Git).
Every call is logged with seed, prompt, workflow, time and SHA-256.
"""
import argparse
import shutil
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))   # embedded ComfyUI python ignores the script folder
from hashlib import sha256
from uuid import uuid4
from PIL import Image, ImageFilter
import numpy as np
from asset_factory import COMFY, ROOT, exclusive, graph, input_set, read, request, submit, validate, write

PACK = ROOT / '.local/u03/pack_v2/DS_RACE_REFERENCE_PACK_V2'
LOCAL = ROOT / '.local/u03'
GREY = (158, 160, 164)
LONG = 1024

STYLE = ('single full body character base model reference, one character only, strict orthographic front view, '
         'perfectly symmetrical pose, whole body visible from top of head to soles of feet, both hands and both feet '
         'fully visible, fingers clearly separated, arms not touching the torso, shaved smooth bald scalp, no hair, '
         'no beard, no eyebrows piercings, smooth unmarked skin, no scars, no tattoos, no jewelry, no armor, no '
         'accessories, bare wrists, bare forearms, bare shins and ankles, barefoot, neutral calm expression, even soft studio lighting, plain empty flat light grey '
         'background, no text, no logo, no frame, painterly hand-painted stylized heroic fantasy game art, '
         'high detail, clean believable anatomy')
TPOSE = ', T-pose, both arms straight out horizontally at shoulder height, palms facing down'
APOSE = ', A-pose, arms straight and angled 35 degrees down away from the body, palms facing the thighs'
M_CLOTH = ', wearing only plain simple dark brown cloth shorts'
F_CLOTH = ', wearing only a plain simple dark brown strapless cloth chest band and plain dark brown cloth shorts'

# base -> (race folder, side of the concept pair, prompt, pose, default mode)
BASES = {
    'human_m': ('01_human', 0, 'adult human man, athletic muscular build, warm tan skin, five fingers', TPOSE, 'candidate'),
    'human_f': ('01_human', 1, 'adult human woman, athletic toned feminine build, warm tan skin', TPOSE, 'candidate'),
    'orc_m': ('02_orc', 0, 'adult male orc, matte olive green skin, massive heavy muscular build, very broad shoulders, '
              'massive thick neck and heavy square jaw, two short lower tusks protruding from the lower lip, heavy brow '
              'ridge, small pointed ears, broad torso, large hands with five thick fingers', TPOSE, 'tile'),
    'orc_f': ('02_orc', 1, 'adult female orc woman, matte olive green skin, strong athletic muscular feminine build, '
              'broad shoulders, defined arms, narrow waist, wide hips, feminine face with strong jaw and two small lower '
              'tusks, small pointed ears', TPOSE, 'tile'),
    'undead_m': ('03_undead', 0, 'adult male undead, gaunt emaciated withered body, dry desiccated grey-mauve skin '
                 'tight over bones, visible ribs and collarbones, sunken cheeks, hollow eye sockets with faint pale '
                 'glowing eyes, lipless grim mouth, long thin bony fingers, not a bare skeleton', TPOSE, 'tile'),
    'undead_f': ('03_undead', 1, 'adult female undead woman, gaunt emaciated withered feminine body, dry desiccated '
                 'grey-mauve skin tight over bones, visible collarbones, sunken cheeks, hollow eyes with faint pale glow, '
                 'long thin bony fingers, not a bare skeleton', TPOSE, 'tile'),
    'werewolf_m': ('04_werewolf', 0, 'adult male werewolf, anthropomorphic wolf beast, full wolf head with long wolf '
                   'muzzle and snout, wolf ears, sharp fangs, thick grey fur covering the whole body, powerful hunched '
                   'muscular build, clawed hands with five fingers, digitigrade wolf legs with clawed paws', APOSE, 'tile'),
    'werewolf_f': ('04_werewolf', 1, 'adult female werewolf, anthropomorphic she-wolf beast, full wolf head with long wolf '
                   'muzzle and snout, wolf ears, fangs, grey fur covering the whole body, lean athletic feminine build, '
                   'clawed hands with five fingers, digitigrade wolf legs with clawed paws', APOSE, 'tile'),
    'troll_m': ('05_troll', 0, 'adult male troll, matte teal blue skin, very tall and lanky with long arms, large hands '
                'with long fingers, long pointed ears swept sideways, long prominent nose, two large upward curved lower '
                'tusks, wiry muscles, large feet', TPOSE, 'tile'),
    'troll_f': ('05_troll', 1, 'adult female troll woman, matte teal blue skin, tall slender lanky feminine build with '
                'long arms and long fingers, long pointed ears swept sideways, long nose, two small upward lower tusks',
                TPOSE, 'tile'),
    'dwarf_m': ('06_dwarf', 0, 'adult male dwarf, ruddy tan skin, short and very stocky, enormous barrel chest, thick '
                'massive arms and huge hands, short thick legs, big round nose, clean-shaven beardless chin', TPOSE, 'tile'),
    'dwarf_f': ('06_dwarf', 1, 'adult female dwarf woman, ruddy tan skin, short stocky sturdy feminine build, broad '
                'shoulders, strong arms, wide hips, short thick legs, round friendly face', TPOSE, 'tile'),
    'high_elf_m': ('07_high_elf', 0, 'adult male high elf, fair warm skin, tall slender elegant athletic build, long '
                   'pointed ears swept back, high cheekbones, narrow refined face, lean defined muscles', TPOSE, 'tile'),
    'high_elf_f': ('07_high_elf', 1, 'adult female high elf woman, fair warm skin, tall slender elegant feminine build, '
                   'long pointed ears swept back, high cheekbones, refined graceful face', TPOSE, 'tile'),
    'dark_elf_m': ('08_dark_elf', 0, 'adult male dark elf, matte pale violet-grey skin, tall athletic build, long pointed '
                   'ears, sharp angular face, high cheekbones, pale glowing eyes', TPOSE, 'tile'),
    'dark_elf_f': ('08_dark_elf', 1, 'adult female dark elf woman, matte pale violet-grey skin, tall athletic toned '
                   'feminine build, long pointed ears, sharp angular face, pale glowing eyes', TPOSE, 'tile'),
    'goblin_m': ('09_goblin', 0, 'adult male goblin, yellow-green skin, short wiry agile build, large head, huge long '
                 'pointed ears, large hooked nose, long thin fingers, skinny limbs, big feet', TPOSE, 'tile'),
    'goblin_f': ('09_goblin', 1, 'adult female goblin woman, yellow-green skin, short wiry agile feminine build, large '
                 'head, huge long pointed ears, pointed nose, long thin fingers, big feet', TPOSE, 'tile'),
    'minotaur_m': ('10_minotaur', 0, 'adult male minotaur, full bull head with bovine muzzle and nostrils, two large '
                   'curved horns, short brown fur over the whole body, massive muscular build, hands with five fingers, '
                   'digitigrade bull legs ending in cloven hooves', APOSE, 'tile'),
    'minotaur_f': ('10_minotaur', 1, 'adult female minotaur, full cow head with bovine muzzle and nostrils, two curved '
                   'horns, short brown fur over the whole body, strong athletic feminine build, hands with five fingers, '
                   'digitigrade legs ending in cloven hooves', APOSE, 'tile'),
    'gnome_m': ('11_gnome', 0, 'adult male gnome, very short adult with large head and large nose, big pointed ears, '
                'pale pink-tan skin, compact proportions, adult face, not a child, clean-shaven', TPOSE, 'tile'),
    'gnome_f': ('11_gnome', 1, 'adult female gnome woman, very short adult with large head, big pointed ears, pale '
                'pink-tan skin, compact feminine proportions, adult face, not a child', TPOSE, 'tile'),
    'ogre_m': ('12_ogre', 0, 'adult male ogre, monumental huge heavy body, enormous round belly and thick limbs, small '
               'head with massive underbite jaw and small lower tusks, pale tan-grey skin, huge hands and feet', APOSE, 'tile'),
    'ogre_f': ('12_ogre', 1, 'adult female ogre woman, monumental heavy feminine body, broad hips, thick strong limbs, '
               'heavy jaw with small lower tusks, pale tan-grey skin, huge hands and feet', APOSE, 'tile'),
}


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def seconds(job):
    events = dict(job['history']['status']['messages'])
    return (events['execution_success']['timestamp'] - events['execution_start']['timestamp']) / 1000


def nodes_for(run):
    found = {}
    for kind in sorted({n['class_type'] for n in run.values()}):
        found.update(request('/object_info/' + kind))
    return found


def ledger_add(path, rec):
    rows = read(path) if path.exists() else []
    write(path, rows + [rec])


def fit16(w, h, long_side=1024):
    s = long_side / max(w, h)
    return int(w * s) // 16 * 16, int(h * s) // 16 * 16


def flux(prompt, seed, size, prefix, record, image=None, denoise=1.0, steps=4):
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


def matte(im, tag):
    """Foreground mask from the local BiRefNet node (the panels have vignetted, uneven backgrounds)."""
    token = f'DS_U03_matte_{tag}_{uuid4().hex[:8]}.png'
    im.save(COMFY / 'input' / token)
    prefix = f'DS_factory/U03/matte_{tag}_{uuid4().hex[:8]}'
    run = {'1': {'class_type': 'LoadImage', 'inputs': {'image': token}},
           '2': {'class_type': 'LoadBackgroundRemovalModel', 'inputs': {'bg_removal_name': 'birefnet.safetensors'}},
           '3': {'class_type': 'RemoveBackground', 'inputs': {'bg_removal_model': ['2', 0], 'image': ['1', 0]}},
           '4': {'class_type': 'MaskToImage', 'inputs': {'mask': ['3', 0]}},
           '5': {'class_type': 'SaveImage', 'inputs': {'images': ['4', 0], 'filename_prefix': prefix}}}
    validate(run, nodes_for(run))
    rec = LOCAL / 'refs' / 'last-matte.json'
    files = submit(run, prefix, 300, rec)
    rec.unlink(missing_ok=True)
    return Image.open(next(f for f in files if f.suffix == '.png')).convert('L').resize(im.size)


def tile(base, mirror=None):
    """GD concept figure from the T-pose panel, matted onto flat grey, on a square canvas (2D prep only).

    The panel holds M and F side by side (their hands may nearly touch): the split is the emptiest column between
    35% and 75% of the width; the title band, emblem and height legend are painted out before matting."""
    folder, side = BASES[base][0], BASES[base][1]
    src = Image.open(PACK / '01_RASY' / folder / '01_T_pose_pair_CONCEPT_ONLY.png').convert('RGB')
    im = np.asarray(src).astype(int)
    h, w, _ = im.shape
    bg = np.median(im[int(0.9 * h):, int(0.3 * w):].reshape(-1, 3), 0)
    clean = im.copy()
    clean[:int(0.16 * h)] = bg
    clean[int(0.5 * h):, :int(0.2 * w)] = bg
    from scipy import ndimage
    full = Image.fromarray(clean.astype(np.uint8)).resize((w * 4, h * 4), Image.Resampling.LANCZOS)
    m = np.asarray(matte(full, base)) > 128
    lab, n = ndimage.label(m)
    sizes = ndimage.sum(m, lab, range(1, n + 1))
    big = [i + 1 for i in np.argsort(sizes)[::-1][:2]]
    if len(big) == 2 and sizes[big[1] - 1] > 0.25 * sizes[big[0] - 1]:
        cx = [np.nonzero(lab == i)[1].mean() for i in big]
        m = lab == big[int(np.argsort(cx)[side])]
        cut = None
    else:   # figures touch: split at the emptiest column between them
        cols = m.sum(0).astype(float)
        lo_, hi_ = int(0.35 * m.shape[1]), int(0.75 * m.shape[1])
        cut = lo_ + int(np.argmin(np.convolve(cols, np.ones(9) / 9, 'same')[lo_:hi_]))
        m = m.copy()
        if side == 0:
            m[:, cut:] = False
        else:
            m[:, :cut] = False
        lab, n = ndimage.label(m)
        sizes = ndimage.sum(m, lab, range(1, n + 1))
        m = lab == int(np.argmax(sizes)) + 1
    half = full
    ys, xs = np.nonzero(m)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    mask = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)).crop(box)
    fig = Image.composite(half.crop(box), Image.new('RGB', mask.size, GREY), mask)
    if mirror:   # symmetric T/A-pose: keep the cleaner half of the concept and mirror it (2D prep, no 3D stretching)
        a = np.asarray(fig)
        cx = int(round(np.average(np.nonzero(np.asarray(mask) > 128)[1])))
        half_w = min(cx, a.shape[1] - cx)
        keep = a[:, cx - half_w:cx] if mirror == 'L' else a[:, cx:cx + half_w][:, ::-1]
        fig = Image.fromarray(np.concatenate([keep, keep[:, ::-1]], 1))
    side_px = int(max(fig.size) / 0.9)
    canvas = Image.new('RGB', (side_px, side_px), GREY)
    canvas.paste(fig, ((side_px - fig.width) // 2, (side_px - fig.height) // 2))
    out = LOCAL / 'refs' / base / 'tile.png'
    out.parent.mkdir(parents=True, exist_ok=True)
    canvas.resize((1024, 1024), Image.Resampling.LANCZOS).save(out)
    print(out, fig.size, 'touching-split' if cut else 'components', 'mirror', mirror)
    return out


def prompt_for(base):
    _, side, race, pose, _ = BASES[base]
    return race + (M_CLOTH if side == 0 else F_CLOTH) + pose + ', ' + STYLE


def ref(base, mode, seeds, denoise, take, src=None, steps=8):
    out = LOCAL / 'refs' / base
    out.mkdir(parents=True, exist_ok=True)
    prompt = prompt_for(base)
    token, size = None, (1024, 1024)
    if mode != 'txt':
        if mode == 'tile':
            src = out / 'tile.png' if (out / 'tile.png').exists() else tile(base)
        elif mode == 'human':
            src = PACK / '02_WEJSCIA_3D_KANDYDACI' / ('human_M_standard_front.png' if BASES[base][1] == 0
                                                      else 'human_F_standard_front.png')
        im = Image.open(src).convert('RGB')
        size = fit16(*im.size, long_side=LONG)
        token = f'DS_U03_{base}_{uuid4().hex[:8]}.png'
        im.save(COMFY / 'input' / token)
    for k in range(seeds):
        seed = 930000 + take * 1000 + k * 17 + sum(map(ord, base))
        png, job = flux(prompt, seed, size, f'DS_factory/U03/{base}_{uuid4().hex[:8]}', out / 'last-job.json',
                        image=token, denoise=denoise if token else 1.0, steps=steps if token else 4)
        dest = out / f'{mode}_t{take}_s{k}.png'
        shutil.copyfile(png, dest)
        rec = dict(base=base, file=dest.name, mode=mode, source=str(src.relative_to(ROOT)) if src else None,
                   denoise=denoise if token else 1.0, seed=seed, steps=steps if token else 4, size=list(size),
                   prompt=prompt, model='flux1-schnell-fp8.safetensors', seconds=seconds(job),
                   sha256=digest(dest), paid_pln=0)
        ledger_add(out / 'refs.json', rec)
        print(base, dest.name, rec['seconds'], 's', flush=True)
    (out / 'last-job.json').unlink(missing_ok=True)


def mesh(base, src, faces, tex, trellis, tag):
    work = LOCAL / 'bases' / base / tag
    work.mkdir(parents=True, exist_ok=True)
    token = f'DS_U03_{base}_{uuid4().hex[:8]}.png'
    Image.open(src).convert('RGB').save(work / 'input.png')
    shutil.copyfile(work / 'input.png', COMFY / 'input' / token)
    run = graph('pixal3d_chest_api.json')
    input_set(run, '122', 'image', token, 'LoadImage')
    prefix = f'DS_factory/U03/{base}_{tag}_{uuid4().hex[:8]}'
    input_set(run, '322', 'filename_prefix', prefix)
    if trellis:
        input_set(run, '316', 'value', True)
    input_set(run, '288', 'value', tex)
    for node in ('261', '233', '224'):
        input_set(run, node, 'resolution', tex)
    input_set(run, '186', 'target_face_count', faces)
    validate(run, nodes_for(run))
    files = submit(run, prefix, 2400, work / 'job.json')
    shutil.copyfile(next(f for f in files if f.suffix == '.glb'), work / 'raw.glb')
    job = read(work / 'job.json')
    rec = dict(base=base, tag=tag, workflow='pixal3d_chest_api.json', model='pixal3d_int8_convrot.safetensors',
               conditioning='trellis2' if trellis else 'pixal3d', source=str(src.relative_to(ROOT)),
               seconds=seconds(job), input_sha256=digest(work / 'input.png'), raw_sha256=digest(work / 'raw.glb'),
               raw_bytes=(work / 'raw.glb').stat().st_size, prompt_id=job['prompt_id'], target_faces=faces,
               texture=tex, paid_pln=0)
    write(work / 'generation.json', rec)
    (work / 'job.json').unlink(missing_ok=True)
    print(base, tag, rec['seconds'], 's', flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('cmd', choices=['tile', 'ref', 'refine', 'mesh'])
    p.add_argument('--base', required=True)
    p.add_argument('--mode', default=None)
    p.add_argument('--seeds', type=int, default=4)
    p.add_argument('--denoise', type=float, default=0.72)
    p.add_argument('--take', type=int, default=1)
    p.add_argument('--src', default=None)
    p.add_argument('--faces', type=int, default=30000)
    p.add_argument('--tex', type=int, default=1024)
    p.add_argument('--trellis', action='store_true')
    p.add_argument('--tag', default='t1')
    p.add_argument('--mirror', choices=['L', 'R'], default=None)
    p.add_argument('--long', type=int, default=1024)
    a = p.parse_args()
    LONG = a.long
    with exclusive():
        if a.cmd == 'tile':
            tile(a.base, a.mirror)
        else:
            if a.cmd == 'ref':
                ref(a.base, a.mode or BASES[a.base][4], a.seeds, a.denoise, a.take)
            elif a.cmd == 'refine':
                ref(a.base, 'refine', a.seeds, a.denoise, a.take, src=(ROOT / a.src).resolve())
            else:
                mesh(a.base, (ROOT / a.src).resolve(), a.faces, a.tex, a.trellis, a.tag)

"""U08 · production references (local FLUX.1 Schnell fp8 in ComfyUI, one heavy job via gpu_guard). Paid API cost: 0.

Armor Factory rule (U08 brief §8): first a complete dressed character, then the set, then modular parts. Every hero reference is
img2img over the flat front render of the actual atlas base body (tools/blender/u08_body_front.py), so the dressed reference has
the proportions and bind pose of the body the armour must fit.

Death Sovereign (UNIQUE_FIXED): the accepted master DS3-FINAL_s2_RC stays the authority; we only derive
  * DS-SWORD: the greatsword cut out of the master (tools/art/u08_ds_sword_cut.py), edges and the hidden grip repaired at low denoise;
  * DS-NOSWORD: the master with the sword region repainted (masked sampling), so the body mesh is not fused with the blade.

python tools/local_ai/u08_refs.py run [ID ...]      outputs .local/u08/refs/<ID>_s<k>.png, ledger reports/U08/data/refs.json
"""
import os
import shutil
import sys
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4

os.environ.setdefault('DS_SPRINT', 'U08')
sys.path.insert(0, str(Path(__file__).resolve().parent))
import gpu_guard  # noqa: E402
from asset_factory import COMFY, ROOT, graph, read, submit, write  # noqa: E402
from u06_factory import hires_graph  # noqa: E402

OUT = ROOT / '.local/u08/refs'
BODIES = ROOT / '.local/u08/bodies'
LOG = ROOT / 'reports/U08/data'
DS = ROOT / 'reports/U07/concepts/ds_ref/DS3-FINAL_s2_RC.png'

STYLE = (' Stylized heroic fantasy MMORPG character art, hand-painted textures, chunky readable silhouette, bold shapes, '
         'rich but clean ornament, saturated but harmonious palette, crisp painted detail.')
SHEET = (' Full body from head to feet, front view, standing in the same relaxed A-pose with arms angled down away from the body, '
         'empty open hands, feet on one ground line, flat even studio light, plain flat medium grey background, nothing else in the image.')

HEROES = {
    'HERO-TANK': ('HumanMale', 'A human male warrior tank wearing one complete matching heavy plate armour set called Bastion of '
                  'Dawnhold: polished steel plates with deep royal-blue enamel panels and brass trim, a rising-sun crest repeated on '
                  'the breastplate, pauldrons and belt buckle; large layered rounded pauldrons sitting firmly on the shoulders; a '
                  'great helm with a raised visor showing a stern bearded face; mail skirt under plate tassets; a royal-blue tabard '
                  'with brass embroidery hanging between the legs; plate gauntlets and armoured boots; a short blue cape. Fully '
                  'covered, no bare skin except the face.'),
    'HERO-HEALER': ('DwarfFemale', 'A dwarf female priest healer wearing one complete matching set called Hearthforge Vigil: layered '
                    'cream-white wool vestments over bronze-trimmed chain mail, a heavy embroidered stole with a gold anvil-and-flame '
                    'motif, a wide leather belt with a chained relic book and small bottles, padded bronze shoulder guards, leather '
                    'bracers, sturdy fur-trimmed boots; thick braided copper-red hair, kind determined face. Fully clothed, '
                    'stocky heavy silhouette.'),
    'HERO-ROGUE': ('HumanFemale', 'A human female rogue wearing one complete matching set called Nightglass: fitted charcoal-black '
                   'leather armour with layered plates of dark leather, a deep plum-violet sash and scarf, a hood down on the shoulders, '
                   'a cloth half-mask under the chin, silver buckles and many straps, small pouches and sheathed throwing knives on '
                   'the belt and thighs, leather gloves and soft tall boots; short dark hair, sharp confident face. Fully clothed.'),
    'HERO-MAGE': ('HighElfFemale', 'A high elf female mage wearing one complete matching set called Orrery Conclave: long layered robes '
                  'of deep sapphire blue and ivory silk with gold embroidery of planetary orbits and stars, a high stiff collar, '
                  'small gold-trimmed shoulder mantles, a wide embroidered sash with a hanging rune tablet, long split skirt over '
                  'fitted trousers and soft boots; long pale-gold hair, long elven ears, calm proud face. Fully clothed.'),
    'HERO-HUNTER': ('DarkElfMale', 'A dark elf male hunter wearing one complete matching set called Moonwarden: layered forest-green '
                    'and bark-brown leather armour over a short mail shirt, a wolf-fur mantle across the shoulders, antler and carved '
                    'bone accents, a quiver strap across the chest, leather bracers and wrapped legs, tall soft boots; long dark-teal '
                    'hair, violet skin, long elven ears, focused face. Fully clothed.'),
    'HERO-GUARD': ('UndeadMale', 'An undead elite royal guard of the Death Sovereign wearing one complete matching heavy plate set called '
                   'Gravesteel Sovereign Guard: near-black blued steel full plate with polished silver edges, faint ice-blue runes, '
                   'a closed helm with a narrow glowing ice-blue visor slit and a tall blade crest, angular layered pauldrons, a long '
                   'midnight-navy tabard with silver trim, a black tattered half-cape, plate gauntlets and sabatons. Fully armoured, '
                   'no bare skin.'),
}
SWORD = ('A single huge two-handed runic greatsword lying diagonally, isolated: a broad straight double-edged blade of dark frosted '
         'steel with long hollow fullers and notched edges, faint ice-blue runes along the centre line, a wide angular openwork '
         'crossguard with rivets and downward hooks, two faceted ice-blue crystals on the guard, a long grip wrapped in blue cord and '
         'silver wire, a round pommel. Plain flat medium grey background, nothing else.')
NOSWORD = ('the same armoured undead king seen from the front, nothing in his hands, the right gauntlet hanging empty at his side; '
           'his long midnight-navy tabard with silver runic embroidery hangs between his armoured legs, plated cuisses and knees, '
           'clawed armoured sabatons, the black tattered cloak behind him; dark stone floor.')

OBJ = (' Single isolated object, three-quarter view from slightly above, the whole object visible with margin, flat even studio light, '
       'plain flat medium grey background, nothing else, no people.')
NECRO = ('Stylized heroic fantasy game asset, hand-painted textures, monumental gothic necropolis of an ancient frozen death empire: '
         'dark blue-grey granite and black marble, worn silver and pale bronze inlays, faint ice-blue rune light, frost in the recesses.')
PROPS = {
    'ENV-STATUE': (832, 1216, 'A towering carved stone statue of an ancient armoured king standing on a tall stepped plinth, both hands '
                   'resting on the pommel of a long sword planted point-down before him, a crowned closed helm, a long carved cloak with '
                   'deep folds, ornate engraved breastplate and pauldrons, weathered granite with cracks and frost, a carved epitaph band '
                   'with abstract ornament on the plinth. Sculpted, realistic stone carving with bold readable forms. '),
    'ENV-THRONE': (1024, 1024, 'A monumental throne of a death emperor on a three-step round dais: a towering pointed backrest of black '
                   'marble with tall blade-like spires and a carved crowned royal crest, armrests ending in carved stone '
                   'gauntlets, silver filigree, an ice-blue crystal set in the crest, frost creeping up the steps, worn velvet seat of '
                   'midnight navy. '),
    'ENV-GATE': (1216, 832, 'A monumental gothic necropolis gate: a tall pointed arch flanked by two heavy buttressed towers with spired '
                 'tops, two massive black iron-bound doors with silver relief of a crowned figure, a carved tympanum, gargoyle-like '
                 'guardian statues on the buttresses, rows of carved stone ornament, stairs leading up to the doors. '),
    'ENV-PILLAR': (832, 1216, 'A single ornate gothic architectural column of a royal crypt: a stepped carved base with kneeling '
                   'guardian reliefs, a clustered shaft of four bundled colonnettes with spiral silver bands, a richly carved capital '
                   'of stylised frost leaves and small crowned heads, an impost block for a vault rib on top. '),
}
# U08F/G second set: architecture that is still blockout in the Great Hall test, and the slice's unique decorations.
PROPS.update({
    'ENV-WALLBAY': (832, 1216, 'One modular gothic interior wall bay of a vast necropolis hall, seen from the front: a tall flat-backed '
                    'wall section with a blind pointed arcade of two lancet niches, a thin carved string course, a narrow clerestory '
                    'window with ice-blue glass high above, a slim engaged half-column at each side edge, a moulded plinth at the foot. '),
    'ENV-COLUMN': (640, 1408, 'A single very tall slender gothic nave column: a tall moulded octagonal base, a slim clustered shaft of '
                   'bundled colonnettes rising very high, silver bands at intervals, a carved capital of frost leaves that splits into '
                   'four vault ribs. Tall and thin proportions, about one to seven. '),
    'ENV-BRAZIER': (1024, 1024, 'A tall wrought black iron brazier on a tripod of clawed legs with silver rings, a wide shallow bowl with '
                    'glowing orange embers and low warm flames, small chains hanging from the rim. '),
    'ENV-SARCOPHAGUS': (1216, 832, 'A royal stone sarcophagus of an ancient king on a low stepped base: a carved effigy of an armoured '
                        'knight lying on the lid with hands crossed over a sword, silver edging, carved shields along the sides, frost. '),
    'ENV-ALTAR': (1216, 832, 'A ritual altar of a death cult: a heavy rectangular black marble altar block on two steps, carved rune bands '
                  'glowing faint ice-blue, a shallow basin on top holding a floating pale blue soul crystal, candles of black wax. '),
    'ENV-SOULCRYSTAL': (832, 1216, 'A large floating jagged soul crystal of pale glowing ice-blue light held in a cage of three curved '
                        'black iron claws rising from a round carved stone pedestal with silver runes. '),
})
# id: (mode, seeds, prompt, source, denoise[, mask])
JOBS = {k: ('i2i', 3, p + SHEET + STYLE, BODIES / f'{b}.png', 0.74) for k, (b, p) in HEROES.items()}
# P6 (denoise 0.74 over the skin-coloured body) kept the nude body; P7: grey mannequin of the same body, denoise 0.88
JOBS.update({k + '2': ('i2i', 3, p + SHEET + STYLE, BODIES / f'{b}_mq.png', 0.88) for k, (b, p) in HEROES.items()})
JOBS.update({k: ('t2i', 4, NECRO + ' ' + p + OBJ, (w, h), None) for k, (w, h, p) in PROPS.items()})
JOBS['DS-SWORD'] = ('i2i', 3, SWORD + STYLE, ROOT / '.local/u08/work/DS-SWORD_cut.png', 0.42)
JOBS['DS-NOSWORD'] = ('inpaint', 4, NOSWORD + STYLE, DS, 0.96, ROOT / '.local/u08/work/DS-SWORD_mask.png')  # P4: failed (invents banners, text, weapons)
# P5: the masked region is pre-filled by diffusing the surrounding colours, then sampled at a lower denoise
JOBS['DS-NOSWORD2'] = ('inpaint_prefill', 4, NOSWORD + STYLE, DS, 0.78, ROOT / '.local/u08/work/DS-SWORD_mask.png')


def _load(src, tag):
    name = f'u08ref_{tag}_{uuid4().hex[:6]}.png'
    shutil.copyfile(src, COMFY / 'input' / name)
    return name


def i2i_graph(src, prompt, seed, denoise, mask=None):
    wf = graph('flux_concept_api.json')
    wf['2']['inputs']['text'] = prompt
    del wf['4']
    wf['20'] = {'class_type': 'LoadImage', 'inputs': {'image': _load(src, 'img')}}
    wf['22'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['20', 0], 'vae': ['1', 2]}}
    latent = ['22', 0]
    if mask is not None:
        wf['23'] = {'class_type': 'LoadImageMask', 'inputs': {'image': _load(mask, 'mask'), 'channel': 'red'}}
        wf['24'] = {'class_type': 'SetLatentNoiseMask', 'inputs': {'samples': ['22', 0], 'mask': ['23', 0]}}
        latent = ['24', 0]
    wf['5']['inputs'].update(latent_image=latent, denoise=denoise, steps=4, seed=seed)
    return wf


def prefill(src, mask, out):
    """Diffuse the colours around the mask into it (repeated blur + paste), so the sampler sees plausible cloth and steel tones."""
    from PIL import Image, ImageFilter
    im = Image.open(src).convert('RGB'); m = Image.open(mask).convert('L')
    cur = im.copy()
    for r in (48, 32, 24, 16, 12, 8, 6, 4):
        for _ in range(3):
            cur = Image.composite(cur.filter(ImageFilter.GaussianBlur(r)), im, m)
    cur.save(out)
    return out


def composite(original, generated, mask, out):
    """Keep every pixel outside the mask exactly as in the approved master."""
    from PIL import Image, ImageFilter
    o = Image.open(original).convert('RGB')
    g = Image.open(generated).convert('RGB').resize(o.size)
    m = Image.open(mask).convert('L').filter(ImageFilter.GaussianBlur(4))
    Image.composite(g, o, m).save(out)


def run(ids):
    OUT.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'refs.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    todo = [(i, k) for i in ids for k in range(JOBS[i][1]) if not (OUT / f'{i}_s{k}.png').exists()]
    if not todo:
        print('nothing to do')
        return
    with gpu_guard.heavy_job('flux', 'u08_refs', min_commit_gb=3.0, min_vram_gb=6.0,
                             meta=dict(model='flux1-schnell-fp8', ids=ids, images=len(todo))) as job:
        for i, k in todo:
            mode, _, prompt, src, denoise, *rest = JOBS[i]
            mask = rest[0] if rest else None
            out = OUT / f'{i}_s{k}.png'
            seed = 808000 + list(JOBS).index(i) * 1013 + k * 137
            if mode == 't2i':
                wf = hires_graph(prompt, src[0], src[1], seed, denoise=0.4, pixel=True)
            elif mode == 'inpaint_prefill':
                filled = prefill(src, mask, ROOT / '.local/u08/work' / f'{i}_prefill.png')
                wf = i2i_graph(filled, prompt, seed, denoise, mask)
            else:
                wf = i2i_graph(src, prompt, seed, denoise, mask if mode == 'inpaint' else None)
            prefix = f'DS_factory/U08/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            t0 = time.time()
            files = submit(wf, prefix, 1200, LOG / 'last-job.json')
            png = next(f for f in files if f.suffix == '.png')
            if mode.startswith('inpaint'):
                composite(src, png, mask, out)
            else:
                shutil.copyfile(png, out)
            rec = dict(id=out.stem, job=i, mode=mode, model='flux1-schnell-fp8.safetensors', steps=4, seed=seed, denoise=denoise,
                       prompt=prompt, source=None if mode == 't2i' else str(Path(src).relative_to(ROOT)).replace(chr(92), '/'),
                       sha256=sha256(out.read_bytes()).hexdigest(), seconds=round(time.time() - t0, 1), paid_pln=0,
                       status='ART REVIEW REQUIRED')
            ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
            write(ledger_path, ledger)
            print(rec['id'], rec['seconds'], 's', flush=True)
        job['meta']['done'] = len(todo)
    (LOG / 'last-job.json').unlink(missing_ok=True)
    free_models()


def free_models():
    """Unload this job's models from ComfyUI (VRAM and RAM) so the next heavy job starts clean. Only called when our job ended."""
    import urllib.request
    try:
        urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:8188/free', data=b'{"unload_models":true,"free_memory":true}',
                                                      headers={'Content-Type': 'application/json'}), timeout=30).read()
    except OSError as e:
        print('free_models:', e)


if __name__ == '__main__':
    if sys.argv[1] == 'run':
        run(sys.argv[2:] or list(JOBS))

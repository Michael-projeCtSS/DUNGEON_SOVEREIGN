"""U07A · one coherent production reference of the Death Sovereign (Orthan) from the approved base C (DS2-C-DREAD_s0_C)
with variant A's ice-blue colouring and magic effects (owner decision DS2-VARIANT, DS2-DARKNESS: INCREASE).

Design synthesis, recorded for the owner (significant deviations are listed in DEVIATIONS):
  kept from C : crown-helm forged in one piece (central spear spike + four horn spikes), closed visor, glowing eyes, huge rounded
                pauldrons with concentric reliefs and short spikes, chest chain, belt of round discs, clawed gauntlets and
                sabatons, broad runic two-handed greatsword with hollow fullers.
  from A      : ice-blue runes and crystal, midnight-navy cloth, thin rune halo, frost ring and black mist ONLY in the power state.
  darker      : near-black blued steel, silver edges, wear and scratches, deep eye shadow, glow limited to eyes, runes, crystal.
Never: exposed skull face, beard, bells on armour, glaive (owner's U07 brief).

Local FLUX Schnell fp8 in ComfyUI (4 steps + Lanczos x1.5 pixel pass), one heavy job (gpu_guard.heavy_job), resume skips
finished files. Outputs: reports/U07/concepts/ds_ref/ (git-ignored) and the ledger reports/U07/data/concepts.json.

python tools/local_ai/u07_ds_ref.py run [view ...]      views: see VIEWS
"""
import copy
import os
import shutil
import sys
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4

os.environ.setdefault('DS_SPRINT', 'U07')
sys.path.insert(0, str(Path(__file__).resolve().parent))
import gpu_guard  # noqa: E402
from asset_factory import COMFY, ROOT, graph, read, submit, write  # noqa: E402
from u06_factory import hires_graph  # noqa: E402

U06 = ROOT / 'reports/U06/concepts'
OUT = ROOT / 'reports/U07/concepts/ds_ref'
LOG = ROOT / 'reports/U07/data'

CORE = ('Orthan, an original undead sovereign king in monumental closed full plate armour: a tall crown-helm forged as one piece '
        'with a central spear-tipped spike and four curved horn spikes rising from the crown rim, a closed visor with a narrow '
        'slit, two intensely glowing ice-blue eyes deep inside the dark shadow of the visor; enormous rounded pauldrons with '
        'concentric circular reliefs and short black spikes; near-black blued steel with polished silver edges, worn, scratched '
        'and battle-scarred; a heavy iron chain across the chest; a belt of round steel discs; a long midnight-navy tabard with '
        'faint ice-blue runic embroidery; a tattered floor-length black cloak with deep navy lining; clawed armoured gauntlets and '
        'clawed sabatons; very broad shoulders, imposing heroic proportions, a towering figure')
SWORD = ('a huge two-handed runic greatsword: a broad straight double-edged blade of dark frosted steel with two long hollow '
         'fullers cut through it, angular polished silver edge bevels, faint ice-blue runes along the centre line, a wide angular '
         'crossguard with downward hooks, a long grip wrapped in dark leather and silver wire, a faceted ice-blue crystal pommel')
STYLE = (' Dark fantasy game concept art, stylized realism, crisp painted detail, readable silhouette, desaturated cold palette '
         'of black, steel grey, silver and ice blue.')
SHEET = ' Flat even studio lighting, plain flat medium grey background, clean presentation for a 3D modeller.'

# view: (mode, size, seeds, prompt, source for img2img or None, denoise)
VIEWS = {
    'turnaround': ('t2i', (1536, 896), 4, 'Character turnaround model sheet of one armoured king shown three times side by side at '
                   'the same scale: front view, side profile view and back view, full body from crown to feet, standing straight '
                   'and symmetrical, arms held slightly away from the body, feet flat on one ground line. ' + CORE + '.' + SHEET, None, None),
    'front': ('t2i', (896, 1344), 4, 'Full body front view, the king stands straight facing the viewer, perfectly symmetrical, '
              'arms held slightly away from the body, legs apart, empty hands, whole figure from crown to feet visible. ' + CORE + '.' + SHEET, None, None),
    'hero34': ('i2i', None, 3, 'Three-quarter view of the same king, full body, holding ' + SWORD + ' point-down before him. ' + CORE +
               '. Dark stone floor, cold blue-grey haze, subtle cold rim light.', 'ds2/DS2-C-DREAD_s0_C.png', 0.52),
    'helm': ('i2i', None, 3, 'Close-up design study of the crown-helm of ' + CORE + '. Front view of the helm, the narrow visor slit '
             'with deep shadow and two small intensely glowing ice-blue eyes, silver edge wear on near-black steel.' + SHEET,
             'ds2_extra/DS2-C-DREAD-HELMCU.png', 0.5),
    'sword': ('t2i', (1536, 640), 4, 'Isolated weapon design sheet: ' + SWORD + ', shown flat and horizontal, full length from pommel '
              'to tip, centred.' + SHEET, None, None),
    'armour': ('t2i', (1344, 896), 3, 'Armour detail sheet of separate parts laid out side by side: one huge rounded pauldron with '
               'concentric circular reliefs and short spikes, one clawed gauntlet, one clawed sabaton, one round belt disc and a section '
               'of chest chain, all near-black blued steel with polished silver edges and battle wear.' + SHEET, None, None),
    'materials': ('t2i', (1344, 896), 2, 'Material study sheet of six large spheres in a row: near-black blued steel with silver edge '
                  'wear, frost-covered dark steel, polished silver trim, midnight-navy cloth with ice-blue embroidery, tattered black '
                  'wool, glowing faceted ice-blue crystal.' + SHEET, None, None),
    'power': ('i2i', None, 2, 'The same king in his power state: a thin floating halo ring of small ice-blue runes behind the crown, '
              'black mist curling around his feet, a ring of frost spreading across the dark floor, eyes and runes brighter. ' + CORE + '.',
              'ds2/DS2-C-DREAD_s0_C.png', 0.58),
    'darkscene': ('i2i', None, 2, 'Readability test: the same king stands in a very dark throne hall at night, his silhouette outlined '
                  'by cold blue rim light and silver edge highlights, glowing ice-blue eyes, black cloak. ' + CORE + '.',
                  'ds2/DS2-C-DREAD_s0_C.png', 0.55),
    # correction pass: the 0.52-0.58 passes kept C's red tabard and gold cord; push the approved deviations harder
    'final': ('i2i', None, 3, 'The same king, three-quarter view, full body, holding ' + SWORD + ' point-down. His long tabard and '
              'tattered cloak are midnight-navy and black cloth with a column of small ice-blue runes, absolutely no red cloth. The '
              'sword grip is wrapped in dark leather and thin silver wire, no gold, no rope. Near-black blued steel with polished silver '
              'edges. ' + CORE + '. Dark stone floor, black mist low around the feet, cold blue-grey haze.', 'ds2/DS2-C-DREAD_s0_C.png', 0.64),
    'halo': ('i2i', None, 2, 'The same king unleashing his power: a large thin glowing ring halo of ice-blue runes floats behind his '
             'crown-helm like a circle of cold light, black mist pouring around him, frost cracks glowing on the floor, midnight-navy '
             'tabard, no red cloth, no gold. ' + CORE + '.', 'ds2/DS2-C-DREAD_s0_C.png', 0.68),
}

DEVIATIONS = [
    'Czerwony tabard i płaszcz z C zastąpione granatowo-czarnym płótnem z lodowobłękitnymi runami (kolorystyka A, decyzja DS2-VARIANT).',
    'Złota linka na rękojeści z C zastąpiona ciemną skórą i srebrnym drutem (ograniczenie ciepłych akcentów, DS2-DARKNESS: INCREASE).',
    'Srebrne naramienniki z C przyciemnione do niemal czarnej stali; srebro zostaje tylko na krawędziach.',
]


def i2i_graph(src, prompt, seed, denoise):
    tag = uuid4().hex[:8]
    shutil.copyfile(src, COMFY / 'input' / f'u07ref_{tag}.png')
    wf = graph('flux_concept_api.json')
    wf['2']['inputs']['text'] = prompt
    del wf['4']
    wf['20'] = {'class_type': 'LoadImage', 'inputs': {'image': f'u07ref_{tag}.png'}}
    wf['22'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['20', 0], 'vae': ['1', 2]}}
    wf['5']['inputs'].update(latent_image=['22', 0], denoise=denoise, steps=4, seed=seed)
    return wf


def run(views):
    OUT.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'concepts.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    todo = [(v, k) for v in views for k in range(VIEWS[v][2]) if not (OUT / f'DS3-{v.upper()}_s{k}.png').exists()]
    if not todo:
        print('nothing to do')
        return
    with gpu_guard.heavy_job('flux', 'u07a_ds_reference', min_commit_gb=3.0, min_vram_gb=6.0,
                             meta=dict(model='flux1-schnell-fp8', views=views, images=len(todo))) as job:
        for v, k in todo:
            mode, size, _, prompt, src, denoise = VIEWS[v]
            out = OUT / f'DS3-{v.upper()}_s{k}.png'
            seed = 707000 + list(VIEWS).index(v) * 1009 + k * 131
            full = prompt + STYLE
            if mode == 't2i':
                wf = hires_graph(full, size[0], size[1], seed, denoise=0.4, pixel=True)
                passes = '4 steps + Lanczos x1.5 pixel upscale, VAE encode, 4 steps denoise 0.4'
            else:
                wf = i2i_graph(U06 / src, full, seed, denoise)
                passes = f'img2img from {src}, 4 steps, denoise {denoise}'
            prefix = f'DS_factory/U07/{out.stem}_{uuid4().hex[:8]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            before = gpu_guard.snapshot(out.stem)
            t0 = time.time()
            files = submit(wf, prefix, 1200, LOG / 'last-job.json')
            shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
            rec = dict(id=out.stem, design='DS3-REF', view=v, group='ds_ref', file=f'concepts/ds_ref/{out.name}',
                       model='flux1-schnell-fp8.safetensors', passes=passes, seed=seed, prompt=full, source=src,
                       sha256=sha256(out.read_bytes()).hexdigest(), seconds=round(time.time() - t0, 1), paid_pln=0,
                       ram_free_gb_before=before['ram_free_gb'], vram_free_gb_before=before.get('vram_free_gb'),
                       status='ART REVIEW REQUIRED')
            ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
            write(ledger_path, ledger)
            print(rec['id'], rec['seconds'], 's', flush=True)
        job['meta']['done'] = len(todo)
    (LOG / 'last-job.json').unlink(missing_ok=True)


if __name__ == '__main__':
    if sys.argv[1] == 'run':
        run(sys.argv[2:] or list(VIEWS))

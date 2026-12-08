"""U06 · VISUAL FIRST concept factory (FLUX Schnell, local ComfyUI, 0 PLN) with a two-pass hi-res render.

Pass 1 renders the composition; pass 2 upscales the latent 1.5x and re-samples at low denoise for detail.
Several seeds per design; the executor picks the best and records why. Every job waits on gpu_guard first.

python tools/local_ai/u06_factory.py run --group ds [--only ID] [--seeds 4] [--force]
Outputs reports/U06/concepts/<group>/<ID>_s<k>.png, ledger reports/U06/data/concepts.json.
Original IP: designs are described by their own features; no franchise names in prompts.
"""
import argparse
import copy
import shutil
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4
from asset_factory import ROOT, exclusive, graph, read, submit, write
from gpu_guard import snapshot, wait_for

OUT = ROOT / 'reports/U06/concepts'
LOG = ROOT / 'reports/U06/data'

STYLE = (' Stylized heroic dark fantasy MMORPG concept art, hand-painted, chunky exaggerated heroic proportions, oversized '
         'armour plates and pauldrons, large hands, massive weapon, bold instantly readable silhouette, painterly brushwork '
         'with crisp hard-edged highlights on metal, rich material definition of metal, bone, cloth and ice, dramatic cold '
         'rim light with a subtle warm counter light, high detail, polished AAA game art direction. Original design. '
         'No text, no letters, no logo, no watermark, no signature, no border, no frame.')
CHAR = (' Full-body character concept of one towering figure in a commanding regal heroic stance, seen from a slightly low camera so he looms, body turned three-quarters with an asymmetric dynamic pose, one arm raised commanding, entire figure visible from the '
        'top of the crown to the boots with margin around it, three-quarter front view, plain dark slate blue-grey studio '
        'backdrop with soft vignette, faint mist on the floor.')
BUST = (' Close-up portrait concept from the chest up, three-quarter view, the face and crown filling the frame, plain dark '
        'slate backdrop, cold key light.')
KEY = (' Epic cinematic key art, wide shot, low camera looking up at the figure, dramatic depth and atmosphere.')
SCENE = (' High-angle isometric three-quarter strategy game camera looking down into the space, readable floor, every wall, '
         'doorway and stair legible, warm and cool light pools, strong value grouping, clearly lit, not murky.')
MOOD = (' Eye-level wide establishing view, deep perspective, volumetric light shafts, monumental scale with tiny figures '
        'for scale.')

# Death Sovereign: three distinct original designs. Shared traits: colossal undead monarch, cold necromantic aura.
DS_CORE = ('a colossal ancient undead lich sovereign, three metres tall, ruler of all the dead, gaunt royal skull face with '
           'burning pale ice-cyan eyes clearly visible, frost creeping over the armour, drifting cyan soul wisps and cold '
           'necromantic aura swirling around the feet, tall imposing heroic proportions with long armoured legs ending in heavy '
           'rounded steel plate boots with flat soles like a knight, ')
GROUPS = {
    'ds': {
        'DS-A-BELL': ('char', 'Design A "the Frost Sovereign of the Ash Bell": ' + DS_CORE +
                      'massive layered plate armour of dark frost-rimed steel with blackened bronze edging, huge stacked '
                      'pauldrons wrapped in frozen chains, a tall jagged crown of black iron with a small cracked bronze '
                      'funeral bell hanging at its front between the spikes, a chest plate holding a caged glowing soul '
                      'lantern as a heart, a colossal two-handed war hammer whose head is a cracked frozen bronze bell '
                      'bound in iron and leaking cold soul light, planted upright in front of him with both gauntlets on '
                      'the haft, a tattered royal mantle of deep violet-black velvet frosted at the hem. Palette: dark '
                      'steel, frost white, ice cyan, muted bronze, royal violet.'),
        'DS-B-HALO': ('char', 'Design B "the Glacier Cathedral King": ' + DS_CORE +
                      'armour sculpted like a gothic cathedral of dark navy steel, flying-buttress shoulder guards, panels of '
                      'glowing stained ice set into the breastplate like rose windows, no helmet: an elongated crowned skull '
                      'with a beard of long icicles, above the head a floating halo crown of jagged ice shards orbiting in a '
                      'ring, a very tall processional sceptre-glaive with a frozen reliquary cage holding a screaming captive '
                      'soul under a crescent blade, a long frozen white-blue mantle with a mantle collar of frost-white fur. '
                      'Palette: deep navy steel, glacier blue, silver, pale gold.'),
        'DS-C-KEY': ('char', 'Design C "the Ossuary Emperor, Keeper of the Grave Gate": ' + DS_CORE +
                     'enormous armour forged from black iron fused with giant ivory bones, an open ribcage breastplate '
                     'revealing a swirling vortex of teal soul fire, a tall crown of fused vertebrae spires rising like a '
                     'throne back behind the head, the face a cracked obsidian death mask inlaid with old gold leaf, an '
                     'enormous two-handed sword whose blade is a giant antique key: a long flat black iron shaft ending in '
                     'square key teeth, a large ornate ring bow as the pommel, rested on his shoulder, chains of small skulls and grave seals hanging from the belt, a heavy cloak of black chains '
                     'and torn burial shroud. Palette: black iron, ivory bone, old gold, teal soul fire.'),
    },
}
DS_TEXT = {k: v[1] for k, v in GROUPS['ds'].items()}
GROUPS['ds_extra'] = {
    'DS-A-BUST': ('bust', DS_TEXT['DS-A-BELL']),
    'DS-B-BUST': ('bust', DS_TEXT['DS-B-HALO']),
    'DS-C-BUST': ('bust', DS_TEXT['DS-C-KEY']),
    'DS-A-KEYART': ('key', DS_TEXT['DS-A-BELL'] + ' He stands at the top of a frozen staircase in a vast dark necropolis hall '
                    'of colossal pillars, funeral bells hanging in chains from the vaults, legions of skeletal soldiers kneeling below.'),
    'DS-B-KEYART': ('key', DS_TEXT['DS-B-HALO'] + ' He sits enthroned on a colossal throne of glacier ice and black stone '
                    'at the end of a vast frozen cathedral nave, the halo of ice shards lighting the hall, kneeling undead '
                    'knights and drifting souls before him.'),
    'DS-C-KEYART': ('key', DS_TEXT['DS-C-KEY'] + ' He stands before a gigantic sealed grave gate carved with a keyhole, '
                    'in a cavern of bone pillars and teal soul fire, an army of the dead behind him.'),
    'DS-B-TOPDOWN': ('scene', 'Readability test of a boss in a dungeon-building strategy game: ' + DS_TEXT['DS-B-HALO'] +
                     ' He stands in the middle of a round frozen boss arena with a rune circle, seen from high above, small '
                     'adventurer heroes at the arena edge for scale, the glowing ice halo ring clearly readable from above.'),
}
# --- ART-004 REVISE (owner, 08.12.2026): closed crowned war helm, glowing eyes, original two-handed runic greatsword,
# broader pauldrons, more mass, no beard/bells/exposed skull, halo only as an optional power effect.
DS2_CORE = ('a colossal undead death king in full heavy plate armour, a fully closed monumental royal war helm fused with a '
            'crown, the face completely hidden, only two intensely glowing ice-blue eyes burning inside the dark eye slits, '
            'enormously broad massive layered pauldrons, heavy armour of dark steel with ornate engraved silver filigree and '
            'faint glowing ice-blue runes, a long heavy tattered cloak flowing down to the floor, frost and cold mist curling '
            'around his feet, an enormous two-handed runic greatsword, a natural dominant kingly stance, towering heroic '
            'proportions with long armoured legs and rounded steel plate boots, ')
GROUPS['ds2'] = {
    'DS2-A-FROZEN': ('char', 'Design A "the Frozen Death King": ' + DS2_CORE +
                     'the helm is a smooth dark steel great helm with a narrow T-shaped visor slit, crowned by a tall ring of '
                     'jagged frozen ice spires growing straight up from the brow; the greatsword has a long broad straight '
                     'blade of dark frost-steel with a central channel of glowing ice-blue runes, a crossguard of two '
                     'downswept icicles around a frozen sapphire, and a frozen orb pommel; he stands with the sword point '
                     'planted in the ice before him, both gauntlets resting on the pommel; midnight-blue cloak with a frosted '
                     'silver hem. Palette: dark steel, silver, ice blue, midnight blue.'),
    'DS2-B-EMPEROR': ('char', 'Design B "the Eternal Undead Emperor": ' + DS2_CORE +
                      'the helm is a tall imperial domed helm with a sculpted silver death-mask faceplate and a crown of thin '
                      'silver blades radiating from the brow like a sunburst, a high ornate gorget, imperial armour engraved '
                      'with silver laurels and layered tassets, a heavy imperial black-violet cloak embroidered in silver; '
                      'the greatsword has a very wide leaf-shaped blade engraved with flowing silver runes glowing ice blue, '
                      'a crossguard shaped like a crescent moon holding a small reliquary with a trapped glowing soul, '
                      'resting on his shoulder while his other hand is raised commanding his legions. Palette: dark steel, '
                      'polished silver, ice blue, black-violet.'),
    'DS2-C-DREAD': ('char', 'Design C "the Dread Sovereign": ' + DS2_CORE +
                    'the helm is an angular brutal great helm with a heavy jaw guard and a jagged crown made of broken sword '
                    'blades fused into the brow; pauldrons stacked like fortress battlements rimed with frost, heavy chains '
                    'across the chest; the greatsword is a massive broad cleaver-like runic blade with a notched jagged edge '
                    'and a hollow core through which ice-blue runic energy flows, a ring-shaped crossguard, dragged low at '
                    'his side as he leans forward menacingly. Palette: blackened steel, dull silver, ice blue, charcoal.'),
}
HELM = (' Extreme close-up concept of the crowned war helm, head and upper chest only, the helm fills most of the frame, '
        'intricate engraved silver details, glowing eyes in the visor slits, plain dark slate backdrop, cold key light.')
D2 = {k: v[1] for k, v in GROUPS['ds2'].items()}
GROUPS['ds2_extra'] = {
    'DS2-A-HELM': ('helm', D2['DS2-A-FROZEN']), 'DS2-B-HELM': ('helm', D2['DS2-B-EMPEROR']), 'DS2-C-HELM': ('helm', D2['DS2-C-DREAD']),
    'DS2-A-KEYART': ('key', D2['DS2-A-FROZEN'] + ' He stands on a frozen dais at the top of a colossal staircase in a vast '
                     'necropolis hall of ice-rimed pillars, legions of skeletal knights kneeling below him.'),
    'DS2-B-KEYART': ('key', D2['DS2-B-EMPEROR'] + ' He stands before an endless army of the undead on the ramparts of a black '
                     'citadel under a frozen night sky, banners and spectral light.'),
    'DS2-C-KEYART': ('key', D2['DS2-C-DREAD'] + ' He strides out of a shattered ice gate through swirling blizzard, the '
                     'ruins of a burning kingdom behind him.'),
    'DS2-A-POWER': ('key', D2['DS2-A-FROZEN'] + ' Power activation moment: he raises the greatsword overhead, a ring of jagged '
                    'ice shards bursts into existence and orbits above his crown, a shockwave of frost and souls erupts '
                    'from the ground around him.'),
    'DS2-A-TOPDOWN': ('scene', 'Readability test of a boss in a dungeon-building strategy game: ' + D2['DS2-A-FROZEN'] +
                      ' He stands in the middle of a round frozen boss arena with a glowing rune circle, seen from high above '
                      'at a steep angle, small adventurer heroes at the arena edge for scale.'),
}
# --- U06 C: environment monumentality for the Death Sovereign's domain (Domain of the Ash Bell).
ENV = ('An original dark fantasy necropolis of an ancient undead death king, carved from black basalt and pale frost-rimed '
       'granite, trimmed with tarnished silver, glowing ice-blue runes and cold soul-fire braziers, ')
GROUPS['env'] = {
    'ENV-GATE': ('mood', ENV + 'a colossal sealed gate of the necropolis, two giant statues of armoured kneeling knights with '
                 'swords flank the doors, towering pillars, a wide stair of hundreds of steps climbing to it through drifting '
                 'snow, tiny adventurers at the bottom of the stairs.'),
    'ENV-THRONE': ('mood', ENV + 'the frozen throne hall: a high dais of black stone stairs with an empty crowned throne of ice '
                   'and iron, rows of stone sarcophagi with carved royal effigies along the nave, ribbed gothic vaults lost in '
                   'mist, shafts of cold moonlight, banners of tattered midnight blue.'),
    'ENV-BRIDGE': ('mood', ENV + 'a narrow stone bridge across a bottomless chasm inside a vast cavern, the bridge lined with '
                   'colossal statues of hooded mourners holding lanterns of soul-fire, a fortress of spires on the far side, '
                   'frozen waterfalls on the cavern walls.'),
    'ENV-BELL': ('mood', ENV + 'the sanctum of the Ash Bell: a cathedral-like round chamber where an enormous cracked bronze '
                 'funeral bell hangs on chains over a ritual altar, its crack leaking cyan soul light, ash and snow falling, '
                 'ossuary walls of niches, kneeling skeletal acolytes.'),
    'ENV-CRYPT-ISO': ('scene', ENV + 'one dungeon room of a dungeon-building strategy game: a royal crypt with thick pillars '
                      'holding a ribbed vault, a central altar on a raised dais, stone sarcophagi, a statue of a knight in a '
                      'wall niche, an arched gate with a portcullis and a short stair, a frozen floor with a glowing rune '
                      'circle, braziers.'),
}
SIZES = {'char': (832, 1216), 'bust': (1024, 1024), 'helm': (1024, 1024), 'key': (1344, 768), 'scene': (1344, 768), 'mood': (1344, 768)}
SUFFIX = {'char': CHAR, 'bust': BUST, 'helm': HELM, 'key': KEY, 'scene': SCENE, 'mood': MOOD}


def hires_graph(prompt, w, h, seed, scale=1.5, denoise=0.45, pixel=False):
    """pixel=False: latent bislerp upscale (fast, leaves stair-step edge halos).
    pixel=True: decode, Lanczos upscale in pixel space, re-encode, re-sample: clean edges (used for refine)."""
    wf = graph('flux_concept_api.json')
    wf['2']['inputs']['text'] = prompt
    wf['4']['inputs'].update(width=w, height=h)
    wf['5']['inputs'].update(seed=seed, steps=4)
    wf['11'] = copy.deepcopy(wf['5'])
    if pixel:
        wf['12'] = {'class_type': 'ImageScaleBy', 'inputs': {'upscale_method': 'lanczos', 'scale_by': scale, 'image': ['6', 0]}}
        wf['13'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['12', 0], 'vae': ['1', 2]}}
        wf['11']['inputs'].update(seed=seed + 1, steps=4, denoise=denoise, latent_image=['13', 0])
        wf['14'] = {'class_type': 'VAEDecode', 'inputs': {'samples': ['11', 0], 'vae': ['1', 2]}}
        wf['7']['inputs']['images'] = ['14', 0]
    else:
        wf['10'] = {'class_type': 'LatentUpscaleBy', 'inputs': {'upscale_method': 'bislerp', 'scale_by': scale, 'samples': ['5', 0]}}
        wf['11']['inputs'].update(seed=seed + 1, steps=4, denoise=denoise, latent_image=['10', 0])
        wf['6']['inputs']['samples'] = ['11', 0]
    return wf


def refine(ids, denoise=0.4, scale=1.5, tag='R'):
    """Re-render chosen ledger entries (same prompt and seed, so the same composition) with the pixel-space hi-res pass."""
    ledger_path = LOG / 'concepts.json'
    ledger = read(ledger_path)
    for rid in ids:
        src = next(r for r in ledger if r['id'] == rid)
        w, h = SIZES[src['kind']]
        out = OUT / src['group'] / f"{rid}_{tag}.png"
        res = wait_for(1.5, 3.0, tag=out.stem)
        wf = hires_graph(src['prompt'], w, h, src['seed'], scale=scale, denoise=denoise, pixel=True)
        prefix = f'DS_factory/U06/{out.stem}_{uuid4().hex[:8]}'
        wf['7']['inputs']['filename_prefix'] = prefix
        t0 = time.time()
        files = submit(wf, prefix, 900, LOG / 'last-job.json')
        shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
        rec = dict(src, id=out.stem, file=f"concepts/{src['group']}/{out.name}", refined_from=rid,
                   passes=f'4 steps + Lanczos x{scale} pixel upscale, VAE encode, 4 steps denoise {denoise}',
                   size=[int(w * scale), int(h * scale)], sha256=sha256(out.read_bytes()).hexdigest(),
                   seconds=round(time.time() - t0, 1), ram_free_gb_before=res['ram_free_gb'],
                   vram_used_gb_after=snapshot(out.stem + ' done').get('vram_used_gb'))
        ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
        write(ledger_path, ledger)
        print(rec['id'], rec['seconds'], 's', flush=True)


def run(groups, only, seeds, force):
    LOG.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'concepts.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    for g, items in GROUPS.items():
        if groups and g not in groups:
            continue
        (OUT / g).mkdir(parents=True, exist_ok=True)
        for i, (cid, (kind, text)) in enumerate(items.items()):
            if only and cid not in only:
                continue
            for k in range(seeds):
                out = OUT / g / f'{cid}_s{k}.png'
                if out.exists() and not force:
                    continue
                res = wait_for(1.5, 3.0, tag=f'{cid}_s{k}')
                prompt = text + SUFFIX[kind] + STYLE
                w, h = SIZES[kind]
                seed = (606000 if g in ('ds', 'ds_extra') else 616000) + i * 1009 + k * 131
                wf = hires_graph(prompt, w, h, seed, denoise=0.4, pixel=True)
                prefix = f'DS_factory/U06/{cid}_s{k}_{uuid4().hex[:8]}'
                wf['7']['inputs']['filename_prefix'] = prefix
                t0 = time.time()
                files = submit(wf, prefix, 900, LOG / 'last-job.json')
                png = next(f for f in files if f.suffix == '.png')
                shutil.copyfile(png, out)
                after = snapshot(f'{cid}_s{k} done')
                rec = dict(id=f'{cid}_s{k}', design=cid, group=g, kind=kind, file=f'concepts/{g}/{out.name}',
                           model='flux1-schnell-fp8.safetensors', passes='4 steps + Lanczos x1.5 pixel upscale, VAE encode, 4 steps denoise 0.4',
                           seed=seed, size=[int(w * 1.5), int(h * 1.5)], prompt=prompt,
                           sha256=sha256(out.read_bytes()).hexdigest(), seconds=round(time.time() - t0, 1), paid_pln=0,
                           ram_free_gb_before=res['ram_free_gb'], vram_used_gb_after=after.get('vram_used_gb'),
                           status='ART REVIEW REQUIRED')
                ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
                write(ledger_path, ledger)
                print(rec['id'], rec['seconds'], 's', 'RAM free', res['ram_free_gb'], flush=True)
    (LOG / 'last-job.json').unlink(missing_ok=True)



MIX_TEXT = (GROUPS['ds']['DS-B-HALO'][1] +
            ' MIX detail from design A, the Ash Bell: a cracked dark bronze funeral bell hangs on a short chain under the '
            'crescent blade of the glaive, leaking cold cyan soul light; a small cracked bronze bell set at the front of the '
            'crown; a belt clasp shaped like a bronze bell; deep royal violet lining inside the mantle.')


def img2img(src_rel, prompt, out_name, seed, denoise):
    """Keep the composition and design of an existing concept and add details (used for the owner's MIX choice)."""
    src = OUT / src_rel
    tag = uuid4().hex[:8]
    from asset_factory import COMFY
    shutil.copyfile(src, COMFY / 'input' / f'u06mix_{tag}.png')
    wf = graph('flux_concept_api.json')
    wf['2']['inputs']['text'] = prompt + CHAR + STYLE
    del wf['4']
    wf['20'] = {'class_type': 'LoadImage', 'inputs': {'image': f'u06mix_{tag}.png'}}
    wf['22'] = {'class_type': 'VAEEncode', 'inputs': {'pixels': ['20', 0], 'vae': ['1', 2]}}
    wf['5']['inputs'].update(latent_image=['22', 0], denoise=denoise, steps=4, seed=seed)
    prefix = f'DS_factory/U06/{out_name}_{tag}'
    wf['7']['inputs']['filename_prefix'] = prefix
    res = wait_for(1.5, 3.0, tag=out_name)
    t0 = time.time()
    files = submit(wf, prefix, 900, LOG / 'last-job.json')
    out = OUT / 'ds_mix' / f'{out_name}.png'
    out.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(next(f for f in files if f.suffix == '.png'), out)
    ledger_path = LOG / 'concepts.json'
    ledger = read(ledger_path)
    rec = dict(id=out_name, design='DS-MIX', group='ds_mix', kind='char', file=f'concepts/ds_mix/{out.name}', source=src_rel,
               components=['DS-B-HALO_s2 (baza)', 'DS-A-BELL (dzwon)'], model='flux1-schnell-fp8.safetensors',
               passes=f'img2img 4 steps denoise {denoise}', seed=seed, prompt=prompt, sha256=sha256(out.read_bytes()).hexdigest(),
               seconds=round(time.time() - t0, 1), paid_pln=0, ram_free_gb_before=res['ram_free_gb'], status='ART REVIEW REQUIRED')
    ledger = [r for r in ledger if r['id'] != rec['id']] + [rec]
    write(ledger_path, ledger)
    print(out_name, rec['seconds'], 's', flush=True)


def mix_batch():
    for k, dn in enumerate([0.45, 0.45, 0.55, 0.55, 0.65, 0.65]):
        img2img('ds/DS-B-HALO_s2_R_C.png', MIX_TEXT, f'DS-MIX_i{k}_d{int(dn * 100)}', 707000 + k * 53, dn)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('stage', choices=['run', 'refine', 'mix'])
    p.add_argument('--group', default='')
    p.add_argument('--only', default='')
    p.add_argument('--seeds', type=int, default=4)
    p.add_argument('--force', action='store_true')
    p.add_argument('--denoise', type=float, default=0.4)
    p.add_argument('--tag', default='R')
    a = p.parse_args()
    split = lambda s: {x.strip() for x in s.split(',') if x.strip()} or None
    with exclusive():
        if a.stage == 'mix':
            mix_batch()
        elif a.stage == 'refine':
            refine(sorted(split(a.only)), a.denoise, tag=a.tag)
        else:
            run(split(a.group), split(a.only), a.seeds, a.force)


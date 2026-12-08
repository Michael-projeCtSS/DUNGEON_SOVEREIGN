"""U04 · crypt biome references (FLUX Schnell, local, 0 PLN): one image per module/prop, material swatches, scene plates.

python tools/local_ai/u04_factory.py refs [--only ID,ID] [--take N]
Direction: U01 DI-2 "Crypt gallery" (barrel vault, pointed arches, burial niches, flagstones, spectral and warm fire).
Outputs reports/U04/refs/<ID>.png (public: original generated art, no third-party assets) + data/refs.json ledger.
"""
import argparse
import shutil
from hashlib import sha256
from pathlib import Path
from uuid import uuid4
from asset_factory import ROOT, exclusive, graph, read, submit, validate, write, request

OUT = ROOT / 'reports/U04/refs'
LOG = ROOT / 'reports/U04/data'

STYLE = (' Stylized hand-painted heroic high fantasy game art, chunky exaggerated proportions, thick bevelled shapes, '
         'bold readable silhouette, broad painterly gouache brushwork with hand-painted highlights on edges and dark '
         'occlusion in cracks, matte surfaces, no plastic shine. Original design, no text, no letters, no logo, no '
         'watermark, no border, no UI, no characters.')
PROP = (' Single isolated game asset, centred, whole object visible with margin, three-quarter view from slightly '
        'above, plain flat neutral mid-grey studio backdrop, soft even light with a warm key and cool fill.')
PALETTE = ' Palette: cold blue-grey granite, mossy green-grey tint, dark iron, aged oak, warm amber firelight accents.'
SWATCH = (' Seamless flat orthographic top-down texture swatch filling the whole square frame edge to edge, even '
          'diffuse lighting, no perspective, no shadows from objects, no vignette.')

REFS = {
    # --- architecture modules ---------------------------------------------------------------
    'ARC-FLOOR': ('prop', 'Modular square dungeon floor tile, 2 by 2 metre slab of irregular chunky granite flagstones with '
                  'thick bevelled edges, dark mortar gaps, a few cracked stones, slight height variation.'),
    'ARC-WALL': ('prop', 'Modular straight crypt wall segment, tall monumental wall of large irregular chunky granite '
                 'blocks with heavy bevelled edges, thick base plinth course and a projecting cornice cap on top, '
                 'shown as a standalone wall piece.'),
    'ARC-CORNER': ('prop', 'Modular crypt wall corner piece, an L-shaped outer corner of massive granite blocks with a '
                   'thick square buttress quoin of larger stones at the corner, base plinth and cornice cap.'),
    'ARC-END': ('prop', 'Modular crypt wall end cap, a wall segment that ends in a stepped broken-free finished pier of '
                'big granite blocks with bevelled quoins, base plinth and cornice.'),
    'ARC-COLUMN': ('prop', 'Massive stylized crypt column: square stepped plinth, thick octagonal shaft of stacked stone '
                   'drums, heavy flared capital with a carved band, chunky and monumental.'),
    'ARC-ARCH': ('prop', 'Freestanding pointed gothic stone arch of chunky wedge voussoirs with a big keystone, resting '
                 'on two thick square piers, monumental crypt architecture piece.'),
    'ARC-PORTAL': ('prop', 'Grand crypt portal: a monumental pointed archway set in a thick wall, deep layered '
                   'archivolts of granite blocks, carved skull keystone, flanking stone pilasters with iron braziers.'),
    'ARC-DOOR': ('prop', 'Heavy double crypt door of thick aged oak planks with massive black iron straps, round rivets, '
                 'big ring handles, pointed arched top, closed.'),
    'ARC-GATE': ('prop', 'Iron portcullis gate: heavy grid of thick black iron bars with spiked bottom tips and riveted '
                 'crossbars, inside a pointed stone arch frame.'),
    'ARC-STAIRS': ('prop', 'Wide stone staircase of five chunky granite steps with worn rounded edges and thick side '
                   'walls topped by blocky balustrade caps.'),
    'ARC-DAIS': ('prop', 'Boss arena dais: a large octagonal raised stone platform with three chunky steps around it, '
                 'cracked flagstone top, a carved circular rune ring inlaid with faint glowing teal lines.'),
    'ARC-RUIN': ('prop', 'Ruined crypt wall segment: a collapsed broken stone wall with jagged top, missing blocks, '
                 'fallen granite blocks and rubble heaped at its base, a toppled broken column drum.'),
    'ARC-PASSAGE': ('prop', 'Crypt passage wall: a thick granite wall segment with a wide pointed arched opening '
                    'through it, deep reveal stones, keystone, used as a doorway between chambers.'),
    # --- props ----------------------------------------------------------------------------------
    'PRP-TORCH': ('prop', 'Wall torch: chunky black iron wall bracket with a curled arm holding a thick wooden torch '
                  'wrapped in cloth, big stylized warm orange flame.'),
    'PRP-BRAZIER': ('prop', 'Standing iron brazier: wide shallow dark iron bowl with riveted rim on three clawed legs, '
                    'heaped glowing coals and a big stylized warm flame.'),
    'PRP-CHEST': ('prop', 'Treasure chest: chunky rounded-lid chest of thick aged oak planks with heavy dark iron '
                  'banding, big rivets, reinforced corners and a large lock plate, closed.'),
    'PRP-BARREL': ('prop', 'Wooden barrel: fat bulging oak barrel with thick staves and three heavy dark iron hoops, '
                   'chunky stylized proportions.'),
    'PRP-BANNER': ('prop', 'Hanging cloth banner: long deep crimson cloth banner on a black iron rod, swallow-tailed '
                   'bottom, gold trim border and a simple original stylized bell sigil in the middle.'),
    'PRP-CRYSTAL': ('prop', 'Magic crystal cluster: a cluster of large chunky hexagonal teal-cyan crystals growing '
                    'from a rocky base, glowing softly from within, faceted stylized shapes.'),
    'PRP-SARCOPHAGUS': ('prop', 'Stone sarcophagus: a massive rectangular granite tomb on a stepped plinth, heavy '
                        'bevelled lid, carved recessed side panels with simple geometric ornament.'),
    'PRP-ALTAR': ('prop', 'Crypt altar: a heavy stone altar block with a thick overhanging slab top, carved front '
                  'panel, a shallow stone offering bowl and melted candles.'),
    'PRP-GRATE': ('prop', 'Iron floor grate: a square stone frame holding a heavy black iron grid grate over a dark '
                  'drain, riveted bars.'),
    'PRP-NICHE': ('prop', 'Burial wall niche: a deep pointed arched niche cut into granite blocks, with stacked old '
                  'bones and two skulls resting inside on a stone shelf.'),
    'PRP-PLAQUE': ('prop', 'Carved stone memorial wall plaque: a thick rectangular granite slab with a bevelled raised '
                   'border, a deep relief of a simple original bell emblem in the middle, a carved bar above it, four '
                   'black iron corner clamps with round bolts.'),
    'PRP-TRAP-SPIKE': ('prop', 'Mechanical spike trap: a square stone floor plate with a grid of holes and sharp black '
                       'iron spikes thrusting up out of it, a pressure plate trap.'),
    'PRP-TRAP-RUNE': ('prop', 'Magic rune trap: a circular stone floor plate engraved with a ring of glowing teal '
                      'arcane runes and a glowing glyph circle, faint magical light rising.'),
    # --- material swatches -----------------------------------------------------------------
    'MAT-STONE': ('swatch', 'Hand-painted stylized granite stone surface texture, cool blue-grey with subtle green '
                  'moss tint, chiselled facets, painted chips and small cracks, broad brush strokes.'),
    'MAT-FLAG': ('swatch', 'Hand-painted stylized flagstone surface texture, worn cool grey stone with lighter painted '
                 'edges, small cracks and faint dirt, broad brush strokes.'),
    'MAT-WOOD': ('swatch', 'Hand-painted stylized aged oak wood plank texture, warm brown with dark grain lines and '
                 'painted highlights, broad brush strokes.'),
    'MAT-METAL': ('swatch', 'Hand-painted stylized dark wrought iron metal plate texture, smooth blue-black forged '
                  'metal surface with soft brushed highlights, small scratches and faint rust, no stones, no bricks, no '
                  'cracks, broad brush strokes.'),
    'MAT-CLOTH': ('swatch', 'Hand-painted stylized heavy crimson wool cloth texture, uniform fine weave, soft fabric, '
                  'no folds, no tears, no objects, broad brush strokes.'),
    # --- scene plates (layout and mood targets) -------------------------------------------------
    'SCN-ENTRY': ('world', 'Dungeon entrance hall of a sunken crypt seen from a high three-quarter strategy camera: '
                  'stone stairs descending to a monumental pointed portal, flanking braziers, banners, warm firelight '
                  'pools against cool blue shadows.'),
    'SCN-CORRIDOR': ('world', 'Crypt gallery corridor seen from a high three-quarter strategy camera: flagstone floor, '
                     'walls lined with burial niches and sarcophagi, wall torches every few metres, a spike trap, '
                     'readable floor space, warm torch pools and cool shadows.'),
    'SCN-BOSS': ('world', 'Crypt boss chamber seen from a high three-quarter strategy camera: large hall with massive '
                 'columns, an octagonal rune dais in the centre glowing teal, magic crystal clusters, braziers, '
                 'treasure chests, a party of five adventurers entering, readable silhouettes, dramatic but clear light.'),
}


def digest(p):
    return sha256(Path(p).read_bytes()).hexdigest()


_NODES = None


def nodes_for(run):
    global _NODES
    if _NODES is None:                                                 # per-class queries: the full /object_info reply is large
        _NODES = {c for c in {n['class_type'] for n in run.values()} if request('/object_info/' + c)}
    return _NODES


def refs(only=None, take=1):
    OUT.mkdir(parents=True, exist_ok=True); LOG.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'refs.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    for i, (rid, (kind, text)) in enumerate(REFS.items()):
        if only and rid not in only:
            continue
        if not only and (OUT / (f'{rid}.png' if take == 1 else f'{rid}_t{take}.png')).exists():
            continue                                                   # resume after an interrupted batch
        run = graph('flux_concept_api.json')
        prompt = text + {'prop': PROP, 'swatch': SWATCH, 'world': ''}[kind] + PALETTE + STYLE
        w, h = (1344, 768) if kind == 'world' else (1024, 1024)
        seed = 840000 + i * 31 + (take - 1) * 1000
        run['2']['inputs']['text'] = prompt
        run['4']['inputs'].update(width=w, height=h)
        run['5']['inputs'].update(seed=seed, steps=4)
        prefix = f'DS_factory/U04/{rid}_{uuid4().hex[:10]}'
        run['7']['inputs']['filename_prefix'] = prefix
        validate(run, nodes_for(run))
        for attempt in range(3):
            try:
                files = submit(run, prefix, 600, LOG / 'last-job.json')
                break
            except (ConnectionError, OSError) as e:                     # transient local socket reset
                print('retry', rid, e, flush=True)
                import time; time.sleep(5)
        else:
            raise RuntimeError(f'{rid}: ComfyUI unreachable')
        png = next(f for f in files if f.suffix == '.png')
        out = OUT / (f'{rid}.png' if take == 1 else f'{rid}_t{take}.png')
        shutil.copyfile(png, out)
        rec = dict(id=rid, kind=kind, file=f'refs/{out.name}', model='flux1-schnell-fp8.safetensors', workflow='flux_concept_api.json',
                   seed=seed, steps=4, size=[w, h], prompt=prompt, sha256=digest(out), paid_pln=0, take=take,
                   direction='U01 DI-2 Galeria krypty')
        ledger = [r for r in ledger if not (r['id'] == rid and r.get('take') == take)] + [rec]
        write(ledger_path, ledger)
        print(rid, flush=True)
    (LOG / 'last-job.json').unlink(missing_ok=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('stage', choices=['refs'])
    p.add_argument('--only', default='')
    p.add_argument('--take', type=int, default=1)
    a = p.parse_args()
    only = {x.strip() for x in a.only.split(',') if x.strip()} or None
    with exclusive():
        refs(only, a.take)

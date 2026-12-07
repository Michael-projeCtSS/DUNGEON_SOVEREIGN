"""U01 · controlled local batch: four race base meshes (Pixal3D) and concept plates (FLUX Schnell).

Usage (ComfyUI running, one batch at a time):
    python tools/local_ai/u01_factory.py races      # Human, Orc, Undead (dark), Werewolf -> .local/u01/races/<race>/raw.glb
    python tools/local_ai/u01_factory.py concepts   # 23 plates -> reports/U01/concepts/<ID>.png
    python tools/local_ai/u01_factory.py concepts --only EQ-H2,WB-1   # retake chosen plates (new seed offset)

Raw meshes and owner references stay private in .local/. Every call is recorded with seed,
prompt, workflow and server time. Paid API cost: 0.
"""
import argparse
import shutil
from hashlib import sha256
from uuid import uuid4
from PIL import Image, ImageDraw
from asset_factory import COMFY, ROOT, exclusive, graph, input_set, read, request, submit, validate, write

PACK = ROOT / '.local/refs/DS_RACE_REFERENCE_PACK'
RACES_OUT = ROOT / '.local/u01/races'
CONCEPTS_OUT = ROOT / 'reports/U01/concepts'
LOG = ROOT / 'reports/U01/data'

# race -> (front input, clean-up rectangles filled with the sampled backdrop colour)
RACES = {
    'human': ('human.png', [(470, 520, 551, 582)]),
    'orc': ('orc.png', [(574, 35, 615, 154), (574, 243, 615, 615)]),
    'undead': ('undead_dark.png', []),
    'werewolf': ('werewolf.png', []),
}

STYLE = (' Stylized hand-painted heroic high fantasy MMORPG concept art, chunky exaggerated '
         'proportions, bold readable silhouettes, broad painterly gouache brushwork, saturated '
         'rich colour accents against slightly dark values, warm rim light, crisp shape design, '
         'professional game art direction plate. Original designs. No text, no letters, no logo, '
         'no watermark, no border, no UI.')
ITEMS = (' Production asset inventory sheet: every piece drawn SEPARATELY and detached, laid out '
         'in a clean grid on a plain neutral warm-grey studio backdrop with generous empty space '
         'between pieces, three-quarter view, visible inner side, straps and attachment points. '
         'No mannequin, no wearer, no body.')

CONCEPTS = {
    # --- World: biomes -------------------------------------------------------------------
    'WB-1': ('world', 'Biome concept: the Golden Highlands, a human kingdom frontier. Rolling amber wheat hills, '
             'huge ancient oaks, chunky white limestone keep with steep slate-blue roofs and oversized round towers, '
             'timber-framed village, winding road with stone bridge, distant snowy peaks, warm late-afternoon sun, '
             'heroic sense of scale, small travellers for scale.'),
    'WB-2': ('world', 'Biome concept: the Howling Pinewild, cursed werewolf forest. Enormous gnarled black pines, '
             'giant cold violet moon, silver mist in the valleys, crooked gothic stone village with steep spiked roofs, '
             'leaning watchtower, claw-scarred standing stones, ember-lit windows, deep teal and indigo palette with '
             'warm orange accents, ominous but beautiful.'),
    'WB-3': ('world', 'Biome concept: an undead blighted wasteland. Cracked grey earth, sickly chartreuse '
             'glowing fog pooling in hollows, skeletal white dead trees, colossal broken cathedral spires and a ruined '
             'bell tower on the horizon, floating teal spirit lights, bruised purple sky, bone-white road markers, '
             'oppressive scale.'),
    # --- Dungeon architecture / exteriors -------------------------------------------------
    'DA-1': ('world', 'Dungeon entrance concept: an orc forge fortress carved into a red basalt cliff. Gigantic '
             'squat gate framed by tusk-like bronze buttresses, huge oxidized turquoise bronze turbine wheels, lava '
             'channels glowing orange, chained drawbridge, crimson war banners, spiked palisades, chunky terraced '
             'walls, smoke plumes, tiny figures for scale.'),
    'DA-2': ('world', 'Dungeon entrance concept: sunken undead necropolis. A monumental half-buried mausoleum with '
             'a broken bronze bell hanging in a cracked arch, stair descending into teal spectral light, obsidian '
             'obelisks, chunky gothic ribs, chains, ivy of dead grey vines, graveyard terraces, eerie mint glow and '
             'violet dusk sky.'),
    'DA-3': ('world', 'Dungeon entrance concept: an overgrown ancient wolf-cult ruin. Massive roots split carved '
             'megalithic stones shaped like wolf heads, cave mouth beneath a fallen colossal statue, moonlit altar '
             'with silver runic glow, bone totems, fur banners, mossy stairs, deep forest gloom with shafts of cold '
             'moonlight.'),
    # --- Dungeon interiors ----------------------------------------------------------------
    'DI-1': ('world', 'Dungeon interior concept, elevated three-quarter strategy view: orc forge boss hall. Circular '
             'arena of cracked red basalt, giant bronze flywheel and anvil throne at the far end, lava moat, hanging '
             'chains and crimson banners, heavy pillars, readable open floor for combat, warm orange key light and '
             'teal bronze accents.'),
    'DI-2': ('world', 'Dungeon interior concept, elevated three-quarter strategy view: undead crypt gallery. Long '
             'vaulted hall of black stone, rows of chunky sarcophagi, pressure-plate trap tiles, bone niches, '
             'swinging bell pendulum trap, teal spectral braziers, readable walkable floor, cold palette with one '
             'chartreuse magical focal point.'),
    'DI-3': ('world', 'Dungeon interior concept, elevated three-quarter strategy view: flooded root cavern den. '
             'Huge twisted tree roots forming arches, shallow glowing pools, bioluminescent blue fungi, bone piles '
             'and fur nests, carved wolf-head stone gate, moonlight shaft from a crack above, readable islands of '
             'walkable ground, mysterious and rich.'),
    'WM-0': ('world', 'Painted high birds-eye diorama of an original fantasy continent seen from the clouds, pure landscape painting with no writing: golden highland kingdom in the '
             'west, dark werewolf pine forests in the north, an orc red-basalt mountain range in the east, a grey '
             'undead blight in the south with a glowing chartreuse scar, small iconic castles, fortresses and '
             'dungeon entrances marked by tiny glowing landmarks, rivers and sea, soft cloud wisps at the edges, no labels or lettering anywhere.'),
    # --- Equipment: light -----------------------------------------------------------------
    'EQ-L1': ('item', 'Light cloth armor set "Moonweaver": hood, small crescent shoulder mantles, long indigo silk '
              'robe chest piece, silver-thread gloves, cloth bracers, sash with moon charms, soft trousers, '
              'slippers, short cape. Deep indigo and silver, pale glowing crescent embroidery.'),
    'EQ-L2': ('item', 'Light cloth armor set "Ash Scribe" for undead necromancers: tattered high collar cowl, '
              'bone-clasped shoulder wraps, layered grey-violet robe, ink-stained fingerless gloves, parchment '
              'bracers, belt with scroll cases and a small lantern, ragged leggings, wrapped boots, tattered '
              'back drape. Teal ghostlight accents.'),
    'EQ-L3': ('item', 'Light cloth armor set for human clerics: cream wool hood, small gilded '
              'shoulder caps, white and gold tabard robe with sun motif, leather gloves, embroidered cuffs, rope '
              'belt with prayer beads, linen trousers, travel sandals, short pilgrim cloak.'),
    # --- Equipment: medium ----------------------------------------------------------------
    'EQ-M1': ('item', 'Medium leather armor set "Wolfhide Stalker": wolf-skull hood, fur-trimmed leather pauldrons, '
              'studded leather jerkin, clawed gloves, laced bracers, trophy belt with fangs, reinforced leather '
              'trousers, wrapped digitigrade-friendly foot wraps, fur cloak. Dark brown, grey fur, silver studs.'),
    'EQ-M2': ('item', 'Medium armor set for human rangers, parts only and NO figure: green hooded cowl, layered leather shoulder guards, '
              'chainmail shirt under green leather vest, archer gloves, leather bracers with brass buckles, belt '
              'with pouches and quiver strap, padded trousers, tall boots, mossy cloak.'),
    'EQ-M3': ('item', 'Medium armor set "Clan Raider" for orcs: bone-horned leather helm, spiked leather shoulder '
              'guards with rough iron plates, red-ochre painted leather harness chest, heavy hide gloves, iron '
              'banded bracers, wide belt with bone toggles, ragged war kilt trousers, huge sandal boots, tattered '
              'red banner back piece.'),
    # --- Equipment: heavy -----------------------------------------------------------------
    'EQ-H1': ('item', 'Heavy plate armor set "Dawn Vanguard" for human knights: great helm with sun crest, round '
              'layered pauldrons, sky-blue enamel and polished steel breastplate with golden sun emblem, '
              'articulated gauntlets, vambraces, tassets belt, plate greaves, sabatons, short blue tabard cape.'),
    'EQ-H2': ('item', 'Heavy plate armor set "Sluicebreaker" for giant orcs: horned bronze helm, enormous terraced '
              'turbine-blade pauldrons with amber bearing hubs, massive oxidized teal bronze breastplate, huge '
              'gauntlets, riveted bracers, broad belt with gear buckle, layered plate legguards, heavy iron boots, '
              'chain-and-leather back banner.'),
    'EQ-H3': ('item', 'Heavy plate armor set "Bellwarden Dread" for undead champions: skull-faced black iron helm '
              'with small bell, spiked pauldrons shaped like cracked bells, black iron breastplate with ribcage '
              'relief and teal soul gem, clawed gauntlets, chained bracers, belt of hanging chains, spiked '
              'greaves, sabatons, ragged funeral shroud cape.'),
    # --- Weapons --------------------------------------------------------------------------
    'EQ-W1': ('item', 'Weapon set for orcs, six separate weapons: huge cleaver axe, two-handed bronze maul with '
              'turbine head, spiked round shield, curved chopper, war spear with bone tassels, throwing hatchet. '
              'Chunky oversized proportions, bronze, iron, bone and red leather wraps.'),
    'EQ-W2': ('item', 'Weapon set for humans, six separate weapons: knightly longsword, kite shield with sun '
              'emblem, flanged mace, longbow, cleric staff with golden sunburst, dagger. Heroic oversized '
              'proportions, polished steel, blue enamel, gold trim.'),
    'EQ-W3': ('item', 'Weapon set for undead and werewolves, six separate weapons: reaper scythe with teal glow, '
              'bone staff with caged soul flame, paired claw blades, jagged black sword, chained flail with bell '
              'head, crude bone-handled hunting knife. Dark iron, bone, teal and silver highlights.'),
    # --- Progression -----------------------------------------------------------------------
    # Progression tiers: one chest + shoulders design rendered per tier, composed into EQ-P0 by u01_boards.py
    'EQ-P1': ('item', 'ONE single heavy breastplate with matching pair of pauldrons, quality tier 1 of 4: crude dented grey iron plates, uneven rivets, rope and rawhide straps, plain flat shapes, small rounded pauldrons, no decoration.'),
    'EQ-P2': ('item', 'ONE single heavy breastplate with matching pair of pauldrons, quality tier 2 of 4: clean forged steel, riveted layered lames, sturdy leather straps with brass buckles, simple raised rim trim, moderately larger pauldrons with one extra layered plate.'),
    'EQ-P3': ('item', 'ONE single heavy breastplate with matching pair of pauldrons, quality tier 3 of 4: ornate multi-layered plate, deep blue enamel panels, gold filigree edges, central faceted gem, large sweeping pauldrons with three stacked flared plates and sculpted rims.'),
    'EQ-P4': ('item', 'ONE single heavy breastplate with matching pair of pauldrons, quality tier 4 of 4, legendary: monumental sculpted plate with sweeping crescent pauldrons twice as large, floating detached rune plates orbiting the shoulders, glowing molten core in the chest, gold and white enamel, radiant magical light.'),
    'EQ-P0': ('item', 'Equipment quality progression plate: the SAME heavy breastplate with matching pauldrons shown '
              'four times side by side, left to right improving tier: 1 crude dented iron with rope straps, '
              '2 riveted steel with leather and simple trim, 3 ornate layered plate with enamel and gold filigree '
              'and gem, 4 legendary monumental plate with sweeping sculpted shapes, floating runes and glowing '
              'core. Construction, plate count, silhouette size and finish clearly change at each tier, not only '
              'colour.'),
}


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


def races(only=None):
    results = []
    for race, (name, fixes) in RACES.items():
        if only and race not in only:
            continue
        work = RACES_OUT / race
        work.mkdir(parents=True, exist_ok=True)
        im = Image.open(PACK / '02_front_inputs' / name).convert('RGB')
        bg = im.getpixel((5, 5))
        draw = ImageDraw.Draw(im)
        for box in fixes:
            draw.rectangle(box, fill=bg)
        token = f'DS_U01_{race.upper()}_{uuid4().hex[:10]}.png'
        im.save(work / 'input.png')
        im.save(COMFY / 'input' / token)
        run = graph('pixal3d_chest_api.json')
        input_set(run, '122', 'image', token, 'LoadImage')
        prefix = f'DS_factory/U01/{race}_{uuid4().hex[:10]}'
        input_set(run, '322', 'filename_prefix', prefix)
        validate(run, nodes_for(run))
        files = submit(run, prefix, 1800, work / 'job.json')
        glb = next(f for f in files if f.suffix == '.glb')
        shutil.copyfile(glb, work / 'raw.glb')
        job = read(work / 'job.json')
        rec = dict(race=race, source=f'DS_RACE_REFERENCE_PACK/02_front_inputs/{name}', cleaned_boxes=fixes,
                   workflow='pixal3d_chest_api.json', model='pixal3d_int8_convrot.safetensors',
                   seconds=seconds(job), raw_bytes=(work / 'raw.glb').stat().st_size,
                   input_sha256=digest(work / 'input.png'), raw_sha256=digest(work / 'raw.glb'),
                   prompt_id=job['prompt_id'], paid_pln=0)
        write(work / 'generation.json', rec)
        results.append(rec)
        print(race, rec['seconds'], 's', rec['raw_bytes'], 'B', flush=True)
    return results


def concepts(only=None, offset=0):
    CONCEPTS_OUT.mkdir(parents=True, exist_ok=True)
    LOG.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'concepts.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    for i, (cid, (kind, text)) in enumerate(CONCEPTS.items()):
        if only and cid not in only:
            continue
        run = graph('flux_concept_api.json')
        prompt = text + (ITEMS if kind == 'item' else '') + STYLE
        w, h = (1344, 768) if kind == 'world' else (1024, 1024)
        seed = (720000 if cid[:4] == 'EQ-P' and cid != 'EQ-P0' else 710100 + i * 17) + offset  # tiers share one seed
        run['2']['inputs']['text'] = prompt
        run['4']['inputs'].update(width=w, height=h)
        run['5']['inputs'].update(seed=seed, steps=4)
        prefix = f'DS_factory/U01/{cid}_{uuid4().hex[:10]}'
        run['7']['inputs']['filename_prefix'] = prefix
        validate(run, nodes_for(run))
        files = submit(run, prefix, 600, LOG / 'last-job.json')
        png = next(f for f in files if f.suffix == '.png')
        out = CONCEPTS_OUT / f'{cid}.png'
        shutil.copyfile(png, out)
        job = read(LOG / 'last-job.json')
        rec = dict(id=cid, kind=kind, file=f'concepts/{cid}.png', model='flux1-schnell-fp8.safetensors',
                   workflow='flux_concept_api.json', seed=seed, steps=4, cfg=1.0, sampler='euler',
                   scheduler='simple', size=[w, h], prompt=prompt, seconds=seconds(job),
                   sha256=digest(out), prompt_id=job['prompt_id'], paid_pln=0, take=offset // 1000 + 1)
        ledger = [r for r in ledger if not (r['id'] == cid and r.get('take') == rec['take'])] + [rec]
        write(ledger_path, ledger)
        print(cid, rec['seconds'], 's', flush=True)
    (LOG / 'last-job.json').unlink(missing_ok=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('stage', choices=['races', 'concepts'])
    p.add_argument('--only', default='')
    p.add_argument('--take', type=int, default=1, help='retake number; changes the seed')
    a = p.parse_args()
    only = {x.strip() for x in a.only.split(',') if x.strip()} or None
    with exclusive():
        if a.stage == 'races':
            races(only)
        else:
            concepts(only, (a.take - 1) * 1000)

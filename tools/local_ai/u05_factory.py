"""U05 · concept boards (FLUX Schnell, local ComfyUI, 0 PLN): revised crypt directions, 14 culture directions,
monumental elements, legendary characters (8 archetypes, variants, Death King extras) and HUD directions.

python tools/local_ai/u05_factory.py run [--group env,cultures,monuments,legends,hud] [--only ID,ID] [--force]
Outputs reports/U05/concepts/<group>/<ID>.png and the ledger reports/U05/data/concepts.json (seed, prompt, model, hash).
Original IP only: prompts describe new designs and avoid signature traits of existing franchise characters.
"""
import argparse
import shutil
import time
from hashlib import sha256
from pathlib import Path
from uuid import uuid4
from asset_factory import ROOT, exclusive, graph, read, submit, validate, write, request

OUT = ROOT / 'reports/U05/concepts'
LOG = ROOT / 'reports/U05/data'

STYLE = (' Stylized hand-painted heroic dark fantasy MMORPG concept art, chunky exaggerated proportions, bold readable '
         'silhouettes, broad painterly gouache brushwork, saturated colour accents against mid values, warm rim light, '
         'crisp shape design, professional game art direction plate, clearly lit and readable, not murky. Original '
         'designs. No text, no letters, no logo, no watermark, no border.')
SCENE = (' Seen from a high three-quarter strategy game camera, readable floor space, every wall and doorway legible, '
         'warm and cool light pools, strong value grouping.')
PROP = (' Single isolated monumental game asset, centred, whole object visible with margin, three-quarter view from '
        'slightly above, plain flat neutral mid-grey studio backdrop, soft even light with a warm key and cool fill.')
CHAR = (' Full-body character concept, one figure standing in a strong heroic pose, whole figure visible from head to '
        'feet with margin, three-quarter front view, plain flat neutral warm-grey studio backdrop, even light.')
SHEET = (' Production reference sheet laid out in a clean grid on a plain neutral warm-grey backdrop, each piece drawn '
         'separately with generous empty space, even studio light.')
HUD = (' Video game user interface mock-up screen for a dungeon-building strategy game: the dungeon seen from above in the '
       'middle, ornate dark heroic fantasy interface frames around it: a left build palette of square room icons, a '
       'right panel with portrait frame and stat bars, a bottom action bar of round ability slots, resource counters '
       'at the top. Interface elements without readable text, abstract glyphs only.')

GROUPS = {
    # --- U05A: CRYPT-STYLE REVISE, three distinguishable directions, two plates each -----------------------------
    'env': {
        'CRYPT-A1': ('scene', 'Direction A "Monumental necropolis": a vast cathedral-scale crypt hall with towering pointed '
                     'vaults, colossal seated statues of ancient kings carved into the walls, rows of sarcophagi, bridges '
                     'over a glowing teal soul-light chasm, warm braziers, pale granite with bronze details, bright enough '
                     'to read every room.'),
        'CRYPT-A2': ('scene', 'Direction A "Monumental necropolis": an ossuary gallery corridor between two colossal '
                     'statue niches, giant stone hands holding braziers, pale granite and bronze, teal soul-light '
                     'mist on the floor, warm firelight pools.'),
        'CRYPT-B1': ('scene', 'Direction B "Frost-bitten tomb": an ancient crypt hall half-swallowed by blue glacier ice, '
                     'frozen waterfalls down the walls, frost on sarcophagi, icy blue and white light mixed with warm '
                     'candles, high-key readable values, sharp ice silhouettes against round stone arches.'),
        'CRYPT-B2': ('scene', 'Direction B "Frost-bitten tomb": a burial chamber with niches of frozen bones, an ice-'
                     'covered stone bridge, snow drifting through a broken vault, cool bright blue light, warm lanterns.'),
        'CRYPT-C1': ('scene', 'Direction C "Gilded funerary palace": a warm golden tomb hall of sand-coloured stone, '
                     'gilded sarcophagi, bronze funerary bells hanging from chains, hundreds of candles, painted murals '
                     'of processions, deep red cloth, bright warm light with teal soul accents.'),
        'CRYPT-C2': ('scene', 'Direction C "Gilded funerary palace": a processional crypt corridor with bronze bell '
                     'chandeliers, gold leaf on carved pillars, rows of candle shrines, red banners, warm and readable.'),
    },
    # --- U05A: 14 culture / biome directions (one board each) ----------------------------------------------------
    'cultures': {
        'CUL-CRYPT': ('scene', 'Crypt and necropolis dungeon: granite, bones and tomb bronze, pointed arches, sarcophagi, '
                      'statues of old kings, cold soul-light and warm candles.'),
        'CUL-ICE': ('scene', 'Ice citadel dungeon: halls of blue ice and dark steel, spires and frost runes, aurora light '
                    'through ice ceilings, frozen giants carved in walls.'),
        'CUL-ORC': ('scene', 'War-fortress dungeon of a brutal tribal horde: red clay walls, heavy timber beams, hides, '
                    'iron spikes, campfires and war drums, banners of tanned leather.'),
        'CUL-DWARF': ('scene', 'Mountain hold dungeon: cut basalt halls, brass machinery, pistons and gears, ancestor rune '
                      'statues, rails, warm forge light and lava channels.'),
        'CUL-FOREST': ('scene', 'Forest temple dungeon: halls of living wood and giant roots, moss, stone circles, glowing '
                       'moon pools, green and gold light.'),
        'CUL-ELF': ('scene', 'Palace of magic dungeon: white marble, gold, floating crystals, slender arches, violet and '
                    'gold arcane light, mirror wards.'),
        'CUL-DEMON': ('scene', 'Demon fortress dungeon: obsidian walls, blood-red metal, horns and hanging chains, '
                      'sickly green and red flames, glowing portal rings.'),
        'CUL-VOLCANO': ('scene', 'Volcanic forge dungeon: basalt and magma rivers, giant anvils and cauldrons, falling '
                        'slag, orange lava light, chains and cranes.'),
        'CUL-TROLL': ('scene', 'Jungle temple dungeon of a tribal people: sandstone ziggurat halls, giant masks, bones, '
                      'turquoise and gold, ritual fires, serpent carvings.'),
        'CUL-BEAST': ('scene', 'Beast cave dungeon: natural rock caverns, bone heaps, giant spider webs, nests, '
                      'bioluminescent fungi and green glow.'),
        'CUL-CITY': ('scene', 'Abandoned human city dungeon: ruined streets and halls of a fallen kingdom, ivy and rubble, '
                     'grey daylight through holes in the roof, broken statues, sewers.'),
        'CUL-ARCANE': ('scene', 'Ancient arcane complex dungeon: black monoliths, hanging floating platforms, geometric '
                       'runes, cold blue arcane light, gravity rifts.'),
        'CUL-SUNKEN': ('scene', 'Sunken ruins dungeon: flooded halls with coral and seaweed, air-bubble domes, blue-green '
                       'water light, collapsed columns half underwater.'),
        'CUL-LAB': ('scene', 'Dark laboratory dungeon: glass vats, brass pipes, stitched experiments on tables, sickly '
                    'green fluids and lightning coils, alchemist shelves.'),
    },
    # --- U05A: monumental elements ---------------------------------------------------------------------------------
    'monuments': {
        'MON-KING-STATUE': ('prop', 'Colossal seated statue of an ancient crowned king carved from granite, hands resting '
                            'on a stone greatsword, cracked and mossy, bronze crown, monumental crypt sculpture.'),
        'MON-STAIR': ('prop', 'Monumental crypt staircase: a wide grand flight of granite steps between two massive '
                      'pedestals with bronze braziers, flanked by guardian statues.'),
        'MON-BRIDGE': ('prop', 'Monumental stone bridge segment over an abyss: a single arched span of granite blocks '
                       'with skull-carved parapets and hanging chains, glowing teal mist below.'),
        'MON-GATE': ('prop', 'Monumental necropolis gate: towering double gate of bronze and black iron set in a giant '
                     'pointed stone archway with carved weeping guardians and a great bronze funerary bell above.'),
        'MON-THRONE': ('prop', 'Monumental throne of a death monarch: a massive throne of granite and bronze on a high '
                       'stepped dais, backrest shaped like a great funerary bell, bones worked into the armrests.'),
        'MON-SOUL-PILLAR': ('prop', 'Soul pillar: a giant carved obelisk of dark stone with a ring of floating teal soul '
                            'crystals around it, ghostly light streaming upward, bronze bands.'),
    },
    # --- U05E: legendary characters (identity first, role later) --------------------------------------------------
    'legends': {
        # Death King: bronze-and-bone funerary monarch, bell iconography; no frost, no spiked helm, no runeblade
        'LEG-DEATHKING-V1': ('char', 'Original undead death monarch "the Hollow Bell King": a towering skeletal king in '
                             'heavy bronze funerary plate green with patina, a crown shaped like a cracked bronze bell over '
                             'an empty skull with teal soul-fire eyes, a long tattered burial shroud cape, wielding a huge '
                             'bell-headed mace on a chain.'),
        'LEG-DEATHKING-V2': ('char', 'Original undead death monarch: a gaunt shrouded king in layered grave-cloth robes '
                             'and bronze ribcage armour, a crown of floating candle flames over a veiled skull face, '
                             'holding a tall reaper glaive with a crescent blade of pale bone, candles melted on his '
                             'shoulders.'),
        'LEG-DEATHKING-V3': ('char', 'Original undead death monarch: a massive armoured revenant king, faceless ossuary '
                             'mask of fused bones with a crown of interlocking ribs, heavy dark bronze plate engraved with '
                             'funeral processions, a great tower shield shaped like a tomb door and a short heavy flail.'),
        'LEG-HUNTER-V1': ('char', 'Original exiled hunter: a lean weathered woman ranger in layered leathers and a cloak '
                          'of black raven feathers, a great recurve bow made from a giant beast jawbone, quiver of '
                          'bone-fletched arrows, trophy charms, short cropped grey hair, scar across the cheek.'),
        'LEG-HUNTER-V2': ('char', 'Original exiled hunter: a tall outcast beast-tamer man in patched furs with a long '
                          'barbed spear and a spear-thrower, a chained spectral stag companion glowing pale green behind '
                          'him, antler trophies on his belt, braided beard.'),
        'LEG-HUNTER-V3': ('char', 'Original exiled hunter: a masked bounty stalker in grey hooded hunting coat with '
                          'many pouches, a heavy harpoon crossbow, coiled rope and hooks, wolf-skull trophy totems '
                          'hanging from the belt, a hunting hound at the side.'),
        'LEG-WARKING-V1': ('char', 'Original warrior king: a weathered grey-bearded human king in battered steel plate '
                           'with a bronze bell sigil on his blue tabard, a simple iron crown welded to an open helm, a '
                           'broad greatsword planted point-down, heavy fur mantle.'),
        'LEG-WARKING-V2': ('char', 'Original warrior king: a broad-shouldered war king in scale armour and bear fur, '
                           'horse-hair plumed crested helm, a long-hafted broad axe, a red banner-cape bearing an '
                           'original stag sigil, war paint across the eyes.'),
        'LEG-WARKING-V3': ('char', 'Original warrior king: a young conqueror king in bronze-age armour, round bronze '
                           'shield with a sun disc, long spear, short red cloak, laurel-like iron crown, confident stance.'),
        'LEG-ELEMENTAL-CHIEF': ('char', 'Original elemental chieftain: a stone-skinned giant tribal chieftain with '
                                'glowing magma cracks, a mantle of storm clouds crackling with lightning, holding a '
                                'staff topped with orbiting boulders, braided moss beard, totem stones on his belt.'),
        'LEG-ARCHDRUID': ('char', 'Original ancient archdruid: a very old human-treant hybrid elder whose lower body '
                          'becomes roots, beard of hanging moss, a crown of glowing mushrooms and small birds, a staff '
                          'of living twisting root with a seed of golden light, bark-like skin.'),
        'LEG-TRIBAL-CHIEF': ('char', 'Original great tribal chief: a massive grey-skinned highland giant elder with '
                             'white braided beard and blue face paint, wearing a mantle of many pelts and a necklace of '
                             'carved stones, leaning on a carved totem-pole staff.'),
        'LEG-FORSAKEN-QUEEN': ('char', 'Original queen of the forsaken undead: a regal pale undead human queen in a '
                               'tattered black and violet courtly gown with high lace collar, a white porcelain death '
                               'mask covering half her face, a tall candelabra sceptre, a crown of black thorns and '
                               'pearls, no hood.'),
        'LEG-ARCHMAGE': ('char', 'Original great archmage: an old astronomer-mage with a long white beard in deep '
                         'midnight-blue robes embroidered with star charts, a staff holding a brass orrery of '
                         'rotating rings, small planets of light orbiting him, spectacles.'),
        # Death King extras
        'LEG-DK-GEAR': ('sheet', 'Armour and gear set of the original Hollow Bell King: bronze funerary breastplate with '
                        'patina, pauldrons shaped like small bronze bells, bone-plated gauntlets, greaves, tattered '
                        'burial shroud cape, belt with soul lanterns.'),
        'LEG-DK-WEAPON': ('sheet', 'Weapon designs of the original Hollow Bell King: a huge bell-headed mace on a chain, '
                          'a two-handed toll hammer, a bone-hafted bronze flail, shown from the front and the side.'),
        'LEG-DK-CROWN': ('sheet', 'Crown and head designs of the original Hollow Bell King: a crown shaped like a cracked '
                         'bronze funerary bell over a skull with teal soul-fire eyes, front, side and back views.'),
        'LEG-DK-TOPDOWN': ('scene', 'Readability test: the original Hollow Bell King boss seen straight from a high '
                           'top-down strategy camera on a crypt floor, a strong silhouette with a wide shroud cape and '
                           'a bell-shaped crown, teal soul glow, small party of five heroes around for scale.'),
        'LEG-DK-ARCH': ('scene', 'Architecture of the original Hollow Bell King necropolis: bronze funerary bells in '
                        'every arch, bell towers inside a cavern, granite and patina-green bronze, teal soul-light '
                        'flowing through channels in the floor.'),
        'LEG-DK-ARENA': ('scene', 'Boss arena of the original Hollow Bell King: a round arena under a giant hanging '
                         'cracked bronze bell, a throne on a stepped dais, soul-light channels forming rings on the '
                         'floor, side galleries for reinforcements, a party of five heroes entering.'),
    },
    # --- U05G: HUD directions ------------------------------------------------------------------------------------------
    'hud': {
        'HUD-A-BRONZE': ('hud', 'Direction A: heavy carved bronze and dark granite frames with funerary bell motifs, '
                         'teal gem accents.'),
        'HUD-B-PARCHMENT': ('hud', 'Direction B: architect\'s drafting table: aged parchment panels, iron rivets, red wax '
                            'seals, ink-line room blueprints, warm and light.'),
        'HUD-C-RUNIC': ('hud', 'Direction C: minimal dark slate panels with glowing teal rune lines, thin gold borders, '
                        'translucent glass-like cards, modern and clean.'),
    },
}

SIZES = {'scene': (1344, 768), 'hud': (1344, 768), 'prop': (1024, 1024), 'char': (832, 1216), 'sheet': (1344, 768)}
SUFFIX = {'scene': SCENE, 'hud': HUD, 'prop': PROP, 'char': CHAR, 'sheet': SHEET}
GROUP_DIRECTION = {'env': 'U05A CRYPT-STYLE REVISE', 'cultures': 'U05A culture directions', 'monuments': 'U05A monumental elements',
                   'legends': 'U05E legendary characters', 'hud': 'U05G HUD directions'}


def digest(p):
    return sha256(Path(p).read_bytes()).hexdigest()


_NODES = None


def nodes_for(run):
    global _NODES
    if _NODES is None:
        _NODES = {c for c in {n['class_type'] for n in run.values()} if request('/object_info/' + c)}
    return _NODES


def run(groups, only=None, force=False):
    LOG.mkdir(parents=True, exist_ok=True)
    ledger_path = LOG / 'concepts.json'
    ledger = read(ledger_path) if ledger_path.exists() else []
    gi = 0
    for g, items in GROUPS.items():
        gi += 1
        if groups and g not in groups:
            continue
        (OUT / g).mkdir(parents=True, exist_ok=True)
        for i, (cid, (kind, text)) in enumerate(items.items()):
            if only and cid not in only:
                continue
            out = OUT / g / f'{cid}.png'
            if out.exists() and not force:
                continue
            wf = graph('flux_concept_api.json')
            lead = ''
            if kind in ('scene', 'hud') and not cid.endswith('2'):     # x2 plates stay at eye level for mood
                lead = 'High-angle isometric three-quarter strategy game view looking down into the space. '
            prompt = lead + text + SUFFIX[kind] + STYLE
            w, h = SIZES[kind]
            seed = 950000 + gi * 1000 + i * 37
            wf['2']['inputs']['text'] = prompt
            wf['4']['inputs'].update(width=w, height=h)
            wf['5']['inputs'].update(seed=seed, steps=4)
            prefix = f'DS_factory/U05/{cid}_{uuid4().hex[:10]}'
            wf['7']['inputs']['filename_prefix'] = prefix
            validate(wf, nodes_for(wf))
            t0 = time.time()
            for attempt in range(3):
                try:
                    files = submit(wf, prefix, 600, LOG / 'last-job.json')
                    break
                except (ConnectionError, OSError) as e:
                    print('retry', cid, e, flush=True); time.sleep(5)
            else:
                raise RuntimeError(f'{cid}: ComfyUI unreachable')
            png = next(f for f in files if f.suffix == '.png')
            shutil.copyfile(png, out)
            rec = dict(id=cid, group=g, kind=kind, file=f'concepts/{g}/{out.name}', model='flux1-schnell-fp8.safetensors',
                       workflow='flux_concept_api.json', seed=seed, steps=4, size=[w, h], prompt=prompt, sha256=digest(out),
                       seconds=round(time.time() - t0, 1), paid_pln=0, direction=GROUP_DIRECTION[g], status='ART REVIEW REQUIRED')
            ledger = [r for r in ledger if r['id'] != cid] + [rec]
            write(ledger_path, ledger)
            print(cid, rec['seconds'], flush=True)
    (LOG / 'last-job.json').unlink(missing_ok=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('stage', choices=['run'])
    p.add_argument('--group', default='')
    p.add_argument('--only', default='')
    p.add_argument('--force', action='store_true')
    a = p.parse_args()
    groups = {x.strip() for x in a.group.split(',') if x.strip()} or None
    only = {x.strip() for x in a.only.split(',') if x.strip()} or None
    with exclusive():
        run(groups, only, a.force)

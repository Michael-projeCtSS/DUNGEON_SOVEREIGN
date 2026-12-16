"""VIS-04 (U09): UI icon and UI material batch with local FLUX schnell (ComfyUI, Apache-2.0, 0 PLN).

One shared style suffix keeps the set coherent (stylized hand-painted dark fantasy, original - no Warcraft icons, no
heraldry of real factions). Each icon is generated in `variants` seeds into art/source/ui/vis/raw/<set>/<id>_<v>.png;
`pick` copies the chosen variant (default A) to the Unity kit, cropped square, 256 px:
Assets/DungeonSovereign/Resources/UI/V2/Icons/<id>.png. Materials (tileable surfaces for 9-slice frames) go to
art/source/ui/vis/raw/materials and are composed into frames by tools/ui/vis_frames.py.

python tools/local_ai/vis_ui_icons.py gen [--only id,id] [--variants 2]
python tools/local_ai/vis_ui_icons.py pick [id=B ...]
"""
import argparse
import copy
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools' / 'local_ai'))
import asset_factory as af  # noqa: E402
import gpu_guard  # noqa: E402

RAW = ROOT / 'art' / 'source' / 'ui' / 'vis' / 'raw'
KIT = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign' / 'Resources' / 'UI' / 'V2' / 'Icons'

STYLE = ('square game ability icon, stylized hand-painted dark fantasy strategy game art, bold readable central shape, '
         'strong silhouette, dramatic rim light, rich but limited palette, painterly texture, dark vignette background, '
         'no text, no letters, no border, no frame, centered composition')
MAT = 'seamless tileable texture, flat orthographic top view, even lighting, no perspective, no objects, game UI material, hand-painted stylized'

ICONS = {
    # Lord powers (LordAction) and modes
    'lord_reinforce': 'two skeletal warriors rising from a glowing pale-blue summoning circle in cracked black stone',
    'lord_empower': 'a skeletal clawed hand gripping a sword wreathed in cold blue soul fire',
    'lord_trap': 'a dark runic floor trap with iron spikes erupting and frost-blue runes glowing',
    'lord_auto': 'an ornate black iron hourglass with pale blue soul sand and small skull finial',
    'lord_will': 'a floating pale-blue soul flame inside an iron crown of bone',
    'res_souls': 'a cluster of small translucent wailing soul wisps, pale cyan glow',
    # hero classes (original treatment)
    'class_warrior': 'a heavy notched greatsword crossed with a battered round iron shield',
    'class_paladin': 'a radiant warhammer over a tall kite shield with a golden sun emblem',
    'class_hunter': 'a recurve longbow with a nocked arrow and a wolf fang charm',
    'class_rogue': 'two curved daggers dripping green poison crossed in shadow',
    'class_priest': 'a glowing white-gold holy chalice with rays of soft light',
    'class_shaman': 'a carved wooden totem with a crackling lightning bolt and a water swirl',
    'class_mage': 'a floating crystal orb of swirling frost and arcane violet energy above an open palm',
    'class_warlock': 'a green fel flame burning in a horned skull',
    'class_druid': 'a gnarled oak staff sprouting leaves with a bear claw mark',
    # roles
    'role_tank': 'a massive tower shield made of iron, front view, dented and riveted',
    'role_healer': 'a glowing green-gold healing rune cross of light',
    'role_melee': 'a single bloody broadsword pointing down',
    'role_ranged': 'a single arrow in flight with motion trail',
    'role_caster': 'a crackling magic spark bursting from a wand tip',
    # statuses
    'st_stun': 'stars and a cracked helmet, stunning blow impact',
    'st_dodge': 'a blurred afterimage silhouette sidestepping a blade',
    'st_curse': 'a purple necrotic skull mark curse sigil dripping shadow',
    'st_wall': 'a wall of overlapping glowing shields',
    'st_power': 'a fist surrounded by a red-orange power aura',
    'st_dead': 'a cracked skull on a dark tombstone',
    # boss mechanics
    'boss_enrage': 'a screaming horned demon skull engulfed in red flame, enrage',
    'boss_cast': 'a pair of skeletal hands channeling a cold blue spell circle',
    'boss_phase': 'a cracked frozen crown split in two halves',
    # hero abilities (CombatSim cooldown keys)
    'ab_wall': 'a knight bracing behind a huge shield wall, shield bash glow',
    'ab_taunt': 'a roaring warrior helmet with a red challenge shout wave',
    'ab_slam': 'a shield slamming the ground with a shockwave of dust',
    'ab_thunder': 'a hammer striking the ground with blue thunder rings',
    'ab_dispel': 'a hand of light shattering a purple curse chain',
    'ab_ward': 'a translucent golden protective bubble around a small figure',
    'ab_group': 'three green healing rays descending on three silhouettes',
    'ab_focus': 'a praying priest silhouette with a pillar of warm light',
    'ab_backstab': 'a dagger plunging into a back from shadow, red slash',
    'ab_volley': 'a rain of arrows falling from a dark sky',
    'ab_blizzard': 'a swirling blizzard of ice shards from a storm cloud',
    'ab_evocation': 'a mage absorbing a spiral of blue arcane energy',
    'ab_kick': 'an armored boot kicking and breaking a glowing spell sigil',
    # resources
    'res_mana': 'a glowing deep-blue mana crystal droplet',
    'res_rage': 'a burning red angry flame fist',
    'res_energy': 'a bright yellow lightning spark',
    'res_focus': 'an aiming eye with crosshair reticle in green',
}
MATERIALS = {
    'mat_black_stone': 'dark weathered black basalt stone blocks, subtle cracks, cold blue-grey',
    'mat_dark_iron': 'dark forged iron plate, hammered, slightly rusty edges, cold steel highlights',
    'mat_bone': 'polished old ivory bone surface with fine cracks and pores',
    'mat_parchment': 'dark aged leather surface, worn, deep brown',
    'mat_wood': 'dark oak wood planks, rough grain, tribal carved notches',
    'mat_leather': 'stitched tanned hide leather, rough tribal, warm brown',
    'mat_light_stone': 'pale grey castle limestone blocks, clean royal masonry',
    'mat_steel': 'polished blued steel plate with subtle engraving lines, navy tint',
}


def run(prompt, seed, size, prefix, record):
    g = af.graph('flux_concept_api.json')
    g = copy.deepcopy(g)
    af.input_set(g, '2', 'text', prompt, 'CLIPTextEncode')
    for k in ('width', 'height'):
        af.input_set(g, '4', k, size, 'EmptySD3LatentImage')
    af.input_set(g, '5', 'seed', seed, 'KSampler')
    af.input_set(g, '7', 'filename_prefix', prefix, 'SaveImage')
    files = af.submit(g, prefix, 600, record)
    return [x for x in files if x.suffix.lower() == '.png'][0]


def gen(args):
    only = set(args.only.split(',')) if args.only else None
    jobs = [('icons', k, f'{v}, {STYLE}', 768) for k, v in ICONS.items()] + [('materials', k, f'{v}, {MAT}', 1024) for k, v in MATERIALS.items()]
    jobs = [j for j in jobs if not only or j[1] in only]
    manifest_p = RAW / 'manifest.json'
    manifest = json.loads(manifest_p.read_text(encoding='utf-8')) if manifest_p.is_file() else {'model': 'flux1-schnell-fp8 (Apache-2.0), local ComfyUI', 'cost_pln': 0, 'items': {}}
    with gpu_guard.heavy_job('flux', f'vis_ui_icons:{len(jobs)}x{args.variants}', min_vram_gb=6.0, meta={'jobs': len(jobs)}):
        for kind, key, prompt, size in jobs:
            d = RAW / kind
            d.mkdir(parents=True, exist_ok=True)
            for i in range(args.variants):
                v = chr(65 + i)
                seed = 1000 + 17 * i + sum(map(ord, key))
                png = run(prompt, seed, size, f'DS_vis/{key}_{v}', d / f'.{key}_{v}_job.json')
                (d / f'{key}_{v}.png').write_bytes(png.read_bytes())
                (d / f'.{key}_{v}_job.json').unlink(missing_ok=True)
                manifest['items'][f'{key}_{v}'] = {'kind': kind, 'prompt': prompt, 'seed': seed, 'size': size}
                print(key, v, flush=True)
    manifest_p.write_text(json.dumps(manifest, ensure_ascii=False, indent=1), encoding='utf-8')


def pick(args):
    from PIL import Image, ImageDraw, ImageFilter
    KIT.mkdir(parents=True, exist_ok=True)
    choice = dict(x.split('=') for x in args.choices)
    for key in ICONS:
        src = RAW / 'icons' / f'{key}_{choice.get(key, "A")}.png'
        if not src.is_file():
            continue
        im = Image.open(src).convert('RGB')
        w, h = im.size; c = int(w * 0.05)   # trim the 5% rim (FLUX sometimes paints a paper edge)
        im = im.crop((c, c, w - c, h - c)).resize((256, 256), Image.LANCZOS)
        # soft inner vignette so every icon sits in the frame the same way
        m = Image.new('L', (256, 256), 0)
        ImageDraw.Draw(m).ellipse((-40, -40, 296, 296), fill=255)
        m = m.filter(ImageFilter.GaussianBlur(28))
        dark = Image.new('RGB', (256, 256), (8, 8, 12))
        Image.composite(im, dark, m).save(KIT / f'{key}.png')
    (RAW.parent / 'picks.json').write_text(json.dumps({k: choice.get(k, 'A') for k in ICONS}, indent=1), encoding='utf-8')
    print('kit:', KIT)


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest='cmd', required=True)
    g = sub.add_parser('gen'); g.add_argument('--only'); g.add_argument('--variants', type=int, default=2)
    p = sub.add_parser('pick'); p.add_argument('choices', nargs='*')
    a = ap.parse_args()
    gen(a) if a.cmd == 'gen' else pick(a)

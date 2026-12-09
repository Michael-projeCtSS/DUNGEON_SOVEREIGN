"""Animation Factory · catalogue (U09). Reads the Blender scan (.local/anim_work/scan.jsonl, tools/anim_factory/scan_fbx.py)
and writes the versioned catalogue art/animation_catalog.{json,csv} plus a summary for the sprint report.

Only metadata is versioned. Raw library files stay in .local/anim_sources (originals, untouched) and
.local/anim_work/extracted (working copy); Mixamo material is never published (licence: use inside a game, no
redistribution of the animation files).

usage: python tools/anim_factory/build_catalog.py [--scan .local/anim_work/scan.jsonl] [--sprint U09]
"""
import argparse
import csv
import hashlib
import json
import re
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]

LIBS = {  # top folder of the working copy -> (library, licence, distribution rule)
    'Quaternius-Universal-Animation-Library-Standard': ('Quaternius UAL 1 Standard', 'CC0-1.0', 'free'),
    'Quaternius-Universal-Animation-Library-2-Standard': ('Quaternius UAL 2 Standard', 'CC0-1.0', 'free'),
    'KayKit-Character-Animations-Free-1.1': ('KayKit Character Animations 1.1', 'CC0-1.0', 'free'),
    'KinemIQ_Free_Animations_CC0_FBX': ('KinemIQ Free Animations', 'CC0-1.0 (motion from Quaternius UAL)', 'free'),
}
MIXAMO = ('Mixamo', 'Adobe Mixamo terms: use in projects/games incl. commercial; no redistribution of raw animation files',
          'local-only')

# category rules: first match wins (order matters); every clip gets one functional category
CATS = [
    ('Death', r'death|dying|die\b|defeat'),
    ('Knockback', r'knock|fall|stun|flying back'),
    ('Hit reactions', r'hit|impact|react|damage'),
    ('Social', r'talk|wave|cheer|dance|clap|bow\b|salute|point|yell|argu|laugh|greet|sit|lean|interact|pick ?up|kneel|pray|victory|celebrat'),
    ('Summoning', r'summon|conjur'),
    ('Healing', r'heal|bless|buff|power ?up'),
    ('Spellcasting', r'spell|cast|magic|mage|1h_magic|2h_magic|standing_2h|channel'),
    ('Stealth', r'sneak|crouch|stealth|creep'),
    ('Bow', r'bow|arrow|longbow|aim'),
    ('Crossbow', r'crossbow'),
    ('Staff', r'staff'),
    ('Two-handed weapon', r'great ?sword|2h|two ?hand|greatsword'),
    ('Axe', r'axe'),
    ('Sword and shield', r'shield|block'),
    ('Dual wield', r'dual'),
    ('One-handed weapon', r'sword|slash|stab|attack|melee|punch|kick|combo|strike|jab|cross|hook|swing'),
    ('Creature movement', r'zombie|creature|crawl|mutant|monster|scream|roar'),
    ('Combat locomotion', r'strafe|combat|fight'),
    ('Locomotion', r'walk|run|jog|sprint|turn|idle|start|stop|jump|land|roll|dodge|climb|swim|push|stairs'),
]
WEAPON = [('greatsword', r'great ?sword'), ('sword_shield', r'shield'), ('axe', r'axe'), ('bow', r'bow|arrow'),
          ('staff', r'staff'), ('sword', r'sword|slash|stab'), ('magic', r'magic|spell|cast'), ('unarmed', r'punch|kick|jab|hook')]
PACK_WEAPON = {'Great Sword Pack': 'greatsword', 'Pro Sword and Shield Pack': 'sword_shield', 'Pro Melee Axe Pack': 'axe',
               'Pro Longbow Pack': 'bow', 'Longbow Locomotion Pack': 'bow', 'Pro Magic Pack': 'magic', 'Magic Locomotion Pack': 'magic'}
CLASS_BY_WEAPON = {
    'greatsword': ['Warrior', 'Paladin', 'Death Sovereign'], 'sword_shield': ['Warrior', 'Paladin'], 'axe': ['Warrior', 'Shaman'],
    'bow': ['Hunter'], 'staff': ['Mage', 'Priest', 'Druid', 'Warlock'], 'magic': ['Mage', 'Warlock', 'Priest', 'Shaman', 'Druid'],
    'sword': ['Warrior', 'Rogue', 'Paladin'], 'unarmed': ['Rogue', 'Monk (proposal)'], 'none': ['all'],
}
CAT_FAMILIES = {'Creature movement': ['undead', 'creature'], 'Social': ['humanoid', 'cinematic']}
CINEMATIC = re.compile(r'talk|sit|stand ?up|kneel|pray|point|yell|salute|bow\b|victory|cheer|power ?up|summon|death|defeat|interact|pick ?up')


def clean(action):
    n = action.split('|')
    n = [p for p in n if p not in ('Armature', 'Layer0', 'BaseLayer', 'mixamo.com')] or n
    return n[-1]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--scan', default=str(ROOT / '.local/anim_work/scan.jsonl'))
    ap.add_argument('--sprint', default='U09')
    a = ap.parse_args()
    rows = [json.loads(l) for l in Path(a.scan).read_text(encoding='utf-8').splitlines() if l.strip()]
    errors = [r for r in rows if r.get('error')]
    clips = [r for r in rows if not r.get('error')]
    src = ROOT / '.local/anim_sources'
    single_hash = {}
    for f in src.glob('*.fbx'):
        single_hash[f.name] = hashlib.sha256(f.read_bytes()).hexdigest()[:16]
    out, seen_fp = [], {}
    for r in clips:
        top = r['file'].split('/')[0]
        if top == '_single_fbx':
            lib, lic, dist = MIXAMO; pack = 'Mixamo (pojedyncze pliki)'
        elif top in LIBS:
            lib, lic, dist = LIBS[top]; pack = top
        else:
            lib, lic, dist = MIXAMO; pack = top
        fname = Path(r['file']).stem
        action = clean(r['action'])
        name = action if action.lower() not in ('take 001', 'mixamo.com', '') and r['family'] != 'mixamo' else fname
        text = (name + ' ' + pack).lower()
        cat = next((c for c, rx in CATS if re.search(rx, name.lower())), None) or next((c for c, rx in CATS if re.search(rx, text)), 'Locomotion')
        weapon = PACK_WEAPON.get(pack) or next((w for w, rx in WEAPON if re.search(rx, text)), 'none')
        if cat in ('Locomotion',) and weapon not in ('none',) and re.search(r'walk|run|strafe|idle|turn|jog', name.lower()):
            cat = 'Combat locomotion'
        fam = CAT_FAMILIES.get(cat, ['humanoid'])
        if 'zombie' in text:
            fam = ['undead', 'humanoid']
        if 'creature' in text:
            fam = ['creature', 'humanoid']
        if 'female' in text:
            fam = ['humanoid_female']
        rm = (r.get('hips_disp_xy') or 0) > 0.15 or (r.get('root_disp_xy') or 0) > 0.15
        loop = (r.get('loop_err') or 1) < 0.02 or bool(re.search(r'loop|idle', name.lower()))
        key = (r['fingerprint'], r['frames'])
        dup_of = seen_fp.get(key)
        aid = 'ANIM-' + hashlib.sha1((r['file'] + '|' + r['action']).encode()).hexdigest()[:10].upper()
        if not dup_of:
            seen_fp[key] = aid
        out.append({
            'id': aid, 'name': name, 'library': lib, 'pack': pack, 'license': lic, 'distribution': dist,
            'file': r['file'], 'action': r['action'], 'skeleton_family': r['family'], 'bones': r['bones'],
            'skin_in_file': r['meshes'] > 0, 'fps': r['fps_scene'], 'frames': r['frames'], 'length_s': r['length_s'],
            'root_motion': rm, 'root_travel_m': r.get('hips_disp_xy'), 'hips_height_m': r.get('hips_height'),
            'loop': loop, 'loop_err': r.get('loop_err'), 'category': cat, 'weapon': weapon,
            'target_classes': CLASS_BY_WEAPON.get(weapon, ['all']), 'target_families': fam,
            'cinematic': bool(CINEMATIC.search(name.lower())), 'duplicate_of': dup_of,
            'humanoid_compatible': r['family'] in ('mixamo', 'quaternius_universal') and r['bones'] >= 22,
            'retarget_status': 'NOT STARTED', 'art_status': 'NOT REVIEWED', 'issues': [],
        })
    # files that exist twice as identical bytes (single downloads vs pack contents)
    for o in out:
        if o['file'].startswith('_single_fbx/'):
            h = single_hash.get(Path(o['file']).name)
            twins = [p.name for p in src.glob('*.fbx') if single_hash.get(p.name) == h and p.name != Path(o['file']).name]
            if twins:
                o['issues'].append('identical bytes: ' + ', '.join(twins))
    cat_path = ROOT / 'art/animation_catalog.json'
    cat_path.write_text(json.dumps({'generated_by': 'tools/anim_factory/build_catalog.py', 'clips': out,
                                    'scan_errors': [{'file': e['file'], 'error': e['error']} for e in errors]},
                                   ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    with (ROOT / 'art/animation_catalog.csv').open('w', newline='', encoding='utf-8') as fo:
        cols = ['id', 'name', 'library', 'pack', 'license', 'distribution', 'category', 'weapon', 'fps', 'frames', 'length_s',
                'root_motion', 'loop', 'skeleton_family', 'bones', 'skin_in_file', 'cinematic', 'duplicate_of', 'retarget_status', 'art_status']
        w = csv.DictWriter(fo, fieldnames=cols, extrasaction='ignore'); w.writeheader(); w.writerows(out)
    for o in out:
        if o['library'].startswith('KinemIQ'):
            o['derived_from'] = 'Quaternius UAL (README: re-export of UAL motion on the same skeleton)'
            o['issues'].append('prefer the Quaternius UAL original')
        if o['library'].startswith('Quaternius') and re.search(r'_rm\b|_rm\.', o['file'].lower()):
            o['variant'] = 'root-motion version of the same UAL clip'
    uniq = [o for o in out if not o['duplicate_of']]
    motions = [o for o in uniq if not o.get('derived_from') and not o.get('variant')]
    summary = {
        'archives': len(list(src.glob('*.zip'))), 'single_files': len(list(src.glob('*.fbx'))),
        'libraries': sorted({o['library'] for o in out} | ({'Mixamo'} if any(o['library'] == 'Mixamo' for o in out) else set())),
        'packs': len({o['pack'] for o in out}),
        'clips_total': len(out), 'clips_unique': len(uniq), 'motions_unique_est': len(motions),
        'motions_unique_method': 'unique by motion fingerprint, minus KinemIQ re-exports and UAL _RM variants', 'duplicates': len(out) - len(uniq), 'scan_errors': len(errors),
        'by_category': dict(Counter(o['category'] for o in uniq).most_common()),
        'by_weapon': dict(Counter(o['weapon'] for o in uniq).most_common()),
        'by_library': dict(Counter(o['library'] for o in uniq).most_common()),
        'by_license': dict(Counter(o['license'].split(':')[0] for o in uniq).most_common()),
        'by_class': dict(Counter(c for o in uniq for c in o['target_classes']).most_common()),
        'by_family': dict(Counter(f for o in uniq for f in o['target_families']).most_common()),
        'fps': dict(Counter(str(o['fps']) for o in out)), 'root_motion': sum(o['root_motion'] for o in uniq),
        'loops': sum(o['loop'] for o in uniq), 'cinematic': sum(o['cinematic'] for o in uniq),
        'skeleton_families': dict(Counter(o['skeleton_family'] for o in out)),
        'missing_categories': [c for c, _ in CATS if c not in {o['category'] for o in uniq}] +
                              [c for c in ('Crossbow', 'Dual wield', 'Staff') if c not in {o['category'] for o in uniq} and c not in [x for x, _ in CATS]],
    }
    (ROOT / 'art/animation_catalog_summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(json.dumps(summary, ensure_ascii=False, indent=1))


if __name__ == '__main__':
    main()

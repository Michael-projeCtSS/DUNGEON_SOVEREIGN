"""U09 · GLOBAL CHARACTER EQUIPMENT STANDARD · classification and repair backlog of every rigged Meshy character.

Joins the measured audit (tools/blender/u09_equipment_audit.py -> equipment_audit.json) with the visual inventory
of each model's equipment (classified from the audit renders, see EQ_audit_head_board.jpg) and writes
  reports/U09/data/equipment_audit.{json,csv}
Thresholds: docs/CHARACTER_GEOMETRY_STANDARD.md, section EQ.

python tools/art/u09_equipment_classify.py [audit dir]
"""
import csv, json, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
AUDIT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'reports', 'U09', 'review', 'equipment', 'audit')

# id: (taxonomy, headgear, headgear class, rigid parts besides headgear, cloth parts, swappable helmet required)
INV = {
    'CRYPT-002': ('CRYPT_LORDS', 'hood', 'CLOTH', 'pauldrons, staff', 'hood, robe', False),
    'CRYPT-003': ('CRYPT_LORDS', 'horned crown-helm', 'RIGID', 'pauldrons, armour plates', 'cape', False),
    'CRYPT-004': ('CRYPT_LORDS', 'spiked crown', 'RIGID', 'pauldrons', 'robe', False),
    'CRYPT-005': ('CRYPT_LORDS', 'closed horned helmet + face mask', 'RIGID', 'pauldrons, plates', 'cape', False),
    'CRYPT-006': ('CRYPT_LORDS', 'crescent headdress', 'RIGID', 'ornaments', 'gown', False),
    'CRYPT-007': ('CRYPT_LORDS', 'none (hair)', '-', 'horned pauldrons', 'robe', False),
    'LDR-BULLKIN': ('RACIAL_LEADERS', 'none (anatomical horns)', '-', 'pauldrons', 'cloth wraps', False),
    'LDR-DWARF': ('RACIAL_LEADERS', 'crown band', 'RIGID', 'pauldrons, plates', '-', False),
    'LDR-GNOME': ('RACIAL_LEADERS', 'goggles on the head', 'RIGID', 'goggles, gear', 'coat', False),
    'LDR-GOBLIN': ('RACIAL_LEADERS', 'goggles on the head', 'RIGID', 'goggles', '-', False),
    'LDR-HELF': ('RACIAL_LEADERS', 'circlet', 'RIGID', 'ornaments', 'robe', False),
    'LDR-HUMAN': ('RACIAL_LEADERS', 'crown', 'RIGID', 'pauldrons, plates', 'cape', False),
    'LDR-OGRE': ('RACIAL_LEADERS', 'none (two heads)', '-', 'pauldrons, spikes', '-', False),
    'LDR-ORC': ('RACIAL_LEADERS', 'none (topknot)', '-', 'pauldrons', '-', False),
    'LDR-TROLL': ('RACIAL_LEADERS', 'none (crest hair)', '-', 'ornaments', '-', False),
    'LDR-UNDEAD': ('RACIAL_LEADERS', 'crown', 'RIGID', 'pauldrons', 'robe', False),
    'LDR-WELF': ('RACIAL_LEADERS', 'leaf circlet', 'RIGID', 'ornaments', 'robe', False),
    'LDR-WEREWOLF': ('RACIAL_LEADERS', 'none', '-', 'pauldrons', '-', False),
    'HERO-HEALER': ('MMORPG_HEROES', 'none (braids)', '-', '-', 'robe', True),
    'HERO-HUNTER': ('MMORPG_HEROES', 'none', '-', 'bracers', 'cloak', True),
    'HERO-MAGE': ('MMORPG_HEROES', 'none', '-', '-', 'robe', True),
    'HERO-ROGUE': ('MMORPG_HEROES', 'none (hood down)', '-', '-', 'hood, scarf', True),
    'HERO-TANK': ('MMORPG_HEROES', 'open-face helmet', 'RIGID', 'pauldrons, plates', '-', True),
    'CRE-ARMORED-ELITE': ('ELITES', 'helmet', 'RIGID', 'pauldrons, plates', '-', False),
    'CRE-FROST-KNIGHT': ('ELITES', 'closed horned helmet', 'RIGID', 'pauldrons, plates', 'cape', False),
    'CRE-GARGOYLE': ('CREATURES', 'none', '-', '-', '-', False),
    'CRE-GHOUL': ('CREATURES', 'none', '-', '-', 'rags', False),
    'CRE-ICE-CONSTRUCT': ('CREATURES', 'none (crystal body)', '-', 'crystals', '-', False),
    'CRE-NECROMANCER': ('CREATURES', 'hood', 'CLOTH', 'ornaments', 'hood, robe', False),
    'CRE-SKEL-ARCHER': ('CREATURES', 'hood', 'CLOTH', '-', 'hood, cloak', False),
    'CRE-SKEL-SWORD': ('CREATURES', 'none', '-', 'armour scraps', '-', False),
    'CRE-STITCHED-BRUTE': ('CREATURES', 'none', '-', '-', '-', False),
    'CRE-STONE-CONSTRUCT': ('CREATURES', 'none (stone body)', '-', 'stone plates', '-', False),
    'CRE-UNDEAD-GUARD': ('ELITES', 'crested helmet', 'RIGID', 'pauldrons', '-', False),
    'DS_BODY_r150k_mixamo': ('LEGENDARY_CHARACTERS', 'spiked crown-helm', 'RIGID', 'pauldrons, plates', 'cape (separate, CP020)', False),
}


def verdict(crown):
    return 'PASS' if crown < 0.01 else 'NEAR_RIGID' if crown < 0.03 else 'FAIL'


def fix(r, inv):
    tax, hg, cls, rigid, cloth, swap = inv
    c = r['crown_strain']['p95']; sh = r['shoulder_p95_max']
    steps = []
    if cls == 'RIGID':
        if swap:
            steps.append('P1: independent head + helmet (Blender cut leaves no head: Meshy body without helmet + helmet prop), HeadgearMount')
        elif c >= 0.01:
            steps.append('P2: Blender rigid-weight the %s to the Head chain (hidden head not required: not removable), re-audit < 1 %%' % hg)
    elif cls == 'CLOTH':
        steps.append('P3: hood: keep SKINNED to head+neck with a soft neck falloff; review in head-turn close-up')
    elif c >= 0.03:
        steps.append('P3: skull/face weights: Head chain above the jaw (head turn stretches the skull %.0f %%)' % (c * 100))
    if 'pauldron' in rigid and sh >= 0.01:
        steps.append('P2: pauldrons stretch %.0f %% p95 when the arm moves: separate rigid shoulder pieces on ShoulderRight/Left sockets or a twist helper bone' % (sh * 100))
    return steps or ['none: no rigid headgear; face deformation allowed']


def main():
    audit = json.load(open(os.path.join(AUDIT, 'equipment_audit.json'), encoding='utf-8'))
    rows = []
    for r in audit:
        inv = INV.get(r['id'])
        if inv is None or 'error' in r:
            rows.append({'id': r['id'], 'error': r.get('error', 'not classified')}); continue
        tax, hg, cls, rigid, cloth, swap = inv
        rows.append({
            'id': r['id'], 'taxonomy': tax, 'headgear': hg, 'headgear_class': cls,
            'rigid_parts': rigid, 'cloth_parts': cloth, 'swappable_helmet_required': swap,
            'height_m': r['height_m'], 'crown_p95_pct': round(r['crown_strain']['p95'] * 100, 1),
            'head_p95_pct': round(r['head_strain']['p95'] * 100, 1),
            'head_rigid_weight_pct': round(r['head_rigid_share'] * 100, 1),
            'shoulder_p95_pct': round(r['shoulder_p95_max'] * 100, 1),
            'headgear_verdict': verdict(r['crown_strain']['p95']) if cls == 'RIGID' else ('N/A' if cls == '-' else 'REVIEW'),
            'shoulder_verdict': ('FAIL' if r['shoulder_p95_max'] >= 0.03 else 'PASS') if 'pauldron' in rigid else 'N/A',
            'fix': ' | '.join(fix(r, inv)),
        })
    out = os.path.join(ROOT, 'reports', 'U09', 'data')
    json.dump(rows, open(os.path.join(out, 'equipment_audit.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    keys = [k for k in rows[0].keys()]
    with open(os.path.join(out, 'equipment_audit.csv'), 'w', newline='', encoding='utf-8') as fh:
        w = csv.DictWriter(fh, fieldnames=keys, extrasaction='ignore'); w.writeheader(); w.writerows(rows)
    from collections import Counter
    print('headgear', Counter(r.get('headgear_verdict') for r in rows))
    print('shoulders', Counter(r.get('shoulder_verdict') for r in rows))


if __name__ == '__main__':
    main()

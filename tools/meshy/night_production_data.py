"""U09 night production: queue / results / costs / asset manifest from the Meshy ledger (single source of truth).

python tools/meshy/night_production_data.py U09
Reads  reports/<S>/data/meshy/meshy_ledger.jsonl (+ leader_rigs.json, creatures.json)
Writes reports/<S>/data/night/NIGHT_PRODUCTION_{QUEUE,RESULTS,COSTS}.json and ASSET_MANIFEST.csv
Credits are Meshy subscription credits (Premium plan), not money: actual extra API cost stays 0 PLN; the subscription price is
NOT AVAILABLE here (not invented).
"""
import csv, json, sys
from collections import defaultdict
from pathlib import Path

S = sys.argv[1] if len(sys.argv) > 1 else 'U09'
ROOT = Path(__file__).resolve().parents[2]
D = ROOT / 'reports' / S / 'data'
led = [json.loads(l) for l in (D / 'meshy' / 'meshy_ledger.jsonl').read_text(encoding='utf-8').splitlines() if l.strip()]
out = D / 'night'; out.mkdir(parents=True, exist_ok=True)

# per-asset view
assets = defaultdict(lambda: dict(tasks=[], credits=0))
bal = [r for r in led if r.get('op') == 'balance']
for r in led:
    a = r.get('asset_id')
    if not a: continue
    e = assets[a]; e['tasks'].append({k: r.get(k) for k in ('task_id', 'op', 'status', 'cost', 'utc')})
    e['credits'] += r.get('cost') or 0

def group(a):
    return ('DEATH_SOVEREIGN' if a.startswith('DS') else 'LEGENDARY_LEADERS' if a.startswith('LDR') else 'CRYPT_LORDS' if a.startswith('CRYPT')
            else 'CREATURES' if a.startswith('CRE') else 'ARMORY' if a.startswith('ARM') else 'HERO_FACTORY' if a.startswith('HERO') else 'OTHER')

UNITY = {  # final in-engine state after the night (verified by U09LDR import results / Play Mode recordings)
    **{a: 'UNITY_ANIMATED' for a in ['LDR-HUMAN', 'LDR-DWARF', 'LDR-GNOME', 'LDR-HELF', 'LDR-WELF', 'LDR-WEREWOLF', 'LDR-ORC', 'LDR-TROLL',
                                      'LDR-GOBLIN', 'LDR-OGRE', 'LDR-UNDEAD', 'CRYPT-003', 'CRYPT-004']},
    **{a: 'UNITY_IMPORTED' for a in ['LDR-BULLKIN', 'CRYPT-002', 'CRYPT-005', 'CRYPT-006', 'CRYPT-007']},
    **{a: 'UNITY_ANIMATED' for a in ['CRE-SKEL-SWORD', 'CRE-SKEL-ARCHER', 'CRE-GHOUL', 'CRE-NECROMANCER', 'CRE-UNDEAD-GUARD', 'CRE-ARMORED-ELITE',
                                      'CRE-FROST-KNIGHT', 'CRE-GARGOYLE', 'CRE-STITCHED-BRUTE', 'CRE-ICE-CONSTRUCT']},
    **{a: 'UNITY_IMPORTED' for a in ['ARM-SWORD', 'ARM-AXE', 'ARM-HAMMER', 'ARM-DAGGER', 'ARM-BOW', 'ARM-ARCANE_STAFF', 'ARM-SHADOW_STAFF',
                                      'ARM-TRIBAL_TOTEM', 'ARM-KINGDOM_SHIELD', 'ARM-TRIBAL_SHIELD', 'ARM-CRYPT_SHIELD', 'ARM-RUNE_SHIELD',
                                      'ARM-HELM_A', 'ARM-HELM_B', 'ARM-SHOULDERS', 'ARM-CHEST_ARMOR', 'ARM-SPELLBOOK']},
    **{a: 'UNITY_ANIMATED' for a in ['HERO-TANK', 'HERO-HEALER', 'HERO-ROGUE', 'HERO-MAGE', 'HERO-HUNTER']},   # HEROES_playmode.mp4
    # Death Sovereign MESHY (owner ACCEPT_ART_SOURCE): one character PF_U09_DSM_Armed (body + cape on Unity Cloth + blade on WeaponGrip)
    'DS_BODY': 'UNITY_ANIMATED', 'DS_CAPE': 'UNITY_ANIMATED', 'DS_FROSTBLADE': 'UNITY_IMPORTED',
    'CRE-STONE-CONSTRUCT': 'UNITY_IMPORTED', 'CRE-WRAITH': 'MODEL_READY (Meshy rig: unsupported body, local rig backlog)',
}
NOTES = {
    'LDR-HELF': 'NEEDS_CLOTH_SEPARATION (robe)', 'LDR-WELF': 'NEEDS_CLOTH_SEPARATION (skirt)', 'LDR-UNDEAD': 'NEEDS_CLOTH_SEPARATION (robe)',
    'CRYPT-002': 'NEEDS_CLOTH_SEPARATION (robe)', 'CRYPT-004': 'NEEDS_CLOTH_SEPARATION (robe)', 'CRYPT-005': 'rig retry without fingers (first rig had no arm bones)',
    'CRE-STONE-CONSTRUCT': 'rig retry without fingers (first rig had no arm bones)', 'CRE-GARGOYLE': 'wings not rigged (biped rig only)',
    'LDR-ORC': 'IP check: silhouette close to a well-known orc chieftain, emblem must be differentiated',
    'ARM-SHOULDERS': 'NEEDS_CLOTH_SEPARATION (banner)', 'ARM-TRIBAL_TOTEM': 'head large vs shaft (size ESTIMATE)',
    'ARM-CHEST_ARMOR': 'dark steel/violet instead of ivory/emerald (reads as Crypt cuirass)',
    'ARM-CRYPT_SHIELD': 'ref retry (first ref was not a shield)', 'ARM-KINGDOM_SHIELD': 'heraldry adapted to griffin + crown, ivory/emerald/teal/gold',
    'HERO-TANK': 'U08 party tank re-coloured to Free Kingdoms (was blue/gold); ref v1 failed (4 arms); finger bones unnamed (not mapped)', 'HERO-HUNTER': 'skin changed from purple to natural (IP distance); rig without fingers',
    'HERO-MAGE': 'long robe removed; robe/cloth as separate mesh later', 'HERO-HEALER': 'tunic shortened', 'HERO-ROGUE': 'sash removed; hood lost in ref',
    'CRYPT-007': 'Void Lord from GD ref6; long robe removed (robe = separate Cloth mesh later)',
    'DS_BODY': 'material v2 (dark royal steel, silver filigree, ice emission); one prefab with cape + blade; Death grounded (GroundContact); throne intro scene (local)', 'DS_CAPE': 'HP cape decimated 14k (UVs/4K embroidery kept), Unity Cloth + floor collision',
    'DS_FROSTBLADE': 'HP blade decimated 24k + LOD1 9.6k, WeaponGrip (grip solved from source clips); neutral name in repo',
    'LDR-BULLKIN': 'IP: use the name Bullkin only', 'LDR-WEREWOLF': 'IP: use the name Werewolf only',
}
# stage model (GD section 9): source -> optimized -> imported -> rigged -> animated -> tested -> art accepted (owner only)
PROPS = ('ARM', 'DS_FROSTBLADE')
TESTED = {  # Play Mode recordings that show the asset animating in Unity (file under reports/<S>/review/meshy/)
    **{a: 'leaders/LEADERS_playmode.mp4' for a in ['LDR-HUMAN', 'LDR-DWARF', 'LDR-GNOME', 'LDR-HELF', 'LDR-WELF', 'LDR-WEREWOLF', 'LDR-ORC', 'LDR-TROLL',
                                                    'LDR-GOBLIN', 'LDR-OGRE', 'LDR-UNDEAD', 'CRYPT-003', 'CRYPT-004']},
    **{a: 'leaders/CREATURES_playmode.mp4' for a in ['CRE-SKEL-SWORD', 'CRE-SKEL-ARCHER', 'CRE-GHOUL', 'CRE-NECROMANCER', 'CRE-UNDEAD-GUARD',
                                                      'CRE-ARMORED-ELITE', 'CRE-FROST-KNIGHT', 'CRE-GARGOYLE', 'CRE-STITCHED-BRUTE', 'CRE-ICE-CONSTRUCT']},
    **{a: 'leaders/HEROES_playmode.mp4' for a in ['HERO-TANK', 'HERO-HEALER', 'HERO-ROGUE', 'HERO-MAGE', 'HERO-HUNTER']},
    **{a: 'ds/DSM_v3_armed_playmode.mp4' for a in ['DS_BODY', 'DS_CAPE', 'DS_FROSTBLADE']},
}
DS_PREFAB = {'DS_BODY': 'PF_U09_DSM_Armed', 'DS_CAPE': 'PF_U09_DSM_Armed', 'DS_FROSTBLADE': 'PF_U09_DSM_Blade'}


def stages(a, st, tasks):
    ops = {t['op'] for t in tasks}
    prop = a.startswith(PROPS)
    return dict(
        stage_source=True,
        stage_optimized=bool(ops & {'remesh_model', 'multi_image_to_3d', 'image_to_3d'}) or a.startswith('DS'),   # generated with should_remesh / remeshed
        stage_imported=st.startswith('UNITY'),
        stage_rigged='N/A (prop)' if prop else 'skinned to the DSM skeleton (+ Unity Cloth)' if a == 'DS_CAPE' else ('rig_model' in ops and st.startswith('UNITY')),
        stage_animated='N/A (prop)' if prop else st == 'UNITY_ANIMATED',
        stage_tested=TESTED.get(a, False),
        stage_art='ART REVIEW REQUIRED')


rows = []
for a in sorted(assets):
    e = assets[a]
    st = UNITY.get(a, 'SOURCE_ONLY')
    rows.append(dict(asset_id=a, group=group(a), status=st, art_status='ART REVIEW REQUIRED', credits=e['credits'], tasks=len(e['tasks']),
                     last_task=e['tasks'][-1]['task_id'], note=NOTES.get(a, ''),
                     unity_prefab=(f'Prefabs/Characters/Unique/{DS_PREFAB[a]}.prefab' if a in DS_PREFAB else
                                   ('Prefabs/Characters/Leaders/PF_U09_' if a[:3] in ('LDR', 'CRY') else 'Prefabs/Equipment/U09/PF_U09_' if a[:3] == 'ARM' else 'Prefabs/Characters/Heroes/PF_U09_' if a[:4] == 'HERO' else 'Prefabs/Characters/Creatures/PF_U09_') + a.replace('-', '_') + '.prefab')
                     if st.startswith('UNITY') else '',
                     **stages(a, st, e['tasks']),
                     licence='Meshy Premium output - commercial terms to be verified by owner; NOT assumed CC0; binaries local-only (gitignored)'))
with open(out / 'ASSET_MANIFEST.csv', 'w', newline='', encoding='utf-8') as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)

by_group = defaultdict(int); by_op = defaultdict(int)
for r in led:
    if r.get('cost'): by_op[r.get('op')] += r['cost']; by_group[group(r.get('asset_id') or 'OTHER')] += r['cost']
logged = sum(by_op.values())
costs = dict(sprint=S, unit='Meshy credits (subscription), not PLN', plan='premium', downloads='unlimited',
             balance_events=bal, credits_logged_total=logged, credits_by_operation=dict(by_op), credits_by_group=dict(by_group),
             balance_start=3100, balance_last=bal[-1]['balance'] if bal else None,
             balance_delta=(3100 - bal[-1]['balance']) if bal else None,
             note='balance_delta can exceed credits_logged_total: early-night tasks (pilot, DS remeshes) logged before per-task cost fields; '
                  'the Meshy balance is authoritative. Subscription price: NOT AVAILABLE (not invented). Actual extra API cost: 0 PLN.')
(out / 'NIGHT_PRODUCTION_COSTS.json').write_text(json.dumps(costs, indent=1), encoding='utf-8')
(out / 'NIGHT_PRODUCTION_RESULTS.json').write_text(json.dumps(dict(sprint=S, assets=rows, counts={
    k: sum(1 for r in rows if r['status'].startswith(k)) for k in ('UNITY_ANIMATED', 'UNITY_IMPORTED', 'MODEL_READY', 'SOURCE_ONLY')}), indent=1), encoding='utf-8')
queue = dict(sprint=S, queues={
    'A_meshy': 'DONE tonight: 17 leaders/Crypt Lords sources+remesh+rig, 12 creatures 3D+remesh, 11 creature rigs; 17 armory refs (nano-banana-pro) + 17 armory 3D (meshy-7.1 PBR, remesh 10-30k); NEXT: Void Lord (ref6), back views CRYPT-005/006, heroes party (5), armour tiers; DONE also: hero party 5 (10 refs + 1 retry, 5 multi-view, 5 rigs)',
    'B_refs': 'DONE: 15 GD leader crops, 2 Crypt Lord T-pose refs, 12 clean creature refs, 17 armory production refs (board B, heraldry adapted) from owner library; NEXT: hero class refs, armor tiers',
    'C_blender': 'DONE: rig extraction, texture PBR conversion; NEXT: wraith custom rig, gargoyle wing bones, cloth separation (5 robes), DS cape sim mesh, LOD1-3',
    'D_unity': 'DONE: U09LDR importer, 17+11 prefabs, 3 lineups, 2 Play Mode videos; U09ARM importer, 17 armory prefabs + display render; NEXT: per-race controllers, weapon sockets on leaders, DS blade/cape integration, throne scene',
    'E_local': 'NOT RUN tonight (no local GPU generation needed)', 'F_audio': 'NOT RUN tonight', 'G_qa': 'DONE: rig/avatar QA per asset; NEXT: geometry gate A-D for leaders'})
(out / 'NIGHT_PRODUCTION_QUEUE.json').write_text(json.dumps(queue, indent=1), encoding='utf-8')
print(out, len(rows), 'assets;', logged, 'credits logged;', costs['balance_delta'], 'balance delta')

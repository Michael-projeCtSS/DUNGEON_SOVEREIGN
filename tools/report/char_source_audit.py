"""OPERATION CHARACTER RECONSTRUCTION · A1 machine table: every character prefab in main with its body source, hashes,
GUIDs, rig/face data, world use and Meshy task ids (ledger). Inputs: .local/charaudit/inventory.json (U09CharInventory.cs)
and reports/U09/data/meshy/meshy_ledger.jsonl. Output: docs/production/CHARACTER_SOURCE_AUDIT.json
python tools/report/char_source_audit.py
"""
import json, re, os
inv = json.load(open('.local/charaudit/inventory.json', encoding='utf-8'))
ledger = [json.loads(l) for l in open('reports/U09/data/meshy/meshy_ledger.jsonl', encoding='utf-8') if l.strip()]
tasks = {}
for r in ledger:
    a = r.get('asset') or r.get('asset_id') or ''
    tid = r.get('task_id') or r.get('id')
    if a and tid: tasks.setdefault(a, []).append({'op': r.get('op') or r.get('kind'), 'task': str(tid)[:13], 'utc': str(r.get('utc') or r.get('ts') or '')[:16]})
ROLE = {  # who uses the prefab in the U09 slice (U09BossActors probe, 16.12.2026)
    'PF_U09_HERO_TANK_C_MOD': 'Borin (tank) - world + portrait', 'PF_U09_HERO_HEALER': 'Alda (healer) - world + portrait',
    'PF_U09_HERO_ROGUE': 'Kesh (rogue) - world + portrait', 'PF_U09_HERO_HUNTER': 'Sylwen (hunter) - world + portrait',
    'PF_U09_HERO_MAGE': 'Ilmar (mage) - world + portrait', 'PF_U09_DSM_Armed': 'Krol Smierci (archetyp roboczy) - boss',
    'PF_U09_CRE_FROST_KNIGHT': 'Pan Kosci - boss (frost knight mesh, not a bone figure)', 'PF_U03_UndeadMale': 'adds (summons)'}
def asset_id(prefab):
    m = re.match(r'PF_U09_(HERO|LDR|CRE)_(.+)', prefab)
    return (m.group(1) + '-' + m.group(2).replace('_', '-')) if m else None
rows = []
for r in inv:
    name = os.path.basename(r['prefab'])[:-7]
    body = next((m for m in r['models'] if os.path.basename(m['path']).startswith(('SK_', 'SM_'))), (r['models'] or [{}])[0])
    aid = asset_id(name)
    t = []
    if aid:
        base = aid.replace('-MOD', '')
        for k, v in tasks.items():
            if k == aid or k == base or k.startswith(base + '-'): t += [dict(x, asset=k) for x in v]
    rows.append({'prefab': name, 'prefab_guid': r['guid'], 'in_world': r['inWorld'], 'role': ROLE.get(name, ''),
                 'tris': r['tris'], 'renderers': r['renderers'], 'bones': r['bones'], 'humanoid': r['human'],
                 'jaw_mapped': r['jaw'], 'eyes_mapped': r['eyes'], 'blendshapes': r['blendshapes'], 'shape_names': r.get('shapeNames'),
                 'controller': r['controller'], 'materials': r['materials'], 'tex_max': r['texMax'], 'parts': r['parts'],
                 'body_source': body.get('path'), 'body_guid': body.get('guid'), 'body_mtime': body.get('mtime'), 'body_sha1_12': body.get('sha1'),
                 'meshy_tasks': t[:8]})
rows.sort(key=lambda x: (not x['in_world'], x['prefab']))
json.dump({'generated': '2026-12-16', 'source': 'U09CharInventory.cs + meshy_ledger.jsonl', 'count': len(rows),
           'in_world': sum(r['in_world'] for r in rows), 'rows': rows}, open('docs/production/CHARACTER_SOURCE_AUDIT.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(rows), 'rows,', sum(r['in_world'] for r in rows), 'in world;', sum(1 for r in rows if r['meshy_tasks']), 'with Meshy tasks')

"""Animation Factory · quality audit report (U09 CP025, GD CP024: classify the installed clips and check feet, knees,
hips, head, loops and two-handed grips).

Reads the Unity measurements (AgentScripts/U09AnimQA.cs, copy in tools/unity/u09/) for each reference anatomy:
reports/U09/data/anim_qa/<anatomy>.jsonl, joins them with the library catalogue (art/animation_catalog.json) and
writes reports/U09/data/anim_qa/anim_qa.{json,csv} + anim_qa_summary.json.

Thresholds (per anatomy; the worst anatomy decides):
  ground   foot / toe lowest point vs the library median for that anatomy (retarget offset removed):
           WARN < -4 cm, FAIL < -7 cm (Death / Knockback / Social sitting: not judged)
  slide    looping locomotion cycles (>= 0.3 m/s; one-shot moves have no steady ground speed): median contact-foot speed / clip speed WARN > 0.35, FAIL > 0.6
  knee     samples with the knee bent > 25 deg and > 2 cm behind the hip-ankle line: WARN > 3, FAIL > 10
  head     head-to-spine angle WARN > 75 deg (except Death / Knockback / Hit reactions)
  loop     looping clips: first-last pose difference WARN > 5 cm, FAIL > 15 cm
  grip     two-handed weapon clips: mean palm distance WARN > 0.45 m
All values are measurements (NOT a substitute for the human motion review: ART REVIEW REQUIRED stays).

usage: python tools/anim_factory/qa_report.py
"""
import csv
import json
import re
import statistics
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/anim_factory'))
from build_catalog import CATS, WEAPON, PACK_WEAPON, CLASS_BY_WEAPON  # noqa: E402

QA = ROOT / 'reports/U09/data/anim_qa'
ANAT = {'human_male': 'człowiek M (U03F HumanMale)', 'dwarf_female': 'krasnoludka K (U03F DwarfFemale)'}
NOJUDGE_GROUND = {'Death', 'Knockback'}
NOJUDGE_HEAD = {'Death', 'Knockback', 'Hit reactions'}


def norm(s):
    return re.sub(r'[^a-z0-9]+', ' ', s.lower()).strip()


def source(path):
    if '/Library/Mixamo/' in path: return 'Mixamo', path.split('/Library/Mixamo/')[1].split('/')[0]
    if '/Library/Quaternius/' in path: return 'Quaternius UAL', Path(path).stem
    if '/Library/Meshy/' in path: return 'Meshy', 'DSM'
    if '/Animation/U09/' in path: return 'Własne (U09)', path.split('/Animation/U09/')[1].split('/')[0]
    if '/Animation/U03' in path: return 'Własne (U03)', 'U03'
    return 'inne', Path(path).parent.name


def main():
    cat = json.load(open(ROOT / 'art/animation_catalog.json', encoding='utf-8'))['clips']
    by_name = {}
    for c in cat:
        by_name.setdefault(norm(c['name']), c)
    recs = {}
    for tag in ANAT:
        f = QA / f'{tag}.jsonl'
        if not f.exists(): continue
        for line in open(f, encoding='utf-8'):
            r = json.loads(line); key = (r['path'], r['clip'])
            recs.setdefault(key, {})[tag] = r
    base = {t: statistics.median([v[t]['ground_min_m'] for v in recs.values() if t in v]) for t in ANAT if any(t in v for v in recs.values())}
    rows = []
    for (path, clip), per in sorted(recs.items()):
        lib, pack = source(path)
        nm = Path(path).stem if lib == 'Mixamo' or lib == 'Meshy' else clip.split('|')[-1]
        c = by_name.get(norm(nm))
        text = norm(nm + ' ' + pack)
        category = c['category'] if c else next((k for k, rx in CATS if re.search(rx, text)), 'Locomotion')
        weapon = c['weapon'] if c else (PACK_WEAPON.get(pack) or next((w for w, rx in WEAPON if re.search(rx, text)), 'none'))
        classes = c['target_classes'] if c else CLASS_BY_WEAPON.get(weapon, ['all'])
        lic = c['license'] if c else ('Adobe Mixamo terms' if lib == 'Mixamo' else 'CC0-1.0' if lib == 'Quaternius UAL' else 'Meshy (własne konto, licencja planu)' if lib == 'Meshy' else 'własne')
        loopish = any(per[t]['loop'] for t in per) or (bool(re.search(r'idle|walk|run|loop|jog|strafe|sprint', text)) and not re.search(r'jump|land|start|stop|to |turn|death|hit', text))
        issues, sev = [], 0
        verdicts = {}
        for t, r in per.items():
            iss, s = [], 0
            g = r['ground_min_m'] - base[t]
            if category not in NOJUDGE_GROUND and not re.search(r'sit|kneel|lying|crawl|prone|swim|roll|slide|lay|throne', text):
                if g < -0.07: iss.append(f'stopa pod podłogą {g * 100:.0f} cm'); s = max(s, 2)
                elif g < -0.04: iss.append(f'stopa pod podłogą {g * 100:.0f} cm'); s = max(s, 1)
            if loopish and category in ('Locomotion', 'Combat locomotion', 'Stealth') and r['speed_m_s'] >= 0.3 and r['slide_med_m_s'] >= 0:
                ratio = r['slide_med_m_s'] / r['speed_m_s']
                if ratio > 0.6: iss.append(f'poślizg stóp {ratio:.2f}× prędkości'); s = max(s, 2)
                elif ratio > 0.35: iss.append(f'poślizg stóp {ratio:.2f}× prędkości'); s = max(s, 1)
            if category in NOJUDGE_GROUND or re.search(r'swim|roll|slide|lay', text): pass
            elif r['knee_inverted_frames'] > 10: iss.append(f'odwrócone kolano ({r["knee_inverted_frames"]} próbek)'); s = max(s, 2)
            elif r['knee_inverted_frames'] > 3: iss.append(f'odwrócone kolano ({r["knee_inverted_frames"]} próbek)'); s = max(s, 1)
            if category not in NOJUDGE_HEAD and r['head_spine_max_deg'] > 75: iss.append(f'głowa/kręgosłup {r["head_spine_max_deg"]:.0f}°'); s = max(s, 1)
            if loopish:
                if r['loop_err_m'] > 0.15: iss.append(f'pętla niedomknięta {r["loop_err_m"] * 100:.0f} cm'); s = max(s, 2)
                elif r['loop_err_m'] > 0.05: iss.append(f'pętla niedomknięta {r["loop_err_m"] * 100:.0f} cm'); s = max(s, 1)
            if category == 'Two-handed weapon' and r['hand_gap_mean_m'] > 0.45 and not re.search(r'draw|sheath|death|hit|impact', text):
                iss.append(f'chwyt 2H: dłonie {r["hand_gap_mean_m"]:.2f} m'); s = max(s, 1)
            verdicts[t] = ['PASS', 'WARN', 'FAIL'][s]
            sev = max(sev, s); issues += [f'{t}: {x}' for x in iss]
        r0 = per.get('human_male') or next(iter(per.values()))
        rows.append(dict(clip=nm, take=clip, library=lib, pack=pack, path=path, category=category, weapon=weapon,
                         classes=classes, license=lic, skeleton='humanoid (Mecanim retarget: wszystkie rasy dwunożne)' if r0['humanoid'] else 'generic (tylko własny rig)',
                         locomotion=r0['speed_m_s'] >= 0.3, in_place=r0.get('in_place'), loop=loopish, length_s=r0['length_s'], speed_m_s=r0['speed_m_s'],
                         anatomy=verdicts, verdict=['PASS', 'WARN', 'FAIL'][sev], issues=issues, catalog_id=c['id'] if c else None,
                         art_review='ART REVIEW REQUIRED'))
    QA.mkdir(parents=True, exist_ok=True)
    json.dump(rows, open(QA / 'anim_qa.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    with open(QA / 'anim_qa.csv', 'w', newline='', encoding='utf-8') as f:
        w = csv.writer(f, delimiter=';')
        w.writerow(['clip', 'library', 'pack', 'category', 'weapon', 'classes', 'skeleton', 'locomotion', 'loop', 'length_s', 'speed_m_s', 'human_male', 'dwarf_female', 'verdict', 'issues'])
        for r in rows:
            w.writerow([r['clip'], r['library'], r['pack'], r['category'], r['weapon'], ','.join(r['classes']), r['skeleton'], r['locomotion'], r['loop'],
                        r['length_s'], r['speed_m_s'], r['anatomy'].get('human_male', ''), r['anatomy'].get('dwarf_female', ''), r['verdict'], ' | '.join(r['issues'])])
    summ = dict(clips=len(rows), anatomies={t: ANAT[t] for t in base}, ground_baseline_m={t: round(v, 3) for t, v in base.items()},
                verdict=dict(Counter(r['verdict'] for r in rows)), by_library=dict(Counter(r['library'] for r in rows)),
                by_category=dict(Counter(r['category'] for r in rows)), by_weapon=dict(Counter(r['weapon'] for r in rows)),
                fail_by_category=dict(Counter(r['category'] for r in rows if r['verdict'] == 'FAIL')),
                issue_types=dict(Counter(re.sub(r'[-0-9.,×°()]+.*', '', i.split(': ', 1)[1]).strip() for r in rows for i in r['issues'])),
                classes=dict(Counter(c for r in rows for c in r['classes'])),
                note='Pomiary automatyczne (Unity PlayableGraph, Foot IK, 25 próbek na klip, dwie anatomie). Odbiór ruchu przez człowieka: ART REVIEW REQUIRED.')
    json.dump(summ, open(QA / 'anim_qa_summary.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print(json.dumps(summ, ensure_ascii=False, indent=1))


if __name__ == '__main__':
    main()

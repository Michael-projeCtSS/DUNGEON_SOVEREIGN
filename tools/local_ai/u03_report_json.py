"""U03 · compose reports/U03/report.json from data/bases.json, data/tests.json and data/text.json, then render HTML.

python tools/local_ai/u03_report_json.py
"""
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
R = ROOT / 'reports/U03'
bases = json.loads((R / 'data/bases.json').read_text(encoding='utf-8'))
tests = json.loads((R / 'data/tests.json').read_text(encoding='utf-8'))
text = json.loads((R / 'data/text.json').read_text(encoding='utf-8'))


def overall(b):
    stages = [b['ref'], b['gen'], b['look'], b['rig']]
    if 'BLOCKED' in stages:
        return 'BLOCKED'
    if 'NOT RUN' in stages:
        return 'NOT RUN'
    return 'REVISE' if 'REVISE' in stages else 'PASS (wykonawca)'


rows = []
for key, b in bases.items():
    media = f'media/base_{key}.webp'
    row = dict(name=b['pl'], status=overall(b),
               evidence=f"Referencja {b['ref']} · generacja {b['gen']} · wygląd {b['look']} · rig {b['rig']} · "
                        f"tony {b.get('tones', 'NOT RUN')} · twarze {b.get('faces', 'NOT RUN')} · włosy NOT RUN · ubiór NOT RUN"
                        + (f" — {b['note']}" if b['note'] else ''))
    if (R / media).exists():
        row.update(file=media, link_label='Arkusz QA')
    rows.append(row)
counts = {}
for r in rows:
    counts[r['status']] = counts.get(r['status'], 0) + 1

report = dict(text)
report['metrics'] = text['metrics'] + [{'label': 'Macierz 24 baz (ocena wykonawcy)',
                                        'value': ' · '.join(f'{k}: {v}' for k, v in sorted(counts.items()))}]
report['tests'] = tests + rows
(R / 'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=1), encoding='utf-8')
print('report.json', counts)
subprocess.run([sys.executable, str(ROOT / 'tools/report.py'), str(R / 'report.json')], check=True)

"""U09 · download CC0 PBR textures from Poly Haven (official public API, no login, CC0 1.0) into .local/u09/cc0/<asset>/.

python tools/local_ai/u09_cc0.py <asset> [<asset> ...]   writes the 2k JPG maps (Diffuse, nor_gl, Rough, AO, Displacement) and info.json
(authors, dimensions in mm, licence, source URL, sha256 per file) for the art manifest. Files are images only; nothing is executed.
"""
import hashlib
import json
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / '.local/u09/cc0'
UA = {'User-Agent': 'DS-asset-fetch/1.0'}
MAPS = ['Diffuse', 'nor_gl', 'Rough', 'AO', 'Displacement']


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
        return r.read()


for a in sys.argv[1:]:
    d = OUT / a
    d.mkdir(parents=True, exist_ok=True)
    files = json.loads(get(f'https://api.polyhaven.com/files/{a}'))
    info = json.loads(get(f'https://api.polyhaven.com/info/{a}'))
    rec = dict(asset=a, source=f'https://polyhaven.com/a/{a}', license='CC0 1.0 (Poly Haven)', authors=info.get('authors'),
               dimensions_mm=info.get('dimensions'), files={})
    for m in MAPS:
        if m not in files:
            continue
        url = files[m]['2k']['jpg']['url']
        p = d / Path(url).name
        if not p.exists():
            p.write_bytes(get(url))
        rec['files'][m] = dict(name=p.name, url=url, sha256=hashlib.sha256(p.read_bytes()).hexdigest())
    (d / 'info.json').write_text(json.dumps(rec, indent=1), encoding='utf-8')
    print(a, rec['dimensions_mm'], len(rec['files']), 'maps')

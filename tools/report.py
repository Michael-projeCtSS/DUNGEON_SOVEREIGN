"""Generate a standalone sprint review with folder-local evidence."""
import html
import json
import sys
from pathlib import Path
from string import Template
from urllib.parse import urlparse

p = Path(sys.argv[1])
d = json.loads(p.read_text(encoding='utf-8-sig'))
if d.get('format')=='concept_atlas':
    from art_review import render
    render(p.parent,d)
    print(p.parent/'index.html')
    sys.exit(0)

def e(value):
    return html.escape(str(value), quote=True)

def items(key):
    return ''.join(f'<li>{e(value)}</li>' for value in d.get(key, []))

def local_file(path):
    if not path or urlparse(path).scheme or urlparse(path).netloc:
        raise ValueError(f'Niepoprawna ścieżka w raporcie: {path}')
    target = (p.parent / path).resolve()
    if not target.is_relative_to(p.parent.resolve()) or not target.is_file():
        raise ValueError(f'Brak lokalnego pliku w raporcie: {path}')
    return e(path)

def media(path, title):
    if not path:
        return ''
    src = local_file(path)
    suffix = Path(path).suffix.lower()
    if suffix in ('.mp4', '.webm'):
        return f'<video controls src="{src}"></video>'
    if suffix in ('.wav', '.mp3', '.ogg'):
        return f'<audio controls src="{src}"></audio>'
    if suffix not in ('.png', '.jpg', '.jpeg', '.webp', '.gif'):
        raise ValueError(f'Nieobsługiwane medium: {path}')
    return f'<a href="{src}" target="_blank" rel="noopener"><img src="{src}" alt="{e(title)}" loading="lazy"></a>'

def evidence_link(row):
    if not row.get('file'):
        return ''
    return f' <a href="{local_file(row["file"])}" target="_blank" rel="noopener">{e(row.get("link_label", "Dowód"))}</a>'

def images(key):
    return ''.join(f'<figure>{media(row["media"], row["title"])}<figcaption>{e(row["title"])}</figcaption></figure>' for row in d.get(key, []))

def choices():
    groups = []
    for group in d.get('choices', []):
        options = []
        for option in group['options']:
            preview = media(option.get("media"), option["title"])
            if option.get("media") == "":
                preview = '<p class="muted">Brak renderu · NOT RUN</p>'
            options.append(f'<article>{preview}'
                           f'<label><input type="radio" name="{e(group["id"])}" value="{e(option["id"])}"> '
                           f'{e(option["id"])} · {e(option["title"])}</label><p>{e(option["description"])}</p>'
                           f'{evidence_link(option)}</article>')
        groups.append(f'<fieldset><legend>{e(group["title"])}</legend><div class="gallery">{"".join(options)}</div>'
                      f'<button type="button" class="clear">Pozostaw wybór otwarty</button></fieldset>')
    return ''.join(groups)

def references():
    cards = []
    for row in d.get('references', []):
        url = urlparse(row['url'])
        if url.scheme != 'https' or not url.netloc:
            raise ValueError('Referencja wymaga adresu HTTPS')
        cards.append(f'<article><a href="{e(row["url"])}" target="_blank" rel="noopener noreferrer">{e(row["title"])}</a>'
                     f'<p>{e(row["note"])}</p></article>')
    return '<h2>Referencje stylistyczne</h2><div class="gallery">'+''.join(cards)+'</div>' if cards else ''

def costs():
    c = d.get('costs')
    if not c:
        return ''
    rows = ''.join(f'<tr><th scope="row">{e(r["label"])}</th><td><b>{e(r["value"])}</b></td><td>{e(r.get("note", ""))}</td></tr>' for r in c.get('rows', []))
    return ('<h2 id="koszty">Koszty</h2><table><thead><tr><th>Pozycja</th><th>Wartość</th><th>Uwagi</th></tr></thead><tbody>' + rows
            + '</tbody></table>' + (f'<p>{e(c["note"])}</p>' if c.get('note') else ''))

metrics = ''.join(f'<div class="metric"><small>{e(x["label"])}</small><strong>{e(x["value"])}</strong></div>' for x in d.get('metrics', []))
tests = ''.join(f'<tr><th scope="row">{e(x["name"])}</th><td><b>{e(x["status"])}</b></td><td>{e(x["evidence"])}{evidence_link(x)}</td></tr>' for x in d.get('tests', []))
sections = {
    'title': e(d['title']), 'version': e(d['version']), 'status': e(d['status']),
    'summary': e(d['summary']), 'metrics': metrics, 'choices': choices(),
    'tests': tests, 'shots': images('captures'), 'changes': items('changes'),
    'blockers': items('blockers'), 'next': items('next'),
    'lead': images('lead'), 'references': references() + costs(),
    'review_zip': ('<p><strong>Paczka dla Game Directora</strong><br><code>'+e(d['review_archive'])+'</code></p>') if d.get('review_archive') else '',
}
template = Path(__file__).with_name('report-template.html').read_text(encoding='utf-8')
(p.parent / 'index.html').write_text(Template(template).substitute(sections), encoding='utf-8')
print(p.parent / 'index.html')

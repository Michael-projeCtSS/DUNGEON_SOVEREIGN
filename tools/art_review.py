"""Visual concept review, including independent decisions at three levels."""
from html import escape
from pathlib import Path
from string import Template
import re

def render(folder, report):
    e=lambda value:escape(str(value),quote=True)
    plates=report['plates']
    version=report['version']
    if not re.fullmatch(r'ART-\d+',version):
        raise ValueError('Niepoprawny identyfikator przeglądu')
    navigation=[]
    sections=[]
    def select(label, attributes):
        options='<option value="">Bez decyzji</option>'+''.join(f'<option>{op}</option>' for op in ('ACCEPT','REVISE','REJECT','MIX'))
        return f'<label>{e(label)} <select {attributes}>{options}</select></label>'
    def picture(p,thumb=False):
        target=(folder/p['media']).resolve()
        if not target.is_file() or not target.is_relative_to(folder.resolve()):raise ValueError(p['media'])
        return f'<a class="art" href="{e(p["media"])}" target="_blank" rel="noopener" aria-label="Powiększ {e(p["id"])}"><img src="{e(p["media"])}" alt="{e(p["id"])} · {e(p["title"])}" loading="lazy"></a>'
    for category in report['choices']:
        id=category['id'];title=category['title']
        navigation.append(f'<a href="#{id}">{e(title)}</a>')
        cards=[]
        for p in (p for p in plates if p['category']==id):
            ident=e(p['id'])
            elements=''.join(f'<option value="{e(x["id"])}">{e(x["label"])}</option>' for x in p['elements'])
            control=select('Wybór dla wskazanego zakresu','class="judgment"')
            visual=picture(p)
            if 'before' in p:
                before=p['before']
                visual=(f'<div class="comparison"><figure><figcaption>{e(before["id"])} · wcześniej</figcaption>{picture(before)}</figure>'
                        f'<figure><figcaption>{ident} · kalibracja</figcaption>{visual}</figure></div>')
            note=f'<p class="review-note">{e(p["review"])}</p>' if p.get('review') else ''
            cards.append(f'<article data-plate="{ident}">{visual}<div class="caption"><small>{ident}</small><h3>{e(p["title"])}</h3>{note}</div>'
                f'<details class="feedback"><summary>Oceń planszę lub element</summary><div><label>Zakres <select class="part"><option value="">Cała plansza</option>{elements}</select></label>{control}'
                '<label>Uwagi <textarea class="note" rows="2" placeholder="Co zachować lub poprawić?"></textarea></label><span class="count"></span></div></details></article>')
        prefix=f'<section id="{id}"><header><h2>{e(title)}</h2>{select("Decyzja kategorii",f"data-category={id}")}</header>'
        sections.append(prefix+'<div class="grid">'+''.join(cards)+'</div></section>')
    families=[]
    for f in 'ABC':
        rows=[p for k in ('ROOM','OBJECTS','CHARACTERS') for p in plates if p['family']==f and p['category']==k]
        if rows:
            families.append(f'<h3>{f} · {e(rows[0]["title"])}</h3><div class="grid">'+''.join(f'<figure>{picture(p)}<figcaption>{e(p["id"])}</figcaption></figure>' for p in rows)+'</div>')
    template=Path(__file__).with_name('art-review-template.html').read_text(encoding='utf8')
    proof=''.join(f'<li><b>{e(r["status"])}</b> · {e(r["name"])}. {e(r["evidence"])}</li>' for r in report['tests'])
    limits=''.join(f'<li>{e(r)}</li>' for r in report.get('blockers',[]))
    family_section='<section id="rodziny"><h2>Rodziny obok siebie</h2>'+''.join(families)+'</section>' if families else ''
    method=''
    if report.get('method_summary'):
        method='<p class="review-note">'+e(report['method_summary'])+' <a href="analiza.md">Metoda, zgodność i alternatywy</a></p>'
    result=Template(template).substitute(nav=''.join(navigation),sections=''.join(sections),method=method,
        title=e(report['title']),version=version,storage_id=version.replace('-',''),
        heading=e(report.get('heading','Atlas koncepcyjny')),intro=e(report.get('intro',report['summary'])),
        analysis_label=e(report.get('analysis_label','Analiza siedmiu materiałów właściciela')),
        family_link='<a href="#rodziny">Rodzinami</a>' if families else '',families=family_section,
        proof=proof,limits=limits,package=e(report['review_archive']))
    (folder/'index.html').write_text(result,encoding='utf8')

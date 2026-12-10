"""Export one curated sprint and verify its offline review archive. Standard library only."""
import argparse
import hashlib
import html
import json
import os
import posixpath
import re
import subprocess
import tempfile
import zipfile
from html.parser import HTMLParser
from pathlib import Path, PurePosixPath
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
GROUPS = ('screenshots', 'concepts', 'assets_review', 'videos', 'tests')
IMAGE = {'.png', '.webp', '.jpg', '.jpeg', '.gif'}
ALLOWED = IMAGE | {'.json', '.txt', '.log', '.md', '.mp4', '.webm', '.html', '.css', '.js', '.svg', '.woff2', '.ogg', '.wav', '.mp3'}
LIMIT = 50_000_000
PRIVATE = re.compile(rb'-----BEGIN (?:OPENSSH |RSA |EC )?PRIVATE KEY-----|github_pat_[A-Za-z0-9_]{40,}|gh[pousr]_[A-Za-z0-9]{28,}|sk-[A-Za-z0-9_-]{32,}|https?://[^/\s:]+:[^/\s@]+@')
ATTR = re.compile(r'''(?i)\b(href|src|poster)\s*=\s*(["'])(.*?)\2''')
CSS = re.compile(r'''(?i)url\(\s*(["']?)([^)'"]+)\1\s*\)''')
STYLE = re.compile(r'(<style\b[^>]*>)(.*?)(</style>)',re.I|re.S)

def dump(value):
    return (json.dumps(value, ensure_ascii=False, indent=2)+'\n').encode()

def sha(data):
    return hashlib.sha256(data).hexdigest()

def local(reference):
    parsed = urlsplit(html.unescape(reference))
    return not parsed.scheme and not parsed.netloc and bool(parsed.path)

def relative_file(base, ref, boundary):
    name = unquote(urlsplit(html.unescape(ref)).path)
    if '\\' in name or ':' in name or name.startswith('/'):
        raise ValueError(f'Nieprzenośna ścieżka {ref}')
    path = (base / name).resolve()
    if not path.is_relative_to(boundary) or not path.is_file() or path.suffix.lower() not in ALLOWED:
        raise ValueError(f'Brak dopuszczonego pliku {ref}')
    return path

class Links(HTMLParser):
    def __init__(self):
        super().__init__()
        self.refs = []
        self.ids = set()

    def handle_starttag(self, tag, attrs):
        values = dict(attrs)
        if 'id' in values:
            self.ids.add(values['id'])
        for key in ('href','src','poster'):
            if values.get(key):
                self.refs.append(values[key])

def refs(text, suffix):
    if suffix == '.html':
        parser = Links()
        parser.feed(text)
        direct = parser.refs
    else:
        direct = []
    styles = [match[1] for match in STYLE.findall(text)] if suffix=='.html' else [text]
    return direct + [url.strip() for style in styles for _,url in CSS.findall(style)]

def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT, timeout=30, stderr=subprocess.PIPE).decode().strip()

def git_info():
    branch = git('branch','--show-current')
    head = git('rev-parse','HEAD')
    url = git('remote','get-url','origin')
    if '://' in url and urlsplit(url).username:
        raise ValueError('Remote zawiera dane użytkownika w URL')
    try:
        lines = git('ls-remote','origin','refs/heads/'+branch).splitlines()
        remote = lines[0].split()[0] if lines else 'brak gałęzi'
        sync = 'Zgodny ze zdalną gałęzią' if remote == head else 'Lokalny i zdalny commit są różne'
    except (subprocess.SubprocessError,OSError):
        remote, sync = 'nieustalony', 'NOT RUN · odczyt zdalnej gałęzi niedostępny'
    dirty = [l for l in git('status','--porcelain').splitlines() if l.strip()]
    subject = git('log','-1','--format=%s')
    date = git('log','-1','--format=%cI')
    return (f'# Git\n\nRepozytorium: {url}\n\nGałąź: {branch}\n\nCommit produkcyjny raportu (HEAD przy eksporcie): {head}\n\n'
            f'Temat: {subject}\n\nData commitu: {date}\n\nZdalny HEAD: {remote}\n\nSynchronizacja: {sync}\n\n'
            f'Drzewo robocze: {"zmienione (" + str(len(dirty)) + " plików: dane raportu lub cudze zmiany lokalne)" if dirty else "czyste"}\n\n'
            'Procedura: commit produkcyjny → report_intel --all → (commit danych raportu) → publish_review. '
            'Commit z danymi raportu jest potomkiem commitu produkcyjnego.\n').encode()

def classify(path):
    if path.suffix.lower() in IMAGE:
        return 'concepts' if path.parent.name.lower() in ('art','concepts','art-001') else 'screenshots'
    if path.suffix.lower() in ('.mp4','.webm'):
        return 'videos'
    return 'tests'

def collect(folder, report):
    index = folder/'index.html'
    locations = {index:'index.html'}
    by_digest = {}
    payload = {}
    def include(path, group=None, basename=None):
        if path in locations:
            return locations[path]
        group = group or classify(path)
        basename = basename or path.name
        if group not in GROUPS or not re.fullmatch(r'[\w. -]+',basename) or basename in ('.','..'):
            raise ValueError(f'Niepoprawna nazwa pliku {basename}')
        data = path.read_bytes()
        digest = sha(data)
        dest = by_digest.get(digest,group+'/'+basename)
        if dest in payload and payload[dest]!=data:
            raise ValueError(f'Kolizja nazw w paczce {dest}')
        by_digest[digest] = dest
        locations[path] = dest
        payload[dest] = data
        return dest

    for extra in report.get('review_files',[]):
        source = relative_file(ROOT,extra['source'],ROOT/'reports')
        include(source,extra['group'],extra.get('name'))

    def map_report(value):
        if isinstance(value,list):
            return [map_report(i) for i in value]
        if isinstance(value,dict):
            mapped = {}
            for key,child in value.items():
                if key in ('media','file') and isinstance(child,str) and child and local(child):
                    mapped[key] = include(relative_file(folder,child,folder))
                elif key != 'review_files':
                    mapped[key] = map_report(child)
            return mapped
        return value

    portable = map_report(report)
    def remap(source,dest,ref):
        if not local(ref):
            return ref
        target = relative_file(source.parent,ref,folder)
        archived = include(target)
        parsed = urlsplit(ref)
        return posixpath.relpath(archived,posixpath.dirname(dest) or '.') + ('?'+parsed.query if parsed.query else '') + ('#'+parsed.fragment if parsed.fragment else '')
    visited = set()
    while True:
        docs = [p for p in locations if p not in visited and p.suffix.lower() in ('.html','.css')]
        if not docs:
            break
        for p in docs:
            visited.add(p)
            dest = locations[p]
            text = p.read_text(encoding='utf-8-sig')
            if p.suffix.lower()=='.html':
                text = ATTR.sub(lambda m: m[1]+'='+m[2]+remap(p,dest,m[3])+m[2],text)
            def rewrite_css(style):
                return CSS.sub(lambda m:'url("'+remap(p,dest,m[2].strip())+'")',style)
            if p.suffix.lower()=='.html':
                text = STYLE.sub(lambda m:m[1]+rewrite_css(m[2])+m[3],text)
            else:
                text = rewrite_css(text)
            payload[dest] = text.encode()
    portable['detailed_results'] = {name:json.loads(data.decode('utf-8-sig')) for name,data in payload.items() if name.startswith('tests/') and name.endswith('.json')}
    payload['report.json'] = dump(portable)
    return payload

def review_text(report):
    sections = ['# '+report['title'],report['summary'],'## Wykonanie',*['- '+v for v in report.get('changes',[])],
                '## Wyniki',*['- '+v['name']+' — '+v['status']+'. '+v['evidence'] for v in report.get('tests',[])],
                '## Ograniczenia',*['- '+v for v in report.get('blockers',[])],'## Rekomendacje',*['- '+v for v in report.get('next',[])],
                '## Do decyzji właściciela',*['- '+g['id']+' — '+', '.join(o['id'] for o in g['options']) for g in report.get('choices',[])],
                'Otwórz index.html po rozpakowaniu całego archiwum. Możesz przesłać widoczny tekst wyborów do rozmowy.']
    return ('\n\n'.join(sections)+'\n').encode()

def build(path, payload, sprint):
    for name,data in payload.items():
        if PRIVATE.search(data) or re.search(rb'(?i)[a-z]:[\\/]+users[\\/]+(?!public[\\/])',data):
            raise ValueError(f'Prywatne dane w pliku {name}. Sprawdź źródło przed eksportem.')
    manifest = {'sprint':sprint,'algorithm':'SHA-256','manifest':'MANIFEST.json',
                'files':[{'path':k,'bytes':len(v),'sha256':sha(v)} for k,v in sorted(payload.items())]}
    with zipfile.ZipFile(path,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for name,data in sorted(payload.items()):
            z.writestr(name,data)
        z.writestr('MANIFEST.json',dump(manifest))
    verify(path)

def verify(path):
    with zipfile.ZipFile(path) as z:
        if z.testzip():
            raise ValueError('Niepoprawne CRC')
        names=z.namelist()
        records=json.loads(z.read('MANIFEST.json'))['files']
        # films split into the companion archive are referenced in place: unpacked into the same folder, they play in the report
        companion=set(json.loads(z.read('VIDEO_COMPANION.json'))['files']) if 'VIDEO_COMPANION.json' in names else set()
        if len(set(names))!=len(names) or set(names)!={r['path'] for r in records}|{'MANIFEST.json'}:
            raise ValueError('Manifest różni się od zawartości ZIP')
        for rec in records:
            name=rec['path']
            if PurePosixPath(name).is_absolute() or '..' in PurePosixPath(name).parts:
                raise ValueError(name)
            data=z.read(name)
            if sha(data)!=rec['sha256'] or len(data)!=rec['bytes']:
                raise ValueError('Niezgodny hash '+name)
            suffix=PurePosixPath(name).suffix.lower()
            if suffix in ('.html','.css'):
                text=data.decode('utf8')
                for ref in refs(text,suffix):
                    if local(ref):
                        target=posixpath.normpath(posixpath.join(posixpath.dirname(name),unquote(urlsplit(ref).path)))
                        if target not in names and target not in companion:
                            raise ValueError('Brak zależności '+ref)
                    elif ref.startswith('#'):
                        parser=Links()
                        parser.feed(text)
                        if ref[1:] not in parser.ids:
                            raise ValueError('Brak sekcji '+ref)
        return len(names)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('sprint',help='SPRINT-01A, S01A, ART-005, U01 albo U02-RECOVERY')
    args=parser.parse_args()
    match=re.fullmatch(r'(?:SPRINT-|S)([0-9]+[A-Z]?(?:-[A-Z0-9-]+)?)',args.sprint.upper())
    art=re.fullmatch(r'ART-[0-9]+',args.sprint.upper())
    unity=re.fullmatch(r'U[0-9]+[A-Z]?(?:-[A-Z0-9-]+)?',args.sprint.upper())  # sprinty Unity: reports/U01, U02-RECOVERY itd.
    if not match and not art and not unity:
        parser.error('Niepoprawny identyfikator sprintu')
    if unity:
        art=unity  # ten sam układ katalogu: reports/<ID>
    tag=art[0] if art else 'S'+match[1]
    folder=ROOT/'reports'/(tag if art else 'SPRINT-'+match[1])
    pkg=folder/'package'
    if (pkg/'REPORT.html').is_file():
        # standard Production Intelligence (U09+, docs/REPORTING_STANDARD.md): paczka z tools/report_intel.py
        payload={f.relative_to(pkg).as_posix():f.read_bytes() for f in sorted(pkg.rglob('*')) if f.is_file()}
        payload['CHANGELOG.md']=(ROOT/'CHANGELOG.md').read_bytes()
        payload['GIT_INFO.md']=git_info()
        entry='REPORT.html'
    else:
        report=json.loads((folder/'report.json').read_text(encoding='utf-8-sig'))
        payload=collect(folder,report)
        for name in ('CHANGELOG.md','HANDOFF.md'):
            payload[name]=(ROOT/name).read_bytes()
        payload.update({'REVIEW.md':review_text(report),'GIT_INFO.md':git_info()})
        entry='index.html'
    out=ROOT/'exports/review'
    out.mkdir(parents=True,exist_ok=True)
    name=f'DUNGEON_SOVEREIGN_{tag}_REVIEW' if (unity or not art) else f'{tag}_REVIEW'
    with tempfile.TemporaryDirectory(dir=out) as tmp:
        base=Path(tmp)/(name+'.zip')
        build(base,payload,tag)
        archives=[base]
        movies={k:v for k,v in payload.items() if k.startswith(('videos/','media/')) and k.lower().endswith(('.mp4','.webm'))}
        if base.stat().st_size>LIMIT and movies:
            companion=Path(tmp)/(name+'_VIDEOS.zip')
            build(companion,movies,tag)
            for k in movies:
                del payload[k]
            contents=payload[entry].decode()
            notice=(f'<p class="note">Nagranie w osobnym archiwum {companion.name}. Rozpakuj oba archiwa do tego samego folderu, '
                    'wtedy film odtworzy się tutaj.</p>')
            for media in movies:
                contents=re.sub(r'(<video\b[^>]*\bsrc="'+re.escape(media)+r'"[^>]*>\s*</video>)',lambda m:m[1]+notice,contents,flags=re.I)
            payload[entry]=contents.encode()
            if 'report.json' in payload:
                portable=json.loads(payload['report.json'])
                portable['video_companion']={'archive':companion.name,'files':list(movies)}
                payload['report.json']=dump(portable)
            payload['VIDEO_COMPANION.json']=dump({'archive':companion.name,'files':list(movies),'count':len(movies),
                                                  'archive_sha256':hashlib.sha256(companion.read_bytes()).hexdigest(),'archive_bytes':companion.stat().st_size})
            build(base,payload,tag)
            archives=[companion,base]
        # verify everything inside the temp folder first, then move both files: a failed run never leaves a mixed pair
        counts={a.name:verify(a) for a in archives}
        if len(archives)==2:
            comp,main_=archives
            with zipfile.ZipFile(main_) as z: want=set(json.loads(z.read('VIDEO_COMPANION.json'))['files'])
            with zipfile.ZipFile(comp) as z: have={n for n in z.namelist() if n!='MANIFEST.json'}
            if want!=have:
                raise ValueError(f'VIDEO_COMPANION niezgodny z {comp.name}: brak {sorted(want-have)[:5]}, nadmiar {sorted(have-want)[:5]}')
        elif (out/(name+'_VIDEOS.zip')).exists():
            os.replace(out/(name+'_VIDEOS.zip'), out/(name+'_VIDEOS.stale.zip'))   # never ship an old companion with a new report
            print(f'WARN | stare {name}_VIDEOS.zip przeniesione do .stale.zip (raport nie ma już filmów zewnętrznych)')
        for archive in archives:
            final=out/archive.name
            os.replace(archive,final)
            print(f'PASS | {final} | {final.stat().st_size} B | {counts[archive.name]} plików | CRC, SHA-256, manifest i odnośniki')
        if len(archives)==2:
            print(f'PASS | para archiwów | {len(want)} filmów w {archives[0].name} = VIDEO_COMPANION.json')

if __name__=='__main__':
    main()

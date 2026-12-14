"""Read the Unity source tree without writing there. CP002 technical triage, never art acceptance."""
from pathlib import Path
import hashlib,sys,json,collections,csv,io,struct
from PIL import Image,ImageChops,ImageStat
R=Path(__file__).resolve().parents[2]
src=Path(sys.argv[1]).resolve()
assert R!=src
art=Path('Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art')
p=R/'reports/U09-CF/review/cp002'
data={x['path']:x.get('meshes',[]) for x in json.loads((R/'.local/CF2/check.json').read_text('utf8'))}
audited={x['path']:x.get('sha256') for x in json.loads((R/'.local/CF2/check.json').read_text('utf8'))}
def hashfile(f):
    with f.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
stats=collections.Counter()
with (p/'audit.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    w=csv.writer(stream)
    keys='tri materials uv_flat degenerate unweighted over4 nonunit uv_outside'.split()
    w.writerow(['relative','sha256','gate','reason','meshes',*keys])
    for f in sorted((src/art).rglob('*.fbx')):
        k=f.relative_to(src/art).as_posix()
        dig=hashfile(f)
        ms=data.get(k,[])
        sums=[sum(m.get(key,0) for m in ms) for key in keys]
        if not ms:gate,reason='NOT RUN','Poza korpusem postaci i sprzętu'
        elif audited.get(k)!=dig:gate,reason='NOT RUN','Ponowić audyt zmienionej wersji'
        elif 'OrcMaleAnim' in k or 'U03F/TrollFemale/SK_TrollFemale' in k:gate,reason='REJECTED','Wycofany wzorzec twarzy CF09. Zachować jako próbę techniczną'
        elif k.split('/')[1] in ('U03','U03F','U07','Races','Bodies','Parts','Equipment'):gate,reason='LEGACY','Poprzednia generacja. Nie używać jako wzorca'
        elif sums[3] or sums[4] or sums[6] or any(not m['uv'] for m in ms):gate,reason='NEEDS REPAIR','Sprawdzić degeneracje, przypisania kości lub brak UV'
        elif 'LDR-ORC' in k or 'LDR-TROLL' in k:gate,reason='NEEDS REPAIR','Przenieść rig na źródło zgodnie z CF CP001'
        elif k.startswith('Characters/Creatures/') and not (sums[2] or sums[5]):gate,reason='PRODUCTION CANDIDATE','Kandydat techniczny do testu ruchu'
        elif k.startswith('Characters/'):gate,reason='NEEDS REPAIR','Wymaga kontroli rozdzielenia części, wag i ruchu na tej anatomii'
        elif sums[2] or sums[5]:gate,reason='NEEDS REPAIR','Kontrola UV lub wpływów kości'
        else:gate,reason='PRODUCTION CANDIDATE','Kandydat techniczny. Dopasowanie, materiał i wygląd wymagają przeglądu'
        stats[gate]+=1
        w.writerow([k,dig,gate,reason,len(ms),*(sums if ms else ['']*len(keys))])
print(stats)
g=(R/'.local/meshyCF/HERO-MAGE.glb').read_bytes()
length=struct.unpack_from('<I',g,12)[0]
doc=json.loads(g[20:20+length])
def tex(i):
    view=doc['bufferViews'][doc['images'][i]['bufferView']]
    start=28+length+view.get('byteOffset',0)
    return Image.open(io.BytesIO(g[start:start+view['byteLength']])).convert('RGB')
def mae(a,b):return round(sum(ImageStat.Stat(ImageChops.difference(a,b)).mean)/len(a.getbands()),4)
def crop(k):return Image.open(p/(k+'.png')).convert('RGB').crop((640,360,1920,1080))
t=R/art/'CFMesh/Court'
mat=doc['materials'][0]
def source(key):
    i=mat.get(key) or mat['pbrMetallicRoughness'][key]
    return tex(doc['textures'][i['index']]['source'])
mr=source('metallicRoughnessTexture')
mask=Image.open(t/'MetallicSmoothness.png').convert('RGBA')
res={'screen_2560x1440_center_MAE_Scale255':{n:mae(crop('Meshy'),crop(n)) for n in ('Blender','Unity')},
     'pre_import_MAE_Scale255':{k:mae(source(v),Image.open(t/(k+'.png')).convert('RGB')) for k,v in [('BaseColor','baseColorTexture'),('Normal','normalTexture')]},
     'mask_MAE_metal':mae(mr.getchannel('B'),mask.getchannel('R')),'mask_MAE_smooth':mae(ImageChops.invert(mr.getchannel('G')),mask.getchannel('A')),
     'occlusionDeclared':'occlusionTexture' in mat,'screening':stats}
print(res)
(p/'transfer.json').write_text(json.dumps(res,indent=2))

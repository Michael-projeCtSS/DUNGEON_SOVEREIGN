from pathlib import Path
import struct,json,io,sys,hashlib
from PIL import Image,ImageChops,ImageStat
R=Path.cwd()
p=R/'reports/U09-CF/review/cp003'
r=R/'.local/CF3'
def run(k):
 out=r/'Import'/k
 out.mkdir(exist_ok=True,parents=True)
 file=r/(k+'PBR.glb')
 b=file.read_bytes()
 size=struct.unpack_from('<I',b,12)[0]
 g=json.loads(b[20:20+size])
 rec=dict(model=k,sha256=hashlib.sha256(b).hexdigest(),bytes=len(b),tri=sum(g['accessors'][m['indices']]['count']//3 for x in g['meshes'] for m in x['primitives']),maps={})
 mat=g['materials'][0];print(k,rec['tri'],str(mat)[:500])
 def read(key):
  v=mat.get(key) or mat['pbrMetallicRoughness'][key]
  im=g['images'][g['textures'][v['index']]['source']]
  bv=g['bufferViews'][im['bufferView']];idx=28+size+bv.get('byteOffset',0)
  stream=b[idx:idx+bv['byteLength']]
  a=Image.open(io.BytesIO(stream)).convert('RGB')
  rec['maps'][key]=dict(dims=a.size,format=im.get('mimeType'),span=a.getextrema(),sha256=hashlib.sha256(stream).hexdigest())
  return a
 base=read('baseColorTexture')
 normal=read('normalTexture')
 mr=read('metallicRoughnessTexture')
 ao=read('occlusionTexture').getchannel(0) if 'occlusionTexture' in mat else Image.new('L',mr.size,255)
 mask=Image.merge('RGBA',(mr.getchannel(2),ao,Image.new('L',mr.size,0),ImageChops.invert(mr.getchannel(1))))
 for tag,a in [('BaseColor',base),('Normal',normal),('MetallicSmoothness',mask)]:
  f=out/(tag+'.png');a.save(f,compress_level=2)
  assert all(q==(0,0) for q in ImageChops.difference(Image.open(f),a).getextrema())
 (p/(k+'Maps.json')).write_text(json.dumps(rec,indent=2))
 print({x:y['dims'] for x,y in rec['maps'].items()})
for k in sys.argv[1:]:run(k)

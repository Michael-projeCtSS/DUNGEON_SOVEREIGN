import csv,statistics,collections
from pathlib import Path
import json
base=Path('tools/simulation/results')
def rows(folder,kind,n=1000):
 with (base/folder/f'{kind}_{n}.csv').open(encoding="utf-8-sig") as f:return list(csv.DictReader(f))
result={}
for folder in ('','no_auto_will','reserve_final'):
 run=rows(folder,'runs');fights=rows(folder,'fights')
 assert [int(x['seed'])for x in run]==list(range(1,1001))
 for name in ['runs','heroes','fights']:
  first=rows(folder,name,100)
  assert first==rows(folder,name)[:len(first)]
 times=sorted(float(x['seconds'])for x in run)
 result[folder or 'auto']=dict(clears=sum(x['cleared']=='True' for x in run),no_wipe=sum(int(x['wipes'])==0 for x in run),fights=len(fights),wipes=sum(int(x['wipes'])for x in run),deaths=sum(int(x['deaths'])for x in run),mean=round(statistics.mean(times),3),median=statistics.median(times),p95=times[949],timeout=sum(x['outcome']=='Timeout'for x in fights),will={key:sum(int(x['will_spent']) for x in fights if x['encounter']==key)for key in sorted({x['encounter'] for x in fights})})
result['paired']=dict(collections.Counter(('W' if x['cleared']=='True' else 'L')+('W' if y['cleared']=='True' else 'L') for x,y in zip(rows('','runs'),rows('reserve_final','runs'))))
print(json.dumps(result,ensure_ascii=False,indent=2))

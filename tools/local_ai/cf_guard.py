"""Run one isolated production job under the two studios' GPU mutex."""
from pathlib import Path
import os,json,sys,subprocess,time
os.environ['DS_SPRINT']='U09-CF'
import gpu_guard as g
def run():
    job=sys.argv[1]
    if not hasattr(g,'SHARED_LOCK'):raise RuntimeError('Update shared gpu_guard before production')
    for _ in range(120):
        if not any(p.exists() for p in g.LOCKS) and g.snapshot(job,False).get('gpu_util',100)<65:break
        time.sleep(2)
    else: raise RuntimeError('Shared GPU busy')
    with g.heavy_job('CF004' if job.startswith('CP004') else 'CF003',job,min_ram_gb=1.5,min_vram_gb=2,min_commit_gb=6,timeout=60):
        subprocess.run(sys.argv[2:],cwd=g.ROOT,check=True)
if __name__=='__main__':run()
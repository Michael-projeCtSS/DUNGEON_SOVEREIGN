from pathlib import Path
import sys,os,subprocess
from cf_clean_metadata import clean
src=Path(sys.argv[1]).resolve()
root=Path(__file__).resolve().parents[2]
assert src!=root
sys.path.insert(0,str(root/'tools/local_ai'))
os.environ['DS_SPRINT']='U09-CF'
import gpu_guard
if (src/'.local/gpu_heavy.lock').exists():raise RuntimeError('Shared GPU busy')
with gpu_guard.heavy_job('Blender Cycles CPU','CF002-Mage',min_ram_gb=3,min_commit_gb=4,timeout=60):
    subprocess.run([sys.argv[2],'-b','--factory-startup','-t','5','--python-exit-code','1','-P','tools/blender/cf_mage.py','--',str(src)],cwd=root,check=True)
for path in (root/'reports/U09-CF/review/cp002').glob('*.png'):clean(path)
from pathlib import Path
import shutil
r=Path(__file__).resolve().parents[1]
for src in (r/'skills').iterdir():
    if not (src/'SKILL.md').is_file(): continue
    for dest in [r/'.agents'/'skills'/src.name,r/'.claude'/'skills'/src.name]:
        dest.parent.mkdir(parents=True,exist_ok=True)
        shutil.copytree(src,dest,dirs_exist_ok=True)
print('Project skills synchronized; imported third-party skills unchanged.')

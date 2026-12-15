import json, hashlib, sys, ast, subprocess
from pathlib import Path
r=Path(__file__).resolve().parents[1]
orig=r/'third-party/stefan/original/.agents/skills'
assert len(list(orig.glob('*/SKILL.md')))==20
assert not subprocess.run(['git','-C',str(r),'status','--porcelain','--','third-party/stefan/original'],capture_output=True,text=True).stdout.strip(),'third-party originals modified'
blocked={'fal-ai-generation','higgsfield-workflow','img2threejs','voice-dictation-setup','workspace-authoring'}
# U09 CP031: the canonical project library is skills/ (adapted copies of the workshop skills live there); Stefan's originals in
# third-party/ must stay untouched, mirrors must equal skills/ (tools/sync-skills.py --check does the byte comparison).
assert subprocess.run([sys.executable,str(r/'tools/sync-skills.py'),'--check'],capture_output=True).returncode==0,'sync-skills --check failed'
for s in (r/'.agents/skills').iterdir():
    assert s.name not in blocked
    for f in s.rglob('*'):
        if f.is_file():
            peer=r/'.claude/skills'/s.name/f.relative_to(s)
            assert peer.read_bytes().replace(b'\r\n',b'\n')==f.read_bytes().replace(b'\r\n',b'\n'),str(peer)
assert {s.name for s in (r/'.agents/skills').iterdir()}=={s.name for s in (r/'.claude/skills').iterdir()}
for f in (r/'tools').rglob('*.py'): ast.parse(f.read_text(encoding='utf-8-sig'), filename=str(f))
for f in [r/'art/manifest.json',r/'reports/SPRINT-00/report.json',r/'workspace/workspace.json']: json.loads(f.read_text(encoding='utf-8-sig'))
godot=r if (r/'project.godot').is_file() else r/'archive'/'godot'   # archived Godot prototype may move to archive/godot/
for p in ['project.godot','scenes/main.tscn','scenes/main.gd']:
    assert (godot/p).is_file(),p
for p in ['docs/GDD.md','docs/DECISIONS.md','START_AGENT.txt','reports/SPRINT-00/index.html','third-party/stefan/original/LICENSE']:
    assert (r/p).is_file(),p
w=r/'workspace'; reg=json.loads((w/'workspace.json').read_text()); card=next(x for x in reg['entities'] if x['id']=='dungeon-sovereign')
for tab in card['steps']: assert (w/card['folder']/tab['path']).is_file(),tab
print('PASS: 20 original skills untouched; skills/ canonical + mirrors; Python syntax; JSON; Godot starter files; Workspace links. NOT RUN: Godot/Blender/MCP runtime, Windows, UI browser interaction.')

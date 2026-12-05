import json, hashlib, sys, ast
from pathlib import Path
r=Path(__file__).resolve().parents[1]
orig=r/'third-party/stefan/original/.agents/skills'
assert len(list(orig.glob('*/SKILL.md')))==20
blocked={'fal-ai-generation','higgsfield-workflow','img2threejs','voice-dictation-setup','workspace-authoring'}
for s in (r/'.agents/skills').iterdir():
    assert s.name not in blocked
    for f in s.rglob('*'):
        if f.is_file():
            peer=r/'.claude/skills'/s.name/f.relative_to(s)
            assert peer.read_bytes()==f.read_bytes(),str(peer)
            if (orig/s.name).exists(): assert (orig/s.name/f.relative_to(s)).read_bytes()==f.read_bytes(),str(f)
assert {s.name for s in (r/'.agents/skills').iterdir()}=={s.name for s in (r/'.claude/skills').iterdir()}
for f in (r/'tools').rglob('*.py'): ast.parse(f.read_text(encoding='utf-8-sig'), filename=str(f))
for f in [r/'art/manifest.json',r/'reports/SPRINT-00/report.json',r/'workspace/workspace.json']: json.loads(f.read_text(encoding='utf-8-sig'))
for p in ['project.godot','scenes/main.tscn','scenes/main.gd','docs/GDD.md','docs/DECISIONS.md','START_AGENT.txt','reports/SPRINT-00/index.html','third-party/stefan/original/LICENSE']:
    assert (r/p).is_file(),p
w=r/'workspace'; reg=json.loads((w/'workspace.json').read_text()); card=next(x for x in reg['entities'] if x['id']=='dungeon-sovereign')
for tab in card['steps']: assert (w/card['folder']/tab['path']).is_file(),tab
print('PASS: 20 original skills; mirrored active skills; Python syntax; JSON; Godot starter files; Workspace links. NOT RUN: Godot/Blender/MCP runtime, Windows, UI browser interaction.')

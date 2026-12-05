import sys, json, os
from pathlib import Path
from datetime import datetime, timezone
root=Path(__file__).resolve().parents[1]; p=root/'.local'/'session.lock'; p.parent.mkdir(exist_ok=True)
if len(sys.argv)!=3 or sys.argv[1] not in ('start','end') or sys.argv[2] not in ('claude','codex'):
    sys.exit('Usage: session.py start|end claude|codex')
a,who=sys.argv[1:]
if a=='start':
    try:
        with p.open('x',encoding='utf-8') as f: json.dump({'agent':who,'utc':datetime.now(timezone.utc).isoformat()},f)
    except FileExistsError: sys.exit('LOCK EXISTS: '+p.read_text()+'. Stop; ask owner to verify prior session has ended.')
else:
    if not p.exists() or json.loads(p.read_text())['agent']!=who: sys.exit('No matching lock; do not remove another agent lock.')
    p.unlink()
print(a,who,'OK')

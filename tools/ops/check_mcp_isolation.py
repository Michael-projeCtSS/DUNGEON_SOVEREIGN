"""Read-only audit of MCP isolation between agents (docs/ops/AGENT_WORKSPACES.md). Prints no secret values.

    python tools/ops/check_mcp_isolation.py

Reads the client configs of the three agents on this machine: Claude Code (~/.claude.json), Codex (~/.codex/config.toml),
Cursor/Grok (~/.cursor/mcp.json). Checks that each Unity MCP targets the Unity project of that agent's own worktree (or is
absent when the role has no Unity work), that Meshy MCP is configured only for roles that may spend credits after the
shared-ledger check, and that no API key is stored as plain text in a client config. Exit 1 when a rule is broken.
Paths in the output use %USERPROFILE% instead of the Windows user name.
"""
import json
import os
import re
import sys
import tomllib
from pathlib import Path

HOME = Path.home()
AI = Path(__file__).resolve().parents[3]          # PROJEKTY_AI
PROJECT = 'Unity\\DUNGEON SOVEREIGN'
EXPECT = {   # agent -> (Unity project the agent may drive, may use Meshy, may use Mirli/soundbox for production)
    'claude': (AI / 'DUNGEON_SOVEREIGN' / PROJECT, True, False),
    'codex': (AI / 'DUNGEON_SOVEREIGN' / '.worktrees' / 'DS_CF_U09' / PROJECT, True, False),   # CP059 layout
    'cursor': (None, False, True),
}


def priv(s):
    return re.sub(re.escape(str(HOME)), '%USERPROFILE%', str(s), flags=re.I)


def servers(agent):
    try:
        if agent == 'claude':
            d = json.loads((HOME / '.claude.json').read_text(encoding='utf-8'))
            out = dict(d.get('mcpServers') or {})
            for proj, pv in (d.get('projects') or {}).items():
                if 'DUNGEON_SOVEREIGN' in proj.replace('/', '\\').upper().replace(' ', '_') or 'DUNGEON_SOVEREIGN' in proj:
                    out.update(pv.get('mcpServers') or {})
            return out
        if agent == 'codex':
            return tomllib.loads((HOME / '.codex' / 'config.toml').read_text(encoding='utf-8')).get('mcp_servers') or {}
        return json.loads((HOME / '.cursor' / 'mcp.json').read_text(encoding='utf-8-sig')).get('mcpServers') or {}
    except FileNotFoundError:
        return None


def unity_target(cfg):
    args = cfg.get('args') or []
    if 'mcp' not in args:
        return None
    i = args.index('--project-path') if '--project-path' in args else -1
    return Path(args[i + 1]) if i >= 0 and i + 1 < len(args) else Path('<none>')


bad = 0
for agent, (want_unity, meshy_ok, mirli_ok) in EXPECT.items():
    s = servers(agent)
    if s is None:
        print(f'{agent:7} config not found (client not installed)')
        continue
    for name, cfg in s.items():
        t = unity_target(cfg)
        if t is not None:
            if want_unity is None:
                print(f'{agent:7} FAIL  {name}: Unity MCP -> {priv(t)}; this role has no Unity work (remove or point to own worktree)'); bad += 1
            elif os.path.normcase(str(t)) != os.path.normcase(str(want_unity)):
                print(f'{agent:7} FAIL  {name}: Unity MCP -> {priv(t)}; expected {priv(want_unity)}'); bad += 1
            else:
                print(f'{agent:7} OK    {name}: Unity MCP -> own project')
        low = name.lower()
        if 'meshy' in low:
            print(f'{agent:7} {"OK  " if meshy_ok else "FAIL"}  {name}: Meshy MCP ' + ('(shared ledger + get_balance before spend)' if meshy_ok else 'configured for a role without Meshy work'))
            bad += 0 if meshy_ok else 1
        if 'soundbox' in low or 'mirli' in low:
            print(f'{agent:7} {"OK  " if mirli_ok else "INFO"}  {name}: Mirli/soundbox ' + ('(Audio factory; GPU lock via gpu_guard hold)' if mirli_ok else 'visible; production audio belongs to Grok'))
        if 'blender' in low:
            print(f'{agent:7} INFO  {name}: Blender MCP = one shared Blender UI session; owner Codex, others use blender -b with gpu_guard')
        for k in (cfg.get('env') or {}):
            if re.search(r'KEY|TOKEN|SECRET|PASSWORD', k, re.I):
                print(f'{agent:7} FAIL  {name}: plain-text secret in client config env {k} (value not shown; rotate and move to the OS credential store)'); bad += 1
print('MCP isolation:', 'OK' if not bad else f'{bad} problem(s)')
sys.exit(1 if bad else 0)

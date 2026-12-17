"""Studio layout (U09-CP059, owner decision 18.12.2026): everything lives inside DUNGEON_SOVEREIGN.

  DUNGEON_SOVEREIGN/                     main repo (branch main) = MAIN_ROOT
    .worktrees/<NAME>/                   git worktrees and agent clones (gitignored, outside the Unity project)
    STUDIO/                              departments: contracts and backlogs tracked, work/output/backups ignored
    .local/shared/                       machine-wide locks (gpu_heavy.lock, mrmak_publish.lock, studio locks)

Works from the main tree and from any tree under .worktrees (the main root is the folder above '.worktrees').
"""
from pathlib import Path

_HERE = Path(__file__).resolve().parents[2]


def main_root(start: Path = _HERE) -> Path:
    parts = start.resolve().parts
    if '.worktrees' in parts:
        return Path(*parts[:parts.index('.worktrees')])
    return start.resolve()


MAIN_ROOT = main_root()
WORKTREES = MAIN_ROOT / '.worktrees'
STUDIO = MAIN_ROOT / 'STUDIO'
SHARED = MAIN_ROOT / '.local' / 'shared'
LEGACY_ARCHIVE = STUDIO / '08_LEGACY_ARCHIVE' / 'archive'
LEGACY_MANIFESTS = MAIN_ROOT / 'docs' / 'production' / 'legacy_manifests'
BACKUPS = STUDIO / '09_BACKUPS' / 'snapshots'

# agent workspaces (same folder names as before the move, so old notes still map 1:1)
CF_CLONE = WORKTREES / 'DS_CF_U09'            # Codex clone (recreated by Codex when it returns)
AUDIO_FACTORY = WORKTREES / 'DS_AUDIO_FACTORY'  # Grok, audio/factory-001
OPS = WORKTREES / 'DS_OPS_CLEANUP'             # Grok, ops/cleanup-001
INTEGRATION = WORKTREES / 'DS_INTEGRATION'     # Claude, integration/*


def workspace(name: str) -> Path:
    return WORKTREES / name

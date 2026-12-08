"""Replace the local repository path inside exported FBX files (FBX stores source paths; no private paths in Git)."""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def scrub_fbx(path):
    path = Path(path)
    blob = path.read_bytes()
    home = Path.home()
    prefixes = sorted({str(ROOT), str(ROOT).replace('\\', '/'), str(home), str(home).replace('\\', '/')}, key=len, reverse=True)
    for prefix in prefixes:
        raw = prefix.encode('utf-8')
        blob = blob.replace(raw, b'_' * (len(raw) - 4) + b'REPO')
    path.write_bytes(blob)
    assert str(ROOT).encode() not in blob and home.name.encode() not in blob, path


if __name__ == '__main__':
    for p in sys.argv[1:]:
        scrub_fbx(p)
        print('scrubbed', p)

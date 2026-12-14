"""Remove Blender paths/EXIF from review copies, keeping compressed image and color profile intact."""
from pathlib import Path
from PIL import Image

def clean(path):
    data = path.read_bytes()
    if data[:8] != b'\x89PNG\r\n\x1a\n':
        raise ValueError(path.name)
    i = 8
    out = bytearray(data[:i])
    while i < len(data):
        end = i + 12 + int.from_bytes(data[i:i+4], 'big')
        if end > len(data):
            raise ValueError(path.name)
        if data[i+4:i+8] not in {b'tEXt', b'zTXt', b'iTXt', b'eXIf'}:
            out.extend(data[i:end])
        i = end
    if out != data:
        tmp = path.with_suffix('.tmp')
        tmp.write_bytes(out)
        with Image.open(path) as a, Image.open(tmp) as b:
            if a.size != b.size or a.tobytes() != b.tobytes():
                raise ValueError('Pixel mismatch')
        tmp.replace(path)

if __name__ == '__main__':
    for p in (Path(__file__).resolve().parents[2] / 'reports/U09-CF/review').glob('LDR-*.png'):
        clean(p)
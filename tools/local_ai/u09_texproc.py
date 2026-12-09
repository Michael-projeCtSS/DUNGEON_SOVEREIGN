"""U09 · stylise the CC0 PBR sets for the Necropolis Kit (board palette: cold blue-grey stone, dark metal, pale marble).

Albedo: desaturate, tint, multiply a little AO, contrast curve (stylised heroic fantasy rather than photo).
Normal: kept (OpenGL convention = Unity). Roughness -> URP metallic/smoothness map (R metal, A smoothness).
Writes Unity/.../Art/Environment/NecroKit/Textures/T_<MAT>_{BaseColor.jpg,Normal.jpg,MS.png} and tex.json (tiling per material).
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / '.local/u09/cc0'
OUT = ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/NecroKit/Textures'
KIT_TILE = 4.0   # metres per UV unit in u09_kit.py

# material: (source asset, saturation, tint rgb, value gain, contrast, AO mix, metal, smooth gain, smooth bias)
SETS = {
    'NK_Stone':    ('large_grey_tiles',      0.25, (0.80, 0.85, 0.98), 0.95, 1.15, 0.35, 0.0, 0.85, 0.00),
    'NK_StoneOld': ('castle_wall_slates',    0.20, (0.78, 0.82, 0.95), 0.85, 1.10, 0.40, 0.0, 0.80, 0.00),
    'NK_Floor':    ('granite_tile_04',       0.20, (0.70, 0.76, 0.92), 0.42, 1.20, 0.30, 0.0, 1.00, 0.18),
    'NK_FloorDark': ('patterned_slate_tiles', 0.25, (0.78, 0.82, 0.95), 0.70, 1.10, 0.30, 0.0, 1.00, 0.10),
    'NK_Trim':     ('plastered_stone_wall',  0.20, (0.86, 0.89, 0.98), 1.25, 1.10, 0.25, 0.0, 0.85, 0.05),
    'NK_Marble':   ('marble_01',             0.35, (0.98, 0.97, 1.00), 1.00, 1.15, 0.20, 0.0, 1.00, 0.25),
    'NK_Metal':    ('metal_plate_02',        0.30, (0.70, 0.74, 0.85), 0.55, 1.10, 0.20, 0.9, 1.00, 0.05),
    'NK_Gold':     ('metal_plate_02',        0.00, (1.00, 0.74, 0.32), 1.25, 1.00, 0.15, 1.0, 1.00, 0.20),
}


def load(asset, kind):
    f = next((SRC / asset).glob(f'*_{kind}_2k.jpg'))
    return np.asarray(Image.open(f).convert('RGB'), dtype=np.float32) / 255.0


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    meta = {}
    for name, (asset, sat, tint, gain, con, aom, metal, sg, sb) in SETS.items():
        info = json.loads((SRC / asset / 'info.json').read_text(encoding='utf-8'))
        a = load(asset, 'diff')
        ao = load(asset, 'ao')[..., :1]
        lum = (a * np.array([0.299, 0.587, 0.114])).sum(-1, keepdims=True)
        a = lum + (a - lum) * sat
        a = a * (1 - aom + aom * ao)
        m = a.mean()
        a = (a - m) * con + m
        a = np.clip(a * gain * np.array(tint), 0, 1)
        Image.fromarray((a * 255).astype(np.uint8)).save(OUT / f'T_{name}_BaseColor.jpg', quality=92)
        nrm = Image.open(next((SRC / asset).glob('*_nor_gl_2k.jpg'))).convert('RGB')
        nrm.save(OUT / f'T_{name}_Normal.jpg', quality=95)
        r = load(asset, 'rough')[..., 0]
        s = np.clip((1 - r) * sg + sb, 0, 1)
        ms = np.zeros(r.shape + (4,), np.uint8)
        ms[..., 0] = int(metal * 255); ms[..., 3] = (s * 255).astype(np.uint8)
        ms[..., 1] = (ao[..., 0] * 255).astype(np.uint8)
        Image.fromarray(ms, 'RGBA').resize((1024, 1024), Image.LANCZOS).save(OUT / f'T_{name}_MS.png')
        size_m = (info['dimensions_mm'] or [2000])[0] / 1000.0
        meta[name] = dict(source=asset, url=info['source'], license=info['license'], authors=info['authors'], size_m=size_m,
                          tiling=round(KIT_TILE / size_m, 4), metallic=metal)
        print(name, asset, 'tiling', meta[name]['tiling'])
    (OUT.parent / 'tex.json').write_text(json.dumps(meta, indent=1), encoding='utf-8')


main()

"""U03 · report media from the QA renders (run with the ComfyUI embedded python: PIL + numpy).

python tools/local_ai/u03_report_media.py
Public  -> reports/U03/media/   (renders of our models only: matte/clay views, clips, faces, tones, Unity captures)
Private -> reports/U03/private/ (anything that shows a reference input derived from DS_RACE_REFERENCE_PACK_V2)
"""
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
QA, BASES, UNI = ROOT / '.local/u03/qa', ROOT / '.local/u03/bases', ROOT / '.local/u03/unity'
PUB, PRIV = ROOT / 'reports/U03/media', ROOT / 'reports/U03/private'
PUB.mkdir(parents=True, exist_ok=True); PRIV.mkdir(parents=True, exist_ok=True)
try:
    FONT = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 22)
except OSError:
    FONT = ImageFont.load_default()

ORDER = ['orc_m', 'orc_f', 'troll_m', 'troll_f', 'dwarf_m', 'dwarf_f', 'high_elf_m', 'high_elf_f', 'dark_elf_m',
         'dark_elf_f', 'undead_m', 'undead_f', 'werewolf_m', 'werewolf_f', 'human_m', 'human_f', 'goblin_m', 'goblin_f',
         'gnome_m', 'gnome_f', 'ogre_m', 'ogre_f', 'minotaur_m', 'minotaur_f']
TAG = {'orc_m': 't6s2'}


def key_of(b):
    p = BASES / b / TAG.get(b, 'sel') / 'keep.json'
    return json.loads(p.read_text(encoding='utf-8'))['fbx'].split('/')[-1][3:-4] if p.exists() else None


def cell(path, h):
    if path is None or not Path(path).exists():
        im = Image.new('RGB', (int(h * 0.75), h), (40, 40, 44))
        ImageDraw.Draw(im).text((10, h // 2), 'brak', fill=(200, 120, 120), font=FONT)
        return im
    im = Image.open(path).convert('RGB')
    return im.resize((max(1, round(im.width * h / im.height)), h), Image.LANCZOS)


def grid(rows, h, out, caption_rows=None, quality=86):
    """rows: list of (label, [paths]); every row one line of cells with a label strip above."""
    built = []
    for label, paths in rows:
        cells = [cell(p, h) for p in paths]
        w = sum(c.width for c in cells) + 6 * (len(cells) - 1)
        row = Image.new('RGB', (w, h + 34), (24, 24, 28))
        ImageDraw.Draw(row).text((8, 4), label, fill=(235, 228, 210), font=FONT)
        x = 0
        for c in cells:
            row.paste(c, (x, 34)); x += c.width + 6
        built.append(row)
    W = max(r.width for r in built); H = sum(r.height for r in built) + 6 * (len(built) - 1)
    sheet = Image.new('RGB', (W, H), (24, 24, 28)); y = 0
    for r in built:
        sheet.paste(r, (0, y)); y += r.height + 6
    sheet.save(out, quality=quality, method=6)
    print(out.relative_to(ROOT).as_posix(), sheet.size)


def main():
    names = json.loads((ROOT / 'reports/U03/data/bases.json').read_text(encoding='utf-8'))
    made = [b for b in ORDER if key_of(b)]
    for b in made:
        k, q = key_of(b), QA / b
        d = q / 'deform'
        grid([(f'{names[b]["pl"]} · siatka generatora, materiał matowy jak w Unity (przód, tył, sama geometria, twarz, dłoń)',
               [q / f'U03_{b}_front.png', q / f'U03_{b}_back.png', q / f'U03_{b}_clay_front.png', q / f'U03_{b}_face.png', q / f'U03_{b}_hand.png']),
              ('Klipy na szkielecie keep (Idle, Walk z boku, Attack, Cast, Hit) i wagi lewego ramienia',
               [d / f'deform_{k}_Idle_front.png', d / f'deform_{k}_Walk_side.png', d / f'deform_{k}_Attack_front.png',
                d / f'deform_{k}_Cast_front.png', d / f'deform_{k}_Hit_front.png', d / f'weights_{k}_LeftArm.png'])],
             300, PUB / f'base_{b}.webp')
    shapes = ['Standard', 'Face_JawWide', 'Face_BrowHeavy', 'Face_NoseBroad', 'Face_CheekGaunt', 'Face_ChinStrong']
    grid([(f'{names[b]["pl"]} · Standard, szczęka, łuk brwiowy, nos, policzki, podbródek',
           [QA / b / 'face' / f'face_{key_of(b)}_{s}_front.png' for s in shapes]) for b in made], 170, PUB / 'faces_all.webp')
    grid([(f'{names[b]["pl"]} · 6 tonów palety (maska skóry, oczy/zęby/ubiór bez zmian)', [QA / b / 'skin_tones.png'])
          for b in made], 110, PUB / 'tones_all.webp')
    u = QA / 'u01'
    grid([(f'{r} · U01 (wzorzec) i U03 — te same warunki, materiał matowy',
           [u / f'U01_{r}_front.png', u / f'U01_{r}_face.png', QA / b / f'U03_{b}_front.png', QA / b / f'U03_{b}_face.png'])
          for r, b in (('human', 'human_m'), ('orc', 'orc_m'), ('undead', 'undead_m'), ('werewolf', 'werewolf_m'))],
         300, PUB / 'u01_vs_u03.webp')
    grid([(f'{names[b]["pl"]} · Unity URP: poza spoczynkowa, Idle 3/4, twarz',
           [UNI / f'{key_of(b)}_bind_front.png', UNI / f'{key_of(b)}_idle_34.png', UNI / f'{key_of(b)}_face.png']) for b in made],
         260, PUB / 'unity_all.webp')
    if (UNI / 'lineup_0.png').exists():
        grid([('Race Lab w Unity · wszystkie wykonane bazy obok siebie (poza spoczynkowa), część 1', [UNI / 'lineup_0.png']),
              ('część 2', [UNI / 'lineup_1.png'])], 1000, PUB / 'lineup_unity.webp')
    # private: reference input next to the generated model (inputs derive from the private V2 pack)
    grid([(f'{names[b]["pl"]} · wejście (prywatne) → model', [BASES / b / TAG.get(b, 'sel') / 'input.png', QA / b / f'U03_{b}_front.png'])
          for b in made], 260, PRIV / 'inputs_vs_models.webp')
    blocked = [(f'{names[b]["pl"]} · kandydaci referencji (odrzuceni)', sorted((ROOT / '.local/u03/refs' / b).glob('tile_t*_s*.png'))[-4:])
               for b in ('werewolf_f', 'ogre_f', 'minotaur_f')]
    grid(blocked, 260, PRIV / 'blocked_refs.webp')


if __name__ == '__main__':
    sys.exit(main())

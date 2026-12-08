"""U03 ATLAS · report media + report.json (CHARACTER ATLAS REVIEW).

python tools/local_ai/u03_atlas_report.py      (needs .local captures; then: python tools/report.py reports/U03-ATLAS/report.json)
Public media go to reports/U03-ATLAS/media, private references (U01 boards, GD inputs) to reports/U03-ATLAS/private
(git-ignored, ZIP only).
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
REP = ROOT / 'reports/U03-ATLAS'
MED, PRIV, DATA = REP / 'media', REP / 'private', REP / 'data'
for d in (MED, PRIV, DATA):
    d.mkdir(parents=True, exist_ok=True)
CAP = ROOT / '.local/u03atlas/unity'
FONT = ImageFont.truetype('arial.ttf', 22)
SMALL = ImageFont.truetype('arial.ttf', 17)
KEYS = [r + s for r in ('Human', 'Orc', 'Undead', 'Troll', 'Dwarf', 'HighElf', 'DarkElf', 'Goblin', 'Gnome', 'Minotaur', 'Werewolf', 'Ogre')
        for s in ('Male', 'Female')]
PL = {'Human': 'Człowiek', 'Orc': 'Ork', 'Undead': 'Nieumarły', 'Troll': 'Troll', 'Dwarf': 'Krasnolud', 'HighElf': 'Wysoki elf',
      'DarkElf': 'Mroczny elf', 'Goblin': 'Goblin', 'Gnome': 'Gnom', 'Minotaur': 'Bykolud', 'Werewolf': 'Wilkołak', 'Ogre': 'Ogr'}


def pl(key):
    sex = 'K' if key.endswith('Female') else 'M'
    return f"{PL[key.replace('Female', '').replace('Male', '')]} {sex}"


def save(im, name, q=86):
    p = MED / name
    im.save(p, 'WEBP', quality=q, method=6)
    return f'media/{name}'


def tile(path, w, h, crop=None):
    if not Path(path).exists():
        im = Image.new('RGB', (w, h), (70, 28, 26)); ImageDraw.Draw(im).text((10, h // 2 - 10), 'BRAK', fill=(255, 230, 220), font=FONT)
        return im
    im = Image.open(path).convert('RGB')
    if crop:
        im = im.crop(crop)
    im.thumbnail((w, h))
    out = Image.new('RGB', (w, h), (28, 30, 38)); out.paste(im, ((w - im.width) // 2, (h - im.height) // 2))
    return out


def grid(rows, cols_titles, w, h, label_w=170):
    out = Image.new('RGB', (label_w + w * len(cols_titles), 34 + h * len(rows)), (24, 25, 30))
    d = ImageDraw.Draw(out)
    for j, t in enumerate(cols_titles):
        d.text((label_w + j * w + 8, 6), t, fill=(235, 228, 210), font=SMALL)
    for i, (label, imgs) in enumerate(rows):
        d.text((8, 34 + i * h + h // 2 - 12), label, fill=(255, 214, 120), font=FONT)
        for j, im in enumerate(imgs):
            out.paste(im, (label_w + j * w, 34 + i * h))
    return out


def main():
    m = json.loads((DATA / 'matrix.json').read_text(encoding='utf-8'))
    rows = {r['key']: r for r in m['rows']}
    media = {}
    # 1. lineup
    if (CAP / 'lineup_atlas.png').exists():
        media['lineup'] = save(Image.open(CAP / 'lineup_atlas.png').convert('RGB'), 'atlas_lineup_unity.webp')
    # 2. all 24: front / side / back / face / hand / feet / game camera (four sheets of six)
    views = [('bind_front', 'przód', (150, 0, 950, 1000)), ('bind_side', 'bok', None), ('bind_back', 'tył', (150, 0, 950, 1000)),
             ('face', 'twarz', None), ('hand', 'dłoń', None), ('feet', 'stopy', None), ('top_game', 'kamera gry', None)]
    for part in range(4):
        ks = KEYS[part * 6:(part + 1) * 6]
        g = grid([(f"{pl(k)}\n{rows[k]['readiness']['mark']}", [tile(CAP / f'{k}_{v}.png', 230, 260, c) for v, _, c in views]) for k in ks],
                 [t for _, t, _ in views], 230, 260)
        media[f'sheet{part}'] = save(g, f'atlas_views_{part + 1}.webp')
    # 3. tones (one row per present base: generator + 6 tones)
    tone_rows = []
    for k in KEYS:
        if not (CAP / f'{k}_tone0.png').exists():
            continue
        tone_rows.append((pl(k), [tile(CAP / f'{k}_tone{t}.png', 120, 168) for t in range(7)]))
    media['tones'] = save(grid(tone_rows, ['generator'] + [f'ton {t}' for t in range(1, 7)], 120, 168, 150), 'atlas_tones.webp')
    # 4. modules
    T = ROOT / '.local/u03f/modules'
    mods = [tile(T / 'tail/rest_side.png', 300, 380), tile(T / 'tail/rest_back34.png', 300, 380), tile(T / 'tail/Walk_1.png', 300, 380),
            tile(T / 'tail/Run_2.png', 300, 380), tile(CAP / 'MinotaurMale_bind_back.png', 300, 380, (150, 0, 950, 1000))]
    mods2 = [tile(T / 'hair/head_front.png', 300, 380), tile(T / 'hair/head_q34.png', 300, 380), tile(T / 'hair/clip_Attack.png', 300, 380),
             tile(T / 'hair/clip_Walk.png', 300, 380), tile(CAP / 'TrollMale_face.png', 300, 380)]
    media['modules'] = save(grid([('Ogon\nbykoluda', mods), ('Irokez +\nbroda trolla', mods2)],
                                 ['Blender: bok', 'Blender: tył 3/4', 'Walk', 'Run / Attack', 'Unity (prefab)'], 300, 380, 150), 'modules_tail_hair.webp')
    # 5. face variants
    if (T / 'faces/faces_sheet.png').exists():
        media['faces'] = save(Image.open(T / 'faces/faces_sheet.png').convert('RGB'), 'face_variants.webp')
    # 6. animation: Unity before/after frames + Blender key poses + hands
    U = ROOT / '.local/u03f/unity/anim_close'
    fr = [30, 100, 160, 205, 214, 290, 365, 440, 495, 590]
    names = ['Idle', 'Walk', 'Run', 'Attack1H przygot.', 'Attack1H cios', 'Attack2H', 'CastOffense', 'CastHeal', 'Hit', 'Death']
    ims = [tile(U / f'f_{f:04d}.png', 480, 270, (220, 120, 1060, 600)) for f in fr]
    sheet = Image.new('RGB', (480 * 5, 300 * 2), (24, 25, 30)); d = ImageDraw.Draw(sheet)
    for i, (im, n) in enumerate(zip(ims, names)):
        sheet.paste(im, ((i % 5) * 480, (i // 5) * 300 + 30)); d.text(((i % 5) * 480 + 8, (i // 5) * 300 + 4), f'{n} · PRZED (lewa) / PO (prawa)', fill=(235, 228, 210), font=SMALL)
    media['anim_unity'] = save(sheet, 'orc_anim_unity_before_after.webp')
    A = ROOT / '.local/u03f/anim/orc_m'
    keys = [('Attack1H', [0, 10, 13, 17, 24, 36]), ('Attack2H', [0, 16, 23, 28, 38, 50]), ('CastOffense', [0, 12, 20, 28, 36, 52]),
            ('CastHeal', [0, 16, 30, 46, 68, 68]), ('Death', [0, 16, 26, 38, 60, 60])]
    arows = []
    for clip, frs in keys:
        arows.append((clip, [tile(A / f'{clip}_{f:02d}.png', 200, 240) for f in frs]))
    media['anim_keys'] = save(grid(arows, ['klatka 1', '2', '3', '4', '5', '6'], 200, 240, 160), 'orc_anim_keyposes.webp')
    media['hands'] = save(grid([('Dłonie', [tile(A / 'hand_Attack1H_Right.png', 300, 360), tile(A / 'hand_CastOffense_Left.png', 300, 360),
                                            tile(A / 'Idle_00.png', 300, 360)])], ['pięść na rękojeści (152°)', 'otwarta dłoń, czar (17°)', 'Idle: rozluźniona (50°)'], 300, 360, 120), 'orc_hands.webp')
    # 6b. F2 refresh: U03 face in Unity (before) vs QA face of the F2 rebuild (after), same reference
    rf = json.loads((DATA / 'f2_refresh.json').read_text(encoding='utf-8'))
    rrows = []
    for r in rf['promoted'] + rf.get('kept', []):
        k, b = r['key'], r['base']
        rrows.append((pl(k), [tile(ROOT / f'.local/u03atlas/unity_before/{k}_face.png', 260, 260), tile(ROOT / f'.local/u03f/qa/{b}/U03_{b}_face.png', 260, 260),
                              tile(ROOT / f'.local/u03f/qa/{b}/U03_{b}_front.png', 260, 260), tile(ROOT / f'.local/u03f/qa/{b}/U03_{b}_back.png', 260, 260)]))
    media['refresh'] = save(grid(rrows, ['przed: U03 (Unity)', 'po: F2 twarz (QA)', 'F2 przód', 'F2 tył'], 260, 260, 170), 'f2_refresh_faces.webp')
    # 7. comparison with U01 (private: U01 boards are GD inputs)
    B = ROOT / '.local/u03/pack_v2/DS_RACE_REFERENCE_PACK_V2/03_WZORCE_U01/01_turnarounds'
    pairs = [('human', 'HumanMale'), ('orc', 'OrcMale'), ('undead_original', 'UndeadMale'), ('dwarf', 'DwarfMale'), ('ash_elf', 'DarkElfFemale'),
             ('goblin', 'GoblinMale'), ('troll', 'TrollMale'), ('bullfolk', 'MinotaurMale')]
    crow = []
    for b, k in pairs:
        crow.append((pl(k), [tile(B / f'{b}.png', 300, 300, (0, 60, 1122, 760)), tile(CAP / f'{k}_bind_front.png', 300, 300, (100, 0, 1000, 1000)),
                             tile(CAP / f'{k}_face.png', 300, 300)]))
    g = grid(crow, ['U01 (wzorzec GD)', 'U03 ATLAS: Unity przód', 'U03 ATLAS: twarz'], 300, 300, 170)
    g.save(PRIV / 'compare_u01_atlas.webp', 'WEBP', quality=84)
    (DATA / 'media_index.json').write_text(json.dumps(media, indent=1), encoding='utf-8')
    print(json.dumps(media))


if __name__ == '__main__':
    main()

"""U03 FINAL · report media for the F2 bases (ComfyUI embedded python: PIL).

python tools/local_ai/u03f_report_media.py
Writes reports/U03F/media/*.webp (model renders only), reports/U03F/private/*.webp (owner-board derived references,
ZIP only, never Git) and reports/U03F/data/f2_bases.json (stage checkpoints, memory log, topology, clean, detail hf).
"""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

try:
    FONT = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 17)
except OSError:
    FONT = ImageFont.load_default()

ROOT = Path(__file__).resolve().parents[2]
R = ROOT / 'reports/U03F'
(R / 'media').mkdir(parents=True, exist_ok=True); (R / 'private').mkdir(parents=True, exist_ok=True); (R / 'data').mkdir(parents=True, exist_ok=True)
BASES = [('troll_m', 'TrollMale', 'F2R2', 'Troll M'), ('troll_f', 'TrollFemale', 'F2R2', 'Trollica'),
         ('minotaur_m', 'MinotaurMale', 'F2R2', 'Tauren M'), ('minotaur_f', 'MinotaurFemale', 'F2R3', 'Taurenka')]


def row(paths, labels, h=420, pad=6, title=None):
    ims = []
    for p in paths:
        im = Image.open(p).convert('RGB')
        im = im.resize((max(1, int(im.width * h / im.height)), h), Image.Resampling.LANCZOS)
        ims.append(im)
    top = 30 if title else 0
    W = sum(i.width for i in ims) + pad * (len(ims) + 1)
    out = Image.new('RGB', (W, h + 26 + top + pad), (24, 24, 28))
    d = ImageDraw.Draw(out)
    if title:
        d.text((pad, 6), title, fill=(240, 220, 160), font=FONT)
    x = pad
    for im, lab in zip(ims, labels):
        out.paste(im, (x, top + pad))
        d.text((x + 4, top + pad + h + 4), lab, fill=(220, 220, 220), font=FONT)
        x += im.width + pad
    return out


def stack(rows):
    W = max(r.width for r in rows); H = sum(r.height for r in rows)
    out = Image.new('RGB', (W, H), (24, 24, 28)); y = 0
    for r in rows:
        out.paste(r, (0, y)); y += r.height
    return out


def save(im, path, maxw=2400):
    if im.width > maxw:
        im = im.resize((maxw, int(im.height * maxw / im.width)), Image.Resampling.LANCZOS)
    im.save(path, 'WEBP', quality=86)
    print(path.relative_to(ROOT).as_posix(), im.size)


data = []
cmp_rows, close_rows, def_rows, in_rows = [], [], [], []
for b, K, tag, name in BASES:
    q = ROOT / '.local/u03f/qa' / b
    old = ROOT / '.local/u03/qa' / b / f'U03_{b}_front.png'
    f1 = ROOT / '.local/u03f/qa_f1' / b / f'F1_{b}_front.png'
    cmp_rows.append(row([old, f1, q / f'U03_{b}_front.png', q / f'U03_{b}_back.png', q / f'U03_{b}_clay_side.png'],
                        ['U03 (odrzucony)', 'U03F F1 / E_proj', f'F2 {tag} · przód', 'F2 · tył', 'F2 · bok (glina)'], title=name))
    close_rows.append(row([q / f'U03_{b}_face.png', q / f'U03_{b}_face_side.png', q / f'U03_{b}_hand.png', q / f'U03_{b}_legs.png',
                           q / f'U03_{b}_clay_shoulder.png', q / f'U03_{b}_clay_hand.png'],
                          ['twarz', 'twarz z boku', 'dłoń', 'nogi i stopy', 'bark/pacha (glina)', 'dłoń (glina)'], h=300, title=name))
    D = q / 'deform'
    def_rows.append(row([D / f'deform_{K}_{c}_{v}.png' for c, v in (('Idle', 'front'), ('Walk', 'side'), ('Run', 'side'), ('Attack', 'front'),
                                                                     ('Attack', 'side'), ('Cast', 'front'), ('Hit', 'front'), ('Death', 'side'))],
                        ['Idle', 'Walk (bok)', 'Run (bok)', 'Attack', 'Attack (bok)', 'Cast', 'Hit', 'Death (bok)'], h=300, title=name))
    w = ROOT / f'.local/u03/bases/{b}/{tag}'
    st = json.loads((w / 'f2_state.json').read_text(encoding='utf-8'))
    refs = ROOT / '.local/u03f/refs' / b
    src0 = refs / ('board_front.png' if b != 'minotaur_m' else 'inp_t1_s0.png')
    in_rows.append(row([src0, w / 'input.png'], ['źródło (plansza / edycja lokalna)', f'referencja {tag}: ramiona odsunięte, anatomia'], h=420, title=name))
    hf = {v: json.loads((q / f'hf_{v}.json').read_text()) for v in ('front', 'face') if (q / f'hf_{v}.json').exists()}
    topo = json.loads((w / 'topo.json').read_text())
    clean = json.loads((w / 'raw_clean.json').read_text()) if (w / 'raw_clean.json').exists() else None
    keep = json.loads((w / 'keep.json').read_text(encoding='utf-8'))
    data.append(dict(base=b, key=K, tag=tag, ref=st.get('ref'), cut=st.get('cut'), promoted=st.get('promoted'), stages=st['stages'],
                     topology=dict(crotch=topo['crotch'], legs=topo['legs'], hands_separate=topo['hands_separate'], min_gap=topo['min_hand_leg_gap']),
                     clean=clean, keep=dict(triangles=keep.get('keep', {}).get('triangles'), vertices=keep.get('keep', {}).get('vertices'),
                                             bones=keep.get('bones'), height_m=keep.get('height_m'),
                                             hanging_hand_separation=keep.get('hanging_hand_separation')),
                     detail_hf={v: [dict(stage=['U03', 'F1', 'F2'][i], hf=r['hf']) for i, r in enumerate(rows)] for v, rows in hf.items()}))
save(stack(cmp_rows), R / 'media/compare_u03_f1_f2.webp')
save(stack(close_rows), R / 'media/closeups_f2.webp')
save(stack(def_rows), R / 'media/deform_f2.webp')
save(stack(in_rows), R / 'private/references_f2.webp')
# anatomy edits before/after (feet, armpit) from owner-board derived references -> private
ed = []
for b, src, dst, boxes in (('troll_m', 'pose_t3.png', 'ref_f2r2.png', [(370, 850, 810, 1000), (420, 160, 740, 330)]),
                            ('troll_f', 'pose_t1.png', 'ref_f2r2.png', [(370, 850, 810, 1000), (420, 160, 740, 330)])):
    for bx in boxes:
        a = Image.open(ROOT / '.local/u03f/refs' / b / src).crop(bx); c = Image.open(ROOT / '.local/u03f/refs' / b / dst).crop(bx)
        tmpa, tmpc = R / 'private/_a.png', R / 'private/_c.png'
        a.save(tmpa); c.save(tmpc)
        ed.append(row([tmpa, tmpc], [f'{b} przed', f'{b} po (piksele oryginału)'], h=260))
        tmpa.unlink(); tmpc.unlink()
save(stack(ed), R / 'private/anatomy_edits.webp')
(R / 'data/f2_bases.json').write_text(json.dumps(data, indent=1, ensure_ascii=False), encoding='utf-8')
print('MEDIA_OK', len(data))
# quality test (U01 baseline vs U03 vs the U03F projection pipeline), identical audit render conditions
T = ROOT / '.local/u03f/test/render'
qt = []
for s, name in (('orc', 'Ork M'), ('wolf', 'Wilkołak M')):
    qt.append(row([T / f'{s}_A_U01_front.png', T / f'{s}_D_U03_front.png', T / f'{s}_E_proj_front.png',
                   T / f'{s}_A_U01_face.png', T / f'{s}_D_U03_face.png', T / f'{s}_E_proj_face.png'],
                  ['U01 (wzorzec)', 'U03 (regres)', 'U03F (rzutowanie)', 'U01 twarz', 'U03 twarz', 'U03F twarz'], h=320, title=name))
save(stack(qt), R / 'media/quality_u01_u03_u03f.webp')
# native Unity URP captures (U03Capture.Final / LineupFinal in AgentScripts, outside Git) -> .local/u03f/unity
UN = ROOT / '.local/u03f/unity'
if (UN / 'lineup_0.png').exists():
    Image.open(UN / 'lineup_0.png').convert('RGB').crop((180, 270, 2260, 510)).save(R / 'media/lineup_unity_f2_vs_u03.webp', 'WEBP', quality=88)
    print('reports/U03F/media/lineup_unity_f2_vs_u03.webp')
    ur = []
    for b, K, tag, name in BASES:
        ur.append(row([UN / f'{K}_{v}.png' for v in ('bind_front', 'bind_side', 'bind_back', 'face', 'idle_34', 'top_game', 'top_zoom')],
                      ['przód', 'bok', 'tył', 'twarz', 'Idle 3/4', 'kamera gry', 'maks. zbliżenie'], h=300, title=f'{name} · Unity URP'))
    save(stack(ur), R / 'media/unity_f2.webp')
    tones = [row([UN / f'{K}_tone{t}.png' for t in range(6)], [f'ton {t}' for t in range(6)], h=260, title=f'{name} · tony skóry')
             for b, K, tag, name in BASES]
    save(stack(tones), R / 'media/unity_tones_f2.webp')

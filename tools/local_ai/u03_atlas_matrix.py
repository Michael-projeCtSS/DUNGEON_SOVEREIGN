"""U03 ATLAS · matrix of the 24 bases (8 categories, PASS / REVISE / BLOCKED / NOT RUN) from the executor's review.

python tools/local_ai/u03_atlas_matrix.py
Writes reports/U03-ATLAS/data/matrix.json and the readiness labels for the Unity atlas
(Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Data/u03_atlas_status.json). The marks are the executor's review of
native Unity captures and Blender measurements; they are not owner or Game Director approval.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATS = ['art', 'geometry', 'textures', 'rigging', 'animations', 'modularity', 'unity', 'readiness']
ANIM = ('REVISE', 'TECHNICAL PLACEHOLDER (7 klipów testowych)')
FACE = 'twarz miękka z projekcji 1024 (twarz w referencji ~30 px), ciemne smugi przy oczach; „pudełkowe” usta były błędem wag blend shapes w Unity (naprawione)'
P = lambda n='': ('PASS', n)
R = lambda n: ('REVISE', n)
B = lambda n: ('BLOCKED', n)
N = lambda n: ('NOT RUN', n)
UNITY = P('Humanoid avatar, 7 klipów, prefab, Race Lab/Atlas')
RIG22 = P('22 kości (test); palce do dodania metodą z testu orka')


def row(key, gen, art, geo, tex, rig=RIG22, anim=ANIM, mod=P('bez włosów, zarostu i sprzętu'), unity=UNITY, ready=None, note=''):
    r = dict(key=key, generation=gen, art=art, geometry=geo, textures=tex, rigging=rig, animations=anim, modularity=mod,
             unity=unity, note=note)
    r['readiness'] = ready or (R('baza robocza do poprawy, nie gotowa do wydania')
                               if any(r[c][0] in ('REVISE', 'BLOCKED') for c in CATS[:-1] if c != 'animations') else
                               P('baza robocza (animacje nadal placeholder)'))
    return r


ROWS = [
    row('HumanMale', 'U03F F2', R('twarz czytelna po F2; oczy miękkie'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('HumanFemale', 'U03F F2', R('twarz czytelna po F2; ciemne smugi na policzkach'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('OrcMale', 'U03', P('referencja U01 GD; najlepsza baza humanoidalna'), P(), P(), rig=P('22 kości; test U03F: +30 kości palców (osobny FBX)'),
        anim=R('placeholder; test metody 9 klipów: lepszy, nadal nie produkcja')),
    row('OrcFemale', 'U03F F2', R('twarz poprawiona F2; sylwetka zbyt ludzka jak na orczycę'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)'), mod=R('kucyk włosów w siatce (z referencji, był też w U03)')),
    row('UndeadMale', 'U03F F2', P('twarz czytelna po F2 (czaszka, świecące oczy)'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('UndeadFemale', 'U03F F2', R('twarz poprawiona F2; czarne wydłużone artefakty przy dłoniach (z referencji)'), R('artefakty przy dłoniach'), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('TrollMale', 'U03F F2R2', P('GD: ACCEPT jako baza robocza'), P('oryginalna geometria'), P('2048, projekcja kontrolowana'),
        mod=P('test modułu: irokez + broda na kości Head, 0 % przenikania')),
    row('TrollFemale', 'U03F F2R2', P('GD: ACCEPT jako baza robocza'), P('oryginalna geometria'), P('2048')),
    row('DwarfMale', 'U03', R('twarz poprawna, ale bez detalu U01; tułów i dłonie uproszczone'), P(), R('1024, rozmyte')),
    row('DwarfFemale', 'U03F F2', R('twarz poprawiona F2, nadal miękka; czarne dłonie'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('HighElfMale', 'U03', R(FACE + '; próba F2 nie lepsza'), P(), R(FACE)),
    row('HighElfFemale', 'U03', R(FACE + '; próba F2 nie lepsza'), P(), R(FACE), mod=R('wtopione białe włosy w siatce i teksturze → nowa referencja')),
    row('DarkElfMale', 'U03', R('akceptowalna twarz, uproszczona anatomia dłoni'), P(), R('1024')),
    row('DarkElfFemale', 'U03', R('akceptowalna twarz, uproszczona anatomia dłoni'), P(), R('1024')),
    row('GoblinMale', 'U03', R('czytelna sylwetka i twarz; detal poniżej U01'), P(), R('1024')),
    row('GoblinFemale', 'U03', R('czytelna sylwetka i twarz; detal poniżej U01'), P(), R('1024')),
    row('GnomeMale', 'U03F F2', P('twarz szczegółowa i czytelna po F2'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('GnomeFemale', 'U03F F2', R('twarz poprawiona F2 (bez smug), nadal miękka'), P(), P('2048, projekcja kontrolowana (odświeżenie F2)')),
    row('MinotaurMale', 'U03F F2R2', P('GD: ACCEPT jako baza robocza'), P('oryginalna geometria, kopyta'), P('2048'),
        rig=P('22 kości; kopyta = Foot + ToeBase wystarczą'), mod=P('test modułu ogona: Tail1–4 na Hips, przenikanie ≤ 2,7 %')),
    row('MinotaurFemale', 'U03F F2R3', R('najlepszy wynik po 2+ próbach; wtopione włosy/warkocze'), P(), P('2048'),
        mod=R('włosy w siatce; inpaint FLUX (próby 1–9) nie usunął włosów → do modułu i nowej referencji')),
    row('WerewolfMale', 'U03F F2', P('referencja U01 GD; zwierzęca anatomia zachowana'), P('oryginalna geometria, IoU 0.937'), P('2048'),
        rig=R('nogi digitigradowe: 22 kości zginają w złym miejscu; potrzebny segment śródstopia')),
    row('WerewolfFemale', '—', B('brak referencji: FLUX daje samca albo kobietę z wilczą głową (zakazane)'), N('brak bazy'), N('brak bazy'),
        rig=N('brak bazy'), anim=N('brak bazy'), mod=N('brak bazy'), unity=B('znacznik w Atlasie'),
        ready=B('wymaga tablicy referencyjnej od właściciela/GD')),
    row('OgreMale', 'U03F F2', R('kreskówkowa twarz, owijki na goleniach, szwy na barkach, dziwne dłonie'), R('dłonie: zlane palce'), R('rozmazany tył'),
        rig=P('22 kości; landmark fallback (brak szyi)')),
    row('OgreFemale', 'U03F F2', R('ciemna plama na plecach, spiczaste dłonie'), P(), R('ciemna plama na plecach'), rig=P('22 kości; fallback ramion')),
]


def main():
    out = ROOT / 'reports/U03-ATLAS/data'; out.mkdir(parents=True, exist_ok=True)
    rows = [{k: (dict(mark=v[0], note=v[1]) if isinstance(v, tuple) else v) for k, v in r.items()} for r in ROWS]
    counts = {c: {} for c in CATS}
    for r in rows:
        for c in CATS:
            counts[c][r[c]['mark']] = counts[c].get(r[c]['mark'], 0) + 1
    (out / 'matrix.json').write_text(json.dumps(dict(categories=CATS, rows=rows, counts=counts,
                                                    note='ocena wykonawcy; nie jest akceptacją właściciela ani GD'), ensure_ascii=False, indent=1), encoding='utf-8')
    status = dict(rows=[dict(key=r['key'], readiness=r['readiness']['mark'], note=r['readiness']['note']) for r in rows])
    (ROOT / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Data/u03_atlas_status.json').write_text(json.dumps(status, ensure_ascii=False, indent=1), encoding='utf-8')
    print(json.dumps(counts, ensure_ascii=False))


if __name__ == '__main__':
    main()

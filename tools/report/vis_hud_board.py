"""VIS-02/03/04 evidence boards: real Unity captures of the same Death King fight frame (U09VisHud probe) with
no HUD, the legacy HUD and the three V2 prototypes; faction themes; the generated UI kit.

    python tools/report/vis_hud_board.py <capture_dir> <out_dir>
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
KIT = ROOT / 'Unity' / 'DUNGEON SOVEREIGN' / 'Assets' / 'DungeonSovereign' / 'Resources' / 'UI' / 'V2'


def font(size, bold=False):
    for name in (("segoeuib.ttf", "arialbd.ttf") if bold else ("segoeui.ttf", "arial.ttf")):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


NAMES = {'A': 'A · CLASSIC STRATEGY', 'B': 'B · DUNGEON OVERLORD', 'C': 'C · SOVEREIGN TACTICAL'}
FAC = {'crypt': 'Władcy Krypty', 'kingdoms': 'Związek Wolnych Królestw', 'tribes': 'Zjednoczone Plemiona'}


def grid(tiles, cols, tw, th, title, sub, out):
    rows = (len(tiles) + cols - 1) // cols
    W, H = cols * tw + (cols + 1) * 14, 110 + rows * (th + 46)
    img = Image.new('RGB', (W, H), (14, 15, 20))
    d = ImageDraw.Draw(img)
    d.text((16, 14), title, fill=(240, 230, 210), font=font(30, True))
    d.text((16, 60), sub, fill=(170, 172, 182), font=font(16))
    for i, (path, label) in enumerate(tiles):
        x, y = 14 + (i % cols) * (tw + 14), 100 + (i // cols) * (th + 46)
        im = Image.open(path).convert('RGB').resize((tw, th), Image.LANCZOS)
        img.paste(im, (x, y))
        d.text((x, y + th + 6), label, fill=(226, 218, 196), font=font(18, True))
    img.save(out, quality=88)
    print(out, img.size)


def main(cap, out):
    cap, out = Path(cap), Path(out)
    out.mkdir(parents=True, exist_ok=True)
    note = 'Prawdziwe zrzuty Unity Play Mode · ta sama klatka walki z Królem Śmierci (t=45 s, gra wstrzymana na czas zrzutów) · dane z gry, bez makiet'
    grid([(cap / 'none_1080.png', 'Bez HUD'), (cap / 'legacy_1080.png', 'Obecny HUD (DsHud, domyślny) – archiwalne motywy A/B/C'),
          (cap / 'v2_A_crypt_1080.png', 'Prototyp ' + NAMES['A']), (cap / 'v2_B_crypt_1080.png', 'Prototyp ' + NAMES['B']),
          (cap / 'v2_C_crypt_1080.png', 'Prototyp ' + NAMES['C'])], 2, 940, 529,
         'VIS-02/03 · trzy prototypy HUD V2 na żywych danych · 1920×1080', note + ' · motyw Władcy Krypty', out / 'VIS_HUD_V2_ABC_1080.jpg')
    grid([(cap / f'v2_{l}_crypt_1440.png', NAMES[l] + ' · 2560×1440') for l in 'ABC'] + [(cap / 'legacy_1440.png', 'Obecny HUD · 2560×1440')], 2, 940, 529,
         'VIS-02/03 · prototypy HUD V2 · 2560×1440', note + ' · skalowanie wg rozdzielczości referencyjnej 1920×1080', out / 'VIS_HUD_V2_ABC_1440.jpg')
    grid([(cap / f'v2_{l}_{f}_1080.png', f'{l} · {FAC[f]}') for f in FAC for l in 'ABC'], 3, 620, 349,
         'VIS-04/A6 · motywy frakcji na jednym systemie komponentów', 'Te same komponenty i układy; zmieniają się tylko tekstury ramek (materiał, metal, ornament) i kolory akcentu · 1920×1080',
         out / 'VIS_HUD_V2_FACTIONS.jpg')
    # kit: icons + frames + states
    icons = sorted((KIT / 'Icons').glob('*.png'))
    cols, cell = 12, 120
    rows = (len(icons) + cols - 1) // cols
    W = cols * (cell + 10) + 20
    pieces = ['panel', 'console', 'boss', 'portrait', 'portrait_round', 'minimap_ring', 'corner']
    states = ['btn_normal', 'btn_hover', 'btn_pressed', 'btn_selected', 'btn_disabled', 'btn_cooldown', 'btn_warning', 'btn_critical']
    H = 100 + rows * (cell + 30) + 3 * 330 + 120
    img = Image.new('RGB', (W, H), (60, 62, 70))
    d = ImageDraw.Draw(img)
    d.text((16, 14), 'VIS-04 · system komponentów UI: ikony, ramki 9-slice, stany przycisków', fill=(250, 244, 230), font=font(30, True))
    d.text((16, 60), 'Ikony: lokalny FLUX.1-schnell (Apache-2.0, 0 PLN), wybór wariantu techniczny (picks.json). Ramki: generator proceduralny tools/ui/vis_frames.py z materiałów FLUX. Nie ACCEPT_ART.',
           fill=(220, 220, 228), font=font(15))
    y = 100
    for i, p in enumerate(icons):
        x = 14 + (i % cols) * (cell + 10); yy = y + (i // cols) * (cell + 30)
        img.paste(Image.open(p).convert('RGB').resize((cell, cell)), (x, yy))
        d.text((x, yy + cell + 3), p.stem, fill=(235, 235, 240), font=font(12))
    y += rows * (cell + 30) + 10
    for fac in FAC:
        d.text((16, y), FAC[fac], fill=(250, 240, 210), font=font(20, True)); y += 30
        x = 14
        for n in pieces:
            im = Image.open(KIT / fac / f'{n}.png').convert('RGBA')
            s = 140 / im.size[1] if n not in ('console', 'boss') else (300 / im.size[0])
            im = im.resize((max(1, int(im.size[0] * s)), max(1, int(im.size[1] * s))))
            img.paste(im, (x, y), im); x += im.size[0] + 12
        y += 150
        x = 14
        for n in states:
            im = Image.open(KIT / fac / f'{n}.png').convert('RGBA').resize((96, 96))
            img.paste(im, (x, y), im); d.text((x, y + 100), n[4:].upper(), fill=(235, 235, 240), font=font(12)); x += 112
        y += 140
    fills = sorted((KIT / 'fills').glob('*.png'))
    x = 14
    for p in fills:
        img.paste(Image.open(p).convert('RGB').resize((130, 18)), (x, y)); d.text((x, y + 22), p.stem, fill=(235, 235, 240), font=font(12)); x += 145
    img.save(out / 'VIS_UI_KIT.jpg', quality=88)
    print(out / 'VIS_UI_KIT.jpg', img.size)


if __name__ == '__main__':
    main(*sys.argv[1:])

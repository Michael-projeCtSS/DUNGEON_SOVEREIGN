"""U01 · compose the two summary boards from already generated concept plates (no generation).

python tools/local_ai/u01_boards.py
  -> reports/U01/concepts/WD-0.png  world direction board (map/aerial + 9 plates + palettes)
  -> reports/U01/concepts/EQ-P0.png equipment quality progression board (EQ-P1..P4)
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
C = ROOT / 'reports/U01/concepts'
BG, INK, MUTED, GOLD = (20, 23, 30), (236, 230, 216), (160, 158, 150), (214, 170, 92)


def font(size, bold=False):
    for name in (('georgiab.ttf' if bold else 'georgia.ttf'), ('segoeuib.ttf' if bold else 'segoeui.ttf'), 'arial.ttf'):
        try:
            return ImageFont.truetype('C:/Windows/Fonts/' + name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def palette(img, n=5):
    q = img.convert('RGB').resize((160, 90)).quantize(colors=n, method=Image.Quantize.MEDIANCUT)
    pal = q.getpalette()[:n * 3]
    counts = sorted(q.getcolors(), reverse=True)
    return [tuple(pal[i * 3:i * 3 + 3]) for _, i in counts[:n]]


def tile(board, draw, path, box, label, note):
    x, y, w, h = box
    im = Image.open(path).convert('RGB')
    im = im.resize((w, int(im.height * w / im.width)))
    if im.height > h:
        top = (im.height - h) // 2
        im = im.crop((0, top, w, top + h))
    board.paste(im, (x, y))
    sw = 26
    for i, col in enumerate(palette(im)):
        draw.rectangle((x + w - (i + 1) * (sw + 4), y + h + 8, x + w - i * (sw + 4) - 4, y + h + 8 + sw), fill=col)
    draw.text((x, y + h + 6), label, font=font(24, True), fill=INK)
    draw.text((x, y + h + 36), note, font=font(18), fill=MUTED)


def world_board():
    W, H = 2400, 3000
    board = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(board)
    d.text((80, 50), 'DUNGEON SOVEREIGN · kierunek świata U01', font=font(56, True), fill=GOLD)
    d.text((80, 125), 'Propozycja do odbioru właściciela. Ręcznie malowane heroic fantasy, mocne bryły, ciepły kontra chłodny akcent. Lokalny FLUX.1 Schnell.', font=font(24), fill=MUTED)
    tile(board, d, C / 'WM-0.png', (80, 180, 2240, 900), 'WM-0 · kontynent z lotu ptaka', 'Skala świata: wyżyny, pasma górskie, rzeki. Regiony ras rozpisane w rzędach niżej.')
    rows = [
        ('Biomy świata', [('WB-1', 'Złote Wyżyny · ludzie', 'wapień, łupkowe dachy, dęby, słońce'),
                          ('WB-2', 'Wyjąca Puszcza · wilkołaki', 'czarne sosny, fiolet księżyca, mgła'),
                          ('WB-3', 'Popielna Zaraza · nieumarli', 'spękana ziemia, seledynowa mgła, iglice')]),
        ('Architektura lochów', [('DA-1', 'Kuźnia-twierdza orków', 'czerwony bazalt, brąz, lawa, turbiny'),
                                 ('DA-2', 'Nekropolia Dzwonu', 'gotyckie żebra, pęknięty dzwon, turkus'),
                                 ('DA-3', 'Ruina kultu wilka', 'megality, korzenie, srebrne runy')]),
        ('Wnętrza lochów', [('DI-1', 'Sala bossa · kuźnia', 'okrągła arena, fosa lawy, czytelna podłoga'),
                            ('DI-2', 'Galeria krypty', 'sarkofagi, płyty pułapek, wahadło'),
                            ('DI-3', 'Zalana jaskinia korzeni', 'wyspy podłogi, grzyby, snop księżyca')]),
    ]
    y = 1180
    tw, th = 720, 412
    for title, items in rows:
        d.text((80, y), title.upper(), font=font(30, True), fill=GOLD)
        y += 50
        for i, (cid, label, note) in enumerate(items):
            tile(board, d, C / f'{cid}.png', (80 + i * (tw + 40), y, tw, th), f'{cid} · {label}', note)
        y += th + 110
    board = board.crop((0, 0, W, min(H, y + 10)))
    board.save(C / 'WD-0.png')


def progression_board():
    W, H = 2310, 860
    board = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(board)
    d.text((70, 40), 'Progresja jakości sprzętu · ten sam napierśnik i naramienniki', font=font(48, True), fill=GOLD)
    d.text((70, 105), 'Poziom zmienia konstrukcję, liczbę płyt, mocowania, obrys i wykończenie. Kolor rzadkości jest tylko dodatkiem.', font=font(24), fill=MUTED)
    tiers = [('EQ-P1', 'I · Prosty', 'kute żelazo, wgniecenia, sznur i surowa skóra, małe naramienniki'),
             ('EQ-P2', 'II · Rzemieślniczy', 'czysta stal, nitowane lamy, klamry, prosta bordiura'),
             ('EQ-P3', 'III · Mistrzowski', 'warstwy płyt, emalia, złota filigrana, kamień, większy obrys'),
             ('EQ-P4', 'IV · Legendarny', 'rzeźbione półksiężyce, lewitujące runy, świecący rdzeń')]
    tw = 540
    for i, (cid, label, note) in enumerate(tiers):
        x = 70 + i * (tw + 20)
        im = Image.open(C / f'{cid}.png').convert('RGB').resize((tw, tw))
        board.paste(im, (x, 170))
        d.text((x, 170 + tw + 18), label, font=font(30, True), fill=INK)
        words, line, yy = note.split(), '', 170 + tw + 62
        for w_ in words:
            test = (line + ' ' + w_).strip()
            if d.textlength(test, font=font(21)) > tw:
                d.text((x, yy), line, font=font(21), fill=MUTED); yy += 28; line = w_
            else:
                line = test
        d.text((x, yy), line, font=font(21), fill=MUTED)
        if i < 3:
            d.polygon([(x + tw + 3, 170 + tw // 2 - 14), (x + tw + 17, 170 + tw // 2), (x + tw + 3, 170 + tw // 2 + 14)], fill=GOLD)
    board.save(C / 'EQ-P0.png')


if __name__ == '__main__':
    world_board()
    progression_board()
    print('boards ok')

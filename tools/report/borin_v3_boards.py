"""CP048 · Borin RECON v3 variant and gate boards from real Unity renders (U09CharStudio, same light and cameras):
variants (hair A/B x helmet A/B/C), blink 0/25/50/75/100 %, gaze, armour black-area diagnosis, Gold Standard comparison.
python tools/report/borin_v3_boards.py <v3 studio dir> <diag dir> <gold studio dir> <out dir>"""
import os, sys
from PIL import Image, ImageDraw, ImageFont
st, dg, gold, out = sys.argv[1:5]
F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 20); FB = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30); FS = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 17)
def im(p, s, crop=None):
    if not os.path.exists(p): return Image.new('RGB', (s, s), (40, 20, 20))
    x = Image.open(p).convert('RGB')
    if crop: w, h = x.size; x = x.crop((int(w * crop[0]), int(h * crop[1]), int(w * crop[2]), int(h * crop[3])))
    return x.resize((s, int(s * x.size[1] / x.size[0])), Image.LANCZOS)
def board(name, title, sub, rows, cell=320, crop=None):
    ch = int(cell * ((crop[3] - crop[1]) / (crop[2] - crop[0])) if crop else cell)
    ncol = max(len(r[1]) for r in rows); W = 170 + ncol * (cell + 8) + 10; H = 96 + len(rows) * (ch + 40)
    b = Image.new('RGB', (W, H), (18, 19, 24)); d = ImageDraw.Draw(b)
    d.text((16, 12), title, font=FB, fill=(235, 222, 190)); d.text((16, 56), sub, font=FS, fill=(165, 168, 178))
    for j, (lab, cells) in enumerate(rows):
        y = 96 + j * (ch + 40); d.multiline_text((16, y + 8), lab, font=F, fill=(230, 200, 120))
        for i, (p, cap) in enumerate(cells):
            x = 170 + i * (cell + 8); b.paste(im(p, cell, crop), (x, y)); d.text((x + 4, y + ch + 6), cap, font=FS, fill=(200, 200, 205))
    b.save(os.path.join(out, name + '.jpg'), quality=88); print(name)
S = lambda t, v: os.path.join(st, t, v + '.png')
board('BORIN_V3_VARIANTS', 'Borin v3 · warianty: włosy A/B × hełm A/B/C', 'Unity, kandydat PF_U09_BORIN_RECON_v3 (izolowany). Hełm A = zamknięty (obecny), B = otwarta twarz (wycięty z A – propozycja), C = bez hełmu. Włosy A = Meshy TANK-C (warkocz), B = krótkie. Wybór: właściciel.', [
    ('Włosy A', [(S('v3helmA', 'face'), 'hełm A (zamknięty)'), (S('v3helmB', 'face'), 'hełm B (otwarta twarz)'), (S('v3', 'face'), 'C · bez hełmu'), (S('v3', 'q45'), 'C · 3/4'), (S('v3', 'back'), 'C · tył')]),
    ('Włosy B', [(S('v3helmA', 'face'), 'hełm A (włosy ukryte)'), (S('v3hairBhelmB', 'face'), 'hełm B'), (S('v3hairB', 'face'), 'C · bez hełmu'), (S('v3hairB', 'q45'), 'C · 3/4'), (S('v3hairB', 'back'), 'C · tył')])], cell=300)
board('BORIN_V3_BLINK_GAZE', 'Borin v3 · powieki 0/25/50/75/100 % i kierunki spojrzenia', 'Unity, shape key Blink (wagi stałe), kości LeftEye/RightEye obrócone o 18° (spojrzenie); powieka z UV policzka – bez smug', [
    ('Blink', [(S('v3', 'eyes'), '0 %'), (S('b25', 'eyes'), '25 %'), (S('b50', 'eyes'), '50 %'), (S('b75', 'eyes'), '75 %'), (S('b100', 'eyes'), '100 %')]),
    ('Spojrzenie', [(S('gL', 'eyes'), 'w lewo'), (S('gR', 'eyes'), 'w prawo'), (S('gU', 'eyes'), 'w górę'), (S('gD', 'eyes'), 'w dół'), (S('v3', 'eyes'), 'na wprost')])], cell=300, crop=(0, 0.28, 1, 0.66))
D = lambda t, v: os.path.join(dg, t, v + '.png')
board('BORIN_ARMOR_DIAG', 'Borin · diagnoza czarnych obszarów (kołnierz, naramienniki)', 'Unity, test A/B: wyłączenie cieni usuwa czerń w hełmie i kołnierzu; Cull Off (dwustronne materiały) nic nie zmienia -> przyczyna: cień rzucany przez hełm i kołnierz, nie dziury ani normalne (odwrócone trójkąty ≤0,4 %, fartuch 2,2 %)', [
    ('Tak jak w grze', [(D('d0', 'collar_l'), 'kołnierz z lewej'), (D('d0', 'collar_r'), 'kołnierz z prawej')]),
    ('Bez cieni', [(D('d1', 'collar_l'), 'czerń znika'), (D('d1', 'collar_r'), 'czerń znika')]),
    ('Cull Off', [(D('d2', 'collar_l'), 'bez zmian'), (D('d2', 'collar_r'), 'bez zmian')])], cell=330)
G = lambda t, v: os.path.join(gold, t, v + '.png')
board('BORIN_V3_VS_GOLD', 'Borin v3 · porównanie z Visual Gold Standard (twarz krasnoluda)', 'To samo studio Unity. LDR-DWARF wyznacza poziom wykonania (nos, łuki brwiowe, ciepła skóra, broda z pasmami); nie kopiujemy tożsamości przywódcy.', [
    ('Referencja', [(G('dwarf', 'face'), 'LDR-DWARF · twarz'), (G('dwarf', 'q45'), 'LDR-DWARF · sylwetka')]),
    ('Borin v2', [(S('v2', 'face'), 'v2 (CP046)'), (S('v2', 'q45'), 'v2 · sylwetka')]),
    ('Borin v3', [(S('v3', 'face'), 'v3 (CP048)'), (S('v3', 'q45'), 'v3 · sylwetka')])], cell=330)

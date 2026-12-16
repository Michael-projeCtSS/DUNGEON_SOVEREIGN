"""CP049 Alda RECON v1 evidence boards and 1x clips (BEFORE = PF_U09_HERO_HEALER in the game today, AFTER = isolated
candidate PF_U09_ALDA_RECON_v1). Real Unity renders (U09CharStudio, U09BorinClips) + Blender Eevee hair renders.
python tools/report/alda_boards.py <studio> <clips> <blender_alda_dir> <out_dir>"""
import os, sys, subprocess, glob
from PIL import Image, ImageDraw, ImageFont
studio, clips, bl, out = sys.argv[1:5]
# CP050: any slice hero - HERO=Kesh PFX=KESH CLS=ROGUE WEAPON=dagger (defaults: Alda / HEALER / wand)
HERO = os.environ.get('HERO', 'Alda'); PFX = os.environ.get('PFX', HERO.upper()); CLS = os.environ.get('CLS', 'HEALER')
WEAPON = os.environ.get('WEAPON', 'wand'); WTXT = os.environ.get('WEAPON_TXT', '')
os.makedirs(out, exist_ok=True)
try:
    F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 22); FB = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30); FS = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 18)
except OSError:
    F = FB = FS = ImageFont.load_default()
BG = (18, 19, 24)
def im(p, s, crop=1.0, cy=0.5):
    i = Image.open(p).convert('RGB')
    if crop < 1.0:
        w, h = i.size; cw, ch = int(w * crop), int(h * crop); x0 = (w - cw) // 2; y0 = max(0, min(h - ch, int(h * cy - ch / 2)))
        i = i.crop((x0, y0, x0 + cw, y0 + ch))
    return i.resize((s, s), Image.LANCZOS)
def board(name, title, sub, rows, cell=340, crop=1.0, cy=0.5):
    cols = max(len(r[1]) for r in rows); lw = 170
    W = lw + cols * (cell + 8) + 8; H = 96 + len(rows) * (cell + 40)
    b = Image.new('RGB', (W, H), BG); d = ImageDraw.Draw(b)
    d.text((16, 12), title, font=FB, fill=(235, 225, 200)); d.text((16, 54), sub, font=FS, fill=(160, 165, 175))
    for y, (label, cells) in enumerate(rows):
        oy = 96 + y * (cell + 40)
        col = (230, 120, 100) if label.startswith('PRZED') else (120, 210, 140) if label.startswith('PO') else (200, 200, 200)
        for k, line in enumerate(label.split('\n')): d.text((16, oy + 8 + k * 26), line, font=F, fill=col)
        for x, (p, cap) in enumerate(cells):
            ox = lw + 8 + x * (cell + 8)
            if p and os.path.exists(p): b.paste(im(p, cell, crop if os.path.normpath(clips) in os.path.normpath(p) else 1.0, cy), (ox, oy))
            else: d.rectangle([ox, oy, ox + cell, oy + cell], outline=(80, 80, 80)); d.text((ox + 10, oy + cell // 2), 'NOT AVAILABLE', font=FS, fill=(150, 150, 150))
            d.text((ox + 4, oy + cell + 6), cap, font=FS, fill=(190, 190, 195))
    b.save(os.path.join(out, name + '.jpg'), quality=90); return name + '.jpg'
S = lambda tag, v: os.path.join(studio, tag, v + '.png')
C = lambda tag, seq, i: os.path.join(clips, tag, seq, f'f_{i:03d}.png')
B = lambda *p: os.path.join(bl, *p)
made = []
made.append(board(PFX + '_BEFORE_AFTER_FACE', HERO + ' · twarz PRZED / PO', 'Unity URP, to samo studio i kamera; PRZED = PF_U09_HERO_' + CLS + ' (gra), PO = kandydat PF_U09_' + PFX + '_RECON_v1 (izolowany, nie w grze) · ART REVIEW REQUIRED', [
    ('PRZED\n' + CLS + ' (U09)', [(S('before', 'face'), 'twarz'), (S('before', 'eyes'), 'oczy namalowane'), (S('before', 'face_profile'), 'profil'), (S('before', 'q45'), '3/4')]),
    ('PO\nRECON v1', [(S('after', 'face'), 'twarz U09 zachowana'), (S('after', 'eyes'), 'gałki oczne + powieki'), (S('after', 'face_profile'), 'profil'), (S('after', 'q45'), '3/4')])]))
made.append(board(PFX + '_BLINK_GAZE', HERO + ' · powieki (Blink 0/25/50/75/100 %) i kierunki spojrzenia', 'Unity: shape key Blink na nowych powiekach (UV z policzka, bez smug); kości LeftEye/RightEye pod Head, obrót 18°/14°', [
    ('Blink', [(S('blink0', 'eyes'), '0 %'), (S('blink25', 'eyes'), '25 %'), (S('blink50', 'eyes'), '50 %'), (S('blink75', 'eyes'), '75 %'), (S('blink100', 'eyes'), '100 %')]),
    ('Spojrzenie', [(S('gazeL', 'eyes'), 'w lewo'), (S('gazeR', 'eyes'), 'w prawo'), (S('gazeU', 'eyes'), 'w górę'), (S('gazeD', 'eyes'), 'w dół'), (S('jaw', 'face'), 'szczęka 12°')])], cell=300))
if os.path.isdir(os.path.join(studio, 'nohair')): made.append(board('ALDA_HAIR_SEPARATE', 'Alda · włosy jako osobny obiekt SK_ALDA_HAIR', 'Warkocze były zrośnięte z szatą (jedna siatka Meshy): wycięte do osobnej siatki, otwory w szacie zamknięte łatami w tonie szaty · ukrycie włosów = stan pomocniczy (np. kaptur)', [
    ('Blender\nEevee', [(B('h_with', 'open_front.png'), 'z włosami'), (B('h_with', 'open_q45.png'), 'z włosami 3/4'), (B('h_nohair', 'open_front.png'), 'SK_ALDA_HAIR ukryty'), (B('h_nohair', 'open_q45.png'), 'ukryty 3/4')]),
    ('Unity', [(S('after', 'face'), 'z włosami'), (S('after', 'back'), 'tył'), (S('nohair', 'face'), 'włosy ukryte (renderer off)'), (S('after', 'turn_6'), 'tył głowy')])], cell=320))
made.append(board(PFX + '_SILHOUETTE', HERO + ' · sylwetka PRZED / PO', os.environ.get('SIL_SUB', 'Strój, buty, pas i torby bez zmian (geometria CF); zmiana: oczy, powieki, szczęka, osobne włosy'), [
    ('PRZED', [(S('before', 'front'), 'przód'), (S('before', 'profile'), 'bok'), (S('before', 'back'), 'tył'), (S('before', 'game'), 'kamera RTS')]),
    ('PO', [(S('after', 'front'), 'przód'), (S('after', 'profile'), 'bok'), (S('after', 'back'), 'tył'), (S('after', 'game'), 'kamera RTS')])], cell=300))
wt = os.environ.get('WEAPON_TITLE', 'Alda · różdżka WAND_VIGIL w dłoni (F6, ClassLoadouts) - diagnoza')
ws = WTXT or 'W idle dłoń spoczywa przy torbie: różdżka (AutoGrip wzdłuż osi pięści) chowa się w torbie - widać tylko kryształ. Tak samo PRZED i PO (nie regresja). Naprawa: idle uzdrowicielki z uniesioną dłonią albo kabura'
wcells = lambda t: [(S(t, 'full'), 'pełna postać'), (S(t, 'hand_front'), 'prawa dłoń z przodu'), (S(t, 'hand_side'), 'prawa dłoń z boku')] + ([(S(t, 'hand_close'), 'prawa dłoń z bliska'), (S(t, 'lhand_close'), 'lewa dłoń z bliska')] if os.path.exists(S(t, 'lhand_close')) else [])
made.append(board(PFX + '_' + WEAPON.upper() + '_DIAG', wt, ws, [('PRZED', wcells(WEAPON + 'B')), ('PO', wcells(WEAPON))], cell=300))
made.append(board(PFX + '_HEAD_TURN', HERO + ' · obrót głowy, mrugnięcie, szczęka PRZED / PO', 'Unity, 20 kl./s 1x (filmy ' + PFX + '_*.mp4); PRZED nie ma powiek ani kości Jaw', [
    ('PRZED', [(C('before', 'turn', i), f'obrót kl. {i}') for i in (0, 10, 20)] + [(C('before', 'blink', 4), 'mrugnięcie kl. 4'), (C('before', 'jaw', 7), 'szczęka kl. 7')]),
    ('PO', [(C('after', 'turn', i), f'obrót kl. {i}') for i in (0, 10, 20)] + [(C('after', 'blink', 4), 'mrugnięcie kl. 4'), (C('after', 'jaw', 7), 'szczęka kl. 7')])], cell=260))
def clip(name, seq, label):
    tmp = os.path.join(out, '_' + name); os.makedirs(tmp, exist_ok=True)
    fa = sorted(glob.glob(os.path.join(clips, 'before', seq, 'f_*.png'))); fb = sorted(glob.glob(os.path.join(clips, 'after', seq, 'f_*.png')))
    n = min(len(fa), len(fb))
    for i in range(n * (2 if seq != 'idle' else 1)):
        j = i % n; c = Image.new('RGB', (1080, 600), BG); d = ImageDraw.Draw(c)
        c.paste(im(fa[j], 530), (6, 60)); c.paste(im(fb[j], 530), (544, 60))
        d.text((12, 14), 'PRZED · ' + CLS + ' (U09)', font=F, fill=(230, 120, 100)); d.text((550, 14), 'PO · RECON v1 (kandydat)', font=F, fill=(120, 210, 140))
        d.text((830, 14), label, font=FS, fill=(170, 170, 175))
        c.save(os.path.join(tmp, f'f_{i:03d}.png'))
    mp4 = os.path.join(out, name + '.mp4')
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '20', '-i', os.path.join(tmp, 'f_%03d.png'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', mp4], check=True)
    for f in glob.glob(os.path.join(tmp, '*.png')): os.remove(f)
    os.rmdir(tmp); return name + '.mp4'
made.append(clip(PFX + '_HEAD_TURN', 'turn', 'obrót głowy ±35°'))
made.append(clip(PFX + '_BLINK', 'blink', 'mrugnięcie'))
made.append(clip(PFX + '_JAW', 'jaw', 'szczęka 0–9°'))
made.append(clip(PFX + '_IDLE', 'idle', 'idle, 20 kl./s'))
print('\n'.join(made))

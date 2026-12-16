"""OPERATION CHARACTER RECONSTRUCTION · Borin C4 evidence boards and clips (BEFORE = PF_U09_HERO_TANK_C_MOD in the
world today, AFTER = isolated candidate PF_U09_BORIN_RECON_v2). Inputs are real Unity renders:
  studio  - U09CharStudio output (.local/borin/studio2)   clips - U09BorinClips output (.local/borin/clips)
  blender - Blender face-state renders (.local/borin/eyes)  world - in-game capture of the current Borin (optional)
python tools/report/borin_c4.py <studio> <clips> <blender> <out_dir> [world_png]
"""
import os, sys, subprocess, glob
from PIL import Image, ImageDraw, ImageFont
studio, clips, blender, out = sys.argv[1:5]
world = sys.argv[5] if len(sys.argv) > 5 else None
os.makedirs(out, exist_ok=True)
# CP048: labels configurable (BEFORE/AFTER pair), defaults = CP046 (TANK-C-MOD -> RECON v2)
BL_ = os.environ.get('BEFORE_LABEL', 'TANK-C-MOD'); AL_ = os.environ.get('AFTER_LABEL', 'RECON v2')
BP_ = os.environ.get('BEFORE_PREFAB', 'PF_U09_HERO_TANK_C_MOD (świat)'); AP_ = os.environ.get('AFTER_PREFAB', 'kandydat PF_U09_BORIN_RECON_v2 (izolowany, nie w grze)')
BE_ = os.environ.get('BEFORE_EYES', 'oczy (namalowane)')
try:
    F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 22); FB = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30); FS = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 18)
except OSError:
    F = FB = FS = ImageFont.load_default()
BG = (18, 19, 24)
def im(p, s, crop=1.0, cy=0.5):
    i = Image.open(p).convert('RGB')
    if crop < 1.0:   # centred zoom (cy = vertical centre as a fraction) so small facial motion stays readable on the board
        w, h = i.size; cw, ch = int(w * crop), int(h * crop); x0 = (w - cw) // 2; y0 = max(0, min(h - ch, int(h * cy - ch / 2)))
        i = i.crop((x0, y0, x0 + cw, y0 + ch))
    return i.resize((s, s), Image.LANCZOS)
def board(name, title, sub, rows, cell=360, crop=1.0, cy=0.5):
    """rows: [(label, [(path, caption), ...])]"""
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
            if p and os.path.exists(p): b.paste(im(p, cell, crop if (os.path.normpath(clips) in os.path.normpath(p)) else 1.0, cy), (ox, oy))
            else: d.rectangle([ox, oy, ox + cell, oy + cell], outline=(80, 80, 80)); d.text((ox + 10, oy + cell // 2), 'NOT AVAILABLE', font=FS, fill=(150, 150, 150))
            d.text((ox + 4, oy + cell + 6), cap, font=FS, fill=(190, 190, 195))
    b.save(os.path.join(out, name + '.jpg'), quality=90); return name + '.jpg'
S = lambda tag, v: os.path.join(studio, tag, v + '.png')
C = lambda tag, seq, i: os.path.join(clips, tag, seq, f'f_{i:03d}.png')
made = []
made.append(board('BORIN_BEFORE_AFTER_FACE', 'Borin · twarz PRZED / PO', 'Unity URP, to samo studio i kamera; PRZED = ' + BP_ + ', PO = ' + AP_ + ' · ART REVIEW REQUIRED', [
    ('PRZED\n' + BL_, [(S('before_nohelm', 'face'), 'twarz, bez hełmu'), (S('before_nohelm', 'eyes'), BE_), (S('before', 'face'), 'w hełmie')]),
    ('PO\n' + AL_, [(S('after_nohelm', 'face'), 'twarz, bez hełmu'), (S('after_nohelm', 'eyes'), 'gałki oczne + powieki'), (S('after', 'face'), 'w hełmie')])]))
made.append(board('BORIN_BEFORE_AFTER_PROFILE', 'Borin · profil PRZED / PO', 'Unity URP; profil i 3/4 bez hełmu i w hełmie', [
    ('PRZED', [(S('before_nohelm', 'face_profile'), 'profil'), (S('before_nohelm', 'q45'), '3/4'), (S('before', 'face_profile'), 'profil w hełmie')]),
    ('PO', [(S('after_nohelm', 'face_profile'), 'profil'), (S('after_nohelm', 'q45'), '3/4'), (S('after', 'face_profile'), 'profil w hełmie')])]))
made.append(board('BORIN_BEFORE_AFTER_ARMOR', 'Borin · zbroja i sylwetka PRZED / PO', 'Zbroja, hełm, młot i tarcza bez zmian (siatki CF); zmieniona głowa, broda, szyja w kołnierzu', [
    ('PRZED', [(S('before', 'front'), 'przód'), (S('before', 'q45'), '3/4'), (S('before', 'back'), 'tył'), (S('before', 'full'), 'pełna sylwetka')]),
    ('PO', [(S('after', 'front'), 'przód'), (S('after', 'q45'), '3/4'), (S('after', 'back'), 'tył'), (S('after', 'full'), 'pełna sylwetka')])], cell=300))
made.append(board('BORIN_HEAD_TURN', 'Borin · obrót głowy (kość Head ±35°) PRZED / PO', 'Unity, animator wstrzymany na pozie combat idle; klatki 0/5/10/15/20/30 sekwencji (film BORIN_HEAD_TURN.mp4)', [
    ('PRZED', [(C('before', 'turn', i), f'klatka {i}') for i in (0, 5, 10, 15, 20, 30)]),
    ('PO', [(C('after', 'turn', i), f'klatka {i}') for i in (0, 5, 10, 15, 20, 30)])], cell=260))
made.append(board('BORIN_BLINK', 'Borin · mrugnięcie (shape key Blink) PRZED / PO', os.environ.get('BLINK_SUB', 'Unity: 0 → 100 → 0 w 0,35 s; PRZED nie ma powiek (brak mrugania); PO: powieki z kształtem Blink, czytane przez PortraitStudio'), [
    ('PRZED', [(C('before', 'blink', i), f'klatka {i}') for i in (0, 2, 4, 6, 8)]),
    ('PO', [(C('after', 'blink', i), f'klatka {i}') for i in (0, 2, 4, 6, 8)]),
    ('PO · Blender\n(Eevee)', [(os.path.join(blender, n + '_front.png'), c) for n, c in (('open', 'otwarte'), ('half', 'Blink 50%'), ('blink', 'Blink 100%'))])], cell=260, crop=0.6, cy=0.5))
made.append(board('BORIN_JAW', 'Borin · szczęka (kość mixamorig:Jaw, mapowana w Humanoid) PRZED / PO', os.environ.get('JAW_SUB', 'Unity: 0 → 9° → 0; PRZED nie ma kości Jaw w awatarze; PO: kość + gładkie wagi brody; Blender: ±8°'), [
    ('PRZED', [(C('before', 'jaw', i), f'klatka {i}') for i in (0, 4, 7, 11)]),
    ('PO', [(C('after', 'jaw', i), f'klatka {i}') for i in (0, 4, 7, 11)]),
    ('PO · Blender', [(os.path.join(blender, 'open_front.png'), 'spoczynek'), (os.path.join(blender, 'jaw8_front.png'), 'otwarcie 8°'), (os.path.join(blender, 'jaw8_q45.png'), 'otwarcie 8°, 3/4')])], cell=260, crop=0.7, cy=0.42))
made.append(board('BORIN_COMBAT_IDLE', 'Borin · combat idle (AOC_U09_HeroTank_SS, animator w czasie rzeczywistym)', 'Unity, te same klipy i kontroler co w grze; klatki 0/12/24/36 (film BORIN_COMBAT_IDLE.mp4)', [
    ('PRZED', [(C('before_helm', 'idle', i), f'{i/20:.1f} s') for i in (0, 12, 24, 36)]),
    ('PO', [(C('after_helm', 'idle', i), f'{i/20:.1f} s') for i in (0, 12, 24, 36)]),
    ('PO · bez\nhełmu', [(C('after', 'idle', i), f'{i/20:.1f} s') for i in (0, 12, 24, 36)])], cell=280))
gc = [('PRZED', [(S('before', 'game'), 'kamera RTS (studio: 52°, 11 m, fov 32)')] + ([(world, 'prawdziwa gra: Borin w nekropolii (PRZED)')] if world else [])),
      ('PO', [(S('after', 'game'), 'kamera RTS (studio: 52°, 11 m, fov 32)')])]
made.append(board('BORIN_GAME_CAMERA', 'Borin · kamera gry PRZED / PO', 'Kandydat nie jest jeszcze w świecie (bramka ART-004: akceptacja modelu przed sceną); ujęcie RTS odtworzone w studiu', gc, cell=420))
# clips: before | after side by side, 20 fps
def clip(name, seq, a, b, label):
    tmp = os.path.join(out, '_' + name); os.makedirs(tmp, exist_ok=True)
    fa = sorted(glob.glob(os.path.join(clips, a, seq, 'f_*.png'))); fb = sorted(glob.glob(os.path.join(clips, b, seq, 'f_*.png')))
    n = min(len(fa), len(fb))
    for i in range(n * (2 if seq != 'idle' else 1)):
        j = i % n; c = Image.new('RGB', (1080, 600), BG); d = ImageDraw.Draw(c)
        c.paste(im(fa[j], 530), (6, 60)); c.paste(im(fb[j], 530), (544, 60))
        d.text((12, 14), 'PRZED · ' + BL_, font=F, fill=(230, 120, 100)); d.text((550, 14), 'PO · ' + AL_ + ' (kandydat)', font=F, fill=(120, 210, 140))
        d.text((760, 14), label, font=FS, fill=(170, 170, 175))
        c.save(os.path.join(tmp, f'f_{i:03d}.png'))
    mp4 = os.path.join(out, name + '.mp4')
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '20', '-i', os.path.join(tmp, 'f_%03d.png'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', mp4], check=True)
    for f in glob.glob(os.path.join(tmp, '*.png')): os.remove(f)
    os.rmdir(tmp); return name + '.mp4'
made.append(clip('BORIN_HEAD_TURN', 'turn', 'before', 'after', 'obrót głowy ±35°'))
made.append(clip('BORIN_BLINK', 'blink', 'before', 'after', 'mrugnięcie'))
made.append(clip('BORIN_JAW', 'jaw', 'before', 'after', 'szczęka 0–9°'))
made.append(clip('BORIN_COMBAT_IDLE', 'idle', 'before_helm', 'after_helm', 'combat idle, 20 fps'))
print('\n'.join(made))

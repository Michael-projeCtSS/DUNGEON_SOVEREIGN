"""U09-CP054 pose evidence (generic, any hero).

board  <pngdir> <out.jpg> <title> <subtitle> <cols> [label1|label2|...]
       grid of the PNG frames written by U09PoseBoard (sorted by name), captions from the labels or the file names
video  <recdir> <out.mp4> <title> <view1,view2> [fps]
       side-by-side 1x video from U09ShotSeq.Record frames (<recdir>/<view>/f_NNN.png + phases.tsv clip column)
"""
import glob, os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont

F = 'C:/Windows/Fonts/'
def font(n, s):
    try: return ImageFont.truetype(F + n, s)
    except OSError: return ImageFont.load_default()

CLIP_PL = {
    'standing idle': 'idle', 'standing idle 02': 'bojowy idle', 'Standing Walk Forward': 'chód', 'Standing Run Forward': 'bieg',
    'Standing 1H Magic Attack 01': 'czar 1H (01)', 'Standing 1H Magic Attack 02': 'czar 1H (02)', 'Standing 1H Magic Attack 03': 'czar 1H (03)',
    'Standing 2H Cast Spell 01': 'czar 2H',
}

def board(d, out, title, sub, cols, labels=None):
    fs = sorted(glob.glob(os.path.join(d, '*.png')))
    labels = labels.split('|') if labels else [os.path.splitext(os.path.basename(f))[0][3:].replace('_', ' ') for f in fs]
    s = 330; cols = int(cols); rows = (len(fs) + cols - 1) // cols
    W = 16 + cols * (s + 8); H = 92 + rows * (s + 40)
    b = Image.new('RGB', (W, H), (18, 19, 24)); dr = ImageDraw.Draw(b)
    dr.text((16, 12), title, font=font('segoeuib.ttf', 28), fill=(235, 225, 200))
    dr.text((16, 54), sub, font=font('segoeui.ttf', 17), fill=(160, 165, 175))
    for i, f in enumerate(fs):
        x = 16 + (i % cols) * (s + 8); y = 92 + (i // cols) * (s + 40)
        b.paste(Image.open(f).convert('RGB').resize((s, s)), (x, y))
        dr.text((x + 4, y + s + 6), labels[i] if i < len(labels) else '', font=font('segoeui.ttf', 18), fill=(225, 225, 225))
    b.save(out, quality=88)

def video(rec, out, title, views, fps=20):
    views = views.split(','); fps = int(fps)
    clips = {}
    tsv = os.path.join(rec, 'phases.tsv')
    if os.path.exists(tsv):
        for line in open(tsv, encoding='utf-8').read().splitlines()[1:]:
            p = line.split('\t'); clips[int(p[0])] = p[2]
    n = len(glob.glob(os.path.join(rec, views[0], 'f_*.png')))
    tmp = tempfile.mkdtemp(prefix='posevid_')
    s = 640; W = s * len(views); H = s + 50
    ft, fc = font('segoeuib.ttf', 22), font('segoeui.ttf', 20)
    for i in range(n):
        c = Image.new('RGB', (W, H), (14, 15, 19)); dr = ImageDraw.Draw(c)
        for k, v in enumerate(views):
            c.paste(Image.open(os.path.join(rec, v, f'f_{i:03d}.png')).convert('RGB').resize((s, s)), (k * s, 50))
        clip = clips.get(i, '')
        dr.text((12, 12), title, font=ft, fill=(235, 225, 200))
        cap = f'{CLIP_PL.get(clip, clip)} · {i / fps:0.2f} s · 1×'
        dr.text((W - 12 - dr.textlength(cap, font=fc), 14), cap, font=fc, fill=(200, 205, 215))
        c.save(os.path.join(tmp, f'v_{i:04d}.png'))
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(fps), '-i', os.path.join(tmp, 'v_%04d.png'),
                    '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '22', out], check=True)
    print('video', out, n, 'frames', f'{n / fps:0.1f} s')

if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'board': board(*a[1:])
    else: video(*a[1:])

"""U08J · voices for legends and races: new designed identities (text descriptions only; no actor or game voice is cloned).

Each identity gets two original sample lines (calm, combat) in EN (Qwen3-TTS VoiceDesign: identity + emotion clause, 2 seeds) and
PL (Chatterbox Multilingual conditioned on the first EN take of the same emotion). Samples only, for the owner to listen and
choose; no mass dubbing before a voice is approved. Odsłuch: NOT RUN until the owner listens.

Stages (one model per process, each inside gpu_guard.heavy_job):
  QWEN venv : python -I tools/local_ai/u08_voices.py design
  CB venv   : HF_HOME=$CB/hf HF_HUB_OFFLINE=1 python -I tools/local_ai/u08_voices.py pl
  CB venv   : python -I tools/local_ai/u08_voices.py post      (GAMEPLAY mp3 per take + one EN/PL reel)
Outputs: reports/U08/audio/raw/voices/<ID>/ (git-ignored), reports/U08/audio/voices/ (reels), reports/U08/data/voices_log.jsonl.
"""
import json
import os
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/local_ai'))
os.environ.setdefault('DS_SPRINT', 'U08')
import gpu_guard  # noqa: E402

RAW = ROOT / 'reports/U08/audio/raw/voices'
REEL = ROOT / 'reports/U08/audio/voices'
LOG = ROOT / 'reports/U08/data/voices_log.jsonl'

# Archetypes from GDD U08 (legends are not a 4th faction) and race identities. All names and lines are original.
VOICES = {
    'L-ALLIANCE-KING': dict(name='Król Przymierza', identity='A noble, warm male baritone of a middle-aged human king, clear and '
        'measured, with authority and quiet sorrow; crisp diction, steady breath, the voice of a ruler used to being obeyed.',
        lines={'calm': ('The walls of our kingdom were raised by the living. We will not hand them to the dead.',
                        'Mury naszego królestwa wznieśli żywi. Nie oddamy ich umarłym.'),
               'combat': ('Shields together! Hold the line, and let no one fall alone!',
                          'Tarcze razem! Trzymać szyk i niech nikt nie padnie sam!')}),
    'L-HORDE-WARCHIEF': dict(name='Wódz Hordy', identity='A huge, rough, gravelly male bass of a hardened tribal warchief, deep chest '
        'resonance, slow heavy words with a growl at the edges, proud and fierce but disciplined.',
        lines={'calm': ('My people bled for every stone of this land. Speak plainly, or leave.',
                        'Mój lud przelewał krew za każdy kamień tej ziemi. Mów wprost albo odejdź.'),
               'combat': ('For the clans! Break them, and leave nothing standing!',
                          'Za klany! Zmiażdżyć ich i nie zostawić niczego!')}),
    'L-WARLOCK-USURPER': dict(name='Czarnoksiężnik-uzurpator', identity='A smooth, silky, cultured male tenor with a cold, mocking '
        'smile in it, slightly nasal, precise and theatrical, a schemer who enjoys every word; a faint whispering echo.',
        lines={'calm': ('Every crown is borrowed. I simply intend to keep mine a little longer.',
                        'Każda korona jest pożyczona. Ja po prostu zamierzam zatrzymać swoją nieco dłużej.'),
               'combat': ('Burn, little heroes. Your gods are not listening tonight!',
                          'Płońcie, mali bohaterowie. Wasi bogowie dziś nie słuchają!')}),
    'L-EXILED-HUNTER': dict(name='Wygnana łowczyni', identity='A low, husky female alto of a lone ranger from the borderlands, calm '
        'and dry, few words, a slight rasp, controlled breath; patient and dangerous, never shouting without reason.',
        lines={'calm': ('I left their banners behind. The forest asks fewer questions.',
                        'Zostawiłam ich sztandary za sobą. Las zadaje mniej pytań.'),
               'combat': ('Stay low. One arrow, one kill. Now!',
                          'Nisko. Jedna strzała, jeden trup. Teraz!')}),
    'R-ORC-FEMALE': dict(name='Orczyca (rasa)', identity='A strong, deep female voice with a rough throaty texture, confident and '
        'loud, a warrior used to shouting across battlefields, short powerful phrases.',
        lines={'calm': ('Sharpen the blades. The road to the crypt is long.', 'Naostrzcie ostrza. Droga do krypty jest długa.'),
               'combat': ('Charge! Show them our tusks!', 'Do szarży! Pokażmy im kły!')}),
    'R-TROLL-MALE': dict(name='Troll (rasa)', identity='A tall, lanky, nasal male voice with a loose sing-song rhythm and a dry, '
        'amused tone, elongated vowels, unpredictable pauses, playful but menacing.',
        lines={'calm': ('Bones talk, if you listen long enough, friend.', 'Kości mówią, jeśli słuchasz dość długo, przyjacielu.'),
               'combat': ('Ha! Dance with the spear, little skeleton!', 'Ha! Zatańcz z włócznią, mały szkielecie!')}),
    'R-DWARF-MALE': dict(name='Krasnolud (rasa)', identity='A short, stocky, booming male baritone with a hearty rolling cadence, '
        'gravel and warmth, good-humoured and stubborn, strong consonants like hammer blows.',
        lines={'calm': ('Good stone, this. Pity the dead keep living in it.', 'Dobry kamień. Szkoda, że umarli wciąż w nim mieszkają.'),
               'combat': ('Hammers up! Not one step back, lads!', 'Młoty w górę! Ani kroku w tył, chłopaki!')}),
    'R-UNDEAD-FEMALE': dict(name='Nieumarła (rasa)', identity='A hollow, breathy female mezzo-soprano with a dry crackle, as if '
        'speaking from an empty chest; cold, ironic and weary, a faint ghostly echo in the room.',
        lines={'calm': ('I remember warmth. I do not miss it.', 'Pamiętam ciepło. Nie tęsknię za nim.'),
               'combat': ('Rise, and finish what they started!', 'Powstańcie i dokończcie to, co oni zaczęli!')}),
}
EMOTION = {'calm': ('Calm, natural and in character, conversational pace.', 0.40, 0.30),
           'combat': ('In battle: forceful, energetic and commanding, still perfectly clear.', 0.65, 0.35)}


def log(**kw):
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open('a', encoding='utf-8') as f:
        f.write(json.dumps(kw, ensure_ascii=False) + '\n')


def rel(p):
    return str(p.relative_to(ROOT)).replace('\\', '/')


def design():
    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts.inference.qwen3_tts_model import Qwen3TTSModel
    qwen = Path(os.environ['USERPROFILE']) / 'Documents/AI_TOOLS/Qwen3-TTS/models/VoiceDesign'
    with gpu_guard.heavy_job('qwen3_tts', 'u08_voices_design', min_commit_gb=4.0, min_vram_gb=5.0,
                             meta=dict(model='Qwen3-TTS VoiceDesign 1.7B', voices=list(VOICES))) as job:
        m = Qwen3TTSModel.from_pretrained(str(qwen), device_map='cuda:0', dtype=torch.bfloat16)
        n = 0
        for vi, (vid, v) in enumerate(VOICES.items()):
            (RAW / vid).mkdir(parents=True, exist_ok=True)
            for ei, (emo, (clause, _, _)) in enumerate(EMOTION.items()):
                text = v['lines'][emo][0]
                instruct = v['identity'] + ' ' + clause
                for k in range(2):
                    out = RAW / vid / f'{vid}_{emo}_EN_s{k}.wav'
                    if out.exists():
                        continue
                    seed = 40800 + vi * 100 + ei * 10 + k
                    torch.manual_seed(seed)
                    t = time.time()
                    wavs, sr = m.generate_voice_design(text=text, instruct=instruct, language='English', non_streaming_mode=True,
                                                       do_sample=True, temperature=0.85, top_p=0.92)
                    sf.write(out, np.asarray(wavs[0]), sr)
                    n += 1
                    log(stage='u08_voices_en', voice=vid, emotion=emo, text=text, instruct=instruct, seed=seed, file=rel(out),
                        model='Qwen3-TTS-12Hz-1.7B-VoiceDesign', audio_s=round(len(wavs[0]) / sr, 2), gen_s=round(time.time() - t, 2))
                    print(out.name, round(len(wavs[0]) / sr, 1), 's', flush=True)
        job['meta']['clips'] = n


PICK = ROOT / 'reports/U08/data/voices_pick.json'


def take(vid, emo):
    """EN seed chosen by pick() (default 0)."""
    return json.loads(PICK.read_text(encoding='utf-8')).get(f'{vid}_{emo}', 0) if PICK.exists() else 0


def pick():
    """Objective, documented seed choice: of the two EN seeds take the one with the lower median F0 (darker timbre fits every
    identity of this gothic cast), skipping a take where pYIN finds no voiced frames. Listening (odsłuch) is still NOT RUN."""
    import numpy as np
    import librosa
    sel, info = {}, {}
    for vid in VOICES:
        for emo in EMOTION:
            f0s = []
            for k in range(2):
                f = RAW / vid / f'{vid}_{emo}_EN_s{k}.wav'
                y, sr = librosa.load(f, sr=24000)
                f0, v, _ = librosa.pyin(y, fmin=60, fmax=500, sr=sr)
                f0s.append(float(np.nanmedian(f0)) if np.any(v) else None)
            ok = [k for k in range(2) if f0s[k] is not None]
            sel[f'{vid}_{emo}'] = min(ok, key=lambda k: f0s[k]) if ok else 0
            info[f'{vid}_{emo}'] = dict(f0_s0=f0s[0], f0_s1=f0s[1], chosen=sel[f'{vid}_{emo}'])
    PICK.write_text(json.dumps(sel, indent=1), encoding='utf-8')
    (ROOT / 'reports/U08/data/voices_pick_f0.json').write_text(json.dumps(info, indent=1), encoding='utf-8')
    print(sel, flush=True)


def pl():
    import truststore
    truststore.inject_into_ssl()
    import soundfile as sf
    import torch
    from chatterbox.mtl_tts import ChatterboxMultilingualTTS
    with gpu_guard.heavy_job('chatterbox', 'u08_voices_pl', min_commit_gb=4.0, min_vram_gb=4.0,
                             meta=dict(model='Chatterbox Multilingual', voices=list(VOICES))) as job:
        tts = ChatterboxMultilingualTTS.from_pretrained(device='cuda')
        n = 0
        for vi, (vid, v) in enumerate(VOICES.items()):
            for ei, (emo, (_, ex, cfg)) in enumerate(EMOTION.items()):
                k = take(vid, emo)
                ref = RAW / vid / f'{vid}_{emo}_EN_s{k}.wav'
                out = RAW / vid / f'{vid}_{emo}_PL_from_s{k}.wav'
                if out.exists() or not ref.exists():
                    continue
                tts.prepare_conditionals(str(ref), exaggeration=ex)
                seed = 50800 + vi * 100 + ei * 10
                torch.manual_seed(seed)
                t = time.time()
                wav = tts.generate(v['lines'][emo][1], language_id='pl', exaggeration=ex, cfg_weight=cfg, temperature=0.75)
                sf.write(out, wav.squeeze(0).numpy(), tts.sr)
                n += 1
                log(stage='u08_voices_pl', voice=vid, emotion=emo, text=v['lines'][emo][1], ref=rel(ref), seed=seed,
                    params=dict(exaggeration=ex, cfg_weight=cfg, temperature=0.75), model='Chatterbox Multilingual (Perth watermark)',
                    audio_s=round(wav.shape[-1] / tts.sr, 2), gen_s=round(time.time() - t, 2), file=rel(out))
                print(out.name, flush=True)
        job['meta']['clips'] = n


def post():
    """GAMEPLAY chain from U07 per take, then one reel per language: the picked calm and combat take of every identity, 0.6 s gaps."""
    import subprocess
    import numpy as np
    import soundfile as sf
    import u07_voice_post as vp
    REEL.mkdir(parents=True, exist_ok=True)
    for lang in ('EN', 'PL'):
        parts = []
        for vid in VOICES:
            for emo in EMOTION:
                k = take(vid, emo)
                src = RAW / vid / (f'{vid}_{emo}_EN_s{k}.wav' if lang == 'EN' else f'{vid}_{emo}_PL_from_s{k}.wav')
                if not src.exists():
                    continue
                y = vp.build(src, 'GAMEPLAY')
                parts += [y, np.zeros((int(0.6 * vp.SR),) + y.shape[1:], dtype=y.dtype)]
                one = REEL / f'{vid}_{emo}_{lang}.mp3'
                tmp = RAW / f'{one.stem}.wav'
                sf.write(tmp, y, vp.SR, subtype='PCM_24')
                subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(tmp), '-c:a', 'libmp3lame', '-b:a', '160k', str(one)], check=True)
        if parts:
            tmp = RAW / f'REEL_VOICES_{lang}.wav'
            sf.write(tmp, np.concatenate(parts), vp.SR, subtype='PCM_24')
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(tmp), '-c:a', 'libmp3lame', '-b:a', '160k',
                            str(REEL / f'REEL_VOICES_{lang}.mp3')], check=True)
            print('reel', lang, flush=True)
    (ROOT / 'reports/U08/data/voices_catalog.json').write_text(json.dumps(
        {vid: dict(name=v['name'], identity=v['identity'], lines=v['lines']) for vid, v in VOICES.items()},
        ensure_ascii=False, indent=1), encoding='utf-8')


if __name__ == '__main__':
    {'design': design, 'pick': pick, 'pl': pl, 'post': post}[sys.argv[1]]()

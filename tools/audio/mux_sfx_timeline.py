"""CP032 AUD-07: 1x gameplay video with combat SFX and voice lines placed where the game played them.

Input: a recording folder from tools/unity/u09/U09Cp032Rec.cs:
  frames/f_0000.jpg ... (30 fps), sfx_timeline.json (t, clip, gain, pan) and voice_timeline.json (t, clip).
Every clip is decoded once by ffmpeg to 48 kHz stereo s16 PCM and mixed in pure Python (no numpy) with its gain and
constant-power pan; voice lines are mixed on top at full level. A soft limiter keeps the sum below -1 dBFS.

    python tools/audio/mux_sfx_timeline.py <rec_dir> <out_with_sfx.mp4> [--voice-only <out_voice_only.mp4>]
                                           [--timeline sfx_timeline_v1.json] [--duck sfx_duck.json]

CP034: --timeline picks the mix of a dual recording (sfx_timeline.json = live mix V2, sfx_timeline_v1.json = shadow CP032
mix) and --duck replays the V2 duck windows on weapons/creatures/steps (priority <= 3), as SfxDirectorCore.DuckDb.

The SFX in this project are INTERNAL_PROTOTYPE_ONLY (licence gate, CP032): the version with SFX stays local for the
owner's listening review; publish only the --voice-only version.
"""
import array
import json
try:                                     # C-speed mixing on Python <= 3.12 (py -3.12); pure Python otherwise
    import audioop
except ImportError:
    audioop = None
import math
import os
import shutil
import subprocess
import sys
import tempfile

RATE = 48000


def decode(ffmpeg, path, cache):
    if path in cache:
        return cache[path]
    raw = subprocess.run([ffmpeg, "-v", "error", "-i", path, "-f", "s16le", "-ac", "2", "-ar", str(RATE), "-"],
                         check=True, capture_output=True).stdout
    a = array.array("h")
    a.frombytes(raw)
    cache[path] = a
    return a


def duck_factor(windows):
    def f(t):
        g = 0.0
        for w in windows:
            a0, a1, d = float(w["from"]), float(w["to"]), float(w["db"])
            if t < a0 or t > a1 + 0.25:
                continue
            a = (t - a0) / 0.03 if t < a0 + 0.03 else 1.0 if t <= a1 else 1.0 - (t - a1) / 0.25
            g = min(g, d * max(0.0, a))
        return 10 ** (g / 20)
    return f


def mix(ffmpeg, rec, duration, with_sfx, timeline="sfx_timeline.json", duck=None):
    n = int(duration * RATE) + 1
    df = duck_factor(json.load(open(os.path.join(rec, duck), encoding="utf-8"))) if duck else None
    acc = array.array("f", bytes(4 * 2 * n))
    cache = {}
    used = 0
    items = []
    if with_sfx and os.path.exists(os.path.join(rec, timeline)):
        for e in json.load(open(os.path.join(rec, timeline), encoding="utf-8")):
            p = max(-1.0, min(1.0, float(e.get("pan", 0))))
            ang = (p + 1) * math.pi / 4
            g = float(e.get("gain", 1))
            items.append((float(e["t"]), e["clip"], g * math.cos(ang) * math.sqrt(2), g * math.sin(ang) * math.sqrt(2),
                          df is not None and int(e.get("p", 9)) <= 3))
    for e in json.load(open(os.path.join(rec, "voice_timeline.json"), encoding="utf-8")):
        if e.get("clip"):
            items.append((float(e["t"]), e["clip"], 1.0, 1.0, False))
    for t, clip, gl, gr, ducked in items:
        if not os.path.exists(clip):
            continue
        s = decode(ffmpeg, clip, cache)
        start = int(t * RATE)
        frames = min(len(s) // 2, n - start)
        if frames <= 0:
            continue
        base = 2 * start
        step = RATE // 100
        for i in range(frames):
            j = 2 * i
            if ducked and i % step == 0:
                k = df(t + i / RATE)
                l, r = gl * k, gr * k
            elif not ducked and i == 0:
                l, r = gl, gr
            acc[base + j] += s[j] * l
            acc[base + j + 1] += s[j + 1] * r
        used += 1
    peak = max(1.0, max(abs(x) for x in acc)) if len(acc) else 1.0
    limit = 32767 * 0.89          # -1 dBFS
    out = array.array("h", bytes(2 * len(acc)))
    for i, x in enumerate(acc):
        # soft knee above the limit (tanh), linear below
        if abs(x) > limit * 0.7:
            k = limit * 0.7
            x = math.copysign(k + (limit - k) * math.tanh((abs(x) - k) / (limit - k)), x)
        out[i] = int(x)
    return out, used, peak


def mix_fast(ffmpeg, rec, duration, with_sfx, timeline="sfx_timeline.json", duck=None):
    """Same mix as mix() with audioop: 32-bit accumulator with 48 dB headroom, gains and pan per channel, the duck in 10 ms
    slices, the same soft limiter. ~1 min instead of ~45 min for 1700 cues."""
    n = int(duration * RATE) + 1
    df = duck_factor(json.load(open(os.path.join(rec, duck), encoding="utf-8"))) if duck else None
    acc = bytearray(4 * 2 * n)
    cache, used, items = {}, 0, []
    if with_sfx and os.path.exists(os.path.join(rec, timeline)):
        for e in json.load(open(os.path.join(rec, timeline), encoding="utf-8")):
            p = max(-1.0, min(1.0, float(e.get("pan", 0))))
            ang = (p + 1) * math.pi / 4
            g = float(e.get("gain", 1))
            items.append((float(e["t"]), e["clip"], g * math.cos(ang) * math.sqrt(2), g * math.sin(ang) * math.sqrt(2),
                          df is not None and int(e.get("p", 9)) <= 3))
    for e in json.load(open(os.path.join(rec, "voice_timeline.json"), encoding="utf-8")):
        if e.get("clip"):
            items.append((float(e["t"]), e["clip"], 1.0, 1.0, False))
    chans = {}
    for t, clip, gl, gr, ducked in items:
        if not os.path.exists(clip):
            continue
        if clip not in chans:
            s16 = decode(ffmpeg, clip, cache).tobytes()
            s32 = audioop.mul(audioop.lin2lin(s16, 2, 4), 4, 1 / 256.0)    # 16-bit full scale at 2^23: 48 dB headroom
            chans[clip] = (audioop.tomono(s32, 4, 1, 0), audioop.tomono(s32, 4, 0, 1))
        left, right = chans[clip]
        start = int(t * RATE)
        frames = min(len(left) // 4, n - start)
        if frames <= 0:
            continue
        step = RATE // 100 if ducked else frames
        for f0 in range(0, frames, step):
            f1 = min(frames, f0 + step)
            k = df(t + f0 / RATE) if ducked else 1.0
            st = audioop.add(audioop.tostereo(left[4 * f0:4 * f1], 4, gl * k, 0), audioop.tostereo(right[4 * f0:4 * f1], 4, 0, gr * k), 4)
            o = 8 * (start + f0)
            acc[o:o + len(st)] = audioop.add(bytes(acc[o:o + len(st)]), st, 4)
        used += 1
    a = array.array("i")
    a.frombytes(bytes(acc))
    scale = 1 / 256.0
    peak = max(1.0, audioop.max(bytes(acc), 4) * scale)
    limit = 32767 * 0.89
    k = limit * 0.7
    out = array.array("h", bytes(2 * len(a)))
    for i, x in enumerate(a):
        x *= scale
        if abs(x) > k:
            x = math.copysign(k + (limit - k) * math.tanh((abs(x) - k) / (limit - k)), x)
        out[i] = int(x)
    return out, used, peak


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    rec, out = argv[0], argv[1]
    opt = lambda k: argv[argv.index(k) + 1] if k in argv else None
    voice_only, timeline, duck = opt("--voice-only"), opt("--timeline") or "sfx_timeline.json", opt("--duck")
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        print("ffmpeg not found on PATH")
        return 2
    frames = os.path.join(rec, "frames")
    nf = len([f for f in os.listdir(frames) if f.endswith(".jpg")])
    duration = nf / 30.0
    for target, sfx in ((out, True), (voice_only, False)):
        if not target:
            continue
        pcm, used, peak = (mix_fast if audioop else mix)(ffmpeg, rec, duration, sfx, timeline, duck)
        with tempfile.NamedTemporaryFile(suffix=".pcm", delete=False) as f:
            f.write(pcm.tobytes())
            tmp = f.name
        try:
            subprocess.run([ffmpeg, "-y", "-v", "error", "-framerate", "30", "-i", os.path.join(frames, "f_%04d.jpg"),
                            "-f", "s16le", "-ar", str(RATE), "-ac", "2", "-i", tmp,
                            "-map", "0:v", "-map", "1:a", "-c:a", "aac", "-b:a", "192k",
                            "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p",
                            "-movflags", "+faststart", "-shortest", target], check=True)
        finally:
            os.unlink(tmp)
        print(f"{target}: {nf} frames = {duration:.1f} s at 1x; clips mixed {used} ({'SFX + voice' if sfx else 'voice only'}); pre-limit peak {20 * math.log10(peak / 32767):+.1f} dBFS")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

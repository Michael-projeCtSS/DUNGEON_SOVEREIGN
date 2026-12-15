"""CP032 AUD-07: 1x gameplay video with combat SFX and voice lines placed where the game played them.

Input: a recording folder from tools/unity/u09/U09Cp032Rec.cs:
  frames/f_0000.jpg ... (30 fps), sfx_timeline.json (t, clip, gain, pan) and voice_timeline.json (t, clip).
Every clip is decoded once by ffmpeg to 48 kHz stereo s16 PCM and mixed in pure Python (no numpy) with its gain and
constant-power pan; voice lines are mixed on top at full level. A soft limiter keeps the sum below -1 dBFS.

    python tools/audio/mux_sfx_timeline.py <rec_dir> <out_with_sfx.mp4> [--voice-only <out_voice_only.mp4>]

The SFX in this project are INTERNAL_PROTOTYPE_ONLY (licence gate, CP032): the version with SFX stays local for the
owner's listening review; publish only the --voice-only version.
"""
import array
import json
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


def mix(ffmpeg, rec, duration, with_sfx):
    n = int(duration * RATE) + 1
    acc = array.array("f", bytes(4 * 2 * n))
    cache = {}
    used = 0
    items = []
    if with_sfx and os.path.exists(os.path.join(rec, "sfx_timeline.json")):
        for e in json.load(open(os.path.join(rec, "sfx_timeline.json"), encoding="utf-8")):
            p = max(-1.0, min(1.0, float(e.get("pan", 0))))
            ang = (p + 1) * math.pi / 4
            g = float(e.get("gain", 1))
            items.append((float(e["t"]), e["clip"], g * math.cos(ang) * math.sqrt(2), g * math.sin(ang) * math.sqrt(2)))
    for e in json.load(open(os.path.join(rec, "voice_timeline.json"), encoding="utf-8")):
        if e.get("clip"):
            items.append((float(e["t"]), e["clip"], 1.0, 1.0))
    for t, clip, gl, gr in items:
        if not os.path.exists(clip):
            continue
        s = decode(ffmpeg, clip, cache)
        start = int(t * RATE)
        frames = min(len(s) // 2, n - start)
        if frames <= 0:
            continue
        base = 2 * start
        for i in range(frames):
            j = 2 * i
            acc[base + j] += s[j] * gl
            acc[base + j + 1] += s[j + 1] * gr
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


def main(argv):
    if len(argv) not in (2, 4):
        print(__doc__)
        return 2
    rec, out = argv[0], argv[1]
    voice_only = argv[3] if len(argv) == 4 and argv[2] == "--voice-only" else None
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
        pcm, used, peak = mix(ffmpeg, rec, duration, sfx)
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

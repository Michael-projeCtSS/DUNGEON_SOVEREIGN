"""AUD-07 mix audit (U09 CP034): measures a recorded fight's combat sound from the frame-accurate timelines written by the
recorders (sfx_timeline.json: t, key, clip, gain, pan; voice_timeline.json: t, clip) - the sounds the game actually played.

Measured (no listening: a human judges how it sounds, PD-007):
  density      cues per second, overall and per category
  polyphony    clips sounding at once (10 ms frames): mean, p95, max
  repetition   the same file twice in a row within a key; shortest gap between two plays of one file
  level        mono mix at 24 kHz in pure Python: pre-limit peak (dBFS), share of samples above -1 dBFS (limiter working)
               and above 0 dBFS (would clip without the limiter); RMS in 400 ms windows (dBFS, no K-weighting: not LUFS)
  energy       share of the mix energy per category
  readability  for every headline cue (boss casts/telegraphs, interrupts, boss death, encounter stingers, voice lines):
               its energy over its first 400 ms against everything else sounding in the same window (dB); < 0 dB = masked

    python tools/audio/sfx_mix_audit.py <rec_dir> <out.json> [--label TEXT] [--duration SECONDS]
                                        [--timeline sfx_timeline_v1.json] [--duck sfx_duck.json]

CP034 recordings hold both mixes of one fight: sfx_timeline.json (live, mix V2; gain before the duck, "p" = priority)
with sfx_duck.json (duck windows, replayed exactly like SfxDirectorCore.DuckDb), and sfx_timeline_v1.json (shadow core,
CP032 mix, no duck).

Clip paths in the timelines are local (gitignored Audio/Sfx/Local, Audio/Voice/Local); the JSON keeps file names only.
"""
import array
import json
import math
import os
import shutil
import subprocess
import sys

RATE = 24000
FRAME = 240                  # 10 ms
DUCK_ATTACK, DUCK_RELEASE, P_WEAPON = 0.03, 0.25, 3     # SfxDirectorCore


def duck_envelope(windows, nf):
    """Per-10-ms linear factor for duckable cues (priority <= PWeapon), same shape as SfxDirectorCore.DuckDb."""
    env = [1.0] * nf
    for w in windows:
        a0, a1, d = float(w["from"]), float(w["to"]), float(w["db"])
        for f in range(max(0, int(a0 * 100)), min(nf, int((a1 + DUCK_RELEASE) * 100) + 2)):
            t = f / 100.0
            if t < a0:
                continue
            a = (t - a0) / DUCK_ATTACK if t < a0 + DUCK_ATTACK else 1.0 if t <= a1 else 1.0 - (t - a1) / DUCK_RELEASE
            if a > 0:
                env[f] = min(env[f], 10 ** (d * a / 20))
    return env
HEADLINE = ("sfx.spell.cast.shadow", "sfx.telegraph.warn", "sfx.spell.interrupt", "sfx.death.boss", "sfx.boss.",
            "sfx.encounter.", "sfx.stinger.", "voice")


def category(key):
    if key == "voice":
        return "voice"
    if key.startswith("sfx.foot."):
        return "kroki"
    if key.startswith("sfx.weapon.swing.") or key == "sfx.bow.release":
        return "zamachy"
    if key.startswith("sfx.weapon.impact.") or key == "sfx.shield.block" or key == "sfx.arrow.impact":
        return "trafienia"
    if key.startswith(("sfx.spell.cast.shadow", "sfx.boss.", "sfx.telegraph.", "sfx.death.boss", "sfx.spell.interrupt",
                       "sfx.encounter.", "sfx.stinger.")):
        return "boss/ostrzeżenia"
    if key.startswith(("sfx.spell.", "sfx.heal.", "sfx.tank.")):
        return "zaklęcia"
    return "stwory/upadki"


def decode(ffmpeg, path, cache):
    if path not in cache:
        raw = subprocess.run([ffmpeg, "-v", "error", "-i", path, "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
                             capture_output=True, check=True).stdout
        cache[path] = array.array("f", raw)
    return cache[path]


def pct(xs, q):
    if not xs:
        return 0.0
    s = sorted(xs)
    return s[min(len(s) - 1, int(q * (len(s) - 1) + 0.5))]


def db(x, floor=1e-12):
    return 10 * math.log10(max(floor, x))


def audit(rec, label, duration=None, timeline="sfx_timeline.json", duck=None):
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        raise SystemExit("ffmpeg not found on PATH")
    items = []
    for e in json.load(open(os.path.join(rec, timeline), encoding="utf-8")):
        items.append(dict(t=float(e["t"]), key=e.get("key", "?"), clip=e["clip"], gain=float(e.get("gain", 1)), p=int(e.get("p", 9))))
    vt = os.path.join(rec, "voice_timeline.json")
    if os.path.exists(vt):
        for e in json.load(open(vt, encoding="utf-8")):
            if e.get("clip"):
                items.append(dict(t=float(e["t"]), key="voice", clip=e["clip"], gain=1.0, p=9))
    items = [i for i in items if os.path.exists(i["clip"])]
    items.sort(key=lambda i: i["t"])
    if duration is None:
        frames = os.path.join(rec, "frames")
        duration = len([f for f in os.listdir(frames) if f.endswith(".jpg")]) / 30.0 if os.path.isdir(frames) else \
            max(i["t"] for i in items) + 1
    n = int(duration * RATE) + 1
    nf = n // FRAME + 1
    mix = array.array("f", bytes(4 * n))
    cache = {}
    energy = {}                                  # category -> per-frame energy
    poly = array.array("H", bytes(2 * nf))
    env = duck_envelope(json.load(open(os.path.join(rec, duck), encoding="utf-8")), nf) if duck else None
    for i in items:
        s = decode(ffmpeg, i["clip"], cache)
        i["len"] = len(s) / RATE
        start = int(i["t"] * RATE)
        m = min(len(s), n - start)
        if m <= 0:
            i["e"] = []
            continue
        g = i["gain"]
        cat = category(i["key"])
        en = energy.setdefault(cat, array.array("d", bytes(8 * nf)))
        fe = []
        acc = 0.0
        ducked = env is not None and i["p"] <= P_WEAPON
        for k in range(m):
            v = s[k] * g * (env[(start + k) // FRAME] if ducked else 1.0)
            mix[start + k] += v
            acc += v * v
            if (start + k + 1) % FRAME == 0 or k == m - 1:
                f = (start + k) // FRAME
                en[f] += acc
                fe.append((f, acc))
                acc = 0.0
        i["e"] = fe
        for f in range(start // FRAME, min(nf, (start + m) // FRAME + 1)):
            poly[f] += 1
    # level
    peak = max((abs(x) for x in mix), default=0.0)
    over1 = sum(1 for x in mix if abs(x) > 0.891)
    over0 = sum(1 for x in mix if abs(x) > 1.0)
    win = int(0.4 * RATE)
    rms = []
    for w in range(0, n - win, win // 2):
        e = 0.0
        for k in range(w, w + win, 4):
            e += mix[k] * mix[k]
        rms.append(db(e / (win / 4)))
    active = [r for r in rms if r > -60]
    total = array.array("d", bytes(8 * nf))
    for en in energy.values():
        for f in range(nf):
            total[f] += en[f]
    tot_all = sum(total) or 1.0
    # readability of headline cues
    read = []
    for i in items:
        if not i["key"].startswith(HEADLINE) or not i["e"]:
            continue
        f0 = i["e"][0][0]
        f1 = f0 + 40                                   # first 400 ms
        own = sum(e for f, e in i["e"] if f < f1)
        rest = sum(total[f] for f in range(f0, min(nf, f1))) - own
        read.append(dict(t=round(i["t"], 2), key=i["key"], file=os.path.basename(i["clip"]),
                         sbr_db=round(db(own) - db(max(rest, 1e-9)), 1)))
    # repetition
    by_key = {}
    for i in items:
        by_key.setdefault(i["key"], []).append(i)
    rep = {}
    for k, xs in by_key.items():
        same = sum(1 for a, b in zip(xs, xs[1:]) if a["clip"] == b["clip"])
        last = {}
        gap = None
        for i in xs:
            if i["clip"] in last:
                d = i["t"] - last[i["clip"]]
                gap = d if gap is None else min(gap, d)
            last[i["clip"]] = i["t"]
        rep[k] = dict(cues=len(xs), files=len({i["clip"] for i in xs}), same_file_in_a_row=same,
                      shortest_same_file_gap_s=round(gap, 2) if gap is not None else None,
                      mean_len_s=round(sum(i["len"] for i in xs) / len(xs), 2))
    cats = {}
    for i in items:
        c = cats.setdefault(category(i["key"]), dict(cues=0))
        c["cues"] += 1
    for c, en in energy.items():
        cats[c]["energy_share"] = round(sum(en) / tot_all, 3)
        cats[c]["per_s"] = round(cats[c]["cues"] / duration, 2)
    pl = list(poly)
    sounding = [p for p in pl if p > 0]
    sbr = [r["sbr_db"] for r in read]
    return dict(
        label=label, rec=os.path.basename(os.path.normpath(rec)), timeline=timeline, duck=duck, duration_s=round(duration, 1), cues=len(items),
        cues_per_s=round(len(items) / duration, 2),
        polyphony=dict(mean=round(sum(pl) / len(pl), 2), mean_while_sounding=round(sum(sounding) / max(1, len(sounding)), 2),
                       p95=pct(pl, 0.95), max=max(pl)),
        level=dict(peak_dbfs=round(20 * math.log10(max(peak, 1e-9)), 1), share_over_minus1_dbfs=round(over1 / n, 5),
                   share_over_0_dbfs=round(over0 / n, 5), rms400_median_dbfs=round(pct(active, 0.5), 1),
                   rms400_p95_dbfs=round(pct(active, 0.95), 1), note="mono mix, 24 kHz; RMS without K-weighting (not LUFS)"),
        categories=dict(sorted(cats.items(), key=lambda kv: -kv[1].get("energy_share", 0))),
        readability=dict(headline_cues=len(read), median_sbr_db=round(pct(sbr, 0.5), 1),
                         masked_below_0db=sum(1 for x in sbr if x < 0), below_6db=sum(1 for x in sbr if x < 6),
                         cues=read),
        keys=dict(sorted(rep.items(), key=lambda kv: -kv[1]["cues"])),
    )


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    label = argv[argv.index("--label") + 1] if "--label" in argv else os.path.basename(argv[0])
    dur = float(argv[argv.index("--duration") + 1]) if "--duration" in argv else None
    tl = argv[argv.index("--timeline") + 1] if "--timeline" in argv else "sfx_timeline.json"
    dk = argv[argv.index("--duck") + 1] if "--duck" in argv else None
    r = audit(argv[0], label, dur, tl, dk)
    os.makedirs(os.path.dirname(os.path.abspath(argv[1])), exist_ok=True)
    json.dump(r, open(argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    rd = r["readability"]
    print(f"{label}: {r['duration_s']} s, {r['cues']} cues ({r['cues_per_s']}/s), polyphony mean {r['polyphony']['mean']} "
          f"p95 {r['polyphony']['p95']} max {r['polyphony']['max']}; peak {r['level']['peak_dbfs']} dBFS, "
          f">-1 dBFS {r['level']['share_over_minus1_dbfs']:.3%}, >0 dBFS {r['level']['share_over_0_dbfs']:.3%}; "
          f"RMS median {r['level']['rms400_median_dbfs']} dBFS; headline cues {rd['headline_cues']}: median SBR "
          f"{rd['median_sbr_db']} dB, masked {rd['masked_below_0db']}, <6 dB {rd['below_6db']}")
    for c, v in r["categories"].items():
        print(f"  {c:18s} cues {v['cues']:5d} ({v.get('per_s', 0)}/s) energy {v.get('energy_share', 0):.1%}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

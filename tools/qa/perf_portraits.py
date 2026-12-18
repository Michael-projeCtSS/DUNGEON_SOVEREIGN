"""Run python tools/qa/perf_portraits.py PATH_TO_portrait_frames.csv.

Stage perf_portraits.cs under DungeonSovereign/Tests/PlayMode in a QA copy,
run MeasurePortraitFrames explicitly in an empty graphics-enabled Unity editor.
CSV path and machine context are logged. Measures whole Editor frame intervals,
not GPU time or incremental HUD cost. Preserve CSV and Editor log together.
"""
import csv
import json
import math
import sys


def analyze(rows):
    results = {}
    for count in (5, 20, 40):
        times = []
        last_seen = [-1] * count
        full = None
        for frame in range(600):
            row = next(rows, None)
            if not row:
                raise ValueError(f"missing sample {count}/{frame}")
            n, index, scheduled, rendered, mask, aa = (
                int(row[k]) for k in ("count", "frame", "scheduled", "rendered", "mask", "msaa4"))
            ms = float(row["ms"])
            if (n, index) != (count, frame) or not math.isfinite(ms) or ms <= 0:
                raise ValueError(f"invalid sample {count}/{frame}")
            if not (0 < mask < 1 << n and mask & 1 and
                    mask.bit_count() == rendered == scheduled <= 8):
                raise ValueError(f"render budget or High priority {count}/{frame}")
            if not 0 <= aa <= n or full not in (None, aa) or (n == 5 and aa != n):
                raise ValueError(f"invalid MSAA {count}/{frame}")
            full = aa
            for i in range(count):
                if mask & (1 << i):
                    last_seen[i] = frame
            if frame - min(last_seen) >= 24:
                raise ValueError(f"starvation {count}/{frame}")
            times.append(ms)
        times.sort()
        results[count] = dict(samples=len(times), msaa4=full, max_ms=times[-1],
                              **{f"p{p}_ms": times[math.ceil(p * len(times) / 100) - 1]
                                 for p in (50, 95, 99)})
    if next(rows, None) is not None:
        raise ValueError("unexpected extra samples")
    return results


if __name__ == "__main__":
    with open(sys.argv[1], encoding="utf-8-sig", newline="") as stream:
        print(json.dumps(analyze(csv.DictReader(stream)), indent=2))

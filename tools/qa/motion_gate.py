"""Offline U09AnimMatrix gate. Pass one capture root or explicit metrics.json files.
Exit 0 = sampled checks passed, 1 = threshold exceeded, 2 = incomplete evidence.
Capsule overlaps are review hints only. Four poses cannot establish foot sliding,
transition continuity, timing of gameplay events, or artistic acceptance.
"""
import argparse
import json
import math
import re
from pathlib import Path

STATES = dict(idle="Locomotion", walk="Locomotion", run="Locomotion",
              attack="Attack", cast="Cast", hit="Hit", death="Death")
EXPECTED = {(cat, t) for cat in STATES for t in (0.15, 0.4, 0.6, 0.85)}


def number(row, field):
    value = row[field]
    if type(value) not in (int, float) or not math.isfinite(value):
        raise ValueError(f"{field} missing or non-finite")
    return value


def audit(actor, floor_limit=0.05):
    frames = actor["frames"]
    errors, failures, review = [], [], []
    seen, clips = set(), {}
    meshes = actor["bodyMeshes"]
    if not actor["tag"] or not meshes or not actor["controller"]:
        raise ValueError("missing actor, body or controller")
    uncovered = [m for m in meshes if not re.search(r"\bedges3mm [1-9]\d*\b", m)]
    if len(uncovered) == len(meshes):
        errors.append("stretch NOT RUN: no edges >= 3 mm")
    held = []
    for frame in frames:
        cat, t = frame["cat"], number(frame, "t")
        key = (cat, t)
        label = f"{cat}@{t:.2f}"
        if key in seen or key not in EXPECTED:
            errors.append(f"{label} duplicate or unexpected")
        seen.add(key)
        clip = (frame["clip"], number(frame, "clipLen"))
        if (not clip[0] or clip[1] <= 0 or clips.setdefault(cat, clip) != clip
                or frame["state"] != STATES.get(cat)
                or abs(number(frame, "tRead") - t) > 0.001):
            errors.append(f"{label} state, clip or time mismatch")
        if len(frame["items"]) != len(actor["itemsFound"]):
            errors.append(f"{label} missing or extra item")
        for item in frame["items"]:
            name = item["name"]
            if number(item, "vertCount") <= 0:
                errors.append(f"{label} {name} no vertices")
            if item["hand"]:
                grip = number(item, "gripDist")
                if grip < 0:
                    errors.append(f"{label} {name} grip NOT RUN")
                else:
                    held.append(grip)
                    if grip > 0.05:  # U09AnimMatrix.inHand
                        failures.append(f"{label} {name} grip {grip} m")
            depth = number(item, "penMaxDepth")
            if depth > 0.005:
                review.append(f"{label} {name} {item['penSeg']} {depth} m")
        floor = number(frame, "floorMinY")
        if floor < -floor_limit:
            failures.append(f"{label} floor {floor} m")
        if not 0 <= number(frame, "stretchBadPct") <= 100:
            errors.append(f"{label} invalid stretch")
    if EXPECTED - seen:
        errors.append(f"missing {sorted(EXPECTED - seen)}")
    extrema = {}
    for field, choose in (("floorMinY", min), ("shinGap", min), ("thighGap", min),
                          ("armTorso", max), ("stretchBadPct", max)):
        if not frames or (field == "stretchBadPct" and len(uncovered) == len(meshes)):
            extrema[field] = "NOT RUN"
            continue
        worst = choose(frames, key=lambda row: number(row, field))
        extrema[field] = dict(value=worst[field], image=worst["img"], clip=worst["clip"])
    return dict(tag=actor["tag"], frames=len(frames), errors=errors,
                failures=failures, capsule_review=review, extrema=extrema,
                grip_max_m=max(held, default="NOT RUN"), stretch_excluded=uncovered,
                stretch_meshes_measured=len(meshes) - len(uncovered), stretch_meshes_total=len(meshes))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("inputs", nargs="+", type=Path)
    parser.add_argument("--floor-limit-m", type=float, default=0.05,
                        help="Provisional allowed depth below world Y=0, metres")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    if not math.isfinite(args.floor_limit_m) or args.floor_limit_m < 0:
        parser.error("floor limit must be finite and nonnegative")
    results = []
    for path in args.inputs:
        paths = sorted(path.rglob("metrics.json")) if path.is_dir() else [path]
        if not paths:
            parser.error(f"{path}: no metrics.json")
        for source in paths:
            try:
                result = audit(json.loads(source.read_text(encoding="utf-8-sig")), args.floor_limit_m)
            except (OSError, ValueError, TypeError, KeyError) as error:
                result = dict(tag=source.parent.name, errors=[str(error)], failures=[])
            results.append(result)
    code = 2 if any(r["errors"] for r in results) else int(any(r["failures"] for r in results))
    report = dict(status=["PASS", "FAILED", "INCOMPLETE"][code],
                  floor_limit_m=args.floor_limit_m, grip_limit_m=0.05, actors=results)
    data = json.dumps(report, indent=2, allow_nan=False)
    if args.output:
        args.output.write_text(data + "\n", encoding="utf-8")
    else:
        print(data)
    return code


if __name__ == "__main__":
    raise SystemExit(main())

"""Cooperative single-machine task claims. No engine/Git modifications."""
import argparse
import contextlib
import datetime as dt
import json
import os
from pathlib import Path, PurePosixPath
import re
import sys
import tempfile

def now():
    return dt.datetime.now(dt.timezone.utc).isoformat()

def normalize(path):
    p = path.replace("\\", "/").strip().rstrip("/")
    if not p or p.startswith("/") or re.match(r"^[A-Za-z]:", p) or any(x in p for x in "*?[]:"):
        raise ValueError(f"Use literal repo-relative path: {path}")
    if any(x in ("", ".", "..") for x in p.split("/")):
        raise ValueError(f"Invalid path: {path}")
    return str(PurePosixPath(p)).casefold()

def overlap(a, b):
    return a == b or a.startswith(b + "/") or b.startswith(a + "/")

def read(path):
    if not path.exists():
        return {"schema": 1, "claims": [], "history": []}
    obj = json.loads(path.read_text(encoding="utf-8"))
    if obj.get("schema") != 1 or not isinstance(obj.get("claims"), list) or not isinstance(obj.get("history"), list):
        raise ValueError("Invalid registry; no automatic recovery")
    return obj

@contextlib.contextmanager
def mutex(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    lock = path.with_name(path.name + ".mutex")
    try:
        fd = os.open(lock, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    except FileExistsError:
        raise ValueError("Registry busy or interrupted. Inspect mutex; no automatic deletion.")
    try:
        with os.fdopen(fd, "w") as f:
            f.write(json.dumps({"pid": os.getpid(), "utc": now()}))
        yield
    finally:
        lock.unlink()

def write(path, obj):
    fd, filename = tempfile.mkstemp(prefix="claims-", suffix=".tmp", dir=path.parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as f:
            json.dump(obj, f, ensure_ascii=False, indent=2)
            f.flush()
            os.fsync(f.fileno())
        os.replace(filename, path)
    finally:
        if os.path.exists(filename):
            os.unlink(filename)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--registry", required=True, type=Path)
    parser.add_argument("--roadmap", type=Path, default=Path(__file__).resolve().parents[1]/"02_Roadmap"/"roadmap.json")
    sub = parser.add_subparsers(dest="action", required=True)
    sub.add_parser("list")
    c = sub.add_parser("claim")
    c.add_argument("--agent", choices=["claude", "codex", "cursor"], required=True)
    c.add_argument("--session", required=True)
    c.add_argument("--mode", choices=["PREMIUM"], required=True)
    c.add_argument("--model", required=True)
    c.add_argument("--node", required=True)
    c.add_argument("--base", required=True)
    c.add_argument("--branch", required=True)
    c.add_argument("--path", action="append", required=True)
    c.add_argument("--cf-transfer-ref")
    z = sub.add_parser("release")
    z.add_argument("--agent", choices=["claude", "codex", "cursor"], required=True)
    z.add_argument("--session", required=True)
    z.add_argument("--node", required=True)
    z.add_argument("--handoff-ref", required=True)
    a = parser.parse_args()
    path = a.registry.resolve()
    if a.action == "list":
        print(json.dumps(read(path), ensure_ascii=False, indent=2))
        return
    with mutex(path):
        data = read(path)
        if a.action == "claim":
            if "grok" in a.model.casefold():
                raise ValueError("Grok is audit-only")
            if not re.fullmatch(r"[a-fA-F0-9]{7,64}", a.base):
                raise ValueError("Provide real Git commit hash")
            nodes = {n["id"]: n for n in json.loads(a.roadmap.read_text(encoding="utf-8"))["nodes"]}
            n = nodes.get(a.node)
            if not n or n["owner"] in ("GD", "QA") or a.agent not in n["eligible_executors"]:
                raise ValueError("Agent is not eligible for a write claim on this node")
            if n["owner"] == "COD" and a.agent == "cursor" and not (a.cf_transfer_ref or "").strip():
                raise ValueError("Cursor CF work requires explicit Codex handoff reference")
            paths = sorted(set(normalize(x) for x in a.path))
            for old in data["claims"]:
                if old["node"] == a.node:
                    raise ValueError(f"Node already reserved: {old['agent']} / {old['session']}")
                if any(overlap(x, y) for x in paths for y in old["paths"]):
                    raise ValueError(f"Path overlap with {old['node']} ({old['agent']})")
            item = {"node": a.node, "agent": a.agent, "session": a.session, "model": a.model,
                    "mode": a.mode, "base": a.base, "branch": a.branch, "paths": paths,
                    "cf_transfer_ref": a.cf_transfer_ref, "claimed_utc": now()}
            data["claims"].append(item)
            data["history"].append({"action":"claim", **item})
        else:
            matches = [x for x in data["claims"] if x["node"] == a.node and x["agent"] == a.agent and x["session"] == a.session]
            if len(matches) != 1:
                raise ValueError("No matching claim owned by this session; no release")
            item = matches[0]
            data["claims"].remove(item)
            data["history"].append({"action":"release", **item, "handoff_ref":a.handoff_ref, "released_utc":now()})
        write(path,data)
        print(json.dumps(item, ensure_ascii=False, indent=2))

if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, KeyError) as exc:
        print(f"BLOCKED: {exc}", file=sys.stderr)
        sys.exit(1)

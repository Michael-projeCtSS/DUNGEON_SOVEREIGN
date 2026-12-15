"""Dungeon Sovereign production graph: the living roadmap for Claude, Codex and the owner.

Source of truth in docs/production/:
  roadmap.json   definition (nodes, owners, dependencies, deliverable, acceptance gate)
  state.json     execution state per node (status, checkpoints, commits, evidence, blockers)
  decisions.json owner decisions tied to nodes
  issues.json    open problems P0-P3 tied to nodes
Generated: Production_Graph.html (interactive) and STATUS.md (short text for agents).

Minimal-context commands (read-only unless noted):
  python tools/production/graph.py check                 validate: unknown deps, cycles, orphans, statuses
  python tools/production/graph.py ready [--owner CLA]   dependency-ready nodes not yet done
  python tools/production/graph.py blocked [--owner CLA] nodes waiting on deps (and which) or with blockers
  python tools/production/graph.py show UI-01            one node: definition + state + deps + unlocks
  python tools/production/graph.py mine --agent claude   active/partial nodes of an agent
  python tools/production/graph.py unlocks UI-01         what becomes ready once UI-01 is satisfied
  python tools/production/graph.py set UI-01 TECH_PASS --cp U09-CP030 --commit abc123 --note "..."   (writes)
  python tools/production/graph.py evidence UI-01 path [path...]                                   (writes)
  python tools/production/graph.py block UI-03 "reason" / unblock UI-03                            (writes)
  python tools/production/graph.py add '{"id":"X-01","phase":2,"owner":"CLA","deps":["UI-01"],"title":"..","deliverable":"..","acceptance":".."}'  (writes)
  python tools/production/graph.py render                generate Production_Graph.html + STATUS.md (writes)

Rules: node IDs are independent of checkpoint IDs; ACCEPT_ART only with an owner decision reference
(--decision); a dependency is satisfied by TECH_PASS / ART_REVIEW / ACCEPT_ART / BASELINE_REPORTED or by a
PARTIAL node explicitly marked contract_ready.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DIR = ROOT / "docs" / "production"
TEMPLATE = Path(__file__).with_name("graph_template.html")
AGENT_OWNER = {"claude": "CLA", "codex": "COD", "qa": "QA", "savitar": "QA", "gd": "GD", "cursor": "SUP", "grok": "SUP"}
DONE = {"TECH_PASS", "ART_REVIEW", "ACCEPT_ART", "BASELINE_REPORTED"}


def load(name):
    return json.loads((DIR / name).read_text(encoding="utf-8"))


def save(name, data):
    (DIR / name).write_text(json.dumps(data, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")


class Graph:
    def __init__(self):
        self.road = load("roadmap.json")
        self.state = load("state.json")
        self.decisions = load("decisions.json")["decisions"]
        self.issues = load("issues.json")["issues"]
        self.nodes = {n["id"]: n for n in self.road["nodes"]}
        self.children = {k: [] for k in self.nodes}
        for n in self.road["nodes"]:
            for d in n["deps"]:
                if d in self.children:
                    self.children[d].append(n["id"])

    def st(self, nid):
        return self.state["nodes"].setdefault(nid, {"status": "PLANNED", "checkpoints": [], "commits": [], "evidence": [], "blockers": []})

    def satisfied(self, nid):
        s = self.st(nid)
        return s["status"] in DONE or (s["status"] == "PARTIAL" and s.get("contract_ready"))

    def missing(self, nid):
        return [d for d in self.nodes[nid]["deps"] if not self.satisfied(d)]

    def is_ready(self, nid):
        s = self.st(nid)
        return not self.satisfied(nid) and s["status"] not in ("DEFERRED",) and not s.get("blockers") and not self.missing(nid)

    def cycles(self):
        color, out, stack = {}, [], []

        def visit(u):
            color[u] = 1
            stack.append(u)
            for v in self.nodes[u]["deps"]:
                if v not in self.nodes:
                    continue
                if color.get(v) == 1:
                    out.append(stack[stack.index(v):] + [v])
                elif not color.get(v):
                    visit(v)
            stack.pop()
            color[u] = 2

        sys.setrecursionlimit(10000)
        for k in self.nodes:
            if not color.get(k):
                visit(k)
        return out

    def check(self):
        errors, warns = [], []
        statuses = set(self.road["statuses"])
        for nid, n in self.nodes.items():
            for d in n["deps"]:
                if d not in self.nodes:
                    errors.append(f"{nid}: unknown dependency {d}")
            if n["owner"] not in self.road["owners"]:
                errors.append(f"{nid}: unknown owner {n['owner']}")
            s = self.st(nid)
            if s["status"] not in statuses:
                errors.append(f"{nid}: unknown status {s['status']}")
            if s["status"] == "ACCEPT_ART" and not s.get("decision"):
                errors.append(f"{nid}: ACCEPT_ART without owner decision reference")
            if s["status"] in DONE - {"BASELINE_REPORTED"} and not (s.get("evidence") or s.get("commits")):
                warns.append(f"{nid}: {s['status']} without evidence or commit")
            if s["status"] in DONE and self.missing(nid):
                warns.append(f"{nid}: {s['status']} while deps unmet {self.missing(nid)}")
        for k in self.state["nodes"]:
            if k not in self.nodes:
                errors.append(f"state: node {k} not in roadmap")
        for c in self.cycles():
            errors.append("cycle: " + " -> ".join(c))
        roots = [k for k, n in self.nodes.items() if not n["deps"]]
        reach, todo = set(roots), list(roots)
        while todo:
            u = todo.pop()
            for v in self.children[u]:
                if v not in reach:
                    reach.add(v)
                    todo.append(v)
        for k in self.nodes:
            if k not in reach:
                errors.append(f"{k}: orphan (not reachable from a root)")
        leaves = [k for k in self.nodes if not self.children[k]]
        for d in self.decisions:
            for nn in d.get("nodes", []):
                if nn not in self.nodes:
                    errors.append(f"decision {d['id']}: unknown node {nn}")
        for i in self.issues:
            if i.get("node") not in self.nodes:
                errors.append(f"issue {i['id']}: unknown node {i.get('node')}")
        return errors, warns, roots, leaves

    def line(self, nid):
        n, s = self.nodes[nid], self.st(nid)
        cp = ",".join(s.get("checkpoints", [])[-2:])
        return f"{nid:9} {n['owner']:3} {s['status']:17} {n['title']}" + (f"  [{cp}]" if cp else "")


def now():
    return dt.date.today().isoformat()


def cmd_render(g: Graph):
    nodes = []
    for nid, n in g.nodes.items():
        s = dict(g.st(nid))
        s["ready"] = g.is_ready(nid)
        s["missing"] = g.missing(nid)
        s["decisions"] = [d for d in g.decisions if nid in d.get("nodes", [])]
        s["issues"] = [i for i in g.issues if i.get("node") == nid and i.get("status") != "CLOSED"]
        nodes.append({**n, "state": s})
    data = {k: v for k, v in g.road.items() if k != "nodes"}
    data["nodes"] = nodes
    data["generated"] = now()
    html = TEMPLATE.read_text(encoding="utf-8").replace("__DATA__", json.dumps(data, ensure_ascii=False).replace("</", "<\\/"))
    (DIR / "Production_Graph.html").write_text(html, encoding="utf-8", newline="\n")
    counts = {}
    for nid in g.nodes:
        counts[g.st(nid)["status"]] = counts.get(g.st(nid)["status"], 0) + 1
    out = [f"# Production graph · stan {now()}", "",
           "Generowane przez `python tools/production/graph.py render`. Nie edytuj ręcznie; zmieniaj state.json poleceniami CLI.", "",
           "Statusy: " + " · ".join(f"{k} {v}" for k, v in sorted(counts.items())), ""]
    for title, pick in [("Aktywne / częściowe", lambda k: g.st(k)["status"] in ("ACTIVE", "PARTIAL", "BLOCKED")),
                        ("Gotowe do realizacji", g.is_ready),
                        ("Zaliczone (TECH_PASS / ART_REVIEW / ACCEPT_ART)", lambda k: g.st(k)["status"] in ("TECH_PASS", "ART_REVIEW", "ACCEPT_ART"))]:
        out.append(f"## {title}")
        rows = [g.line(k) for k in g.nodes if pick(k)]
        out += ["```", *rows, "```"] if rows else ["—"]
        out.append("")
    out.append("## Otwarte decyzje właściciela")
    out += [f"- {d['id']} [{', '.join(d['nodes'])}] {d['text']}" for d in g.decisions if d["status"] == "OPEN"] or ["—"]
    out.append("")
    out.append("## Otwarte problemy")
    out += [f"- {i['id']} {i['sev']} [{i['node']}] {i['text']}" for i in g.issues if i["status"] != "CLOSED"] or ["—"]
    (DIR / "STATUS.md").write_text("\n".join(out) + "\n", encoding="utf-8", newline="\n")
    print(f"rendered {DIR / 'Production_Graph.html'} and STATUS.md")


def main(argv=None):
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = p.add_subparsers(dest="cmd", required=True)
    sub.add_parser("check")
    for name in ("ready", "blocked"):
        q = sub.add_parser(name)
        q.add_argument("--owner")
    q = sub.add_parser("mine"); q.add_argument("--agent", required=True)
    q = sub.add_parser("show"); q.add_argument("id")
    q = sub.add_parser("unlocks"); q.add_argument("id")
    q = sub.add_parser("set"); q.add_argument("id"); q.add_argument("status")
    q.add_argument("--cp"); q.add_argument("--commit"); q.add_argument("--note"); q.add_argument("--decision"); q.add_argument("--assignee")
    q.add_argument("--contract-ready", action="store_true")
    q = sub.add_parser("evidence"); q.add_argument("id"); q.add_argument("paths", nargs="+")
    q = sub.add_parser("block"); q.add_argument("id"); q.add_argument("reason")
    q = sub.add_parser("unblock"); q.add_argument("id")
    q = sub.add_parser("add"); q.add_argument("json")
    sub.add_parser("render")
    a = p.parse_args(argv)
    g = Graph()

    if a.cmd == "check":
        errors, warns, roots, leaves = g.check()
        for w in warns:
            print("WARN ", w)
        for e in errors:
            print("ERROR", e)
        n_edges = sum(len(n["deps"]) for n in g.nodes.values())
        print(f"GRAPH {len(g.nodes)} nodes, {n_edges} deps, roots {roots}, {len(leaves)} leaves: {len(errors)} ERROR, {len(warns)} WARN")
        return 1 if errors else 0
    if a.cmd in ("ready", "blocked"):
        for k in g.nodes:
            if a.owner and g.nodes[k]["owner"] != a.owner:
                continue
            s = g.st(k)
            if a.cmd == "ready" and g.is_ready(k):
                print(g.line(k))
            if a.cmd == "blocked" and not g.satisfied(k) and (g.missing(k) or s.get("blockers")):
                why = (f"deps: {', '.join(g.missing(k))}" if g.missing(k) else "") + (f" blockers: {'; '.join(b['reason'] for b in s['blockers'])}" if s.get("blockers") else "")
                print(f"{k:9} {g.nodes[k]['owner']:3} {s['status']:10} {why}")
        return 0
    if a.cmd == "mine":
        own = AGENT_OWNER.get(a.agent.lower(), a.agent)
        for k in g.nodes:
            s = g.st(k)
            if (g.nodes[k]["owner"] == own or s.get("assignee") == a.agent.lower()) and s["status"] in ("ACTIVE", "PARTIAL", "BLOCKED", "READY"):
                print(g.line(k))
        return 0
    if a.cmd in ("show", "unlocks", "set", "evidence", "block", "unblock") and a.id not in g.nodes:
        print(f"unknown node {a.id}")
        return 2
    if a.cmd == "show":
        n, s = g.nodes[a.id], g.st(a.id)
        print(json.dumps({**n, "state": s, "missing_deps": g.missing(a.id), "ready": g.is_ready(a.id), "unlocks": g.children[a.id],
                          "decisions": [d for d in g.decisions if a.id in d.get("nodes", [])],
                          "issues": [i for i in g.issues if i.get("node") == a.id]}, ensure_ascii=False, indent=1))
        return 0
    if a.cmd == "unlocks":
        for c in g.children[a.id]:
            rest = [d for d in g.nodes[c]["deps"] if d != a.id and not g.satisfied(d)]
            print(f"{c:9} {'READY once ' + a.id + ' is satisfied' if not rest else 'still waits for ' + ', '.join(rest)}")
        return 0
    if a.cmd == "set":
        if a.status not in g.road["statuses"]:
            print(f"unknown status {a.status}; allowed {g.road['statuses']}")
            return 2
        if a.status == "ACCEPT_ART" and not a.decision:
            print("ACCEPT_ART is the owner's decision: pass --decision <owner decision id>")
            return 2
        before = {k for k in g.nodes if g.is_ready(k)}
        s = g.st(a.id)
        s["status"] = a.status
        if a.cp and a.cp not in s["checkpoints"]:
            s["checkpoints"].append(a.cp)
        if a.commit and a.commit not in s["commits"]:
            s["commits"].append(a.commit)
        if a.note:
            s["note"] = a.note
        if a.decision:
            s["decision"] = a.decision
        if a.assignee:
            s["assignee"] = a.assignee
        if a.contract_ready:
            s["contract_ready"] = True
        s["updated"] = now()
    elif a.cmd == "evidence":
        s = g.st(a.id)
        for path in a.paths:
            if not (ROOT / path).exists() and "://" not in path:
                print(f"WARN evidence path not found locally: {path}")
            if path not in s["evidence"]:
                s["evidence"].append(path)
        s["updated"] = now()
    elif a.cmd == "block":
        g.st(a.id).setdefault("blockers", []).append({"reason": a.reason, "date": now()})
    elif a.cmd == "unblock":
        g.st(a.id)["blockers"] = []
    elif a.cmd == "add":
        n = json.loads(a.json)
        need = {"id", "phase", "owner", "deps", "title", "deliverable", "acceptance"}
        if need - n.keys() or n["id"] in g.nodes:
            print(f"node needs {sorted(need)} and a new id")
            return 2
        n.setdefault("added", f"{now()} via graph.py add")
        road = load("roadmap.json")
        road["nodes"].append(n)
        save("roadmap.json", road)
        g = Graph()
        errors = [e for e in g.check()[0]]
        if errors:
            road["nodes"] = [x for x in road["nodes"] if x["id"] != n["id"]]
            save("roadmap.json", road)
            print("rejected:", *errors, sep="\n  ")
            return 1
        print(f"added {n['id']}")
        return 0
    if a.cmd == "render":
        cmd_render(g)
        return 0
    errors = g.check()[0]
    if errors:
        print("refused, graph would be invalid:", *errors, sep="\n  ")
        return 1
    g.state["updated"] = now()
    save("state.json", g.state)
    print(g.line(a.id))
    if a.cmd == "set":
        newly = [k for k in g.nodes if g.is_ready(k) and k not in before]
        if newly:
            print("newly ready:", ", ".join(newly))
    return 0


if __name__ == "__main__":
    sys.exit(main())

using System.Collections.Generic;
using System.Linq;

namespace DungeonSovereign.Architect
{
    public enum IssueSeverity { Error, Warning, Info }

    public sealed class ValidationIssue
    {
        public IssueSeverity severity;
        public string code;
        public string message;
        public string roomId, nodeId;
        public override string ToString() => $"[{severity}] {code}: {message}";
    }

    public sealed class ValidationReport
    {
        public readonly List<ValidationIssue> issues = new();
        [System.NonSerialized] public SynergyReport synergies;
        /// <summary>One possible order in which an expedition can complete the nodes.</summary>
        public readonly List<string> completionOrder = new();
        public readonly HashSet<string> reachableRooms = new();
        public int threatUsed, bossCount, miniBossCount;
        public bool CanOpen => issues.All(i => i.severity != IssueSeverity.Error);
        public IEnumerable<ValidationIssue> Errors => issues.Where(i => i.severity == IssueSeverity.Error);
        public bool Has(string code) => issues.Any(i => i.code == code);

        internal void Add(IssueSeverity s, string code, string msg, string room = null, string node = null) =>
            issues.Add(new ValidationIssue { severity = s, code = code, message = msg, roomId = room, nodeId = node });
    }

    /// <summary>
    /// Checks a player-designed dungeon before it opens. Physical connections (LayoutGeometry) are separate from logical
    /// conditions (node unlocks, passage locks, mechanisms). A fixpoint simulation of an expedition finds what can be
    /// completed; everything required that stays incomplete is explained: unreachable room, missing reference,
    /// dependency cycle, blocked passage, inaccessible puzzle target or no path to the end.
    /// Nothing here assumes a number of bosses or a room order.
    /// </summary>
    public static class ProgressionValidator
    {
        public static ValidationReport Validate(DungeonLayout layout, ArchitectCatalog cat, LayoutGeometry geo = null, SynergyReport syn = null)
        {
            geo ??= new LayoutGeometry(layout, cat);
            syn ??= SynergyEvaluator.Evaluate(layout, cat, geo);
            var rep = new ValidationReport { synergies = syn };
            var g = layout.progression;

            // ---- static checks
            foreach (var (a, b) in geo.overlaps) rep.Add(IssueSeverity.Error, "ROOM_OVERLAP", $"Pomieszczenia {Name(layout, a)} i {Name(layout, b)} nachodzą na siebie.", a);
            foreach (var r in layout.rooms.Where(r => cat.Room(r.templateId) == null)) rep.Add(IssueSeverity.Error, "UNKNOWN_TEMPLATE", $"Nieznany szablon „{r.templateId}”.", r.id);
            var entrances = geo.rooms.Values.Where(r => r.def.isEntrance).ToList();
            if (entrances.Count == 0) rep.Add(IssueSeverity.Error, "NO_ENTRANCE", "Loch nie ma wejścia.");
            var finals = g.nodes.Where(n => n.isFinal || n.kind == NodeKind.End).ToList();
            if (finals.Count == 0) rep.Add(IssueSeverity.Error, "NO_END", "Brak węzła końcowego (zakończenia wyprawy).");

            var nodeIds = new HashSet<string>(g.nodes.Select(n => n.id));
            var mechanisms = new HashSet<string>(g.nodes.SelectMany(n => n.activates));
            var placedIds = new HashSet<string>(layout.rooms.SelectMany(r => r.placements).Select(p => p.id));
            foreach (var n in g.nodes)
            {
                if (!geo.rooms.ContainsKey(n.roomId ?? "")) rep.Add(IssueSeverity.Error, "NODE_NO_ROOM", $"Węzeł „{Label(n)}” wskazuje nieistniejące pomieszczenie.", null, n.id);
                CheckRefs(rep, n.unlock, nodeIds, mechanisms, $"Warunek węzła „{Label(n)}”", n.id);
                foreach (var gid in n.groupIds) if (layout.Group(gid) == null) rep.Add(IssueSeverity.Error, "BAD_GROUP", $"Węzeł „{Label(n)}”: brak grupy {gid}.", n.roomId, n.id);
                foreach (var bid in n.bossIds) if (layout.Boss(bid) == null) rep.Add(IssueSeverity.Error, "BAD_BOSS", $"Węzeł „{Label(n)}”: brak bossa {bid}.", n.roomId, n.id);
                foreach (var m in n.activates)
                    if (!placedIds.Contains(m)) rep.Add(IssueSeverity.Error, "MECHANISM_MISSING", $"Węzeł „{Label(n)}” uruchamia mechanizm {m}, którego nie ma w żadnym pomieszczeniu.", n.roomId, n.id);
                if ((n.kind is NodeKind.Boss or NodeKind.MiniBoss) && n.bossIds.Count == 0) rep.Add(IssueSeverity.Warning, "BOSS_NODE_EMPTY", $"Starcie „{Label(n)}” nie ma przypisanego bossa.", n.roomId, n.id);
            }
            foreach (var l in g.locks)
            {
                CheckRefs(rep, l.condition, nodeIds, mechanisms, $"Blokada przejścia {Name(layout, l.roomA)}–{Name(layout, l.roomB)}", null);
                if (!geo.connections.Any(k => k.Joins(l.roomA, l.roomB)))
                    rep.Add(IssueSeverity.Warning, "LOCK_NO_PASSAGE", $"Blokada {Name(layout, l.roomA)}–{Name(layout, l.roomB)} nie leży na żadnym przejściu.", l.roomA);
            }
            foreach (var (room, door) in geo.unusedDoorways.Where(u => u.door.kind != DoorwayKind.Portal))
                rep.Add(IssueSeverity.Info, "FREE_DOORWAY", $"{Name(layout, room.Id)}: wolny punkt połączenia (zostanie zamurowany).", room.Id);

            // obstacles must not cut a room's passages from each other
            foreach (var r in geo.rooms.Values.Where(r => r.blockedCells.Count > 0))
            {
                var doors = geo.connections.Where(k => k.a == r || k.b == r).Select(k => k.a == r ? k.cellA : k.CellB).Distinct().ToList();
                for (int i = 1; i < doors.Count; i++)
                    if (!LayoutGeometry.InternalPath(r, doors[0], doors[i]))
                        rep.Add(IssueSeverity.Error, "PASSAGE_BLOCKED", $"{Name(layout, r.Id)}: przeszkody odcinają przejścia od siebie.", r.Id);
                foreach (var d in doors) if (r.blockedCells.Contains(d)) rep.Add(IssueSeverity.Error, "DOORWAY_BLOCKED", $"{Name(layout, r.Id)}: przeszkoda stoi w przejściu.", r.Id);
            }

            // content inside rooms and budgets
            CheckContent(layout, cat, geo, syn, rep);

            // ---- simulation
            var done = new HashSet<string>();
            var active = new HashSet<string>();
            var reach = rep.reachableRooms;
            foreach (var e in entrances) reach.Add(e.Id);
            bool Eval(Condition c) => c == null || c.kind switch
            {
                ConditionKind.Always => true,
                ConditionKind.Never => false,
                ConditionKind.NodeDone or ConditionKind.AllNodesDone => c.ids.All(done.Contains),
                ConditionKind.AnyNodeDone => c.ids.Any(done.Contains),
                ConditionKind.MechanismActive => c.ids.All(active.Contains),
                _ => false,
            };
            bool Passable(Connection k)
            {
                var l = g.locks.Where(x => k.Joins(x.roomA, x.roomB));
                return l.All(x => Eval(x.condition)) && k.a.def.heroAccessible && k.b.def.heroAccessible;
            }
            for (bool changed = true; changed;)
            {
                changed = false;
                foreach (var k in geo.connections)
                    if (Passable(k) && (reach.Contains(k.a.Id) ^ reach.Contains(k.b.Id))) { reach.Add(k.a.Id); reach.Add(k.b.Id); changed = true; }
                foreach (var n in g.nodes)
                {
                    if (done.Contains(n.id) || !reach.Contains(n.roomId ?? "") || !Eval(n.unlock)) continue;
                    done.Add(n.id); rep.completionOrder.Add(n.id); changed = true;
                    foreach (var m in n.activates) active.Add(m);
                }
            }

            // ---- explain what stays incomplete
            var unreachablePhysically = PhysicallyUnreachable(geo, entrances);
            var stuck = g.nodes.Where(n => !done.Contains(n.id)).ToList();
            var deps = new Dictionary<string, List<string>>();
            foreach (var n in stuck)
            {
                var d = new List<string>(Refs(n.unlock, g));
                if (n.roomId != null && !reach.Contains(n.roomId)) d.AddRange(LocksOnPath(geo, g, reach, n.roomId).SelectMany(l => Refs(l.condition, g)));
                deps[n.id] = d.Where(x => !done.Contains(x)).Distinct().ToList();
            }
            var inCycle = Cycles(deps);
            foreach (var n in stuck)
            {
                var sev = n.required ? IssueSeverity.Error : IssueSeverity.Warning;
                var what = n.required ? "Obowiązkowe" : "Opcjonalne";
                var room = geo.rooms.TryGetValue(n.roomId ?? "", out var rr) ? rr : null;
                if (room == null) continue;
                if (!room.def.heroAccessible) rep.Add(sev, "NODE_BACKSTAGE", $"{what} starcie „{Label(n)}” leży w zapleczu niedostępnym dla bohaterów.", n.roomId, n.id);
                else if (unreachablePhysically.Contains(n.roomId)) rep.Add(sev, "ROOM_UNREACHABLE", $"{what} „{Label(n)}”: pomieszczenie {Name(layout, n.roomId)} nie jest połączone z wejściem.", n.roomId, n.id);
                else if (inCycle.Contains(n.id)) rep.Add(sev, "PROGRESSION_CYCLE", $"{what} „{Label(n)}”: cykliczna blokada warunków ({string.Join(" → ", CycleOf(deps, n.id).Select(x => g.nodes.FirstOrDefault(y => y.id == x) is { } y ? Label(y) : x))}).", n.roomId, n.id);
                else rep.Add(sev, "NODE_BLOCKED", $"{what} „{Label(n)}” nie może zostać ukończone: {Blocker(n, deps, g, reach)}.", n.roomId, n.id);
            }
            foreach (var n in g.nodes.Where(n => n.kind == NodeKind.Puzzle || n.activates.Count > 0))
                foreach (var m in n.activates)
                {
                    var host = layout.rooms.FirstOrDefault(r => r.placements.Any(p => p.id == m));
                    if (host != null && !reach.Contains(host.id) && geo.rooms.TryGetValue(host.id, out var hr) && hr.def.heroAccessible)
                        rep.Add(IssueSeverity.Error, "PUZZLE_TARGET_UNREACHABLE", $"Cel zagadki {m} w {Name(layout, host.id)} jest poza zasięgiem drużyny.", host.id, n.id);
                }
            if (finals.Count > 0 && !finals.Any(f => done.Contains(f.id)))
                rep.Add(IssueSeverity.Error, "NO_COMPLETION_PATH", "Nie istnieje droga ukończenia lochu: węzeł końcowy jest nieosiągalny.");
            foreach (var r in geo.rooms.Values.Where(r => r.def.heroAccessible && !reach.Contains(r.Id) && !unreachablePhysically.Contains(r.Id) && !g.nodes.Any(n => n.roomId == r.Id)))
                rep.Add(IssueSeverity.Info, "ROOM_LOCKED", $"{Name(layout, r.Id)} pozostaje zamknięte dla drużyny (warunki przejść).", r.Id);
            foreach (var id in unreachablePhysically.Where(id => geo.rooms[id].def.heroAccessible && !g.nodes.Any(n => n.roomId == id)))
                rep.Add(IssueSeverity.Warning, "ROOM_ISOLATED", $"{Name(layout, id)} nie jest połączone z wejściem.", id);
            return rep;
        }

        static void CheckContent(DungeonLayout layout, ArchitectCatalog cat, LayoutGeometry geo, SynergyReport syn, ValidationReport rep)
        {
            int threat = syn.threatFromSynergies;
            foreach (var r in geo.rooms.Values)
            {
                threat += r.def.threat;
                int traps = 0, decor = 0;
                foreach (var p in r.inst.placements)
                {
                    var d = cat.Placeable(p.defId);
                    if (d == null) { rep.Add(IssueSeverity.Error, "UNKNOWN_PLACEABLE", $"{Name(layout, r.Id)}: nieznany obiekt {p.defId}.", r.Id); continue; }
                    var cell = r.CellOfLocal(p.local);
                    if (!r.cells.TryGetValue(cell, out var k) || k == CellKind.Chasm) rep.Add(IssueSeverity.Error, "PLACEMENT_OUTSIDE", $"{Name(layout, r.Id)}: {d.displayName} stoi poza podłogą.", r.Id);
                    if (!string.IsNullOrEmpty(d.requiresUnlock) && !syn.effects.Has(d.requiresUnlock, r.Id)) rep.Add(IssueSeverity.Error, "PLACEABLE_LOCKED", $"{Name(layout, r.Id)}: {d.displayName} wymaga {d.requiresUnlock}.", r.Id);
                    if (d.kind == PlaceableKind.Trap) traps++; else if (d.kind == PlaceableKind.Decoration) decor++;
                    threat += d.threat;
                }
                int trapSlots = r.trapSlots + (int)syn.effects.Amount($"{EffectKind.TrapSlots}:{r.def.roomType}", r.Id);
                if (traps > trapSlots) rep.Add(IssueSeverity.Error, "TRAP_SLOTS", $"{Name(layout, r.Id)}: {traps} pułapek przy limicie {trapSlots}.", r.Id);
                if (decor > r.decorSlots) rep.Add(IssueSeverity.Warning, "DECOR_SLOTS", $"{Name(layout, r.Id)}: {decor} dekoracji przy limicie {r.decorSlots}.", r.Id);
                int units = layout.groups.Where(gr => gr.roomId == r.Id).Sum(gr => gr.members.Count);
                int unitSlots = r.unitSlots + (int)syn.effects.Amount($"{EffectKind.UnitSlots}:{r.def.roomType}", r.Id);
                if (units > unitSlots) rep.Add(IssueSeverity.Error, "UNIT_SLOTS", $"{Name(layout, r.Id)}: {units} jednostek przy limicie {unitSlots}.", r.Id);
            }
            foreach (var gr in layout.groups)
            {
                if (!geo.rooms.ContainsKey(gr.roomId ?? "")) { rep.Add(IssueSeverity.Error, "GROUP_NO_ROOM", $"Grupa {gr.label ?? gr.id} nie stoi w pomieszczeniu."); continue; }
                foreach (var m in gr.members)
                {
                    var u = cat.Unit(m.unitId);
                    if (u == null) { rep.Add(IssueSeverity.Error, "UNKNOWN_UNIT", $"Grupa {gr.label ?? gr.id}: nieznana jednostka {m.unitId}.", gr.roomId); continue; }
                    threat += u.threat * m.level;
                    if (!string.IsNullOrEmpty(u.requiresUnlock) && !syn.effects.Has(u.requiresUnlock, gr.roomId))
                        rep.Add(IssueSeverity.Error, "UNIT_LOCKED", $"{u.displayName} w {Name(layout, gr.roomId)} wymaga {u.requiresUnlock} (synergia, specjalizacja lub rozbudowa).", gr.roomId);
                }
            }
            foreach (var b in layout.bosses)
            {
                var d = cat.Boss(b.bossId);
                if (d == null) { rep.Add(IssueSeverity.Error, "UNKNOWN_BOSS", $"Nieznany boss {b.bossId}."); continue; }
                if (!geo.rooms.ContainsKey(b.roomId ?? "")) rep.Add(IssueSeverity.Error, "BOSS_NO_ROOM", $"{d.displayName} nie stoi w pomieszczeniu.");
                threat += d.threat;
                int budget = 0;
                foreach (var a in b.abilities)
                {
                    var ad = cat.Ability(a);
                    if (ad == null) { rep.Add(IssueSeverity.Error, "UNKNOWN_ABILITY", $"{d.displayName}: nieznana zdolność {a}."); continue; }
                    budget += ad.budget;
                    if (!string.IsNullOrEmpty(ad.requiresUnlock) && !syn.effects.Has(ad.requiresUnlock, b.roomId))
                        rep.Add(IssueSeverity.Error, "ABILITY_LOCKED", $"{d.displayName}: {ad.displayName} wymaga {ad.requiresUnlock}.", b.roomId);
                }
                if (budget > d.mechanicBudget) rep.Add(IssueSeverity.Error, "MECHANIC_BUDGET", $"{d.displayName}: mechaniki {budget} pkt przy budżecie {d.mechanicBudget}.", b.roomId);
            }
            rep.threatUsed = threat;
            if (threat > layout.threatBudget) rep.Add(IssueSeverity.Error, "THREAT_BUDGET", $"Zagrożenie {threat} przekracza budżet lochu {layout.threatBudget}.");
            rep.bossCount = layout.progression.nodes.Count(n => n.kind == NodeKind.Boss);
            rep.miniBossCount = layout.progression.nodes.Count(n => n.kind == NodeKind.MiniBoss);
            rep.Add(IssueSeverity.Info, "SUMMARY", $"Bossowie: {rep.bossCount}, minibossowie: {rep.miniBossCount}, zagrożenie {threat}/{layout.threatBudget}.");
        }

        static void CheckRefs(ValidationReport rep, Condition c, HashSet<string> nodes, HashSet<string> mech, string what, string nodeId)
        {
            if (c == null) return;
            foreach (var id in c.ids)
            {
                bool ok = c.kind == ConditionKind.MechanismActive ? mech.Contains(id) : nodes.Contains(id);
                if (!ok) rep.Add(IssueSeverity.Error, "INVALID_DEPENDENCY", $"{what}: odwołanie do nieistniejącego {(c.kind == ConditionKind.MechanismActive ? "mechanizmu" : "węzła")} {id}.", null, nodeId);
                if (c.kind != ConditionKind.MechanismActive && id == nodeId) rep.Add(IssueSeverity.Error, "SELF_DEPENDENCY", $"{what}: węzeł zależy sam od siebie.", null, nodeId);
            }
            if (c.kind == ConditionKind.Never) rep.Add(IssueSeverity.Warning, "NEVER", $"{what}: warunek nigdy niespełniony.", null, nodeId);
        }

        /// <summary>Node ids a condition waits for (mechanisms resolve to the nodes that activate them).</summary>
        static IEnumerable<string> Refs(Condition c, ProgressionGraph g)
        {
            if (c == null) yield break;
            foreach (var id in c.ids)
                if (c.kind == ConditionKind.MechanismActive) { foreach (var n in g.nodes.Where(n => n.activates.Contains(id))) yield return n.id; }
                else yield return id;
        }

        static HashSet<string> PhysicallyUnreachable(LayoutGeometry geo, List<ResolvedRoom> entrances)
        {
            var seen = new HashSet<ResolvedRoom>(entrances); var q = new Queue<ResolvedRoom>(entrances);
            while (q.Count > 0) foreach (var n in geo.Neighbours(q.Dequeue())) if (seen.Add(n)) q.Enqueue(n);
            return new HashSet<string>(geo.rooms.Values.Where(r => !seen.Contains(r)).Select(r => r.Id));
        }

        /// <summary>Locks on the shortest room path (ignoring locks) from the reachable area to a room.</summary>
        static List<PassageLock> LocksOnPath(LayoutGeometry geo, ProgressionGraph g, HashSet<string> reach, string target)
        {
            var prev = new Dictionary<ResolvedRoom, ResolvedRoom>();
            var q = new Queue<ResolvedRoom>();
            foreach (var id in reach) if (geo.rooms.TryGetValue(id, out var r)) { prev[r] = null; q.Enqueue(r); }
            ResolvedRoom hit = null;
            while (q.Count > 0 && hit == null)
            {
                var r = q.Dequeue();
                foreach (var n in geo.Neighbours(r))
                {
                    if (prev.ContainsKey(n)) continue;
                    prev[n] = r; if (n.Id == target) { hit = n; break; }
                    q.Enqueue(n);
                }
            }
            var res = new List<PassageLock>();
            for (var c = hit; c != null && prev[c] != null; c = prev[c])
                res.AddRange(g.locks.Where(l => (l.roomA == c.Id && l.roomB == prev[c].Id) || (l.roomB == c.Id && l.roomA == prev[c].Id)));
            return res;
        }

        static HashSet<string> Cycles(Dictionary<string, List<string>> deps)
        {
            // Tarjan SCC: members of an SCC larger than one (or a self loop) are cyclic blockers
            int index = 0; var idx = new Dictionary<string, int>(); var low = new Dictionary<string, int>();
            var stack = new Stack<string>(); var on = new HashSet<string>(); var res = new HashSet<string>();
            void Strong(string v)
            {
                idx[v] = low[v] = index++; stack.Push(v); on.Add(v);
                foreach (var w in deps.TryGetValue(v, out var l) ? l : new List<string>())
                {
                    if (!deps.ContainsKey(w)) continue;
                    if (!idx.ContainsKey(w)) { Strong(w); low[v] = System.Math.Min(low[v], low[w]); }
                    else if (on.Contains(w)) low[v] = System.Math.Min(low[v], idx[w]);
                }
                if (low[v] != idx[v]) return;
                var comp = new List<string>();
                string x; do { x = stack.Pop(); on.Remove(x); comp.Add(x); } while (x != v);
                if (comp.Count > 1 || deps[v].Contains(v)) foreach (var c in comp) res.Add(c);
            }
            foreach (var v in deps.Keys.ToList()) if (!idx.ContainsKey(v)) Strong(v);
            // nodes waiting on a cyclic node are blocked by it, not part of the cycle
            return res;
        }

        static List<string> CycleOf(Dictionary<string, List<string>> deps, string start)
        {
            var path = new List<string> { start }; var cur = start;
            for (int i = 0; i < 12; i++)
            {
                var next = deps[cur].FirstOrDefault(d => deps.ContainsKey(d));
                if (next == null) break;
                path.Add(next); if (next == start) break; cur = next;
            }
            return path;
        }

        static string Blocker(ProgressionNode n, Dictionary<string, List<string>> deps, ProgressionGraph g, HashSet<string> reach)
        {
            var d = deps[n.id];
            if (d.Count > 0) return "czeka na " + string.Join(", ", d.Select(x => { var y = g.nodes.FirstOrDefault(z => z.id == x); return y != null ? $"„{Label(y)}”" : $"nieistniejący {x}"; }));
            if (n.roomId != null && !reach.Contains(n.roomId)) return "przejście do pomieszczenia jest zablokowane warunkiem, który nigdy się nie spełni";
            return "warunek nigdy się nie spełni";
        }

        static string Label(ProgressionNode n) => string.IsNullOrEmpty(n.label) ? n.id : n.label;
        static string Name(DungeonLayout l, string roomId) => l.Room(roomId)?.displayName ?? roomId;
    }
}

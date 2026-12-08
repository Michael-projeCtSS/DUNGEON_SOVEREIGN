using System.Collections.Generic;
using System.Linq;

namespace DungeonSovereign.Architect
{
    /// <summary>Rules shared by the validator, the view and the expedition: conditions, locks and node completion.</summary>
    public static class ExpeditionRules
    {
        public static bool Eval(Condition c, ICollection<string> done, ICollection<string> active) => c == null || c.kind switch
        {
            ConditionKind.Always => true,
            ConditionKind.Never => false,
            ConditionKind.NodeDone or ConditionKind.AllNodesDone => c.ids.All(done.Contains),
            ConditionKind.AnyNodeDone => c.ids.Any(done.Contains),
            ConditionKind.MechanismActive => c.ids.All(active.Contains),
            _ => false,
        };

        public static IEnumerable<PassageLock> LocksOn(DungeonLayout l, Connection k) =>
            l.progression.locks.Where(x => k.Joins(x.roomA, x.roomB));

        /// <summary>Is the passage open for the party in this expedition state (null = before the expedition).</summary>
        public static bool IsOpen(DungeonLayout l, Connection k, ExpeditionState s)
        {
            var done = s?.completedNodes ?? new List<string>(); var act = s?.activeMechanisms ?? new List<string>();
            return LocksOn(l, k).All(x => Eval(x.condition, done, act));
        }

        public static bool Passable(DungeonLayout l, Connection k, ExpeditionState s) =>
            IsOpen(l, k, s) && k.a.def.heroAccessible && k.b.def.heroAccessible;

        /// <summary>Rooms the party can reach now.</summary>
        public static HashSet<string> Reachable(DungeonLayout l, LayoutGeometry geo, ExpeditionState s)
        {
            var reach = new HashSet<string>(geo.rooms.Values.Where(r => r.def.isEntrance).Select(r => r.Id));
            for (bool changed = true; changed;)
            {
                changed = false;
                foreach (var k in geo.connections)
                    if (Passable(l, k, s) && (reach.Contains(k.a.Id) ^ reach.Contains(k.b.Id))) { reach.Add(k.a.Id); reach.Add(k.b.Id); changed = true; }
            }
            return reach;
        }

        /// <summary>Nodes the party can resolve now: reachable room, unlock condition met, not done.</summary>
        public static List<ProgressionNode> Available(DungeonLayout l, LayoutGeometry geo, ExpeditionState s)
        {
            var reach = Reachable(l, geo, s);
            return l.progression.nodes.Where(n => !s.completedNodes.Contains(n.id) && reach.Contains(n.roomId ?? "")
                                               && Eval(n.unlock, s.completedNodes, s.activeMechanisms)).ToList();
        }

        public static void Complete(DungeonLayout l, ExpeditionState s, string nodeId)
        {
            var n = l.Node(nodeId);
            if (n == null || s.completedNodes.Contains(nodeId)) return;
            s.completedNodes.Add(nodeId);
            foreach (var m in n.activates) if (!s.activeMechanisms.Contains(m)) s.activeMechanisms.Add(m);
        }

        public static bool Cleared(DungeonLayout l, ExpeditionState s) =>
            l.progression.nodes.Where(n => n.isFinal).Any(n => s.completedNodes.Contains(n.id))
            && l.progression.nodes.Where(n => n.required).All(n => s.completedNodes.Contains(n.id));
    }
}

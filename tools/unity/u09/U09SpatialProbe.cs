using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEngine;

public static class U09SpatialProbe
{
    public static string Run(int seed, bool spatial, string node)
    {
        var cat = AssetDatabase.LoadAssetAtPath<ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var n = l.progression.nodes.First(x => x.label == node);
        var ex = new PartyExpedition(cat, (ulong)seed);
        var sim = ex.Begin(n.label, ex.Enemies(l, n), true);
        if (spatial) sim.UseArena(ArenaGrid.Open(Vector2.zero, 22f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f), (new Vector2(0f, -9f), 1.2f) }), new Vector2(0, -14), new Vector2(0, 6));
        var sb = new StringBuilder();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int steps = 0;
        while (sim.outcome == CombatOutcome.Running) { sim.Step(); steps++; if (spatial && steps % 50 == 0) sb.AppendLine($"t{sim.time:0}: " + string.Join(" ", sim.all.Where(c => c.Alive).Select(c => $"{c.name.Split(' ')[0]}({c.pos.x:0},{c.pos.y:0})"))); }
        sw.Stop();
        var g = sim.events.GroupBy(e => e.kind).ToDictionary(k => k.Key, k => k.Count());
        sb.Insert(0, $"{node} spatial={spatial} {sim.outcome} {sim.time:0.0}s steps {steps} cpu {sw.ElapsedMilliseconds}ms | " + string.Join(", ", g.Select(k => $"{k.Key} {k.Value}")) + "\n");
        foreach (var e in sim.events.Where(e => e.kind is CombatEventKind.Mistake or CombatEventKind.Blocked or CombatEventKind.Retarget or CombatEventKind.Dodge or CombatEventKind.Telegraph or CombatEventKind.MechanicHit).Take(30)) sb.AppendLine("  " + e);
        return sb.ToString();
    }
}

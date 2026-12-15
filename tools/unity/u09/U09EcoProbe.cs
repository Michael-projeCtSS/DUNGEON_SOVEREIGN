// U09 CP031: the U09WorldTests economy scenario with the soul ledger broken down per preset (probe, prints only).
using System.Linq;
using DungeonSovereign.Combat;
public static class U09EcoProbe
{
    public static string Run(int days)
    {
        var cat = DungeonSovereign.EditorTools.U05ArchitectContent.Load();
        var sb = new System.Text.StringBuilder();
        foreach (var preset in new[] { "balanced", "passive", "killer" })
        {
            int v = 0, s = 0; var by = new System.Collections.Generic.Dictionary<string, int>(); int deaths = 0; int[] diff = new int[3];
            foreach (ulong seed in new ulong[] { 3, 11 })
            {
                var w = HeroWorld.Standard(cat, LordPlan.Preset(preset), 100, seed);
                for (int d = 0; d < days; d++) w.Day();
                var p = w.Player; v += p.totalVisits; s += p.eco.souls; deaths += p.heroDeaths;
                for (int i = 0; i < 3; i++) diff[i] += p.visits[i];
                foreach (var e in p.eco.ledger) by[e.Item3] = (by.TryGetValue(e.Item3, out var o) ? o : 0) + e.Item2;
            }
            sb.AppendLine($"{preset,-9} visits {v} (N/H/M {diff[0]}/{diff[1]}/{diff[2]}) souls {s} deaths {deaths} | " + string.Join(", ", by.OrderByDescending(x => System.Math.Abs(x.Value)).Select(x => $"{x.Key} {x.Value:+0;-0}")));
        }
        return sb.ToString();
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEngine;

/// CP027: headless comparison of the dungeon lord's plans. For each plan and seed the same party runs the whole slice
/// (Hala → Ossuarium → Pan Kości → Król Śmierci, up to 3 attempts per fight) on the simplified level (distant
/// expeditions) and, for a subset, on the detailed spatial level (open arena with pillars). Writes JSON for the report.
public static class U09LordCompare
{
    static readonly string[] Order = { "Straż Wielkiej Hali", "Krąg nekromanty", "Pan Kości", "Król Śmierci" };

    static Difficulty diff;

    static LordReport Run(ArchitectCatalog cat, DungeonLayout l, string plan, ulong seed, bool spatial, out string trail)
    {
        var lp = LordPlan.Preset(plan); lp.difficulty = diff;
        var ex = new PartyExpedition(cat, seed, lp);
        bool cleared = true; float time = 0; var t = new StringBuilder();
        foreach (var label in Order)
        {
            var n = l.progression.nodes.First(x => x.label == label);
            bool boss = n.kind == NodeKind.Boss, won = false;
            for (int a = 0; a < ex.maxAttempts && !won; a++)
            {
                var sim = ex.Begin(label, ex.Enemies(l, n), boss);
                if (spatial) sim.UseArena(ArenaGrid.Open(Vector2.zero, boss ? 20f : 15f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                // the lord spends will at boss health thresholds (the plan's automatic policy)
                var bossC = sim.Enemies.FirstOrDefault(e => e.isBoss); int used = 0;
                while (sim.outcome == CombatOutcome.Running)
                {
                    sim.Step();
                    if (bossC != null && ex.plan.autoWill && sim.lordWill > 0 && used < 3 && bossC.Pct < new[] { 0.8f, 0.5f, 0.25f }[used])
                    { sim.Intervene((LordAction)(used % 3)); used++; }
                }
                time += sim.time;
                ex.Finish(sim, boss ? 3 : 2, boss, n.kind == NodeKind.Elite);
                won = sim.outcome == CombatOutcome.Victory;
                t.Append(won ? "W" : "x");
            }
            t.Append(' ');
            if (!won) { cleared = false; break; }
        }
        trail = t.ToString().Trim();
        return LordReport.From(ex, cleared, time);
    }

    public static string Compare(int seeds, int spatialSeeds)
    {
        var cat = AssetDatabase.LoadAssetAtPath<ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var sb = new StringBuilder("{\n  \"generated\": \"CP027 U09LordCompare\",\n  \"plans\": [\n");
        var lines = new StringBuilder();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int total = LordPlan.Presets.Length * 3, idx = 0;
        foreach (Difficulty d in new[] { Difficulty.Normal, Difficulty.Heroic, Difficulty.Mythic })
        for (int p = 0; p < LordPlan.Presets.Length; p++)
        {
            diff = d; idx++;
            var id = LordPlan.Presets[p];
            var simple = Enumerable.Range(1, seeds).Select(s => Run(cat, l, id, (ulong)s, false, out _)).ToList();
            var detailed = Enumerable.Range(1, spatialSeeds).Select(s => Run(cat, l, id, (ulong)s, true, out _)).ToList();
            Run(cat, l, id, 7, false, out var trail);
            string Avg(IEnumerable<LordReport> rs, System.Func<LordReport, float> f) => rs.Any() ? rs.Average(f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "null";
            sb.Append(FormattableString($"    {{\"id\": \"{id}\", \"difficulty\": \"{d}\", \"name\": \"{LordPlan.Preset(id).name}\", \"cost\": {simple.First().cost}, \"runs\": {seeds}, " +
                      $"\"clear_rate\": {Avg(simple, r => r.cleared ? 1 : 0)}, \"wipes\": {Avg(simple, r => r.wipes)}, \"hero_deaths\": {Avg(simple, r => r.heroDeaths)}, " +
                      $"\"upgrades\": {Avg(simple, r => r.upgrades)}, \"bis\": {Avg(simple, r => r.bisDrops)}, \"souls\": {Avg(simple, r => r.soulsGained)}, " +
                      $"\"reputation\": {Avg(simple, r => r.reputation)}, \"score\": {Avg(simple, r => r.Score)}, \"fight_time\": {Avg(simple, r => r.time)}, " +
                      $"\"detailed_runs\": {spatialSeeds}, \"detailed_clear_rate\": {Avg(detailed, r => r.cleared ? 1 : 0)}, \"detailed_wipes\": {Avg(detailed, r => r.wipes)}, \"seed7_trail\": \"{trail}\"}}"));
            sb.Append(idx < total ? ",\n" : "\n");
            lines.AppendLine($"{d} {LordPlan.Preset(id).name}: clear {Avg(simple, r => r.cleared ? 1 : 0)} (detailed {Avg(detailed, r => r.cleared ? 1 : 0)}), wipes {Avg(simple, r => r.wipes)}, rep {Avg(simple, r => r.reputation)}, souls {Avg(simple, r => r.soulsGained)}, score {Avg(simple, r => r.Score)}, seed7 {trail}");
        }
        sb.Append($"  ],\n  \"ms\": {sw.ElapsedMilliseconds}\n}}\n");
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data/lord_strategies_cp027.json"));
        File.WriteAllText(path, sb.ToString().Replace("\n", "\r\n"));
        return lines + $"{sw.ElapsedMilliseconds} ms → {path}";
    }

    static string FormattableString(string s) => s;
}

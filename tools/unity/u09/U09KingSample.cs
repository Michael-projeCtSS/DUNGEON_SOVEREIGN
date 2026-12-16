// CP039 statistical sample of the world expedition (versioned copy: tools/unity/u09/U09KingSample.cs): the same rules as
// the U09 world (VerticalSlice layout, LordPlan "balanced", default CombatTuning, detailed spatial level on the open
// arena of ExpeditionRunner, 3 attempts per node, loot carried between fights) for `seeds` combat seeds. Counts, per
// node, first-attempt wins and clears; for the Death King also the first-attempt fight length and how it ended
// (wipe before or after the 150 s enrage). Read-only: changes no tuning.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;

public static class U09KingSample
{
    public static string Run(int seeds, int seedBase)
    {
        CombatTuning.Reset();
        var cat = U05ArchitectContent.Load(); var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var first = new Dictionary<string, int>(); var reached = new Dictionary<string, int>(); var cleared = new Dictionary<string, int>();
        int clearedAll = 0; var kingFirstLen = new List<float>(); int kingWipeAfterEnrage = 0, kingWipeBefore = 0, kingFirstWins = 0, kingReached = 0;
        var trails = new Dictionary<string, int>();
        for (int s = 0; s < seeds; s++)
        {
            var ex = new PartyExpedition(cat, (ulong)(seedBase + s), LordPlan.Preset("balanced"));
            var r = ExpeditionRunner.Run(ex, slice, spatial: true, keepSims: true);
            if (r.cleared) clearedAll++;
            trails[r.trail] = (trails.TryGetValue(r.trail, out var n) ? n : 0) + 1;
            var byNode = r.fights.GroupBy(f => f.encounterName);
            foreach (var g in byNode)
            {
                var list = g.ToList();
                reached[g.Key] = (reached.TryGetValue(g.Key, out var a) ? a : 0) + 1;
                if (list[0].outcome == CombatOutcome.Victory) first[g.Key] = (first.TryGetValue(g.Key, out var b) ? b : 0) + 1;
                if (list.Any(f => f.outcome == CombatOutcome.Victory)) cleared[g.Key] = (cleared.TryGetValue(g.Key, out var c) ? c : 0) + 1;
                if (g.Key == "Król Śmierci")
                {
                    kingReached++; var f0 = list[0]; kingFirstLen.Add(f0.time);
                    if (f0.outcome == CombatOutcome.Victory) kingFirstWins++;
                    else if (f0.time > 150f) kingWipeAfterEnrage++; else kingWipeBefore++;
                }
            }
        }
        var ci = CultureInfo.InvariantCulture;
        string o = $"seeds {seeds} (base {seedBase}), expedition cleared {clearedAll}/{seeds}\n";
        foreach (var k in reached.Keys) o += $"{k}: reached {reached[k]}, first-attempt win {(first.TryGetValue(k, out var f) ? f : 0)}, cleared {(cleared.TryGetValue(k, out var c) ? c : 0)}\n";
        kingFirstLen.Sort();
        if (kingReached > 0) o += $"Death King first attempt: win {kingFirstWins}/{kingReached}, wipe before enrage {kingWipeBefore}, wipe after enrage (>150 s) {kingWipeAfterEnrage}; length p50 {kingFirstLen[kingFirstLen.Count / 2].ToString("0", ci)} s\n";
        o += "trails: " + string.Join(" | ", trails.OrderByDescending(kv => kv.Value).Take(6).Select(kv => $"{kv.Key} x{kv.Value}"));
        CombatTuning.Reset();
        return o;
    }
}

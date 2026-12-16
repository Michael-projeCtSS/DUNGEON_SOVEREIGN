// U09 CP032: economy scenario of U09WorldTests (18 days, seeds 3 and 11) under CombatTuning probes:
// Normal enemy cast length and interrupt reaction scale. Prints souls/visits/deaths per Lord preset; resets tuning.
using System.Linq;
using DungeonSovereign.Combat;
public static class U09EcoTune
{
    public static string Run(int days, float normalCast, float reaction, int seeds = 2, bool parity = false)
    {
        CombatTuning.simplifiedParity = parity;   // CP033 candidate rules (PD-009)
        CombatTuning.normalCast = normalCast; CombatTuning.reactionScale = reaction;
        try
        {
            var cat = DungeonSovereign.EditorTools.U05ArchitectContent.Load();
            var sb = new System.Text.StringBuilder($"normalCast {normalCast} reaction {reaction} days {days}\n");
            foreach (var preset in new[] { "balanced", "passive", "killer" })
            {
                int v = 0, s = 0, deaths = 0; int[] diff = new int[3];
                foreach (ulong seed in (seeds <= 2 ? new ulong[] { 3, 11 } : Enumerable.Range(1, seeds).Select(i => (ulong)(i * 7 + 3)).ToArray()))
                {
                    var w = HeroWorld.Standard(cat, LordPlan.Preset(preset), 100, seed);
                    for (int d = 0; d < days; d++) w.Day();
                    var p = w.Player; v += p.totalVisits; s += p.eco.souls; deaths += p.heroDeaths;
                    for (int i = 0; i < 3; i++) diff[i] += p.visits[i];
                }
                sb.AppendLine($"{preset,-9} seeds {seeds} visits {v} (N/H/M {diff[0]}/{diff[1]}/{diff[2]}) souls {s} deaths {deaths}");
            }
            return sb.ToString();
        }
        finally { CombatTuning.Reset(); }
    }
}

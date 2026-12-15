using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEditor;

public static class U09TrailProbe
{
    public static string Run(int seeds, float skill, int ilvl, float bias)
    {
        if (bias >= 0) CombatTuning.dodgeBias = bias;
        var cat = AssetDatabase.LoadAssetAtPath<ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var sb = new StringBuilder();
        for (int lvl = 0; lvl < 2; lvl++)
        {
            sb.Append(lvl == 0 ? "U: " : "S: "); var tally = new System.Collections.Generic.Dictionary<string, string>(); var stats = new StringBuilder(); var mk = new System.Collections.Generic.Dictionary<string, int>();
            for (int s = 1; s <= seeds; s++)
            {
                var ex = new PartyExpedition(cat, (ulong)(s * 31 + ilvl), LordPlan.Preset("balanced"));
                foreach (var h in ex.heroes) { h.skill = skill; h.reaction = skill; foreach (var sl in CombatSim.Slots) h.gear[sl] = ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }
                var r = ExpeditionRunner.Run(ex, l, spatial: lvl == 1, keepSims: true);
                var king = r.fights.Where(f => f.encounterName == "Król Śmierci").Select(f => $"{f.time:0}").ToArray();
                foreach (var f in r.fights.Where(f => f.encounterName == "Król Śmierci").Take(1))
                {
                    float o = 0, inc = 0, he = 0, mech = 0; int adds = f.all.Count(c => c.isAdd);
                    foreach (var e in f.events)
                    {
                        var tg = f.Get(e.target); if (tg == null || e.amount <= 0) continue;
                        if (tg.side == Side.Dungeon && e.kind == CombatEventKind.Attack) o += e.amount;
                        else if (tg.side == Side.Party && e.kind == CombatEventKind.Heal) he += e.amount;
                        else if (tg.side == Side.Party && e.kind == CombatEventKind.Attack) inc += e.amount;
                        else if (tg.side == Side.Party && e.kind == CombatEventKind.MechanicHit) { mech += e.amount; var k = e.text.Split(':').Last().Trim().Split(' ')[0]; mk[k] = (mk.TryGetValue(k, out var q) ? q : 0) + 1; }
                        else if (tg.side == Side.Party && e.kind == CombatEventKind.Dodge) { var k = "unik"; mk[k] = (mk.TryGetValue(k, out var q) ? q : 0) + 1; }
                    }
                    var boss = f.Enemies.First(e => e.isBoss);
                    stats.Append($"{f.outcome.ToString()[0]} t{f.time:0} out{o / f.time:0} in{inc / f.time:0} mech{mech / f.time:0} heal{he / f.time:0} boss{boss.Pct:P0} adds{adds}; ");
                }
                foreach (var f in r.fights) tally[f.encounterName] = (tally.TryGetValue(f.encounterName, out var o) ? o : "") + (f.outcome == CombatOutcome.Victory ? "" : f.outcome == CombatOutcome.Timeout ? "T" : "x");
            }
            sb.AppendLine(string.Join(" | ", tally.Select(kv => kv.Key + ":" + kv.Value))); sb.AppendLine(stats.ToString()); sb.AppendLine(string.Join(", ", mk.Select(kv => kv.Key + " " + kv.Value)));
        }
        return sb.ToString();
    }
}

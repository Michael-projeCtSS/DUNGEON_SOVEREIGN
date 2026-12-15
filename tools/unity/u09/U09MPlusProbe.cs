// U09 CP031: the Mythic+ layer at its recommended item level (key 2/4/6, each weekly modifier, skill 0.6/0.8) on the
// simplified and the detailed level, boss pulls only counted at the end. Probe, not evidence: prints a table.
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09MPlusProbe
{
    public static string Run(int seeds)
    {
        var cat = U05ArchitectContent.Load(); var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var sb = new System.Text.StringBuilder();
        foreach (int key in new[] { 2, 4, 6 })
            foreach (var affix in DifficultyRules.Affixes)
                foreach (float sk in new[] { 0.6f, 0.8f })
                {
                    var rules = DifficultyRules.Of(Difficulty.Mythic, key, affix);
                    var cells = new string[2];
                    for (int lvl = 0; lvl < 2; lvl++)
                    {
                        int clear = 0, timed = 0; float t = 0;
                        for (int s = 1; s <= seeds; s++)
                        {
                            var plan = LordPlan.Preset("balanced"); plan.difficulty = Difficulty.Mythic; plan.keyLevel = key; plan.affix = affix;
                            var ex = new PartyExpedition(cat, (ulong)(s * 53 + key), plan);
                            foreach (var h in ex.heroes) { h.skill = sk; h.reaction = sk; foreach (var sl in CombatSim.Slots) h.gear[sl] = rules.recommendedIlvl; LootRules.Recompute(h); h.hp = h.maxHp; }
                            var r = ExpeditionRunner.Run(ex, l, spatial: lvl == 1, keyTimer: 900f);
                            if (r.cleared) clear++; if (r.cleared && r.timed) timed++; t += r.time;
                        }
                        cells[lvl] = $"{clear * 100 / seeds,3}% (w czasie {timed * 100 / seeds,3}%, {t / seeds:0} s)";
                    }
                    sb.AppendLine($"k{key} {affix,-15} ilvl {rules.recommendedIlvl} skill {sk:0.0}: upr. {cells[0]} | szcz. {cells[1]}");
                }
        return sb.ToString();
    }
}

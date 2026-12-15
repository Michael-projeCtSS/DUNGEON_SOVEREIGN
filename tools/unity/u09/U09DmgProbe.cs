using System.Collections.Generic;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEngine;

public static class U09DmgProbe
{
    public static string Run(int seeds, float skill, int ilvl)
    {
        var cat = AssetDatabase.LoadAssetAtPath<ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var n = l.progression.nodes.First(x => x.label == "Król Śmierci");
        var sb = new StringBuilder();
        for (int lvl = 0; lvl < 2; lvl++)
        {
            var dmg = new Dictionary<string, float>(); var heal = 0f; float out_ = 0; int wins = 0; float t = 0;
            for (int s = 1; s <= seeds; s++)
            {
                var ex = new PartyExpedition(cat, (ulong)(s * 31), LordPlan.Preset("balanced"));
                foreach (var h in ex.heroes) { h.skill = skill; h.reaction = skill; foreach (var sl in CombatSim.Slots) h.gear[sl] = ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }
                var sim = ex.Begin("Król Śmierci", ex.Enemies(l, n), true);
                if (lvl == 1) sim.UseArena(ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                sim.OnEvent += e =>
                {
                    var tg = sim.Get(e.target);
                    if (tg != null && tg.side == Side.Dungeon && e.amount > 0 && e.kind == CombatEventKind.Attack) { out_ += e.amount / seeds; return; }
                    if (tg == null || tg.side != Side.Party || e.amount <= 0) return;
                    if (e.kind == CombatEventKind.Heal) { heal += e.amount; return; }
                    if (e.kind is CombatEventKind.Dodge or CombatEventKind.Telegraph) return;
                    var src = sim.Get(e.source);
                    string k = e.kind + ":" + (src != null ? (src.isBoss ? "boss" : src.isAdd ? "add" : "mob") : "-") + ":" + new string(e.text.Where(char.IsLetter).Take(0).ToArray());
                    dmg[k] = (dmg.TryGetValue(k, out var v) ? v : 0) + e.amount / seeds;
                };
                sim.Run(); if (sim.outcome == CombatOutcome.Victory) wins++; t += sim.time / seeds;
            }
            sb.AppendLine($"{(lvl == 0 ? "UPROSZCZONY" : "SZCZEGÓŁOWY")}: wygrane {wins}/{seeds}, czas {t:0}s, leczenie {heal / seeds:0}, obrażenia drużyny/s {out_ / t:0}, otrzymane/s {dmg.Values.Sum() / t:0}");
            foreach (var kv in dmg.OrderByDescending(k => k.Value)) sb.AppendLine($"   {kv.Key} {kv.Value:0}");
        }
        return sb.ToString();
    }
}

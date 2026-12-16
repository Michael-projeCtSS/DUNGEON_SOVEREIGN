// CP033 evidence: positions of the healer, the hunter and the mage relative to the Death King (boss at the origin, boss
// facing = +Y) while the Death Nova is open and the tank is alive (after a tank death the boss chases the others), Mythic ilvl 20, the same seeds with the pre-CP033 positioning (keep-out
// off) and with it. Writes reports/U09/data/nova_map_cp033.csv (mode,role,x,y,cast) for tools/report/nova_map.py.
// Versioned copy: tools/unity/u09/U09NovaMap.cs.
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09NovaMap
{
    public static string Run(int seeds = 6)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var cat = U05ArchitectContent.Load();
        var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var king = slice.progression.nodes.First(n => n.label == "Król Śmierci");
        var sb = new StringBuilder("mode,role,x,y,nova_cast\n");
        var summary = new StringBuilder();
        foreach (bool aware in new[] { false, true })
        {
            CombatTuning.Reset(); CombatTuning.pointBlankAwareness = aware;
            int n = 0, inside = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var plan = LordPlan.Preset("balanced"); plan.difficulty = Difficulty.Mythic;
                var ex = new PartyExpedition(cat, (ulong)(seed * 37 + 20), plan);
                foreach (var h in ex.heroes) { h.skill = 0.6f; h.reaction = Mathf.Clamp01(0.6f + (h.role == HeroRole.Tank ? 0.05f : 0f)); foreach (var s in CombatSim.Slots) h.gear[s] = 20; LootRules.Recompute(h); h.hp = h.maxHp; }
                var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, king), true);
                sim.UseArena(ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                var boss = sim.LiveEnemies.First(e => e.isBoss);
                var tank = sim.Party.First(x => x.role == HeroRole.Tank);
                int step = 0, seen = 0; bool novaOpen = false;
                while (sim.outcome == CombatOutcome.Running)
                {
                    sim.Step(); step++;
                    for (; seen < sim.events.Count; seen++) if (sim.events[seen].kind == CombatEventKind.Telegraph && (sim.events[seen].text ?? "").Contains("Nowa śmierci")) novaOpen = true;
                    if (!boss.Alive || !novaOpen || !tank.Alive) continue;        // from the first nova on, while the tank holds the boss
                    bool novaCast = boss.casting == "death_nova";
                    if (step % 5 != 0 && !novaCast) continue;                      // 0.5 s samples, every step during a nova cast
                    var f = boss.facing.sqrMagnitude > 0.01f ? boss.facing.normalized : Vector2.up;
                    var right = new Vector2(f.y, -f.x);
                    foreach (var h in sim.LiveParty.Where(x => x.role is HeroRole.Healer or HeroRole.Ranged or HeroRole.Caster))
                    {
                        var d = h.pos - boss.pos;
                        float x = Vector2.Dot(d, right), y = Vector2.Dot(d, f);
                        sb.Append(aware ? "after" : "before").Append(',').Append(h.role).Append(',').Append(x.ToString("0.00")).Append(',').Append(y.ToString("0.00")).Append(',').Append(novaCast ? 1 : 0).Append('\n');
                        if (h.role == HeroRole.Healer) { n++; if (d.magnitude < CombatSim.NovaRadius + h.bodyRadius) inside++; }
                    }
                }
            }
            summary.AppendLine($"{(aware ? "after" : "before")}: healer samples {n}, inside nova radius {inside / (float)Mathf.Max(1, n):P1}");
        }
        CombatTuning.Reset();
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data/nova_map_cp033.csv")), sb.ToString());
        return summary.ToString();
    }
}

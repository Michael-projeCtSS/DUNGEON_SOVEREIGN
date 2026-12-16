using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;
public static class U09KeepOutProbe
{
    public static string Run(int seeds = 6)
    {
        var cat = U05ArchitectContent.Load(); var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var king = slice.progression.nodes.First(n => n.label == "Król Śmierci");
        string o = "";
        foreach (bool k in new[] { false, true })
        {
            CombatTuning.Reset(); CombatTuning.pointBlankAwareness = k; int samples = 0, inside = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var plan = LordPlan.Preset("balanced"); plan.difficulty = Difficulty.Mythic;
                var ex = new PartyExpedition(cat, (ulong)(seed * 37 + 20), plan);
                foreach (var h in ex.heroes) { h.skill = 0.6f; h.reaction = Mathf.Clamp01(0.6f + (h.role == HeroRole.Tank ? 0.05f : 0f)); foreach (var s in CombatSim.Slots) h.gear[s] = 20; LootRules.Recompute(h); h.hp = h.maxHp; }
                var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, king), true);
                sim.UseArena(ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                var boss = sim.LiveEnemies.First(e => e.isBoss); var tank = sim.Party.First(x => x.role == HeroRole.Tank); var healer = sim.Party.First(x => x.role == HeroRole.Healer);
                int seen = 0; bool open = false;
                while (sim.outcome == CombatOutcome.Running)
                {
                    sim.Step();
                    for (; seen < sim.events.Count; seen++) if (sim.events[seen].kind == CombatEventKind.Telegraph && (sim.events[seen].text ?? "").Contains("Nowa śmierci")) open = true;
                    if (!open || !boss.Alive || !tank.Alive || !healer.Alive) continue;
                    samples++; if (Vector2.Distance(boss.pos, healer.pos) < CombatSim.NovaRadius + healer.bodyRadius) inside++;
                }
            }
            o += $"keepOut {k}: {inside / (float)samples:P1} of {samples}\n";
        }
        CombatTuning.Reset(); return o;
    }
}

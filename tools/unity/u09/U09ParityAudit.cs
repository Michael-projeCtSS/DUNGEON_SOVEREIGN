// CP041 ISS-006 factor audit (versioned copy: tools/unity/u09/U09ParityAudit.cs). Replays the U09 world expedition
// headless with ExpeditionRunner's loop and toggles, one at a time, each rule where the living world (PartyRunner +
// EncounterView) and ExpeditionRunner differ: experience tier of a plain mob group (world 1, runner 2) and the Lord's
// auto-intervention (world: Reinforce -> Trap -> Empower, only counted when it lands; runner: (LordAction)(used % 3) =
// Reinforce -> Empower -> Trap, counted always). Open arena of ExpeditionRunner in every mode (the arena factor is
// measured separately in Play Mode). Read-only: changes no tuning.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09ParityAudit
{
    public sealed class Cfg { public string name; public int trashTier = 2; public bool worldLord; }

    public sealed class KingStat
    {
        public int reached, firstWins, wipeBefore, wipeAfter, clearedAll;
        public List<float> len = new(), lvl = new(), gear = new(), will = new(), tank30 = new(), healerMana30 = new();
        public Dictionary<string, int> deathBy = new();
        public int interruptsLanded, interruptsMissed, enrageWipes;
    }

    static readonly float[] Th = { 0.8f, 0.5f, 0.25f };

    public static KingStat Run(Cfg cfg, int seeds, int seedBase)
    {
        CombatTuning.Reset();
        var cat = U05ArchitectContent.Load(); var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var st = new KingStat();
        for (int s = 0; s < seeds; s++)
        {
            var ex = new PartyExpedition(cat, (ulong)(seedBase + s), LordPlan.Preset("balanced"));
            bool cleared = true;
            foreach (var n in ExpeditionRunner.Encounters(slice))
            {
                bool boss = n.kind == NodeKind.Boss, won = false; string label = n.label ?? n.id;
                int tier = boss ? 3 : n.kind == NodeKind.Elite ? 2 : cfg.trashTier;
                for (int a = 0; a < ex.maxAttempts && !won; a++)
                {
                    bool king = label == "Król Śmierci" && a == 0;
                    if (king)
                    {
                        st.reached++;
                        st.lvl.Add((float)ex.heroes.Average(h => h.level)); st.gear.Add(ex.GearScore); st.will.Add(ex.lordWill);
                    }
                    var sim = ex.Begin(label, ex.Enemies(slice, n), boss);
                    sim.UseArena(ArenaGrid.Open(Vector2.zero, boss ? 20f : 15f, 0.5f,
                        new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                    var bossC = sim.Enemies.FirstOrDefault(e => e.isBoss); int used = 0;
                    var tank = sim.Party.FirstOrDefault(h => h.role == HeroRole.Tank); var healer = sim.Party.FirstOrDefault(h => h.role == HeroRole.Healer);
                    bool sampled = false; float tankLost = 0; float tankPrev = tank?.hp ?? 0;
                    if (king)
                        sim.OnEvent += e =>
                        {
                            if (e.kind == CombatEventKind.Death && sim.Party.Any(h => h.id == e.target))
                            {
                                string who = sim.all.FirstOrDefault(c => c.id == e.target)?.role.ToString() ?? "?";
                                string by = sim.all.FirstOrDefault(c => c.id == e.source)?.name ?? "mechanika";
                                string k = $"{who} <- {by}{(sim.time > sim.enrageAfter ? " (szał)" : "")}";
                                st.deathBy[k] = (st.deathBy.TryGetValue(k, out var v) ? v : 0) + 1;
                            }
                        };
                    while (sim.outcome == CombatOutcome.Running)
                    {
                        sim.Step();
                        if (king && tank != null) { if (tank.hp < tankPrev) tankLost += tankPrev - tank.hp; tankPrev = tank.hp; }
                        if (king && !sampled && sim.time >= 30f) { sampled = true; st.tank30.Add(tankLost / tank.maxHp); if (healer != null) st.healerMana30.Add(healer.maxMana - healer.mana); }
                        if (bossC != null && ex.plan != null && ex.plan.autoWill && sim.lordWill > 0 && used < 3 && bossC.Pct < Th[used])
                        {
                            if (cfg.worldLord) { if (sim.Intervene(used == 0 ? LordAction.Reinforce : used == 1 ? LordAction.Trap : LordAction.Empower)) used++; }
                            else { sim.Intervene((LordAction)(used % 3)); used++; }
                        }
                    }
                    if (king)
                    {
                        st.len.Add(sim.time);
                        if (sim.outcome == CombatOutcome.Victory) st.firstWins++; else if (sim.time > sim.enrageAfter) st.wipeAfter++; else st.wipeBefore++;
                        st.interruptsLanded += sim.interruptsLanded; st.interruptsMissed += sim.interruptsLate + sim.interruptsFumbled + sim.interruptsNoneReady;
                    }
                    ex.Finish(sim, tier, boss, n.kind == NodeKind.Elite);
                    won = sim.outcome == CombatOutcome.Victory;
                }
                if (!won) { cleared = false; break; }
            }
            if (cleared) st.clearedAll++;
        }
        CombatTuning.Reset();
        return st;
    }

    static string Med(List<float> l, string f) { if (l.Count == 0) return "-"; var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2].ToString(f, CultureInfo.InvariantCulture); }

    public static string Describe(string name, KingStat st, int seeds) =>
        $"{name}: cleared {st.clearedAll}/{seeds}; King 1st {st.firstWins}/{st.reached} (wipe <150 s {st.wipeBefore}, >150 s {st.wipeAfter}); " +
        $"len p50 {Med(st.len, "0")} s; lvl {Med(st.lvl, "0.0")}; gear {Med(st.gear, "0.0")}; will {Med(st.will, "0")}; tank dmg 30 s {Med(st.tank30, "0.00")}×maxHp; " +
        $"healer mana used 30 s {Med(st.healerMana30, "0")}; interrupts landed {st.interruptsLanded}, missed {st.interruptsMissed}; deaths " +
        string.Join(", ", st.deathBy.OrderByDescending(kv => kv.Value).Take(4).Select(kv => $"{kv.Key} ×{kv.Value}"));

    public static string Matrix(int seeds, int seedBase)
    {
        var cfgs = new[]
        {
            new Cfg { name = "A runner (trash tier 2, runner Lord)", trashTier = 2, worldLord = false },
            new Cfg { name = "B world XP (trash tier 1)", trashTier = 1, worldLord = false },
            new Cfg { name = "C world Lord order", trashTier = 2, worldLord = true },
            new Cfg { name = "D world rules (B+C)", trashTier = 1, worldLord = true },
        };
        return string.Join("\n", cfgs.Select(c => Describe(c.name, Run(c, seeds, seedBase), seeds)));
    }
}

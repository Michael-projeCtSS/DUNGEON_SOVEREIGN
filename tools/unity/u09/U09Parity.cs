// CP032 parity probe: the same fight (same seed, party, gear, difficulty) on the simplified and the detailed level of
// CombatSim. Per encounter: first-attempt win rate, time, healer mana starvation, tank holding aggro, interrupts,
// hero deaths by cause, damage taken and dealt per second. Cells vary difficulty, gear, skill and composition.
// Output: reports/U09/data/parity_<tag>.json + text summary. Versioned copy: tools/unity/u09/U09Parity.cs.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09Parity
{
    sealed class Acc
    {
        public int fights, wins, steps, oom, enemySamples, onTank, casts, landed, deaths, dMech, dBoss, dAdds, dOther, timeouts;
        public float time, taken, dealt;
    }

    static string F(float v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);

    public static string Run(int seeds = 40, string tag = "cp032", float uptime = -1f, string only = "", float dodgeBias = -9f)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var cat = U05ArchitectContent.Load();
        var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var cells = new (string name, Difficulty d, int ilvl, float skill, HeroRole? drop)[]
        {
            ("N10 s0.6", Difficulty.Normal, 10, 0.6f, null), ("H15 s0.6", Difficulty.Heroic, 15, 0.6f, null),
            ("M17 s0.6", Difficulty.Mythic, 17, 0.6f, null), ("M20 s0.6", Difficulty.Mythic, 20, 0.6f, null), ("M23 s0.6", Difficulty.Mythic, 23, 0.6f, null),
            ("M20 s0.8", Difficulty.Mythic, 20, 0.8f, null),
            ("M20 s0.6 bez łowcy", Difficulty.Mythic, 20, 0.6f, HeroRole.Ranged), ("M20 s0.6 bez łotrzyka", Difficulty.Mythic, 20, 0.6f, HeroRole.Melee),
            ("M20 s0.6 bez maga", Difficulty.Mythic, 20, 0.6f, HeroRole.Caster),
        };
        if (uptime > 0) CombatTuning.simplifiedUptime = uptime;
        if (dodgeBias > -9f) CombatTuning.dodgeBias = dodgeBias;
        var encounters = ExpeditionRunner.Encounters(slice).Where(n => string.IsNullOrEmpty(only) || (n.label ?? "").Contains(only)).ToList();
        var sb = new StringBuilder(); var json = new List<string>();
        foreach (var c in cells)
        {
            var cellJson = new List<string>();
            sb.AppendLine($"== {c.name}");
            foreach (var n in encounters)
            {
                bool boss = n.kind == NodeKind.Boss;
                var acc = new Acc[2] { new Acc(), new Acc() };
                for (int lvl = 0; lvl < 2; lvl++)
                    for (int s = 1; s <= seeds; s++)
                    {
                        var plan = LordPlan.Preset("balanced"); plan.difficulty = c.d;
                        var ex = new PartyExpedition(cat, (ulong)(s * 37 + c.ilvl), plan);
                        foreach (var h in ex.heroes) { h.skill = c.skill; h.reaction = Mathf.Clamp01(c.skill + (h.role == HeroRole.Tank ? 0.05f : 0f)); foreach (var sl in CombatSim.Slots) h.gear[sl] = c.ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }
                        if (c.drop.HasValue) { var gone = ex.heroes.FirstOrDefault(h => h.role == c.drop.Value); if (gone != null) ex.heroes.Remove(gone); }
                        var sim = ex.Begin(n.label ?? n.id, ex.Enemies(slice, n), boss);
                        if (lvl == 1) sim.UseArena(ArenaGrid.Open(Vector2.zero, boss ? 20f : 15f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                        var A = acc[lvl];
                        var tank = sim.Party.FirstOrDefault(h => h.role == HeroRole.Tank);
                        var healer = sim.Party.FirstOrDefault(h => h.role == HeroRole.Healer);
                        while (sim.outcome == CombatOutcome.Running)
                        {
                            sim.Step(); A.steps++;
                            if (healer != null && healer.Alive && healer.mana < 5) A.oom++;
                            if (tank != null && tank.Alive) foreach (var e in sim.LiveEnemies) if (e.target >= 0) { A.enemySamples++; if (e.target == tank.id) A.onTank++; }
                        }
                        A.fights++; A.time += sim.time;
                        if (sim.outcome == CombatOutcome.Victory) A.wins++;
                        if (sim.outcome == CombatOutcome.Timeout) A.timeouts++;
                        A.landed += sim.interruptsLanded;
                        var last = new Dictionary<int, string>();
                        foreach (var ev in sim.events)
                        {
                            var src = sim.Get(ev.source); var tgt = sim.Get(ev.target);
                            if (ev.kind == CombatEventKind.Telegraph && ev.text != null && ev.text.Contains("(do przerwania)")) A.casts++;
                            if ((ev.kind == CombatEventKind.Attack || ev.kind == CombatEventKind.MechanicHit) && tgt != null && tgt.side == Side.Party)
                            {
                                A.taken += ev.amount;
                                last[tgt.id] = ev.kind == CombatEventKind.MechanicHit ? "mech" : src != null && src.isBoss ? "boss" : src != null ? "adds" : "other";
                            }
                            if (ev.kind == CombatEventKind.Attack && src != null && src.side == Side.Party) A.dealt += ev.amount;
                            if (ev.kind == CombatEventKind.Death && tgt != null && tgt.side == Side.Party)
                            {
                                A.deaths++;
                                switch (last.TryGetValue(tgt.id, out var k) ? k : "other") { case "mech": A.dMech++; break; case "boss": A.dBoss++; break; case "adds": A.dAdds++; break; default: A.dOther++; break; }
                            }
                        }
                    }
                string L(Acc A) => $"win {A.wins / (float)A.fights:P0} t {A.time / A.fights:0}s oom {(A.steps > 0 ? A.oom / (float)A.steps : 0):P0} tank {(A.enemySamples > 0 ? A.onTank / (float)A.enemySamples : 0):P0} kick {A.landed}/{A.casts} deaths {A.deaths / (float)A.fights:0.00} (mech {A.dMech} boss {A.dBoss} adds {A.dAdds}) dtps {A.taken / A.time:0} dps {A.dealt / A.time:0}";
                sb.AppendLine($"  {n.label,-16} S: {L(acc[0])}");
                sb.AppendLine($"  {"",-16} D: {L(acc[1])}");
                string J(Acc A) => $"{{\"win\": {F(A.wins / (float)A.fights)}, \"timeouts\": {A.timeouts}, \"mean_s\": {F(A.time / A.fights)}, \"healer_oom\": {F(A.steps > 0 ? A.oom / (float)A.steps : 0)}, \"tank_holds\": {F(A.enemySamples > 0 ? A.onTank / (float)A.enemySamples : 0)}, \"interrupts\": {A.landed}, \"interruptible_casts\": {A.casts}, \"deaths_per_fight\": {F(A.deaths / (float)A.fights)}, \"deaths_mechanic\": {A.dMech}, \"deaths_boss\": {A.dBoss}, \"deaths_adds\": {A.dAdds}, \"deaths_other\": {A.dOther}, \"damage_taken_ps\": {F(A.taken / A.time)}, \"damage_dealt_ps\": {F(A.dealt / A.time)}}}";
                cellJson.Add($"{{\"encounter\": \"{n.label}\", \"simplified\": {J(acc[0])}, \"detailed\": {J(acc[1])}}}");
            }
            json.Add($"{{\"cell\": \"{c.name}\", \"difficulty\": \"{c.d}\", \"ilvl\": {c.ilvl}, \"skill\": {F(c.skill)}, \"without\": \"{(c.drop.HasValue ? c.drop.Value.ToString() : "")}\", \"encounters\": [\n      {string.Join(",\n      ", cellJson)}]}}");
        }
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data", $"parity_{tag}.json"));
        File.WriteAllText(path, "{\n  \"tool\": \"tools/unity/u09/U09Parity.cs\", \"seeds\": " + seeds + ", \"note\": \"first attempt per encounter, fresh party, same seed on both levels\",\n  \"cells\": [\n    " + string.Join(",\n    ", json) + "\n  ]\n}\n");
        CombatTuning.Reset();
        return sb.ToString();
    }
}

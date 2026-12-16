// U09 CP031 combat audit: runs every encounter of the vertical slice on the detailed (spatial) level, with persistence
// between pulls (like ExpeditionRunner: up to 3 attempts, health carries over), for Normal / Heroic / Mythic / Mythic+ k4
// at the recommended item level, many seeds. Samples every step: who the enemies attack (tank hold), melee behind the
// target, ranged distance, healer mana; and reads the event log: damage and healing by role, deaths and their cause,
// interrupts vs interruptible casts, telegraphs, dodges, mechanic hits, taunts, defensives, idle (blocked) notes.
// Writes reports/U09/data/combat_audit_<tag>.json and returns a short summary. Deterministic (same seeds = same result).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09CombatAudit
{
    sealed class Acc
    {
        public int runs, cleared, fights, wins, wipes, timeouts, heroDeaths, deathsMechanic, interruptibleCasts, interrupts, telegraphs, dodges, mechHits,
            taunts, defensives, blocked, retargets, enemySamples, enemyOnTank, meleeSamples, meleeBehind, rangedSamples, healerSamples, healerOom,
            castEventsHero, summons, kLanded, kLate, kWasted, kFumbled, kHeld, kNone, kUnint;
        public float fightTime, rangedGap;
        public readonly Dictionary<string, float> dmgByRole = new(), healByRole = new();
        public readonly Dictionary<string, int> deathsByRole = new(), fightsByKind = new(), winsByKind = new();
        public readonly Dictionary<string, float> timeByKind = new();
        public readonly Dictionary<string, int> tankSamplesByEnemy = new(), onTankByEnemy = new(), castsBySrc = new(), intrBySrc = new();
        public readonly List<string> timeoutNotes = new();
        public readonly Dictionary<string, float> takenBy = new();
        public float tankTaken;
    }

    static float Angle(Vector2 facing, Vector2 d) => Vector2.Angle(facing, d);

    public static string Run(int seeds = 12, string tag = "cp031_before", float skill = -1f, bool noKeepOut = false)
    {
        CombatTuning.pointBlankAwareness = !noKeepOut;   // CP033: compare with the pre-CP033 positioning
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // JSON decimals
        var cat = U05ArchitectContent.Load();
        var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var setups = new (string name, Difficulty d, int key, int ilvl)[]
        { ("Normal", Difficulty.Normal, 0, 10), ("Heroic", Difficulty.Heroic, 0, 15), ("Mythic", Difficulty.Mythic, 0, 20), ("Mythic+4", Difficulty.Mythic, 4, 28) };
        var outJson = new List<string>();
        var summary = new System.Text.StringBuilder();
        foreach (var s in setups)
        {
            var A = new Acc();
            for (int seed = 1; seed <= seeds; seed++)
            {
                var plan = new LordPlan { difficulty = s.d, keyLevel = s.key, affix = s.key > 0 ? "tyrania" : null };
                var ex = new PartyExpedition(cat, (ulong)(seed * 101), plan);
                foreach (var h in ex.heroes) { foreach (var sl in CombatSim.Slots) h.gear[sl] = s.ilvl; LootRules.Recompute(h); h.hp = h.maxHp; if (skill >= 0) { h.skill = skill; h.reaction = skill; } }
                A.runs++;
                bool all = true;
                foreach (var n in ExpeditionRunner.Encounters(slice))
                {
                    bool boss = n.kind == NodeKind.Boss, won = false;
                    string kind = boss ? "boss" : n.kind == NodeKind.Elite ? "elite" : "trash";
                    for (int a = 0; a < 3 && !won; a++)
                    {
                        var sim = ex.Begin(n.label ?? n.id, ex.Enemies(slice, n), boss);
                        sim.UseArena(ArenaGrid.Open(Vector2.zero, boss ? 20f : 15f, 0.5f,
                            new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                        var tank = sim.Party.FirstOrDefault(h => h.role == HeroRole.Tank);
                        while (sim.outcome == CombatOutcome.Running)
                        {
                            sim.Step();
                            foreach (var e in sim.LiveEnemies)
                            {
                                if (e.target < 0 || tank == null || !tank.Alive) continue;
                                A.enemySamples++;
                                string ek = e.isBoss ? "boss" : e.isElite ? "elite" : e.isAdd ? "add" : e.unitRole.ToString();
                                A.tankSamplesByEnemy[ek] = A.tankSamplesByEnemy.GetValueOrDefault(ek) + 1;
                                if (tank != null && e.target == tank.id) { A.enemyOnTank++; A.onTankByEnemy[ek] = A.onTankByEnemy.GetValueOrDefault(ek) + 1; }
                            }
                            foreach (var h in sim.LiveParty)
                            {
                                var t = h.target >= 0 ? sim.Get(h.target) : null;
                                if (h.role == HeroRole.Melee && t != null && t.Alive && (t.isBoss || t.isElite))
                                { A.meleeSamples++; if (Angle(t.facing, h.pos - t.pos) > 110f) A.meleeBehind++; }
                                if ((h.role == HeroRole.Ranged || h.role == HeroRole.Caster) && t != null && t.Alive)
                                { A.rangedSamples++; A.rangedGap += Vector2.Distance(h.pos, t.pos); }
                                if (h.role == HeroRole.Healer) { A.healerSamples++; if (h.mana < 5) A.healerOom++; }
                            }
                        }
                        A.fights++; A.fightTime += sim.time;
                        A.kLanded += sim.interruptsLanded; A.kLate += sim.interruptsLate; A.kWasted += sim.interruptsWasted; A.kFumbled += sim.interruptsFumbled; A.kHeld += sim.interruptsHeld; A.kNone += sim.interruptsNoneReady; A.kUnint += sim.castsUninterruptible;
                        A.fightsByKind[kind] = A.fightsByKind.GetValueOrDefault(kind) + 1;
                        A.timeByKind[kind] = A.timeByKind.GetValueOrDefault(kind) + sim.time;
                        if (sim.outcome == CombatOutcome.Victory) { A.wins++; A.winsByKind[kind] = A.winsByKind.GetValueOrDefault(kind) + 1; }
                        else if (sim.outcome == CombatOutcome.Wipe) A.wipes++;
                        else
                        {
                            A.timeouts++;
                            if (A.timeoutNotes.Count == 0)
                            {
                                var deaths = sim.events.Where(x => x.kind == CombatEventKind.Death || x.kind == CombatEventKind.Enrage || x.kind == CombatEventKind.Phase).Select(x => $"{x.t:0}s {x.text}");
                                A.timeoutNotes.Add("KEY: " + string.Join(" | ", deaths));
                                A.timeoutNotes.Add("TAIL: " + string.Join(" | ", sim.events.Skip(sim.events.Count - 25).Select(x => $"{x.t:0.0} {x.kind} {x.text}")));
                            }
                            if (A.timeoutNotes.Count < 6) A.timeoutNotes.Add($"{kind} {n.label}: enemies {string.Join("/", sim.LiveEnemies.Select(x => $"{x.name}:{x.Pct:0.00}"))} party {sim.LiveParty.Count()} ({string.Join("/", sim.LiveParty.Select(x => x.role.ToString()[0] + $"{x.Pct:0.0}"))})");
                        }
                        var lastHit = new Dictionary<int, CombatEventKind>();
                        foreach (var ev in sim.events)
                        {
                            var src = sim.Get(ev.source); var tgt = sim.Get(ev.target);
                            switch (ev.kind)
                            {
                                case CombatEventKind.Attack:
                                    if (src != null && src.side == Side.Party) A.dmgByRole[src.role.ToString()] = A.dmgByRole.GetValueOrDefault(src.role.ToString()) + ev.amount;
                                    if (tgt != null && tgt.side == Side.Party)
                                    {
                                        lastHit[tgt.id] = CombatEventKind.Attack;
                                        if (tgt.role == HeroRole.Tank && src != null)
                                        {
                                            var parts = ev.text.Split(':'); var what = parts.Length > 1 ? System.Text.RegularExpressions.Regex.Replace(parts[parts.Length - 1], @"[\d\s]+$", "").Trim() : "?";
                                            string key = (src.isBoss ? "boss " : src.isElite ? "elite " : "mob ") + what;
                                            A.takenBy[key] = A.takenBy.GetValueOrDefault(key) + ev.amount; A.tankTaken += ev.amount;
                                        }
                                    }
                                    break;
                                case CombatEventKind.MechanicHit:
                                    if (tgt != null && tgt.side == Side.Party) { A.mechHits++; lastHit[tgt.id] = CombatEventKind.MechanicHit; }
                                    break;
                                case CombatEventKind.Heal:
                                    if (src != null && src.side == Side.Party) A.healByRole[src.role.ToString()] = A.healByRole.GetValueOrDefault(src.role.ToString()) + ev.amount;
                                    break;
                                case CombatEventKind.Death:
                                    if (tgt != null && tgt.side == Side.Party)
                                    {
                                        A.heroDeaths++; A.deathsByRole[tgt.role.ToString()] = A.deathsByRole.GetValueOrDefault(tgt.role.ToString()) + 1;
                                        if (lastHit.TryGetValue(tgt.id, out var k) && k == CombatEventKind.MechanicHit) A.deathsMechanic++;
                                    }
                                    break;
                                case CombatEventKind.Cast:
                                    if (src != null && src.side == Side.Dungeon) { string ck = src.isBoss ? "boss" : src.unitRole.ToString(); A.castsBySrc[ck] = A.castsBySrc.GetValueOrDefault(ck) + 1; }
                                    if (src != null && src.side == Side.Dungeon && ev.text != null && ev.text.Contains("(do przerwania)")) A.interruptibleCasts++;
                                    if (src != null && src.side == Side.Party) A.castEventsHero++;
                                    break;
                                case CombatEventKind.Interrupt:
                                    if (ev.text == null || !ev.text.Contains(" przerywa:")) break;
                                    A.interrupts++;
                                    if (tgt != null) { string ik = tgt.isBoss ? "boss" : tgt.unitRole.ToString(); A.intrBySrc[ik] = A.intrBySrc.GetValueOrDefault(ik) + 1; }
                                    break;
                                case CombatEventKind.Telegraph:
                                    A.telegraphs++;
                                    if (src != null && ev.text != null && ev.text.Contains("(do przerwania)")) { A.interruptibleCasts++; string ck2 = src.isBoss ? "boss" : src.unitRole.ToString(); A.castsBySrc[ck2] = A.castsBySrc.GetValueOrDefault(ck2) + 1; }
                                    break;
                                case CombatEventKind.Dodge: A.dodges++; break;
                                case CombatEventKind.Taunt: A.taunts++; break;
                                case CombatEventKind.Defensive: A.defensives++; break;
                                case CombatEventKind.Blocked: A.blocked++; break;
                                case CombatEventKind.Retarget: A.retargets++; break;
                                case CombatEventKind.Summon: A.summons++; break;
                            }
                        }
                        ex.Finish(sim, boss ? 3 : 2, boss, n.kind == NodeKind.Elite);
                        won = sim.outcome == CombatOutcome.Victory;
                        foreach (var h in ex.heroes) LootRules.Recompute(h);
                    }
                    if (!won) { all = false; break; }
                }
                if (all) A.cleared++;
            }
            float dmgTot = A.dmgByRole.Values.Sum();
            string Share(Dictionary<string, float> d, float tot) => string.Join(", ", d.OrderByDescending(x => x.Value).Select(x => $"\"{x.Key}\": {(tot > 0 ? x.Value / tot : 0):0.000}"));
            string Ints(Dictionary<string, int> d) => string.Join(", ", d.Select(x => $"\"{x.Key}\": {x.Value}"));
            string Fl(Dictionary<string, float> d) => string.Join(", ", d.Select(x => $"\"{x.Key}\": {x.Value:0}"));
            string WinRate(string k) => A.fightsByKind.GetValueOrDefault(k) > 0 ? (A.winsByKind.GetValueOrDefault(k) / (float)A.fightsByKind[k]).ToString("0.00") : "-";
            outJson.Add($"  {{\"setup\": \"{s.name}\", \"ilvl\": {s.ilvl}, \"runs\": {A.runs}, \"clear_rate\": {A.cleared / (float)A.runs:0.00}, \"fights\": {A.fights}, \"wins\": {A.wins}, \"wipes\": {A.wipes}, \"timeouts\": {A.timeouts}, " +
                        $"\"win_rate_by_kind\": {{\"trash\": \"{WinRate("trash")}\", \"elite\": \"{WinRate("elite")}\", \"boss\": \"{WinRate("boss")}\"}}, " +
                        $"\"mean_fight_s\": {A.fightTime / A.fights:0.0}, \"mean_time_by_kind\": {{{string.Join(", ", A.timeByKind.Select(x => $"\"{x.Key}\": {x.Value / A.fightsByKind[x.Key]:0.0}"))}}}, " +
                        $"\"damage_share_by_role\": {{{Share(A.dmgByRole, dmgTot)}}}, \"healing_by_role\": {{{Fl(A.healByRole)}}}, " +
                        $"\"hero_deaths\": {A.heroDeaths}, \"deaths_by_role\": {{{Ints(A.deathsByRole)}}}, \"deaths_from_mechanics\": {A.deathsMechanic}, " +
                        $"\"enemy_on_tank\": {(A.enemySamples > 0 ? A.enemyOnTank / (float)A.enemySamples : 0):0.000}, \"melee_behind_elite_boss\": {(A.meleeSamples > 0 ? A.meleeBehind / (float)A.meleeSamples : 0):0.000}, " +
                        $"\"ranged_mean_distance_m\": {(A.rangedSamples > 0 ? A.rangedGap / A.rangedSamples : 0):0.0}, \"healer_oom_share\": {(A.healerSamples > 0 ? A.healerOom / (float)A.healerSamples : 0):0.000}, " +
                        $"\"interruptible_casts\": {A.interruptibleCasts}, \"interrupts\": {A.interrupts}, \"summons\": {A.summons}, \"telegraphs\": {A.telegraphs}, \"dodges\": {A.dodges}, \"mechanic_hits_on_heroes\": {A.mechHits}, " +
                        $"\"taunts\": {A.taunts}, \"defensives\": {A.defensives}, \"blocked_notes\": {A.blocked}, \"retargets\": {A.retargets}, \"hero_cast_events\": {A.castEventsHero}, \"interrupt_breakdown\": {{\"landed\": {A.kLanded}, \"late\": {A.kLate}, \"wasted_double\": {A.kWasted}, \"fumbled\": {A.kFumbled}, \"held_last_kick\": {A.kHeld}, \"none_ready\": {A.kNone}, \"uninterruptible_enraged\": {A.kUnint}}}}}");
            summary.AppendLine($"{s.name,-9} clear {A.cleared}/{A.runs} wins {A.wins}/{A.fights} (boss {WinRate("boss")}) wipes {A.wipes} TO {A.timeouts} | dmg {Share(A.dmgByRole, dmgTot)} | heal {Fl(A.healByRole)} | deaths {Ints(A.deathsByRole)} mech {A.deathsMechanic} | onTank {(A.enemySamples > 0 ? A.enemyOnTank / (float)A.enemySamples : 0):0.00} behind {(A.meleeSamples > 0 ? A.meleeBehind / (float)A.meleeSamples : 0):0.00} rngDist {(A.rangedSamples > 0 ? A.rangedGap / A.rangedSamples : 0):0.0} oom {(A.healerSamples > 0 ? A.healerOom / (float)A.healerSamples : 0):0.00} | intr {A.interrupts}/{A.interruptibleCasts} summons {A.summons} tele {A.telegraphs} dodge {A.dodges} mech {A.mechHits} taunt {A.taunts} def {A.defensives} blocked {A.blocked} heroCast {A.castEventsHero}");
            summary.AppendLine($"   interrupts: landed {A.kLanded} late {A.kLate} double {A.kWasted} fumbled {A.kFumbled} held {A.kHeld} noneReady {A.kNone} enragedUnint {A.kUnint} -> success {(A.interruptibleCasts > 0 ? A.interrupts / (float)A.interruptibleCasts : 0):P0}");
            summary.AppendLine("   onTank by enemy: " + string.Join(", ", A.tankSamplesByEnemy.Select(x => $"{x.Key} {A.onTankByEnemy.GetValueOrDefault(x.Key) / (float)x.Value:0.00} (n{x.Value})")));
            summary.AppendLine("   casts/interrupts by caster: " + string.Join(", ", A.castsBySrc.Select(x => $"{x.Key} {A.intrBySrc.GetValueOrDefault(x.Key)}/{x.Value}")));
            summary.AppendLine("   tank damage taken: " + string.Join(", ", A.takenBy.OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Key} {x.Value / A.tankTaken:P0}")));
            foreach (var tn in A.timeoutNotes) summary.AppendLine("   TIMEOUT " + tn);
        }
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data", $"combat_audit_{tag}.json"));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, "{\n \"tool\": \"tools/unity/u09/U09CombatAudit.cs\", \"seeds\": " + seeds + ", \"setups\": [\n" + string.Join(",\n", outJson) + "\n ]\n}\n");
        CombatTuning.pointBlankAwareness = true;
        return summary.ToString();
    }
}

// CP033 hero AI behaviour audit on the detailed (spatial) level: every encounter of the vertical slice, persistence
// between pulls (up to 3 attempts), Normal 10 / Heroic 15 / Mythic 20 / Mythic+4 28, many seeds. Samples every 0.1 s step:
//  * stuck: alive, free to act (not stunned, escaping, casting, dodging), has a living target it cannot hit and is not
//    moving (standing out of range or sight) – the "idle while an action is available" bug;
//  * no target: alive and free while enemies live, but without a living target;
//  * healer idle on a hurt party: the healer attacks (Pokuta) while an ally in reach is below 50% and it has >= 10 mana;
//  * ranged/healer inside the Death Nova radius after the first nova of the fight, while the tank lives;
//  * stacking: three or more non-tank heroes within 2.5 m of one another;
//  * kill order: DPS time on a summoner/healer enemy while one is alive;
//  * areas: per role, areas that reached the hero vs areas that hit it;
//  * after a party death: seconds until the next party death (cascade) by the role that died first.
// Writes reports/U09/data/ai_behavior_<tag>.json + summary. Versioned copy: tools/unity/u09/U09AiBehavior.cs.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09AiBehavior
{
    sealed class Acc
    {
        public int fights, wins;
        public readonly Dictionary<string, int> samples = new(), stuck = new(), noTarget = new(), inNova = new(), novaSamples = new(), threatened = new(), hit = new();
        public int healerSamples, healerIdleHurt, stackSamples, stack, priSamples, priOn, deathsFirst;
        public readonly Dictionary<string, float> cascade = new(); public readonly Dictionary<string, int> cascadeN = new();
        public readonly List<string> stuckNotes = new();
    }

    static string F(float v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    static void Inc(Dictionary<string, int> d, string k, int n = 1) => d[k] = d.GetValueOrDefault(k) + n;

    public static string Run(int seeds = 8, string tag = "cp033", bool keepOut = true)
    {
        CombatTuning.Reset(); CombatTuning.pointBlankAwareness = keepOut;   // false = the pre-CP033 positioning
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var cat = U05ArchitectContent.Load();
        var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var setups = new (string name, Difficulty d, int key, int ilvl)[]
        { ("Normal", Difficulty.Normal, 0, 10), ("Heroic", Difficulty.Heroic, 0, 15), ("Mythic", Difficulty.Mythic, 0, 20), ("Mythic+4", Difficulty.Mythic, 4, 28) };
        var sb = new StringBuilder(); var json = new List<string>();
        foreach (var s in setups)
        {
            var A = new Acc();
            for (int seed = 1; seed <= seeds; seed++)
            {
                var plan = new LordPlan { difficulty = s.d, keyLevel = s.key, affix = s.key > 0 ? "tyrania" : null };
                var ex = new PartyExpedition(cat, (ulong)(seed * 101), plan);
                foreach (var h in ex.heroes) { foreach (var sl in CombatSim.Slots) h.gear[sl] = s.ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }
                foreach (var n in ExpeditionRunner.Encounters(slice))
                {
                    bool boss = n.kind == NodeKind.Boss, won = false;
                    for (int a = 0; a < 3 && !won; a++)
                    {
                        var sim = ex.Begin(n.label ?? n.id, ex.Enemies(slice, n), boss);
                        sim.UseArena(ArenaGrid.Open(Vector2.zero, boss ? 20f : 15f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                        var stuckFor = new Dictionary<int, float>();
                        var seenArea = new HashSet<(int, int)>();
                        int seenEv = 0; bool novaOpen = false;
                        while (sim.outcome == CombatOutcome.Running)
                        {
                            sim.Step();
                            var live = sim.LiveParty.ToList();
                            var enemies = sim.LiveEnemies.ToList();
                            if (enemies.Count == 0) continue;
                            for (; seenEv < sim.events.Count; seenEv++) if (sim.events[seenEv].kind == CombatEventKind.Telegraph && (sim.events[seenEv].text ?? "").Contains("Nowa śmierci")) novaOpen = true;
                            bool tankAlive = live.Any(x => x.role == HeroRole.Tank);
                            var novaCenters = novaOpen && tankAlive ? enemies.Where(e => e.isBoss).Select(e => e.pos).ToList() : new List<Vector2>();
                            bool priAlive = enemies.Any(e => e.unitRole is UnitRole.Summoner or UnitRole.Healer);
                            foreach (var h in live)
                            {
                                string r = h.role.ToString();
                                bool free = sim.time >= h.stunnedUntil && sim.time >= h.dodgingUntil && !h.escaping && h.casting == null;
                                Inc(A.samples, r);
                                var t = h.target >= 0 ? sim.Get(h.target) : null;
                                if (free && (t == null || !t.Alive)) Inc(A.noTarget, r);
                                if (free && t != null && t.Alive && t.side == Side.Dungeon && !sim.CanHit(h, t) && h.velocity.sqrMagnitude < 0.01f)
                                {
                                    Inc(A.stuck, r);
                                    stuckFor[h.id] = stuckFor.GetValueOrDefault(h.id) + CombatSim.Dt;
                                    if (stuckFor[h.id] > 2f && A.stuckNotes.Count < 6) { A.stuckNotes.Add($"{s.name} {n.label} {sim.time:0}s {h.name} ({r}) → {t.name} gap {Vector2.Distance(h.pos, t.pos):0.0} m"); stuckFor[h.id] = -999f; }
                                }
                                else if (stuckFor.ContainsKey(h.id) && stuckFor[h.id] > 0) stuckFor[h.id] = 0;
                                if (h.role is HeroRole.Ranged or HeroRole.Caster or HeroRole.Healer && novaCenters.Count > 0)
                                {
                                    Inc(A.novaSamples, r);
                                    if (novaCenters.Any(c => Vector2.Distance(c, h.pos) < CombatSim.NovaRadius + h.bodyRadius)) Inc(A.inNova, r);
                                }
                                if (h.role == HeroRole.Healer && free)
                                {
                                    A.healerSamples++;
                                    if (h.mana >= 10 && live.Any(x => x.Pct < 0.5f && Vector2.Distance(x.pos, h.pos) <= 30f) && t != null && t.side == Side.Dungeon && h.swing > 0 && h.swing >= h.attackInterval - CombatSim.Dt * 1.5f)
                                        A.healerIdleHurt++;                                   // just swung at an enemy while someone was low
                                }
                                if (priAlive && h.role is HeroRole.Melee or HeroRole.Ranged or HeroRole.Caster && free)
                                { A.priSamples++; if (t != null && (t.unitRole is UnitRole.Summoner or UnitRole.Healer)) A.priOn++; }
                                foreach (var ar in sim.areas) if (ar.Contains(h.pos, h.bodyRadius) && seenArea.Add((ar.id, h.id))) Inc(A.threatened, r);
                            }
                            var soft = live.Where(x => x.role != HeroRole.Tank).ToList();
                            A.stackSamples++;
                            if (soft.Any(x => soft.Count(y => Vector2.Distance(x.pos, y.pos) <= 2.5f) >= 3)) A.stack++;
                        }
                        A.fights++; if (sim.outcome == CombatOutcome.Victory) { A.wins++; won = true; }
                        var deaths = sim.events.Where(x => x.kind == CombatEventKind.Death && sim.Get(x.target) is { side: Side.Party }).ToList();
                        if (deaths.Count >= 1)
                        {
                            string fr = sim.Get(deaths[0].target).role.ToString();
                            A.deathsFirst++;
                            if (deaths.Count >= 2) { A.cascade[fr] = A.cascade.GetValueOrDefault(fr) + (deaths[1].t - deaths[0].t); Inc(A.cascadeN, fr); }
                        }
                        foreach (var ev in sim.events)
                            if (ev.kind == CombatEventKind.MechanicHit && sim.Get(ev.target) is { side: Side.Party } ht) Inc(A.hit, ht.role.ToString());
                    }
                    if (!won) break;
                }
            }
            string P(Dictionary<string, int> d) => string.Join(", ", A.samples.Keys.OrderBy(k => k).Select(k => $"{k} {d.GetValueOrDefault(k) / (float)A.samples[k]:P1}"));
            sb.AppendLine($"== {s.name} (ilvl {s.ilvl}{(s.key > 0 ? $", key {s.key}" : "")}): fights {A.fights}, wins {A.wins}");
            sb.AppendLine($"   stuck (free, target out of reach, not moving): {P(A.stuck)}");
            sb.AppendLine($"   no target while enemies live: {P(A.noTarget)}");
            sb.AppendLine($"   inside Death Nova radius: {string.Join(", ", A.novaSamples.Keys.OrderBy(k => k).Select(k => $"{k} {A.inNova.GetValueOrDefault(k) / (float)A.novaSamples[k]:P1}"))}");
            sb.AppendLine($"   healer attacking while an ally <50%: {A.healerIdleHurt / (float)Mathf.Max(1, A.healerSamples):P1} of free healer steps");
            sb.AppendLine($"   stacking (3+ non-tank heroes within 2.5 m): {A.stack / (float)Mathf.Max(1, A.stackSamples):P1}");
            sb.AppendLine($"   kill order: DPS on summoner/healer while one lives {A.priOn / (float)Mathf.Max(1, A.priSamples):P0} ({A.priSamples} samples)");
            sb.AppendLine($"   areas reached / hits: {string.Join(", ", A.threatened.Keys.OrderBy(k => k).Select(k => $"{k} {A.threatened[k]}/{A.hit.GetValueOrDefault(k)}"))}");
            sb.AppendLine($"   cascade (s to next death, by first to die): {string.Join(", ", A.cascadeN.Keys.Select(k => $"{k} {A.cascade[k] / A.cascadeN[k]:0.0}s ×{A.cascadeN[k]}"))}");
            foreach (var note in A.stuckNotes) sb.AppendLine($"   stuck >2 s: {note}");
            json.Add($"{{\"setup\": \"{s.name}\", \"ilvl\": {s.ilvl}, \"key\": {s.key}, \"fights\": {A.fights}, \"wins\": {A.wins}, " +
                     $"\"stuck\": {{{string.Join(", ", A.samples.Keys.Select(k => $"\"{k}\": {F(A.stuck.GetValueOrDefault(k) / (float)A.samples[k])}"))}}}, " +
                     $"\"no_target\": {{{string.Join(", ", A.samples.Keys.Select(k => $"\"{k}\": {F(A.noTarget.GetValueOrDefault(k) / (float)A.samples[k])}"))}}}, " +
                     $"\"in_nova\": {{{string.Join(", ", A.novaSamples.Keys.Select(k => $"\"{k}\": {F(A.inNova.GetValueOrDefault(k) / (float)A.novaSamples[k])}"))}}}, " +
                     $"\"healer_attacks_while_ally_low\": {F(A.healerIdleHurt / (float)Mathf.Max(1, A.healerSamples))}, \"stacking\": {F(A.stack / (float)Mathf.Max(1, A.stackSamples))}, " +
                     $"\"dps_on_priority_target\": {F(A.priOn / (float)Mathf.Max(1, A.priSamples))}, " +
                     $"\"areas_reached\": {{{string.Join(", ", A.threatened.Select(x => $"\"{x.Key}\": {x.Value}"))}}}, \"area_hits\": {{{string.Join(", ", A.hit.Select(x => $"\"{x.Key}\": {x.Value}"))}}}, " +
                     $"\"stuck_notes\": [{string.Join(", ", A.stuckNotes.Select(x => "\"" + x.Replace("\"", "'") + "\""))}]}}");
        }
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data", $"ai_behavior_{tag}.json"));
        File.WriteAllText(path, "{\n  \"tool\": \"tools/unity/u09/U09AiBehavior.cs\", \"seeds\": " + seeds + ", \"level\": \"detailed\",\n  \"setups\": [\n    " + string.Join(",\n    ", json) + "\n  ]\n}\n");
        CombatTuning.Reset();
        return sb.ToString();
    }
}

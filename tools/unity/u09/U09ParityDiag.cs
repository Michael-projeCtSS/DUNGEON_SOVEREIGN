// CP033 parity diagnosis: the Death King fight on the simplified and the detailed level of CombatSim with PAIRED seeds
// (same party, gear, skill, seed on both levels). Per level: win rate, paired outcome table (both / S only / D only /
// neither), damage taken per ability, healing done, mana spent, healer casting share, first death time, boss health
// left at a wipe, deaths by ability. Output: reports/U09/data/parity_diag_<tag>.json + text summary.
// Versioned copy: tools/unity/u09/U09ParityDiag.cs.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using UnityEngine;

public static class U09ParityDiag
{
    sealed class Acc
    {
        public int fights, wins, healerCastSteps, healerSteps, wards, focus, groups;
        public float time, firstDeath, bossLeft, wipes, healed, manaSpent, healerDeathAt, healerDeaths;
        public readonly Dictionary<string, float> taken = new();
        public readonly Dictionary<string, int> killedBy = new();
        public readonly Dictionary<string, float> byRole = new();
        public readonly Dictionary<string, int> hits = new(), casts = new();
        public readonly Dictionary<string, int> firstDead = new();
        public readonly List<bool> won = new();
    }

    static string F(float v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    static string What(string text)
    {
        // "<src> → <tgt>: <what> <amount>"
        int c = text.IndexOf(": "); if (c < 0) return text;
        var w = text.Substring(c + 2); int s = w.LastIndexOf(' ');
        return s > 0 ? w.Substring(0, s) : w;
    }

    public static string Run(int seeds = 120, string tag = "cp033", string cellsCsv = "N10,H15,M23", float ilvlShiftS = 0f, bool parity = true)
    {
        CombatTuning.simplifiedParity = parity;   // CP033 candidate rules (PD-009)
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var cat = U05ArchitectContent.Load();
        var slice = ArchitectDemoLayouts.VerticalSlice(cat);
        var all = new Dictionary<string, (Difficulty d, int ilvl)> { ["N10"] = (Difficulty.Normal, 10), ["H15"] = (Difficulty.Heroic, 15), ["M17"] = (Difficulty.Mythic, 17), ["M20"] = (Difficulty.Mythic, 20), ["M23"] = (Difficulty.Mythic, 23) };
        var n = ExpeditionRunner.Encounters(slice).First(x => (x.label ?? "").Contains("Król"));
        var sb = new StringBuilder(); var json = new List<string>();
        foreach (var cname in cellsCsv.Split(','))
        {
            var c = all[cname.Trim()];
            var acc = new[] { new Acc(), new Acc() };
            for (int lvl = 0; lvl < 2; lvl++)
                for (int s = 1; s <= seeds; s++)
                {
                    var plan = LordPlan.Preset("balanced"); plan.difficulty = c.d;
                    var ex = new PartyExpedition(cat, (ulong)(s * 37 + c.ilvl), plan);
                    int il = lvl == 0 ? Mathf.RoundToInt(c.ilvl + ilvlShiftS) : c.ilvl;
                    foreach (var h in ex.heroes) { h.skill = 0.6f; h.reaction = Mathf.Clamp01(0.6f + (h.role == HeroRole.Tank ? 0.05f : 0f)); foreach (var sl in CombatSim.Slots) h.gear[sl] = il; LootRules.Recompute(h); h.hp = h.maxHp; }
                    var sim = ex.Begin(n.label ?? n.id, ex.Enemies(slice, n), true);
                    if (lvl == 1) sim.UseArena(ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                    var A = acc[lvl];
                    var healer = sim.Party.FirstOrDefault(h => h.role == HeroRole.Healer);
                    var boss = sim.LiveEnemies.FirstOrDefault(e => e.isBoss);
                    float lastMana = healer != null ? healer.mana : 0;
                    while (sim.outcome == CombatOutcome.Running)
                    {
                        sim.Step();
                        if (healer != null && healer.Alive)
                        {
                            A.healerSteps++; if (healer.casting != null) A.healerCastSteps++;
                            if (healer.mana < lastMana) A.manaSpent += lastMana - healer.mana;
                            lastMana = healer.mana;
                        }
                    }
                    A.fights++; A.time += sim.time;
                    bool win = sim.outcome == CombatOutcome.Victory; A.won.Add(win); if (win) A.wins++;
                    if (!win && boss != null) { A.wipes++; A.bossLeft += boss.Pct; }
                    var last = new Dictionary<int, string>(); float first = sim.time; string firstRole = "none";
                    float tankDeath = sim.events.Where(x => x.kind == CombatEventKind.Death && sim.Get(x.target) is { role: HeroRole.Tank, side: Side.Party }).Select(x => x.t).DefaultIfEmpty(9999f).First();
                    float enr = sim.events.Where(x => x.kind == CombatEventKind.Enrage).Select(x => x.t).DefaultIfEmpty(9999f).First();
                    A.casts["enraged"] = A.casts.GetValueOrDefault("enraged") + (enr < 9000 ? 1 : 0); A.casts["tankdeath_x10"] = A.casts.GetValueOrDefault("tankdeath_x10") + (int)(Mathf.Min(tankDeath, sim.time) * 10 / seeds);
                    foreach (var ev in sim.events)
                    {
                        var src = sim.Get(ev.source); var tgt = sim.Get(ev.target);
                        if ((ev.kind == CombatEventKind.Attack || ev.kind == CombatEventKind.MechanicHit) && tgt != null && tgt.side == Side.Party)
                        {
                            var k = (src == null ? "mech:" : src.isBoss ? "boss:" : "add:") + What(ev.text ?? "");
                            A.taken[k] = A.taken.GetValueOrDefault(k) + ev.amount; last[tgt.id] = k;
                            { var hk = tgt.role + "/" + What(ev.text ?? ""); A.hits[hk] = A.hits.GetValueOrDefault(hk) + 1; if (src != null && src.isBoss && ev.t < tankDeath) { var lk2 = "alive_" + tgt.role + "/" + What(ev.text ?? ""); A.byRole[lk2] = A.byRole.GetValueOrDefault(lk2) + ev.amount; }
                            if (src == null && ev.t < tankDeath) { var lk3 = "alive_" + tgt.role + "/" + What(ev.text ?? ""); A.byRole[lk3] = A.byRole.GetValueOrDefault(lk3) + ev.amount; }
                            if (src != null && src.isBoss && tgt.role != HeroRole.Tank && ev.t < tankDeath) { var lk = "liveTankSwing_" + tgt.role; A.casts[lk] = A.casts.GetValueOrDefault(lk) + 1; } }
                            var rk = tgt.role + "/" + (src == null ? "mech" : src.isBoss ? "boss" : "add"); A.byRole[rk] = A.byRole.GetValueOrDefault(rk) + ev.amount;
                        }
                        if (ev.kind == CombatEventKind.Heal && src != null && src.side == Side.Party) A.healed += ev.amount;
                        if (ev.kind == CombatEventKind.Attack && src != null && src.side == Side.Party && ev.t < Mathf.Min(tankDeath, enr)) { var dk = "dps_" + src.role; A.byRole[dk] = A.byRole.GetValueOrDefault(dk) + ev.amount; A.byRole["dps_window"] = A.byRole.GetValueOrDefault("dps_window"); }
                        if (src != null && src.isBoss && (ev.kind == CombatEventKind.Ability || ev.kind == CombatEventKind.Telegraph)) { var t2 = ev.text ?? ""; string ck = t2.Contains("Rozpłatanie") ? "cleave" : t2.Contains("Nowa śmierci") && ev.kind == CombatEventKind.Telegraph && ev.amount > 0 ? "nova" : null; if (ck != null) A.casts[ck] = A.casts.GetValueOrDefault(ck) + 1; }
                        if (src != null && src.isBoss && ev.kind == CombatEventKind.Attack && (ev.text ?? "").Contains("cios")) { var sk = "swing"; A.casts[sk] = A.casts.GetValueOrDefault(sk) + 1; }
                        if (ev.kind == CombatEventKind.Defensive && (ev.text ?? "").Contains("Pancerz wiary")) A.wards++;
                        if (ev.kind == CombatEventKind.Resource && (ev.text ?? "").Contains("skupienia")) A.focus++;
                        if (ev.kind == CombatEventKind.Cast && (ev.text ?? "").Contains("uzdrowienia")) A.groups++;
                        if (ev.kind == CombatEventKind.Death && tgt != null && tgt.side == Side.Party)
                        {
                            if (ev.t < first) { first = ev.t; firstRole = tgt.role.ToString(); }
                            var k = last.TryGetValue(tgt.id, out var kk) ? kk : "other";
                            A.killedBy[k] = A.killedBy.GetValueOrDefault(k) + 1;
                            if (tgt.role == HeroRole.Healer) { A.healerDeaths++; A.healerDeathAt += ev.t; }
                        }
                    }
                    A.byRole["dps_window"] = A.byRole.GetValueOrDefault("dps_window") + Mathf.Min(Mathf.Min(tankDeath, enr), sim.time); A.firstDeath += first; A.firstDead[firstRole] = A.firstDead.GetValueOrDefault(firstRole) + 1;
                }
            int both = 0, sOnly = 0, dOnly = 0, none = 0;
            for (int i = 0; i < seeds; i++) { bool a = acc[0].won[i], b = acc[1].won[i]; if (a && b) both++; else if (a) sOnly++; else if (b) dOnly++; else none++; }
            sb.AppendLine($"== {cname} (ilvl S {c.ilvl + ilvlShiftS} / D {c.ilvl}), seeds {seeds}: both {both}, S only {sOnly}, D only {dOnly}, neither {none}");
            var lj = new List<string>();
            for (int lvl = 0; lvl < 2; lvl++)
            {
                var A = acc[lvl]; string L = lvl == 0 ? "S" : "D";
                float tt = A.taken.Values.Sum();
                sb.AppendLine($"  {L}: win {A.wins / (float)A.fights:P0} t {A.time / A.fights:0}s firstDeath {A.firstDeath / A.fights:0}s bossLeft@wipe {(A.wipes > 0 ? A.bossLeft / A.wipes : 0):P0} healed/s {A.healed / A.time:0} mana/s {A.manaSpent / A.time:0.00} healerCasting {(A.healerSteps > 0 ? A.healerCastSteps / (float)A.healerSteps : 0):P0} wards {A.wards} focus {A.focus} group {A.groups} healerDeaths {A.healerDeaths} dtps {tt / A.time:0}");
                foreach (var kv in A.taken.OrderByDescending(x => x.Value).Take(9)) sb.AppendLine($"     taken {kv.Key,-34} {kv.Value / A.time,6:0.0}/s  ({kv.Value / tt:P0})");
                sb.AppendLine("     dps before tank death/enrage: " + string.Join(", ", A.byRole.Where(x => x.Key.StartsWith("dps_") && x.Key != "dps_window").OrderBy(x => x.Key).Select(x => $"{x.Key.Substring(4)} {x.Value / A.byRole["dps_window"]:0}")) + $" total {A.byRole.Where(x => x.Key.StartsWith("dps_") && x.Key != "dps_window").Sum(x => x.Value) / A.byRole["dps_window"]:0}");
                sb.AppendLine("     casts: " + string.Join(", ", A.casts.Select(x => $"{x.Key} {x.Value}")) + " | per cast: " + string.Join(", ", A.hits.Where(x => x.Key.EndsWith("Rozpłatanie") || x.Key.EndsWith("Nowa śmierci") || x.Key.EndsWith("/cios")).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value / (float)A.casts.GetValueOrDefault(x.Key.EndsWith("Rozpłatanie") ? "cleave" : x.Key.EndsWith("cios") ? "swing" : "nova", 1):0.00}")));
                sb.AppendLine("     taken while tank alive (/s of window): " + string.Join(", ", A.byRole.Where(x => x.Key.StartsWith("alive_")).OrderByDescending(x => x.Value).Take(10).Select(x => $"{x.Key.Substring(6)} {x.Value / A.byRole["dps_window"]:0.0}")));
                sb.AppendLine("     first to die: " + string.Join(", ", A.firstDead.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
                sb.AppendLine("     killed by: " + string.Join(", ", A.killedBy.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
                lj.Add($"\"{(lvl == 0 ? "simplified" : "detailed")}\": {{\"win\": {F(A.wins / (float)A.fights)}, \"mean_s\": {F(A.time / A.fights)}, \"first_death_s\": {F(A.firstDeath / A.fights)}, \"boss_left_at_wipe\": {F(A.wipes > 0 ? A.bossLeft / A.wipes : 0)}, \"healed_ps\": {F(A.healed / A.time)}, \"mana_spent_ps\": {F(A.manaSpent / A.time)}, \"healer_casting\": {F(A.healerSteps > 0 ? A.healerCastSteps / (float)A.healerSteps : 0)}, \"wards\": {A.wards}, \"focus\": {A.focus}, \"group_heals\": {A.groups}, \"healer_deaths\": {F(A.healerDeaths)}, \"damage_taken_ps\": {F(tt / A.time)}, " +
                       $"\"taken_ps\": {{{string.Join(", ", A.taken.OrderByDescending(x => x.Value).Select(x => $"\"{x.Key}\": {F(x.Value / A.time)}"))}}}, \"killed_by\": {{{string.Join(", ", A.killedBy.OrderByDescending(x => x.Value).Select(x => $"\"{x.Key}\": {x.Value}"))}}}}}");
            }
            json.Add($"{{\"cell\": \"{cname}\", \"ilvl_simplified\": {F(c.ilvl + ilvlShiftS)}, \"ilvl_detailed\": {c.ilvl}, \"paired\": {{\"both\": {both}, \"simplified_only\": {sOnly}, \"detailed_only\": {dOnly}, \"neither\": {none}}}, {string.Join(", ", lj)}}}");
        }
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data", $"parity_diag_{tag}.json"));
        File.WriteAllText(path, "{\n  \"tool\": \"tools/unity/u09/U09ParityDiag.cs\", \"encounter\": \"Death King\", \"seeds\": " + seeds + ", \"skill\": 0.6, \"note\": \"paired seeds, fresh party, first attempt\",\n  \"cells\": [\n    " + string.Join(",\n    ", json) + "\n  ]\n}\n");
        CombatTuning.Reset();
        return sb.ToString();
    }
}

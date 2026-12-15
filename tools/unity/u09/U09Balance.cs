using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEngine;

/// CP028: balance probes on the shared runtime (no demo logic here).
/// Matrix(): clear rate of the whole slice per gear level × player skill × difficulty (the standard 5-hero composition),
///           first-attempt rate on the final boss, and the effect of encounter knowledge.
/// Season(): the living world over N days for each lord preset (same population, rivals and seeds) – visits, souls,
///           reputation, unlocks, hero progression. Writes reports/U09/data/balance_cp028.json.
public static class U09Balance
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static ArchitectCatalog Cat() => AssetDatabase.LoadAssetAtPath<ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
    static string F(float v) => v.ToString("0.00", IC);

    static PartyExpedition Party(ArchitectCatalog cat, int ilvl, float skill, float knowledge, ulong seed, LordPlan plan)
    {
        var ex = new PartyExpedition(cat, seed, plan);
        foreach (var h in ex.heroes)
        {
            h.skill = skill; h.reaction = Mathf.Clamp01(skill + (h.role == HeroRole.Tank ? 0.05f : 0f));
            foreach (var s in CombatSim.Slots) h.gear[s] = ilvl;
            LootRules.Recompute(h); h.hp = h.maxHp;
            if (knowledge > 0) { h.knowledge["bone_lord"] = knowledge; h.knowledge["death_king"] = knowledge; }
        }
        return ex;
    }

    public static string Matrix(int seeds) => MatrixTagged(seeds, "cp028");

    /// <summary>CP031: the same matrix written under another tag (balance_matrix_&lt;tag&gt;.json) so earlier evidence stays.</summary>
    public static string MatrixTagged(int seeds, string tag)
    {
        var cat = Cat(); var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var sb = new StringBuilder(); var json = new List<string>();
        int[] gear = { 10, 14, 18, 22, 26 };
        (string n, float s)[] skills = { ("Nowicjusz", 0.4f), ("Regularny", 0.6f), ("Weteran", 0.8f) };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (Difficulty d in new[] { Difficulty.Normal, Difficulty.Heroic, Difficulty.Mythic })
        {
            sb.AppendLine($"== {d} (zalecany poziom {DifficultyRules.Of(d).recommendedIlvl})");
            foreach (var (sn, sv) in skills)
            {
                var row = new StringBuilder($"{sn,-10}");
                foreach (var g in gear)
                    foreach (var k in new[] { 0f, 0.8f })
                    {
                        int clear = 0, first = 0, wipes = 0;
                        for (int s = 1; s <= seeds; s++)
                        {
                            var plan = LordPlan.Preset("balanced"); plan.difficulty = d;
                            var ex = Party(cat, g, sv, k, (ulong)(s * 31 + g), plan);
                            var r = ExpeditionRunner.Run(ex, l);
                            if (r.cleared) clear++;
                            if (r.trail.EndsWith(" W") || r.trail == "W W W W") first++;
                            wipes += ex.wipes;
                        }
                        float cr = clear / (float)seeds;
                        row.Append($" | {g}{(k > 0 ? "z" : " ")} {cr,4:P0}");
                        json.Add($"{{\"difficulty\": \"{d}\", \"skill\": \"{sn}\", \"ilvl\": {g}, \"knowledge\": {F(k)}, \"clear\": {F(cr)}, \"king_first_try\": {F(first / (float)seeds)}, \"wipes\": {F(wipes / (float)seeds)}}}");
                    }
                sb.AppendLine(row.ToString());
            }
        }
        var path = Out($"balance_matrix_{tag}.json");
        File.WriteAllText(path, ("{\n  \"generated\": \"" + tag.ToUpperInvariant() + " U09Balance.Matrix\",\n  \"seeds\": " + seeds + ",\n  \"note\": \"z = wiedza o bossach 0.8\",\n  \"cells\": [\n    " + string.Join(",\n    ", json) + "\n  ],\n  \"ms\": " + sw.ElapsedMilliseconds + "\n}\n").Replace("\n", "\r\n"));
        return sb + $"{sw.ElapsedMilliseconds} ms (z = wiedza 0,8) → {path}";
    }

    public static string Season(int days, int seeds, int population)
    {
        var cat = Cat();
        var sb = new StringBuilder(); var json = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var preset in LordPlan.Presets)
        {
            var acc = new Dictionary<string, float>();
            void Add(string k, float v) => acc[k] = (acc.TryGetValue(k, out var o) ? o : 0) + v / seeds;
            string sample = null;
            for (int s = 1; s <= seeds; s++)
            {
                var w = HeroWorld.Standard(cat, LordPlan.Preset(preset), population, (ulong)(s * 101));
                float g0 = w.heroes.Average(h => h.GearLevel);
                for (int d = 0; d < days; d++) w.Day();
                var p = w.Player;
                var mine = w.records.Where(r => r.domain == "player").ToList();
                Add("visits", p.totalVisits); Add("share", w.records.Count == 0 ? 0 : mine.Count / (float)w.records.Count);
                Add("souls", p.eco.souls); Add("income", p.eco.income); Add("loot_paid", p.eco.lootPaid); Add("upkeep", p.eco.upkeepPaid);
                Add("reputation", p.eco.reputation); Add("unlocked", (int)p.unlocked + (p.maxKey > 0 ? 1 : 0));
                Add("clear_rate", mine.Count == 0 ? 0 : mine.Count(r => r.cleared) / (float)mine.Count);
                Add("deaths", p.heroDeaths); Add("upgrades", mine.Sum(r => r.upgrades));
                Add("hero_gear_gain", w.heroes.Average(h => h.GearLevel) - g0);
                Add("expeditions_total", w.records.Count);
                if (s == 1) sample = string.Join(" | ", w.feed.Where(f => f.Contains("Nekropolia")).Skip(5).Take(3));
            }
            string line = string.Join(", ", acc.Select(kv => $"\"{kv.Key}\": {F(kv.Value)}"));
            json.Add($"{{\"preset\": \"{preset}\", \"name\": \"{LordPlan.Preset(preset).name}\", \"setup_cost\": {LordPlan.Preset(preset).Cost}, \"daily_upkeep\": {8 + LordPlan.Preset(preset).Upkeep}, {line}}}");
            sb.AppendLine($"{LordPlan.Preset(preset).name,-34} wizyty {acc["visits"],5:0.0} ({acc["share"]:P0}) dusze {acc["souls"],6:0} rep {acc["reputation"],4:0} odblok {acc["unlocked"]:0.0} ukończ {acc["clear_rate"]:P0} polegli {acc["deaths"]:0} ulepsz {acc["upgrades"]:0} sprzęt+{acc["hero_gear_gain"]:0.0}");
            sb.AppendLine("   " + sample);
        }
        var path = Out("lord_season_cp028.json");
        File.WriteAllText(path, ("{\n  \"generated\": \"CP028 U09Balance.Season\",\n  \"days\": " + days + ", \"seeds\": " + seeds + ", \"population\": " + population + ",\n  \"presets\": [\n    " + string.Join(",\n    ", json) + "\n  ],\n  \"ms\": " + sw.ElapsedMilliseconds + "\n}\n").Replace("\n", "\r\n"));
        return sb + $"{sw.ElapsedMilliseconds} ms → {path}";
    }

    /// One world, printed day by day (for reading the feed and the books).
    public static string Diary(int days, int population, string preset)
    {
        var w = HeroWorld.Standard(Cat(), LordPlan.Preset(preset), population, 101);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int d = 0; d < days; d++) w.Day();
        var sb = new StringBuilder($"{days} dni, {population} bohaterów, {w.records.Count} wypraw, {sw.ElapsedMilliseconds} ms\n");
        foreach (var d in w.domains)
            sb.AppendLine($"{d.dungeon}: wizyty {d.totalVisits} (N/H/M {d.visits[0]}/{d.visits[1]}/{d.visits[2]}, ukończ. {d.clears[0]}/{d.clears[1]}/{d.clears[2]}), dusze {d.eco.souls}, rep {d.eco.reputation:0}, poziom {d.unlocked}{(d.maxKey > 0 ? "+" : "")}");
        sb.AppendLine("gear: " + string.Join(" ", w.heroes.GroupBy(h => (int)h.GearLevel / 2 * 2).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}")));
        sb.AppendLine("lvl: " + string.Join(" ", w.heroes.GroupBy(h => h.c.level).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}")));
        foreach (var f in w.feed.Skip(System.Math.Max(0, w.feed.Count - 25))) sb.AppendLine(f);
        return sb.ToString();
    }

    /// The same scenarios on both levels of the simulation (simplified for distant expeditions, detailed spatial arena).
    

    public static string Agreement(int seeds, float dodgeBias, float bossHp, float bossPower) => AgreementTagged(seeds, dodgeBias, bossHp, bossPower, "cp028");

    public static string AgreementTagged(int seeds, float dodgeBias, float bossHp, float bossPower, string tag)
    {
        if (dodgeBias >= 0) CombatTuning.dodgeBias = dodgeBias; if (bossHp > 0) CombatTuning.bossHp = bossHp; if (bossPower > 0) CombatTuning.bossPower = bossPower;
        var cat = Cat(); var l = ArchitectDemoLayouts.VerticalSlice(cat);
        var sb = new StringBuilder(); var json = new List<string>();
        foreach (var (d, g, sk) in new[] { (Difficulty.Normal, 10, 0.4f), (Difficulty.Normal, 10, 0.6f), (Difficulty.Heroic, 15, 0.6f), (Difficulty.Mythic, 20, 0.6f), (Difficulty.Mythic, 20, 0.8f) })
        {
            float[] clear = new float[2], wipes = new float[2], time = new float[2];
            for (int lvl = 0; lvl < 2; lvl++)
                for (int s = 1; s <= seeds; s++)
                {
                    var plan = LordPlan.Preset("balanced"); plan.difficulty = d;
                    var ex = Party(cat, g, sk, 0, (ulong)(s * 31 + g), plan);
                    var r = ExpeditionRunner.Run(ex, l, spatial: lvl == 1);
                    clear[lvl] += r.cleared ? 1f / seeds : 0; wipes[lvl] += ex.wipes / (float)seeds; time[lvl] += r.time / seeds;
                }
            sb.AppendLine($"{d} {g}/{sk:0.0}: uproszczony {clear[0]:P0} ({wipes[0]:0.0} por.) | szczegółowy {clear[1]:P0} ({wipes[1]:0.0} por.)");
            json.Add($"{{\"difficulty\": \"{d}\", \"ilvl\": {g}, \"skill\": {F(sk)}, \"simplified_clear\": {F(clear[0])}, \"simplified_wipes\": {F(wipes[0])}, \"detailed_clear\": {F(clear[1])}, \"detailed_wipes\": {F(wipes[1])}}}");
        }
        var path = Out($"level_agreement_{tag}.json");
        File.WriteAllText(path, ("{\n  \"generated\": \"" + tag.ToUpperInvariant() + " U09Balance.Agreement\",\n  \"seeds\": " + seeds + ",\n  \"cells\": [\n    " + string.Join(",\n    ", json) + "\n  ]\n}\n").Replace("\n", "\r\n"));
        return sb + "→ " + path;
    }

    static string Out(string n) => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data/" + n));
}

public static class U09Tune
{
    static U09Tune() { }
    /// Quick probe of the balance constants: key cells only. Leaves the statics set until the next domain reload.
    public static string Probe(float mobHp, float mobPower, float bossHp, float bossPower, int seeds)
        => ProbeProfiles(mobHp, mobPower, bossHp, bossPower, -1f, -1f, seeds);

    /// CP031: also the Heroic / Mythic enemy power (negative = keep the current value).
    public static string ProbeProfiles(float mobHp, float mobPower, float bossHp, float bossPower, float heroicPower, float mythicPower, int seeds)
    {
        CombatTuning.mobHp = mobHp; CombatTuning.mobPower = mobPower; CombatTuning.bossHp = bossHp; CombatTuning.bossPower = bossPower;
        if (heroicPower > 0) CombatTuning.heroicPower = heroicPower; if (mythicPower > 0) CombatTuning.mythicPower = mythicPower;
        var cat = UnityEditor.AssetDatabase.LoadAssetAtPath<DungeonSovereign.Architect.ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        var l = DungeonSovereign.Architect.ArchitectDemoLayouts.VerticalSlice(cat);
        var cells = new (Difficulty d, int g, float s)[] {
            (Difficulty.Normal, 10, 0.4f), (Difficulty.Normal, 10, 0.6f), (Difficulty.Normal, 10, 0.8f), (Difficulty.Normal, 14, 0.6f),
            (Difficulty.Heroic, 10, 0.6f), (Difficulty.Heroic, 15, 0.4f), (Difficulty.Heroic, 15, 0.6f), (Difficulty.Heroic, 15, 0.8f),
            (Difficulty.Mythic, 15, 0.6f), (Difficulty.Mythic, 20, 0.4f), (Difficulty.Mythic, 20, 0.6f), (Difficulty.Mythic, 20, 0.8f), (Difficulty.Mythic, 24, 0.6f) };
        var sb = new System.Text.StringBuilder();
        foreach (var (d, g, sk) in cells)
        {
            int clear = 0, first = 0, wip = 0; var stops = new System.Collections.Generic.Dictionary<string, int>();
            for (int s = 1; s <= seeds; s++)
            {
                var plan = LordPlan.Preset("balanced"); plan.difficulty = d;
                var ex = new PartyExpedition(cat, (ulong)(s * 31 + g), plan);
                foreach (var h in ex.heroes) { h.skill = sk; h.reaction = sk; foreach (var sl in CombatSim.Slots) h.gear[sl] = g; LootRules.Recompute(h); h.hp = h.maxHp; }
                var r = ExpeditionRunner.Run(ex, l);
                if (r.cleared) clear++; if (r.trail == "W W W W") first++; wip += ex.wipes;
                if (r.stoppedAt != null) stops[r.stoppedAt] = (stops.TryGetValue(r.stoppedAt, out var o) ? o : 0) + 1;
            }
            sb.Append($"{d.ToString()[0]}{g}/{sk:0.0}: {clear * 100 / seeds}% (bez porażki {first * 100 / seeds}%, por. {wip / (float)seeds:0.0}) {string.Join(",", stops.Select(kv => kv.Key.Split(' ')[0] + kv.Value))}\n");
        }
        return sb.ToString();
    }
}

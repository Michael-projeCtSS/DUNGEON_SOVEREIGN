using System;
using System.IO;
using System.Linq;
using System.Globalization;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;

static class Batch
{
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int n = int.Parse(args[0]);
        Console.WriteLine(U05ArchitectContent.Build());
        var catalog = U05ArchitectContent.Load();
        var layout = ArchitectDemoLayouts.VerticalSlice(catalog);
        using var runs = File.CreateText(Path.Combine(args[1], $"runs_{n}.csv"));
        using var heroes = File.CreateText(Path.Combine(args[1], $"heroes_{n}.csv"));
        using var fights = File.CreateText(Path.Combine(args[1], $"fights_{n}.csv"));
        runs.WriteLine("seed,plan,difficulty,cleared,stopped_at,seconds,bosses,fights,wipes,deaths,will_spent,loot,gear_end,trail");
        heroes.WriteLine("seed,name,role,skill,reaction,level_end,max_hp_end,power_end,armor_end,gear_end");
        fights.WriteLine("seed,index,encounter,outcome,seconds,interrupts,dodges,mistakes,heals,will_spent");
        int clears = 0, pulls = 0, wipes = 0, deaths = 0, actions = 0, timeouts = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var plan = LordPlan.Preset("balanced");
            plan.autoWill = bool.Parse(args[2]);
            plan.reserveFinalWill = bool.Parse(args[3]);
            var ex = new PartyExpedition(catalog, (ulong)seed, plan);
            int will = ex.lordWill;
            var result = ExpeditionRunner.Run(ex, layout, spatial:false, keepSims:true);
            int spent = will - ex.lordWill;
            runs.WriteLine($"{seed},{plan.id},{plan.difficulty},{result.cleared},{result.stoppedAt},{result.time:F1},{result.bossesKilled},{ex.fights},{ex.wipes},{ex.heroDeaths},{spent},{ex.loot.Count},{ex.GearScore:F2},{result.trail}");
            foreach (var h in ex.heroes)
                heroes.WriteLine($"{seed},{h.name},{h.role},{h.skill},{h.reaction},{h.level},{h.maxHp},{h.power},{h.armor},{h.gear.Values.Average():F2}");
            int index = 0;
            foreach (var sim in result.fights)
            {
                int Count(CombatEventKind kind) => sim.events.Count(e => e.kind == kind);
                int used = sim.lordWillStart - sim.lordWill;
                fights.WriteLine($"{seed},{++index},{sim.encounterName},{sim.outcome},{sim.time:F1},{Count(CombatEventKind.Interrupt)},{Count(CombatEventKind.Dodge)},{Count(CombatEventKind.Mistake)},{Count(CombatEventKind.Heal)},{used}");
                if (sim.outcome == CombatOutcome.Timeout) timeouts++;
                if (seed == 1 && index == 1)
                    File.WriteAllLines(Path.Combine(args[1], $"trace_{n}.txt"), sim.events.Select(e => e.ToString()));
                actions += used;
            }
            if (index != ex.fights || index == 0) throw new InvalidDataException("Fight count mismatch");
            if (result.cleared) clears++;
            pulls += index;
            wipes += ex.wipes;
            deaths += ex.heroDeaths;
        }
        Console.WriteLine($"N={n} clears={clears} fights={pulls} wipes={wipes} deaths={deaths} interventions={actions} timeouts={timeouts}");
    }
}

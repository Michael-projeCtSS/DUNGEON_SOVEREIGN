// U09 CP031: the event log of the fight the game just played (PartyRunner's encounter), summarised by kind plus the
// role-specific lines (healer ward / focus, boss spear, interrupts, taunts, deaths). Writes reports/U09/data/<name>.txt.
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEngine;
public static class U09FightLog
{
    public static string Dump(string name)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        var sim = r && r.encounter ? r.encounter.Sim : null;
        if (sim == null) return "no fight";
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"{sim.encounterName}: {sim.outcome} after {sim.time:0.0} s, {sim.events.Count} events");
        sb.AppendLine("by kind: " + string.Join(", ", sim.events.GroupBy(e => e.kind).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
        foreach (var e in sim.events.Where(e => e.kind is CombatEventKind.Defensive or CombatEventKind.Resource or CombatEventKind.Interrupt or CombatEventKind.Taunt or CombatEventKind.Death or CombatEventKind.Phase or CombatEventKind.Enrage or CombatEventKind.Victory or CombatEventKind.Wipe || e.text.Contains("Kościana włócznia") || (e.kind == CombatEventKind.Cast && e.text.Contains("skupienia"))))
            sb.AppendLine($"{e.t,6:0.0} {e.kind,-10} {e.text}");
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../reports/U09/data", name + ".txt"));
        System.IO.File.WriteAllText(path, sb.ToString());
        return sb.ToString().Substring(0, System.Math.Min(1500, sb.Length));
    }
}

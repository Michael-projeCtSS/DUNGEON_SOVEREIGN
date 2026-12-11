using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEditor;

// CP026: headless check of the vertical slice layout and a full simulated expedition (no view).
public static class U09Slice
{
    public static string Sim(int seed, int lordWill)
    {
        var cat = AssetDatabase.LoadAssetAtPath<ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        var sb = new StringBuilder();
        DungeonLayout l;
        try { l = ArchitectDemoLayouts.VerticalSlice(cat); }
        catch (System.Exception e) { return "LAYOUT FAIL: " + e.Message; }
        var rep = ProgressionValidator.Validate(l, cat);
        sb.AppendLine($"layout ok, rooms {l.rooms.Count}, canOpen {rep.CanOpen}");
        foreach (var i in rep.issues) sb.AppendLine($"  {i.severity} {i.code}: {i.message}");
        var ex = new PartyExpedition(cat, (ulong)seed) { lordWill = lordWill };
        foreach (var n in l.progression.nodes.Where(n => n.groupIds.Count + n.bossIds.Count > 0))
        {
            var enemies = ex.Enemies(l, n);
            for (int attempt = 1; attempt <= ex.maxAttempts; attempt++)
            {
                var sim = ex.Begin(n.label, n.kind == NodeKind.Boss ? enemies.Select(Clone).ToList() : enemies.Select(Clone).ToList(), n.kind == NodeKind.Boss);
                int used = 0;
                while (sim.outcome == CombatOutcome.Running)
                {
                    sim.Step();
                    var boss = sim.Enemies.FirstOrDefault(e => e.isBoss);
                    if (boss != null && sim.lordWill > 0 && ((used == 0 && boss.Pct < 0.75f) || (used == 1 && boss.Pct < 0.45f) || (used == 2 && boss.Pct < 0.2f)))
                    { sim.Intervene(used == 0 ? LordAction.Reinforce : used == 1 ? LordAction.Trap : LordAction.Empower); used++; }
                }
                var c = sim.events.GroupBy(e => e.kind).ToDictionary(g => g.Key, g => g.Count());
                var tank = sim.Party.First(h => h.role == HeroRole.Tank);
                var bossC = sim.Enemies.FirstOrDefault(e => e.isBoss);
                int tankHits = sim.events.Count(e => e.kind == CombatEventKind.Attack && sim.Get(e.source)?.side == Side.Dungeon && e.target == tank.id);
                int allHits = sim.events.Count(e => e.kind == CombatEventKind.Attack && sim.Get(e.source)?.side == Side.Dungeon);
                sb.AppendLine($"{n.label} #{attempt}: {sim.outcome} {sim.time:0.0}s enemies {sim.Enemies.Count()} deadHeroes {sim.Party.Count(h => !h.Alive)} tankShare {(allHits > 0 ? 100f * tankHits / allHits : 0):0}% " +
                              $"heals {(c.TryGetValue(CombatEventKind.Heal, out var vHeal) ? vHeal : 0)} taunts {(c.TryGetValue(CombatEventKind.Taunt, out var vTaunt) ? vTaunt : 0)} telegraph {(c.TryGetValue(CombatEventKind.Telegraph, out var vTelegraph) ? vTelegraph : 0)} dodge {(c.TryGetValue(CombatEventKind.Dodge, out var vDodge) ? vDodge : 0)} " +
                              $"interrupt {(c.TryGetValue(CombatEventKind.Interrupt, out var vInterrupt) ? vInterrupt : 0)} summon {(c.TryGetValue(CombatEventKind.Summon, out var vSummon) ? vSummon : 0)} phase {(c.TryGetValue(CombatEventKind.Phase, out var vPhase) ? vPhase : 0)} lord {used}" +
                              (bossC != null ? $" bossHP {bossC.maxHp:0}" : ""));
                ex.Finish(sim, n.kind == NodeKind.Boss ? 3 : n.kind == NodeKind.Elite ? 2 : 1, n.kind is NodeKind.Boss or NodeKind.MiniBoss, n.kind == NodeKind.Elite);
                if (sim.outcome == CombatOutcome.Victory) break;
            }
        }
        sb.AppendLine($"wipes {ex.wipes}, gear {ex.GearScore:0.0}");
        foreach (var j in ex.journal.Where(j => j.StartsWith("Łup"))) sb.AppendLine("  " + j);
        return sb.ToString();
    }

    static Combatant Clone(Combatant e)
    {
        var c = new Combatant
        {
            name = e.name, side = e.side, unitRole = e.unitRole, isBoss = e.isBoss, isElite = e.isElite, isAdd = e.isAdd, unitId = e.unitId, prefabPath = e.prefabPath,
            maxHp = e.maxHp, hp = e.maxHp, power = e.power, armor = e.armor, attackInterval = e.attackInterval, range = e.range, boss = e.boss,
        };
        c.abilities.AddRange(e.abilities);
        return c;
    }
}

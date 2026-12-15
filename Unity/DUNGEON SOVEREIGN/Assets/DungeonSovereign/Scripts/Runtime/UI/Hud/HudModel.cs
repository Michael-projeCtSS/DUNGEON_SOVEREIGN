using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.UI.Hud
{
    /// <summary>A status shown on a frame: label, semantic kind (USS class) and seconds left (from the simulation).</summary>
    public struct HudStatus { public string label, kind; public float left; }

    public sealed class HeroVm
    {
        public int id; public string name, className, spec, role; public int level;
        public float hp, maxHp, res, maxRes; public ResourceKind resKind; public bool alive, bossTarget;
        public readonly List<HudStatus> states = new();
        public string cast; public float castPct;
        public string cdKey; public float cdLeft, cdTotal;
        public float Pct => maxHp > 0 ? Mathf.Clamp01(hp / maxHp) : 0;
    }

    public sealed class BossVm
    {
        public int id; public string name, phase, cast; public float hp, maxHp, castPct, castLeft, enrageLeft; public bool enraged, castInterruptible, alive;
        public readonly List<float> phaseMarks = new();
        public float Pct => maxHp > 0 ? Mathf.Clamp01(hp / maxHp) : 0;
    }

    public struct FoeVm { public int id; public string name; public float pct; public bool elite, alive; }

    /// <summary>
    /// Roadmap UI-01: the HUD's data adapter. Reads the authoritative runtime state (CombatSim through EncounterView,
    /// the party expedition, the lord plan and the world snapshot) into plain view models; the view never computes
    /// combat rules, never owns a timer and never writes back except through existing commands (CombatSim.Intervene).
    /// Cooldown totals are remembered from the moment a cooldown is first observed (the simulation stores ready-at only).
    /// </summary>
    public sealed class HudModel
    {
        public readonly List<HeroVm> party = new();
        public BossVm boss;
        public readonly List<FoeVm> foes = new();
        public string encounter; public int attempt; public float time;
        public bool fighting;
        readonly Dictionary<(int, string), (float readyAt, float total)> cdSeen = new();

        public static readonly Dictionary<string, string> ClassShort = new()
        {
            ["Wojownik"] = "warrior", ["Paladyn"] = "paladin", ["Łowca"] = "hunter", ["Łotrzyk"] = "rogue", ["Kapłan"] = "priest",
            ["Szaman"] = "shaman", ["Mag"] = "mage", ["Czarnoksiężnik"] = "warlock", ["Druid"] = "druid",
        };

        public void Read(CombatSim sim, string encounterName = null, int attempt = 1)
        {
            party.Clear(); foes.Clear(); boss = null;
            fighting = sim != null && sim.outcome == CombatOutcome.Running;
            if (sim == null) return;
            encounter = encounterName ?? sim.encounterName; this.attempt = attempt; time = sim.time;
            float t = sim.time;
            var bossC = sim.Enemies.FirstOrDefault(e => e.isBoss);
            foreach (var c in sim.Party)
            {
                var spec = c.profile?.spec;
                var h = new HeroVm
                {
                    id = c.id, name = c.profile?.name ?? c.name, className = spec?.className ?? "", spec = spec?.name ?? c.role.ToString(),
                    role = c.role.ToString(), level = c.level, hp = c.hp, maxHp = c.maxHp, res = c.mana, maxRes = Mathf.Max(1, c.maxMana),
                    resKind = spec != null ? spec.resource : ResourceKind.Mana, alive = c.Alive,
                    bossTarget = bossC != null && bossC.Alive && bossC.target == c.id,
                };
                if (c.Alive)
                {
                    if (c.stunnedUntil > t) h.states.Add(new HudStatus { label = "Ogłuszenie", kind = "stun", left = c.stunnedUntil - t });
                    if (c.dodgingUntil > t) h.states.Add(new HudStatus { label = "Unik", kind = "dodge", left = c.dodgingUntil - t });
                    if (c.cursedUntil > t) h.states.Add(new HudStatus { label = "Klątwa", kind = "curse", left = c.cursedUntil - t });
                    if (c.wallUntil > t) h.states.Add(new HudStatus { label = "Mur tarcz", kind = "wall", left = c.wallUntil - t });
                    if (c.empoweredUntil > t) h.states.Add(new HudStatus { label = "Moc", kind = "power", left = c.empoweredUntil - t });
                    if (c.casting != null && c.castTotal > 0) { h.cast = c.casting; h.castPct = Mathf.Clamp01(1 - c.castLeft / c.castTotal); }
                    // the longest running cooldown of the hero (a radial on the frame)
                    foreach (var kv in c.cooldowns)
                    {
                        float left = kv.Value - t;
                        if (left <= 0) continue;
                        var key = (c.id, kv.Key);
                        if (!cdSeen.TryGetValue(key, out var seen) || Mathf.Abs(seen.readyAt - kv.Value) > 0.01f) cdSeen[key] = seen = (kv.Value, left);
                        if (left > h.cdLeft) { h.cdLeft = left; h.cdTotal = Mathf.Max(left, seen.total); h.cdKey = kv.Key; }
                    }
                }
                party.Add(h);
            }
            if (bossC != null)
            {
                boss = new BossVm
                {
                    id = bossC.id, name = bossC.name, hp = bossC.hp, maxHp = bossC.maxHp, enraged = bossC.enraged, alive = bossC.Alive,
                    enrageLeft = Mathf.Max(0, sim.enrageAfter - (sim.time - bossC.fightStart)),
                    phase = bossC.boss != null && bossC.phase >= 0 && bossC.phase < bossC.boss.phases.Count ? bossC.boss.phases[bossC.phase].name : null,
                };
                if (bossC.boss != null)
                    foreach (var ph in bossC.boss.phases)
                        if (ph.trigger == PhaseTrigger.HealthBelow && ph.value > 0 && ph.value < 1) boss.phaseMarks.Add(ph.value);
                if (bossC.casting != null && bossC.castTotal > 0)
                {
                    string ab = sim.events.LastOrDefault(e => e.kind == CombatEventKind.Telegraph && e.source == bossC.id).text ?? bossC.casting;
                    boss.cast = ab; boss.castPct = Mathf.Clamp01(1 - bossC.castLeft / bossC.castTotal); boss.castLeft = bossC.castLeft;
                    boss.castInterruptible = bossC.castInterruptible;
                }
            }
            foreach (var e in sim.Enemies.Where(e => !e.isBoss).Take(10))
                foes.Add(new FoeVm { id = e.id, name = e.name, pct = e.Pct, elite = e.isElite, alive = e.Alive });
        }
    }
}

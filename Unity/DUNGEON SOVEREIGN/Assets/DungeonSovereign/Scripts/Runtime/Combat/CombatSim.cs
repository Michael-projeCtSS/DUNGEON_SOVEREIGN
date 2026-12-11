using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Characters;

namespace DungeonSovereign.Combat
{
    // CP026 vertical slice: deterministic MMORPG party combat, independent of the view. Fixed 0.1 s ticks and a seeded
    // random, so the same encounter with the same seed always produces the same log (tests and replays). Numbers are
    // working balance values (ESTIMATE), not design commitments.

    public enum Side { Party, Dungeon }
    public enum HeroRole { Tank, Healer, Melee, Ranged, Caster }
    public enum CombatOutcome { Running, Victory, Wipe, Timeout }
    public enum LordAction { Reinforce, Empower, Trap }

    public enum CombatEventKind
    {
        Attack, Ability, Heal, Taunt, Telegraph, Dodge, MechanicHit, Interrupt, Cast, Death, Phase, Summon, Lord,
        Victory, Wipe, Dispel, Defensive, Enrage,
    }

    public struct CombatEvent
    {
        public float t;
        public CombatEventKind kind;
        public int source, target;
        public float amount;
        public string text;
        public override string ToString() => $"{t,5:0.0}s {kind} {text}";
    }

    /// <summary>One fighter. Heroes keep their object between encounters (health, gear, learned reactions).</summary>
    public sealed class Combatant
    {
        public int id;
        public string name;
        public Side side;
        public HeroRole role;
        public UnitRole unitRole;
        public bool isBoss, isElite, isAdd;
        public string unitId, prefabPath;
        public float maxHp, hp, power, armor, attackInterval = 1.5f, range = 2f;
        [NonSerialized] public float swing, stunnedUntil, dodgingUntil, cursedUntil, wallUntil, empoweredUntil;
        public float threatMul = 1f;
        /// <summary>Healer mana: long fights drain it (out-of-mana is a classic wipe cause).</summary>
        public float mana = 100, maxMana = 100;
        /// <summary>Chance to step out of a telegraphed area (heroes learn the boss across attempts).</summary>
        public float reaction = 0.6f;
        public readonly Dictionary<string, float> cooldowns = new();
        public readonly Dictionary<int, float> threat = new();       // dungeon side: hero id → threat
        public string casting; public float castLeft; public bool castInterruptible; public int castTarget = -1;
        public int target = -1;
        public bool enraged, transformed;
        // boss data
        public readonly List<string> abilities = new();
        public BossDefinition boss;
        public int phase;
        public float fightStart;
        // hero gear: slot → item level
        public readonly Dictionary<string, int> gear = new();
        public bool Alive => hp > 0;
        public float Pct => maxHp > 0 ? hp / maxHp : 0;
        public bool Ready(string key, float now) => !cooldowns.TryGetValue(key, out var t) || now >= t;
        public void Use(string key, float now, float cd) => cooldowns[key] = now + cd;
        public override string ToString() => name;
    }

    public sealed class CombatSim
    {
        public const float Dt = 0.1f;
        public readonly List<Combatant> all = new();
        public readonly List<CombatEvent> events = new();
        public float time;
        public CombatOutcome outcome = CombatOutcome.Running;
        public float maxTime = 240f;
        public int lordWill;                       // interventions the dungeon lord may still spend in this fight
        public int lordWillStart;
        public string encounterName;
        DeterministicRandom rng;
        int nextId;
        readonly ArchitectCatalog cat;

        public IEnumerable<Combatant> Party => all.Where(c => c.side == Side.Party);
        public IEnumerable<Combatant> Enemies => all.Where(c => c.side == Side.Dungeon);
        public IEnumerable<Combatant> LiveParty => all.Where(c => c.side == Side.Party && c.Alive);
        public IEnumerable<Combatant> LiveEnemies => all.Where(c => c.side == Side.Dungeon && c.Alive);
        public Combatant Get(int id) => id >= 0 && id < all.Count ? all[id] : null;
        public event Action<CombatEvent> OnEvent;

        public CombatSim(ArchitectCatalog catalog, IEnumerable<Combatant> party, IEnumerable<Combatant> enemies, ulong seed, int lordWill = 0)
        {
            cat = catalog;
            rng = new DeterministicRandom(seed == 0 ? 0x9E3779B97F4A7C15UL : seed);
            foreach (var c in party.Concat(enemies)) Add(c);
            this.lordWill = lordWillStart = lordWill;
        }

        Combatant Add(Combatant c)
        {
            c.id = nextId++; all.Add(c);
            c.swing = c.attackInterval * (0.3f + 0.5f * rng.Value());   // stagger the first swings
            c.fightStart = time; c.target = -1; c.casting = null; c.threat.Clear();
            if (time == 0) { c.mana = c.maxMana; c.cooldowns.Clear(); c.stunnedUntil = c.dodgingUntil = c.cursedUntil = c.wallUntil = c.empoweredUntil = 0; }
            return c;
        }

        void Emit(CombatEventKind k, Combatant s, Combatant t, float amount, string text)
        {
            var e = new CombatEvent { t = time, kind = k, source = s?.id ?? -1, target = t?.id ?? -1, amount = amount, text = text };
            events.Add(e);
            OnEvent?.Invoke(e);
        }

        // ------------------------------------------------------------------ factories
        static readonly (string name, float hp, float power, float armor, float interval, float range, float threat)[] HeroBase =
        {
            ("Tank", 1500, 42, 0.45f, 1.5f, 2.2f, 4.5f),
            ("Healer", 820, 26, 0.15f, 1.6f, 18f, 1f),
            ("Melee", 960, 78, 0.25f, 1.0f, 2.2f, 1f),
            ("Ranged", 860, 64, 0.2f, 1.2f, 20f, 1f),
            ("Caster", 800, 150, 0.1f, 2.2f, 20f, 1f),
        };

        public static Combatant Hero(HeroRole role, string name, string prefab = null)
        {
            var b = HeroBase[(int)role];
            var c = new Combatant
            {
                name = name, side = Side.Party, role = role, maxHp = b.hp, hp = b.hp, power = b.power, armor = b.armor,
                attackInterval = b.interval, range = b.range, threatMul = b.threat, prefabPath = prefab,
                reaction = role == HeroRole.Tank ? 0.75f : 0.62f,
            };
            foreach (var s in Slots) c.gear[s] = 10;
            return c;
        }

        public static readonly string[] Slots = { "Broń", "Głowa", "Barki", "Pierś", "Dłonie", "Nogi" };

        public static Combatant Unit(UnitDefinition u, int level = 1, bool add = false)
        {
            float t = Math.Max(1, u.threat);
            bool ranged = u.role is UnitRole.Ranged or UnitRole.Mage or UnitRole.Healer or UnitRole.Summoner;
            return new Combatant
            {
                name = u.displayName, side = Side.Dungeon, unitRole = u.role, unitId = u.id, prefabPath = u.prefabPath,
                isElite = u.role == UnitRole.Elite || t >= 3, isAdd = add,
                maxHp = (add ? 260 : 700) * t * (1 + 0.1f * (level - 1)), power = (u.role == UnitRole.Assassin ? 34 : 26) * (0.6f + 0.4f * t),
                armor = u.role is UnitRole.Guard or UnitRole.Elite ? 0.3f : 0.1f,
                attackInterval = u.role == UnitRole.Assassin ? 1.1f : 1.7f, range = ranged ? 16f : 2f,
            }.Full();
        }

        public static Combatant Boss(BossDefinition b, IEnumerable<string> chosen)
        {
            float t = Math.Max(4, b.threat);
            var c = new Combatant
            {
                name = b.displayName, side = Side.Dungeon, isBoss = true, boss = b, unitId = b.id, prefabPath = b.prefabPath,
                maxHp = 1700 * (float)Math.Sqrt(t) * (t >= 20 ? 1.9f : 1.6f), power = 40 + 6f * t, armor = 0.25f, attackInterval = 2.0f, range = 2.6f,
            }.Full();
            var list = chosen?.Where(a => !string.IsNullOrEmpty(a)).ToList();
            if (list == null || list.Count == 0) list = b.abilities.ToList();
            c.abilities.AddRange(list);
            return c;
        }

        // ------------------------------------------------------------------ dungeon lord
        /// <summary>The player as the dungeon's lord influences a running fight (limited will per fight).</summary>
        public bool Intervene(LordAction a)
        {
            if (outcome != CombatOutcome.Running || lordWill <= 0) return false;
            lordWill--;
            switch (a)
            {
                case LordAction.Reinforce:
                    var u = cat ? cat.Unit("skeleton_warrior") : null;
                    for (int i = 0; i < 2; i++)
                    {
                        var c = u ? Unit(u, 1, true) : new Combatant { name = "Szkielet", side = Side.Dungeon, maxHp = 200, power = 22, attackInterval = 1.7f, range = 2 }.Full();
                        c.isAdd = true; Add(c);
                        Emit(CombatEventKind.Summon, null, c, 0, $"Władca lochu: posiłki – {c.name}");
                    }
                    break;
                case LordAction.Empower:
                    foreach (var e in LiveEnemies) e.empoweredUntil = time + 12f;
                    Emit(CombatEventKind.Lord, null, null, 0, "Władca lochu: wzmocnienie obrońców (+30% obrażeń, 12 s)");
                    break;
                case LordAction.Trap:
                    Emit(CombatEventKind.Lord, null, null, 0, "Władca lochu: uruchomiona pułapka runiczna");
                    foreach (var h in LiveParty.ToList())
                    {
                        if (Roll(h.reaction * 0.8f)) { Emit(CombatEventKind.Dodge, h, null, 0, $"{h} unika pułapki"); continue; }
                        Damage(null, h, 160, "pułapka runiczna");
                    }
                    break;
            }
            Emit(CombatEventKind.Lord, null, null, lordWill, $"wola Władcy: zostało {lordWill}");
            return true;
        }

        // ------------------------------------------------------------------ loop
        public CombatOutcome Run()
        {
            while (outcome == CombatOutcome.Running) Step();
            return outcome;
        }

        public void Step()
        {
            if (outcome != CombatOutcome.Running) return;
            time += Dt;
            foreach (var c in all.ToList()) if (c.Alive) { if (c.side == Side.Dungeon) EnemyTick(c); else HeroTick(c); }
            if (!LiveEnemies.Any()) { outcome = CombatOutcome.Victory; Emit(CombatEventKind.Victory, null, null, time, $"Zwycięstwo: {encounterName} ({time:0.0} s)"); }
            else if (!LiveParty.Any()) { outcome = CombatOutcome.Wipe; Emit(CombatEventKind.Wipe, null, null, time, $"Drużyna poległa: {encounterName} ({time:0.0} s)"); }
            else if (time >= maxTime) { outcome = CombatOutcome.Timeout; Emit(CombatEventKind.Wipe, null, null, time, "Limit czasu walki"); }
        }

        bool Roll(float p) => rng.Value() < p;

        // ------------------------------------------------------------------ damage, healing, threat
        float Mitigate(Combatant t, float raw)
        {
            float m = raw * (1 - t.armor * 0.6f);
            if (time < t.wallUntil) m *= 0.5f;
            if (time < t.cursedUntil) m *= 1.3f;
            return m;
        }

        void Damage(Combatant s, Combatant t, float raw, string what, float threatScale = 1f)
        {
            if (!t.Alive) return;
            if (s != null && s.side == Side.Dungeon && time < s.empoweredUntil) raw *= 1.3f;
            float d = Math.Min(t.hp, Mitigate(t, raw * (0.9f + 0.2f * rng.Value())));
            t.hp -= d;
            if (s != null && s.side == Side.Party && t.side == Side.Dungeon)
                t.threat[s.id] = t.threat.GetValueOrDefault(s.id) + d * s.threatMul * threatScale;
            Emit(s == null ? CombatEventKind.MechanicHit : CombatEventKind.Attack, s, t, d, $"{(s != null ? s.name : "")} → {t.name}: {what} {d:0}");
            if (t.hp <= 0) Die(t);
        }

        void Heal(Combatant s, Combatant t, float amount, string what)
        {
            if (!t.Alive) return;
            float h = Math.Min(t.maxHp - t.hp, amount);
            t.hp += h;
            foreach (var e in LiveEnemies) if (e.threat.Count > 0) e.threat[s.id] = e.threat.GetValueOrDefault(s.id) + h * 0.5f / Math.Max(1, LiveEnemies.Count());
            Emit(CombatEventKind.Heal, s, t, h, $"{s.name} leczy {t.name}: {what} +{h:0}");
        }

        void Die(Combatant c)
        {
            c.hp = 0; c.casting = null;
            Emit(CombatEventKind.Death, null, c, 0, $"{c.name} ginie");
            foreach (var e in Enemies) e.threat.Remove(c.id);
        }

        Combatant TopThreat(Combatant e)
        {
            Combatant best = null; float bv = -1;
            foreach (var kv in e.threat) { var h = Get(kv.Key); if (h != null && h.Alive && kv.Value > bv) { bv = kv.Value; best = h; } }
            return best;
        }

        // ------------------------------------------------------------------ dungeon side
        Combatant PickTarget(Combatant e)
        {
            var live = LiveParty.ToList();
            if (live.Count == 0) return null;
            // Assassins skip the tank 40% of the time to dive the weakest; otherwise threat decides (MMORPG aggro).
            if (e.unitRole == UnitRole.Assassin && Roll(0.4f)) return live.OrderBy(h => h.hp).First();
            var top = TopThreat(e);
            if (top != null) return top;
            var tank = live.FirstOrDefault(h => h.role == HeroRole.Tank);
            return tank ?? live[0];
        }

        void EnemyTick(Combatant e)
        {
            if (time < e.stunnedUntil) return;
            if (e.casting != null) { CastTick(e); return; }
            if (e.isBoss) { BossPhases(e); if (BossAbility(e)) return; }
            else if (e.unitRole == UnitRole.Summoner && e.Ready("raise", time) && time - e.fightStart > 4f)
            { e.Use("raise", time, 14f); Begin(e, "raise_fallen", 2.6f, true, -1, "Nekromanta wskrzesza poległych"); return; }
            else if (e.unitRole == UnitRole.Healer && e.Ready("heal", time))
            {
                var hurt = LiveEnemies.Where(x => x.Pct < 0.7f).OrderBy(x => x.Pct).FirstOrDefault();
                if (hurt != null) { e.Use("heal", time, 6f); hurt.hp = Math.Min(hurt.maxHp, hurt.hp + hurt.maxHp * 0.2f); Emit(CombatEventKind.Heal, e, hurt, 0, $"{e.name} leczy {hurt.name}"); return; }
            }
            e.swing -= Dt;
            if (e.swing > 0) return;
            e.swing = e.attackInterval;
            var t = PickTarget(e);
            if (t == null) return;
            e.target = t.id;
            float p = e.power * (e.enraged ? 1.5f : 1f);
            Damage(e, t, p, e.range > 4 ? "pocisk" : "cios");
        }

        void Begin(Combatant e, string ability, float cast, bool interruptible, int target, string text)
        {
            e.casting = ability; e.castLeft = cast; e.castInterruptible = interruptible; e.castTarget = target;
            var def = cat ? cat.Ability(ability) : null;
            Emit(CombatEventKind.Telegraph, e, Get(target), cast, $"{text}{(def != null && !string.IsNullOrEmpty(def.telegraph) ? $" – {def.telegraph}" : "")}{(interruptible ? " (do przerwania)" : "")}");
            // heroes react to the telegraph: step out of area effects
            if (!interruptible && ability is "bone_cone" or "death_nova" or "ground_slam" or "arcane_barrage")
                foreach (var h in LiveParty)
                    if (time >= h.stunnedUntil && Roll(h.reaction)) { h.dodgingUntil = time + cast + 0.2f; Emit(CombatEventKind.Dodge, h, e, 0, $"{h.name} schodzi z obszaru"); }
        }

        void CastTick(Combatant e)
        {
            e.castLeft -= Dt;
            if (e.castLeft > 0) return;
            var a = e.casting; e.casting = null;
            float p = e.power * (e.enraged ? 1.5f : 1f);
            switch (a)
            {
                case "bone_cone": case "death_nova": case "ground_slam": case "arcane_barrage":
                    foreach (var h in LiveParty.ToList())
                        if (time < h.dodgingUntil) Emit(CombatEventKind.Dodge, h, e, 0, $"{h.name} unika: {Name(a)}");
                        else Damage(null, h, p * 3f, Name(a));
                    break;
                case "shadow_volley":
                    foreach (var h in LiveParty.ToList()) Damage(null, h, p * 1.3f, Name(a));
                    break;
                case "necromantic_ritual":
                    e.hp = Math.Min(e.maxHp, e.hp + e.maxHp * 0.12f);
                    Emit(CombatEventKind.Ability, e, e, 0, $"{e.name} kończy rytuał: odnawia 12% zdrowia i przyzywa sługi");
                    SummonAdds(e, 2);
                    break;
                case "raise_fallen":
                    var dead = Enemies.Where(x => !x.Alive && !x.isBoss).Take(e.isBoss ? 2 : 1).ToList();
                    if (dead.Count == 0) SummonAdds(e, 1);
                    foreach (var d in dead) { d.hp = d.maxHp * 0.5f; d.threat.Clear(); Emit(CombatEventKind.Summon, e, d, 0, $"{d.name} powstaje"); }
                    break;
            }
        }

        void SummonAdds(Combatant e, int n)
        {
            var u = cat ? cat.Unit("skeleton_warrior") : null;
            for (int i = 0; i < n; i++)
            {
                var c = u ? Unit(u, 1, true) : new Combatant { name = "Szkielet", side = Side.Dungeon, maxHp = 180, power = 22, attackInterval = 1.7f, range = 2 }.Full();
                Add(c);
                Emit(CombatEventKind.Summon, e, c, 0, $"{e.name} przyzywa: {c.name}");
            }
        }

        string Name(string ability) => (cat ? cat.Ability(ability)?.displayName : null) ?? ability;

        void BossPhases(Combatant e)
        {
            var b = e.boss;
            if (b == null) return;
            for (int i = e.phase + 1; i < b.phases.Count; i++)
            {
                var ph = b.phases[i];
                bool hit = ph.trigger == PhaseTrigger.HealthBelow && e.Pct <= ph.value
                        || ph.trigger == PhaseTrigger.TimeElapsed && time - e.fightStart >= ph.value;
                if (!hit) continue;
                e.phase = i;
                Emit(CombatEventKind.Phase, e, null, i, $"{e.name}: faza „{ph.name}”");
                foreach (var a in ph.abilities) if (!e.abilities.Contains(a)) e.abilities.Add(a);
                if (ph.abilities.Contains("enrage") && !e.enraged) { e.enraged = true; Emit(CombatEventKind.Enrage, e, null, 0, $"{e.name} wpada w szał"); }
                if (ph.abilities.Contains("lich_form") && !e.transformed) { e.transformed = true; e.power *= 1.25f; e.hp = Math.Min(e.maxHp, e.hp + e.maxHp * 0.1f); Emit(CombatEventKind.Ability, e, null, 0, $"{e.name}: przemiana – siła +25%"); }
                break;
            }
            if (!e.enraged && time - e.fightStart > 150f) { e.enraged = true; Emit(CombatEventKind.Enrage, e, null, 0, $"{e.name} wpada w szał (limit czasu)"); }
        }

        /// <summary>Uses one ready boss ability, if any. The phase list decides which abilities are open; the rest of the
        /// chosen kit opens with the next phases (Start phase = its abilities only).</summary>
        bool BossAbility(Combatant e)
        {
            var open = OpenAbilities(e);
            foreach (var a in open)
            {
                if (!e.Ready(a, time)) continue;
                var tgt = PickTarget(e);
                switch (a)
                {
                    case "cleave": case "runeblade_strike":
                        if (tgt == null) return false;
                        e.Use(a, time, 9f);
                        Emit(CombatEventKind.Ability, e, tgt, 0, $"{e.name}: {Name(a)}");
                        foreach (var h in LiveParty.Where(h => h.range < 4).ToList()) Damage(e, h, e.power * (e.enraged ? 1.8f : 1.2f), Name(a));
                        return true;
                    case "bone_cone": e.Use(a, time, 13f); Begin(e, a, 1.5f, false, tgt?.id ?? -1, $"{e.name}: {Name(a)}"); return true;
                    case "death_nova": e.Use(a, time, 18f); Begin(e, a, 2.0f, false, -1, $"{e.name}: {Name(a)}"); return true;
                    case "ground_slam": e.Use(a, time, 15f); Begin(e, a, 2.0f, false, tgt?.id ?? -1, $"{e.name}: {Name(a)}"); return true;
                    case "arcane_barrage": e.Use(a, time, 16f); Begin(e, a, 1.8f, false, -1, $"{e.name}: {Name(a)}"); return true;
                    case "shadow_volley": e.Use(a, time, 14f); Begin(e, a, 2.6f, true, -1, $"{e.name}: {Name(a)}"); return true;
                    case "necromantic_ritual": e.Use(a, time, 30f); Begin(e, a, 4.5f, true, -1, $"{e.name}: {Name(a)}"); return true;
                    case "raise_fallen": if (!Enemies.Any(x => !x.Alive && !x.isBoss)) break; e.Use(a, time, 20f); Begin(e, a, 2.5f, true, -1, $"{e.name}: {Name(a)}"); return true;
                    case "summon_dead": e.Use(a, time, 24f); Emit(CombatEventKind.Ability, e, null, 0, $"{e.name}: {Name(a)}"); SummonAdds(e, 2); return true;
                    case "curse_frailty":
                        var victim = LiveParty.Where(h => h.role != HeroRole.Tank).OrderBy(_ => rng.Value()).FirstOrDefault();
                        if (victim == null) break;
                        e.Use(a, time, 12f); victim.cursedUntil = time + 10f;
                        Emit(CombatEventKind.Ability, e, victim, 0, $"{e.name}: {Name(a)} na {victim.name}"); return true;
                    case "grasp":
                        var g = LiveParty.Where(h => h.role != HeroRole.Tank).OrderBy(_ => rng.Value()).FirstOrDefault();
                        if (g == null) break;
                        e.Use(a, time, 16f); g.stunnedUntil = time + 3f; g.casting = null;
                        Emit(CombatEventKind.Ability, e, g, 0, $"{e.name}: {Name(a)} unieruchamia {g.name}"); return true;
                    case "blink":
                        if (tgt == null) break;
                        e.Use(a, time, 20f);
                        foreach (var k in e.threat.Keys.ToList()) e.threat[k] *= 0.4f;
                        Emit(CombatEventKind.Ability, e, null, 0, $"{e.name}: {Name(a)} – zagrożenie zresetowane"); return true;
                    case "soul_empower":
                        e.Use(a, time, 25f); e.empoweredUntil = time + 8f;
                        Emit(CombatEventKind.Ability, e, e, 0, $"{e.name}: {Name(a)}"); return true;
                }
            }
            return false;
        }

        IEnumerable<string> OpenAbilities(Combatant e)
        {
            var b = e.boss;
            if (b == null || b.phases.Count == 0) return e.abilities;
            var open = new HashSet<string>();
            for (int i = 0; i <= e.phase && i < b.phases.Count; i++) foreach (var a in b.phases[i].abilities) open.Add(a);
            var chosen = e.abilities.Where(open.Contains).ToList();
            // abilities the designer chose but no phase lists: open from the start (so a chosen kit is always used)
            var phased = new HashSet<string>(b.phases.SelectMany(p => p.abilities));
            chosen.AddRange(e.abilities.Where(a => !phased.Contains(a) && !chosen.Contains(a)));
            return chosen;
        }

        // ------------------------------------------------------------------ party side
        Combatant Focus(Combatant h)
        {
            var live = LiveEnemies.ToList();
            if (live.Count == 0) return null;
            // MMORPG kill order: casters that raise/heal, then adds, then the lowest elite, boss last (tank holds the boss)
            return live.OrderBy(e => e.unitRole is UnitRole.Summoner or UnitRole.Healer ? 0 : e.isAdd ? 1 : e.isBoss ? 3 : 2)
                       .ThenBy(e => e.hp).First();
        }

        void HeroTick(Combatant h)
        {
            if (time < h.stunnedUntil || time < h.dodgingUntil) return;
            switch (h.role)
            {
                case HeroRole.Tank: TankTick(h); break;
                case HeroRole.Healer: HealerTick(h); break;
                default: DpsTick(h); break;
            }
        }

        void TankTick(Combatant h)
        {
            if (h.Pct < 0.35f && h.Ready("wall", time)) { h.Use("wall", time, 30f); h.wallUntil = time + 8f; Emit(CombatEventKind.Defensive, h, h, 0, $"{h.name}: Mur tarcz (−50% obrażeń, 8 s)"); return; }
            // an enemy attacking someone else: taunt it back
            var loose = LiveEnemies.Where(e => TopThreat(e) is { } t && t != h && (e.isBoss || e.isElite || e.unitRole != UnitRole.Assassin)).OrderByDescending(e => e.isBoss).FirstOrDefault();
            if (loose != null && h.Ready("taunt", time))
            {
                h.Use("taunt", time, 8f);
                float top = loose.threat.Values.DefaultIfEmpty(0).Max();
                loose.threat[h.id] = top * 1.1f + 50;
                h.target = loose.id;
                Emit(CombatEventKind.Taunt, h, loose, 0, $"{h.name}: Prowokacja → {loose.name}");
                return;
            }
            var tgt = LiveEnemies.OrderByDescending(e => e.isBoss).ThenByDescending(e => TopThreat(e) == h ? 0 : 1).ThenBy(e => e.hp).FirstOrDefault();
            if (tgt == null) return;
            h.target = tgt.id;
            if (h.Ready("slam", time)) { h.Use("slam", time, 6f); Damage(h, tgt, h.power * 2f, "Uderzenie tarczą", 1.6f); return; }
            if (h.Ready("thunder", time) && LiveEnemies.Count() >= 3)
            {
                h.Use("thunder", time, 10f);
                foreach (var e in LiveEnemies.ToList()) Damage(h, e, h.power * 0.9f, "Grzmot młota", 1.5f);
                return;
            }
            Swing(h, tgt, "Cios młotem");
        }

        void HealerTick(Combatant h)
        {
            h.mana = Math.Min(h.maxMana, h.mana + 0.11f);
            if (h.casting != null) { h.castLeft -= Dt; if (h.castLeft > 0) return; FinishHeal(h); return; }
            var cursed = LiveParty.FirstOrDefault(x => time < x.cursedUntil);
            if (cursed != null && h.Ready("dispel", time)) { h.Use("dispel", time, 8f); cursed.cursedUntil = 0; Emit(CombatEventKind.Dispel, h, cursed, 0, $"{h.name}: Oczyszczenie z {cursed.name}"); return; }
            var hurt = LiveParty.Where(x => x.Pct < 0.92f).OrderBy(x => x.Pct).ToList();
            if (hurt.Count(x => x.Pct < 0.75f) >= 3 && h.Ready("group", time) && h.mana >= 14) { h.mana -= 14; h.Use("group", time, 10f); h.casting = "group"; h.castLeft = 1.8f; Emit(CombatEventKind.Cast, h, null, 1.8f, $"{h.name}: Modlitwa uzdrowienia"); return; }
            if (hurt.Count > 0 && h.mana >= 5) { h.mana -= hurt[0].Pct < 0.4f ? 7 : 5; h.casting = "heal"; h.castLeft = hurt[0].Pct < 0.4f ? 0.8f : 1.4f; h.castTarget = hurt[0].id; return; }
            var tgt = Focus(h);
            if (tgt != null) { h.target = tgt.id; Swing(h, tgt, "Pokuta"); }
        }

        void FinishHeal(Combatant h)
        {
            var mode = h.casting; h.casting = null;
            if (mode == "group") { foreach (var x in LiveParty.ToList()) Heal(h, x, 210, "Modlitwa uzdrowienia"); return; }
            var t = Get(h.castTarget);
            if (t != null) Heal(h, t, t.Pct < 0.4f ? 260 : 330, t.Pct < 0.4f ? "Szybkie leczenie" : "Leczenie");
        }

        void DpsTick(Combatant h)
        {
            // interrupt duty: caster first, then melee (kick), then ranged
            var caster = LiveEnemies.FirstOrDefault(e => e.casting != null && e.castInterruptible && e.castLeft < 2.0f);
            string key = h.role == HeroRole.Caster ? "counterspell" : h.role == HeroRole.Melee ? "kick" : "silence";
            if (caster != null && h.Ready(key, time) && Roll(0.5f + h.reaction * 0.5f))
            {
                h.Use(key, time, h.role == HeroRole.Caster ? 20f : 12f);
                Emit(CombatEventKind.Interrupt, h, caster, 0, $"{h.name} przerywa: {Name(caster.casting)} ({caster.name})");
                caster.casting = null; caster.stunnedUntil = time + 1f;
                return;
            }
            if (h.casting != null)
            {
                h.castLeft -= Dt; if (h.castLeft > 0) return;
                h.casting = null;
                var t = Get(h.castTarget);
                if (t != null && t.Alive) Damage(h, t, h.power, "Lodowy pocisk");
                return;
            }
            var tgt = Focus(h);
            if (tgt == null) return;
            h.target = tgt.id;
            int n = LiveEnemies.Count();
            switch (h.role)
            {
                case HeroRole.Melee when h.Ready("backstab", time):
                    h.Use("backstab", time, 5f); Damage(h, tgt, h.power * 2.2f, "Cios w plecy"); return;
                case HeroRole.Ranged when n >= 3 && h.Ready("volley", time):
                    h.Use("volley", time, 10f); foreach (var e in LiveEnemies.ToList()) Damage(h, e, h.power * 0.9f, "Salwa"); return;
                case HeroRole.Caster when n >= 3 && h.Ready("blizzard", time):
                    h.Use("blizzard", time, 15f); foreach (var e in LiveEnemies.ToList()) Damage(h, e, h.power * 0.6f, "Zamieć"); return;
                case HeroRole.Caster:
                    h.casting = "bolt"; h.castLeft = h.attackInterval; h.castTarget = tgt.id; return;
            }
            Swing(h, tgt, h.role == HeroRole.Ranged ? "Strzał" : "Cios");
        }

        void Swing(Combatant h, Combatant tgt, string what)
        {
            h.swing -= Dt;
            if (h.swing > 0) return;
            h.swing = h.attackInterval;
            Damage(h, tgt, h.power, what);
        }
    }

    static class CombatantExt
    {
        public static Combatant Full(this Combatant c) { c.hp = c.maxHp; return c; }
    }
}

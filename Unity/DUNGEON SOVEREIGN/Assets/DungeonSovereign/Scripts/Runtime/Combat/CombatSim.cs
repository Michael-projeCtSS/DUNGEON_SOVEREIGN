using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Characters;
using Mathf = UnityEngine.Mathf;
using Vector2 = UnityEngine.Vector2;

namespace DungeonSovereign.Combat
{
    // CP026 vertical slice: deterministic MMORPG party combat, independent of the view. Fixed 0.1 s ticks and a seeded
    // random, so the same encounter with the same seed always produces the same log (tests and replays). Numbers are
    // working balance values (ESTIMATE), not design commitments.
    //
    // CP027 two simulation levels with one rule set:
    //  * Detailed (an ArenaGrid is set: observed fights): every fighter has a position, facing and speed; attacks need
    //    range and line of sight; telegraphs are real circles and cones; a hero leaves an area only by walking out of it,
    //    after a decision delay (reaction, boss knowledge) and with a chance of error (skill, boss knowledge); tanks turn
    //    the boss away from the group, rogues strike from behind, ranged and casters keep distance and line of sight,
    //    heals need range and sight; blocked paths make fighters reposition or change targets.
    //  * Simplified (no arena: distant, unobserved expeditions): the same decision delay, error chance, travel time and
    //    exposure rules evaluated as probabilities, without positions.

    public enum Side { Party, Dungeon }
    public enum HeroRole { Tank, Healer, Melee, Ranged, Caster }
    public enum CombatOutcome { Running, Victory, Wipe, Timeout }
    public enum LordAction { Reinforce, Empower, Trap }

    public enum CombatEventKind
    {
        Attack, Ability, Heal, Taunt, Telegraph, Dodge, MechanicHit, Interrupt, Cast, Death, Phase, Summon, Lord,
        Victory, Wipe, Dispel, Defensive, Enrage,
        Mistake, Blocked, Retarget, Resource,
    }

    public struct CombatEvent
    {
        public float t;
        public CombatEventKind kind;
        public int source, target;
        public float amount;
        public string text;
        /// <summary>Telegraph area (detailed level): centre, direction, radius, cone half angle (180 = circle).</summary>
        public Vector2 at, dir;
        public float radius, angle;
        public override string ToString() => $"{t,5:0.0}s {kind} {text}";
    }

    /// <summary>One fighter. Heroes keep their object between encounters (health, gear, knowledge, level).</summary>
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
        /// <summary>Mana (healer, caster) or energy (rogue): spending it is part of every rotation.</summary>
        public float mana = 100, maxMana = 100;
        /// <summary>Speed of noticing a telegraph (0..1): shortens the decision delay before stepping out.</summary>
        public float reaction = 0.6f;
        /// <summary>Execution (0..1): fewer mistakes (not reacting to a telegraph, standing in it).</summary>
        public float skill = 0.6f;
        public readonly Dictionary<string, float> cooldowns = new();
        public readonly Dictionary<int, float> threat = new();       // dungeon side: hero id → threat
        public string casting; public float castLeft, castTotal; public bool castInterruptible; public int castTarget = -1;
        /// <summary>CP032: serial of the current cast and the heroes who decided to interrupt it (hero id, time the kick lands).</summary>
        [NonSerialized] public int castSerial;
        [NonSerialized] public readonly List<(int hero, float at, int serial)> kickPlans = new();
        public int target = -1;
        public bool enraged, transformed;
        // boss data
        public readonly List<string> abilities = new();
        public BossDefinition boss;
        public int phase;
        public float fightStart;
        // hero data: gear (slot → item level), learned encounters (boss key → 0..1), progression
        public readonly Dictionary<string, int> gear = new();
        public readonly Dictionary<string, float> knowledge = new();
        public int level = 10; public float xp;
        public HeroProfile profile;
        // detailed level: position on the arena (world XZ), facing, movement
        public Vector2 pos, facing = new(0, 1);
        public float moveSpeed = 6f, bodyRadius = 0.45f;
        public bool placed;
        [NonSerialized] public Vector2 goal, pathGoal, lastProgressPos, velocity;
        [NonSerialized] public List<Vector2> path;
        [NonSerialized] public int pathAt, blocked, areaFor = -1, forcedTarget = -1;
        [NonSerialized] public float repathAt, progressAt, decideAt = -1, offsetAngle, blockedNoteAt, forcedUntil, rangeNoteAt;
        /// <summary>CP031: when this enemy lost reach to its target (-1 = in reach); a boss answers kiting after a moment.</summary>
        [NonSerialized] public float reachLostAt = -1;
        [NonSerialized] public bool escaping, mistake;
        [NonSerialized] public readonly HashSet<int> pendingHits = new();      // simplified level: heroes a cast will hit
        public bool Alive => hp > 0;
        public float Pct => maxHp > 0 ? hp / maxHp : 0;
        public bool Ready(string key, float now) => !cooldowns.TryGetValue(key, out var t) || now >= t;
        public void Use(string key, float now, float cd) => cooldowns[key] = now + cd;
        public override string ToString() => name;
    }

    /// <summary>Balance constants of the dungeon side, measured with U09Balance/U09Tune (reports/U09/data/balance_matrix_cp031_tuned.json).
    /// CP031 re-tune after three fixes (the boss kept idle when its target was out of melee reach and could be kited
    /// forever, the healer ran out of mana a third of the fight, heals ignored the healer's gear): at the recommended gear
    /// a novice party clears Normal in ~90% of expeditions (two thirds of them after a wipe), regulars and veterans
    /// always; Heroic novice ~60%, regular and veteran clear; Mythic novice and regular ~50-60%, veterans always.
    /// The mob values keep the lord economy (U09WorldTests: an active plan out-earns passivity and slaughter).
    /// Mythic+ keys 2-6 at their recommended gear: veterans clear, the tyrant week is the hardest (mplus_probe_cp031.txt).
    /// The boss on the detailed level now keeps full pressure, so the simplified level no longer discounts enemy damage
    /// (uptime 1.0; level_agreement_cp031_tuned.json). The economy keeps relying on earned wipes (U09WorldTests).</summary>
    public static class CombatTuning
    {
        public static float mobHp = 1.15f, mobPower = 1.1f, bossHp = 1.8f, bossPower = 1.25f;
        /// <summary>Simplified level calibrated to the detailed one (U09Balance.Agreement): heroes escape areas a bit more
        /// often on the spatial level; since CP031 enemies there keep full pressure, so uptime is 1.</summary>
        public static float dodgeBias = 0.1f, simplifiedUptime = 1f;
        /// <summary>CP033 (with simplifiedParity; 0.8 s otherwise): width (s) of the simplified escape ramp around "cast = decision delay + travel". On the arena an
        /// escape is nearly a step (a hero's reaction is fixed and the start distance hardly varies): Death Nova caught the
        /// rogue 0.14 per cast on Normal and Heroic and 0.41 on Mythic, while the old 0.8 s ramp gave 0.14 / 0.27 / 0.46
        /// (parity_diag_cp033_before.json).</summary>
        public static float dodgeWindow = 0.45f;
        /// <summary>CP033: ranged heroes and the healer keep out of point-blank boss radii (probes may switch it off to compare).</summary>
        public static bool pointBlankAwareness = true;
        /// <summary>CP033 simplified-level parity rules, measured on the arena (parity_diag_cp033_*.json): the rogue is in front
        /// of a cleave at the arena rate (0.04, not the backstab roll), the escape ramp is 0.45 s wide (dodgeWindow) and melee
        /// heroes walk back after leaving an area. With them the Heroic Death King agrees (43% / 43%, was 10% / 48%), but the
        /// lord economy rule (balanced > passive) no longer holds on 8 worlds (2366 < 2525), because the economy was tuned on
        /// the harsher simplified Heroic. OFF until the Game Director decides (PD-009); probes and U09ParityTests switch it on.</summary>
        public static bool simplifiedParity = false;
        /// <summary>CP031: enemy power of the Heroic and Mythic profiles and its growth per Mythic+ key level (heals now scale
        /// with the healer's gear, so the harder profiles hit harder than before).</summary>
        public static float heroicPower = 1.26f, mythicPower = 1.58f, keyPower = 0.06f;
        /// <summary>CP032: enemy cast length on Normal (time to react for novice parties) and a scale of the interrupt
        /// reaction delay (probes only; 1 = the reaction model).</summary>
        public static float normalCast = 1f, reactionScale = 1f;
        public static void Reset() { mobHp = 1.15f; mobPower = 1.1f; bossHp = 1.8f; bossPower = 1.25f; dodgeBias = 0.1f; simplifiedUptime = 1f; dodgeWindow = 0.45f; pointBlankAwareness = true; simplifiedParity = false; heroicPower = 1.26f; mythicPower = 1.58f; keyPower = 0.06f; normalCast = 1f; reactionScale = 1f; }
    }

    public sealed class CombatSim
    {
        public const float Dt = 0.1f;
        public readonly List<Combatant> all = new();
        public readonly List<CombatEvent> events = new();
        public float time;
        public CombatOutcome outcome = CombatOutcome.Running;
        public float maxTime = 240f;
        /// <summary>CP028 difficulty mechanics (not only health): boss ability cooldown scale, telegraph cast scale
        /// (shorter casts punish slow reactions and unknown mechanics) and the soft enrage timer.</summary>
        public float bossTempo = 1f, castScale = 1f, enrageAfter = 150f;
        public int lordWill;                       // interventions the dungeon lord may still spend in this fight
        public int lordWillStart;
        public string encounterName;
        /// <summary>Key of what the party learns in this fight (boss or encounter id).</summary>
        public string bossKey;
        /// <summary>Detailed level when set (observed fight); simplified level otherwise.</summary>
        public ArenaGrid arena;
        public bool Spatial => arena != null;
        public readonly List<AreaEffect> areas = new();
        int nextArea;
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
            c.path = null; c.escaping = false; c.mistake = false; c.areaFor = -1; c.blocked = 0; c.forcedTarget = -1; c.offsetAngle = 0; c.reachLostAt = -1;
            c.pendingHits.Clear();
            if (time == 0) { c.cooldowns.Clear(); c.stunnedUntil = c.dodgingUntil = c.cursedUntil = c.wallUntil = c.empoweredUntil = 0; if (c.side == Side.Party) c.mana = c.maxMana; }
            if (c.side == Side.Dungeon) c.moveSpeed = c.isBoss ? 4f : 4.6f;
            if (c.isBoss) c.bodyRadius = 1.1f; else if (c.isElite) c.bodyRadius = 0.6f;
            return c;
        }

        void Emit(CombatEventKind k, Combatant s, Combatant t, float amount, string text, AreaEffect area = null)
        {
            var e = new CombatEvent { t = time, kind = k, source = s?.id ?? -1, target = t?.id ?? -1, amount = amount, text = text };
            if (area != null) { e.at = area.center; e.dir = area.dir; e.radius = area.radius; e.angle = area.cone ? area.halfAngle : 180f; }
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
                maxHp = (add ? 260 : 700) * t * (1 + 0.1f * (level - 1)) * CombatTuning.mobHp, power = (u.role == UnitRole.Assassin ? 34 : 26) * (0.6f + 0.4f * t) * CombatTuning.mobPower,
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
                maxHp = 1700 * (float)Math.Sqrt(t) * (t >= 20 ? 1.9f : 1.6f) * CombatTuning.bossHp, power = (40 + 6f * t) * CombatTuning.bossPower, armor = 0.25f, attackInterval = 2.0f, range = 2.6f,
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
                    var anchor = LiveEnemies.FirstOrDefault(x => x.isBoss) ?? LiveEnemies.FirstOrDefault();
                    for (int i = 0; i < 2; i++)
                    {
                        var c = u ? Unit(u, 1, true) : new Combatant { name = "Szkielet", side = Side.Dungeon, maxHp = 200, power = 22, attackInterval = 1.7f, range = 2 }.Full();
                        c.isAdd = true; Add(c);
                        PlaceNear(c, anchor, i);
                        Emit(CombatEventKind.Summon, null, c, 0, $"Władca lochu: posiłki – {c.name}");
                    }
                    break;
                case LordAction.Empower:
                    foreach (var e in LiveEnemies) e.empoweredUntil = time + 12f;
                    Emit(CombatEventKind.Lord, null, null, 0, "Władca lochu: wzmocnienie obrońców (+30% obrażeń, 12 s)");
                    break;
                case LordAction.Trap:
                    Trap("Władca lochu: uruchomiona pułapka runiczna");
                    break;
            }
            Emit(CombatEventKind.Lord, null, null, lordWill, $"wola Władcy: zostało {lordWill}");
            return true;
        }

        /// <summary>Rune trap: runes flare under the two most exposed heroes; on the detailed level they must walk out
        /// before they burst; on the simplified level each hero dodges with the shared dodge chance.</summary>
        void Trap(string why)
        {
            Emit(CombatEventKind.Lord, null, null, 0, why);
            // the same two victims on both levels (CP028 level agreement): the most exposed non-tanks
            var victims = LiveParty.OrderBy(h => h.role == HeroRole.Tank ? 1 : 0).ThenBy(h => h.hp).Take(2).ToList();
            if (Spatial)
            {
                foreach (var h in victims)
                {
                    var ar = NewArea("rune_trap", -1, false, h.pos, h.facing, 3.2f, 180f, 1.8f, 160f);
                    Emit(CombatEventKind.Telegraph, null, h, 1.8f, $"Pułapka runiczna pod {h.name}", ar);
                }
                return;
            }
            foreach (var h in victims)
            {
                if (Roll(DodgeChance(h, "rune_trap", 1.8f))) { Emit(CombatEventKind.Dodge, h, null, 0, $"{h} unika pułapki"); continue; }
                Damage(null, h, 160, "pułapka runiczna");
            }
        }

        /// <summary>A trap the lord armed before the expedition fires at this fight time (no will spent).</summary>
        public float armedTrapAt = -1f;

        // ------------------------------------------------------------------ loop
        public CombatOutcome Run()
        {
            while (outcome == CombatOutcome.Running) Step();
            return outcome;
        }

        /// <summary>CP028 performance test: wall time spent in Step across all sims (AI cost), reset by the harness.</summary>
        public static double ProfileMs; public static int ProfileSteps;
        public static void ResetProfile() { ProfileMs = 0; ProfileSteps = 0; }

        public void Step()
        {
            if (outcome != CombatOutcome.Running) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            StepInner();
            ProfileMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; ProfileSteps++;
        }

        void StepInner()
        {
            time += Dt;
            if (armedTrapAt > 0 && time >= armedTrapAt) { armedTrapAt = -1f; Trap("Uzbrojona pułapka Władcy wybucha"); }
            if (Spatial) React();
            ResolveInterrupts();
            foreach (var c in all.ToList()) if (c.Alive) { if (c.side == Side.Dungeon) EnemyTick(c); else HeroTick(c); }
            if (Spatial) { Move(); ResolveAreas(); }
            if (!LiveEnemies.Any()) { outcome = CombatOutcome.Victory; Emit(CombatEventKind.Victory, null, null, time, $"Zwycięstwo: {encounterName} ({time:0.0} s)"); }
            else if (!LiveParty.Any()) { outcome = CombatOutcome.Wipe; Emit(CombatEventKind.Wipe, null, null, time, $"Drużyna poległa: {encounterName} ({time:0.0} s)"); }
            else if (time >= maxTime) { outcome = CombatOutcome.Timeout; Emit(CombatEventKind.Wipe, null, null, time, "Limit czasu walki"); }
        }

        bool Roll(float p) => rng.Value() < p;

        // ------------------------------------------------------------------ shared reaction rules (both levels)
        public float Knowledge(Combatant h) => bossKey != null && h.knowledge.TryGetValue(bossKey, out var k) ? k : 0f;
        /// <summary>Seconds between a telegraph appearing and the hero deciding to move.</summary>
        public float DecisionDelay(Combatant h) => Mathf.Lerp(1.15f, 0.2f, h.reaction) * (1f - 0.45f * Knowledge(h));
        /// <summary>Chance that the hero misreads the telegraph and stays in it.</summary>
        public float ErrorChance(Combatant h) => (1f - h.skill) * 0.4f * (1f - 0.6f * Knowledge(h));
        static float Travel(string ability) => ability switch { "death_nova" => 1.1f, "bone_cone" => 0.7f, "ground_slam" => 0.8f, _ => 0.6f };
        /// <summary>Simplified level: probability that a hero exposed to an area leaves it in time.</summary>
        public float DodgeChance(Combatant h, string ability, float cast)
            => (1f - ErrorChance(h)) * Mathf.Clamp01(0.5f + CombatTuning.dodgeBias + (cast - DecisionDelay(h) - Travel(ability)) / (CombatTuning.simplifiedParity ? CombatTuning.dodgeWindow : 0.8f));
        static bool IsArea(string a) => a is "bone_cone" or "death_nova" or "ground_slam" or "arcane_barrage";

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
            if (s != null && s.side == Side.Dungeon && !Spatial) raw *= CombatTuning.simplifiedUptime;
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
            c.hp = 0; c.casting = null; c.escaping = false; c.velocity = default;
            Emit(CombatEventKind.Death, null, c, 0, $"{c.name} ginie");
            foreach (var e in Enemies) e.threat.Remove(c.id);
        }

        Combatant TopThreat(Combatant e)
        {
            Combatant best = null; float bv = -1;
            foreach (var kv in e.threat) { var h = Get(kv.Key); if (h != null && h.Alive && kv.Value > bv) { bv = kv.Value; best = h; } }
            return best;
        }

        // ------------------------------------------------------------------ range, sight, facing (detailed level)
        float Gap(Combatant a, Combatant b) => Vector2.Distance(a.pos, b.pos) - a.bodyRadius - b.bodyRadius;

        /// <summary>Within reach and (for ranged reach) with line of sight. Always true on the simplified level.</summary>
        public bool CanHit(Combatant s, Combatant t, float reach = -1f)
        {
            if (!Spatial || t == null) return true;
            float r = reach < 0 ? s.range : reach;
            if (Gap(s, t) > r + 0.35f) return false;
            return r <= 4f || arena.LineOfSight(s.pos, t.pos);
        }

        bool Behind(Combatant s, Combatant t) => Vector2.Angle(t.facing, s.pos - t.pos) > 110f;
        bool InFront(Combatant boss, Combatant h, float reach, float half) => Gap(boss, h) <= reach && Vector2.Angle(boss.facing, h.pos - boss.pos) <= half;

        IEnumerable<Combatant> Near(IEnumerable<Combatant> who, Vector2 p, float r) => Spatial ? who.Where(c => (c.pos - p).sqrMagnitude <= r * r) : who;

        void NoteRange(Combatant h, Combatant t)
        {
            if (time < h.rangeNoteAt) return;
            h.rangeNoteAt = time + 5f;
            Emit(CombatEventKind.Blocked, h, t, 0, $"{h.name}: {t.name} poza zasięgiem lub zasłonięty – zmienia pozycję");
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
            var t = PickTarget(e);
            if (t == null) return;
            e.target = t.id;
            if (!CanHit(e, t))                                  // walking up to the target (Move)
            {
                e.swing = 0;
                // CP031: a boss cannot be kited forever – after 2.5 s out of reach it hurls a bone spear (needs sight)
                if (e.isBoss && Spatial)
                {
                    if (e.reachLostAt < 0) e.reachLostAt = time;
                    else if (time - e.reachLostAt > 2.5f && e.Ready("spear", time) && arena.LineOfSight(e.pos, t.pos))
                    { e.Use("spear", time, bossTempo * 3f); Damage(e, t, e.power * (e.enraged ? 1.5f : 1f) * 0.9f, "Kościana włócznia"); }
                }
                return;
            }
            e.reachLostAt = -1;
            e.swing = e.attackInterval;
            float p = e.power * (e.enraged ? 1.5f : 1f);
            Damage(e, t, p, e.range > 4 ? "pocisk" : "cios");
        }

        /// <summary>CP033 simplified level: chance that the rogue is in the boss's frontal arc when it cleaves. On the arena the
        /// rogue stands behind the boss and is caught only while repositioning: 0.04 hits per cleave at H15 and M23
        /// (parity_diag_cp033_before.json); the old rule (0.19 at skill 0.6) reused the backstab chance.</summary>
        public const float RogueInFrontOfCleave = 0.04f;

        AreaEffect NewArea(string ability, int source, bool cone, Vector2 center, Vector2 dir, float radius, float half, float cast, float power)
        {
            var a = new AreaEffect
            {
                id = nextArea++, ability = ability, source = source, cone = cone, center = center, dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.up,
                radius = radius, halfAngle = half, start = time, resolveAt = time + cast, power = power,
            };
            foreach (var h in LiveParty) if (a.Contains(h.pos, h.bodyRadius)) a.threatened.Add(h.id);
            areas.Add(a);
            return a;
        }

        void Begin(Combatant e, string ability, float cast, bool interruptible, int target, string text)
        {
            cast *= castScale;
            bool frenzy = interruptible && e.isBoss && e.enraged;          // CP032: an enraged boss cannot be interrupted
            if (frenzy) interruptible = false;
            e.casting = ability; e.castLeft = e.castTotal = cast; e.castInterruptible = interruptible; e.castTarget = target;
            e.castSerial++; e.kickPlans.Clear();
            var def = cat ? cat.Ability(ability) : null;
            string line = $"{text}{(def != null && !string.IsNullOrEmpty(def.telegraph) ? $" – {def.telegraph}" : "")}{(interruptible ? " (do przerwania)" : frenzy ? " (nie do przerwania – szał)" : "")}";
            AreaEffect first = null;
            if (!interruptible && IsArea(ability))
            {
                float p = e.power * (e.enraged ? 1.5f : 1f) * 3f;
                var tgt = Get(target);
                if (Spatial)
                {
                    var toT = tgt != null ? tgt.pos - e.pos : e.facing;
                    switch (ability)
                    {
                        case "bone_cone": first = NewArea(ability, e.id, true, e.pos, toT, 13f, 32f, cast, p); break;
                        case "death_nova": first = NewArea(ability, e.id, false, e.pos, e.facing, 8.5f, 180f, cast, p); break;
                        case "ground_slam": first = NewArea(ability, e.id, false, tgt != null ? tgt.pos : e.pos + e.facing * 4f, toT, 5f, 180f, cast, p); break;
                        case "arcane_barrage":
                            foreach (var h in LiveParty.OrderBy(_ => rng.Value()).Take(3).ToList())
                            { var a = NewArea(ability, e.id, false, h.pos, h.facing, 3.5f, 180f, cast, p); first ??= a; }
                            break;
                    }
                }
                else
                {
                    // simplified level: who is exposed follows the positioning rules (tank in front, rogue behind, ranged far)
                    var party = LiveParty.ToList();
                    IEnumerable<Combatant> exposed = ability switch
                    {
                        "death_nova" => party.Where(h => h.range < 4),
                        "bone_cone" => party.Where(h => h.role == HeroRole.Tank || h.id == target),
                        "ground_slam" => party.Where(h => h.id == (tgt?.id ?? party.FirstOrDefault(x => x.role == HeroRole.Tank)?.id ?? -1)),
                        _ => party.OrderBy(_ => rng.Value()).Take(3),
                    };
                    e.pendingHits.Clear();
                    foreach (var h in exposed.ToList())
                    {
                        // CP033: melee heroes also walk back to the boss after leaving the area (the arena makes them)
                        if (time >= h.stunnedUntil && Roll(DodgeChance(h, ability, cast))) { h.dodgingUntil = time + cast + 0.2f + (CombatTuning.simplifiedParity && h.range < 4 ? Travel(ability) : 0f); Emit(CombatEventKind.Dodge, h, e, 0, $"{h.name} schodzi z obszaru"); }
                        else e.pendingHits.Add(h.id);
                    }
                }
            }
            Emit(CombatEventKind.Telegraph, e, Get(target), cast, line, first);
            if (interruptible) AssignInterrupt(e);
        }

        // ------------------------------------------------------------------ CP032 interrupts (both levels)
        // An interruptible cast is answered by ONE assigned hero (rotation: shortest cooldown first, then fastest
        // reaction). The kick lands after the hero's reaction time; it fails when the cast finishes first, the hero is
        // out of reach, stunned or dead, or the hero fumbles (skill). Poor party coordination makes a second hero kick
        // the same cast (wasted cooldown). Low-priority casts are let through when the party holds its last interrupt.
        public static int InterruptPriority(string ability) => ability switch
        {
            "raise_fallen" or "necromantic_ritual" => 3,       // must stop: more enemies / big damage
            "shadow_volley" => 2,
            _ => 1,
        };
        public static string KickKey(Combatant h) => h.role == HeroRole.Caster ? "counterspell" : h.role == HeroRole.Melee ? "kick" : "silence";
        public static float KickCooldown(Combatant h) => h.role == HeroRole.Melee ? 15f : h.role == HeroRole.Caster ? 24f : 20f;
        static float KickReach(Combatant h) => h.role == HeroRole.Melee ? 2.6f : 30f;
        static bool CanKick(Combatant h) => h.role is HeroRole.Melee or HeroRole.Ranged or HeroRole.Caster;
        /// <summary>Seconds from the cast starting to the kick landing: reaction, boss knowledge, finishing own cast.</summary>
        public float InterruptDelay(Combatant h)
        {
            float notice = Mathf.Lerp(2.2f, 0.5f, h.reaction) * (1f - 0.35f * Knowledge(h));         // recognise the cast
            float ownCast = h.casting == null ? 0f : h.skill >= 0.7f ? 0.2f : Mathf.Max(0.2f, h.castLeft); // veterans cancel, others finish
            float split = 0.4f * (Spatial ? areas.Count(a => a.threatened.Contains(h.id))                // attention split by areas aimed at the hero
                                          : Enemies.Count(x => x.casting != null && x.pendingHits.Contains(h.id)));
            return (notice + ownCast + split) * CombatTuning.reactionScale;
        }
        /// <summary>Party coordination 0..1 (mean execution skill of the living party).</summary>
        public float Coordination => LiveParty.Any() ? LiveParty.Average(h => h.skill) : 0f;
        public int interruptsLanded, interruptsLate, interruptsWasted, interruptsFumbled, interruptsHeld, interruptsNoneReady, castsUninterruptible;

        void AssignInterrupt(Combatant e)
        {
            var ready = LiveParty.Where(h => CanKick(h) && h.Ready(KickKey(h), time) && time >= h.stunnedUntil)
                                 .OrderBy(KickCooldown).ThenByDescending(h => h.reaction).ThenBy(h => h.id).ToList();
            if (ready.Count == 0) { interruptsNoneReady++; Emit(CombatEventKind.Telegraph, e, null, 0, $"Brak gotowego przerwania: {Name(e.casting)}"); return; }
            if (InterruptPriority(e.casting) <= 1 && ready.Count <= 1)
            { interruptsHeld++; Emit(CombatEventKind.Telegraph, e, null, 0, $"Drużyna oszczędza ostatnie przerwanie: {Name(e.casting)}"); return; }
            var main = ready.FirstOrDefault(h => CanHit(h, e, KickReach(h) + 2f)) ?? ready[0];
            e.kickPlans.Add((main.id, time + InterruptDelay(main), e.castSerial));
            var second = ready.FirstOrDefault(h => h != main);
            if (second != null && Roll((1f - Coordination) * 0.6f))               // nobody called it: two heroes go for it
                e.kickPlans.Add((second.id, time + InterruptDelay(second), e.castSerial));
        }

        void ResolveInterrupts()
        {
            foreach (var e in Enemies)
            {
                if (e.kickPlans.Count == 0) continue;
                for (int i = 0; i < e.kickPlans.Count; i++)
                {
                    var (hid, at, serial) = e.kickPlans[i];
                    if (time < at) continue;
                    var h = Get(hid);
                    if (h != null && h.Alive && serial == e.castSerial && e.casting != null && (h.escaping || time < h.dodgingUntil || time < h.stunnedUntil))
                    { e.kickPlans[i] = (hid, time + 0.25f, serial); continue; }       // busy (dodging, stunned): kicks when free
                    e.kickPlans.RemoveAt(i--);
                    if (h == null || !h.Alive || !h.Ready(KickKey(h), time)) continue;
                    if (serial != e.castSerial || e.casting == null || !e.castInterruptible)
                    {   // the cast is already stopped: a second kick on the same cast burns its cooldown
                        h.Use(KickKey(h), time, KickCooldown(h)); interruptsWasted++;
                        Emit(CombatEventKind.Interrupt, h, e, 0, $"{h.name}: przerwanie zmarnowane (cast już przerwany)");
                        continue;
                    }
                    if (!CanHit(h, e, KickReach(h)))
                    {   // out of reach: hand over to the next ready hero if there is still time
                        Emit(CombatEventKind.Telegraph, h, e, 0, $"{h.name}: poza zasięgiem przerwania");
                        var backup = LiveParty.Where(x => x != h && CanKick(x) && x.Ready(KickKey(x), time) && CanHit(x, e, KickReach(x)) && e.kickPlans.All(p => p.hero != x.id))
                                              .OrderBy(KickCooldown).ThenByDescending(x => x.reaction).FirstOrDefault();
                        if (backup != null) e.kickPlans.Add((backup.id, time + 0.5f * InterruptDelay(backup), serial));
                        continue;
                    }
                    h.Use(KickKey(h), time, KickCooldown(h));
                    if (h.casting != null) { h.casting = null; h.castLeft = 0; }                // drops its own cast to kick
                    if (Roll((1f - h.skill) * 0.15f))
                    { interruptsFumbled++; Emit(CombatEventKind.Interrupt, h, e, 0, $"{h.name}: przerwanie chybia ({Name(e.casting)})"); continue; }
                    interruptsLanded++;
                    Emit(CombatEventKind.Interrupt, h, e, 0, $"{h.name} przerywa: {Name(e.casting)} ({e.name})");
                    e.casting = null; e.stunnedUntil = time + 1f; e.kickPlans.RemoveAll(p => p.serial == serial && p.hero == h.id);
                }
            }
        }

        void CastTick(Combatant e)
        {
            e.castLeft -= Dt;
            if (e.castLeft > 0) return;
            var a = e.casting; e.casting = null;
            if (e.castInterruptible && e.kickPlans.Count > 0)
            { interruptsLate++; Emit(CombatEventKind.Telegraph, e, null, 0, $"Przerwanie za późno: {Name(a)} ({e.name})"); }
            else if (!e.castInterruptible && (a == "raise_fallen" || a == "necromantic_ritual" || a == "shadow_volley")) castsUninterruptible++;
            e.kickPlans.Clear();
            float p = e.power * (e.enraged ? 1.5f : 1f);
            switch (a)
            {
                case "bone_cone": case "death_nova": case "ground_slam": case "arcane_barrage":
                    if (Spatial) break;                                 // the area resolves on its own (ResolveAreas)
                    foreach (var id in e.pendingHits.ToList())
                    {
                        var h = Get(id);
                        if (h == null || !h.Alive) continue;
                        if (time < h.dodgingUntil) Emit(CombatEventKind.Dodge, h, e, 0, $"{h.name} unika: {Name(a)}");
                        else Damage(null, h, p * 3f, Name(a));
                    }
                    e.pendingHits.Clear();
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
                PlaceNear(c, e, i);
                Emit(CombatEventKind.Summon, e, c, 0, $"{e.name} przyzywa: {c.name}");
            }
        }

        void PlaceNear(Combatant c, Combatant anchor, int i)
        {
            if (!Spatial) return;
            var at = anchor != null ? anchor.pos : arena.Center(arena.w / 2, arena.h / 2);
            var dir = anchor != null ? anchor.facing : Vector2.up;
            var p = at + Rot(dir, 140f + 80f * i) * 2.6f;
            if (!arena.NearestWalkable(p, 4f, out p)) p = at;
            c.pos = p; c.facing = dir; c.placed = true;
        }

        string Name(string ability) => ability == "rune_trap" ? "pułapka runiczna" : (cat ? cat.Ability(ability)?.displayName : null) ?? ability;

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
            if (!e.enraged && time - e.fightStart > enrageAfter) { e.enraged = true; Emit(CombatEventKind.Enrage, e, null, 0, $"{e.name} wpada w szał (limit czasu)"); }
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
                        if (tgt == null || !CanHit(e, tgt, 4f)) continue;      // CP031: out of melee reach – try the next ability
                        e.Use(a, time, bossTempo * 9f);
                        Emit(CombatEventKind.Ability, e, tgt, 0, $"{e.name}: {Name(a)}");
                        // a frontal swing: the tank in front takes it, a rogue behind does not
                        var cleaved = Spatial ? LiveParty.Where(h => InFront(e, h, 3.6f, 65f)).ToList()
                                              : LiveParty.Where(h => h.range < 4 && (h.role != HeroRole.Melee || (CombatTuning.simplifiedParity ? Roll(RogueInFrontOfCleave) : !Roll(0.6f + 0.35f * h.skill)))).ToList();
                        foreach (var h in cleaved) Damage(e, h, e.power * (e.enraged ? 1.8f : 1.2f), Name(a));
                        return true;
                    case "bone_cone": e.Use(a, time, bossTempo * 13f); Begin(e, a, 1.5f, false, tgt?.id ?? -1, $"{e.name}: {Name(a)}"); return true;
                    case "death_nova": e.Use(a, time, bossTempo * 18f); Begin(e, a, 2.0f, false, -1, $"{e.name}: {Name(a)}"); return true;
                    case "ground_slam": e.Use(a, time, bossTempo * 15f); Begin(e, a, 2.0f, false, tgt?.id ?? -1, $"{e.name}: {Name(a)}"); return true;
                    case "arcane_barrage": e.Use(a, time, bossTempo * 16f); Begin(e, a, 1.8f, false, -1, $"{e.name}: {Name(a)}"); return true;
                    case "shadow_volley": e.Use(a, time, bossTempo * 14f); Begin(e, a, 2.6f, true, -1, $"{e.name}: {Name(a)}"); return true;
                    case "necromantic_ritual": e.Use(a, time, bossTempo * 30f); Begin(e, a, 4.5f, true, -1, $"{e.name}: {Name(a)}"); return true;
                    case "raise_fallen": if (!Enemies.Any(x => !x.Alive && !x.isBoss)) break; e.Use(a, time, bossTempo * 20f); Begin(e, a, 2.5f, true, -1, $"{e.name}: {Name(a)}"); return true;
                    case "summon_dead": e.Use(a, time, bossTempo * 24f); Emit(CombatEventKind.Ability, e, null, 0, $"{e.name}: {Name(a)}"); SummonAdds(e, 2); return true;
                    case "curse_frailty":
                        var victim = LiveParty.Where(h => h.role != HeroRole.Tank).OrderBy(_ => rng.Value()).FirstOrDefault();
                        if (victim == null) break;
                        e.Use(a, time, bossTempo * 12f); victim.cursedUntil = time + 10f;
                        Emit(CombatEventKind.Ability, e, victim, 0, $"{e.name}: {Name(a)} na {victim.name}"); return true;
                    case "grasp":
                        var g = LiveParty.Where(h => h.role != HeroRole.Tank).OrderBy(_ => rng.Value()).FirstOrDefault();
                        if (g == null) break;
                        e.Use(a, time, bossTempo * 16f); g.stunnedUntil = time + 3f; g.casting = null;
                        Emit(CombatEventKind.Ability, e, g, 0, $"{e.name}: {Name(a)} unieruchamia {g.name}"); return true;
                    case "blink":
                        if (tgt == null) break;
                        e.Use(a, time, bossTempo * 20f);
                        foreach (var k in e.threat.Keys.ToList()) e.threat[k] *= 0.4f;
                        if (Spatial)
                        {
                            // the boss vanishes and reappears behind the group: the tank has to pick it up again
                            var far = LiveParty.Where(h => h.role != HeroRole.Tank).OrderByDescending(h => (h.pos - e.pos).sqrMagnitude).FirstOrDefault();
                            if (far != null && arena.NearestWalkable(far.pos + Rot(far.facing, 180f) * 2.5f, 3f, out var bp)) { e.pos = bp; e.path = null; }
                        }
                        Emit(CombatEventKind.Ability, e, null, 0, $"{e.name}: {Name(a)} – zagrożenie zresetowane"); return true;
                    case "soul_empower":
                        e.Use(a, time, bossTempo * 25f); e.empoweredUntil = time + 8f;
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
            if (h.forcedTarget >= 0 && time < h.forcedUntil && Get(h.forcedTarget) is { Alive: true } f) return f;
            // MMORPG kill order: casters that raise/heal, then adds, then the lowest elite, boss last (tank holds the boss)
            return live.OrderBy(e => e.unitRole is UnitRole.Summoner or UnitRole.Healer ? 0 : e.isAdd ? 1 : e.isBoss ? 3 : 2)
                       .ThenBy(e => e.hp).First();
        }

        void HeroTick(Combatant h)
        {
            if (time < h.stunnedUntil || time < h.dodgingUntil) return;
            if (h.role is HeroRole.Healer or HeroRole.Caster) h.mana = Math.Min(h.maxMana, h.mana + (h.role == HeroRole.Healer ? 0.11f : 0.15f));
            else if (h.role == HeroRole.Melee) h.mana = Math.Min(h.maxMana, h.mana + 1.0f);          // rogue energy
            if (Spatial && h.escaping) return;                                                       // running out of an area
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
            // an enemy attacking someone else: taunt it back (ranged taunt, needs sight)
            var loose = LiveEnemies.Where(e => TopThreat(e) is { } t && t != h && (e.isBoss || e.isElite || e.unitRole != UnitRole.Assassin) && CanHit(h, e, 30f))
                                   .OrderByDescending(e => e.isBoss).FirstOrDefault();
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
            if (!CanHit(h, tgt)) return;
            if (h.Ready("slam", time)) { h.Use("slam", time, 6f); Damage(h, tgt, h.power * 2f, "Uderzenie tarczą", 1.6f); return; }
            var around = Near(LiveEnemies, h.pos, 8f).ToList();
            if (h.Ready("thunder", time) && around.Count >= 3)
            {
                h.Use("thunder", time, 10f);
                foreach (var e in around) Damage(h, e, h.power * 0.9f, "Grzmot młota", 1.5f);
                return;
            }
            Swing(h, tgt, "Cios młotem");
        }

        bool CanHeal(Combatant h, Combatant t) => !Spatial || t == h || Gap(h, t) <= 30f && arena.LineOfSight(h.pos, t.pos);

        void HealerTick(Combatant h)
        {
            if (h.casting != null) { h.castLeft -= Dt; if (h.castLeft > 0) return; FinishHeal(h); return; }
            // CP033: standing inside a point-blank boss radius, the healer steps out before the next cast unless someone is
            // in danger (back-to-back heals used to pin it there: 35% of the fight inside the nova, ai_behavior_cp033_probe)
            if (Spatial && InPointBlank(h) && !LiveParty.Any(x => x.Pct < 0.4f)) return;
            var cursed = LiveParty.FirstOrDefault(x => time < x.cursedUntil && CanHeal(h, x));
            if (cursed != null && h.Ready("dispel", time)) { h.Use("dispel", time, 8f); cursed.cursedUntil = 0; Emit(CombatEventKind.Dispel, h, cursed, 0, $"{h.name}: Oczyszczenie z {cursed.name}"); return; }
            // CP031: external defensive – the healer shields a tank in trouble (its own wall is spent or not up)
            var tank = LiveParty.FirstOrDefault(x => x.role == HeroRole.Tank);
            if (tank != null && tank.Pct < 0.45f && time >= tank.wallUntil && h.Ready("ward", time) && h.mana >= 6 && CanHeal(h, tank))
            {
                h.mana -= 6; h.Use("ward", time, 40f); tank.wallUntil = time + 5f;
                Emit(CombatEventKind.Defensive, h, tank, 0, $"{h.name}: Pancerz wiary na {tank.name} (−50% obrażeń, 5 s)"); return;
            }
            // CP031: mana discipline – below 45% mana the healer stops topping off and keeps the tank first
            bool thrifty = h.mana < 45f;
            float Need(Combatant x) => x.role == HeroRole.Tank ? (thrifty ? 0.85f : 0.92f) : (thrifty ? 0.72f : 0.9f);
            var hurtAll = LiveParty.Where(x => x.Pct < Need(x)).OrderBy(x => x.Pct - (x.role == HeroRole.Tank ? 0.12f : 0f)).ToList();
            var hurt = hurtAll.Where(x => CanHeal(h, x)).ToList();
            if (hurtAll.Count > 0 && hurt.Count == 0) NoteRange(h, hurtAll[0]);
            if (hurt.Count(x => x.Pct < 0.75f) >= 3 && h.Ready("group", time) && h.mana >= 14) { h.mana -= 14; h.Use("group", time, 10f); h.casting = "group"; h.castLeft = 1.8f; Emit(CombatEventKind.Cast, h, null, 1.8f, $"{h.name}: Modlitwa uzdrowienia"); return; }
            if (h.mana < 22f && h.Ready("focus", time) && !LiveParty.Any(x => x.Pct < 0.45f))
            { h.Use("focus", time, 75f); h.casting = "focus"; h.castLeft = 2.5f; Emit(CombatEventKind.Cast, h, h, 2.5f, $"{h.name}: Modlitwa skupienia (mana)"); return; }
            if (hurt.Count > 0 && h.mana >= 5) { h.mana -= hurt[0].Pct < 0.4f ? 7 : 5; h.casting = "heal"; h.castLeft = hurt[0].Pct < 0.4f ? 0.8f : 1.4f; h.castTarget = hurt[0].id; return; }
            var tgt = Focus(h);
            if (tgt != null) { h.target = tgt.id; Swing(h, tgt, "Pokuta"); }
        }

        /// <summary>CP031: heals grow with the healer's gear and level like every other hero's power (1 at item level 10).</summary>
        static float HealScale(Combatant h) => h.profile != null && h.profile.basePower > 0 ? h.power / h.profile.basePower : 1f;

        void FinishHeal(Combatant h)
        {
            var mode = h.casting; h.casting = null;
            if (mode == "focus") { h.mana = Math.Min(h.maxMana, h.mana + 40f); Emit(CombatEventKind.Resource, h, h, 40, $"{h.name}: Modlitwa skupienia (+40 many)"); return; }
            if (mode == "group") { foreach (var x in LiveParty.Where(x => CanHeal(h, x)).ToList()) Heal(h, x, 210 * HealScale(h), "Modlitwa uzdrowienia"); return; }
            var t = Get(h.castTarget);
            if (t != null && CanHeal(h, t)) Heal(h, t, (t.Pct < 0.4f ? 260 : 330) * HealScale(h), t.Pct < 0.4f ? "Szybkie leczenie" : "Leczenie");
        }

        void DpsTick(Combatant h)
        {
            // CP032: interrupts are assigned when the cast starts (AssignInterrupt) and land in ResolveInterrupts
            if (h.casting != null)
            {
                h.castLeft -= Dt; if (h.castLeft > 0) return;
                var done = h.casting; h.casting = null;
                if (done == "evocation") { h.mana = Math.Min(h.maxMana, h.mana + 60f); Emit(CombatEventKind.Resource, h, h, 60, $"{h.name}: Przywołanie many (+60)"); return; }
                var t = Get(h.castTarget);
                if (t != null && t.Alive && CanHit(h, t)) Damage(h, t, h.power, "Lodowy pocisk");
                return;
            }
            var tgt = Focus(h);
            if (tgt == null) return;
            h.target = tgt.id;
            if (!CanHit(h, tgt)) { if (h.range > 4) NoteRange(h, tgt); return; }
            var around = Near(LiveEnemies, tgt.pos, 8f).ToList();
            switch (h.role)
            {
                case HeroRole.Melee when h.Ready("backstab", time) && h.mana >= 40 && (Spatial ? Behind(h, tgt) : Roll(0.6f + 0.35f * h.skill)):
                    h.mana -= 40; h.Use("backstab", time, 5f); Damage(h, tgt, h.power * 2.2f, "Cios w plecy"); return;
                case HeroRole.Ranged when around.Count >= 3 && h.Ready("volley", time):
                    h.Use("volley", time, 10f); foreach (var e in around) Damage(h, e, h.power * 0.9f, "Salwa"); return;
                case HeroRole.Caster when around.Count >= 3 && h.Ready("blizzard", time) && h.mana >= 14:
                    h.mana -= 14; h.Use("blizzard", time, 15f); foreach (var e in around) Damage(h, e, h.power * 0.6f, "Zamieć"); return;
                case HeroRole.Caster when h.mana < 4:
                    if (h.Ready("evocation", time)) { h.Use("evocation", time, 60f); h.casting = "evocation"; h.castLeft = 3f; Emit(CombatEventKind.Cast, h, h, 3f, $"{h.name}: Przywołanie many"); }
                    return;
                case HeroRole.Caster when Spatial && InPointBlank(h):
                    return;                                                  // CP033: step out of the nova radius first
                case HeroRole.Caster:
                    h.mana -= 4; h.casting = "bolt"; h.castLeft = h.attackInterval; h.castTarget = tgt.id; return;
            }
            Swing(h, tgt, h.role == HeroRole.Ranged ? "Strzał" : "Cios");
        }

        void Swing(Combatant h, Combatant tgt, string what)
        {
            h.swing -= Dt;
            if (h.swing > 0) return;
            if (!CanHit(h, tgt)) { h.swing = 0; return; }
            h.swing = h.attackInterval;
            Damage(h, tgt, h.power, what);
        }

        // ------------------------------------------------------------------ detailed level: arena, reactions, movement
        /// <summary>Switches the fight to the detailed level. Fighters without a position are lined up at partyAt/enemyAt.</summary>
        public void UseArena(ArenaGrid g, Vector2 partyAt, Vector2 enemyAt)
        {
            arena = g;
            int pi = 0, ei = 0;
            foreach (var c in all)
            {
                var face = (c.side == Side.Party ? enemyAt - partyAt : partyAt - enemyAt).normalized;
                if (face.sqrMagnitude < 0.5f) face = Vector2.up;
                if (c.placed) { if (!g.NearestWalkable(c.pos, 4f, out var q)) q = c.pos; c.pos = q; continue; }
                var side = new Vector2(face.y, -face.x);
                int k = c.side == Side.Party ? pi++ : ei++;
                var p = (c.side == Side.Party ? partyAt : enemyAt) + side * ((k % 5) - 2) * 1.6f - face * (k / 5) * 1.6f;
                if (!g.NearestWalkable(p, 4f, out p)) p = c.side == Side.Party ? partyAt : enemyAt;
                c.pos = p; c.facing = face; c.placed = true;
            }
        }

        static Vector2 Rot(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static Vector2 Dir(Vector2 from, Vector2 to) { var d = to - from; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up; }

        /// <summary>Heroes notice areas they stand in, decide after a delay, sometimes err, and walk out.</summary>
        void React()
        {
            foreach (var h in LiveParty)
            {
                if (time < h.stunnedUntil) continue;
                AreaEffect threat = null;
                foreach (var a in areas) if (time < a.resolveAt && a.Contains(h.pos, h.bodyRadius + 0.3f)) { threat = a; break; }
                if (threat == null)
                {
                    if (h.escaping && !areas.Any(a => a.id == h.areaFor)) h.escaping = false;
                    if (!h.escaping) { h.areaFor = -1; h.mistake = false; }
                    continue;
                }
                if (h.areaFor != threat.id) { h.areaFor = threat.id; h.decideAt = time + DecisionDelay(h); h.mistake = false; h.escaping = false; threat.threatened.Add(h.id); continue; }
                if (h.escaping || h.mistake || time < h.decideAt) continue;
                if (Roll(ErrorChance(h)))
                {
                    h.mistake = true;
                    Emit(CombatEventKind.Mistake, h, Get(threat.source), 0, $"{h.name}: błąd – zostaje w obszarze ({Name(threat.ability)})");
                    continue;
                }
                h.goal = SafeSpot(h, threat);
                h.escaping = true; h.path = null; h.casting = null;
            }
        }

        Vector2 SafeSpot(Combatant h, AreaEffect a)
        {
            var exit = a.Exit(h.pos, h.bodyRadius + 1.0f);
            for (int k = 0; k < 11; k++)
            {
                var cand = k == 0 ? exit : a.center + Rot(exit - a.center, (k % 2 == 1 ? 1 : -1) * 25f * ((k + 1) / 2));
                if (arena.NearestWalkable(cand, 2f, out var q) && !areas.Any(o => time < o.resolveAt && o.Contains(q, h.bodyRadius))) return q;
            }
            return exit;
        }

        void ResolveAreas()
        {
            for (int i = areas.Count - 1; i >= 0; i--)
            {
                var a = areas[i];
                if (time + 1e-4f < a.resolveAt) continue;
                areas.RemoveAt(i);
                var src = Get(a.source);
                if (a.source >= 0 && (src == null || !src.Alive)) continue;
                foreach (var h in LiveParty.ToList())
                {
                    if (a.Contains(h.pos, h.bodyRadius * 0.5f)) Damage(null, h, a.power, Name(a.ability));
                    else if (a.threatened.Contains(h.id)) Emit(CombatEventKind.Dodge, h, src, 0, $"{h.name} unika: {Name(a.ability)}");
                }
                foreach (var h in Party) if (h.areaFor == a.id) { h.areaFor = -1; h.escaping = false; h.mistake = false; }
            }
        }

        Vector2? Centroid(IEnumerable<Combatant> who)
        {
            var list = who.ToList();
            if (list.Count == 0) return null;
            var s = Vector2.zero; foreach (var c in list) s += c.pos;
            return s / list.Count;
        }

        /// <summary>A spot at distance d from the target with line of sight, as close as possible to the preferred direction.</summary>
        Vector2 RangedSpot(Combatant c, Combatant t, float d, Vector2 dir)
        {
            foreach (float f in new[] { 1f, 0.75f, 0.5f })
                for (int k = 0; k < 9; k++)
                {
                    var cand = t.pos + Rot(dir, (k % 2 == 1 ? 1 : -1) * 20f * ((k + 1) / 2) + c.offsetAngle) * (d * f);
                    if (arena.Walkable(cand) && arena.LineOfSight(cand, t.pos)) return cand;
                }
            return t.pos + dir * (t.bodyRadius + c.bodyRadius + 1f);
        }

        // CP033: point-blank boss areas (Death Nova, 8.5 m around the boss). Ranged heroes and the healer keep out of that
        // radius instead of standing in it and running out at every cast (the healer used to settle 6-10 m from the boss:
        // RangedSpot shrinks to 7.5/5 m near walls and the 4 m hold tolerance let it stay closer). The simplified level
        // already assumes ranged roles are not exposed to the nova (parity_diag_cp033_before.json).
        public const float NovaRadius = 8.5f;
        readonly List<Vector2> pointBlank = new();
        /// <summary>Centres of open point-blank boss radii this step (detailed level; audits and views).</summary>
        public IReadOnlyList<Vector2> PointBlankCenters => pointBlank;

        void RefreshPointBlank()
        {
            pointBlank.Clear();
            if (!CombatTuning.pointBlankAwareness) return;
            foreach (var e in LiveEnemies) if (e.isBoss && OpenAbilities(e).Contains("death_nova")) pointBlank.Add(e.pos);
        }

        float KeepOut(Combatant c) => NovaRadius + c.bodyRadius + 1.2f;

        /// <summary>True when a ranged hero or the healer stands inside a point-blank boss radius (with a hold margin).</summary>
        bool InPointBlank(Combatant c, float slack = 0.6f)
        {
            if (c.side != Side.Party || c.role is HeroRole.Tank or HeroRole.Melee) return false;
            float k = KeepOut(c) - slack;
            foreach (var p in pointBlank) if ((c.pos - p).sqrMagnitude < k * k) return true;
            return false;
        }

        Vector2 OutsidePointBlank(Combatant c, Vector2 spot)
        {
            if (c.role is HeroRole.Tank or HeroRole.Melee) return spot;
            float k = KeepOut(c);
            foreach (var p in pointBlank)
            {
                var d = spot - p;
                if (d.sqrMagnitude >= k * k) continue;
                var dir = d.sqrMagnitude > 1e-3f ? d.normalized : Dir(p, c.pos);
                for (int i = 0; i < 7; i++)
                {
                    var cand = p + Rot(dir, (i % 2 == 1 ? 1 : -1) * 20f * ((i + 1) / 2)) * (k + 0.4f);
                    if (arena.Walkable(cand)) return cand;
                }
            }
            return spot;
        }

        Vector2 Desired(Combatant c)
        {
            var spot = DesiredRaw(c);
            return c.side == Side.Party && pointBlank.Count > 0 ? OutsidePointBlank(c, spot) : spot;
        }

        Vector2 DesiredRaw(Combatant c)
        {
            var t = Get(c.target);
            if (c.side == Side.Dungeon)
            {
                if (t == null || !t.Alive) return c.pos;
                if (c.range > 4) return RangedSpot(c, t, Mathf.Min(c.range - 3f, 12f), Dir(t.pos, c.pos));
                return t.pos + Rot(Dir(t.pos, c.pos), c.offsetAngle) * (t.bodyRadius + c.bodyRadius + 0.5f);
            }
            var tank = LiveParty.FirstOrDefault(h => h.role == HeroRole.Tank);
            if (c.role is HeroRole.Ranged or HeroRole.Caster or HeroRole.Healer)
            {
                // kite melee that chase this hero
                var chaser = LiveEnemies.FirstOrDefault(e => e.target == c.id && e.range <= 4 && Gap(e, c) < 4f);
                if (chaser != null && arena.NearestWalkable(c.pos + Dir(chaser.pos, c.pos) * 6f, 2f, out var kite)) return kite;
            }
            switch (c.role)
            {
                case HeroRole.Tank:
                {
                    if (t == null || !t.Alive) return c.pos;
                    // stand so the target faces away from the group
                    var group = Centroid(LiveParty.Where(h => h.role != HeroRole.Tank));
                    var away = group.HasValue ? Dir(group.Value, t.pos) : Dir(c.pos, t.pos);
                    return t.pos + Rot(away, c.offsetAngle) * (t.bodyRadius + c.bodyRadius + 0.7f);
                }
                case HeroRole.Melee:
                    if (t == null || !t.Alive) return c.pos;
                    return t.pos + Rot(-t.facing, 15f + c.offsetAngle) * (t.bodyRadius + c.bodyRadius + 0.6f);   // behind the target
                case HeroRole.Healer:
                {
                    var boss = tank != null ? Get(tank.target) : t;
                    if (tank == null || boss == null || !boss.Alive) return tank != null ? tank.pos + Dir(tank.pos, c.pos) * 6f : c.pos;
                    var spot = RangedSpot(c, boss, 10f, Rot(Dir(tank.pos, boss.pos), -25f));
                    return arena.LineOfSight(spot, tank.pos) ? spot : RangedSpot(c, tank, 9f, Dir(tank.pos, c.pos));
                }
                default:
                {
                    if (t == null || !t.Alive) return c.pos;
                    var baseDir = tank != null && tank.target == t.id ? Dir(tank.pos, t.pos) : Dir(t.pos, c.pos);
                    return RangedSpot(c, t, c.role == HeroRole.Ranged ? 15f : 13f, Rot(baseDir, c.role == HeroRole.Ranged ? 25f : -25f));
                }
            }
        }

        void Move()
        {
            RefreshPointBlank();
            foreach (var c in all)
            {
                if (!c.Alive || time < c.stunnedUntil) { c.velocity = default; continue; }
                var t = Get(c.target);
                bool hold = c.casting != null && !c.escaping;                 // casters plant their feet while casting
                var goal = c.escaping ? c.goal : Desired(c);
                if (!c.escaping && t != null && t.Alive)
                {
                    float off = (goal - c.pos).magnitude;
                    bool precise = c.side == Side.Party && c.role is HeroRole.Tank or HeroRole.Melee;
                    if (CanHit(c, t) && (precise ? off < 0.8f : off < 4f)) hold = true;
                }
                // CP033: never settle inside a point-blank boss radius (ranged and healer; casting ones step out after the cast)
                if (!c.escaping && c.casting == null && InPointBlank(c)) hold = false;
                if (hold) c.velocity = default; else StepTowards(c, goal);
                if (t != null && t.Alive && (c.velocity.sqrMagnitude < 0.01f || CanHit(c, t))) c.facing = Dir(c.pos, t.pos);
                else if (c.velocity.sqrMagnitude > 0.01f) c.facing = c.velocity.normalized;
            }
            Separate();
        }

        void StepTowards(Combatant c, Vector2 goal)
        {
            if ((goal - c.pos).sqrMagnitude < 0.04f) { c.velocity = default; return; }
            if (c.path == null || time >= c.repathAt || (c.pathGoal - goal).sqrMagnitude > 1f)
            {
                c.path = arena.Path(c.pos, goal); c.pathAt = 0; c.pathGoal = goal; c.repathAt = time + 1f + 0.1f * (c.id % 5);
                if (c.path == null) { Blocked(c, "brak przejścia"); return; }
            }
            var before = c.pos;
            float step = c.moveSpeed * Dt * (time < c.cursedUntil ? 0.85f : 1f);
            while (step > 0 && c.pathAt < c.path.Count)
            {
                var wp = c.path[c.pathAt]; var d = wp - c.pos; float m = d.magnitude;
                if (m <= step) { c.pos = wp; step -= m; c.pathAt++; } else { c.pos += d / m * step; step = 0; }
            }
            // a hero does not walk into a telegraphed area it is not already standing in
            if (c.side == Side.Party && !c.escaping && areas.Any(a => time < a.resolveAt && a.Contains(c.pos, c.bodyRadius) && !a.Contains(before, c.bodyRadius))) c.pos = before;
            c.velocity = (c.pos - before) / Dt;
            if (time >= c.progressAt)
            {
                if ((c.pos - c.lastProgressPos).magnitude < 0.25f && (goal - c.pos).magnitude > 1.2f) Blocked(c, "utknął w drodze");
                else if (c.blocked > 0 && (c.pos - c.lastProgressPos).magnitude > 1f) c.blocked--;
                c.lastProgressPos = c.pos; c.progressAt = time + 1.5f;
            }
        }

        /// <summary>A failed approach: try another angle; after three failures a damage dealer changes target.</summary>
        void Blocked(Combatant c, string why)
        {
            c.blocked++; c.path = null; c.repathAt = time + 0.5f;
            c.offsetAngle += 55f;
            if (c.side == Side.Party && time >= c.blockedNoteAt)
            {
                c.blockedNoteAt = time + 4f;
                Emit(CombatEventKind.Blocked, c, Get(c.target), c.blocked, $"{c.name}: {why} – szuka innej pozycji");
            }
            if (c.blocked < 3) return;
            c.blocked = 0;
            if (c.side != Side.Party || c.role is HeroRole.Tank or HeroRole.Healer) return;
            var alt = LiveEnemies.Where(e => e.id != c.target).OrderBy(e => (e.pos - c.pos).sqrMagnitude).FirstOrDefault(e => arena.Path(c.pos, e.pos) != null);
            if (alt == null) return;
            c.forcedTarget = alt.id; c.forcedUntil = time + 6f;
            Emit(CombatEventKind.Retarget, c, alt, 0, $"{c.name}: nie może dojść do celu – atakuje {alt.name}");
        }

        void Separate()
        {
            var live = all.Where(c => c.Alive).ToList();
            for (int i = 0; i < live.Count; i++)
                for (int j = i + 1; j < live.Count; j++)
                {
                    var a = live[i]; var b = live[j];
                    float min = a.bodyRadius + b.bodyRadius + (a.side == b.side ? 0.25f : 0f);
                    var d = b.pos - a.pos; float m = d.magnitude;
                    if (m >= min) continue;
                    var n = m > 1e-3f ? d / m : Rot(Vector2.up, 37f * (a.id + b.id));
                    float push = (min - m) * 0.5f;
                    var pa = a.pos - n * push; var pb = b.pos + n * push;
                    bool fixA = a.isBoss || a.casting != null, fixB = b.isBoss || b.casting != null;
                    if (!fixA && arena.Walkable(pa)) a.pos = fixB ? a.pos - n * push * 2f : pa;
                    if (!fixB && arena.Walkable(pb)) b.pos = fixA ? b.pos + n * push * 2f : pb;
                }
        }
    }

    static class CombatantExt
    {
        public static Combatant Full(this Combatant c) { c.hp = c.maxHp; return c; }
    }
}

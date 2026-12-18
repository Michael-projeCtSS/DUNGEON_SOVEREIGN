using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Characters;

namespace DungeonSovereign.Combat
{
    /// <summary>
    /// The party between fights: five persistent heroes with identity, class and specialization, rest after a victory,
    /// death and retry after a wipe (each hero learns the encounter: shorter decisions, fewer mistakes), experience and
    /// levels, loot from the lord's tables distributed by need (class, spec, armour and weapon type, stats, BiS) and
    /// equipped between fights. Applies the lord's plan (defenders, elites, armed traps, boss kits, difficulty).
    /// Deterministic for a given seed. Independent of the view.
    /// </summary>
    public sealed class PartyExpedition
    {
        public readonly List<Combatant> heroes = new();
        public readonly List<LootDrop> loot = new();
        public readonly List<string> journal = new();
        public int fights, wipes, heroDeaths;
        /// <summary>CP028: souls the lord paid for minted loot (each drop is the lord's investment).</summary>
        public int lootSouls;
        public int maxAttempts = 3;
        /// <summary>CP028 world mode: experience multiplier and level cap (a season must not trivialise every difficulty).</summary>
        public float xpScale = 1f;
        public int levelCap = 30;
        /// <summary>World mode: fewer drops per kill than the showcase slice (a season of progression, not one run).</summary>
        public float dropScale = 1f;
        /// <summary>Interventions the dungeon lord may spend over the whole expedition (the player's budget).</summary>
        public int lordWill = 3;
        public LordPlan plan;
        public ulong seed;
        readonly ArchitectCatalog cat;
        DeterministicRandom rng;

        public static readonly (string name, string race, string spec, string guild, string motivation, float reaction, float skill, float greed)[] DefaultProfiles =
        {
            ("Borin", "Krasnolud", "warrior_bulwark", "Młoty Północy", "Sława gildii i pierwsze zabicie Króla Śmierci", 0.72f, 0.75f, 0.3f),
            ("Alda", "Człowiek", "priest_devotion", "Młoty Północy", "Chronić przyjaciół z gildii", 0.6f, 0.7f, 0.2f),
            ("Kesh", "Człowiek", "rogue_venom", "bez gildii", "Złoto i łup – rzuca na wszystko", 0.7f, 0.5f, 0.85f),
            ("Sylwen", "Elfka", "hunter_marksman", "Srebrny Liść", "BiS: Łuk łowcy dusz", 0.65f, 0.7f, 0.5f),
            ("Ilmar", "Człowiek", "mage_frost", "Młoty Północy", "Wiedza o nekropolii (pierwsza wyprawa)", 0.5f, 0.55f, 0.4f),
        };

        /// <summary>Back-compatible role/name list (views and tests).</summary>
        public static readonly (HeroRole role, string name)[] DefaultParty = DefaultProfiles
            .Select(p => (HeroClasses.Spec(p.spec).role, $"{p.name} ({HeroClasses.Spec(p.spec).className})")).ToArray();

        public PartyExpedition(ArchitectCatalog catalog, ulong seed = 26, LordPlan plan = null)
        {
            cat = catalog; this.seed = seed; rng = new DeterministicRandom(seed * 7919 + 1);
            this.plan = plan;
            if (plan != null) lordWill = plan.will;
            for (int i = 0; i < DefaultProfiles.Length; i++) heroes.Add(MakeHero(DefaultProfiles[i], seed + (ulong)i));
            heroes[0].profile.friends.AddRange(new[] { "Alda", "Ilmar" });
            heroes[1].profile.friends.AddRange(new[] { "Borin", "Ilmar" });
            heroes[4].profile.friends.AddRange(new[] { "Borin", "Alda" });
        }

        /// <summary>CP028: an expedition of any persistent heroes (the living world forms the party; their state carries on).</summary>
        public PartyExpedition(ArchitectCatalog catalog, IEnumerable<Combatant> party, ulong seed, LordPlan plan)
        {
            cat = catalog; this.seed = seed; rng = new DeterministicRandom(seed * 7919 + 1);
            this.plan = plan;
            if (plan != null) lordWill = plan.will;
            heroes.AddRange(party);
            foreach (var h in heroes) { h.hp = h.maxHp; h.placed = false; }
        }

        public static Combatant MakeHero((string name, string race, string spec, string guild, string motivation, float reaction, float skill, float greed) d, ulong seed)
        {
            var spec = HeroClasses.Spec(d.spec);
            var c = CombatSim.Hero(spec.role, $"{d.name} ({spec.className})");
            HeroClasses.Apply(c, spec);
            c.reaction = d.reaction; c.skill = d.skill;
            var p = new HeroProfile
            {
                id = d.name.ToLowerInvariant(), name = d.name, race = d.race, spec = spec, guild = d.guild, faction = "Wolne Królestwa",
                motivation = d.motivation, greed = d.greed, basePower = c.power, baseHp = c.maxHp,
            };
            p.PickTalents(seed * 31 + 7);
            LootCatalog.DeriveBis(p);
            c.profile = p;
            return c;
        }

        public float GearScore => heroes.Count == 0 ? 0 : (float)heroes.Average(h => h.gear.Values.Average());

        /// <summary>Enemies of an encounter node, from the layout's groups and boss instances, shaped by the lord's plan.</summary>
        public List<Combatant> Enemies(DungeonLayout l, ProgressionNode n)
        {
            var list = new List<Combatant>();
            string label = n.label ?? n.id;
            bool elite = plan != null && plan.eliteGroups.Contains(label);
            foreach (var gid in n.groupIds)
            {
                var g = l.groups.FirstOrDefault(x => x.id == gid);
                if (g == null) continue;
                foreach (var m in g.members) { var u = cat ? cat.Unit(m.unitId) : null; if (u) list.Add(CombatSim.Unit(u, m.level + (elite ? 2 : 0))); }
            }
            if (plan != null && plan.extraUnits.TryGetValue(label, out int extra) && cat && cat.Unit("skeleton_warrior") is { } sk)
                for (int i = 0; i < extra; i++) list.Add(CombatSim.Unit(sk, 1 + (elite ? 2 : 0)));
            foreach (var bid in n.bossIds)
            {
                var b = l.bosses.FirstOrDefault(x => x.id == bid);
                var def = b != null && cat ? cat.Boss(b.bossId) : null;
                if (!def) continue;
                var kit = plan != null && plan.bossKits.TryGetValue(def.id, out var k) ? k : b.abilities;
                list.Add(CombatSim.Boss(def, kit));
            }
            var (hpK, powK) = plan?.DifficultyScale ?? (1f, 1f);
            bool fortified = plan != null && plan.keyLevel > 0 && plan.affix == "ufortyfikowani";
            foreach (var e in list)
            {
                if (elite && !e.isBoss) { e.maxHp *= 1.3f; e.armor += 0.05f; }
                if (fortified && !e.isBoss) { e.maxHp *= 1.2f; e.power *= 1.1f; }
                e.maxHp *= hpK; e.power *= powK; e.hp = e.maxHp;
            }
            return list;
        }

        /// <summary>A fresh fight with the persistent heroes (health carries over; cooldowns reset).</summary>
        public CombatSim Begin(string name, List<Combatant> enemies, bool lordMayIntervene = false)
        {
            var sim = new CombatSim(cat, heroes.Where(h => h.Alive), enemies, seed + (ulong)(fights * 131 + wipes * 17 + 3), lordMayIntervene ? lordWill : 0)
            {
                encounterName = name,
                bossKey = enemies.FirstOrDefault(e => e.isBoss)?.unitId ?? name,
            };
            if (plan != null && plan.armedTraps.Contains(name)) sim.armedTrapAt = 3f;
            if (plan != null) { var dp = plan.Profile; sim.bossTempo = dp.tempo; sim.castScale = dp.cast; sim.enrageAfter = dp.enrage; }
            foreach (var h in heroes) h.placed = false;
            fights++;
            return sim;
        }

        /// <summary>Settles a finished fight. Returns true when the party may continue (victory, or a retry is allowed).</summary>
        public bool Finish(CombatSim sim, int tier, bool boss, bool elite)
        {
            lordWill -= sim.lordWillStart - sim.lordWill;
            int dead = heroes.Count(h => !h.Alive);
            heroDeaths += dead;
            foreach (var h in heroes)
            {
                // everyone who was there learns the encounter; a wipe teaches more than a clean kill
                float k = h.knowledge.TryGetValue(sim.bossKey ?? "", out var v) ? v : 0f;
                h.knowledge[sim.bossKey ?? ""] = Math.Min(1f, k + (sim.outcome == CombatOutcome.Victory ? 0.15f : 0.3f + 0.1f * h.skill));
            }
            if (sim.outcome == CombatOutcome.Victory)
            {
                Rest();
                Experience((int)((tier * 120 + (boss ? 250 : 0)) * xpScale));
                journal.Add($"{sim.encounterName}: zwycięstwo w {sim.time:0.0} s" + (dead > 0 ? $", wskrzeszono {dead}" : ""));
                Roll(tier, boss, elite, sim.encounterName);
                foreach (var h in heroes) if (h.profile != null) h.profile.kills++;
                return true;
            }
            wipes++;
            foreach (var h in heroes) if (h.profile != null) h.profile.wipes++;
            Rest();
            journal.Add($"{sim.encounterName}: porażka ({(sim.outcome == CombatOutcome.Timeout ? "limit czasu" : "drużyna poległa")}) – powrót do punktu odrodzenia; drużyna zna walkę lepiej");
            return true;
        }

        void Experience(int xp)
        {
            foreach (var h in heroes)
            {
                h.xp += xp;
                if (h.level >= levelCap) { h.xp = 0; continue; }
                while (h.xp >= 1000 && h.level < levelCap) { h.xp -= 1000; h.level++; LootRules.Recompute(h); journal.Add($"{h.name} awansuje na poziom {h.level}"); }
            }
        }

        public void Rest() { foreach (var h in heroes) h.hp = h.maxHp; }

        void Roll(int tier, bool boss, bool elite, string source)
        {
            // loot tiers: trash and elites drop crypt gear, the first boss its own set, the throne boss the epic set
            int lootTier = !boss ? 0 : source.Contains("Król") ? 2 : 1;
            float gen = plan?.lootGenerosity ?? 1f;
            float baseDrops = (boss ? 2f : elite ? 1f : 0.5f) * dropScale;
            float want = baseDrops * gen;
            int drops = (int)want + (rng.Value() < want - (int)want ? 1 : 0);
            var dprof = plan?.Profile ?? DifficultyRules.Of(Difficulty.Normal);
            var pool = LootCatalog.Pool(lootTier, plan?.featuredClass)
                .Select(p => (item: LootCatalog.Upgraded(p.item, dprof.lootBonus, dprof.tag), w: p.w))
                // smart loot: items someone in the party can wear are twice as likely (personal loot tables of the GDD)
                .Select(p => (item: p.item, w: p.w * (heroes.Any(h => LootCatalog.Usable(h.profile?.spec, p.item)) ? 2f : 1f))).ToList();
            float total = pool.Sum(p => p.w);
            for (int i = 0; i < drops; i++)
            {
                // a heavier hand towards what the party can use (the table is legal for classes that visit this dungeon)
                float r = rng.Value() * total; ItemDef it = pool[pool.Count - 1].item;
                foreach (var (item, w) in pool) { r -= w; if (r <= 0) { it = item; break; } }
                var d = LootRules.Distribute(it, heroes, ref rng, source);
                lootSouls += (lootTier + 1) * 5 + dprof.lootBonus;
                loot.Add(d);
                journal.Add($"Łup: {d}");
            }
        }
    }

    /// <summary>
    /// CP028: one whole expedition through a layout's encounters in progression order, shared by the living world, the
    /// strategy comparisons and the tests (simplified level, or the detailed spatial level on an open arena). Each fight
    /// may be retried while the heroes' patience lasts; the lord's plan spends will at boss health thresholds.
    /// </summary>
    public static class ExpeditionRunner
    {
        public sealed class Result
        {
            public bool cleared, timed = true;
            public float time;
            public string trail = "", stoppedAt;
            public int bossesKilled;
            public readonly List<CombatSim> fights = new();
        }

        public static IEnumerable<ProgressionNode> Encounters(DungeonLayout l) =>
            l.progression.nodes.Where(n => n.groupIds.Count > 0 || n.bossIds.Count > 0);

        // CP041 (ISS-006): one rule set for the living world (PartyRunner + EncounterView) and this runner. Before, the
        // world gave a plain mob group tier 1 experience while this runner gave every non-boss fight tier 2, so the
        // world's party reached the Death King one level lower (10 vs 11): 99/200 first-attempt wins with the world's
        // rule against 166/200 (reports/U09/data/parity_cp041.json). Every balance measurement since CP028 (difficulty
        // budget, Lord economy, Mythic+4 accepted by the GD) was calibrated on tier 2, and tier 1 would change it
        // (M+4 tyranny 91% -> 66% at skill 0.6, economy margin +24% -> +2..12%): both paths now use the calibrated
        // tier 2 for every non-boss fight (elites still differ by level, health and loot). PD-011 for the GD.

        /// <summary>A node whose defenders include a boss: bosses and mini-bosses (Lord may intervene, boss loot).</summary>
        public static bool IsBoss(ProgressionNode n) => n.kind is NodeKind.Boss or NodeKind.MiniBoss;

        /// <summary>Experience tier of a fight (PartyExpedition.Finish): bosses 3, every other fight 2 (calibrated rule).</summary>
        public static int Tier(ProgressionNode n) => IsBoss(n) ? 3 : 2;

        // Respect authored end conditions. No assumptions about localized names or node order.
        public static bool UnlocksFinale(DungeonLayout layout, ProgressionNode node) =>
            IsBoss(node) && layout.progression.nodes.Any(end => end.kind == NodeKind.End &&
                end.unlock != null && (end.unlock.kind == ConditionKind.NodeDone ||
                end.unlock.kind == ConditionKind.AnyNodeDone) && end.unlock.ids.Contains(node.id));

        static readonly float[] LordThresholds = { 0.8f, 0.5f, 0.25f };

        /// <summary>The Lord's automatic will: at 80/50/25% of the boss's health, Reinforce, then Trap, then Empower; a
        /// step counts only when the intervention lands. Called after each simulation step (or each frame in the
        /// world, which yields the same result - parity_cp041: 30/30 exact replays).</summary>
        public static void AutoLord(CombatSim sim, ref int used)
        {
            if (used >= 3 || sim.lordWill <= 0) return;
            var boss = sim.LiveEnemies.FirstOrDefault(e => e.isBoss);
            if (boss == null || boss.Pct >= LordThresholds[used]) return;
            if (sim.Intervene(used == 0 ? LordAction.Reinforce : used == 1 ? LordAction.Trap : LordAction.Empower)) used++;
        }

        public static Result Run(PartyExpedition ex, DungeonLayout l, bool spatial = false, int attempts = -1, float keyTimer = 0f, bool keepSims = false)
        {
            var r = new Result();
            int tries = attempts > 0 ? attempts : ex.maxAttempts;
            var sb = new System.Text.StringBuilder();
            foreach (var n in Encounters(l))
            {
                bool boss = IsBoss(n), won = false;
                string label = n.label ?? n.id;
                for (int a = 0; a < tries && !won; a++)
                {
                    var sim = ex.Begin(label, ex.Enemies(l, n), boss);
                    if (spatial)
                        sim.UseArena(ArenaGrid.Open(UnityEngine.Vector2.zero, boss ? 20f : 15f, 0.5f,
                            new[] { (new UnityEngine.Vector2(-7f, 2f), 1.4f), (new UnityEngine.Vector2(7f, 2f), 1.4f) }),
                            new UnityEngine.Vector2(0, -12), new UnityEngine.Vector2(0, 5));
                    int used = 0; bool lord = ex.plan != null && ex.plan.autoWill &&
                        (!ex.plan.reserveFinalWill || UnlocksFinale(l, n));
                    while (sim.outcome == CombatOutcome.Running)
                    {
                        sim.Step();
                        if (lord) AutoLord(sim, ref used);
                    }
                    r.time += sim.time + 20f;                                  // walking and resting between pulls
                    ex.Finish(sim, Tier(n), boss, n.kind == NodeKind.Elite);
                    won = sim.outcome == CombatOutcome.Victory;
                    if (keepSims) r.fights.Add(sim);
                    sb.Append(won ? 'W' : 'x');
                }
                sb.Append(' ');
                if (!won) { r.stoppedAt = label; break; }
                if (boss) r.bossesKilled++;
            }
            r.cleared = r.stoppedAt == null;
            r.timed = keyTimer <= 0 || r.time <= keyTimer;
            r.trail = sb.ToString().Trim();
            return r;
        }
    }
}

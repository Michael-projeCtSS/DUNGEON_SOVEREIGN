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
        public int maxAttempts = 3;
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
            foreach (var e in list)
            {
                if (elite && !e.isBoss) { e.maxHp *= 1.3f; e.armor += 0.05f; }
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
                Experience(tier * 120 + (boss ? 250 : 0));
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
                while (h.xp >= 1000) { h.xp -= 1000; h.level++; LootRules.Recompute(h); journal.Add($"{h.name} awansuje na poziom {h.level}"); }
            }
        }

        public void Rest() { foreach (var h in heroes) h.hp = h.maxHp; }

        void Roll(int tier, bool boss, bool elite, string source)
        {
            // loot tiers: trash and elites drop crypt gear, the first boss its own set, the throne boss the epic set
            int lootTier = !boss ? 0 : source.Contains("Król") ? 2 : 1;
            float gen = plan?.lootGenerosity ?? 1f;
            float baseDrops = boss ? 2f : elite ? 1f : 0.5f;
            float want = baseDrops * gen;
            int drops = (int)want + (rng.Value() < want - (int)want ? 1 : 0);
            var pool = LootCatalog.Pool(lootTier, plan?.featuredClass)
                // smart loot: items someone in the party can wear are twice as likely (personal loot tables of the GDD)
                .Select(p => (item: p.item, w: p.w * (heroes.Any(h => LootCatalog.Usable(h.profile?.spec, p.item)) ? 2f : 1f))).ToList();
            float total = pool.Sum(p => p.w);
            for (int i = 0; i < drops; i++)
            {
                // a heavier hand towards what the party can use (the table is legal for classes that visit this dungeon)
                float r = rng.Value() * total; ItemDef it = pool[pool.Count - 1].item;
                foreach (var (item, w) in pool) { r -= w; if (r <= 0) { it = item; break; } }
                var d = LootRules.Distribute(it, heroes, ref rng, source);
                loot.Add(d);
                journal.Add($"Łup: {d}");
            }
        }
    }
}

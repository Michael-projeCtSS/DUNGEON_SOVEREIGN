using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Characters;

namespace DungeonSovereign.Combat
{
    public sealed class LootDrop
    {
        public string item, slot, hero;
        public int itemLevel, previousLevel;
        public Rarity rarity;
        public bool equipped;
        public override string ToString() => $"{item} [{rarity}, poz. {itemLevel}, {slot}]" + (equipped ? $" → {hero} (było {previousLevel})" : " → do skrzyni");
    }

    /// <summary>
    /// The party between fights (CP026 vertical slice): five persistent heroes, rest after a victory, death and retry
    /// after a wipe (the party learns the boss: better reactions), loot rolls and automatic gear upgrades.
    /// Deterministic for a given seed. Independent of the view.
    /// </summary>
    public sealed class PartyExpedition
    {
        public readonly List<Combatant> heroes = new();
        public readonly List<LootDrop> loot = new();
        public readonly List<string> journal = new();
        public int fights, wipes;
        public int maxAttempts = 3;
        /// <summary>Interventions the dungeon lord may spend over the whole expedition (the player's budget).</summary>
        public int lordWill = 3;
        public ulong seed;
        readonly ArchitectCatalog cat;
        DeterministicRandom rng;

        public static readonly (HeroRole role, string name)[] DefaultParty =
        {
            (HeroRole.Tank, "Borin (Wojownik)"), (HeroRole.Healer, "Alda (Kapłanka)"), (HeroRole.Melee, "Kesh (Łotrzyk)"),
            (HeroRole.Ranged, "Sylwen (Łowczyni)"), (HeroRole.Caster, "Ilmar (Mag)"),
        };

        public PartyExpedition(ArchitectCatalog catalog, ulong seed = 26)
        {
            cat = catalog; this.seed = seed; rng = new DeterministicRandom(seed * 7919 + 1);
            foreach (var (role, name) in DefaultParty) heroes.Add(CombatSim.Hero(role, name));
        }

        public float GearScore => heroes.Count == 0 ? 0 : (float)heroes.Average(h => h.gear.Values.Average());

        /// <summary>Enemies of an encounter node, from the layout's groups and boss instances.</summary>
        public List<Combatant> Enemies(DungeonLayout l, ProgressionNode n)
        {
            var list = new List<Combatant>();
            foreach (var gid in n.groupIds)
            {
                var g = l.groups.FirstOrDefault(x => x.id == gid);
                if (g == null) continue;
                foreach (var m in g.members) { var u = cat ? cat.Unit(m.unitId) : null; if (u) list.Add(CombatSim.Unit(u, m.level)); }
            }
            foreach (var bid in n.bossIds)
            {
                var b = l.bosses.FirstOrDefault(x => x.id == bid);
                var def = b != null && cat ? cat.Boss(b.bossId) : null;
                if (def) list.Add(CombatSim.Boss(def, b.abilities));
            }
            return list;
        }

        /// <summary>A fresh fight with the persistent heroes (health carries over; cooldowns reset).</summary>
        public CombatSim Begin(string name, List<Combatant> enemies, bool lordMayIntervene = false)
        {
            var sim = new CombatSim(cat, heroes.Where(h => h.Alive), enemies, seed + (ulong)(fights * 131 + wipes * 17 + 3), lordMayIntervene ? lordWill : 0) { encounterName = name };
            fights++;
            return sim;
        }

        /// <summary>Settles a finished fight. Returns true when the party may continue (victory, or a retry is allowed).</summary>
        public bool Finish(CombatSim sim, int tier, bool boss, bool elite)
        {
            lordWill -= sim.lordWillStart - sim.lordWill;
            if (sim.outcome == CombatOutcome.Victory)
            {
                int dead = heroes.Count(h => !h.Alive);
                Rest();
                journal.Add($"{sim.encounterName}: zwycięstwo w {sim.time:0.0} s" + (dead > 0 ? $", wskrzeszono {dead}" : ""));
                Roll(tier, boss, elite);
                return true;
            }
            wipes++;
            foreach (var h in heroes) h.reaction = Math.Min(0.95f, h.reaction + 0.14f);   // the party learns the mechanics
            Rest();
            journal.Add($"{sim.encounterName}: porażka ({(sim.outcome == CombatOutcome.Timeout ? "limit czasu" : "drużyna poległa")}) – powrót do punktu odrodzenia, reakcje drużyny +14%");
            return true;
        }

        public void Rest() { foreach (var h in heroes) h.hp = h.maxHp; }

        static readonly Dictionary<string, string[]> Names = new()
        {
            ["Broń"] = new[] { "Młot krypty", "Ostrze popiołu", "Kostur szronu", "Łuk z kości", "Buława kapłańska" },
            ["Głowa"] = new[] { "Hełm strażnika", "Kaptur nekromanty", "Diadem popiołu" },
            ["Barki"] = new[] { "Naramienniki z brązu", "Kościane naramienniki" },
            ["Pierś"] = new[] { "Napierśnik grobowca", "Szata szronu", "Kolczuga strażnika" },
            ["Dłonie"] = new[] { "Rękawice z żelaza", "Rękawice runiczne" },
            ["Nogi"] = new[] { "Nagolenniki krypty", "Buty cienia" },
        };

        static readonly string[] Weapons = { "Młot krypty", "Buława kapłańska", "Sztylety popiołu", "Łuk z kości", "Kostur szronu" };

        void Roll(int tier, bool boss, bool elite)
        {
            int drops = boss ? 2 : elite ? 1 : (rng.Value() < 0.5f ? 1 : 0);
            for (int i = 0; i < drops; i++)
            {
                var slot = CombatSim.Slots[rng.Range(CombatSim.Slots.Length)];
                var rarity = boss ? (rng.Value() < 0.35f ? Rarity.Epic : Rarity.Rare) : elite ? Rarity.Rare : Rarity.Uncommon;
                int ilvl = 10 + tier * 2 + (int)rarity * 2 + rng.Range(3);
                // need before greed: the hero with the largest upgrade in that slot takes it; ties go to the least geared
                var best = heroes.OrderByDescending(h => ilvl - h.gear[slot]).ThenBy(h => h.gear.Values.Sum()).ThenBy(h => (int)h.role).First();
                var names = slot == "Broń" ? new[] { Weapons[(int)best.role] } : Names[slot];
                var d = new LootDrop { item = names[rng.Range(names.Length)], slot = slot, itemLevel = ilvl, rarity = rarity };
                int up = ilvl - best.gear[slot];
                if (up > 0)
                {
                    d.equipped = true; d.hero = best.name; d.previousLevel = best.gear[slot];
                    best.gear[slot] = ilvl;
                    best.power *= 1 + 0.012f * up; best.maxHp *= 1 + 0.01f * up; best.hp = best.maxHp;
                }
                loot.Add(d);
                journal.Add($"Łup: {d}");
            }
        }
    }
}

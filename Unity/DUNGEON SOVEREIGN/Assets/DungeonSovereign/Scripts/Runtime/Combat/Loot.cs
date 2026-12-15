using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Characters;

namespace DungeonSovereign.Combat
{
    /// <summary>An item with real effects: slot, armour or weapon type, primary stat, secondaries, item level.</summary>
    public sealed class ItemDef
    {
        public string id, name, slot, weapon, set;
        public ArmorType armor;
        public bool isWeapon;
        public PrimaryStat primary;
        public int ilvl, tier;
        public Rarity rarity;
        public readonly Dictionary<string, int> stats = new();
        public override string ToString() => $"{name} [poz. {ilvl}]";
    }

    /// <summary>
    /// CP027 loot (GDD: legal pools, class/spec eligibility, actual effects; BiS from the build's slot evaluation, not a
    /// global ranking). Items are generated deterministically per tier: armour sets for each armour type and primary stat,
    /// weapons for each weapon type. A hero can use an item only with its specialization's armour type, weapon list and
    /// primary stat; its value is the spec's stat weights over the item's stats.
    /// </summary>
    public static class LootCatalog
    {
        public static readonly string[] ArmorSlots = { "Głowa", "Barki", "Pierś", "Dłonie", "Nogi" };
        static readonly string[] Secondary = { "Kryt", "Szybkość", "Mistrzostwo" };
        static readonly (string label, int ilvl)[] Tiers = { ("Krypta", 14), ("Pan Kości", 18), ("Król Śmierci", 22) };
        static readonly Dictionary<ArmorType, string[]> SetNames = new()
        {
            [ArmorType.Plate] = new[] { "strażnika krypty", "kościanego bastionu", "wiecznej zimy" },
            [ArmorType.Mail] = new[] { "tropiciela kości", "łowcy dusz", "zmrożonego wichru" },
            [ArmorType.Leather] = new[] { "grobowego cienia", "nocnego żniwiarza", "lodowego cienia" },
            [ArmorType.Cloth] = new[] { "szronowego całunu", "nekromanty", "korony mrozu" },
        };
        static readonly Dictionary<ArmorType, string[]> Nouns = new()
        {
            [ArmorType.Plate] = new[] { "Hełm", "Naramienniki", "Napierśnik", "Rękawice", "Nagolenniki" },
            [ArmorType.Mail] = new[] { "Czepiec", "Naramienniki", "Kolczuga", "Rękawice", "Nogawice" },
            [ArmorType.Leather] = new[] { "Maska", "Naramienniki", "Kurta", "Rękawice", "Spodnie" },
            [ArmorType.Cloth] = new[] { "Kaptur", "Naramienniki", "Szata", "Rękawice", "Szarawary" },
        };
        static readonly (ArmorType a, PrimaryStat p)[] ArmorVariants =
        {
            (ArmorType.Plate, PrimaryStat.Strength), (ArmorType.Plate, PrimaryStat.Intellect), (ArmorType.Mail, PrimaryStat.Agility),
            (ArmorType.Mail, PrimaryStat.Intellect), (ArmorType.Leather, PrimaryStat.Agility), (ArmorType.Leather, PrimaryStat.Intellect),
            (ArmorType.Cloth, PrimaryStat.Intellect),
        };
        static readonly (string type, PrimaryStat p, string[] names)[] Weapons =
        {
            ("Młot 1H", PrimaryStat.Strength, new[] { "Młot krypty", "Kościany młot", "Młot wiecznej zimy" }),
            ("Miecz 1H", PrimaryStat.Strength, new[] { "Miecz strażnika", "Ostrze kościanego rycerza", "Runiczny miecz mrozu" }),
            ("Miecz 1H", PrimaryStat.Agility, new[] { "Szabla cienia", "Ostrze żniwiarza", "Lodowa szabla" }),
            ("Topór 1H", PrimaryStat.Agility, new[] { "Topór grobowca", "Topór kościanego wichru", "Topór burzy szronu" }),
            ("Buława 1H", PrimaryStat.Intellect, new[] { "Buława kapłańska", "Buława kościanej łaski", "Buława świtu w mrozie" }),
            ("Buława 1H", PrimaryStat.Strength, new[] { "Buława strażnika", "Kościana buława", "Buława wiecznej zimy" }),
            ("Miecz 2H", PrimaryStat.Strength, new[] { "Dwuręczny miecz krypty", "Kościany kat", "Ostrze Króla Śmierci" }),
            ("Topór 2H", PrimaryStat.Strength, new[] { "Topór kata", "Kościany topór wojny", "Topór lodowego tronu" }),
            ("Młot 2H", PrimaryStat.Strength, new[] { "Wielki młot krypty", "Młot kościanej góry", "Młot wiecznej burzy" }),
            ("Buława 2H", PrimaryStat.Agility, new[] { "Pałka grobowca", "Kościana maczuga", "Lodowa maczuga" }),
            ("Łuk", PrimaryStat.Agility, new[] { "Łuk z kości", "Łuk łowcy dusz", "Łuk zmrożonego wichru" }),
            ("Kusza", PrimaryStat.Agility, new[] { "Kusza strażnicy", "Kościana kusza", "Kusza mroźnej wieży" }),
            ("Sztylet", PrimaryStat.Agility, new[] { "Sztylety popiołu", "Sztylet żniwiarza", "Sztylet lodowego cienia" }),
            ("Kostur", PrimaryStat.Intellect, new[] { "Kostur szronu", "Kostur nekromanty", "Kostur korony mrozu" }),
            ("Kostur", PrimaryStat.Agility, new[] { "Kostur tropiciela", "Kostur dzikiej kości", "Kostur polarnego wilka" }),
            ("Różdżka", PrimaryStat.Intellect, new[] { "Różdżka grobowa", "Różdżka kościanej iskry", "Różdżka wiecznej zimy" }),
        };

        public static readonly List<ItemDef> Items = Build();

        static List<ItemDef> Build()
        {
            var list = new List<ItemDef>();
            for (int t = 0; t < Tiers.Length; t++)
            {
                foreach (var (a, p) in ArmorVariants)
                    for (int s = 0; s < ArmorSlots.Length; s++)
                    {
                        var it = new ItemDef
                        {
                            id = $"T{t}_{a}_{p}_{s}", slot = ArmorSlots[s], armor = a, primary = p, ilvl = Tiers[t].ilvl, tier = t, set = SetNames[a][t],
                            name = $"{Nouns[a][s]} {SetNames[a][t]}" + (a is ArmorType.Plate or ArmorType.Mail or ArmorType.Leather ? $" ({Short(p)})" : ""),
                            rarity = t == 0 ? Rarity.Uncommon : t == 1 ? Rarity.Rare : Rarity.Epic,
                        };
                        // secondaries rotate by slot so every slot has a real choice between builds
                        it.stats[Secondary[(s + t) % 3]] = 6 + 2 * t; it.stats[Secondary[(s + t + 1) % 3]] = 3 + t;
                        it.stats["Wytrzymałość"] = 5 + 2 * t + (s == 2 ? 3 : 0);
                        list.Add(it);
                    }
                for (int w = 0; w < Weapons.Length; w++)
                {
                    var (type, p, names) = Weapons[w];
                    var it = new ItemDef
                    {
                        id = $"T{t}_W{w}", slot = "Broń", isWeapon = true, weapon = type, primary = p, ilvl = Tiers[t].ilvl + 1, tier = t,
                        name = names[t], set = "", rarity = t == 0 ? Rarity.Uncommon : t == 1 ? Rarity.Rare : Rarity.Epic,
                    };
                    it.stats[Secondary[(w + t) % 3]] = 7 + 2 * t; it.stats[Secondary[(w + t + 2) % 3]] = 4 + t; it.stats["Wytrzymałość"] = 3 + t;
                    list.Add(it);
                }
            }
            return list;
        }

        static string Short(PrimaryStat p) => p == PrimaryStat.Strength ? "siła" : p == PrimaryStat.Agility ? "zręczność" : "intelekt";

        static Dictionary<string, ItemDef> index;
        static readonly object gate = new();

        public static ItemDef Item(string id)
        {
            if (id == null) return null;
            lock (gate)
            {
                index ??= Items.ToDictionary(i => i.id);
                return index.TryGetValue(id, out var it) ? it : null;
            }
        }

        /// <summary>CP028: the same item dropped on a harder difficulty – higher item level, stats scaled with it, own id
        /// (id + "@h" / "@m" / "@k5"…). BiS targets refer to the base id (the build wants this item; the version is better).</summary>
        public static ItemDef Upgraded(ItemDef b, int bonus, string tag)
        {
            if (b == null || bonus <= 0) return b;
            string id = $"{BaseId(b.id)}@{tag}";
            lock (gate)
            {
                index ??= Items.ToDictionary(i => i.id);
                if (index.TryGetValue(id, out var have)) return have;
                var it = new ItemDef { id = id, name = b.name, slot = b.slot, weapon = b.weapon, set = b.set, armor = b.armor, isWeapon = b.isWeapon, primary = b.primary,
                                       ilvl = b.ilvl + bonus, tier = b.tier, rarity = bonus >= 8 ? Rarity.Epic : b.rarity };
                float k = 1f + bonus / (float)Math.Max(1, b.ilvl);
                foreach (var kv in b.stats) it.stats[kv.Key] = (int)Math.Round(kv.Value * k);
                index[id] = it;
                return it;
            }
        }

        public static string BaseId(string id) { int a = id?.IndexOf('@') ?? -1; return a < 0 ? id : id.Substring(0, a); }

        public static bool Usable(SpecDef s, ItemDef i)
        {
            if (s == null || i == null || i.primary != s.primary) return false;
            return i.isWeapon ? s.weapons.Contains(i.weapon) : i.armor == s.armor;
        }

        /// <summary>The item's value for a build: item level through the primary stat plus weighted secondaries.</summary>
        public static float Score(SpecDef s, ItemDef i)
        {
            if (!Usable(s, i)) return -1f;
            float v = i.ilvl * 2f * s.weights["Główna"];
            foreach (var kv in i.stats) if (s.weights.TryGetValue(kv.Key, out var w)) v += kv.Value * w;
            return v;
        }

        /// <summary>Starter gear value of an empty slot (item level 10, no secondaries).</summary>
        public static float StarterScore(SpecDef s) => 10 * 2f * s.weights["Główna"];

        public static float Equipped(HeroProfile p, string slot) => p.equipped.TryGetValue(slot, out var id) && Item(id) is { } it ? Score(p.spec, it) : StarterScore(p.spec);

        /// <summary>BiS per slot: the best item this build can use among the items the dungeon can drop (maxTier).</summary>
        public static void DeriveBis(HeroProfile p, int maxTier = 2)
        {
            p.bis.Clear();
            foreach (var slot in ArmorSlots.Append("Broń"))
            {
                var best = Items.Where(i => i.slot == slot && i.tier <= maxTier && Usable(p.spec, i)).OrderByDescending(i => Score(p.spec, i)).ThenBy(i => i.id, StringComparer.Ordinal).FirstOrDefault();
                if (best != null) p.bis[slot] = best.id;
            }
        }

        /// <summary>Items of a tier, weighted for a loot table (featured classes get triple weight).</summary>
        public static List<(ItemDef item, float w)> Pool(int tier, string featuredClass)
        {
            var specs = featuredClass == null ? null : HeroClasses.Specs.Where(s => s.classId == featuredClass).ToList();
            return Items.Where(i => i.tier == tier).Select(i => (i, specs != null && specs.Any(s => Usable(s, i)) ? 3f : 1f)).ToList();
        }
    }

    public sealed class LootDrop
    {
        public string item, itemId, slot, hero, source;
        public int itemLevel, previousLevel;
        public Rarity rarity;
        public bool equipped, bis;
        public string rolls;
        public override string ToString() => $"{item} [{rarity}, poz. {itemLevel}, {slot}]" + (equipped ? $" → {hero}{(bis ? " (BiS)" : "")} (było {previousLevel})" : " → skrzynia gildii (nikt nie potrzebuje)");
    }

    /// <summary>Need before greed among heroes who can use the item: BiS first, then the largest upgrade scaled by greed.</summary>
    public static class LootRules
    {
        public static LootDrop Distribute(ItemDef it, IList<Combatant> heroes, ref DeterministicRandom rng, string source)
        {
            var d = new LootDrop { item = it.name, itemId = it.id, slot = it.slot, itemLevel = it.ilvl, rarity = it.rarity, source = source };
            var bids = new List<(Combatant h, bool bis, float up, float roll)>();
            foreach (var h in heroes)
            {
                var p = h.profile; if (p == null) continue;
                float up = LootCatalog.Score(p.spec, it) - LootCatalog.Equipped(p, it.slot);
                if (up <= 0) continue;
                bool bis = p.bis.TryGetValue(it.slot, out var b) && b == LootCatalog.BaseId(it.id);
                bids.Add((h, bis, up, rng.Value()));
            }
            d.rolls = string.Join(", ", bids.Select(b => $"{b.h.name.Split(' ')[0]} {(b.bis ? "BiS " : "")}+{b.up:0}"));
            if (bids.Count == 0) return d;
            var win = bids.OrderByDescending(b => b.bis).ThenByDescending(b => b.up * (0.7f + 0.6f * b.h.profile.greed) + b.roll * 4f).First();
            d.equipped = true; d.hero = win.h.name; d.bis = win.bis; d.previousLevel = win.h.gear.TryGetValue(it.slot, out var pl) ? pl : 10;
            Equip(win.h, it);
            return d;
        }

        /// <summary>Equips between fights and recomputes the hero's stats from all equipped items.</summary>
        public static void Equip(Combatant h, ItemDef it)
        {
            var p = h.profile;
            p.equipped[it.slot] = it.id;
            h.gear[it.slot] = it.ilvl;
            Recompute(h);
        }

        public static void Recompute(Combatant h)
        {
            var p = h.profile; if (p == null) return;
            float lvl = 0, sec = 0, sta = 0;
            foreach (var slot in CombatSim.Slots)
            {
                lvl += Math.Max(0, (h.gear.TryGetValue(slot, out var g) ? g : 10) - 10);
                if (p.equipped.TryGetValue(slot, out var id) && LootCatalog.Item(id) is { } it)
                    foreach (var kv in it.stats)
                        if (kv.Key == "Wytrzymałość") sta += kv.Value; else if (p.spec.weights.TryGetValue(kv.Key, out var w)) sec += kv.Value * w;
            }
            float levelK = 1 + 0.04f * (h.level - 10);
            float ratio = h.maxHp > 0 ? h.hp / h.maxHp : 1f;
            h.power = p.basePower * levelK * (1 + 0.012f * lvl + 0.004f * sec);
            h.maxHp = p.baseHp * levelK * (1 + 0.01f * lvl + 0.003f * sta);
            h.hp = h.maxHp * ratio;
        }
    }
}

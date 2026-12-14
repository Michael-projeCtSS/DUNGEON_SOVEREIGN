using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonSovereign.Combat
{
    public enum Difficulty { Normal, Heroic, Mythic }

    /// <summary>
    /// CP027: the player's decisions as the Dungeon Lord before an expedition (and the budget for decisions during it).
    /// Spends the lord's souls on defenders, elite upgrades, armed traps, boss mechanics and the loot that lures heroes.
    /// The lord does not win by killing every party: reputation grows with fair, challenging runs that pay out loot,
    /// souls come from heroes who fall, and every choice costs resources.
    /// </summary>
    public sealed class LordPlan
    {
        public string id = "balanced", name = "Zrównoważony";
        public int souls = 120;
        /// <summary>In-fight interventions over the whole expedition (bosses only).</summary>
        public int will = 3;
        /// <summary>Drops per kill: 0.5 stingy, 1 normal, 1.5 generous.</summary>
        public float lootGenerosity = 1f;
        /// <summary>A class the loot tables favour (triple weight for its usable items): attracts that class's heroes.</summary>
        public string featuredClass;
        public Difficulty difficulty = Difficulty.Normal;
        /// <summary>Encounter label → extra skeleton warriors.</summary>
        public readonly Dictionary<string, int> extraUnits = new();
        /// <summary>Encounter labels whose defenders are upgraded (+2 levels, +30% health).</summary>
        public readonly HashSet<string> eliteGroups = new();
        /// <summary>Encounter labels with an armed rune trap that fires early in the fight.</summary>
        public readonly HashSet<string> armedTraps = new();
        /// <summary>Boss id → chosen abilities (the mechanic kit).</summary>
        public readonly Dictionary<string, List<string>> bossKits = new();
        /// <summary>In-fight policy: spend will automatically at boss health thresholds; false = only manual decisions.</summary>
        public bool autoWill = true;

        public int Cost => extraUnits.Values.Sum() * 8 + eliteGroups.Count * 12 + armedTraps.Count * 10 + (featuredClass != null ? 15 : 0)
                         + (int)Math.Round(Math.Max(0f, lootGenerosity - 1f) * 40f) + will * 6 + (int)difficulty * 20;

        public (float hp, float power) DifficultyScale => difficulty switch
        {
            Difficulty.Heroic => (1.35f, 1.2f),
            Difficulty.Mythic => (1.8f, 1.45f),
            _ => (1f, 1f),
        };

        public static readonly string[] Presets = { "balanced", "passive", "traps", "bosses", "generous" };

        public static LordPlan Preset(string id)
        {
            var p = new LordPlan { id = id };
            switch (id)
            {
                case "passive":
                    p.name = "Bierny (bez decyzji)"; p.will = 0; p.lootGenerosity = 0.75f; break;
                case "traps":
                    p.name = "Pułapki i posiłki"; p.will = 3;
                    p.armedTraps.Add("Straż Wielkiej Hali"); p.armedTraps.Add("Pan Kości"); p.armedTraps.Add("Król Śmierci");
                    p.extraUnits["Straż Wielkiej Hali"] = 1; p.extraUnits["Krąg nekromanty"] = 1; break;
                case "bosses":
                    p.name = "Silni bossowie"; p.will = 4; p.eliteGroups.Add("Krąg nekromanty");
                    p.bossKits["bone_lord"] = new() { "bone_cone", "curse_frailty", "shadow_volley", "death_nova", "raise_fallen" }; break;
                case "generous":
                    p.name = "Hojny łup (przyciąga bohaterów)"; p.will = 2; p.lootGenerosity = 1.5f; p.featuredClass = "mage"; break;
                default:
                    p.name = "Zrównoważony"; p.will = 3; p.armedTraps.Add("Pan Kości"); break;
            }
            return p;
        }
    }

    /// <summary>What an expedition meant for the lord (independent of the view).</summary>
    public sealed class LordReport
    {
        public string plan;
        public bool cleared;
        public int wipes, heroDeaths, upgrades, bisDrops, cost, soulsGained, reputation, fights;
        public float time;
        public int Score => reputation * 3 + soulsGained - cost;

        public static LordReport From(PartyExpedition ex, bool cleared, float time)
        {
            var r = new LordReport
            {
                plan = ex.plan?.name, cleared = cleared, wipes = ex.wipes, heroDeaths = ex.heroDeaths, fights = ex.fights, time = time,
                upgrades = ex.loot.Count(d => d.equipped), bisDrops = ex.loot.Count(d => d.bis), cost = ex.plan?.Cost ?? 0,
            };
            r.soulsGained = r.heroDeaths * 6 + r.wipes * 12;
            // reputation: a fair challenge that pays out; trivial runs and hopeless dungeons both lose interest
            int rep = cleared ? (r.wipes is >= 1 and <= 3 ? 10 : r.wipes == 0 ? 5 : 2) : -8;
            rep += Math.Min(10, r.upgrades * 2) + r.bisDrops * 2;
            if (ex.plan != null && ex.plan.lootGenerosity < 0.9f) rep -= 3;
            r.reputation = rep;
            return r;
        }

        public override string ToString() =>
            $"{plan}: {(cleared ? "ukończono" : "porażka")}, porażki {wipes}, polegli bohaterowie {heroDeaths}, ulepszenia {upgrades} (BiS {bisDrops}), " +
            $"dusze +{soulsGained}, koszt {cost}, reputacja {reputation:+0;-0}, ocena {Score}";
    }
}

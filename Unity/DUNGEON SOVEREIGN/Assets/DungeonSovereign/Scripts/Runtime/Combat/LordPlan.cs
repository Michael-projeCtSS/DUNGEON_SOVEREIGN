using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonSovereign.Combat
{
    public enum Difficulty { Normal, Heroic, Mythic }

    /// <summary>
    /// CP028 (D-010 HYBRID): what a difficulty means. Not only health: harder profiles shorten boss telegraphs (slow or
    /// unprepared heroes fail them), speed up ability cooldowns and the soft enrage, and pay better loot (item level).
    /// Mythic+ is an overlay on Mythic: key level scales stats, a timer limits the run, rotating modifiers change the fight.
    /// The recommended gear level is what the heroes use to judge whether to try it – the outcome still comes from the sim.
    /// </summary>
    public readonly struct DifficultyRules
    {
        public readonly float hp, power, tempo, cast, enrage;
        public readonly int recommendedIlvl, lootBonus, prestige;
        public readonly string tag;
        public DifficultyRules(float hp, float power, float tempo, float cast, float enrage, int rec, int loot, int prestige, string tag)
        { this.hp = hp; this.power = power; this.tempo = tempo; this.cast = cast; this.enrage = enrage; recommendedIlvl = rec; lootBonus = loot; this.prestige = prestige; this.tag = tag; }

        public static DifficultyRules Of(Difficulty d, int key = 0, string affix = null)
        {
            var p = d switch
            {
                Difficulty.Heroic => new DifficultyRules(1.36f, CombatTuning.heroicPower, 0.92f, 0.92f, 145f, 15, 4, 2, "h"),
                Difficulty.Mythic => new DifficultyRules(1.62f, CombatTuning.mythicPower, 0.86f, 0.85f, 140f, 20, 8, 4, "m"),
                _ => new DifficultyRules(1f, 1f, 1f, CombatTuning.normalCast, 150f, 10, 0, 1, null),
            };
            if (d != Difficulty.Mythic || key <= 0) return p;
            // Mythic+: +8% health and CombatTuning.keyPower (CP031: 8%) power per key level, loot +1 item level per level (capped), prestige grows
            float hp = p.hp * (1 + 0.08f * key), pw = p.power * (1 + CombatTuning.keyPower * key), en = p.enrage, tempo = p.tempo;
            if (affix == "tyrania") { hp *= 1.1f; pw *= 1.08f; }
            if (affix == "pospiech") { en -= 15f; tempo *= 0.9f; }
            return new DifficultyRules(hp, pw, tempo, p.cast, en, p.recommendedIlvl + 2 * key, p.lootBonus + Math.Min(key, 10), p.prestige + key, $"k{key}");
        }

        /// <summary>Weekly rotating Mythic+ modifiers (original names): fortified defenders, a tyrant boss, haste.</summary>
        public static readonly string[] Affixes = { "ufortyfikowani", "tyrania", "pospiech" };
        public static string AffixName(string a) => a switch { "ufortyfikowani" => "Ufortyfikowani obrońcy", "tyrania" => "Tyrania Władcy", "pospiech" => "Pośpiech nieumarłych", _ => "brak" };
    }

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
        /// <summary>Mythic+ key level (0 = plain Mythic) and the week's modifier.</summary>
        public int keyLevel;
        public string affix;
        public DifficultyRules Profile => DifficultyRules.Of(difficulty, keyLevel, affix);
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
        public bool reserveFinalWill;

        public int Cost => extraUnits.Values.Sum() * 8 + eliteGroups.Count * 12 + armedTraps.Count * 10 + (featuredClass != null ? 15 : 0)
                         + (int)Math.Round(Math.Max(0f, lootGenerosity - 1f) * 40f) + will * 6 + (int)difficulty * 20;

        public (float hp, float power) DifficultyScale { get { var p = Profile; return (p.hp, p.power); } }

        /// <summary>CP028 economy: one-off setup in souls (Cost) and daily upkeep of what the plan adds on top of the
        /// layout's own defenders (extra skeletons, elite upgrades, armed traps, boss kits beyond the default, loot budget).</summary>
        public int Upkeep => extraUnits.Values.Sum() * 2 + eliteGroups.Count * 3 + armedTraps.Count * 2 + bossKits.Values.Sum(k => Math.Max(0, k.Count - 4)) * 2
                           + (featuredClass != null ? 2 : 0) + (int)difficulty * 3;

        public static readonly string[] Presets = { "balanced", "passive", "traps", "bosses", "generous", "killer" };

        public LordPlan Clone()
        {
            var p = new LordPlan { id = id, name = name, souls = souls, will = will, lootGenerosity = lootGenerosity, featuredClass = featuredClass,
                                   difficulty = difficulty, keyLevel = keyLevel, affix = affix, autoWill = autoWill, reserveFinalWill = reserveFinalWill };
            foreach (var kv in extraUnits) p.extraUnits[kv.Key] = kv.Value;
            p.eliteGroups.UnionWith(eliteGroups); p.armedTraps.UnionWith(armedTraps);
            foreach (var kv in bossKits) p.bossKits[kv.Key] = new List<string>(kv.Value);
            return p;
        }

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
                case "killer":
                    // CP028: everything to kill heroes, nothing to reward them – the economy must not favour it
                    p.name = "Rzeźnik (zabić wszystkich)"; p.will = 5; p.lootGenerosity = 0.5f;
                    p.armedTraps.Add("Straż Wielkiej Hali"); p.armedTraps.Add("Pan Kości"); p.armedTraps.Add("Król Śmierci");
                    p.eliteGroups.Add("Straż Wielkiej Hali"); p.eliteGroups.Add("Krąg nekromanty");
                    p.extraUnits["Straż Wielkiej Hali"] = 2; p.extraUnits["Krąg nekromanty"] = 2;
                    p.bossKits["bone_lord"] = new() { "bone_cone", "curse_frailty", "shadow_volley", "death_nova", "raise_fallen" }; break;
                default:
                    p.name = "Zrównoważony"; p.will = 3; p.armedTraps.Add("Pan Kości"); break;
            }
            return p;
        }
    }

    /// <summary>
    /// What an expedition meant for the lord (independent of the view). CP028 economy: the lord's income is the essence
    /// of heroes who spend fights in the dungeon (so attracting visitors pays), plus the souls of the fallen; every item
    /// the heroes take was minted from the lord's souls. Reputation rewards a fair challenge that pays out and punishes
    /// both trivial runs and slaughter – so neither passivity nor killing everyone is the best plan.
    /// </summary>
    public sealed class LordReport
    {
        public string plan;
        public bool cleared;
        public int wipes, heroDeaths, upgrades, bisDrops, cost, soulsGained, reputation, fights, essence, lootSouls, bossesKilled;
        public float time;
        public int Net => soulsGained - cost;
        public int Score => reputation * 3 + Net;

        public static LordReport From(PartyExpedition ex, bool cleared, float time, int bossesKilled = -1, int bossCount = 2)
        {
            var r = new LordReport
            {
                plan = ex.plan?.name, cleared = cleared, wipes = ex.wipes, heroDeaths = ex.heroDeaths, fights = ex.fights, time = time,
                upgrades = ex.loot.Count(d => d.equipped), bisDrops = ex.loot.Count(d => d.bis), cost = ex.plan?.Cost ?? 0, lootSouls = ex.lootSouls,
                bossesKilled = bossesKilled < 0 ? (cleared ? bossCount : 0) : bossesKilled,
            };
            r.essence = ex.heroes.Count * ex.fights * 2;
            r.soulsGained = r.essence + r.heroDeaths * 3 + r.wipes * 4 - r.lootSouls;
            r.reputation = Reputation(r, ex.plan, bossCount);
            return r;
        }

        public static int Reputation(LordReport r, LordPlan plan, int bossCount)
        {
            int rep;
            if (r.cleared) rep = r.wipes is >= 1 and <= 3 ? 6 : r.wipes == 0 ? 2 : 1;          // a won fight that was earned
            else rep = r.bossesKilled >= bossCount - 1 ? -1 : -4;                              // so close / hopeless
            rep += Math.Min(4, r.upgrades) + r.bisDrops;
            if (plan != null && plan.lootGenerosity < 0.9f) rep -= 2;                          // known to be stingy
            if (r.heroDeaths > 12) rep -= 3;                                                    // a slaughterhouse scares parties away
            rep += plan?.Profile.prestige - 1 ?? 0;                                             // harder profiles earn prestige
            return rep;
        }

        public override string ToString() =>
            $"{plan}: {(cleared ? "ukończono" : "porażka")}, porażki {wipes}, polegli bohaterowie {heroDeaths}, ulepszenia {upgrades} (BiS {bisDrops}), " +
            $"esencja +{essence}, łup −{lootSouls}, dusze netto {soulsGained:+0;-0}, koszt {cost}, reputacja {reputation:+0;-0}, ocena {Score}";
    }
}

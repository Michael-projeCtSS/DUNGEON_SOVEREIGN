using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonSovereign.Combat
{
    public enum ArmorType { Cloth, Leather, Mail, Plate }
    public enum PrimaryStat { Strength, Agility, Intellect }
    public enum ResourceKind { Rage, Mana, Energy, Focus }

    /// <summary>
    /// CP027: one specialization of a base class (GDD U09: nine classes, 2–4 specializations each, original names).
    /// The combat AI plays the role archetype (tank, healer, melee, ranged, caster); the specialization decides the
    /// resource, armour and weapons it may wear, its stat priorities (what counts as an upgrade and as BiS), its
    /// ability names and its talent rows. Data only, independent of the view.
    /// </summary>
    public sealed class SpecDef
    {
        public string id, classId, className, name;
        public HeroRole role;
        public ResourceKind resource;
        public ArmorType armor;
        public PrimaryStat primary;
        public string[] weapons;
        /// <summary>Stat weights: primary stat 1.0 by default, then secondaries (Kryt, Szybkość, Mistrzostwo, Wytrzymałość).</summary>
        public Dictionary<string, float> weights;
        public string signature, aoe, interrupt, defensive;
        /// <summary>Talent rows: the hero picks one option per row (deterministic by personality).</summary>
        public string[][] talents;
    }

    public static class HeroClasses
    {
        static Dictionary<string, float> W(float crit, float haste, float mastery, float stamina = 0.25f) =>
            new() { ["Główna"] = 1f, ["Kryt"] = crit, ["Szybkość"] = haste, ["Mistrzostwo"] = mastery, ["Wytrzymałość"] = stamina };

        static SpecDef S(string cls, string clsName, string id, string name, HeroRole role, ResourceKind res, ArmorType armor, PrimaryStat prim,
                         string[] weapons, Dictionary<string, float> w, string sig, string aoe, string intr, string def, params string[][] talents) =>
            new() { id = id, classId = cls, className = clsName, name = name, role = role, resource = res, armor = armor, primary = prim, weapons = weapons, weights = w,
                    signature = sig, aoe = aoe, interrupt = intr, defensive = def, talents = talents };

        static string[] T(params string[] o) => o;

        public static readonly SpecDef[] Specs =
        {
            S("warrior", "Wojownik", "warrior_bulwark", "Bastion", HeroRole.Tank, ResourceKind.Rage, ArmorType.Plate, PrimaryStat.Strength,
              new[] { "Młot 1H", "Miecz 1H", "Topór 1H", "Tarcza" }, W(0.35f, 0.5f, 0.7f, 0.9f), "Uderzenie tarczą", "Grzmot młota", "Rzut tarczą", "Mur tarcz",
              T("Twarda skóra", "Odwet", "Szarża"), T("Niezłomność", "Ostatni bastion"), T("Grzmiący gniew", "Ściana stali")),
            S("warrior", "Wojownik", "warrior_fury", "Gniew", HeroRole.Melee, ResourceKind.Rage, ArmorType.Plate, PrimaryStat.Strength,
              new[] { "Miecz 2H", "Topór 2H", "Młot 2H" }, W(0.6f, 0.7f, 0.5f), "Krwawe cięcie", "Wir ostrzy", "Kopnięcie", "Okrzyk przetrwania",
              T("Furia bitewna", "Rzeźnik"), T("Niezłomność", "Szarża"), T("Rzeź", "Gniew tytana")),
            S("paladin", "Paladyn", "paladin_aegis", "Egida", HeroRole.Tank, ResourceKind.Mana, ArmorType.Plate, PrimaryStat.Strength,
              new[] { "Miecz 1H", "Buława 1H", "Tarcza" }, W(0.3f, 0.6f, 0.6f, 0.9f), "Tarcza świtu", "Krąg konsekracji", "Rzut tarczą", "Ślub obrońcy",
              T("Uświęcona ziemia", "Żelazna wiara"), T("Ręka ochrony", "Błogosławieństwo"), T("Ostatnie słowo", "Promień świtu")),
            S("paladin", "Paladyn", "paladin_grace", "Łaska", HeroRole.Healer, ResourceKind.Mana, ArmorType.Plate, PrimaryStat.Intellect,
              new[] { "Buława 1H", "Tarcza" }, W(0.6f, 0.5f, 0.5f), "Światło łaski", "Fala jutrzenki", "Młot sprawiedliwości", "Boska osłona",
              T("Promienna dłoń", "Nieskończona wiara"), T("Ręka ochrony", "Błogosławieństwo"), T("Świt", "Aura pokoju")),
            S("paladin", "Paladyn", "paladin_verdict", "Wyrok", HeroRole.Melee, ResourceKind.Mana, ArmorType.Plate, PrimaryStat.Strength,
              new[] { "Miecz 2H", "Młot 2H" }, W(0.5f, 0.6f, 0.7f), "Wyrok", "Boska burza", "Młot sprawiedliwości", "Boska osłona",
              T("Gorliwość", "Sąd"), T("Ręka ochrony", "Szybkość"), T("Krucjata", "Ostateczny wyrok")),
            S("hunter", "Łowca", "hunter_marksman", "Strzelec", HeroRole.Ranged, ResourceKind.Focus, ArmorType.Mail, PrimaryStat.Agility,
              new[] { "Łuk", "Kusza" }, W(0.7f, 0.5f, 0.6f), "Celny strzał", "Salwa", "Strzała uciszenia", "Unik",
              T("Oko sokoła", "Bystry wzrok"), T("Odskok", "Pułapka lodu"), T("Seria", "Strzał w serce")),
            S("hunter", "Łowca", "hunter_packmaster", "Władca sfory", HeroRole.Ranged, ResourceKind.Focus, ArmorType.Mail, PrimaryStat.Agility,
              new[] { "Łuk", "Kusza" }, W(0.5f, 0.7f, 0.6f), "Rozkaz sfory", "Salwa", "Strzała uciszenia", "Unik",
              T("Dzika sfora", "Więź bestii"), T("Odskok", "Pułapka lodu"), T("Gniew dziczy", "Alfa")),
            S("rogue", "Łotrzyk", "rogue_venom", "Jad", HeroRole.Melee, ResourceKind.Energy, ArmorType.Leather, PrimaryStat.Agility,
              new[] { "Sztylet" }, W(0.6f, 0.5f, 0.7f), "Cios w plecy", "Wachlarz ostrzy", "Kopnięcie", "Płaszcz cieni",
              T("Zabójcza trucizna", "Słabość"), T("Unik cienia", "Zniknięcie"), T("Egzekucja", "Wendeta")),
            S("rogue", "Łotrzyk", "rogue_duelist", "Pojedynkowicz", HeroRole.Melee, ResourceKind.Energy, ArmorType.Leather, PrimaryStat.Agility,
              new[] { "Miecz 1H", "Sztylet" }, W(0.5f, 0.7f, 0.5f), "Cios w plecy", "Wir ostrzy", "Kopnięcie", "Riposta",
              T("Szybkie ostrza", "Fortel"), T("Unik cienia", "Sprint"), T("Kość losu", "Taniec ostrzy")),
            S("priest", "Kapłan", "priest_devotion", "Oddanie", HeroRole.Healer, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Buława 1H", "Kostur", "Różdżka" }, W(0.5f, 0.6f, 0.6f), "Leczenie", "Modlitwa uzdrowienia", "Okrzyk przerażenia", "Opiekuńczy duch",
              T("Odnowa", "Skupienie"), T("Anielskie pióro", "Lewitacja"), T("Boski hymn", "Krąg światła")),
            S("priest", "Kapłan", "priest_shade", "Cień", HeroRole.Caster, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Kostur", "Różdżka" }, W(0.5f, 0.8f, 0.5f), "Włócznia umysłu", "Fala ciemności", "Wyciszenie", "Rozproszenie",
              T("Pustka", "Szaleństwo"), T("Anielskie pióro", "Lewitacja"), T("Mroczna ascensja", "Kult")),
            S("shaman", "Szaman", "shaman_tide", "Przypływ", HeroRole.Healer, ResourceKind.Mana, ArmorType.Mail, PrimaryStat.Intellect,
              new[] { "Buława 1H", "Tarcza", "Kostur" }, W(0.7f, 0.5f, 0.5f), "Fala uzdrowienia", "Łańcuch uzdrowienia", "Uderzenie wiatru", "Totem duchowej więzi",
              T("Fale przypływu", "Ziemska tarcza"), T("Totem wichru", "Kroki wiatru"), T("Wodospad", "Przodkowie")),
            S("shaman", "Szaman", "shaman_storm", "Burza", HeroRole.Caster, ResourceKind.Mana, ArmorType.Mail, PrimaryStat.Intellect,
              new[] { "Buława 1H", "Tarcza", "Kostur" }, W(0.5f, 0.6f, 0.7f), "Piorun", "Łańcuch piorunów", "Uderzenie wiatru", "Astralna zmiana",
              T("Echo żywiołów", "Burzowy klucz"), T("Totem wichru", "Kroki wiatru"), T("Pan żywiołów", "Wezwanie burzy")),
            S("shaman", "Szaman", "shaman_spirit", "Duch wichru", HeroRole.Melee, ResourceKind.Mana, ArmorType.Mail, PrimaryStat.Agility,
              new[] { "Topór 1H", "Buława 1H" }, W(0.5f, 0.6f, 0.7f), "Burzowe uderzenie", "Kręgi błyskawic", "Uderzenie wiatru", "Astralna zmiana",
              T("Wilki ducha", "Lawa"), T("Totem wichru", "Kroki wiatru"), T("Ascensja", "Grzmiąca pięść")),
            S("mage", "Mag", "mage_frost", "Mróz", HeroRole.Caster, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Kostur", "Różdżka" }, W(0.6f, 0.6f, 0.5f), "Lodowy pocisk", "Zamieć", "Kontrzaklęcie", "Lodowy blok",
              T("Lodowe żyły", "Odłamki"), T("Mrugnięcie", "Lodowa nova"), T("Kometa", "Zimowe serce")),
            S("mage", "Mag", "mage_fire", "Ogień", HeroRole.Caster, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Kostur", "Różdżka" }, W(0.8f, 0.5f, 0.5f), "Kula ognia", "Płonąca ziemia", "Kontrzaklęcie", "Lodowy blok",
              T("Zapłon", "Feniks"), T("Mrugnięcie", "Smocze tchnienie"), T("Spalenie", "Meteor")),
            S("mage", "Mag", "mage_arcane", "Arkana", HeroRole.Caster, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Kostur", "Różdżka" }, W(0.5f, 0.5f, 0.8f), "Arkanowy wybuch", "Arkanowa eksplozja", "Kontrzaklęcie", "Lodowy blok",
              T("Ładunki", "Echo"), T("Mrugnięcie", "Spowolnienie"), T("Przemiana mocy", "Wir arkanów")),
            S("warlock", "Czarnoksiężnik", "warlock_affliction", "Udręka", HeroRole.Caster, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Kostur", "Różdżka" }, W(0.4f, 0.7f, 0.7f), "Pętla cierpienia", "Nasienie zepsucia", "Zaklęcie strachu", "Pakt krwi",
              T("Plaga", "Wysysanie"), T("Krąg demonów", "Teleport"), T("Żniwo dusz", "Zaraza")),
            S("warlock", "Czarnoksiężnik", "warlock_ruin", "Ruina", HeroRole.Caster, ResourceKind.Mana, ArmorType.Cloth, PrimaryStat.Intellect,
              new[] { "Kostur", "Różdżka" }, W(0.7f, 0.5f, 0.6f), "Pocisk chaosu", "Deszcz ognia", "Zaklęcie strachu", "Pakt krwi",
              T("Spopielenie", "Odłamy"), T("Krąg demonów", "Teleport"), T("Kataklizm", "Pożoga")),
            S("druid", "Druid", "druid_ironbark", "Żelazna kora", HeroRole.Tank, ResourceKind.Rage, ArmorType.Leather, PrimaryStat.Agility,
              new[] { "Kostur", "Buława 2H" }, W(0.3f, 0.6f, 0.7f, 0.9f), "Szarpnięcie", "Grzmotnięcie", "Ryk przerażenia", "Kora",
              T("Gruba skóra", "Gniew natury"), T("Szybkość geparda", "Korzenie"), T("Pradawny strażnik", "Instynkt")),
            S("druid", "Druid", "druid_bloom", "Rozkwit", HeroRole.Healer, ResourceKind.Mana, ArmorType.Leather, PrimaryStat.Intellect,
              new[] { "Kostur", "Buława 1H" }, W(0.4f, 0.7f, 0.6f), "Odrost", "Dziki wzrost", "Wir", "Kora",
              T("Kwitnienie", "Drzewo życia"), T("Szybkość geparda", "Korzenie"), T("Spokój", "Gaj")),
            S("druid", "Druid", "druid_claw", "Pazur", HeroRole.Melee, ResourceKind.Energy, ArmorType.Leather, PrimaryStat.Agility,
              new[] { "Kostur", "Buława 2H" }, W(0.6f, 0.5f, 0.7f), "Rozdarcie", "Szarpiący wir", "Ryk przerażenia", "Instynkt",
              T("Krwawe pazury", "Drapieżnik"), T("Szybkość geparda", "Korzenie"), T("Dziki szał", "Wściekłość")),
            S("druid", "Druid", "druid_moon", "Księżyc", HeroRole.Caster, ResourceKind.Mana, ArmorType.Leather, PrimaryStat.Intellect,
              new[] { "Kostur", "Buława 1H" }, W(0.6f, 0.6f, 0.5f), "Gniew gwiazd", "Deszcz gwiazd", "Wir", "Kora",
              T("Zaćmienie", "Gwiezdny pył"), T("Szybkość geparda", "Korzenie"), T("Pełnia", "Konwergencja")),
        };

        public static SpecDef Spec(string id) => Specs.FirstOrDefault(s => s.id == id);
        public static IEnumerable<string> Classes => Specs.Select(s => s.classId).Distinct();
        public static IEnumerable<SpecDef> ForRole(HeroRole r) => Specs.Where(s => s.role == r);

        /// <summary>Base archetype numbers adjusted by the specialization (casters of a class differ in reach and burst).</summary>
        public static void Apply(Combatant c, SpecDef s)
        {
            c.role = s.role;
            c.maxMana = 100; c.mana = s.resource == ResourceKind.Rage ? 0 : 100;
            if (s.armor == ArmorType.Plate) c.armor += 0.05f;
            if (s.armor == ArmorType.Cloth) c.armor -= 0.03f;
            if (s.role == HeroRole.Caster && s.id is "mage_fire" or "warlock_ruin") { c.power *= 1.08f; c.attackInterval *= 1.05f; }
            if (s.role == HeroRole.Caster && s.id is "warlock_affliction" or "priest_shade") { c.power *= 0.95f; c.attackInterval *= 0.9f; }
        }
    }

    /// <summary>A persistent simulated player: identity, build, goals and relations (GDD: MODULAR_HERO).</summary>
    public sealed class HeroProfile
    {
        public string id, name, race, faction, guild, motivation;
        public SpecDef spec;
        public string[] talents;
        /// <summary>slot → item id the hero aims for (derived from its spec weights over the known loot).</summary>
        public readonly Dictionary<string, string> bis = new();
        /// <summary>slot → equipped item id (null = starter gear).</summary>
        public readonly Dictionary<string, string> equipped = new();
        public readonly List<string> friends = new();
        /// <summary>0 = shares loot freely, 1 = rolls need on everything it can use.</summary>
        public float greed = 0.4f;
        /// <summary>0..1 willingness to retry a hard boss.</summary>
        public float patience = 0.6f, risk = 0.5f;
        public int expeditions, wipes, kills;
        /// <summary>Stats without gear and level (gear and level are recomputed on top: LootRules.Recompute).</summary>
        public float basePower, baseHp;
        public string ClassName => spec?.className;
        public override string ToString() => $"{name} ({race}, {spec?.className} – {spec?.name})";

        public void PickTalents(ulong seed)
        {
            var r = new DungeonSovereign.Characters.DeterministicRandom(seed);
            talents = spec.talents.Select(row => row[r.Range(row.Length)]).ToArray();
        }
    }
}

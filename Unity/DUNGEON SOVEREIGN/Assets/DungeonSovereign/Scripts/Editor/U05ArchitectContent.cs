using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using UnityEditor;
using UnityEngine;
using static DungeonSovereign.Architect.EffectKind;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U05 · builds the Architect catalogue: representative room templates, crypt specializations, the brief's synergy
    /// examples, units, boss abilities, bosses, placeables, culture families and a loot table. All definitions are
    /// sub-assets of one catalogue asset (stable GUID, edited in the Inspector). Values are working balance numbers.
    /// </summary>
    public static class U05ArchitectContent
    {
        public const string CatalogPath = "Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset";
        const string Env = "Environment/Crypt/PF_U04_";

        public static ArchitectCatalog Load() => AssetDatabase.LoadAssetAtPath<ArchitectCatalog>(CatalogPath);

        public static string Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/DungeonSovereign/Data/Architect")) AssetDatabase.CreateFolder("Assets/DungeonSovereign/Data", "Architect");
            var cat = Load();
            if (cat == null) { cat = ScriptableObject.CreateInstance<ArchitectCatalog>(); AssetDatabase.CreateAsset(cat, CatalogPath); }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(CatalogPath)) if (o != cat) Object.DestroyImmediate(o, true);
            cat.rooms.Clear(); cat.specializations.Clear(); cat.synergies.Clear(); cat.units.Clear(); cat.abilities.Clear();
            cat.bosses.Clear(); cat.placeables.Clear(); cat.cultures.Clear(); cat.lootTables.Clear();

            T Add<T>(List<T> list, string id, System.Action<T> init) where T : ScriptableObject
            {
                var x = ScriptableObject.CreateInstance<T>(); x.name = typeof(T).Name.Replace("Definition", "") + "_" + id;
                init(x); list.Add(x); AssetDatabase.AddObjectToAsset(x, cat); return x;
            }
            static List<CellSpec> Rect(int x0, int z0, int x1, int z1, CellKind k = CellKind.Floor)
            { var l = new List<CellSpec>(); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) l.Add(new CellSpec(x, z, k)); return l; }
            static DoorwaySpec D(int x, int z, Dir d, DoorwayKind k = DoorwayKind.Open) => new(x, z, d, k);
            static GameEffect E(EffectKind k, string id, float a = 1, EffectScope s = EffectScope.Rooms, string label = null) => new(k, id, a, s, label);
            static ResourceAmount R(string r, int a) => new(r, a);

            // ---------------- rooms
            Add(cat.rooms, "entrance", r =>
            {
                r.id = "entrance"; r.displayName = "Monumentalne wejście"; r.family = RoomFamily.Connector; r.roomType = "entrance"; r.isEntrance = true;
                r.cells = Rect(-1, 0, 1, 2); r.doorways = new() { D(0, 0, Dir.S, DoorwayKind.Portal), D(0, 2, Dir.N), D(-1, 1, Dir.W), D(1, 1, Dir.E) };
                r.unitSlots = 3; r.trapSlots = 1; r.threat = 0; r.cost = new() { R("gold", 0) };
            });
            Add(cat.rooms, "corridor", r =>
            {
                r.id = "corridor"; r.displayName = "Korytarz"; r.family = RoomFamily.Connector; r.roomType = "corridor"; r.freeform = true;
                r.unitSlots = 2; r.trapSlots = 2; r.decorSlots = 4; r.threat = 0; r.cost = new() { R("gold", 10) };
            });
            Add(cat.rooms, "guard_hall", r =>
            {
                r.id = "guard_hall"; r.displayName = "Hala strażników"; r.family = RoomFamily.Combat; r.roomType = "guard_hall";
                r.cells = Rect(-1, 0, 2, 2); r.doorways = new() { D(0, 0, Dir.S), D(1, 2, Dir.N), D(2, 1, Dir.E), D(-1, 1, Dir.W) };
                r.unitSlots = 6; r.trapSlots = 2; r.threat = 2; r.cost = new() { R("gold", 80) }; r.upkeep = new() { R("gold", 4) };
                r.tiers = new() { new RoomTier { level = 2, label = "Posterunki", unitSlots = 3, extraCells = new() { new CellSpec(-2, 1), new CellSpec(3, 1) },
                    extraDoorways = new() { D(-2, 1, Dir.W), D(3, 1, Dir.E) }, unlocks = new() { E(UnlockUnit, "skeleton_archer", label: "Łucznicy na posterunkach") }, cost = new() { R("gold", 60) } } };
            });
            Add(cat.rooms, "crypt", r =>
            {
                r.id = "crypt"; r.displayName = "Krypta"; r.family = RoomFamily.Ritual; r.roomType = "crypt";
                // irregular: 3×3 nave and a 2×2 east wing
                r.cells = Rect(-1, 0, 1, 2); r.cells.AddRange(Rect(2, 1, 3, 2));
                r.doorways = new() { D(0, 0, Dir.S), D(0, 2, Dir.N), D(-1, 1, Dir.W), D(3, 1, Dir.E) };
                r.unitSlots = 4; r.trapSlots = 1; r.threat = 2; r.cost = new() { R("gold", 100), R("bone", 20) }; r.upkeep = new() { R("souls", 1) };
                r.unlocks = new() { E(UnlockUnit, "skeleton_warrior", label: "Szkielety"), E(Mechanic, "sarcophagus_rise", label: "Prosta mechanika przywołania z sarkofagów") };
                r.specializations = new() { "necromancy", "plague", "death_guard", "soul_magic", "fortress" };
                r.tiers = new()
                {
                    new RoomTier { level = 2, label = "Rozbudowana krypta: boczne nisze", extraCells = new() { new CellSpec(-2, 0), new CellSpec(-2, 2) }, unitSlots = 3,
                        unlocks = new() { E(UnlockElite, "skeleton_guard", label: "Elitarni strażnicy"), E(Reinforcements, "crypt_summon_points", 2, label: "Miejsca przywoływania posiłków") }, cost = new() { R("gold", 120) } },
                    new RoomTier { level = 3, label = "Apsyda z podwyższeniem", extraCells = new() { new CellSpec(-1, 3, CellKind.Raised), new CellSpec(0, 3, CellKind.Raised), new CellSpec(1, 3, CellKind.Raised) },
                        extraDoorways = new() { D(0, 3, Dir.N) }, unitSlots = 2, trapSlots = 1, unlocks = new() { E(Mechanic, "crypt_ritual_dais", label: "Podest rytualny") }, cost = new() { R("gold", 200) } },
                };
            });
            Add(cat.rooms, "sanctuary", r =>
            {
                r.id = "sanctuary"; r.displayName = "Sanktuarium dusz"; r.family = RoomFamily.Ritual; r.roomType = "sanctuary";
                r.cells = Rect(-1, 0, 1, 2); r.cells.Find(c => c.cell == new Vector2Int(0, 1)).kind = CellKind.Raised;
                r.doorways = new() { D(0, 0, Dir.S), D(0, 2, Dir.N), D(-1, 1, Dir.W), D(1, 1, Dir.E) };
                r.unitSlots = 3; r.threat = 2; r.cost = new() { R("gold", 150), R("souls", 10) }; r.upkeep = new() { R("souls", 2) };
                r.unlocks = new() { E(UnlockUnit, "cult_healer", label: "Kapłani kultu") };
            });
            Add(cat.rooms, "laboratory", r =>
            {
                r.id = "laboratory"; r.displayName = "Laboratorium"; r.family = RoomFamily.Ritual; r.roomType = "laboratory";
                r.cells = Rect(-1, 0, 1, 1); r.cells.Add(new CellSpec(2, 1));
                r.doorways = new() { D(0, 0, Dir.S), D(0, 1, Dir.N), D(-1, 0, Dir.W), D(2, 1, Dir.E) };
                r.unitSlots = 2; r.threat = 1; r.cost = new() { R("gold", 140) };
                r.unlocks = new() { E(UnlockUnit, "ghoul", label: "Ghule") };
            });
            Add(cat.rooms, "library", r =>
            {
                r.id = "library"; r.displayName = "Biblioteka zakazanej wiedzy"; r.family = RoomFamily.Ritual; r.roomType = "library";
                r.cells = Rect(-1, 0, 1, 2); r.doorways = new() { D(0, 0, Dir.S), D(-1, 2, Dir.W), D(1, 2, Dir.E) };
                r.unitSlots = 2; r.threat = 1; r.cost = new() { R("gold", 160) }; r.unlocks = new() { E(UnlockUnit, "bone_mage", label: "Kościani magowie") };
            });
            Add(cat.rooms, "ritual_chamber", r =>
            {
                r.id = "ritual_chamber"; r.displayName = "Komnata rytualna"; r.family = RoomFamily.Ritual; r.roomType = "ritual_chamber";
                r.cells = Rect(-1, 0, 1, 2); r.doorways = new() { D(0, 0, Dir.S), D(0, 2, Dir.N), D(-1, 1, Dir.W), D(1, 1, Dir.E) };
                r.unitSlots = 4; r.trapSlots = 2; r.threat = 2; r.cost = new() { R("gold", 180) };
                r.unlocks = new() { E(Mechanic, "ritual_circle", label: "Krąg rytualny") };
            });
            Add(cat.rooms, "bridge_hall", r =>
            {
                r.id = "bridge_hall"; r.displayName = "Most nad przepaścią"; r.family = RoomFamily.Connector; r.roomType = "bridge_hall";
                r.cells = Rect(-2, 0, 2, 0); r.cells.AddRange(Rect(-2, 1, 2, 2, CellKind.Chasm)); r.cells.AddRange(Rect(-2, 3, 2, 3));
                r.cells.Find(c => c.cell == new Vector2Int(0, 1)).kind = CellKind.Bridge; r.cells.Find(c => c.cell == new Vector2Int(0, 2)).kind = CellKind.Bridge;
                r.doorways = new() { D(0, 0, Dir.S), D(0, 3, Dir.N), D(-2, 0, Dir.W), D(2, 3, Dir.E) };
                r.unitSlots = 4; r.trapSlots = 2; r.threat = 2; r.cost = new() { R("gold", 220) };
            });
            Add(cat.rooms, "boss_arena", r =>
            {
                r.id = "boss_arena"; r.displayName = "Arena bossa"; r.family = RoomFamily.Combat; r.roomType = "boss_arena";
                r.cells = Rect(-2, 0, 2, 4); r.doorways = new() { D(0, 0, Dir.S), D(0, 4, Dir.N), D(-2, 2, Dir.W), D(2, 2, Dir.E) };
                r.unitSlots = 4; r.trapSlots = 3; r.threat = 3; r.cost = new() { R("gold", 300) }; r.upkeep = new() { R("gold", 8) };
                r.tiers = new()
                {
                    new RoomTier { level = 2, label = "Galerie posiłków", extraCells = new() { new CellSpec(-3, 1), new CellSpec(-3, 3), new CellSpec(3, 1), new CellSpec(3, 3) }, unitSlots = 4,
                        unlocks = new() { E(Reinforcements, "arena_galleries", 2, label: "Wejścia posiłków w fazach") }, cost = new() { R("gold", 250) } },
                    new RoomTier { level = 3, label = "Apsyda tronowa", extraCells = new() { new CellSpec(-1, 5, CellKind.Raised), new CellSpec(0, 5, CellKind.Raised), new CellSpec(1, 5, CellKind.Raised) },
                        unlocks = new() { E(EffectKind.BossPhase, "throne_phase", label: "Faza tronowa") }, cost = new() { R("gold", 400) } },
                };
            });
            Add(cat.rooms, "throne_room", r =>
            {
                r.id = "throne_room"; r.displayName = "Sala tronowa"; r.family = RoomFamily.Special; r.roomType = "throne_room";
                r.cells = Rect(-2, 0, 2, 2); r.cells.AddRange(Rect(-1, 3, 1, 3, CellKind.Raised));
                r.doorways = new() { D(0, 0, Dir.S) }; r.unitSlots = 6; r.threat = 4; r.cost = new() { R("gold", 500) };
            });
            Add(cat.rooms, "vault", r =>
            {
                r.id = "vault"; r.displayName = "Skarbiec"; r.family = RoomFamily.Economy; r.roomType = "vault";
                r.cells = Rect(0, 0, 1, 1); r.doorways = new() { D(0, 0, Dir.S), D(1, 1, Dir.E), D(0, 1, Dir.W) }; r.unitSlots = 1; r.threat = 0; r.cost = new() { R("gold", 120) };
            });
            Add(cat.rooms, "mimic_chamber", r =>
            {
                r.id = "mimic_chamber"; r.displayName = "Komnata mimików"; r.family = RoomFamily.Special; r.roomType = "mimic_chamber";
                r.cells = Rect(0, 0, 1, 1); r.doorways = new() { D(0, 0, Dir.S), D(1, 0, Dir.E), D(0, 1, Dir.W) }; r.unitSlots = 2; r.threat = 1; r.cost = new() { R("gold", 90) };
            });
            foreach (var (id, name, type, unlock) in new[] {
                ("barracks", "Koszary", "barracks", "skeleton_guard_recruit"), ("forge", "Kuźnia", "forge", "forged_gear"), ("prison", "Więzienie", "prison", "captives") })
                Add(cat.rooms, id, r =>
                {
                    r.id = id; r.displayName = name; r.family = id == "prison" ? RoomFamily.Special : RoomFamily.Economy; r.roomType = type; r.heroAccessible = false;
                    r.cells = Rect(-1, 0, 1, 1); r.doorways = new() { D(0, 0, Dir.S), D(-1, 1, Dir.W), D(1, 1, Dir.E), D(0, 1, Dir.N) };
                    r.unitSlots = 0; r.trapSlots = 0; r.threat = 0; r.cost = new() { R("gold", 120) }; r.upkeep = new() { R("gold", 3) };
                    r.unlocks = new() { E(ResourceProduction, unlock, 1, EffectScope.Dungeon) };
                });

            // ---------------- crypt specializations
            Add(cat.specializations, "necromancy", s => { s.id = "necromancy"; s.displayName = "Nekromancja"; s.roomType = "crypt"; s.description = "Wskrzeszanie poległych, przywołania, silniejsi nekromanci.";
                s.unlocks = new() { E(UnlockUnit, "necromancer", label: "Nekromanci"), E(Mechanic, "raise_fallen", label: "Wskrzeszanie poległych jednostek") }; s.upkeep = new() { R("souls", 2) }; });
            Add(cat.specializations, "plague", s => { s.id = "plague"; s.displayName = "Zaraza"; s.roomType = "crypt"; s.description = "Trucizny, choroby, skażone podłogi, osłabianie bohaterów.";
                s.unlocks = new() { E(UnlockUnit, "plague_ghoul", label: "Zarażone ghule"), E(Hazard, "plague_floor", label: "Skażona posadzka") }; s.conflictsWith = new() { "fortress" }; });
            Add(cat.specializations, "death_guard", s => { s.id = "death_guard"; s.displayName = "Gwardia śmierci"; s.roomType = "crypt"; s.description = "Elitarni wojownicy w ciężkim uzbrojeniu, zwarte formacje.";
                s.unlocks = new() { E(UnlockElite, "death_guard", label: "Gwardziści śmierci"), E(StatModifier, "formation_armor", 0.15f, label: "Pancerz formacji") }; });
            Add(cat.specializations, "soul_magic", s => { s.id = "soul_magic"; s.displayName = "Magia dusz"; s.roomType = "crypt"; s.description = "Kryształy dusz, wzmacnianie bossów, mechaniki rytualne.";
                s.unlocks = new() { E(Mechanic, "soul_crystal", label: "Kryształy dusz"), E(BossAbility, "soul_empower", 1, EffectScope.Dungeon, "Boss: wzmocnienie duszami") }; });
            Add(cat.specializations, "fortress", s => { s.id = "fortress"; s.displayName = "Forteca"; s.roomType = "crypt"; s.description = "Bariery, więcej pułapek, pozycje obronne.";
                s.unlocks = new() { E(TrapSlots, "crypt", 2, label: "+2 miejsca na pułapki"), E(Mechanic, "bone_barrier", label: "Bariery z kości") }; s.conflictsWith = new() { "plague" }; });

            // ---------------- synergies (the brief's examples)
            SynergyDefinition S(string id, string name, string desc, SynergyRelation rel, params RoomRequirement[] req) =>
                Add(cat.synergies, id, s => { s.id = id; s.displayName = name; s.description = desc; s.relation = rel; s.rooms = req.ToList(); });
            var q = S("crypt_pair", "Wspólna pula nieumarłych", "Połączone krypty dzielą pulę nieumarłych i wspierają się nawzajem.", SynergyRelation.Connected, new RoomRequirement("crypt", 2));
            q.maxStacks = 3; q.diminishing = 0.5f; q.effects = new() { E(UnitSlots, "crypt", 2, label: "+2 miejsca jednostek w kryptach"), E(Reinforcements, "shared_undead_pool", label: "Krypty wysyłają sobie posiłki") };
            q.counters = new() { new CounterplayDefinition { kind = CounterKind.BreakLink, targetId = "crypt_link", label = "Zniszczenie kości-łącznika w korytarzu" } };
            q = S("necropolis", "Kompleks nekropolii", "Trzy połączone krypty tworzą nekropolię.", SynergyRelation.Connected, new RoomRequirement("crypt", 3)); q.isComplex = true; q.priority = 10; q.threatCost = 3;
            q.effects = new() { E(UnlockElite, "skeleton_champion", 1, EffectScope.Dungeon, "Elitarni nieumarli: czempioni"), E(Upgrade, "necromancy_mastery", 1, EffectScope.Dungeon, "Ulepszenia nekromancji") };
            q = S("crypt_sanctuary", "Rytuał wskrzeszenia", "Krypta połączona z sanktuarium wskrzesza poległych i zasila nekromantów energią dusz.", SynergyRelation.Connected, new RoomRequirement("crypt"), new RoomRequirement("sanctuary"));
            q.effects = new() { E(Mechanic, "raise_dead_ritual", label: "Rytuał wskrzeszania poległych"), E(StatModifier, "necromancer_soul_power", 0.2f, label: "Nekromanci zasilani duszami") }; q.upkeep = new() { R("souls", 2) };
            q.counters = new() { new CounterplayDefinition { kind = CounterKind.DestroyObject, targetId = "soul_crystal", label = "Zniszczenie kryształu zasilającego" }, new CounterplayDefinition { kind = CounterKind.InterruptRitual, targetId = "raise_dead_ritual", label = "Przerwanie rytuału" } };
            q = S("crypt_lab", "Eksperymenty nieumarłych", "Krypta obok laboratorium: zmutowani nieumarli, zaraza, jednostki eksperymentalne.", SynergyRelation.Adjacent, new RoomRequirement("crypt"), new RoomRequirement("laboratory"));
            q.effects = new() { E(UnlockUnit, "mutated_ghoul", label: "Zmutowani nieumarli"), E(Hazard, "plague_vats", label: "Kadzie zarazy") };
            q = S("barracks_forge", "Kuźnia wojenna", "Koszary obok kuźni: lepsze wyposażenie strażników i ciężka piechota.", SynergyRelation.Adjacent, new RoomRequirement("barracks"), new RoomRequirement("forge"));
            q.effects = new() { E(UnlockUnit, "heavy_infantry", 1, EffectScope.Dungeon, "Ciężka piechota"), E(StatModifier, "guard_gear", 0.1f, EffectScope.Dungeon, "Lepszy sprzęt strażników") };
            q = S("library_sanctuary", "Badania zaklęć", "Biblioteka i sanktuarium: badania zaklęć i dodatkowe zdolności bossów.", SynergyRelation.Connected, new RoomRequirement("library"), new RoomRequirement("sanctuary"));
            q.effects = new() { E(BossAbility, "arcane_barrage", 1, EffectScope.Dungeon, "Boss: zapora arkanów"), E(Upgrade, "spell_research", 1, EffectScope.Dungeon, "Badania zaklęć") };
            q = S("prison_lab", "Badanie pojmanych", "Więzienie obok laboratorium: eksperymenty na pojmanych bohaterach (fundament spaczenia).", SynergyRelation.Adjacent, new RoomRequirement("prison"), new RoomRequirement("laboratory"));
            q.effects = new() { E(Mechanic, "captive_experiments", 1, EffectScope.Dungeon, "Eksperymenty (przyszłe spaczenie)") };
            q = S("arena_crypt", "Zew krypty", "Arena połączona z kryptą: przywoływanie posiłków i wskrzeszanie wybranych przeciwników.", SynergyRelation.Connected, new RoomRequirement("boss_arena"), new RoomRequirement("crypt"));
            q.effects = new() { E(BossAbility, "summon_dead", label: "Boss: przywołanie umarłych"), E(BossAbility, "raise_fallen", label: "Boss: wskrzeszenie poległych") };
            q.counters = new() { new CounterplayDefinition { kind = CounterKind.KillUnit, targetId = "necromancer", label = "Zabicie nekromanty podtrzymującego więź" } };
            q = S("arena_forge", "Oręż areny", "Kuźnia w pobliżu areny: unikalne wyposażenie bossa i mechaniki uzbrojenia.", SynergyRelation.WithinDistance, new RoomRequirement("boss_arena"), new RoomRequirement("forge")); q.maxDistance = 9;
            q.effects = new() { E(UniqueItem, "boss_runeblade", label: "Runiczne ostrze bossa"), E(BossAbility, "runeblade_strike", label: "Boss: cios runicznego ostrza") };
            q = S("vault_mimic", "Kusząca pułapka", "Skarbiec obok komnaty mimików: ryzykowne nagrody, zasadzki, opcjonalne starcia.", SynergyRelation.Adjacent, new RoomRequirement("vault"), new RoomRequirement("mimic_chamber"));
            q.effects = new() { E(Mechanic, "mimic_ambush", label: "Zasadzka mimików"), E(ResourceProduction, "risky_rewards", label: "Ryzykowne nagrody") };
            q = S("necromantic_complex", "Kompleks nekromantyczny", "Dwie krypty, sanktuarium i arena bossa: rytuał finałowy i wyjątkowa faza bossa.", SynergyRelation.Connected,
                  new RoomRequirement("crypt", 2), new RoomRequirement("sanctuary"), new RoomRequirement("boss_arena"));
            q.isComplex = true; q.priority = 20; q.threatCost = 4; q.maxCorridorHops = 3;
            q.effects = new() { E(EffectKind.BossPhase, "necromantic_ritual", 1, EffectScope.Dungeon, "Faza: rytuał nekromantyczny"), E(BossAbility, "necromantic_ritual", 1, EffectScope.Dungeon, "Boss: rytuał nekromantyczny"), E(Mechanic, "soul_conduits", 1, EffectScope.Dungeon, "Przewodniki dusz") };
            q.counters = new() { new CounterplayDefinition { kind = CounterKind.InterruptRitual, targetId = "necromantic_ritual", label = "Przerwanie rytuału" }, new CounterplayDefinition { kind = CounterKind.DestroyObject, targetId = "soul_conduit", label = "Zniszczenie przewodników" } };
            q = S("soul_channel", "Kanał dusz", "Dowolne dwa pomieszczenia rytualne połączone kanałem energii.", SynergyRelation.Channel, new RoomRequirement("sanctuary"), new RoomRequirement("ritual_chamber"));
            q.requiredTechId = "soul_channels"; q.requiredResources = new() { R("souls", 20) };
            q.effects = new() { E(StatModifier, "ritual_speed", 0.25f, label: "Szybsze rytuały") };
            q = S("plague_vs_soul", "Spaczone dusze", "Zaraza i magia dusz w sąsiednich kryptach: groźne, lecz wyklucza Rytuał wskrzeszenia.", SynergyRelation.Connected,
                  new RoomRequirement("crypt", 1, 2, "plague"), new RoomRequirement("crypt", 1, 2, "soul_magic"));
            q.exclusiveGroup = "undead_rites"; q.priority = 5; q.effects = new() { E(Hazard, "tainted_souls", label: "Spaczone dusze") };
            cat.synergies.First(s => s.id == "crypt_sanctuary").exclusiveGroup = "undead_rites";

            // ---------------- units (visual stand-ins are existing working bases)
            void U(string id, string name, UnitRole role, AnatomyFamily an, int threat, string prefab, string req = null, string family = "undead") =>
                Add(cat.units, id, u => { u.id = id; u.displayName = name; u.role = role; u.anatomy = an; u.threat = threat; u.prefabPath = prefab; u.requiresUnlock = req; u.familyId = family; });
            U("skeleton_warrior", "Szkielet wojownik", UnitRole.Warrior, AnatomyFamily.SlenderHumanoid, 1, "Characters/U03/PF_U03_UndeadMale");
            U("skeleton_archer", "Szkielet łucznik", UnitRole.Ranged, AnatomyFamily.SlenderHumanoid, 1, "Characters/U03F/PF_U03F_UndeadFemale", "UnlockUnit:skeleton_archer");
            U("skeleton_guard", "Strażnik krypty", UnitRole.Guard, AnatomyFamily.StandardHumanoid, 2, "Characters/U03F/PF_U03F_UndeadMale", "UnlockElite:skeleton_guard");
            U("necromancer", "Nekromanta", UnitRole.Summoner, AnatomyFamily.StandardHumanoid, 3, "Characters/U03/PF_U03_UndeadFemale", "UnlockUnit:necromancer");
            U("plague_ghoul", "Zarażony ghul", UnitRole.Beast, AnatomyFamily.HunchedHumanoid, 2, "Characters/U03/PF_U03_GoblinMale", "UnlockUnit:plague_ghoul");
            U("ghoul", "Ghul", UnitRole.Beast, AnatomyFamily.HunchedHumanoid, 1, "Characters/U03/PF_U03_GoblinFemale", "UnlockUnit:ghoul");
            U("mutated_ghoul", "Zmutowany ghul", UnitRole.Elite, AnatomyFamily.HeavyHumanoid, 4, "Characters/U03F/PF_U03F_TrollMale", "UnlockUnit:mutated_ghoul");
            U("death_guard", "Gwardzista śmierci", UnitRole.Elite, AnatomyFamily.HeavyHumanoid, 4, "Characters/U03/PF_U03_OrcMale", "UnlockElite:death_guard");
            U("skeleton_champion", "Czempion nekropolii", UnitRole.Elite, AnatomyFamily.StandardHumanoid, 5, "Characters/U03F/PF_U03F_HumanMale", "UnlockElite:skeleton_champion");
            U("cult_healer", "Kapłan kultu", UnitRole.Healer, AnatomyFamily.SlenderHumanoid, 2, "Characters/U03/PF_U03_DarkElfFemale", "UnlockUnit:cult_healer");
            U("bone_mage", "Kościany mag", UnitRole.Mage, AnatomyFamily.SlenderHumanoid, 2, "Characters/U03/PF_U03_DarkElfMale", "UnlockUnit:bone_mage");
            U("heavy_infantry", "Ciężka piechota", UnitRole.Guard, AnatomyFamily.HeavyHumanoid, 3, "Characters/U03/PF_U03_DwarfMale", "UnlockUnit:heavy_infantry", "mercenary");
            U("shade_assassin", "Zabójca cieni", UnitRole.Assassin, AnatomyFamily.SlenderHumanoid, 2, "Characters/U03/PF_U03_HighElfFemale", null);
            U("orc_brute", "Orkowy osiłek", UnitRole.Warrior, AnatomyFamily.HeavyHumanoid, 2, "Characters/U03/PF_U03_OrcMale", null, "orc");

            // ---------------- boss abilities
            void A(string id, string name, AbilityFamily f, int budget, string telegraph, string req = null, string desc = null) =>
                Add(cat.abilities, id, a => { a.id = id; a.displayName = name; a.family = f; a.budget = budget; a.telegraph = telegraph; a.requiresUnlock = req; a.description = desc; });
            A("cleave", "Rozpłatanie", AbilityFamily.Cleave, 1, "zamach przed bossem");
            A("bone_cone", "Stożek kości", AbilityFamily.ConeAoE, 2, "stożek na ziemi, 1,5 s");
            A("death_nova", "Nowa śmierci", AbilityFamily.AreaSpell, 2, "pierścień runiczny rośnie wokół bossa");
            A("curse_frailty", "Klątwa słabości", AbilityFamily.Curse, 1, "fioletowa aura nad celem");
            A("grasp", "Uchwyt grobu", AbilityFamily.CrowdControl, 2, "dłonie wyłaniają się z posadzki");
            A("shadow_volley", "Salwa cienia", AbilityFamily.Interruptible, 2, "pasek rzucania; da się przerwać");
            A("ground_slam", "Uderzenie w ziemię", AbilityFamily.Dodgeable, 2, "pęknięcia w linii, 2 s na unik");
            A("blink", "Przeskok", AbilityFamily.Reposition, 1, "smuga cienia");
            A("enrage", "Szał", AbilityFamily.Enrage, 1, "czerwona aura po czasie");
            A("lich_form", "Postać lisza", AbilityFamily.Transformation, 3, "przemiana w fazie");
            A("summon_dead", "Przywołanie umarłych", AbilityFamily.Summon, 2, "kręgi przywołań w kryptach", "BossAbility:summon_dead");
            A("raise_fallen", "Wskrzeszenie poległych", AbilityFamily.Resurrection, 3, "zielone płomienie nad zwłokami", "BossAbility:raise_fallen");
            A("soul_empower", "Wzmocnienie duszami", AbilityFamily.Buff, 2, "kryształy dusz świecą; zniszcz je", "BossAbility:soul_empower");
            A("arcane_barrage", "Zapora arkanów", AbilityFamily.AreaSpell, 2, "znaczniki na ziemi pod bohaterami", "BossAbility:arcane_barrage");
            A("runeblade_strike", "Cios runicznego ostrza", AbilityFamily.Environmental, 2, "ostrze rozbłyska runami", "BossAbility:runeblade_strike");
            A("necromantic_ritual", "Rytuał nekromantyczny", AbilityFamily.Ritual, 4, "boss staje na podeście, przewodniki dusz pulsują; przerwij", "BossAbility:necromantic_ritual");

            // ---------------- bosses (placeholders for visuals; ogre is the U04 demo boss)
            Add(cat.bosses, "ogre_warlord", b => { b.id = "ogre_warlord"; b.displayName = "Ogr wódz"; b.raceId = "ogre"; b.familyId = "ogre"; b.classId = "warrior"; b.level = 12;
                b.abilities = new() { "cleave", "ground_slam", "enrage", "summon_dead", "raise_fallen", "runeblade_strike" }; b.mechanicBudget = 6; b.threat = 8; b.prefabPath = "Characters/U03F/PF_U03F_OgreMale"; b.radius = 1.1f; b.height = 3.4f;
                b.phases = new() { new DungeonSovereign.Architect.BossPhase { name = "Otwarcie", trigger = PhaseTrigger.Start, abilities = new() { "cleave" } }, new DungeonSovereign.Architect.BossPhase { name = "Wściekłość", trigger = PhaseTrigger.HealthBelow, value = 0.3f, abilities = new() { "enrage", "ground_slam" } } }; b.lootTableId = "crypt_t1"; });
            Add(cat.bosses, "bone_lord", b => { b.id = "bone_lord"; b.displayName = "Pan kości"; b.raceId = "undead"; b.classId = "necromancer"; b.level = 14;
                b.abilities = new() { "bone_cone", "death_nova", "curse_frailty", "shadow_volley", "blink", "summon_dead", "raise_fallen", "soul_empower", "necromantic_ritual" }; b.mechanicBudget = 8; b.threat = 10; b.prefabPath = "Characters/U03F/PF_U03F_UndeadMale";
                b.phases = new() { new DungeonSovereign.Architect.BossPhase { name = "Kości", trigger = PhaseTrigger.Start, abilities = new() { "bone_cone", "curse_frailty" } }, new DungeonSovereign.Architect.BossPhase { name = "Rytuał", trigger = PhaseTrigger.SynergyActive, targetId = "necromantic_complex", abilities = new() { "necromantic_ritual" } },
                    new DungeonSovereign.Architect.BossPhase { name = "Ostatni oddech", trigger = PhaseTrigger.HealthBelow, value = 0.25f, abilities = new() { "death_nova", "raise_fallen" } } }; b.lootTableId = "crypt_t1"; });
            Add(cat.bosses, "plague_mother", b => { b.id = "plague_mother"; b.displayName = "Matka zarazy"; b.raceId = "undead"; b.classId = "plaguecaller"; b.level = 13;
                b.abilities = new() { "curse_frailty", "grasp", "shadow_volley", "summon_dead" }; b.mechanicBudget = 6; b.threat = 9; b.prefabPath = "Characters/U03F/PF_U03F_UndeadFemale"; b.lootTableId = "crypt_t1"; });
            Add(cat.bosses, "death_king", b => { b.id = "death_king"; b.displayName = "Król Śmierci (archetyp roboczy)"; b.characterId = "legend_death_king"; b.raceId = "undead"; b.classId = "death_sovereign"; b.level = 30;
                b.abilities = new() { "cleave", "death_nova", "grasp", "lich_form", "summon_dead", "raise_fallen", "soul_empower", "necromantic_ritual", "enrage" }; b.mechanicBudget = 16; b.threat = 30; b.health = 120000;
                b.prefabPath = "Characters/U03F/PF_U03F_HumanMale"; b.radius = 0.9f; b.height = 3.2f;
                b.phases = new() { new DungeonSovereign.Architect.BossPhase { name = "Władca", trigger = PhaseTrigger.Start, abilities = new() { "cleave", "grasp" } }, new DungeonSovereign.Architect.BossPhase { name = "Zima dusz", trigger = PhaseTrigger.HealthBelow, value = 0.7f, abilities = new() { "death_nova", "summon_dead" } },
                    new DungeonSovereign.Architect.BossPhase { name = "Tron", trigger = PhaseTrigger.RoomState, targetId = "throne_phase", abilities = new() { "necromantic_ritual" } }, new DungeonSovereign.Architect.BossPhase { name = "Przemiana", trigger = PhaseTrigger.HealthBelow, value = 0.2f, abilities = new() { "lich_form", "raise_fallen" } } }; });

            // ---------------- placeables (U04 kit pieces as working visuals)
            void P(string id, string name, PlaceableKind k, string prefab, bool blocks = false, int threat = 0, string req = null) =>
                Add(cat.placeables, id, p => { p.id = id; p.displayName = name; p.kind = k; p.prefabPath = Env + prefab; p.blocksCell = blocks; p.threat = threat; p.requiresUnlock = req; });
            P("spike_trap", "Pułapka z kolcami", PlaceableKind.Trap, "TRAP_SPIKE", false, 1);
            P("rune_trap", "Runa wybuchowa", PlaceableKind.Trap, "TRAP_RUNE", false, 2);
            P("sarcophagus", "Sarkofag", PlaceableKind.Decoration, "SARCOPHAGUS", true);
            P("brazier", "Koksownik", PlaceableKind.Decoration, "BRAZIER", true);
            P("banner", "Sztandar", PlaceableKind.Decoration, "BANNER");
            P("barrel", "Beczka", PlaceableKind.Decoration, "BARREL");
            P("column", "Kolumna", PlaceableKind.Obstacle, "COLUMN", true);
            P("rubble", "Gruz", PlaceableKind.Obstacle, "RUBBLE", true);
            P("lever_altar", "Ołtarz-mechanizm", PlaceableKind.Mechanism, "ALTAR", true);
            P("soul_crystal", "Kryształ dusz", PlaceableKind.Crystal, "CRYSTAL", true, 1, "Mechanic:soul_crystal");
            P("power_crystal", "Kryształ zasilający", PlaceableKind.Crystal, "CRYSTAL", true);
            P("ritual_circle", "Krąg przywołań", PlaceableKind.RitualCircle, "TRAP_RUNE", false, 1);
            P("treasure_chest", "Skrzynia skarbu", PlaceableKind.Treasure, "CHEST", true);
            P("plaque", "Tablica zagadki", PlaceableKind.Mechanism, "PLAQUE");

            // ---------------- cultures (direction only except the crypt, which is in production)
            void C(string id, string name, string dir, Color p, Color a, Color l, string units, string traps, string mech, bool prod = false) =>
                Add(cat.cultures, id, c => { c.id = id; c.displayName = name; c.direction = dir; c.primary = p; c.accent = a; c.light = l; c.unitFamilies = units.Split(',').ToList();
                    c.trapFamilies = traps.Split(',').ToList(); c.environmentMechanics = mech.Split(',').ToList(); c.inProduction = prod; c.kitFolder = prod ? "Environment/Crypt" : ""; });
            C("crypt", "Krypty i nekropolie", "Granit, kości, brąz grobowy; łuki ostre, sarkofagi, posągi dawnych królów; zimne światło dusz i ciepłe znicze.", new(0.24f, 0.27f, 0.29f), new(0.25f, 0.85f, 0.75f), new(1f, 0.66f, 0.35f), "undead,cult", "spikes,runes,soul_wards", "raise_dead,soul_crystals,curses", true);
            C("ice_citadel", "Lodowe cytadele", "Lód i ciemna stal, kolce i iglice, runy mrozu; niebieskobiałe światło, zorze.", new(0.55f, 0.68f, 0.78f), new(0.4f, 0.8f, 1f), new(0.6f, 0.8f, 1f), "undead,frost_giants", "ice_spikes,frost_runes", "slippery_floors,blizzards");
            C("orc_fortress", "Orkowe fortece wojenne", "Czerwona glina, belki, skóry, żelazne kolce; ognie obozowe i bębny.", new(0.45f, 0.25f, 0.15f), new(0.8f, 0.2f, 0.1f), new(1f, 0.55f, 0.25f), "orc,goblin,wolf", "pits,log_traps", "war_drums,fire_pits");
            C("dwarf_hold", "Krasnoludzkie twierdze", "Ciosany bazalt, mosiądz, maszynerie, runy przodków; ciepłe światło kuźni.", new(0.3f, 0.28f, 0.26f), new(0.85f, 0.6f, 0.25f), new(1f, 0.7f, 0.4f), "dwarf,golem", "steam_vents,crushers", "rails,lava_channels");
            C("forest_temple", "Leśne świątynie", "Żywe drewno, korzenie, mech, kamienne kręgi; zielone i złote światło.", new(0.3f, 0.36f, 0.2f), new(0.5f, 0.9f, 0.4f), new(0.9f, 0.95f, 0.6f), "treant,beast,druid", "thorns,spores", "growing_walls,moonwells");
            C("elf_palace", "Elfickie pałace magii", "Biały marmur, złoto, kryształy, smukłe łuki; fioletowo-złota magia.", new(0.85f, 0.82f, 0.75f), new(0.7f, 0.4f, 1f), new(1f, 0.9f, 0.7f), "elf,arcane_construct", "arcane_wards,mirrors", "ley_lines,teleports");
            C("demon_fortress", "Demoniczne twierdze", "Obsydian, krwawy metal, rogi i łańcuchy; chorobliwie zielone i czerwone płomienie.", new(0.15f, 0.1f, 0.12f), new(0.4f, 1f, 0.2f), new(1f, 0.3f, 0.15f), "demon,cultist", "blight_fire,chains", "portals,corruption");
            C("volcanic_forge", "Wulkaniczne kuźnie", "Bazalt, magma, kowadła, kotły; pomarańczowe światło lawy.", new(0.18f, 0.15f, 0.14f), new(1f, 0.45f, 0.1f), new(1f, 0.5f, 0.2f), "fire_elemental,dwarf_dark", "lava_vents,falling_slag", "heat,eruptions");
            C("troll_temple", "Trollowe świątynie", "Piaskowiec, maski, kości, zigguraty; turkus i złoto, ognie rytualne.", new(0.6f, 0.5f, 0.35f), new(0.2f, 0.75f, 0.7f), new(1f, 0.7f, 0.35f), "troll,raptor,spirit", "darts,snake_pits", "voodoo,blood_altars");
            C("beast_cave", "Jaskinie bestii", "Naturalna skała, kości ofiar, gniazda; mroczne z bioluminescencją.", new(0.3f, 0.27f, 0.24f), new(0.3f, 0.9f, 0.6f), new(0.7f, 0.9f, 0.7f), "beast,spider,worg", "webs,rockfalls", "nests,tunnels");
            C("abandoned_city", "Opuszczone miasta", "Zrujnowana architektura królestwa ludzi, bluszcz, gruz; szare światło dnia przez dziury.", new(0.5f, 0.47f, 0.42f), new(0.7f, 0.6f, 0.3f), new(0.95f, 0.9f, 0.8f), "bandit,undead,ghost", "collapses,ambushes", "streets,sewers");
            C("ancient_arcane", "Pradawne kompleksy magiczne", "Monolity, wiszące platformy, geometryczne runy; chłodny błękit arkanów.", new(0.25f, 0.27f, 0.35f), new(0.3f, 0.6f, 1f), new(0.6f, 0.75f, 1f), "construct,elemental", "arcane_mines,gravity_wells", "floating_platforms,time_rifts");
            C("sunken_ruins", "Zalane ruiny", "Koral, glony, zalane sale, kopuły powietrza; zielono-niebieskie światło wody.", new(0.2f, 0.35f, 0.38f), new(0.3f, 0.9f, 0.8f), new(0.5f, 0.9f, 0.9f), "naga,fishfolk,sea_beast", "currents,whirlpools", "water_levels,air_bubbles");
            C("dark_laboratory", "Mroczne laboratoria", "Szkło, mosiądz, kadzie, zszyte twory; chorobliwa zieleń i błyskawice.", new(0.22f, 0.24f, 0.2f), new(0.55f, 1f, 0.3f), new(0.8f, 1f, 0.6f), "abomination,alchemist", "acid,gas_clouds", "mutations,tesla_coils");

            Add(cat.lootTables, "crypt_t1", t => { t.id = "crypt_t1"; t.displayName = "Krypta · poziom 1";
                t.entries = new() { new LootEntry { itemId = "bone_crown", rarity = Rarity.Epic, dropChance = 0.08f, classTags = new() { "caster" }, bestInSlotCandidate = true },
                                    new LootEntry { itemId = "grave_plate", rarity = Rarity.Rare, dropChance = 0.2f, classTags = new() { "tank" } },
                                    new LootEntry { itemId = "soul_dagger", rarity = Rarity.Rare, dropChance = 0.2f, classTags = new() { "melee" } } }; });

            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(CatalogPath);
            return $"catalog: rooms={cat.rooms.Count} specs={cat.specializations.Count} synergies={cat.synergies.Count} units={cat.units.Count} abilities={cat.abilities.Count} bosses={cat.bosses.Count} placeables={cat.placeables.Count} cultures={cat.cultures.Count}";
        }
    }
}

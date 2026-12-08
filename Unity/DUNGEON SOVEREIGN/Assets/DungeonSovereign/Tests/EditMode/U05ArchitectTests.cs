using System.IO;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.EditorTools;
using DungeonSovereign.World;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U05 Dungeon Architect: behaviour of building, synergies, progression and saves (not mere existence).</summary>
    public class U05ArchitectTests
    {
        ArchitectCatalog cat;

        [OneTimeSetUp]
        public void Load()
        {
            cat = U05ArchitectContent.Load();
            Assert.IsNotNull(cat, "Run U05ArchitectContent.Build() first");
        }

        static string Ok(OpResult r) { Assert.IsTrue(r.ok, r.ToString()); return r.id; }
        static Vector2Int V(int x, int z) => new(x, z);

        /// entrance (0,0) → guard hall (0,3) → boss arena (1,6), all connected by doorways
        (DungeonLayout l, string e, string g, string a) Spine()
        {
            var l = new DungeonLayout { threatBudget = 100 };
            var e = Ok(ArchitectOps.PlaceRoom(l, cat, "entrance", V(0, 0), 0));
            var g = Ok(ArchitectOps.PlaceRoom(l, cat, "guard_hall", V(0, 3), 0));
            var a = Ok(ArchitectOps.PlaceRoom(l, cat, "boss_arena", V(1, 6), 0));
            return (l, e, g, a);
        }

        // ---------------- placement, rotation, connections, upgrades

        [Test]
        public void OverlappingRoomIsRefusedAndAdjacentRoomIsAccepted()
        {
            var l = new DungeonLayout();
            Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            var bad = ArchitectOps.PlaceRoom(l, cat, "guard_hall", V(1, 1), 0);
            Assert.IsFalse(bad.ok); StringAssert.Contains("Nachodzi", bad.errors[0]);
            Assert.AreEqual(1, l.rooms.Count, "a refused room must not be added");
            Ok(ArchitectOps.PlaceRoom(l, cat, "sanctuary", V(0, 3), 0));
            Assert.AreEqual(0, new LayoutGeometry(l, cat).overlaps.Count);
        }

        [Test]
        public void RotationTurnsCellsDoorwaysAndContent()
        {
            var l = new DungeonLayout();
            var k = Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 1));
            var r = new LayoutGeometry(l, cat).rooms[k];
            Assert.IsTrue(r.cells.ContainsKey(V(1, -3)), "template wing cell (3,1) turned clockwise lands at (1,-3)");
            Assert.IsTrue(r.HasDoorway(V(0, 0), Dir.W), "the south entrance faces west after a quarter turn");
            Ok(ArchitectOps.Place(l, cat, k, "banner", new Vector2(2, 0)));
            var world = new LayoutGeometry(l, cat).rooms[k].LocalToWorld(new Vector2(2, 0));
            Assert.AreEqual(new Vector3(0, 0, -2), world, "content follows the room rotation");
            Ok(ArchitectOps.RotateRoom(l, cat, k));
            Assert.AreEqual(2, l.Room(k).rotation);
        }

        [Test]
        public void RoomsConnectOnlyThroughMatchingDoorwaysAndPlayerCanOpenOrWallThem()
        {
            var l = new DungeonLayout();
            var a = Ok(ArchitectOps.PlaceRoom(l, cat, "guard_hall", V(0, 0), 0));
            var b = Ok(ArchitectOps.PlaceRoom(l, cat, "guard_hall", V(4, 0), 0));
            Assert.IsTrue(new LayoutGeometry(l, cat).connections.Any(c => c.Joins(a, b)), "E and W doorways face each other");
            Ok(ArchitectOps.MoveRoom(l, cat, b, V(4, 1), 0));
            Assert.IsFalse(new LayoutGeometry(l, cat).connections.Any(c => c.Joins(a, b)), "misaligned doorways do not connect");
            Ok(ArchitectOps.SetDoorway(l, cat, a, V(2, 2), Dir.E, true));
            Assert.IsTrue(new LayoutGeometry(l, cat).connections.Any(c => c.Joins(a, b)), "a new entrance created by the player connects");
            Ok(ArchitectOps.SetDoorway(l, cat, b, V(-1, 1), Dir.W, false));
            Assert.IsFalse(new LayoutGeometry(l, cat).connections.Any(c => c.Joins(a, b)), "walling up the doorway disconnects");
        }

        [Test]
        public void CorridorOpensOnlyWhereARoomHasADoorway()
        {
            var l = new DungeonLayout();
            var k = Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            var c = Ok(ArchitectOps.PlaceRoom(l, cat, "corridor", V(0, 0), 0, null, new() { V(0, 3), V(1, 3) }));
            var geo = new LayoutGeometry(l, cat);
            Assert.AreEqual(1, geo.connections.Count(x => x.Joins(k, c)), "one passage at the crypt's north door, a wall along (1,3)");
        }

        [Test]
        public void UpgradeAddsWingsAndIsBlockedByNeighbours()
        {
            var l = new DungeonLayout();
            var k = Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            var blocker = Ok(ArchitectOps.PlaceRoom(l, cat, "corridor", V(0, 0), 0, null, new() { V(-2, 0) }));
            var up = ArchitectOps.UpgradeRoom(l, cat, k);
            Assert.IsFalse(up.ok, "the niche would overlap the corridor"); Assert.AreEqual(1, l.Room(k).level);
            Ok(ArchitectOps.Demolish(l, blocker));
            Ok(ArchitectOps.UpgradeRoom(l, cat, k));
            var r = new LayoutGeometry(l, cat).rooms[k];
            Assert.AreEqual(2, l.Room(k).level);
            Assert.IsTrue(r.cells.ContainsKey(V(-2, 0)) && r.cells.ContainsKey(V(-2, 2)), "side niches added");
            Assert.AreEqual(7, r.unitSlots, "tier 2 adds unit slots");
            var syn = SynergyEvaluator.Evaluate(l, cat);
            Assert.IsTrue(syn.effects.Has("UnlockElite:skeleton_guard", k), "tier 2 unlocks elite guards, not just numbers");
            Ok(ArchitectOps.UpgradeRoom(l, cat, k));
            Assert.IsFalse(ArchitectOps.UpgradeRoom(l, cat, k).ok, "level 3 is the crypt maximum");
        }

        [Test]
        public void SpecializationNeedsTheTierAndTheTemplate()
        {
            var l = new DungeonLayout();
            var k = Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            var g = Ok(ArchitectOps.PlaceRoom(l, cat, "guard_hall", V(10, 0), 0));
            Assert.IsFalse(ArchitectOps.Specialize(l, cat, k, "necromancy").ok, "level 1 crypt");
            Assert.IsFalse(ArchitectOps.Specialize(l, cat, g, "necromancy").ok, "guard hall has no necromancy");
            Ok(ArchitectOps.UpgradeRoom(l, cat, k));
            Ok(ArchitectOps.Specialize(l, cat, k, "necromancy"));
            Assert.IsTrue(SynergyEvaluator.Evaluate(l, cat).effects.Has("Mechanic:raise_fallen", k));
        }

        // ---------------- synergies

        [Test]
        public void SynergyActivatesWhenConnectedAndDeactivatesWhenRemoved()
        {
            var l = new DungeonLayout();
            Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            var s = Ok(ArchitectOps.PlaceRoom(l, cat, "sanctuary", V(0, 3), 0));
            var rep = SynergyEvaluator.Evaluate(l, cat);
            Assert.AreEqual(SynergyStatus.Active, rep.Get("crypt_sanctuary").status);
            Assert.IsTrue(rep.effects.HasAnywhere("Mechanic:raise_dead_ritual"));
            Ok(ArchitectOps.Demolish(l, s));
            rep = SynergyEvaluator.Evaluate(l, cat);
            Assert.AreEqual(SynergyStatus.Potential, rep.Get("crypt_sanctuary").status, "still shown as a possible synergy");
            Assert.IsNotEmpty(rep.Get("crypt_sanctuary").missing);
            Assert.IsFalse(rep.effects.HasAnywhere("Mechanic:raise_dead_ritual"));
        }

        [Test]
        public void ConnectedSynergyReachesThroughShortCorridorsOnly()
        {
            var l = new DungeonLayout();
            Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            var c = Ok(ArchitectOps.PlaceRoom(l, cat, "corridor", V(0, 0), 0, null, new() { V(0, 3), V(0, 4) }));
            Ok(ArchitectOps.PlaceRoom(l, cat, "sanctuary", V(0, 5), 0));
            Assert.IsTrue(SynergyEvaluator.Evaluate(l, cat).Get("crypt_sanctuary").IsActive, "one corridor between");
            var adj = SynergyEvaluator.Evaluate(l, cat).Get("crypt_lab");
            Assert.AreNotEqual(SynergyStatus.Active, adj.status);
        }

        static void CryptChain(DungeonLayout l, ArchitectCatalog cat, int n)
        {
            for (int i = 0; i < n; i++) Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 3 * i), 0));
        }

        [Test]
        public void StackingIsCappedWithDiminishingReturns()
        {
            var l = new DungeonLayout { synergyLimit = 10 };
            CryptChain(l, cat, 8);
            var rep = SynergyEvaluator.Evaluate(l, cat);
            var pair = rep.Get("crypt_pair");
            Assert.AreEqual(3, pair.stacks, "eight crypts still give at most three disjoint stacks");
            Assert.AreEqual(1.75f, pair.strength, 1e-4f, "1 + 0.5 + 0.25");
            Assert.AreEqual(1, rep.Get("necropolis").stacks, "the necropolis complex counts once");
            var first = pair.matches[0][0]; var third = pair.matches[2][0];
            Assert.AreEqual(2f, rep.effects.Amount("UnitSlots:crypt", first), 1e-4f);
            Assert.AreEqual(0.5f, rep.effects.Amount("UnitSlots:crypt", third), 1e-4f, "the third stack is weaker");
        }

        [Test]
        public void GlobalLimitAndExclusiveGroupsSuppressSynergies()
        {
            var l = new DungeonLayout { synergyLimit = 1 };
            CryptChain(l, cat, 3);
            Ok(ArchitectOps.PlaceRoom(l, cat, "sanctuary", V(0, 9), 0));
            var rep = SynergyEvaluator.Evaluate(l, cat);
            Assert.AreEqual(1, rep.Active.Count());
            Assert.AreEqual("necropolis", rep.Active.First().def.id, "highest priority wins the only slot");
            Assert.AreEqual(SynergyStatus.Suppressed, rep.Get("crypt_sanctuary").status);

            l.synergyLimit = 10;
            var ids = l.rooms.Select(r => r.id).ToList();
            foreach (var id in ids.Take(3)) Ok(ArchitectOps.UpgradeRoom(l, cat, id));
            Ok(ArchitectOps.Specialize(l, cat, ids[0], "plague"));
            Ok(ArchitectOps.Specialize(l, cat, ids[1], "soul_magic"));
            rep = SynergyEvaluator.Evaluate(l, cat);
            Assert.IsTrue(rep.Get("plague_vs_soul").IsActive);
            Assert.AreEqual(SynergyStatus.Conflict, rep.Get("crypt_sanctuary").status, "same exclusive group, lower priority");
        }

        [Test]
        public void ConflictingSpecializationsCancelEachOther()
        {
            var l = new DungeonLayout();
            CryptChain(l, cat, 2);
            foreach (var r in l.rooms.ToList()) Ok(ArchitectOps.UpgradeRoom(l, cat, r.id));
            Ok(ArchitectOps.Specialize(l, cat, l.rooms[0].id, "plague"));
            Ok(ArchitectOps.Specialize(l, cat, l.rooms[1].id, "fortress"));
            var rep = SynergyEvaluator.Evaluate(l, cat);
            Assert.IsNotEmpty(rep.specializationConflicts);
            Assert.IsFalse(rep.effects.HasAnywhere("Hazard:plague_floor"));
            Assert.IsFalse(rep.effects.HasAnywhere("TrapSlots:crypt"));
        }

        [Test]
        public void SynergyUnlocksAUnitThePlayerCouldNotPlaceBefore()
        {
            var l = new DungeonLayout();
            var k = Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0));
            Assert.IsFalse(ArchitectOps.AddGroup(l, cat, k, Vector2.zero, Formation.Cluster, "x", "mutated_ghoul").ok);
            var preview = SynergyEvaluator.Preview(l, cat, x => ArchitectOps.PlaceRoom(x, cat, "laboratory", V(0, -2), 0));
            Assert.IsTrue(preview.gained.Any(s => s.def.id == "crypt_lab"), "build preview shows the synergy before placing");
            Ok(ArchitectOps.PlaceRoom(l, cat, "laboratory", V(0, -2), 0));
            Ok(ArchitectOps.AddGroup(l, cat, k, Vector2.zero, Formation.Cluster, "Mutanci", "mutated_ghoul"));
        }

        [Test]
        public void ArenaGainsBossAbilitiesFromAConnectedCrypt()
        {
            var l = new DungeonLayout();
            var a = Ok(ArchitectOps.PlaceRoom(l, cat, "boss_arena", V(0, 0), 0));
            var b = l.Boss(Ok(ArchitectOps.AddBoss(l, cat, a, "ogre_warlord", Vector2.zero, "cleave", "summon_dead")));
            Assert.IsTrue(ProgressionValidator.Validate(l, cat).Has("ABILITY_LOCKED"));
            Assert.IsFalse(ArchitectOps.AvailableAbilities(l, cat, b).Any(x => x.id == "summon_dead"));
            Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 5), 0));
            Assert.IsFalse(ProgressionValidator.Validate(l, cat).Has("ABILITY_LOCKED"));
            Assert.IsTrue(ArchitectOps.AvailableAbilities(l, cat, b).Any(x => x.id == "raise_fallen"), "the synergy offers new boss abilities");
        }

        // ---------------- progression

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        public void AnyNumberOfBossesIsValid(int bosses)
        {
            var (l, _, g, a) = Spine();
            var ids = new System.Collections.Generic.List<string>();
            for (int i = 0; i < bosses; i++)
            {
                var b = Ok(ArchitectOps.AddBoss(l, cat, i % 2 == 0 ? a : g, "plague_mother", new Vector2(i, 2)));
                var n = ArchitectOps.AddNode(l, NodeKind.Boss, i % 2 == 0 ? a : g, $"Boss {i}"); n.bossIds.Add(b); ids.Add(n.id);
            }
            ArchitectOps.AddNode(l, NodeKind.End, a, "Koniec", unlock: bosses == 0 ? null : new Condition(ConditionKind.AllNodesDone, ids.ToArray()));
            var v = ProgressionValidator.Validate(l, cat);
            Assert.IsTrue(v.CanOpen, string.Join("\n", v.Errors));
            Assert.AreEqual(bosses, v.bossCount);
        }

        [Test]
        public void MechanismLockOpensThePassageAndAMisplacedLeverIsReported()
        {
            var (l, _, g, a) = Spine();
            Ok(ArchitectOps.Place(l, cat, g, "lever_altar", new Vector2(3.6f, 4), 0, "lever1"));
            var lever = ArchitectOps.AddNode(l, NodeKind.Mechanism, g, "Dźwignia"); lever.activates.Add("lever1");
            var boss = ArchitectOps.AddNode(l, NodeKind.Boss, a, "Boss"); boss.bossIds.Add(Ok(ArchitectOps.AddBoss(l, cat, a, "plague_mother", Vector2.zero)));
            ArchitectOps.AddNode(l, NodeKind.End, a, "Koniec", unlock: new Condition(ConditionKind.NodeDone, boss.id));
            ArchitectOps.Lock(l, g, a, new Condition(ConditionKind.MechanismActive, "lever1"));
            var v = ProgressionValidator.Validate(l, cat);
            Assert.IsTrue(v.CanOpen, string.Join("\n", v.Errors));
            Assert.Less(v.completionOrder.IndexOf(lever.id), v.completionOrder.IndexOf(boss.id), "the lever opens the way before the boss");

            // the designer moves the lever behind the gate it opens
            l.Room(g).placements.RemoveAll(p => p.id == "lever1");
            Ok(ArchitectOps.Place(l, cat, a, "lever_altar", new Vector2(3.6f, 7.6f), 0, "lever1"));
            lever.roomId = a;
            v = ProgressionValidator.Validate(l, cat);
            Assert.IsFalse(v.CanOpen);
            Assert.IsTrue(v.Has("PROGRESSION_CYCLE") || v.Has("NODE_BLOCKED"), string.Join("\n", v.issues));
            Assert.IsTrue(v.Has("NO_COMPLETION_PATH"));
        }

        [Test]
        public void CyclicConditionsAreDetected()
        {
            var (l, _, g, a) = Spine();
            var x = ArchitectOps.AddNode(l, NodeKind.Puzzle, g, "A");
            var y = ArchitectOps.AddNode(l, NodeKind.Puzzle, a, "B", unlock: new Condition(ConditionKind.NodeDone, x.id));
            x.unlock = new Condition(ConditionKind.NodeDone, y.id);
            ArchitectOps.AddNode(l, NodeKind.End, a, "Koniec", unlock: new Condition(ConditionKind.NodeDone, y.id));
            var v = ProgressionValidator.Validate(l, cat);
            Assert.IsTrue(v.Has("PROGRESSION_CYCLE"), string.Join("\n", v.issues));
            Assert.IsFalse(v.CanOpen);
        }

        [Test]
        public void StructuralErrorsAreReported()
        {
            var (l, _, g, a) = Spine();
            var v = ProgressionValidator.Validate(l, cat);
            Assert.IsTrue(v.Has("NO_END"));
            ArchitectOps.AddNode(l, NodeKind.End, a, "Koniec", unlock: new Condition(ConditionKind.NodeDone, "node_999"));
            Assert.IsTrue(ProgressionValidator.Validate(l, cat).Has("INVALID_DEPENDENCY"));
            l.progression.nodes.Last().unlock = new Condition();
            var far = Ok(ArchitectOps.PlaceRoom(l, cat, "crypt", V(20, 20), 0));
            ArchitectOps.AddNode(l, NodeKind.MobGroups, far, "Zapomniana krypta");
            v = ProgressionValidator.Validate(l, cat);
            Assert.IsTrue(v.Has("ROOM_UNREACHABLE"));
            Assert.IsFalse(v.CanOpen);
        }

        [Test]
        public void OptionalBranchMayStayUnreachableWithoutBlockingTheOpening()
        {
            var (l, _, g, a) = Spine();
            ArchitectOps.AddNode(l, NodeKind.End, a, "Koniec");
            var far = Ok(ArchitectOps.PlaceRoom(l, cat, "vault", V(-10, 0), 0));
            ArchitectOps.AddNode(l, NodeKind.Treasure, far, "Skarb poboczny", required: false);
            var v = ProgressionValidator.Validate(l, cat);
            Assert.IsTrue(v.CanOpen, string.Join("\n", v.Errors));
            Assert.IsTrue(v.issues.Any(i => i.code == "ROOM_UNREACHABLE" && i.severity == IssueSeverity.Warning));
        }

        [Test]
        public void ObstacleThatWouldBlockARequiredPassageIsRefused()
        {
            var (l, _, g, _) = Spine();
            var r = ArchitectOps.Place(l, cat, g, "rubble", new Vector2(0, 0));
            Assert.IsFalse(r.ok, "rubble in the doorway");
            Assert.IsFalse(l.Room(g).placements.Any(p => p.defId == "rubble"));
            Ok(ArchitectOps.Place(l, cat, g, "rubble", new Vector2(3.6f, 4)));
        }

        // ---------------- demo layouts, save, undo

        [Test]
        public void BothDemoDungeonsAreBuiltByOperationsAndValid()
        {
            var lin = ArchitectDemoLayouts.Linear(cat);
            var v = ProgressionValidator.Validate(lin, cat);
            Assert.IsTrue(v.CanOpen, string.Join("\n", v.Errors));
            Assert.AreEqual(1, v.bossCount);

            var nec = ArchitectDemoLayouts.Necropolis(cat);
            v = ProgressionValidator.Validate(nec, cat);
            Assert.IsTrue(v.CanOpen, string.Join("\n", v.Errors));
            Assert.AreEqual(2, v.bossCount); Assert.AreEqual(1, v.miniBossCount);
            var syn = v.synergies;
            foreach (var id in new[] { "necromantic_complex", "necropolis", "arena_crypt", "crypt_sanctuary", "barracks_forge" })
                Assert.IsTrue(syn.Get(id).IsActive, id + " " + syn.Get(id).status + " " + string.Join(",", syn.Get(id).missing));
            Assert.AreEqual(SynergyStatus.Suppressed, syn.Get("vault_mimic").status, "the synergy limit (8) is visible in the demo");
            var order = v.completionOrder.Select(id => nec.Node(id).label).ToList();
            Assert.Less(order.IndexOf("Zagadka tablicy"), order.IndexOf("Ukryty skarbiec"), "the secret passage opens through the puzzle");
            Assert.Less(order.IndexOf("Pan Kości"), order.IndexOf("Król Śmierci"));
            Assert.IsFalse(v.reachableRooms.Contains(nec.rooms.First(r => r.templateId == "forge").id), "back-of-house stays closed to heroes");
        }

        [Test]
        public void SaveAndLoadRestoresTheSameDungeon()
        {
            var nec = ArchitectDemoLayouts.Necropolis(cat);
            var path = Path.Combine(Path.GetTempPath(), "ds_u05_save_test.json");
            DungeonSave.Save(nec, path);
            var back = DungeonSave.Load(path);
            File.Delete(path);
            Assert.AreEqual(JsonUtility.ToJson(nec), JsonUtility.ToJson(back));
            var a = ProgressionValidator.Validate(nec, cat); var b = ProgressionValidator.Validate(back, cat);
            CollectionAssert.AreEqual(a.completionOrder, b.completionOrder);
            CollectionAssert.AreEqual(a.synergies.Active.Select(s => s.def.id).ToList(), b.synergies.Active.Select(s => s.def.id).ToList());
        }

        [Test]
        public void OlderSaveIsMigratedAndNewerSaveIsRefused()
        {
            const string v0 = "{\"formatVersion\":0,\"layout\":{\"id\":\"old\",\"displayName\":\"Stary loch\",\"partySize\":0,\"synergyLimit\":0,\"rooms\":[{\"id\":\"room_001\",\"templateId\":\"crypt\",\"origin\":{\"x\":0,\"y\":0},\"rotation\":0,\"level\":1}]}}";
            var l = DungeonSave.FromJson(v0, out var ver);
            Assert.AreEqual(0, ver);
            Assert.AreEqual(5, l.partySize); Assert.AreEqual(4, l.synergyLimit);
            Assert.IsTrue(l.difficulties.Any(d => d.profile == DifficultyProfile.Normal && d.unlocked));
            Assert.IsNotNull(l.rooms[0].placements);
            Assert.AreEqual(1, new LayoutGeometry(l, cat).rooms.Count);
            Assert.Throws<InvalidDataException>(() => DungeonSave.FromJson("{\"formatVersion\":99,\"layout\":{}}"));
        }

        [Test]
        public void UndoAndRedoRestoreEveryStep()
        {
            var s = new ArchitectSession(new DungeonLayout(), cat);
            string err = null;
            Assert.IsTrue(s.Execute("Krypta", l => ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0).ok));
            Assert.IsTrue(s.Execute("Rozbudowa", l => ArchitectOps.UpgradeRoom(l, cat, l.rooms[0].id).ok));
            Assert.IsFalse(s.Execute("Nakładanie", l => { var r = ArchitectOps.PlaceRoom(l, cat, "crypt", V(0, 0), 0); err = r.ToString(); return r.ok; }));
            Assert.AreEqual(1, s.Layout.rooms.Count, "a refused command leaves no trace"); Assert.IsNotNull(err);
            Assert.AreEqual("Rozbudowa", s.UndoLabel);
            s.Undo(); Assert.AreEqual(1, s.Layout.rooms[0].level);
            s.Undo(); Assert.AreEqual(0, s.Layout.rooms.Count);
            s.Redo(); s.Redo(); Assert.AreEqual(2, s.Layout.rooms[0].level);
            Assert.IsFalse(s.CanRedo);
        }

        [Test]
        public void LegendaryCharacterKeepsOneIdentityAcrossRoles()
        {
            var w = new WorldState { chapter = 1 };
            w.AssignRole("legend_death_king", CharacterRole.Lord, "domain_winter_throne");
            w.chapter = 3;
            w.AssignRole("legend_death_king", CharacterRole.Boss, "demo_necropolis");
            w.chapter = 5;
            w.AssignRole("legend_death_king", CharacterRole.Ally, "player");
            Assert.AreEqual(CharacterRole.Ally, w.CurrentRole("legend_death_king").role);
            Assert.AreEqual(3, w.roles.Count(r => r.characterId == "legend_death_king"), "history kept, no duplicate character");
            w.chapter = 4;
            Assert.AreEqual(CharacterRole.Boss, w.CurrentRole("legend_death_king").role);
            var st = new LordStanding { notoriety = 100, expeditions = 40, failedExpeditions = 35 };
            Assert.AreEqual(ThreatStage.Noticed, st.NextStage(), "escalation never skips stages");
        }
    
        [Test]
        public void LegendaryLordOwnsARealDungeonBuiltWithArchitectData()
        {
            var d = UnityEditor.AssetDatabase.LoadAssetAtPath<DomainDefinition>(U05LegendContent.Root + "Domains/domain_ash_bell.asset");
            Assert.IsNotNull(d, "run U05LegendContent.Build()");
            var lord = UnityEditor.AssetDatabase.LoadAssetAtPath<LegendaryCharacterDefinition>(U05LegendContent.Root + $"Legends/{d.lordCharacterId}.asset");
            Assert.IsNotNull(lord);
            Assert.AreEqual(d.id, lord.domainId);
            Assert.IsNotNull(cat.Boss(lord.bossDefinitionId), "the same identity can fight as a boss");
            Assert.IsFalse(lord.conceptApproved, "concepts wait for the owner");
            var l = DungeonSave.FromJson(d.layouts[0].text);
            Assert.AreEqual(lord.id, l.ownerLordId);
            Assert.IsTrue(ProgressionValidator.Validate(l, cat).CanOpen, "the lord's necropolis is a valid dungeon");
            var all = UnityEditor.AssetDatabase.FindAssets("t:LegendaryCharacterDefinition", new[] { U05LegendContent.Root + "Legends" });
            Assert.AreEqual(8, all.Length, "eight archetypes");
        }
    }
}

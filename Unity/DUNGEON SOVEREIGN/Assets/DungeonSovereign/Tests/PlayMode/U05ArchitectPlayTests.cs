using System.Collections;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Architect.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DungeonSovereign.Tests.PlayMode
{
    /// <summary>
    /// U05 acceptance in Play Mode: the dungeon is built with the player's tools (no hand-placed scene), the view is
    /// rebuilt from data, and a party of five walks every valid layout on a NavMesh baked at runtime.
    /// </summary>
    public class U05ArchitectPlayTests
    {
        ArchitectController c;

        IEnumerator Load()
        {
            var op = SceneManager.LoadSceneAsync("U05_DungeonArchitect", LoadSceneMode.Single);
            Assert.IsNotNull(op, "scene U05_DungeonArchitect missing from build settings");
            while (!op.isDone) yield return null;
            yield return null;
            c = Object.FindAnyObjectByType<ArchitectController>();
            Assert.IsNotNull(c);
            c.showUi = false;
        }

        [TearDown] public void Reset() => Time.timeScale = 1f;

        static Vector3 W(int x, int z, float dx = 0, float dz = 0) => GridMath.CellCenter(new Vector2Int(x, z)) + new Vector3(dx, 0, dz);

        bool Use(ArchitectController.Tool tool, Vector3 at, string id = null)
        {
            c.CurrentTool = tool;
            switch (tool)
            {
                case ArchitectController.Tool.Room: c.TemplateId = id; break;
                case ArchitectController.Tool.Content: c.ContentId = id; break;
                case ArchitectController.Tool.Group: c.UnitId = id; break;
                case ArchitectController.Tool.Boss: c.BossId = id; break;
            }
            return c.ClickAt(at);
        }

        IEnumerator Expedition(float timeScale, float realTimeout)
        {
            Time.timeScale = timeScale;
            c.StartExpedition();
            Assert.AreEqual(ArchitectController.Mode.Expedition, c.CurrentMode, c.LastMessage);
            float t = 0;
            yield return null;
            while (c.party.outcome == PartyRunner.Outcome.Running && t < realTimeout) { t += Time.unscaledDeltaTime; yield return null; }
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator PlayerBuildsAPlayableDungeonWithTheTools()
        {
            yield return Load();
            c.LoadDemo("empty");
            var l = c.Layout;
            Assert.AreEqual(1, l.rooms.Count);
            string entrance = l.rooms[0].id;

            // build and connect
            Assert.IsTrue(Use(ArchitectController.Tool.Room, W(0, 3), "guard_hall"), c.LastMessage);
            string hall = c.SelectedRoom;
            Assert.IsTrue(c.view.Geometry.connections.Any(k => k.Joins(entrance, hall)), "guard hall joins the entrance through matching doorways");
            int walls = c.view.walls.Count;
            Assert.Greater(walls, 10, "the view raised walls around the rooms");

            // rotate: refused where it would overlap, applied and undone in free space; demolish
            Assert.IsFalse(c.Do("Obrót", x => ArchitectOps.RotateRoom(x, c.catalog, hall)), "rotating the hall would overlap the entrance");
            Assert.AreEqual(0, c.Layout.Room(hall).rotation);
            Assert.IsTrue(Use(ArchitectController.Tool.Room, W(12, 0), "library"), c.LastMessage);
            string lib = c.SelectedRoom;
            var cellsBefore = c.view.Geometry.rooms[lib].cells.Keys.OrderBy(v => v.x * 1000 + v.y).ToList();
            Assert.IsTrue(c.Do("Obrót", x => ArchitectOps.RotateRoom(x, c.catalog, lib)), c.LastMessage);
            Assert.AreEqual(1, c.Layout.Room(lib).rotation);
            Assert.AreNotEqual(cellsBefore, c.view.Geometry.rooms[lib].cells.Keys.OrderBy(v => v.x * 1000 + v.y).ToList(), "the view follows the rotation");
            c.Undo();
            Assert.AreEqual(0, c.Layout.Room(lib).rotation);
            Assert.IsTrue(c.Do("Wyburzenie", x => ArchitectOps.Demolish(x, lib)));
            Assert.IsNull(c.Layout.Room(lib));
            Assert.IsFalse(c.view.rooms.ContainsKey(lib), "demolished room is gone from the scene");
            Assert.IsTrue(c.Do("Ulepszenie", x => ArchitectOps.UpgradeRoom(x, c.catalog, hall)), c.LastMessage);
            Assert.AreEqual(2, c.Layout.Room(hall).level);

            // corridor (two clicks) and an arena behind it
            Assert.IsTrue(Use(ArchitectController.Tool.Corridor, W(1, 6)));
            Assert.IsTrue(Use(ArchitectController.Tool.Corridor, W(1, 7)), c.LastMessage);
            string corridor = c.SelectedRoom;
            Assert.AreEqual("corridor", c.Layout.Room(corridor).templateId);
            Assert.IsTrue(Use(ArchitectController.Tool.Room, W(1, 8), "boss_arena"), c.LastMessage);
            string arena = c.SelectedRoom;
            Assert.IsTrue(c.view.Geometry.connections.Any(k => k.Joins(hall, corridor)));
            Assert.IsTrue(c.view.Geometry.connections.Any(k => k.Joins(corridor, arena)));

            // content, a group, two bosses
            Assert.IsTrue(Use(ArchitectController.Tool.Content, W(-1, 4, 0.3f), "spike_trap"), c.LastMessage);
            Assert.IsTrue(Use(ArchitectController.Tool.Content, W(2, 4), "lever_altar"), c.LastMessage);
            string lever = c.Layout.Room(hall).placements.Last().id;
            Assert.IsTrue(Use(ArchitectController.Tool.Group, W(0, 4), "skeleton_warrior"), c.LastMessage);
            Assert.IsTrue(Use(ArchitectController.Tool.Boss, W(0, 11), "ogre_warlord"), c.LastMessage);
            Assert.IsTrue(Use(ArchitectController.Tool.Boss, W(2, 11), "bone_lord"), c.LastMessage);
            Assert.AreEqual(2, c.Layout.bosses.Count, "any number of bosses");
            Assert.AreEqual(2, c.view.bossObjects.Count, "both bosses are in the scene");

            // a crypt next to the arena triggers a synergy with a visible link and new boss abilities
            var ogre = c.Layout.bosses[0];
            Assert.IsFalse(ArchitectOps.AvailableAbilities(c.Layout, c.catalog, ogre, c.view.Synergies).Any(a => a.id == "summon_dead"));
            Assert.IsTrue(Use(ArchitectController.Tool.Room, W(1, 13), "crypt"), c.LastMessage);
            string crypt = c.SelectedRoom;
            Assert.IsTrue(c.view.Synergies.Get("arena_crypt").IsActive, "arena + crypt synergy");
            Assert.IsTrue(c.view.Root.Find("SynergyLinks").Cast<Transform>().Any(t => t.name.StartsWith("arena_crypt")), "synergy link drawn");
            Assert.IsTrue(ArchitectOps.AvailableAbilities(c.Layout, c.catalog, c.Layout.bosses[0], c.view.Synergies).Any(a => a.id == "summon_dead"), "effect: new boss ability");

            // progression: guards → lever puzzle → gate to the arena opens → council of two bosses → end; optional crypt branch
            c.SelectedRoom = hall;
            var guards = c.AddNodeHere(NodeKind.MobGroups);
            var puzzle = c.AddNodeHere(NodeKind.Puzzle);
            c.Do("Zagadka", x => { var n = x.Node(puzzle.id); n.activates.Add(lever); n.unlock = new Condition(ConditionKind.NodeDone, guards.id); });
            c.SelectedRoom = arena;
            var council = c.AddNodeHere(NodeKind.Boss);
            Assert.AreEqual(2, c.Layout.Node(council.id).bossIds.Count, "council: two bosses in one encounter");
            var end = c.AddNodeHere(NodeKind.End);
            c.Do("Koniec po bossach", x => x.Node(end.id).unlock = new Condition(ConditionKind.NodeDone, council.id));
            c.SelectedRoom = crypt;
            var treasure = c.AddNodeHere(NodeKind.Treasure);
            c.Do("Opcjonalne", x => x.Node(treasure.id).required = false);
            c.Do("Krata", x => ArchitectOps.Lock(x, corridor, arena, new Condition(ConditionKind.MechanismActive, lever)));
            Assert.AreEqual(1, c.view.lockVisuals.Count, "the lock is visible as a gate");

            // reorder encounters (logic is independent of the order in the list)
            int before = c.Layout.progression.nodes.FindIndex(n => n.id == council.id);
            c.Do("Kolejność", x => ArchitectOps.MoveNode(x, council.id, -1));
            Assert.AreEqual(before - 1, c.Layout.progression.nodes.FindIndex(n => n.id == council.id));
            Assert.IsTrue(c.Report.CanOpen, string.Join("\n", c.Report.issues.Where(i => i.severity == IssueSeverity.Error)));

            // save and load
            var json = JsonUtility.ToJson(c.Layout);
            c.Save("u05_playtest");
            c.LoadDemo("linear");
            Assert.IsTrue(c.Load("u05_playtest"), c.LastMessage);
            Assert.AreEqual(json, JsonUtility.ToJson(c.Layout), "save/load restores the same dungeon");

            // expedition: the party walks it, solves the lever and opens the gate
            yield return Expedition(4f, 60f);
            Assert.AreEqual(PartyRunner.Outcome.Cleared, c.party.outcome, string.Join("\n", c.party.log));
            var order = c.party.visitedNodes;
            Assert.Less(order.IndexOf(puzzle.id), order.IndexOf(council.id), "the gate opens only after the puzzle");
            var gate = c.view.lockVisuals.Values.Single().Single();
            Assert.IsFalse(gate.GetComponent<UnityEngine.AI.NavMeshObstacle>().enabled, "opened gate no longer blocks the NavMesh");
            System.IO.File.Delete(c.SavePath("u05_playtest"));
        }

        [UnityTest]
        public IEnumerator PartyClearsTheSmallLinearDungeon()
        {
            yield return Load();
            c.LoadDemo("linear");
            Assert.IsTrue(c.Report.CanOpen);
            yield return Expedition(4f, 60f);
            Assert.AreEqual(PartyRunner.Outcome.Cleared, c.party.outcome, string.Join("\n", c.party.log));
            Assert.AreEqual(5, c.party.heroes.Count, "tank, healer, melee, ranged, caster");
            Assert.IsTrue(c.Layout.progression.nodes.All(n => c.party.visitedNodes.Contains(n.id)));
        }

        [UnityTest]
        public IEnumerator PartyClearsTheNecropolisThroughTheSecretPassage()
        {
            yield return Load();
            c.LoadDemo("necropolis");
            Assert.IsTrue(c.Report.CanOpen);
            Assert.GreaterOrEqual(c.Layout.bosses.Count, 3);
            yield return Expedition(5f, 180f);   // real-time guard only: PartyRunner caps the game step, a slow frame rate runs slower, not differently
            Assert.AreEqual(PartyRunner.Outcome.Cleared, c.party.outcome, string.Join("\n", c.party.log));
            var puzzle = c.Layout.progression.nodes.First(n => n.kind == NodeKind.Puzzle);
            var vault = c.Layout.progression.nodes.First(n => n.kind == NodeKind.Treasure && !n.required);
            Assert.Less(c.party.visitedNodes.IndexOf(puzzle.id), c.party.visitedNodes.IndexOf(vault.id), "the vault behind the secret wall is reached after the puzzle");
        }
    }
}

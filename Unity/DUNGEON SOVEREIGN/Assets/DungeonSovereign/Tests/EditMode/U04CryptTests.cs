using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Dungeon;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U04 crypt kit: module contract, grid snapping, collisions, walk route and camera cutaway.</summary>
    public sealed class U04CryptTests
    {
        const int WallMask = 1 << U04CryptBuilder.WallLayer;
        const int FloorMask = 1 << U04CryptBuilder.FloorLayer;

        static void OpenDemo()
        {
            if (EditorSceneManager.GetActiveScene().path != U04CryptBuilder.Scene)
                EditorSceneManager.OpenScene(U04CryptBuilder.Scene, OpenSceneMode.Single);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void EveryKitPieceHasAPrefabWithModuleDataAndBakedMaterial()
        {
            var ids = U04CryptBuilder.KitIds().ToList();
            Assert.GreaterOrEqual(ids.Count, 31, "kit pieces");
            foreach (var id in ids)
            {
                var pf = U04CryptBuilder.Prefab(id);
                Assert.IsNotNull(pf, id);
                var m = pf.GetComponent<DungeonModule>();
                Assert.IsNotNull(m, id);
                StringAssert.StartsWith("U04-CRYPT-", m.assetId, id);
                var mats = pf.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).ToList();
                Assert.IsTrue(mats.All(x => x != null), id + ": missing material slot");
                Assert.IsTrue(mats.Any(x => x.name == "M_U04_" + id && x.GetTexture("_BaseMap") != null && x.GetTexture("_BumpMap") != null),
                              id + ": baked albedo + normal material");
            }
        }

        [Test]
        public void KitPiecesHaveGridDimensions()
        {
            Bounds B(string id)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(U04CryptBuilder.Prefab(id));
                var b = U04CryptBuilder.LocalBounds(go);
                Object.DestroyImmediate(go);
                return b;
            }
            foreach (var id in new[] { "FLOOR_A", "FLOOR_B", "FLOOR_C", "FLOOR_GRATE", "TRAP_SPIKE", "TRAP_RUNE" })
            {
                var b = B(id);
                Assert.AreEqual(2f, b.size.x, 0.03f, id + " x"); Assert.AreEqual(2f, b.size.z, 0.03f, id + " z");
                if (!id.StartsWith("TRAP")) Assert.AreEqual(0f, b.max.y, 0.04f, id + " walkable top at 0");
                Assert.AreEqual(0f, b.center.x, 0.02f, id + " pivot"); Assert.AreEqual(0f, b.center.z, 0.02f, id + " pivot");
            }
            foreach (var id in new[] { "WALL_A", "WALL_B", "WALL_NICHE" })
            {
                var b = B(id);
                Assert.AreEqual(2f, b.size.x, 0.12f, id + " length");
                Assert.That(b.max.y, Is.InRange(4.95f, 5.3f), id + " height");
                Assert.That(b.min.y, Is.InRange(-0.02f, 0.02f), id + " base at floor level");
                Assert.AreEqual(0f, b.center.z, 0.12f, id + " centred on the cell edge");
            }
            var raised = B("FLOOR_RAISED"); Assert.AreEqual(1.2f, raised.max.y, 0.04f, "raised floor top");
            var stairs = B("STAIRS"); Assert.That(stairs.max.y, Is.InRange(1.19f, 1.9f), "stairs reach the raised floor (cheek caps above)");
        }

        [Test]
        public void DemoModulesSnapToTheGrid()
        {
            OpenDemo();
            var mods = Object.FindObjectsByType<DungeonModule>();
            Assert.Greater(mods.Length, 300);
            var grid = mods.Where(m => m.category is not (ModuleCategory.Prop or ModuleCategory.WallProp or ModuleCategory.Column or ModuleCategory.Arch)).ToList();
            var off = grid.Where(m => !DungeonGrid.IsSnapped(m.transform, m)).Select(m => $"{m.name}@{m.transform.position}").ToList();
            Assert.IsEmpty(off, "off-grid modules: " + string.Join(", ", off.Take(10)));
        }

        [Test]
        public void SnapRuleMatchesTheStandard()
        {
            Assert.AreEqual(new Vector3(4, 0, -2), DungeonGrid.Snap(new Vector3(4.3f, 0, -2.4f), 0, ModuleCategory.Floor, Vector2Int.one));
            Assert.AreEqual(new Vector3(3, 0, 5), DungeonGrid.Snap(new Vector3(2.6f, 0, 5.3f), 0, ModuleCategory.Corner, Vector2Int.zero));
            Assert.AreEqual(new Vector3(4, 0, 5), DungeonGrid.Snap(new Vector3(4.2f, 0, 4.6f), 0, ModuleCategory.Wall, new Vector2Int(1, 0)));
            Assert.AreEqual(new Vector3(5, 0, 4), DungeonGrid.Snap(new Vector3(4.6f, 0, 4.2f), 90, ModuleCategory.Wall, new Vector2Int(1, 0)));
            Assert.AreEqual(new Vector3(1, 0, 7), DungeonGrid.Snap(new Vector3(1.4f, 0, 6.8f), 0, ModuleCategory.Passage, new Vector2Int(2, 0)));
        }

        [Test]
        public void PassagesAreOpenAndWallsBlock()
        {
            OpenDemo();
            var mods = Object.FindObjectsByType<DungeonModule>();
            int gated = 0;
            foreach (var m in mods.Where(m => m.category is ModuleCategory.Passage or ModuleCategory.Portal))
            {
                var t = m.transform;
                var from = t.position + t.forward * 2.5f + Vector3.up * 1.5f;
                bool closed = Gated(mods, m);
                if (closed) gated++;
                Assert.AreEqual(closed, Physics.Raycast(from, -t.forward, 5f, WallMask | 1, QueryTriggerInteraction.Ignore),
                                $"{m.name} at {t.position} must be {(closed ? "blocked by its closed gate" : "open")}");
            }
            Assert.AreEqual(1, gated, "the demo has one closed gate");
            int blocked = 0, walls = 0;
            foreach (var m in mods.Where(m => m.category == ModuleCategory.Wall && !m.assetId.EndsWith("RUIN")))
            {
                walls++;
                var t = m.transform;
                if (Physics.Raycast(t.position + t.forward * 1.5f + Vector3.up * 1.5f, -t.forward, 3f, WallMask)) blocked++;
            }
            Assert.AreEqual(walls, blocked, "every intact wall blocks a ray at chest height");
        }

        static bool Gated(DungeonModule[] all, DungeonModule passage) =>
            all.Any(g => g.category == ModuleCategory.Gate && Vector3.Distance(g.transform.position, passage.transform.position) < 0.01f);

        [Test]
        public void PropsDoNotIntersectWallsOrStairs()
        {
            OpenDemo();
            var bad = new System.Collections.Generic.List<string>();
            foreach (var m in Object.FindObjectsByType<DungeonModule>().Where(m => m.category == ModuleCategory.Prop && !m.assetId.EndsWith("RUBBLE")))   // rubble is heaped against ruins on purpose
            {
                var b = U04CryptBuilder.LocalBounds(m.gameObject); b.center += m.transform.position;
                b.Expand(new Vector3(-0.06f, 0f, -0.06f));                        // tolerance: touching is fine
                var c = b.center; c.y = Mathf.Max(b.min.y + 0.35f, c.y);
                var e = new Vector3(b.extents.x, Mathf.Min(b.extents.y, 0.3f), b.extents.z);
                foreach (var col in Physics.OverlapBox(c, e, Quaternion.identity, WallMask | FloorMask, QueryTriggerInteraction.Ignore))
                {
                    var mod = col.GetComponentInParent<DungeonModule>();
                    if (mod == null || mod.category is ModuleCategory.Floor or ModuleCategory.Trap or ModuleCategory.Dais) continue;
                    bad.Add($"{m.name}@{m.transform.position} x {mod.name}@{mod.transform.position}");
                }
            }
            Assert.IsEmpty(bad, string.Join("; ", bad.Distinct().Take(10)));
        }

        [Test]
        public void OgreCapsuleFitsThroughEveryPassage()
        {
            OpenDemo();
            const float r = 0.6f, h = 2.6f;   // U03F ogre: tallest base
            var all = Object.FindObjectsByType<DungeonModule>();
            foreach (var m in all.Where(m => m.category is ModuleCategory.Passage or ModuleCategory.Portal && !Gated(all, m)))
            {
                var p = m.transform.position;
                Assert.IsFalse(Physics.CheckCapsule(p + Vector3.up * (r + 0.05f), p + Vector3.up * (h - r), r, WallMask | 1, QueryTriggerInteraction.Ignore),
                               $"{m.name} at {p} blocks a 2.6 m tall, 1.2 m wide unit");
            }
        }

        [Test]
        public void PartyCanWalkFromTheEntranceToTheBossChamber()
        {
            OpenDemo();
            var route = new[] { new Vector3(0, 0, -4), new Vector3(0, 0, 1), new Vector3(1.6f, 0, 5), new Vector3(1.6f, 0, 9), new Vector3(1.6f, 0, 13),
                                new Vector3(1.6f, 0, 17), new Vector3(1.6f, 0, 20), new Vector3(1.6f, 0, 23), new Vector3(1, 0, 26) };
            foreach (var p in route)
            {
                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 6f, FloorMask), $"floor under {p}");
                Assert.AreEqual(0f, hit.point.y, 0.06f, $"walkable height at {p}");
            }
            const float r = 0.45f;
            for (int i = 0; i + 1 < route.Length; i++)
            {
                var a = route[i] + Vector3.up * (r + 0.1f); var d = route[i + 1] - route[i];
                Assert.IsFalse(Physics.CapsuleCast(a, a + Vector3.up * 1.2f, r, d.normalized, d.magnitude, WallMask | 1, QueryTriggerInteraction.Ignore),
                               $"route blocked between {route[i]} and {route[i + 1]}");
            }
        }

        [Test]
        public void CutawayHidesOnlyWallsBetweenCameraAndFocus()
        {
            OpenDemo();
            var cam = Camera.main;
            var ctrl = cam.GetComponent<StrategyCameraController>();
            var cut = cam.GetComponent<WallCutaway>();
            ctrl.pivot = new Vector3(1, 0, 29); ctrl.yaw = 205; ctrl.pitch = 48; ctrl.distance = 24; ctrl.SnapNow();
            cut.cutaway = true; cut.Apply();
            Assert.Greater(cut.Hidden, 0, "near walls hide");
            var shadowOnly = DungeonModule.Occluders.Count(m => m.GetComponentInChildren<Renderer>().shadowCastingMode == ShadowCastingMode.ShadowsOnly);
            Assert.AreEqual(cut.Hidden, shadowOnly);
            Assert.Less(cut.Hidden, DungeonModule.Occluders.Count / 3, "far walls stay visible");
            cut.cutaway = false; cut.Apply();
            Assert.AreEqual(0, cut.Hidden);
        }

        [Test]
        public void CameraHasNoArtificialZoomLimitAndFullYaw()
        {
            OpenDemo();
            var ctrl = Camera.main.GetComponent<StrategyCameraController>();
            Assert.LessOrEqual(ctrl.minDistance, 1f, "close view reaches the characters");
            Assert.GreaterOrEqual(ctrl.maxDistance, 80f, "strategic view sees the whole crypt");
            ctrl.yaw = 350; ctrl.SnapNow(); ctrl.yaw += 30; ctrl.SnapNow();
            Assert.AreEqual(20f, ctrl.yaw, 0.01f, "yaw wraps through 360 degrees");
        }
    }
}

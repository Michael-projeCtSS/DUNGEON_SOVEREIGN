using System.Collections.Generic;
using DungeonSovereign.Cameras;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP029: semantic occlusion — walkable architecture never hides, walls/roofs do, with stable hysteresis.</summary>
    public class U09OcclusionTests
    {
        readonly List<GameObject> made = new();
        GameObject root; OcclusionFader fader; Transform focus;

        [SetUp]
        public void Setup()
        {
            root = Track(new GameObject("Arch"));
            focus = Track(new GameObject("Focus")).transform;
            var cam = Track(new GameObject("Cam"));
            fader = cam.AddComponent<OcclusionFader>();
            fader.focus = focus; fader.roots = new[] { root.transform };
            // 2.5D camera: 20 m from the focus, pitched down, looking along +Z
            focus.position = Vector3.zero;
            cam.transform.position = new Vector3(0, 17f, -12f);
        }

        [TearDown]
        public void TearDown() { foreach (var g in made) if (g) Object.DestroyImmediate(g); made.Clear(); }

        GameObject Track(GameObject g) { made.Add(g); return g; }

        Renderer Block(string name, Vector3 center, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Track(g); g.name = name; g.transform.SetParent(root.transform);
            g.transform.position = center; g.transform.localScale = size;
            return g.GetComponent<Renderer>();
        }

        void Step(float seconds) { for (float t = 0; t < seconds; t += 0.05f) fader.Apply(0.05f); }

        static bool Hidden(Renderer r) => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly;

        [Test]
        public void ClassifiesModulesByNameAndGeometry()
        {
            Assert.AreEqual(OcclusionKind.Stairs, OcclusionFader.Classify(Block("PF_NK_Stairs16", Vector3.zero, Vector3.one * 4)));
            Assert.AreEqual(OcclusionKind.Floor, OcclusionFader.Classify(Block("PF_NK_Floor8", Vector3.zero, Vector3.one * 4)));
            Assert.AreEqual(OcclusionKind.Bridge, OcclusionFader.Classify(Block("PF_NK_BridgeArch16", Vector3.zero, Vector3.one * 4)));
            Assert.AreEqual(OcclusionKind.WalkablePlatform, OcclusionFader.Classify(Block("Gate_Terrace", Vector3.zero, Vector3.one * 4)));
            Assert.IsTrue(OcclusionClass.AlwaysVisible(OcclusionFader.Classify(Block("Hall_StairLanding", Vector3.zero, Vector3.one * 4))));
            Assert.IsTrue(OcclusionClass.AlwaysVisible(OcclusionFader.Classify(Block("Flight2_Base", Vector3.zero, Vector3.one * 4))));
            Assert.AreEqual(OcclusionKind.Roof, OcclusionFader.Classify(Block("PF_NK_Vault24x8", Vector3.zero, Vector3.one * 4)));
            Assert.AreEqual(OcclusionKind.Pillar, OcclusionFader.Classify(Block("PF_NK_Pier24", Vector3.zero, Vector3.one * 4)));
            Assert.AreEqual(OcclusionKind.Wall, OcclusionFader.Classify(Block("PF_NK_WallWindow", Vector3.zero, Vector3.one * 4)));
            Assert.AreEqual(OcclusionKind.WalkablePlatform, OcclusionFader.Classify(Block("Slab", Vector3.zero, new Vector3(6, 0.4f, 6))));
            Assert.AreEqual(OcclusionKind.Decoration, OcclusionFader.Classify(Block("Statue", Vector3.zero, new Vector3(2, 5, 2))));
            var explicitWall = Block("PF_NK_Stairs_Mixed", Vector3.zero, Vector3.one * 4);
            explicitWall.gameObject.AddComponent<OcclusionClass>().kind = OcclusionKind.Wall;
            Assert.AreEqual(OcclusionKind.Wall, OcclusionFader.Classify(explicitWall), "the component overrides the name");
        }

        [Test]
        public void StairsAndFloorsStayVisibleAtTheFootOfAFlight()
        {
            // the party at the foot of a 6 m flight that rises toward the camera side and the far side
            var stairsUp = Block("PF_NK_Stairs16", new Vector3(0, 3f, -5f), new Vector3(12, 6, 10));
            var stairsAhead = Block("PF_NK_Stairs16", new Vector3(0, 3f, 6f), new Vector3(12, 6, 10));
            var floor = Block("PF_NK_Floor8", new Vector3(0, -0.1f, 0), new Vector3(16, 0.2f, 16));
            var bridge = Block("PF_NK_BridgeArch16", new Vector3(0, 4f, -6f), new Vector3(8, 8, 16));
            var wall = Block("PF_NK_WallSolid", new Vector3(0, 6f, -6f), new Vector3(10, 12, 0.6f));
            fader.Collect();
            Step(0.5f);
            Assert.IsFalse(Hidden(stairsUp), "stairs between camera and party are walkable — never hidden");
            Assert.IsFalse(Hidden(stairsAhead));
            Assert.IsFalse(Hidden(floor));
            Assert.IsFalse(Hidden(bridge));
            Assert.IsTrue(Hidden(wall), "a tall wall in the sight line is hidden");
        }

        [Test]
        public void RoofAboveIsHiddenAndDecorationOnlyOnRealOcclusion()
        {
            var vault = Block("PF_NK_Vault16", new Vector3(0, 14f, 4f), new Vector3(16, 4, 16));
            var statueAside = Block("Statue", new Vector3(5.5f, 2.5f, -3f), new Vector3(1.6f, 5, 1.6f));
            var statueInLine = Block("Statue", new Vector3(0, 5f, -4.5f), new Vector3(1.6f, 4, 1.6f));
            var pillarAside = Block("PF_NK_Pier24", new Vector3(4f, 6f, -3f), new Vector3(1.6f, 12, 1.6f));
            fader.Collect();
            Step(0.5f);
            Assert.IsTrue(Hidden(vault), "the vault over the party is hidden");
            Assert.IsFalse(Hidden(statueAside), "decoration beside the sight line stays");
            Assert.IsTrue(Hidden(statueInLine), "decoration crossing the sight line hides");
            Assert.IsFalse(Hidden(pillarAside), "a pillar outside the narrow pillar corridor stays");
        }

        [Test]
        public void HysteresisPreventsBlinking()
        {
            var wall = Block("PF_NK_WallSolid", new Vector3(0, 6f, -6f), new Vector3(10, 12, 0.6f));
            fader.Collect();
            fader.Apply(0.05f);
            Assert.IsFalse(Hidden(wall), "not hidden on the very first frame (hide delay)");
            Step(0.3f);
            Assert.IsTrue(Hidden(wall));
            // the focus walks aside until the wall just leaves the corridor: the margin keeps it hidden
            focus.position = new Vector3(7.1f, 0, 0);   // plain corridor reaches x 6.75, the show margin 7.5
            fader.transform.position = focus.position + new Vector3(0, 17f, -12f);
            Step(1f);
            Assert.IsTrue(Hidden(wall), "inside the show margin the wall stays hidden");
            // alternate in/out of the plain corridor every frame: the state must not flip
            int flips = 0; bool last = Hidden(wall);
            for (int i = 0; i < 40; i++)
            {
                float x = i % 2 == 0 ? 0f : 9f;
                focus.position = new Vector3(x, 0, 0); fader.transform.position = focus.position + new Vector3(0, 17f, -12f);
                fader.Apply(0.05f);
                if (Hidden(wall) != last) { flips++; last = Hidden(wall); }
            }
            Assert.LessOrEqual(flips, 1, "frame-by-frame oscillation must not make the wall blink");
            // clearly away for longer than the show delay → visible again
            focus.position = new Vector3(20f, 0, 0); fader.transform.position = focus.position + new Vector3(0, 17f, -12f);
            Step(1f);
            Assert.IsFalse(Hidden(wall));
        }

        [Test]
        public void ClimbingStairsDoesNotFlipTheCeiling()
        {
            var vault = Block("PF_NK_Vault16", new Vector3(0, 13f, 0), new Vector3(16, 4, 16));   // bottom at 11 m
            fader.Collect();
            Step(0.5f);
            Assert.IsTrue(Hidden(vault));
            // climb 6 m in 0.2 m steps, one step per frame: the ceiling threshold crosses but the state must not chatter
            int flips = 0; bool last = Hidden(vault);
            for (int i = 0; i <= 30; i++)
            {
                focus.position = new Vector3(0, i * 0.2f, 0); fader.transform.position = focus.position + new Vector3(0, 17f, -12f);
                fader.Apply(0.05f);
                if (Hidden(vault) != last) { flips++; last = Hidden(vault); }
            }
            Assert.LessOrEqual(flips, 1);
        }
    }
}

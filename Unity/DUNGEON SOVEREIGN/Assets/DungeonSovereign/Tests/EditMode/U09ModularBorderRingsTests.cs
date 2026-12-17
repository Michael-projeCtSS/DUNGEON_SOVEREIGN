using System.Collections.Generic;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U09-CP057: ModularOutfit.borderRings keeps rings of a covered region along its border (no gap under plates).</summary>
    public sealed class U09ModularBorderRingsTests
    {
        GameObject go;

        // a strip of 6 rows x 1 column of quads (2 triangles each); rows 0-2 = submesh 0 (skin), rows 3-5 = submesh 1
        // (covered by the piece). Vertices are split per submesh like a UV seam, so the border is found by position.
        static Mesh Strip()
        {
            var v = new List<Vector3>(); var s0 = new List<int>(); var s1 = new List<int>();
            for (int sub = 0; sub < 2; sub++)
            {
                int b = v.Count;
                for (int r = 0; r <= 3; r++) { v.Add(new Vector3(0, sub * 3 + r, 0)); v.Add(new Vector3(1, sub * 3 + r, 0)); }
                var t = sub == 0 ? s0 : s1;
                for (int r = 0; r < 3; r++) { int a = b + r * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            }
            var m = new Mesh(); m.SetVertices(v); m.subMeshCount = 2; m.SetTriangles(s0, 0); m.SetTriangles(s1, 1);
            return m;
        }

        ModularOutfit Make(int rings)
        {
            go = new GameObject("hero");
            var smr = go.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = Strip();
            var o = go.AddComponent<ModularOutfit>();
            o.body = smr; o.borderRings = rings;
            o.pieces.Add(new ModularOutfit.Piece { id = "CUIRASS", coveredSubmeshes = new[] { 1 }, equipped = true });
            o.Apply();
            return o;
        }

        [TearDown] public void TearDown() { if (go) Object.DestroyImmediate(go); }

        [Test]
        public void NoRings_HidesTheWholeCoveredRegion()
        {
            var o = Make(0);
            Assert.That(o.VisibleBodyTriangles, Is.EqualTo(6));
        }

        [TestCase(1, 8)]
        [TestCase(2, 10)]
        [TestCase(4, 12)]          // the whole covered region at most
        public void Rings_KeepRowsAlongTheBorder(int rings, int expected)
        {
            var o = Make(rings);
            Assert.That(o.VisibleBodyTriangles, Is.EqualTo(expected));
        }

        [Test]
        public void Unequipped_ShowsEverything_RegardlessOfRings()
        {
            var o = Make(2);
            o.Unequip("CUIRASS");
            Assert.That(o.VisibleBodyTriangles, Is.EqualTo(12));
        }
    }
}

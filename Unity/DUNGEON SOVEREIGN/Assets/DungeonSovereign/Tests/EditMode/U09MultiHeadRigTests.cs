using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>Two-headed rig: the shared head keeps a fraction of the turn, each head gets the rest around its own pivot.</summary>
    public class U09MultiHeadRigTests
    {
        [Test]
        public void HeadsKeepTheAnimatedWorldOrientationWhileTheSharedHeadTurnsLess()
        {
            var root = new GameObject("ogre"); var main = new GameObject("Head").transform; main.SetParent(root.transform);
            var l = new GameObject("HeadL_twin").transform; l.SetParent(main); l.localPosition = new Vector3(-0.2f, 0.15f, 0);
            var r = new GameObject("HeadR_twin").transform; r.SetParent(main); r.localPosition = new Vector3(0.2f, 0.2f, 0);
            try
            {
                var rig = root.AddComponent<MultiHeadRig>(); rig.mainHead = main; rig.heads = new[] { l, r }; rig.desyncYaw = rig.desyncPitch = 0; rig.Bind();
                var turn = Quaternion.Euler(20, 50, 0);
                main.localRotation = turn;                                   // what the Animator wrote
                var expected = l.rotation;                                   // world orientation of a head under the full turn
                rig.Apply(0);
                Assert.Less(Quaternion.Angle(Quaternion.identity, main.localRotation), Quaternion.Angle(Quaternion.identity, turn) * 0.5f);
                Assert.Less(Quaternion.Angle(expected, l.rotation), 0.01f);
                Assert.Less(Quaternion.Angle(expected, r.rotation), 0.01f);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}

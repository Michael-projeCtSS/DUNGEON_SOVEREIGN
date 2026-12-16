using System.Linq;
using DungeonSovereign.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// CP044 VIS-D/E: the class presentation is data only (Resources), off by default, and every entry points at a slice
    /// hero prefab and at existing U07 kit weapons. Clips may be absent on a machine without the local Mixamo library;
    /// the runtime then keeps the shared clip, so they are not asserted here.
    public sealed class U09ClassLoadoutTests
    {
        [Test]
        public void LoadoutsAreOffByDefaultAndPointAtRealAssets()
        {
            Assert.IsFalse(ClassLoadouts.On, "class presentation must start off (art not approved)");
            var a = Resources.Load<ClassLoadouts>(ClassLoadouts.ResourcePath);
            Assert.IsNotNull(a, "Resources/Presentation/ClassLoadouts.asset");
            Assert.AreEqual(4, a.entries.Count, "healer, rogue, hunter, mage (tank keeps the Codex kit)");
            foreach (var e in a.entries)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/{e.prefabKey}.prefab"), e.prefabKey);
                Assert.IsTrue(e.weapons.Count > 0 && e.weapons.All(w => w.model && w.material), e.set + " weapons");
                Assert.IsTrue(e.clips.All(c => !string.IsNullOrEmpty(c.baseClip)), e.set + " clip keys");
            }
        }
    }
}

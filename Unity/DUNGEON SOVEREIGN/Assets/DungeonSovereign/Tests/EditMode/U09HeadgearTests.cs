using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U09 global equipment standard: headgear is an independent rigid mesh on the Head socket with
    /// equip / unequip / swap, clipping parts swap to compressed variants, and the visor turns about its hinge.</summary>
    public sealed class U09HeadgearTests
    {
        GameObject root, helmA, helmB, hair, hairShort;
        Transform head;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Hero");
            var hips = new GameObject("Hips").transform; hips.SetParent(root.transform);
            var neck = new GameObject("mixamorig:Neck").transform; neck.SetParent(hips); neck.localPosition = Vector3.up * 1.5f;
            head = new GameObject("mixamorig:Head").transform; head.SetParent(neck); head.localPosition = Vector3.up * 0.1f;
            hair = new GameObject("Hair_Full"); hair.transform.SetParent(head);
            hairShort = new GameObject("Hair_UnderHelmet"); hairShort.transform.SetParent(head); hairShort.SetActive(false);
            helmA = Helmet("Helm_A");
            helmB = Helmet("Helm_B");
        }

        static GameObject Helmet(string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            return go;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var g in new[] { root, helmA, helmB }) if (g != null) Object.DestroyImmediate(g);
        }

        HeadgearMount Mount()
        {
            var m = root.AddComponent<HeadgearMount>();
            m.conflicts.Add(new HeadgearMount.Conflict { full = hair, underHeadgear = hairShort, region = BodyCoverage.Hair });
            return m;
        }

        [Test]
        public void EquipUnequipSwapKeepsOneRigidHelmetOnTheHeadSocket()
        {
            var m = Mount();
            var a = m.Equip(helmA, BodyCoverage.Hair);
            Assert.IsTrue(m.IsWorn);
            Assert.AreEqual(head, a.transform.parent.parent, "helmet sits on a socket under the Head bone");
            Assert.IsFalse(hair.activeSelf, "full hair hidden under the helmet");
            Assert.IsTrue(hairShort.activeSelf, "compressed hair shown under the helmet");

            var previous = m.Swap(helmB, BodyCoverage.Hair);
            Assert.AreEqual(helmA, previous);
            Assert.AreEqual(helmB, m.CurrentPrefab);
            Assert.AreEqual(1, a == null ? 1 : 0, "old helmet instance destroyed");
            Assert.AreEqual(1, m.Socket().childCount);

            m.Unequip();
            Assert.IsFalse(m.IsWorn);
            Assert.AreEqual(0, m.Socket().childCount);
            Assert.IsTrue(hair.activeSelf, "head and hair visible again without the helmet");
            Assert.IsFalse(hairShort.activeSelf);
        }

        [Test]
        public void HelmetFollowsTheHeadBoneOneToOne()
        {
            var m = Mount();
            var h = m.Equip(helmA, BodyCoverage.Hair).transform;
            var before = head.InverseTransformPoint(h.TransformPoint(new Vector3(0.1f, 0.2f, 0.3f)));
            head.localRotation = Quaternion.Euler(25, 40, 10);    // head turn + tilt
            var after = head.InverseTransformPoint(h.TransformPoint(new Vector3(0.1f, 0.2f, 0.3f)));
            Assert.Less((after - before).magnitude, 1e-5f, "a rigid helmet never moves relative to the head");
        }

        [Test]
        public void SkinnedOrClothHeadgearFailsTheRigidCheck()
        {
            Assert.IsTrue(HeadgearMount.IsRigid(helmA, out _));
            var skinned = new GameObject("SkinnedHelm");
            skinned.AddComponent<SkinnedMeshRenderer>();
            Assert.IsFalse(HeadgearMount.IsRigid(skinned, out var reason));
            StringAssert.Contains("Skinned", reason);
            Object.DestroyImmediate(skinned);
        }

        [Test]
        public void VisorTurnsAboutItsHingeWithoutDeforming()
        {
            var pivot = new GameObject("VisorPivot");
            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.transform.SetParent(pivot.transform);
            visor.transform.localPosition = new Vector3(0, -0.05f, 0.12f);
            var hinge = pivot.AddComponent<VisorHinge>();
            hinge.axis = Vector3.right;
            hinge.openAngle = -70f;
            var scale = visor.transform.lossyScale;
            hinge.SetOpen(1f);
            Assert.AreEqual(70f, Quaternion.Angle(Quaternion.identity, pivot.transform.localRotation), 0.01f);
            Assert.IsTrue(hinge.IsOpen);
            Assert.AreEqual(scale, visor.transform.lossyScale, "visor keeps its shape");
            hinge.SetOpen(0f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, pivot.transform.localRotation), 0.01f);
            Object.DestroyImmediate(pivot);
        }
    }
}

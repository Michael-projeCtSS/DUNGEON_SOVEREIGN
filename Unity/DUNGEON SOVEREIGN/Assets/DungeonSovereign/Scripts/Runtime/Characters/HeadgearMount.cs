using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>Equipment geometry class (docs/CHARACTER_GEOMETRY_STANDARD.md · EQ). Each class has its own
    /// integration: RIGID follows one bone or socket and never deforms, SKINNED is weighted to the skeleton,
    /// CLOTH is simulated (Unity Cloth / CapeClothRig).</summary>
    public enum EquipmentRigidity
    {
        Rigid = 0,      // helmets, crowns, masks, rigid pauldrons, plates, shields, weapons, buckles, ornaments
        Skinned = 1,    // fitted clothes, leather armour, elastic parts
        Cloth = 2,      // capes, robes, tabards, hanging cloth
    }

    /// <summary>
    /// Headgear slot of one character (helmet, crown, mask, hard hood). The headgear is an independent rigid mesh
    /// parented to the Head socket: it follows the head bone 1:1, so the metal never bends with the neck or the
    /// face. Equip / Unequip / Swap at runtime; appearance parts that would clip (hair, beard tips, ears, horns)
    /// are hidden or replaced by compressed variants while the headgear is worn.
    /// </summary>
    public sealed class HeadgearMount : MonoBehaviour
    {
        [Serializable]
        public struct Conflict
        {
            [Tooltip("Shown without headgear (full hair, horns, long ears).")]
            public GameObject full;
            [Tooltip("Shown with headgear (hair compressed under the helmet). Empty: the part is hidden.")]
            public GameObject underHeadgear;
            [Tooltip("Which coverage flag of the headgear triggers the swap.")]
            public BodyCoverage region;
        }

        [Tooltip("Head socket (created under the Head bone by AttachmentSockets when empty).")]
        public Transform socket;
        [Tooltip("Headgear prefab worn on start. Empty = bare head.")]
        public GameObject startHeadgear;
        [Tooltip("Regions covered by the current headgear (hair, facial hair, ears).")]
        public BodyCoverage covers = BodyCoverage.Hair | BodyCoverage.Ears;
        public List<Conflict> conflicts = new();

        public GameObject Current { get; private set; }
        public GameObject CurrentPrefab { get; private set; }
        public bool IsWorn => Current != null;
        public event Action<HeadgearMount> Changed;

        void Awake()
        {
            if (startHeadgear != null && Current == null) Equip(startHeadgear, covers);
            else ApplyConflicts();
        }

        /// <summary>Resolve the socket from AttachmentSockets / Animator when it was not assigned.</summary>
        public Transform Socket()
        {
            if (socket != null) return socket;
            var animator = GetComponentInChildren<Animator>();
            var sockets = GetComponent<AttachmentSockets>();
            if (sockets == null) sockets = gameObject.AddComponent<AttachmentSockets>();
            socket = sockets.Get(AttachmentPoint.Head, b =>
                animator != null && animator.isHuman ? animator.GetBoneTransform(b) : FindBone(transform, CharacterInstance.HumanBoneName(b)));
            return socket;
        }

        /// <summary>Wear <paramref name="prefab"/>; returns the spawned instance.</summary>
        public GameObject Equip(GameObject prefab, BodyCoverage coverage)
        {
            Unequip(false);
            var s = Socket();
            if (prefab == null || s == null) { ApplyConflicts(); Changed?.Invoke(this); return null; }
            Current = Instantiate(prefab, s, false);
            Current.name = prefab.name;
            CurrentPrefab = prefab;
            covers = coverage;
            ApplyConflicts();
            Changed?.Invoke(this);
            return Current;
        }

        public GameObject Equip(GameObject prefab) => Equip(prefab, covers);

        /// <summary>Take the headgear off; the head, hair and ears underneath are shown again.</summary>
        public void Unequip() => Unequip(true);

        void Unequip(bool notify)
        {
            if (Current != null)
            {
                if (Application.isPlaying) Destroy(Current); else DestroyImmediate(Current);
            }
            Current = null;
            CurrentPrefab = null;
            if (!notify) return;
            ApplyConflicts();
            Changed?.Invoke(this);
        }

        /// <summary>Replace the worn headgear; returns the prefab taken off (null if bare-headed).</summary>
        public GameObject Swap(GameObject prefab, BodyCoverage coverage)
        {
            var previous = CurrentPrefab;
            Equip(prefab, coverage);
            return previous;
        }

        void ApplyConflicts()
        {
            foreach (var c in conflicts)
            {
                bool hidden = IsWorn && (covers & c.region) != 0;
                if (c.full != null) c.full.SetActive(!hidden);
                if (c.underHeadgear != null) c.underHeadgear.SetActive(hidden);
            }
        }

        /// <summary>QA: a headgear prefab is RIGID only if it has no skinned renderer and no cloth.</summary>
        public static bool IsRigid(GameObject prefab, out string reason)
        {
            reason = "";
            if (prefab == null) { reason = "missing prefab"; return false; }
            if (prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) { reason = "SkinnedMeshRenderer (bends with the rig)"; return false; }
            if (prefab.GetComponentInChildren<Cloth>(true) != null) { reason = "Cloth component"; return false; }
            if (prefab.GetComponentInChildren<MeshRenderer>(true) == null) { reason = "no MeshRenderer"; return false; }
            return true;
        }

        static Transform FindBone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name || t.name.EndsWith(":" + name, StringComparison.Ordinal)) return t;
            return null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Characters;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSovereign.Presentation
{
    /// <summary>
    /// VIS-D/E (U09 CP044, OPERATION VISUAL OVERHAUL): class presentation for the vertical-slice heroes without touching
    /// the Character Factory's assets. Existing U07 kit weapons (their own meshes, modelled at the grip origin) are
    /// attached to <see cref="AttachmentSockets"/> at runtime, and class clips already in the project replace the shared
    /// hero controller's clips through a runtime <see cref="AnimatorOverrideController"/> (same states, same events -
    /// combat logic and timing untouched). Off by default (art not approved): F6 toggles it live; removing restores the
    /// original controller and destroys the attached meshes.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Class Loadouts")]
    public sealed class ClassLoadouts : ScriptableObject
    {
        [Serializable]
        public struct Weapon
        {
            public string id;
            public GameObject model;
            public Material material;
            public AttachmentPoint point;
            public Vector3 position, euler;
            public float scale;
        }

        [Serializable]
        public struct ClipSwap { public string baseClip; public AnimationClip clip; }

        [Serializable]
        public sealed class Entry
        {
            public string prefabKey;
            public string set;
            public List<Weapon> weapons = new();
            public List<ClipSwap> clips = new();
        }

        public List<Entry> entries = new();

        public const string ResourcePath = "Presentation/ClassLoadouts";
        static ClassLoadouts cached;
        public static ClassLoadouts Asset => cached ? cached : cached = Resources.Load<ClassLoadouts>(ResourcePath);

        /// <summary>Global switch (F6). False = the heroes look exactly as before CP044.</summary>
        public static bool On;

        public Entry Find(string key)
        {
            foreach (var e in entries) if (e.prefabKey == key) return e;
            return null;
        }

        /// <summary>Remember the hero's prefab key; apply now when the switch is on.</summary>
        public static void Register(GameObject hero, string prefabKey)
        {
            if (!hero) return;
            var s = hero.GetComponent<ClassLoadoutState>() ?? hero.AddComponent<ClassLoadoutState>();
            s.prefabKey = prefabKey;
            if (On) s.Apply();
        }

        public static void SetAll(bool on)
        {
            On = on;
            foreach (var s in UnityEngine.Object.FindObjectsByType<ClassLoadoutState>(FindObjectsInactive.Include)) { if (on) s.Apply(); else s.Remove(); }
        }
    }

    /// <summary>Per-hero state of the class presentation (what was attached, the original controller).</summary>
    public sealed class ClassLoadoutState : MonoBehaviour
    {
        public string prefabKey;
        public bool applied;
        readonly List<GameObject> spawned = new();
        RuntimeAnimatorController original;
        Animator anim;

        public void Apply()
        {
            if (applied) return;
            var set = ClassLoadouts.Asset;
            var e = set ? set.Find(prefabKey) : null;
            if (e == null) return;
            anim = GetComponentInChildren<Animator>(true);
            if (!anim) return;
            var sockets = anim.GetComponent<AttachmentSockets>() ?? anim.gameObject.AddComponent<AttachmentSockets>();
            foreach (var w in e.weapons)
            {
                if (!w.model) continue;
                var socket = sockets.Get(w.point, b => anim.isHuman ? anim.GetBoneTransform(b) : null);
                if (!socket) continue;
                var go = Instantiate(w.model, socket, false);
                go.name = "Loadout · " + w.id;
                go.transform.localScale = Vector3.one * (w.scale > 0 ? w.scale : 1f);
                if (w.position == Vector3.zero && w.euler == Vector3.zero && (w.point == AttachmentPoint.HandRight || w.point == AttachmentPoint.HandLeft))
                    AutoGrip(go.transform, w.point == AttachmentPoint.HandLeft);
                else if (w.position == Vector3.zero && w.euler == Vector3.zero && w.point == AttachmentPoint.BackDiagonal)
                    AutoBack(go.transform);
                else { go.transform.localPosition = w.position; go.transform.localRotation = Quaternion.Euler(w.euler); }
                if (w.material) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = w.material; r.sharedMaterials = m; }
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
                spawned.Add(go);
            }
            if (e.clips.Count > 0 && anim.runtimeAnimatorController)
            {
                original = anim.runtimeAnimatorController;
                var aoc = new AnimatorOverrideController(original) { name = "AOC_Runtime_" + e.set };
                var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                aoc.GetOverrides(pairs);
                for (int i = 0; i < pairs.Count; i++)
                {
                    var baseName = pairs[i].Key ? pairs[i].Key.name : null;
                    foreach (var s in e.clips)
                        if (s.clip && s.baseClip == baseName) pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, s.clip);
                }
                aoc.ApplyOverrides(pairs);
                anim.runtimeAnimatorController = aoc;
            }
            applied = true;
        }

        /// <summary>Fist axis from the hand's finger bones (index to little proximal, palm centre between them): the weapon's
        /// longest mesh axis (towards its far end from the grip origin) is laid along it, so the grip sits in the closed hand
        /// on any humanoid rig (the Meshy rigs have different hand-bone axes). Rigs without finger bones use the forearm.</summary>
        void AutoGrip(Transform w, bool left)
        {
            Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
            var hand = B(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var idx = B(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            var lit = B(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
            var mid = B(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            var fore = B(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (!hand) return;
            // CP053: reconstruction candidates of the finger-less SmartRig heroes carry the palm/finger chain under the hand
            // (Bone_0xx palm -> finger bone curled about its local X): the fist axis is that curl axis, the grip sits in
            // front of the knuckle on the palm side. Heroes in the world keep the chain under the forearm (unchanged path).
            var palm = hand.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Bone_") && t.childCount > 0);
            if (palm && !idx)
            {
                var knuckle = palm.GetChild(0);
                var f = (knuckle.position - palm.position).normalized;
                var fist = knuckle.right;
                var palmN = Vector3.Cross(fist, f).normalized;
                var mf0 = w.GetComponentInChildren<MeshFilter>();
                Vector3 ax0 = Vector3.up;
                if (mf0 && mf0.sharedMesh)
                {
                    var b0 = mf0.sharedMesh.bounds; var e0 = b0.extents; int k0 = e0.x >= e0.y && e0.x >= e0.z ? 0 : e0.y >= e0.z ? 1 : 2;
                    ax0 = Vector3.zero; ax0[k0] = Mathf.Abs(b0.max[k0]) >= Mathf.Abs(b0.min[k0]) ? 1 : -1;
                    ax0 = mf0.transform.TransformDirection(ax0);
                }
                // far end of the weapon points up out of the fist (thumb side) in the hero's frame
                if (Vector3.Dot(fist, transform.up) < 0) fist = -fist;
                w.rotation = Quaternion.FromToRotation(ax0, fist) * w.rotation;
                w.position = knuckle.position + palmN * 0.022f + f * 0.004f;
                return;
            }
            Vector3 fingers = mid ? (mid.position - hand.position) : fore ? (hand.position - fore.position).normalized * 0.08f : hand.up * 0.08f;
            Vector3 across = idx && lit ? (idx.position - lit.position) : Vector3.Cross(fingers, transform.right * (left ? -1 : 1));
            if (across.sqrMagnitude < 1e-6f) across = transform.forward;
            across.Normalize();
            // mesh long axis in the weapon's own space, signed towards the far end (pivot = grip origin)
            var mf = w.GetComponentInChildren<MeshFilter>();
            Vector3 axis = Vector3.up;
            if (mf && mf.sharedMesh)
            {
                var b = mf.sharedMesh.bounds; var e = b.extents; int k = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
                axis = Vector3.zero; axis[k] = Mathf.Abs(b.max[k]) >= Mathf.Abs(b.min[k]) ? 1 : -1;
                axis = mf.transform.TransformDirection(axis);
            }
            w.rotation = Quaternion.FromToRotation(axis, across) * w.rotation;
            w.position = hand.position + fingers * 0.55f;
        }

        /// <summary>Stowed across the back: long axis on the shoulder-to-hip diagonal in the hero's own frame (bone axes
        /// differ between rigs), centred behind the chest, far end up over the right shoulder.</summary>
        void AutoBack(Transform w)
        {
            var chest = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
            if (!chest) return;
            var root = transform;
            var mf = w.GetComponentInChildren<MeshFilter>();
            Vector3 axis = Vector3.up, centre = Vector3.zero; float len = 1f;
            if (mf && mf.sharedMesh)
            {
                var b = mf.sharedMesh.bounds; var e = b.extents; int k = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
                axis = Vector3.zero; axis[k] = Mathf.Abs(b.max[k]) >= Mathf.Abs(b.min[k]) ? 1 : -1;
                axis = mf.transform.TransformDirection(axis);
                centre = mf.transform.TransformPoint(b.center) - w.position;
                len = b.size[k] * mf.transform.lossyScale[k];
            }
            var diag = (root.up * 0.8f + root.right * 0.6f).normalized;
            w.rotation = Quaternion.FromToRotation(axis, diag) * w.rotation;
            centre = Quaternion.FromToRotation(axis, diag) * centre;
            w.position = chest.position - root.forward * 0.2f - centre;
        }

        public void Remove()
        {
            if (!applied) return;
            foreach (var g in spawned) if (g) Destroy(g);
            spawned.Clear();
            if (anim && original) anim.runtimeAnimatorController = original;
            original = null;
            applied = false;
        }
    }

    /// <summary>F6: toggles the class presentation for every registered hero (added by NecropolisDirector).</summary>
    public sealed class ClassLoadoutToggle : MonoBehaviour
    {
        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.f6Key.wasPressedThisFrame) ClassLoadouts.SetAll(!ClassLoadouts.On);
        }
    }
}

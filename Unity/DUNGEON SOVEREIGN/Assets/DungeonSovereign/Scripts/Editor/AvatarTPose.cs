using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U09 animation audit fix: a Humanoid avatar built with an empty humanDescription.skeleton takes the generated model's
    /// bind pose as its reference. Generated bodies (TRELLIS / Pixal3D) are not in a neutral T-pose (bent knees, hunched
    /// chest, head forward), so every retargeted clip inherits that crouch. This builds the avatar reference skeleton from the
    /// model's own transforms with the human limbs straightened into an upright T-pose (legs vertical, spine and neck vertical,
    /// arms horizontal). Mesh, bind poses and weights are untouched: only the retarget reference changes.
    /// </summary>
    public static class AvatarTPose
    {
        public struct Options
        {
            public bool legs, spine, arms, hands;
            public static Options All => new() { legs = true, spine = true, arms = true };
            /// U09 DSN (rig with finger bones): also the hands and the four fingers in line with the arms
            public static Options AllWithHands => new() { legs = true, spine = true, arms = true, hands = true };
        }

        public static SkeletonBone[] Build(string modelPath, HumanBone[] human, Options o)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var go = (GameObject)Object.Instantiate(asset);
            go.name = asset.name;
            try
            {
                var root = go.transform;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity); root.localScale = Vector3.one;
                var map = human.ToDictionary(h => h.humanName, h => h.boneName);
                var all = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                Transform T(string h) => map.TryGetValue(h, out var b) && all.TryGetValue(b, out var t) ? t : null;
                Vector3 up = Vector3.up, right = Vector3.right;

                void Aim(Transform bone, Transform child, Vector3 dir)
                {
                    if (!bone || !child) return;
                    Vector3 cur = child.position - bone.position;
                    if (cur.sqrMagnitude < 1e-10f) return;
                    bone.rotation = Quaternion.FromToRotation(cur, dir) * bone.rotation;
                }
                // keep the world orientation of end effectors (feet flat, face forward) while the chain above is straightened
                var keep = new[] { "LeftFoot", "RightFoot", "Head" }.Select(T).Where(t => t).ToDictionary(t => t, t => t.rotation);

                if (o.spine)
                {
                    var chain = new[] { "Spine", "Chest", "UpperChest", "Neck", "Head" }.Select(T).Where(t => t).ToList();
                    for (int i = 0; i + 1 < chain.Count; i++) Aim(chain[i], chain[i + 1], up);
                }
                if (o.legs)
                    foreach (var s in new[] { "Left", "Right" })
                    {
                        Aim(T(s + "UpperLeg"), T(s + "LowerLeg"), -up);
                        Aim(T(s + "LowerLeg"), T(s + "Foot"), -up);
                    }
                if (o.arms)
                    foreach (var (s, d) in new[] { ("Left", -right), ("Right", right) })
                    {
                        Aim(T(s + "UpperArm"), T(s + "LowerArm"), d);
                        Aim(T(s + "LowerArm"), T(s + "Hand"), d);
                    }
                if (o.hands)
                    foreach (var (s, d) in new[] { ("Left", -right), ("Right", right) })
                    {
                        Aim(T(s + "Hand"), T(s + " Middle Proximal"), d);
                        foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
                        {
                            Aim(T($"{s} {f} Proximal"), T($"{s} {f} Intermediate"), d);
                            Aim(T($"{s} {f} Intermediate"), T($"{s} {f} Distal"), d);
                        }
                    }
                foreach (var kv in keep) kv.Key.rotation = kv.Value;

                return go.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
                {
                    name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale,
                }).ToArray();
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Re-imports a Humanoid model with the straightened reference skeleton (the human bone map is kept).</summary>
        public static Avatar Apply(string modelPath, Options o)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            var hd = mi.humanDescription;
            hd.skeleton = Build(modelPath, hd.human, o);
            mi.humanDescription = hd;
            mi.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
        }
    }
}

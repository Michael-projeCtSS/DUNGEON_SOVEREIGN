using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>Named attachment sockets on a body: child transforms of humanoid bones with per-body offsets. Weapons,
    /// shields, quivers and stowed gear attach here instead of being fitted into a body's bind space.</summary>
    public class AttachmentSockets : MonoBehaviour
    {
        [Serializable]
        public struct Socket
        {
            public AttachmentPoint point;
            public HumanBodyBones bone;
            public Vector3 localPosition;
            public Vector3 localEuler;
            [Tooltip("Uniform scale of the socket (0 = 1). Fits helms and pauldrons to larger or smaller anatomy families.")]
            public float scale;
        }

        [Tooltip("Overrides of the defaults for this body (fitted per anatomy family).")]
        public List<Socket> overrides = new();
        readonly Dictionary<AttachmentPoint, Transform> built = new();

        /// <summary>Default bone and offset in metres for a standard humanoid scaled by body height.</summary>
        public static Socket Default(AttachmentPoint p) => p switch
        {
            AttachmentPoint.HandRight => new Socket { point = p, bone = HumanBodyBones.RightHand, localPosition = new Vector3(0, 0.08f, 0.02f) },
            AttachmentPoint.HandLeft => new Socket { point = p, bone = HumanBodyBones.LeftHand, localPosition = new Vector3(0, 0.08f, 0.02f) },
            AttachmentPoint.ForearmLeft => new Socket { point = p, bone = HumanBodyBones.LeftLowerArm, localPosition = new Vector3(0, 0.12f, -0.05f) },
            AttachmentPoint.BackTwoHand => new Socket { point = p, bone = HumanBodyBones.Chest, localPosition = new Vector3(0, 0.05f, -0.18f), localEuler = new Vector3(0, 0, 180) },
            AttachmentPoint.BackDiagonal => new Socket { point = p, bone = HumanBodyBones.Chest, localPosition = new Vector3(0, 0.05f, -0.16f), localEuler = new Vector3(0, 0, 135) },
            AttachmentPoint.HipLeft => new Socket { point = p, bone = HumanBodyBones.Hips, localPosition = new Vector3(-0.17f, 0, 0.02f), localEuler = new Vector3(0, 0, 160) },
            AttachmentPoint.HipRight => new Socket { point = p, bone = HumanBodyBones.Hips, localPosition = new Vector3(0.17f, 0, 0.02f), localEuler = new Vector3(0, 0, -160) },
            AttachmentPoint.Quiver => new Socket { point = p, bone = HumanBodyBones.Chest, localPosition = new Vector3(0.1f, 0.05f, -0.17f), localEuler = new Vector3(0, 0, -150) },
            AttachmentPoint.Head => new Socket { point = p, bone = HumanBodyBones.Head },
            AttachmentPoint.Spine => new Socket { point = p, bone = HumanBodyBones.Spine },
            AttachmentPoint.ShoulderRight => new Socket { point = p, bone = HumanBodyBones.RightUpperArm },
            AttachmentPoint.ShoulderLeft => new Socket { point = p, bone = HumanBodyBones.LeftUpperArm },
            _ => new Socket { point = AttachmentPoint.None, bone = HumanBodyBones.Hips },
        };

        /// <summary>The socket on the other side of the body (pauldrons, paired items); unpaired points map to themselves.</summary>
        public static AttachmentPoint Mirror(AttachmentPoint p) => p switch
        {
            AttachmentPoint.HandRight => AttachmentPoint.HandLeft, AttachmentPoint.HandLeft => AttachmentPoint.HandRight,
            AttachmentPoint.HipLeft => AttachmentPoint.HipRight, AttachmentPoint.HipRight => AttachmentPoint.HipLeft,
            AttachmentPoint.ShoulderRight => AttachmentPoint.ShoulderLeft, AttachmentPoint.ShoulderLeft => AttachmentPoint.ShoulderRight,
            _ => p,
        };

        public Socket Resolve(AttachmentPoint p)
        {
            foreach (var o in overrides) if (o.point == p) return o;
            return Default(p);
        }

        /// <summary>The socket transform, created on first use under the bone that <paramref name="boneOf"/> returns.</summary>
        public Transform Get(AttachmentPoint p, Func<HumanBodyBones, Transform> boneOf)
        {
            if (p == AttachmentPoint.None) return null;
            if (built.TryGetValue(p, out var t) && t != null) return t;
            var s = Resolve(p);
            var bone = boneOf?.Invoke(s.bone);
            if (bone == null) return null;
            t = new GameObject("Socket_" + p).transform;
            t.SetParent(bone, false);
            t.localPosition = s.localPosition;
            t.localRotation = Quaternion.Euler(s.localEuler);
            t.localScale = Vector3.one * (s.scale > 0 ? s.scale : 1f);
            built[p] = t;
            return t;
        }
    }
}

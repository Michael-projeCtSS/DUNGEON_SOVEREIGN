using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Root-motion policy (U09 Animation Factory). Library clips are imported with travel and yaw extracted to the root
    /// (AnimationLibraryPostprocessor). Units are moved by NavMesh / scripts (in place), so by default nothing extracted
    /// is applied; states listed here apply the clip's own root position and/or rotation (turn-in-place, lunges, throne
    /// stand-up step). Locomotion: the Animator float "MoveScale" is set so that the gait never plays faster than the unit
    /// moves (no foot sliding at slow speeds): below the slowest clip's natural speed the cycle slows down with the unit.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [DefaultExecutionOrder(50)]
    public sealed class RootMotionPolicy : MonoBehaviour
    {
        [Serializable]
        public struct StateRoot
        {
            public string state;
            public bool position, rotation;
        }

        public List<StateRoot> states = new();
        [Tooltip("Natural ground speed (m/s) of the slowest locomotion clip at MoveScale 1 (from the catalogue).")]
        public float slowestClipSpeed = 1.2f;
        [Tooltip("Lowest playback rate of the gait before switching to idle.")]
        public float minScale = 0.55f;

        Animator an;
        readonly Dictionary<int, StateRoot> byHash = new();
        bool hasMoveScale, hasSpeed;
        static readonly int MoveScale = Animator.StringToHash("MoveScale");
        static readonly int Speed = Animator.StringToHash("Speed");

        public bool Applying { get; private set; }

        void Awake()
        {
            an = GetComponent<Animator>();
            an.applyRootMotion = false;
            foreach (var s in states) byHash[Animator.StringToHash(s.state)] = s;
            foreach (var p in an.parameters)
            {
                if (p.nameHash == MoveScale) hasMoveScale = true;
                if (p.nameHash == Speed) hasSpeed = true;
            }
        }

        void Update()
        {
            if (!hasMoveScale || !hasSpeed) return;
            float v = an.GetFloat(Speed);
            float scale = v <= 0.01f ? 1f : Mathf.Clamp(v / Mathf.Max(0.05f, slowestClipSpeed), minScale, 1f);
            an.SetFloat(MoveScale, scale);
        }

        bool Lookup(out StateRoot r)
        {
            var cur = an.GetCurrentAnimatorStateInfo(0);
            if (an.IsInTransition(0))
            {
                var next = an.GetNextAnimatorStateInfo(0);
                if (byHash.TryGetValue(next.shortNameHash, out r)) return true;
            }
            return byHash.TryGetValue(cur.shortNameHash, out r);
        }

        // OnAnimatorMove takes over root motion: only listed states move the transform
        void OnAnimatorMove()
        {
            Applying = Lookup(out var r);
            if (!Applying) return;
            if (r.position) transform.position += an.deltaPosition;
            if (r.rotation) transform.rotation = an.deltaRotation * transform.rotation;
        }
    }
}

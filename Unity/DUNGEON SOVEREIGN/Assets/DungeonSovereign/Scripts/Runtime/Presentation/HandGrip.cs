using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Presentation
{
    /// <summary>
    /// U09-CP054: closes one hand around a held item (staff, wand, dagger) after the Animator has posed the body.
    /// Library clips (Mixamo Pro Magic, UAL) animate open spell-casting fingers; a hero that carries a staff in that
    /// hand needs a fist instead. The grip works on Humanoid finger muscles, so it is rig-agnostic (any human avatar
    /// with finger bones) and leaves every other muscle, the root and all clip timings untouched. Presentation only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HandGrip : MonoBehaviour
    {
        public enum Side { Right, Left }

        public Side side = Side.Right;
        [Tooltip("Finger 'Stretched' muscle target: -1 fully curled, 0 relaxed, +1 open.")]
        [Range(-1f, 1f)] public float curl = -0.55f;
        [Range(-1f, 1f)] public float thumbCurl = -0.2f;
        [Range(0f, 1f)] public float weight = 1f;

        Animator animator;
        HumanPoseHandler handler;
        HumanPose pose;
        readonly List<(int index, bool thumb, bool spread)> muscles = new List<(int, bool, bool)>();
        Side cachedSide;

        public int MuscleCount { get { EnsureMuscles(); return muscles.Count; } }

        void EnsureMuscles()
        {
            if (muscles.Count > 0 && cachedSide == side) return;
            muscles.Clear();
            muscles.AddRange(HandMuscles(side));
            cachedSide = side;
        }

        /// <summary>Muscle indices of one hand: the three Stretched joints of every finger, and the spreads.</summary>
        public static List<(int index, bool thumb, bool spread)> HandMuscles(Side side)
        {
            var list = new List<(int, bool, bool)>();
            var prefix = side == Side.Right ? "Right " : "Left ";
            var names = HumanTrait.MuscleName;
            for (int i = 0; i < names.Length; i++)
            {
                var n = names[i];
                if (!n.StartsWith(prefix)) continue;
                bool finger = n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little");
                if (!finger) continue;
                bool spread = n.EndsWith("Spread");
                if (!spread && !n.EndsWith("Stretched")) continue;
                list.Add((i, n.Contains("Thumb"), spread));
            }
            return list;
        }

        void OnEnable()
        {
            animator = GetComponentInParent<Animator>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            EnsureMuscles();
            handler = null;
            if (animator && animator.avatar && animator.avatar.isHuman)
                handler = new HumanPoseHandler(animator.avatar, animator.transform);
        }

        void OnDisable()
        {
            handler?.Dispose();
            handler = null;
        }

        void LateUpdate()
        {
            if (handler == null || weight <= 0f) return;
            handler.GetHumanPose(ref pose);
            if (pose.muscles == null) return;
            Apply(pose.muscles);
            handler.SetHumanPose(ref pose);
        }

        /// <summary>Blends the hand's finger muscles toward the grip (spreads toward closed together).</summary>
        public void Apply(float[] m)
        {
            EnsureMuscles();
            foreach (var (i, thumb, spread) in muscles)
            {
                if (i >= m.Length) continue;
                float target = spread ? (thumb ? m[i] : 0f) : (thumb ? thumbCurl : curl);
                m[i] = Mathf.Lerp(m[i], target, weight);
            }
        }
    }
}

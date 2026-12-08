using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Animation
{
    /// <summary>Logical motions every unit uses, independent of race, rig proportions and source library.</summary>
    public static class MotionId
    {
        public const string Idle = "Idle", Walk = "Walk", Run = "Run", Attack1H = "Attack1H", Attack2H = "Attack2H",
            CastOffense = "CastOffense", CastHeal = "CastHeal", Hit = "Hit", Death = "Death", Block = "Block", Interact = "Interact";
        public static readonly string[] All = { Idle, Walk, Run, Attack1H, Attack2H, CastOffense, CastHeal, Hit, Death, Block, Interact };
        public static readonly HashSet<string> Loops = new HashSet<string> { Idle, Walk, Run };
    }

    public enum ClipStatus { TechnicalPlaceholder, LibraryTrial, Reviewed }

    [Serializable]
    public sealed class CatalogEntry
    {
        public string motion;
        public AnimationClip clip;
        public string sourceClip;          // clip name inside the library file
        public string library;             // e.g. "Quaternius UAL1 Standard"
        public string license;             // e.g. "CC0 1.0"
        public ClipStatus status = ClipStatus.LibraryTrial;
        [TextArea] public string notes;
    }

    /// <summary>
    /// Race-independent animation catalogue: logical motion -> humanoid clip. Every race avatar plays the same clip
    /// through Unity Humanoid retargeting; per-race fixes live in RaceAnimationProfile, never in the catalogue.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Animation Catalog")]
    public sealed class AnimationCatalog : ScriptableObject
    {
        public List<CatalogEntry> entries = new List<CatalogEntry>();

        public CatalogEntry Find(string motion) => entries.Find(e => e.motion == motion);
        public AnimationClip Clip(string motion) => Find(motion)?.clip;
    }

    /// <summary>Per-race retarget adjustments discovered in trials (kept separate from the shared catalogue).</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Race Animation Profile")]
    public sealed class RaceAnimationProfile : ScriptableObject
    {
        public string raceKey;
        [Tooltip("Animator foot IK on locomotion to keep soles on the ground for short or long legs.")]
        public bool footIK = true;
        [Tooltip("Uniform speed multiplier so stride matches leg length (1 = human).")]
        public float locomotionSpeed = 1f;
        [TextArea] public string skeletonNotes;
    }
}

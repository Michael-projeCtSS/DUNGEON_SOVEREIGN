using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio
{
    /// <summary>One take of one OST track. The clip may be missing on machines without the local-only music folder:
    /// the director then skips the take.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Audio/Music Track")]
    public class MusicTrackDefinition : ScriptableObject
    {
        public string takeId;
        public string trackId;
        public string title;
        public AudioClip clip;
        public MusicTags tags;
        [Tooltip("Gain that brings the take to the library loudness target (measured integrated LUFS).")]
        public float gainDb;
        public float measuredLufs;
        public float durationSeconds;
        [Tooltip("RIGHTS UNVERIFIED until the owner confirms the source terms; such clips stay out of Git.")]
        public string rightsStatus = "RIGHTS UNVERIFIED";
    }
}

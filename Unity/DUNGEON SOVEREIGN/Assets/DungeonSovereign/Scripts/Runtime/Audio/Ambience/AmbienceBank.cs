using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio.Ambience
{
    /// <summary>AUD-07 ambience: ambience key → loop clip. Built by tools/unity/u09/U09AmbienceBank.cs from the gated local files in
    /// Audio/Ambience/Local (gitignored, like the SFX bank). A missing clip = a silent layer.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Audio/Ambience Bank")]
    public sealed class AmbienceBank : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string key;
            public AudioClip clip;
            [Range(0, 1)] public float volume = 0.8f;
        }
        public List<Entry> entries = new();

        public Entry Get(string key) => entries.Find(e => e != null && e.key == key);
    }
}

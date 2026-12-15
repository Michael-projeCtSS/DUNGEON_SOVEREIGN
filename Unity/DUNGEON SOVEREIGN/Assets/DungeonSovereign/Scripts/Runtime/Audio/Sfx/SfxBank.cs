using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio.Sfx
{
    /// <summary>AUD-07: contract key → variant clips. Built by tools/unity/u09/U09SfxBank.cs from the gated local files in
    /// Audio/Sfx/Local (gitignored: Audio Factory material is INTERNAL_PROTOTYPE_ONLY). Missing clips = silent key.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Audio/Sfx Bank")]
    public sealed class SfxBank : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string key;
            public List<AudioClip> clips = new();
            [Range(0, 1)] public float volume = 0.8f;
            public bool jitter = true;                     // ±2 semitones / ±1.5 dB (weapons, steps)
        }
        public List<Entry> entries = new();
        Dictionary<string, Entry> map;

        public Entry Get(string key)
        {
            if (map == null || map.Count != entries.Count) { map = new(); foreach (var e in entries) if (e != null && !string.IsNullOrEmpty(e.key)) map[e.key] = e; }
            return key != null && map.TryGetValue(key, out var x) ? x : null;
        }
    }
}

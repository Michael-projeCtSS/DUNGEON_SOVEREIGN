using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect.View
{
    /// <summary>Runtime lookup of prefabs by their path under Assets/DungeonSovereign/Prefabs (no extension), filled by
    /// the editor content builder so the view can instantiate kit modules, props and characters in a player build.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Prefab Registry")]
    public class ArchitectPrefabs : ScriptableObject
    {
        [Serializable] public struct Entry { public string key; public GameObject prefab; }
        public List<Entry> entries = new();
        Dictionary<string, GameObject> map;

        public GameObject Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (map == null || map.Count != entries.Count) { map = new(); foreach (var e in entries) if (e.prefab) map[e.key] = e.prefab; }
            return map.TryGetValue(key, out var p) ? p : null;
        }

        public const string Kit = "Environment/Crypt/PF_U04_";
        public GameObject Module(string id) => Get(Kit + id);
        public const string Vfx = "VFX/PF_VFX_";
        public GameObject Effect(string id) => Get(Vfx + id);
    }
}

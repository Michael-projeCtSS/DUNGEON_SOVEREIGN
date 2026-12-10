using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.EditorTools
{
    /// <summary>Applies Data/Races/race_heights.json (single source of truth) to the RaceBaseDefinition assets (male / female height).</summary>
    public static class RaceHeightSync
    {
        public static RaceHeightTable Load() => RaceHeightTable.Parse(File.ReadAllText(RaceHeightTable.AssetPath));

        static readonly Dictionary<string, string> AssetRace = new()
        {
            { "race.human", "human" }, { "race.orc", "orc" }, { "race.undead", "undead" }, { "race.werewolf", "werewolf" }, { "race.troll", "troll" },
            { "race.dwarf", "dwarf" }, { "race.highelf", "high_elf" }, { "race.high_elf", "high_elf" }
        };

        /// <summary>Canonical height for a builder race key (Human, Orc, HighElf, DarkElf, Goblin, Minotaur...), or the fallback when the table
        /// has no such race. Editor builders call this instead of keeping their own height constants (one source of truth).</summary>
        public static float For(string raceKey, bool female, float fallback)
        {
            if (!File.Exists(RaceHeightTable.AssetPath) || string.IsNullOrEmpty(raceKey)) return fallback;
            string id = System.Text.RegularExpressions.Regex.Replace(raceKey.Replace("race.", ""), "(?<=[a-z])([A-Z])", "_$1").ToLowerInvariant();
            if (id == "minotaur") id = "bullkin";
            var r = Load().FindRace(id);
            return r == null ? fallback : female ? r.female_m : r.male_m;
        }

        /// <summary>skip: asset names left untouched (e.g. another agent's work in progress). Returns a log.</summary>
        public static string Sync(string skipCsv = "")
        {
            var t = Load(); var skip = new HashSet<string>((skipCsv ?? "").Split(',').Where(s => s.Length > 0));
            var log = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:RaceBaseDefinition"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); var def = AssetDatabase.LoadAssetAtPath<RaceBaseDefinition>(path);
                if (!def) continue;
                if (skip.Contains(def.name)) { log.Add($"{def.name}: skipped"); continue; }
                if (!AssetRace.TryGetValue(def.raceId, out var race) || t.FindRace(race) == null) { log.Add($"{def.name}: race '{def.raceId}' not mapped"); continue; }
                float m = t.Baseline(race, "m"), f = t.Baseline(race, "f");
                if (Mathf.Approximately(def.heightMeters, m) && Mathf.Approximately(def.heightFemaleMeters, f)) { log.Add($"{def.name}: ok {m}/{f}"); continue; }
                log.Add($"{def.name}: {def.heightMeters}/{def.heightFemaleMeters} -> {m}/{f}");
                def.heightMeters = m; def.heightFemaleMeters = f; EditorUtility.SetDirty(def);
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", log);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Single source of truth for race and character heights (GD review CP022): Data/Races/race_heights.json.
    /// Unity (race assets, importers, height audit), the Python generators and the reports all read the same file.
    /// Heights are ANATOMICAL (sole to top of the skull, no helmet / crown / weapon / horns); the visual height is reported separately.
    /// </summary>
    [Serializable]
    public class RaceHeightTable
    {
        [Serializable] public class Race { public string id, display, roster; public float male_m, female_m; }
        [Serializable] public class Character { public string id, prefab, race, sex, kind, headgear, note, estimate_race; public float deviation_m, fixed_m; public bool locked; }

        public string schema, unit, decided;
        public List<Race> races = new();
        public List<Character> characters = new();

        public const string AssetPath = "Assets/DungeonSovereign/Data/Races/race_heights.json";

        public static RaceHeightTable Parse(string json)
        {
            var t = JsonUtility.FromJson<RaceHeightTable>(json);
            if (t == null || t.schema != "ds.race_heights.v1") throw new FormatException("race_heights.json: unknown schema");
            return t;
        }

        public Race FindRace(string id) => races.Find(r => string.Equals(r.id, id, StringComparison.OrdinalIgnoreCase));
        public Character FindCharacter(string idOrPrefab) => characters.Find(c => c.id == idOrPrefab || c.prefab == idOrPrefab ||
            (!string.IsNullOrEmpty(c.prefab) && System.IO.Path.GetFileNameWithoutExtension(c.prefab) == idOrPrefab));

        /// <summary>Race baseline for a sex ("m" / "f").</summary>
        public float Baseline(string race, string sex)
        {
            var r = FindRace(race) ?? throw new KeyNotFoundException($"race '{race}' not in race_heights.json");
            return sex == "f" ? r.female_m : r.male_m;
        }

        /// <summary>Anatomical target height of a character: fixed height (bosses, creatures, legends) or race baseline + individual deviation.</summary>
        public float Target(Character c) => c.fixed_m > 0 ? c.fixed_m : Baseline(c.race, c.sex) + c.deviation_m;

        public float Target(string idOrPrefab)
        {
            var c = FindCharacter(idOrPrefab) ?? throw new KeyNotFoundException($"character '{idOrPrefab}' not in race_heights.json");
            return Target(c);
        }
    }
}

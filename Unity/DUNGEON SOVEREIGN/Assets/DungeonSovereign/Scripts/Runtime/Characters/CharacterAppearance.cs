using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    [Serializable]
    public struct EquippedItem
    {
        public EquipmentSlot slot;
        public string itemId;
    }

    /// <summary>
    /// Saved identity of one hero's look: only stable IDs, indices and numbers (no asset references), versioned.
    /// The same seed and catalog always produce the same appearance (<see cref="Generate"/>).
    /// </summary>
    [Serializable]
    public sealed class CharacterAppearance
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public ulong seed;
        public string raceId = "";
        public string bodyVariantId = "";
        public string hairId = "";          // empty = bald
        public string facialHairId = "";    // empty = clean-shaven
        public int skinTone;
        public int hairColor;
        public int eyeColor;
        [Range(0f, 1f)] public float faceVariant;   // weight of the first face blend shape
        public List<EquippedItem> equipment = new List<EquippedItem>();

        public string ItemIn(EquipmentSlot slot)
        {
            foreach (var e in equipment)
                if (e.slot == slot) return e.itemId;
            return "";
        }

        public void SetItem(EquipmentSlot slot, string itemId)
        {
            equipment.RemoveAll(e => e.slot == slot);
            if (!string.IsNullOrEmpty(itemId)) equipment.Add(new EquippedItem { slot = slot, itemId = itemId });
            equipment.Sort((a, b) => a.slot.CompareTo(b.slot));
        }

        public string ToJson() => JsonUtility.ToJson(this);

        public static CharacterAppearance FromJson(string json)
        {
            var a = JsonUtility.FromJson<CharacterAppearance>(json);
            if (a.version > CurrentVersion) throw new FormatException($"Appearance version {a.version} is newer than {CurrentVersion}");
            return a;
        }

        public CharacterAppearance Clone() => FromJson(ToJson());

        /// <summary>
        /// Deterministic hero look from a seed. Picks a body of the race (or of any race with rigged bodies),
        /// then hair, facial hair, colours and face variant. Equipment is not rolled here (gameplay decides it).
        /// </summary>
        public static CharacterAppearance Generate(ulong seed, CharacterCatalog catalog, string raceId = null)
        {
            var rng = new DeterministicRandom(seed);
            var a = new CharacterAppearance { seed = seed };
            var bodies = new List<BodyVariantDefinition>();
            foreach (var b in catalog.bodies)
                if (b != null && b.riggedPrefab != null && b.race != null && (string.IsNullOrEmpty(raceId) || b.race.raceId == raceId))
                    bodies.Add(b);
            bodies.Sort((x, y) => string.CompareOrdinal(x.bodyVariantId, y.bodyVariantId));   // order-independent
            if (bodies.Count == 0) return a;
            var body = bodies[rng.Range(bodies.Count)];
            a.raceId = body.race.raceId;
            a.bodyVariantId = body.bodyVariantId;
            a.hairId = Pick(ref rng, catalog.PartsFor(body, AppearanceKind.Hair), true);
            a.facialHairId = Pick(ref rng, catalog.PartsFor(body, AppearanceKind.FacialHair), true);
            a.skinTone = rng.Range(Mathf.Max(1, body.skinTones.Length));
            a.hairColor = rng.Range(Mathf.Max(1, body.race.hairColors.Length));
            a.eyeColor = rng.Range(Mathf.Max(1, body.race.eyeColors.Length));
            a.faceVariant = body.faceBlendShapes.Length > 0 ? rng.Value() : 0f;
            return a;
        }

        static string Pick(ref DeterministicRandom rng, List<AppearancePartDefinition> parts, bool allowNone)
        {
            parts.Sort((x, y) => string.CompareOrdinal(x.partId, y.partId));
            int n = parts.Count + (allowNone ? 1 : 0);
            int i = rng.Range(n);
            return i < parts.Count ? parts[i].partId : "";
        }
    }
}

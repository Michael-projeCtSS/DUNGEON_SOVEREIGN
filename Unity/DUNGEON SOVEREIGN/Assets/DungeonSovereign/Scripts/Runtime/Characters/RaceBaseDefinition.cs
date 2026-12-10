using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Data for one race base body. Independent from UI and gameplay; stable string ID for saves.
    /// The prefab holds only the body (with simple base underlayer), never armour or weapons.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Race Base Definition", fileName = "Race_")]
    public sealed class RaceBaseDefinition : ScriptableObject
    {
        [Tooltip("Stable ID, e.g. race.human. Never localised.")]
        public string raceId = "race.unknown";

        [Tooltip("Working Polish display name (placeholder until world naming is approved).")]
        public string displayNamePl = "";

        [Tooltip("Asset manifest ID, e.g. U01-RACE-HUMAN.")]
        public string assetId = "";

        public int assetVersion = 1;

        [Tooltip("Adult male anatomical height (no helmet / horns). Synced from Data/Races/race_heights.json by RaceHeightSync; do not edit by hand.")]
        [Min(0.3f)] public float heightMeters = 1.85f;

        [Tooltip("Adult female anatomical height. Synced from Data/Races/race_heights.json by RaceHeightSync; do not edit by hand.")]
        [Min(0f)] public float heightFemaleMeters;

        public AnatomyFamily anatomyFamily = AnatomyFamily.Humanoid;

        public RestPose restPose = RestPose.TPose;

        [Tooltip("Base body prefab (no equipment).")]
        public GameObject basePrefab;

        [Tooltip("True only after topology review, skeleton and weights pass. U01 bases are false.")]
        public bool rigReady;

        [Tooltip("Owner approval gate (ART-004). U01 bases wait for the owner's decision.")]
        public bool ownerApproved;

        [TextArea(2, 6)] public string productionNotes = "";

        [Header("U02 · modular character")]
        [Tooltip("Rigged body variants (sex, build). Empty for static U01 bases.")]
        public BodyVariantDefinition[] bodyVariants = new BodyVariantDefinition[0];

        [Tooltip("Hair colours offered to this race (multiplied with the neutral hair texture).")]
        public Color[] hairColors = new Color[0];

        [Tooltip("Eye colours (data only in U02: the base mesh has no separate eye material yet).")]
        public Color[] eyeColors = new Color[0];
    }
}

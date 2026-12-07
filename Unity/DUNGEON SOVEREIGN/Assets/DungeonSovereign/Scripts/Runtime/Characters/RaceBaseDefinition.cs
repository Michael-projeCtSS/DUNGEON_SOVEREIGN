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

        [Min(0.3f)] public float heightMeters = 1.85f;

        public AnatomyFamily anatomyFamily = AnatomyFamily.Humanoid;

        public RestPose restPose = RestPose.TPose;

        [Tooltip("Base body prefab (no equipment).")]
        public GameObject basePrefab;

        [Tooltip("True only after topology review, skeleton and weights pass. U01 bases are false.")]
        public bool rigReady;

        [Tooltip("Owner approval gate (ART-004). U01 bases wait for the owner's decision.")]
        public bool ownerApproved;

        [TextArea(2, 6)] public string productionNotes = "";
    }
}

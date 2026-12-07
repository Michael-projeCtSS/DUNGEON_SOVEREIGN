using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// A swappable appearance mesh (hair, facial hair...). The mesh is authored in the body's bind space, so it is
    /// attached to <see cref="bone"/> through the body bind pose without per-part hand offsets.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Appearance Part", fileName = "Part_")]
    public sealed class AppearancePartDefinition : ScriptableObject
    {
        [Tooltip("Stable ID, e.g. hair.orc.topknot.")]
        public string partId = "part.unknown";
        public string displayNamePl = "";
        public AppearanceKind kind = AppearanceKind.Hair;
        public GameObject prefab;
        public HumanBodyBones bone = HumanBodyBones.Head;
        [Tooltip("Bodies whose bind space this mesh was fitted to.")]
        public BodyVariantDefinition[] compatibleBodies = new BodyVariantDefinition[0];
        [Tooltip("Multiply the base colour with the chosen hair colour.")]
        public bool tintWithHairColor = true;
        public string assetId = "";
    }
}

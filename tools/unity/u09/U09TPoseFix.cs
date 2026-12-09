using UnityEditor;
using DungeonSovereign.EditorTools;
public static class U09TPoseFix
{
    public static string DS()
    {
        var av = AvatarTPose.Apply("Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereign/SK_DeathSovereign_v2_Rig.fbx", AvatarTPose.Options.All);
        return $"avatar valid={av?.isValid} human={av?.isHuman}";
    }
}

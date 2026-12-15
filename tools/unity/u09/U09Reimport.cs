using System.Linq;
using UnityEditor;
public static class U09Reimport
{
    public static string Env()
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/DungeonSovereign/Art/Environment" });
        AssetDatabase.StartAssetEditing();
        try { foreach (var g in guids) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate); }
        finally { AssetDatabase.StopAssetEditing(); }
        var n = guids.Select(g => AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter).Count(t => t && t.textureType == TextureImporterType.NormalMap);
        return $"{guids.Length} textures reimported, {n} normal maps";
    }
}

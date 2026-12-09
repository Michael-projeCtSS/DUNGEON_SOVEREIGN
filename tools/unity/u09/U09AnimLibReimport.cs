using System.Linq; using UnityEditor; using UnityEngine;
public static class U09AnimLibReimport {
  public static string Run() {
    var guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/DungeonSovereign/Art/Animation/Library" });
    AssetDatabase.StartAssetEditing();
    try { foreach (var g in guids) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate); }
    finally { AssetDatabase.StopAssetEditing(); }
    var w = AssetDatabase.LoadAllAssetsAtPath("Assets/DungeonSovereign/Art/Animation/Library/Mixamo/Great Sword Pack/great sword walk (2).fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
    var mi = (ModelImporter)AssetImporter.GetAtPath("Assets/DungeonSovereign/Art/Animation/Library/Mixamo/Great Sword Pack/great sword walk (2).fbx");
    var ci = mi.clipAnimations.First();
    return $"reimported {guids.Length}; walk clip '{w.name}' avgSpeed {w.averageSpeed} loop {ci.loopTime} lockXZ {ci.lockRootPositionXZ}";
  }
}

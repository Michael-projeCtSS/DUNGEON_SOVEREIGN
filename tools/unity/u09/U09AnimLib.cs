using System.Linq; using UnityEditor; using UnityEngine;
public static class U09AnimLib {
  const string Root = "Assets/DungeonSovereign/Art/Animation/Library/";
  public static string Check() {
    var guids = AssetDatabase.FindAssets("t:Model", new[] { Root.TrimEnd('/') });
    int ok = 0, bad = 0, clips = 0; var badList = new System.Collections.Generic.List<string>();
    foreach (var g in guids) {
      var p = AssetDatabase.GUIDToAssetPath(g);
      var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault();
      clips += AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Count(c => !c.name.StartsWith("__preview__"));
      if (av != null && av.isValid && av.isHuman) ok++; else { bad++; badList.Add(p.Substring(Root.Length)); }
    }
    return $"models {guids.Length} humanoid-valid {ok} invalid {bad} clips {clips} | {string.Join("; ", badList.Take(10))}";
  }
}

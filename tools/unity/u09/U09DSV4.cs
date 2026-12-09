using UnityEditor; using UnityEngine; using DungeonSovereign.Characters;
/// U09 · DS V4 (owner: DS-CAPE-V3-B REJECT_ART): cleaned body + new independent cape on Unity Cloth (ClothB path).
public static class U09DSV4 {
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
  public static string ClothB() {
    string a = Pf + "PF_U09_DeathSovereign_v4.prefab", b = Pf + "PF_U09_DeathSovereign_v4_ClothB.prefab";
    var go = PrefabUtility.LoadPrefabContents(a);
    foreach (var s in go.GetComponents<CapeSpring>()) Object.DestroyImmediate(s);
    foreach (var s in go.GetComponents<CapeChain>()) Object.DestroyImmediate(s);
    foreach (var s in go.GetComponents<CapeClothRig>()) Object.DestroyImmediate(s);
    go.AddComponent<CapeClothRig>();
    PrefabUtility.SaveAsPrefabAsset(go, b); PrefabUtility.UnloadPrefabContents(go);
    return "-> " + b;
  }
}

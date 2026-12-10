using System.Linq; using UnityEditor; using UnityEngine;
public static class U09DSMProbe {
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
  static string B(string p) { var a = AssetDatabase.LoadAssetAtPath<GameObject>(Pf + p + ".prefab"); if (!a) return p + " missing";
    var g = (GameObject)PrefabUtility.InstantiatePrefab(a); var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    string s = $"{p}: size {b.size} scale {g.transform.localScale.x:0.000}";
    var an = g.GetComponent<Animator>(); if (an && an.isHuman) s += $" humanScale {an.humanScale:0.000}";
    foreach (var n in new[] { "Grip_Main", "Grip_Off", "Tip", "Guard", "Pommel" }) { var t = g.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == n); if (t) s += $" {n}{t.position}"; }
    Object.DestroyImmediate(g); return s; }
  public static string Run() => string.Join("\n", new[] { "PF_U09_DSM_Body", "PF_U09_DSN_v1_Armed", "PF_U09_DS_Greatsword_v2", "PF_U09_DeathSovereign_v4_Anim" }.Select(B));
}

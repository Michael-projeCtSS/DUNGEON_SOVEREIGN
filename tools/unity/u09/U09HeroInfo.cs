using System.Linq; using UnityEditor; using UnityEngine;
public static class U09HeroInfo { public static string Run(string names) {
  var sb = new System.Text.StringBuilder();
  foreach (var n in names.Split('|')) {
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/" + n + ".prefab");
    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf); var an = go.GetComponentInChildren<Animator>();
    var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
    sb.Append($"{n}: animator {(an ? an.runtimeAnimatorController?.name : "-")} avatar {(an && an.avatar ? an.avatar.isHuman + "/" + an.avatar.isValid : "-")} hs {(an ? an.humanScale : 0):0.00} size {b.size} comps [{string.Join(",", go.GetComponents<Component>().Select(c => c.GetType().Name))}]\n   renderers: {string.Join(", ", go.GetComponentsInChildren<Renderer>().Select(r => r.name + (r.transform.parent && r.transform.parent != go.transform ? "@" + r.transform.parent.name : "")))}\n");
    Object.DestroyImmediate(go); }
  return sb.ToString(); } }

using System.Linq; using UnityEditor; using UnityEngine;
public static class U09PropInfo { public static string Run(string names) {
  var sb = new System.Text.StringBuilder();
  foreach (var n in names.Split('|')) {
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Equipment/U07/" + n + ".prefab"));
    sb.Append(n + ": " + string.Join("; ", go.GetComponentsInChildren<Transform>().Select(t => $"{t.name} lp{t.localPosition} le{t.localEulerAngles}" + (t.GetComponent<MeshFilter>() ? $" mesh{t.GetComponent<MeshFilter>().sharedMesh.bounds}" : ""))) + " comps " + string.Join(",", go.GetComponents<Component>().Select(c => c.GetType().Name)) + "\n");
    Object.DestroyImmediate(go); }
  return sb.ToString(); } }

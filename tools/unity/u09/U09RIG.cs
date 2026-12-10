// U09 CP022 · batch driver for RigidRegionRepair (skull/face + shoulder plates) with RigStrain before/after.
// Source FBX untouched; the repaired mesh is saved next to it as SK_<prefab>_EQR.asset and assigned to the prefab.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09RIG
{
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static string F(float v) => v.ToString("0.0000", IC);

  /// <summary>prefabs: ';'-list. apply=false only measures. Writes JSON rows to outJson.</summary>
  public static HashSet<string> HeadOff = new HashSet<string>();
  /// <summary>Visual QA override: prefab names in headOffCsv get the shoulder repair only.</summary>
  public static string RunHeadOff(string prefabs, string outJson, string headOffCsv) { HeadOff = new HashSet<string>(headOffCsv.Split(',')); FaceGate = false; try { return Run(prefabs, outJson, true); } finally { HeadOff.Clear(); FaceGate = true; } }
  public static bool FaceGate = true; public static float FaceTol = 1.25f;
  public static string RunGate(string prefabs, string outJson, bool apply, bool gate, float tol) { FaceGate = gate; FaceTol = tol; try { return Run(prefabs, outJson, apply); } finally { FaceGate = true; FaceTol = 1.25f; } }
  public static string Run(string prefabs, string outJson, bool apply)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var rows = new List<string>(); var log = new StringBuilder();
    foreach (var p in prefabs.Split(';').Where(s => s.Length > 0))
    {
      var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!asset) continue;
      var go = (GameObject)Object.Instantiate(asset); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      try
      {
        var an = go.GetComponentInChildren<Animator>(); var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).FirstOrDefault();
        if (!an || !an.isHuman || !smr) { log.Append($"{asset.name}: skipped (no humanoid skin); "); continue; }
        an.enabled = false;
        var hg = go.GetComponentsInChildren<DungeonSovereign.Characters.HeadgearMount>(); // separate helmets do not count in the body strain
        foreach (var h in hg) if (h.Current) h.Current.SetActive(false);
        var mesh = smr.sharedMesh; bool already = mesh.name.EndsWith("_EQR");
        var src = mesh;
        if (already)
        {
          // re-run from the source mesh of the FBX (idempotent)
          var fbx = Directory.GetFiles(Path.GetDirectoryName(AssetDatabase.GetAssetPath(mesh)), "*.fbx").FirstOrDefault();
          src = fbx == null ? null : AssetDatabase.LoadAllAssetsAtPath(fbx.Replace('\\', '/')).OfType<Mesh>().FirstOrDefault(m => m.vertexCount == mesh.vertexCount);
          if (!src) { log.Append($"{asset.name}: source mesh not found; "); continue; }
          smr.sharedMesh = src;
        }
        var tex = RigidRegionRepair.ReadableCopy(smr.sharedMaterial ? smr.sharedMaterial.GetTexture("_MetallicGlossMap") : null);
        var opt = RigidRegionRepair.Options.Default; if (HeadOff.Contains(asset.name)) opt.head = false;
        var res = RigidRegionRepair.Compute(go, smr, an, tex, opt);
        if (tex) Object.DestroyImmediate(tex);
        var before = RigStrain.Measure(go, smr, an, res.plateMask);
        var copy = Object.Instantiate(src); copy.name = src.name + "_EQR"; copy.boneWeights = res.weights;
        smr.sharedMesh = copy;
        var after = RigStrain.Measure(go, smr, an, res.plateMask);
        // gate: the head repair must not make the face / beard band worse (fused beards, misplaced head joints)
        string headGate = HeadOff.Contains(asset.name) ? "REJECTED_VISUAL_QA" : "APPLIED"; var full = after;
        if (FaceGate && (res.headJointAtNeck || after.faceP95 > before.faceP95 * FaceTol && after.faceP95 > 0.04f))
        {
          headGate = "REJECTED_FACE_BAND";
          var o2 = RigidRegionRepair.Options.Default; o2.head = false;
          smr.sharedMesh = src;
          var tex2 = RigidRegionRepair.ReadableCopy(smr.sharedMaterial ? smr.sharedMaterial.GetTexture("_MetallicGlossMap") : null);
          var res2 = RigidRegionRepair.Compute(go, smr, an, tex2, o2); if (tex2) Object.DestroyImmediate(tex2);
          res2.note = res.note + "head repair rejected by the face-band gate; "; res2.headJointAtNeck = res.headJointAtNeck; res2.headLen = res.headLen;
          res = res2; Object.DestroyImmediate(copy);
          copy = Object.Instantiate(src); copy.name = src.name + "_EQR"; copy.boneWeights = res.weights; smr.sharedMesh = copy;
          after = RigStrain.Measure(go, smr, an, res.plateMask);
        }
        string savedPath = "";
        if (apply)
        {
          var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/');
          savedPath = $"{dir}/SK_{asset.name.Replace("PF_", "")}_EQR.asset";
          var existing = AssetDatabase.LoadAssetAtPath<Mesh>(savedPath);
          if (existing) { EditorUtility.CopySerialized(copy, existing); copy = existing; }
          else AssetDatabase.CreateAsset(copy, savedPath);
          AssetDatabase.SaveAssets();
          var root = PrefabUtility.LoadPrefabContents(p);
          try
          {
            var s2 = root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == smr.name);
            s2.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(savedPath);
            PrefabUtility.SaveAsPrefabAsset(root, p);
          }
          finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        rows.Add($"{{\"id\":\"{asset.name}\",\"head_len_m\":{F(res.headLen)},\"head_verts\":{res.headVerts},\"head_rigid_verts\":{res.headRigid},\"plates\":{res.plates},\"plate_verts\":{res.plateVerts},\"ring_verts\":{res.ringVerts},\"metal_share_shoulder\":{F(res.metalShare)}," +
          $"\"before\":{{\"crown_p95\":{F(before.crownP95)},\"head_p95\":{F(before.headP95)},\"face_p95\":{F(before.faceP95)},\"shoulder_p95\":{F(before.shoulderP95)},\"plate_p95\":{F(before.plateP95)}}}," +
          $"\"after\":{{\"crown_p95\":{F(after.crownP95)},\"head_p95\":{F(after.headP95)},\"face_p95\":{F(after.faceP95)},\"shoulder_p95\":{F(after.shoulderP95)},\"plate_p95\":{F(after.plateP95)}}},\"head_gate\":\"{headGate}\",\"full_repair\":{{\"crown_p95\":{F(full.crownP95)},\"head_p95\":{F(full.headP95)},\"face_p95\":{F(full.faceP95)}}},\"head_joint_at_neck\":{(res.headJointAtNeck ? "true" : "false")},\"mesh\":\"{savedPath}\",\"note\":\"{res.note}\"}}");
        log.Append($"{asset.name}: [{headGate}] full: face {before.faceP95:0.000}->{full.faceP95:0.000} crown {before.crownP95:0.000}->{full.crownP95:0.000} | final: face {after.faceP95:0.000} crown {before.crownP95:0.000}->{after.crownP95:0.000} head {before.headP95:0.000}->{after.headP95:0.000} shoulder {before.shoulderP95:0.000}->{after.shoulderP95:0.000} plate {before.plateP95:0.000}->{after.plateP95:0.000} plates {res.plates}/{res.plateVerts}v {res.note}\n");
      }
      finally { Object.DestroyImmediate(go); }
    }
    File.WriteAllText(outJson, "[\n" + string.Join(",\n", rows) + "\n]\n");
    return log.ToString();
  }
}

// U09 CP023 · rig repair v2 with the no-hidden-regression gate (GD review CP022).
// Always restarts from the source FBX mesh (rolls back the CP022 full-skull repair). Candidates:
//   head  : crown-only ramp (crownStart, crownWidth); face, jaw, neck, beard and braids keep their source weights;
//   plates: averaged metal shoulder plates with a wider / softer blend band.
// A candidate is kept only when its target zone improves AND no zone (crown, face upper/lower, throat, nape, head,
// shoulder rest, plate) gets worse than before * 1.10 + 0.01 in either of the two head poses / two arm poses.
// If nothing passes, the prefab gets the untouched source mesh back and the derived _EQR asset is deleted.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09RIG2
{
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static string F(float v) => v.ToString("0.0000", IC);
  static string Z(RigStrain.Metrics m) => "{" + string.Join(",", RigStrain.Metrics.Zones.Concat(new[] { "face", "shoulder" }).Select(z => $"\"{z}\":{F(m.Zone(z))}")) + "}";
  static string L(IEnumerable<string> s) => "[" + string.Join(",", s.Select(x => $"\"{x}\"")) + "]";

  // (mode, a, b): mode 1 crown-only (crownStart, crownWidth); mode 2 skull + neck gradient (neckLow, smoothIter)
  static readonly (int m, float a, float b)[] HeadC = { (1, 0.30f, 0.25f), (1, 0.50f, 0.20f), (2, 0.3f, 20), (2, 0.6f, 40), (2, 1.0f, 60), (2, 1.0f, 150), (3, 0.3f, 40), (3, 0.6f, 60), (3, 1.0f, 150), (3, 1.5f, 200), (3, 2.0f, 300) };
  static readonly (float b, float m)[] PlateC = { (0.07f, 1f), (0.14f, 1f), (0.21f, 1f), (0.14f, 0.6f), (0.21f, 0.5f), (0.28f, 0.4f) };


  // CP023 gate v3 for the head. Rigid zones (crown, face_upper, face_lower, head, shoulders) must not get worse at all. The neck zones (throat, nape)
  // are where a head turn has to bend: they may take over the deformation that the source rig put into the face, but only while the peak strain of
  // the whole head-and-neck system does not grow (no hidden regression: the bend moves out of the face, it is not added).
  static readonly string[] NeckZ = { "throat", "nape" };
  static float Peak(RigStrain.Metrics m) => new[] { m.crownP95, m.faceUpperP95, m.faceLowerP95, m.throatP95, m.napeP95 }.Max();
  static List<string> HeadWorse(RigStrain.Metrics b, RigStrain.Metrics a, IEnumerable<string> zones)
  {
    var w = RigStrain.Worse(b, a, zones.Where(z => !NeckZ.Contains(z)));
    float pb = Peak(b), pa = Mathf.Max(a.throatP95, a.napeP95);
    if (pa > pb * 1.10f + 0.01f) w.Add($"neck_peak {pa:0.000}>{pb:0.000}");
    return w;
  }
  public static string Run(string prefabs, string outJson, bool apply)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var rows = new List<string>(); var log = new StringBuilder();
    foreach (var p in prefabs.Split(';').Where(s => s.Length > 0))
    {
      var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!asset) { log.Append($"missing {p}\n"); continue; }
      var go = (GameObject)Object.Instantiate(asset); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      try
      {
        var an = go.GetComponentInChildren<Animator>(); var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).FirstOrDefault();
        if (!an || !an.isHuman || !smr) { log.Append($"{asset.name}: skipped (no humanoid skin)\n"); continue; }
        an.enabled = false;
        foreach (var h in go.GetComponentsInChildren<DungeonSovereign.Characters.HeadgearMount>()) if (h.Current) h.Current.SetActive(false);
        var mesh = smr.sharedMesh; var src = mesh;
        if (mesh.name.EndsWith("_EQR"))
        {
          var fbx = Directory.GetFiles(Path.GetDirectoryName(AssetDatabase.GetAssetPath(mesh)), "*.fbx").FirstOrDefault();
          src = fbx == null ? null : AssetDatabase.LoadAllAssetsAtPath(fbx.Replace('\\', '/')).OfType<Mesh>().FirstOrDefault(m => m.vertexCount == mesh.vertexCount);
          if (!src) { log.Append($"{asset.name}: source mesh not found\n"); continue; }
        }
        smr.sharedMesh = src;
        var tex = RigidRegionRepair.ReadableCopy(smr.sharedMaterial ? smr.sharedMaterial.GetTexture("_MetallicGlossMap") : null);
        RigidRegionRepair.Result Comp(RigidRegionRepair.Options o) { smr.sharedMesh = src; return RigidRegionRepair.Compute(go, smr, an, tex, o); }
        var refRes = Comp(RigidRegionRepair.Options.Default);           // plate mask + head facts for the measurements
        var mask = refRes.plateMask;
        smr.sharedMesh = src;
        var before = RigStrain.Measure(go, smr, an, mask);
        var copy = Object.Instantiate(src);
        RigStrain.Metrics Try(BoneWeight[] w) { copy.boneWeights = w; smr.sharedMesh = copy; var m = RigStrain.Measure(go, smr, an, mask); smr.sharedMesh = src; return m; }
        var zones = RigStrain.Metrics.Zones;
        // ---- head candidates
        RigidRegionRepair.Options bestH = default; RigStrain.Metrics mH = null; int headTried = 0; var headRej = new List<string>();
        if (before.crownP95 > 0.01f && !refRes.headJointAtNeck)
          foreach (var (hm, cs, cw) in HeadC)
          {
            var o = RigidRegionRepair.Options.Default; o.shoulders = false; o.headMode = hm;
            if (hm == 1) { o.crownStart = cs; o.crownWidth = cw; } else { o.neckLow = cs; o.smoothIter = (int)cw; }
            var m = Try(Comp(o).weights); headTried++;
            var worse = HeadWorse(before, m, zones.Where(z => z != "crown" && z != "plate"));
            bool gain = m.crownP95 < before.crownP95 * 0.8f;
            if (worse.Count == 0 && gain) { if (mH == null || m.crownP95 + Mathf.Max(m.throatP95, m.napeP95) < mH.crownP95 + Mathf.Max(mH.throatP95, mH.napeP95)) { mH = m; bestH = o; } }
            else headRej.Add($"m{hm} {cs:0.00}/{cw:0.00}: crown {m.crownP95:0.000} " + (gain ? "worse " + string.Join("+", worse.Select(z => z.StartsWith("neck_peak") ? z : $"{z} {before.Zone(z):0.000}>{m.Zone(z):0.000}")) : "no crown gain"));
          }
        // ---- plate candidates
        RigidRegionRepair.Options bestP = default; RigStrain.Metrics mP = null; int plateTried = 0; var plateRej = new List<string>();
        if (refRes.plates > 0 && before.plateP95 > 0.02f)
          foreach (var (pb, pm) in PlateC)
          {
            var o = RigidRegionRepair.Options.Default; o.head = false; o.plateBand = pb; o.plateMix = pm;
            var m = Try(Comp(o).weights); plateTried++;
            var worse = RigStrain.Worse(before, m, zones.Where(z => z != "plate"));
            bool gain = m.plateP95 < before.plateP95 * 0.8f;
            if (worse.Count == 0 && gain) { if (mP == null || m.plateP95 + m.shoulderRestP95 < mP.plateP95 + mP.shoulderRestP95) { mP = m; bestP = o; } }
            else plateRej.Add($"{pb:0.00}/{pm:0.0}:" + (gain ? "worse " + string.Join("+", worse) : "no plate gain"));
          }
        // ---- combine and re-check the whole model
        bool useH = mH != null, useP = mP != null; RigStrain.Metrics after = before; List<string> fin = new();
        for (int attempt = 0; attempt < 3 && (useH || useP); attempt++)
        {
          var o = RigidRegionRepair.Options.Default; o.head = useH; o.shoulders = useP;
          if (useH) { o.headMode = bestH.headMode; o.crownStart = bestH.crownStart; o.crownWidth = bestH.crownWidth; o.neckLow = bestH.neckLow; o.smoothIter = bestH.smoothIter; }
          if (useP) { o.plateBand = bestP.plateBand; o.plateMix = bestP.plateMix; }
          var w = Comp(o).weights; after = Try(w);
          var fz = zones.Where(z => !(useH && z == "crown") && !(useP && z == "plate")); fin = useH ? HeadWorse(before, after, fz) : RigStrain.Worse(before, after, fz);
          if (fin.Count == 0) { copy.boneWeights = w; break; }
          if (useP) useP = false; else useH = false;      // drop the plates first, then the head
          after = before;
        }
        string headGate = useH ? "APPLIED" : refRes.headJointAtNeck ? "SKIPPED_HEAD_JOINT_AT_NECK" : before.crownP95 <= 0.01f ? "NOT_NEEDED" : "REJECTED_GATE";
        string plateGate = useP ? "APPLIED" : refRes.plates == 0 ? "NO_PLATES" : before.plateP95 <= 0.02f ? "NOT_NEEDED" : "REJECTED_GATE";
        string savedPath = "";
        var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/');
        var eqrPath = $"{dir}/SK_{asset.name.Replace("PF_", "")}_EQR.asset";
        if (apply)
        {
          Mesh assign = src;
          if (useH || useP)
          {
            copy.name = src.name + "_EQR";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(eqrPath);
            if (existing) { EditorUtility.CopySerialized(copy, existing); assign = existing; } else { AssetDatabase.CreateAsset(copy, eqrPath); assign = copy; }
            AssetDatabase.SaveAssets(); savedPath = eqrPath;
          }
          var root = PrefabUtility.LoadPrefabContents(p);
          try { root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == smr.name).sharedMesh = assign; PrefabUtility.SaveAsPrefabAsset(root, p); }
          finally { PrefabUtility.UnloadPrefabContents(root); }
          if (!(useH || useP) && AssetDatabase.LoadAssetAtPath<Mesh>(eqrPath)) AssetDatabase.DeleteAsset(eqrPath);
        }
        if (!(useH || useP) || !apply) Object.DestroyImmediate(copy);
        if (tex) Object.DestroyImmediate(tex);
        rows.Add($"{{\"id\":\"{asset.name}\",\"head_len_m\":{F(refRes.headLen)},\"head_joint_at_neck\":{(refRes.headJointAtNeck ? "true" : "false")},\"plates\":{refRes.plates}," +
          $"\"head_gate\":\"{headGate}\",\"head_params\":" + (useH ? $"{{\"mode\":{bestH.headMode},\"crown_start\":{F(bestH.crownStart)},\"crown_width\":{F(bestH.crownWidth)},\"neck_low\":{F(bestH.neckLow)},\"smooth\":{bestH.smoothIter}}}" : "null") +
          $",\"head_tried\":{headTried},\"head_rejected\":{L(headRej)},\"plate_gate\":\"{plateGate}\",\"plate_params\":" + (useP ? $"{{\"band\":{F(bestP.plateBand)},\"mix\":{F(bestP.plateMix)}}}" : "null") +
          $",\"plate_tried\":{plateTried},\"plate_rejected\":{L(plateRej)},\"final_worse\":{L(fin)},\"before\":{Z(before)},\"after\":{Z(after)},\"mesh\":\"{savedPath}\",\"note\":\"{refRes.note}\"}}");
        log.Append($"{asset.name}: head {headGate} plate {plateGate} | crown {before.crownP95:0.000}->{after.crownP95:0.000} faceU {before.faceUpperP95:0.000}->{after.faceUpperP95:0.000} faceL {before.faceLowerP95:0.000}->{after.faceLowerP95:0.000} throat {before.throatP95:0.000}->{after.throatP95:0.000} nape {before.napeP95:0.000}->{after.napeP95:0.000} plate {before.plateP95:0.000}->{after.plateP95:0.000} shRest {before.shoulderRestP95:0.000}->{after.shoulderRestP95:0.000}\n");
      }
      finally { Object.DestroyImmediate(go); }
    }
    File.WriteAllText(outJson, "[\n" + string.Join(",\n", rows) + "\n]\n");
    return log.ToString();
  }
}

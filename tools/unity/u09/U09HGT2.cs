// U09 CP023 · height audit against the single source of truth (Data/Races/race_heights.json).
// Anatomical height (sole -> top of the skull, no helmet / crown / horns / weapon) is what the prefab is scaled to;
// the visual height (everything, incl. equipment) is reported separately.
//   headgear none | separate : anatomical = top of the body mesh in the head column (method MESH)
//   metal | hood | horns | goggles : the skull is covered or fused -> ESTIMATE from the head-joint height x k, where k = anatomical /
//   head-joint height measured on bare-headed characters of the same race (else of all bare-headed characters).
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09HGT2
{
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static string F(float v) => v.ToString("0.000", IC);

  /// <summary>World-space vertex bounds of every enabled renderer, skinned meshes baked (copy of U09HGT.TrueBounds: script run compiles one file).</summary>
  static Bounds TrueBounds(GameObject go)
  {
    bool first = true; var b = new Bounds();
    void Add(Vector3 p) { if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); }
    foreach (var r in go.GetComponentsInChildren<Renderer>())
    {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      if (r is SkinnedMeshRenderer s && s.sharedMesh)
      {
        var m = new Mesh(); s.BakeMesh(m, false);
        var tr = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
        foreach (var v in m.vertices) Add(tr.MultiplyPoint3x4(v));
        Object.DestroyImmediate(m);
      }
      else if (r is MeshRenderer && r.GetComponent<MeshFilter>()?.sharedMesh is Mesh mm)
        foreach (var v in mm.vertices) Add(r.transform.TransformPoint(v));
    }
    return b;
  }

  class M { public RaceHeightTable.Character c; public float target, visual, meshTop, headJoint, anat, k, scale, newScale; public string method = "", note = ""; public bool ok; }

  static M Measure(RaceHeightTable t, RaceHeightTable.Character c)
  {
    var m = new M { c = c, target = t.Target(c) };
    var a = AssetDatabase.LoadAssetAtPath<GameObject>(c.prefab); if (!a) { m.note = "prefab missing"; return m; }
    var g = (GameObject)Object.Instantiate(a); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    try
    {
      var an = g.GetComponentInChildren<Animator>(); if (an) an.enabled = false;
      m.scale = g.transform.localScale.y;
      var vb = TrueBounds(g); m.visual = vb.size.y; float floor = vb.min.y;
      // body mesh only (separate helmets / weapons excluded)
      var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).FirstOrDefault();
      Transform head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
      if (!smr) { m.note = "no skinned mesh"; return m; }
      var bm = new Mesh(); smr.BakeMesh(bm, false); var tr = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      var v = bm.vertices.Select(p => tr.MultiplyPoint3x4(p)).ToArray(); Object.DestroyImmediate(bm);
      float H = v.Max(p => p.y) - floor;
      if (head)
      {
        var pH = head.position; m.headJoint = pH.y - floor;
        float top = pH.y;
        foreach (var p in v) { float dx = p.x - pH.x, dz = p.z - pH.z; if (dx * dx + dz * dz < 0.0625f * H * H && p.y > top) top = p.y; }
        m.meshTop = top - floor;
      }
      else m.meshTop = H;
      m.ok = true; return m;
    }
    finally { Object.DestroyImmediate(g); }
  }

  /// <summary>apply: rescale the prefab roots so the anatomical height equals the target (locked characters are never touched).</summary>
  public static string Run(string outBase, bool apply, float tolerance)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var t = RaceHeightTable.Parse(File.ReadAllText(RaceHeightTable.AssetPath));
    var rows = t.characters.Select(c => Measure(t, c)).ToList();
    bool Bare(M m) => m.ok && m.headJoint > 0 && (m.c.headgear == "none" || m.c.headgear == "separate");
    var all = rows.Where(Bare).Select(m => m.meshTop / m.headJoint).OrderBy(x => x).ToList();
    float kAll = all.Count > 0 ? all[all.Count / 2] : 1.13f;
    foreach (var m in rows.Where(r => r.ok))
    {
      if (Bare(m) || m.headJoint <= 0) { m.anat = m.meshTop; m.method = m.headJoint <= 0 ? "MESH (no humanoid head)" : "MESH"; continue; }
      string kr = string.IsNullOrEmpty(m.c.estimate_race) ? m.c.race : m.c.estimate_race;   // CP024: e.g. DS uses bare-headed humans
      var same = rows.Where(r => Bare(r) && r.c.race == kr && kr != "").Select(r => r.meshTop / r.headJoint).OrderBy(x => x).ToList();
      m.k = same.Count > 0 ? same[same.Count / 2] : kAll;
      // CP023: an estimate can never exceed the measured top of the body mesh in the head column (BASE-Minotaur came out above its own visual height)
      m.anat = Mathf.Min(m.headJoint * m.k, m.meshTop);
      m.method = $"ESTIMATE head joint x {m.k:0.000} ({(same.Count > 0 ? "race " + kr + " n=" + same.Count : "all bare-headed n=" + all.Count)}); headgear {m.c.headgear}";
    }
    var log = new StringBuilder();
    foreach (var m in rows.Where(r => r.ok && r.anat > 0))
    {
      m.newScale = m.scale * m.target / m.anat;
      bool need = Mathf.Abs(m.anat / m.target - 1) > tolerance;
      // CP023: no automatic rescale from a weak estimate (generic k over all races) or of the 3 m boss (scale approved with its cape and throne)
      bool weak = m.method.Contains("all bare-headed"); bool boss = m.c.kind == "boss" && string.IsNullOrEmpty(m.c.estimate_race);  // CP024: GD fixed DS at 3,00 m anatomical
      if (apply && need && !m.c.locked && !weak && !boss)
      {
        var root = PrefabUtility.LoadPrefabContents(m.c.prefab);
        try { root.transform.localScale = Vector3.one * m.newScale; PrefabUtility.SaveAsPrefabAsset(root, m.c.prefab); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        m.note += "rescaled; ";
      }
      else if (need && m.c.locked) m.note += "LOCKED (other agent's work): not rescaled; ";
      else if (need && boss) m.note += "BOSS: not rescaled (GD decision: anatomical vs visual 3 m); ";
      else if (need && weak) m.note += "ESTIMATE (generic k): not rescaled, needs a bare-head reference; ";
      else if (!need) m.newScale = m.scale;
    }
    var csv = new StringBuilder("id,kind,race,sex,headgear,target_m,anatomical_m,dev_pct,visual_m,head_joint_m,method,scale_before,scale_after,locked,status,note\n");
    var js = new List<string>();
    foreach (var m in rows)
    {
      float dev = m.anat > 0 ? (m.anat / m.target - 1) * 100 : 0;
      string st = !m.ok ? "NOT AVAILABLE" : m.c.locked ? "LOCKED" : Mathf.Abs(dev) <= tolerance * 100 + 0.05f ? (m.method.StartsWith("ESTIMATE") ? "PASS (ESTIMATE)" : "PASS") : m.method.Contains("all bare-headed") ? "ESTIMATE (needs bare-head reference)" : "FAIL";
      csv.Append($"{m.c.id},{m.c.kind},{m.c.race},{m.c.sex},{m.c.headgear},{F(m.target)},{F(m.anat)},{dev.ToString("0.0", IC)},{F(m.visual)},{F(m.headJoint)},\"{m.method}\",{F(m.scale)},{F(m.newScale)},{m.c.locked},{st},\"{m.note}\"\n");
      js.Add($"{{\"id\":\"{m.c.id}\",\"kind\":\"{m.c.kind}\",\"race\":\"{m.c.race}\",\"sex\":\"{m.c.sex}\",\"headgear\":\"{m.c.headgear}\",\"target_m\":{F(m.target)},\"anatomical_m\":{F(m.anat)},\"dev_pct\":{dev.ToString("0.0", IC)},\"visual_m\":{F(m.visual)},\"head_joint_m\":{F(m.headJoint)},\"method\":\"{m.method}\",\"scale_before\":{F(m.scale)},\"scale_after\":{F(m.newScale)},\"locked\":{(m.c.locked ? "true" : "false")},\"status\":\"{st}\",\"note\":\"{m.note}\"}}");
      log.Append($"{m.c.id,-20} {m.c.headgear,-8} target {m.target:0.00} anat {m.anat:0.000} ({(m.anat > 0 ? (m.anat / m.target - 1) * 100 : 0):+0.0;-0.0}%) visual {m.visual:0.000} {m.method} {m.note}\n");
    }
    File.WriteAllText(outBase + ".csv", csv.ToString());
    File.WriteAllText(outBase + ".json", "[\n" + string.Join(",\n", js) + "\n]\n");
    log.Append($"k(all bare-headed) = {kAll:0.000} n={all.Count}\n");
    return log.ToString();
  }
}

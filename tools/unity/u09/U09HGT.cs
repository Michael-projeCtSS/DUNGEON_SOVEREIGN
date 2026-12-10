// U09 CP022 · height & proportion audit of the final Unity prefabs + metre-scale lineup boards.
// Height = baked skinned mesh in the bind pose (world space). Renderer.bounds of an unanimated SkinnedMeshRenderer is the
// importer's padded AABB, which is what made U09LDR scale heroes ~20 % too short (h0 2.0-2.25 for a 1.64 body).
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class U09HGT
{
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static string F(float v) => v.ToString("0.000", IC);

  /// <summary>World-space vertex bounds of every renderer of go in its current pose (skinned meshes baked).</summary>
  public static Bounds TrueBounds(GameObject go)
  {
    bool first = true; var b = new Bounds();
    void Add(Vector3 p) { if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); }
    foreach (var r in go.GetComponentsInChildren<Renderer>())
    {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      if (r is SkinnedMeshRenderer s && s.sharedMesh)
      {
        // measured on Unity 6000.6 (CP022): BakeMesh(m, false) returns vertices already in the renderer's world scale (checked against
        // the head bone height), BakeMesh(m, true) without it; so: unscaled TRS of the renderer x BakeMesh(false)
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

  static float BoundsHeight(GameObject go)
  {
    var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return 0;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b.size.y;
  }

  public class Row { public string id, group, sex; public float target, height, boundsH, legRatio, shoulderRatio, headRatio, scale; }

  static Row Measure(string path, string group, float target)
  {
    var a = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!a) return null;
    var g = (GameObject)Object.Instantiate(a); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    try
    {
      var an = g.GetComponentInChildren<Animator>(); if (an) an.enabled = false; // bind pose
      var b = TrueBounds(g);
      var row = new Row { id = a.name, group = group, target = target, height = b.size.y, boundsH = BoundsHeight(g), scale = g.transform.localScale.y,
        sex = a.name.Contains("Female") || a.name.EndsWith("_F") ? "F" : "M" };
      if (an && an.avatar && an.avatar.isHuman)
      {
        Transform B(HumanBodyBones h) => an.GetBoneTransform(h);
        float minY = b.min.y, H = b.size.y;
        var hips = B(HumanBodyBones.Hips); var la = B(HumanBodyBones.LeftUpperArm); var ra = B(HumanBodyBones.RightUpperArm);
        var neck = B(HumanBodyBones.Neck) ?? B(HumanBodyBones.Head);
        if (hips) row.legRatio = (hips.position.y - minY) / H;
        if (la && ra) row.shoulderRatio = Vector3.Distance(la.position, ra.position) / H;
        if (neck) row.headRatio = (b.max.y - neck.position.y) / H; // head + neck share of the height
      }
      return row;
    }
    finally { Object.DestroyImmediate(g); }
  }

  /// <summary>specs: "path|group|target;..." (target 0 = none). Writes JSON + CSV.</summary>
  public static string Audit(string specs, string outBase)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var rows = new List<Row>();
    foreach (var s in specs.Split(';').Where(x => x.Length > 0))
    {
      var p = s.Split('|'); var r = Measure(p[0], p[1], p.Length > 2 ? float.Parse(p[2], IC) : 0); if (r != null) rows.Add(r);
    }
    var csv = new StringBuilder("id,group,sex,target_m,height_m,renderer_bounds_m,dev_pct,leg_ratio,shoulder_ratio,head_neck_ratio,root_scale\n");
    var js = new StringBuilder("[\n");
    for (int i = 0; i < rows.Count; i++)
    {
      var r = rows[i]; string dev = r.target > 0 ? ((r.height / r.target - 1) * 100).ToString("0.0", IC) : "";
      csv.Append($"{r.id},{r.group},{r.sex},{(r.target > 0 ? F(r.target) : "")},{F(r.height)},{F(r.boundsH)},{dev},{F(r.legRatio)},{F(r.shoulderRatio)},{F(r.headRatio)},{F(r.scale)}\n");
      js.Append($"  {{\"id\":\"{r.id}\",\"group\":\"{r.group}\",\"sex\":\"{r.sex}\",\"target_m\":{(r.target > 0 ? F(r.target) : "null")},\"height_m\":{F(r.height)},\"renderer_bounds_m\":{F(r.boundsH)},\"dev_pct\":{(dev == "" ? "null" : dev)},\"leg_ratio\":{F(r.legRatio)},\"shoulder_ratio\":{F(r.shoulderRatio)},\"head_neck_ratio\":{F(r.headRatio)},\"root_scale\":{F(r.scale)}}}{(i + 1 < rows.Count ? "," : "")}\n");
    }
    js.Append("]\n");
    File.WriteAllText(outBase + ".csv", csv.ToString()); File.WriteAllText(outBase + ".json", js.ToString());
    return $"rows={rows.Count}";
  }

  /// <summary>Rescales the root of each prefab so its baked bind height equals the target. specs: "path|target;..."</summary>
  public static string FixScale(string specs)
  {
    var log = new StringBuilder();
    foreach (var s in specs.Split(';').Where(x => x.Length > 0))
    {
      var p = s.Split('|'); float target = float.Parse(p[1], IC);
      var root = PrefabUtility.LoadPrefabContents(p[0]);
      try
      {
        var an = root.GetComponentInChildren<Animator>(); bool en = an && an.enabled; if (an) an.enabled = false;
        root.transform.position = Vector3.zero;
        float h = TrueBounds(root).size.y; if (h < 0.05f) continue;
        float k = target / h; root.transform.localScale *= k;
        if (an) an.enabled = en;
        PrefabUtility.SaveAsPrefabAsset(root, p[0]);
        log.Append($"{Path.GetFileNameWithoutExtension(p[0])} {F(h)}->{F(target)} (x{k.ToString("0.000", IC)}); ");
      }
      finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    return log.ToString();
  }

  // ---------- lineup board ----------
  static Light Sun(string n, Vector3 e, float i, Color c) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }

  /// <summary>One row of prefabs, idle pose, orthographic front camera. ppm = pixels per metre (same for every board).
  /// Writes PNG + a JSON layout (x pixel centre, height) for the PIL overlay with the metre scale and labels.</summary>
  public static string Board(string paths, string outPng, int ppm, float viewH)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    RenderSettings.ambientMode = AmbientMode.Trilight;
    RenderSettings.ambientSkyColor = new Color(0.34f, 0.34f, 0.35f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
    Sun("Key", new Vector3(38, -30, 0), 1.6f, new Color(1f, 0.95f, 0.88f));
    Sun("Rim", new Vector3(20, 160, 0), 0.9f, new Color(0.92f, 0.93f, 1f)).shadows = LightShadows.None;
    Sun("Fill", new Vector3(55, 120, 0), 0.4f, new Color(0.9f, 0.9f, 0.92f)).shadows = LightShadows.None;
    var placed = new List<(GameObject g, string name, float h, float x)>();
    float x = 0;
    // reversed: the front camera mirrors world x, so the first path ends up on the left of the image
    foreach (var p in paths.Split(';').Where(s => s.Length > 0).Reverse())
    {
      var a = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!a) continue;
      var g = (GameObject)Object.Instantiate(a); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      var an = g.GetComponentInChildren<Animator>();
      if (an) { an.enabled = false; }
      float h = TrueBounds(g).size.y;
      if (an && an.runtimeAnimatorController) { an.enabled = true; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.SetFloat("Speed", 0); an.Update(0f); }
      foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
      var tb = TrueBounds(g);
      float w = Mathf.Max(0.75f, tb.size.x + 0.2f);
      x += w / 2; g.transform.position = new Vector3(x - tb.center.x, -tb.min.y, 0); x += w / 2;
      placed.Add((g, a.name, h, x - w / 2));
    }
    float span = x + 0.3f; int W = Mathf.CeilToInt(span * ppm), Hh = Mathf.CeilToInt(viewH * ppm);
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = viewH / 2;
    cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f); cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60;
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    cam.transform.SetPositionAndRotation(new Vector3(span / 2 - 0.15f, viewH / 2, 20), Quaternion.Euler(0, 180, 0));
    // the camera looks along -Z, so screen-right is world -X: mirror x into pixels accordingly
    var rt = new RenderTexture(W, Hh, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(W, Hh, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, Hh), 0, 0); t.Apply();
    File.WriteAllBytes(outPng, t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
    var lay = new StringBuilder("{\"ppm\":" + ppm + ",\"viewH\":" + viewH.ToString(IC) + ",\"W\":" + W + ",\"H\":" + Hh + ",\"items\":[");
    float left = span / 2 - 0.15f - span / 2f * ((float)W / ppm / span); // world x at pixel 0 (mirrored)
    lay.Append(string.Join(",", placed.Select(pl =>
    {
      float camX = cam.transform.position.x; float px = (camX - pl.x) * ppm + W / 2f;
      return $"{{\"name\":\"{pl.name}\",\"h\":{F(pl.h)},\"px\":{px.ToString("0", IC)}}}";
    })));
    lay.Append("]}");
    File.WriteAllText(Path.ChangeExtension(outPng, ".layout.json"), lay.ToString());
    return $"{placed.Count} placed, {W}x{Hh}";
  }
}

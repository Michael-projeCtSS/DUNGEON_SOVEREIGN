// U09 CP023 · HERO-TANK-B helmet fit under head motion (GD review CP022, P0-1). The helmet is a separate rigid mesh on the Head socket, so it
// follows the Head bone 1:1, but the skull, nape and hair under it were weighted to the neck and the clavicles: when the head pitched, the
// back of the head came out through the metal. Separating the helmet was not enough. Fix: every body vertex inside the helmet volume becomes
// 100 % Head (rigid skull under the helmet), below the rim the Head share fades out over a nape-guard band (neck, beard, hair ends), the real
// arm keeps its weights. Measured: vertices outside the outer helmet shell (visible poke-through) and inside the shell wall, in five poses.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Characters;
using DungeonSovereign.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class U09HELM
{
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_TANK_B.prefab";
  const int AZ = 48, EL = 24;
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static readonly (string n, float ny, float hy, float hp)[] Poses = { ("rest", 0, 0, 0), ("turnA", 15, 40, 25), ("turnB", -10, -30, -20), ("down35", 5, 0, 35), ("up30", -5, 0, -30) };

  class Field { public Vector3 c; public float[] minR = new float[AZ * EL], maxR = new float[AZ * EL]; public float[] rimY = new float[AZ], rimR = new float[AZ]; }

  static int Bin(Vector3 d, out int az)
  {
    float a = Mathf.Atan2(d.z, d.x); az = Mathf.Clamp((int)((a + Mathf.PI) / (2 * Mathf.PI) * AZ), 0, AZ - 1);
    float e = Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)); int el = Mathf.Clamp((int)((e + Mathf.PI / 2) / Mathf.PI * EL), 0, EL - 1);
    return el * AZ + az;
  }

  // helmet shell in the head frame (rest pose): per direction bin the inner and outer radius, per azimuth the rim height and rim radius
  static Field Build(Vector3[] hv, Matrix4x4 toHead)
  {
    var f = new Field(); var loc = hv.Select(p => toHead.MultiplyPoint3x4(p)).ToArray();
    var b = new Bounds(loc[0], Vector3.zero); foreach (var p in loc) b.Encapsulate(p); f.c = b.center;
    for (int i = 0; i < f.minR.Length; i++) { f.minR[i] = float.MaxValue; f.maxR[i] = -1; }
    for (int i = 0; i < AZ; i++) { f.rimY[i] = float.MaxValue; f.rimR[i] = 0; }
    foreach (var p in loc)
    {
      var d = p - f.c; int k = Bin(d, out int az); float r = d.magnitude;
      f.minR[k] = Mathf.Min(f.minR[k], r); f.maxR[k] = Mathf.Max(f.maxR[k], r);
      f.rimY[az] = Mathf.Min(f.rimY[az], d.y); f.rimR[az] = Mathf.Max(f.rimR[az], new Vector2(d.x, d.z).magnitude);
    }
    return f;
  }

  // mask: body vertices under the inner helmet surface in the rest pose (what the helmet must keep covered)
  static bool[] Under(Field f, Vector3[] body, Matrix4x4 toHead)
  {
    var m = new bool[body.Length];
    for (int i = 0; i < body.Length; i++) { var d = toHead.MultiplyPoint3x4(body[i]) - f.c; int k = Bin(d, out _); m[i] = f.maxR[k] >= 0 && d.magnitude <= f.minR[k] + 0.002f; }
    return m;
  }
  // in a pose: of the covered vertices, how many leave the inner surface (wall: inside the metal) or the outer surface (visible poke-through)
  static (int visible, int wall) Poke(Field f, Vector3[] body, Matrix4x4 toHead, bool[] mask)
  {
    int vis = 0, wall = 0;
    for (int i = 0; i < body.Length; i++)
    {
      if (!mask[i]) continue;
      var d = toHead.MultiplyPoint3x4(body[i]) - f.c; int k = Bin(d, out _); float r = d.magnitude;
      if (f.maxR[k] < 0) { vis++; continue; }                                  // moved into a direction the helmet does not cover
      if (r > f.maxR[k] + 0.002f) vis++; else if (r > f.minR[k] + 0.002f) wall++;
    }
    return (vis, wall);
  }

  static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
  static IEnumerable<(int b, float w)> Inf(BoneWeight w) { if (w.weight0 > 0) yield return (w.boneIndex0, w.weight0); if (w.weight1 > 0) yield return (w.boneIndex1, w.weight1); if (w.weight2 > 0) yield return (w.boneIndex2, w.weight2); if (w.weight3 > 0) yield return (w.boneIndex3, w.weight3); }
  static BoneWeight Pack(Dictionary<int, float> d)
  {
    var top = d.Where(kv => kv.Value > 1e-5f).OrderByDescending(kv => kv.Value).Take(4).ToArray(); float s = top.Sum(kv => kv.Value); if (s <= 0) s = 1; var w = new BoneWeight();
    if (top.Length > 0) { w.boneIndex0 = top[0].Key; w.weight0 = top[0].Value / s; } if (top.Length > 1) { w.boneIndex1 = top[1].Key; w.weight1 = top[1].Value / s; }
    if (top.Length > 2) { w.boneIndex2 = top[2].Key; w.weight2 = top[2].Value / s; } if (top.Length > 3) { w.boneIndex3 = top[3].Key; w.weight3 = top[3].Value / s; }
    return w;
  }
  static bool Under(Transform t, Transform root) { for (; t; t = t.parent) if (t == root) return true; return false; }

  class Rig { public GameObject go; public Animator an; public SkinnedMeshRenderer body; public MeshFilter helm; public Transform head, neck; public Mesh src; }
  static Rig Open()
  {
    var r = new Rig(); r.go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Pf)); r.go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    r.an = r.go.GetComponent<Animator>(); r.an.enabled = false; r.head = r.an.GetBoneTransform(HumanBodyBones.Head); r.neck = r.an.GetBoneTransform(HumanBodyBones.Neck);
    var mount = r.go.GetComponent<HeadgearMount>(); if (!mount.IsWorn) mount.Equip(mount.startHeadgear);
    r.helm = mount.Current.GetComponentsInChildren<MeshFilter>().OrderByDescending(m => m.sharedMesh.vertexCount).First();
    r.body = r.go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => !s.transform.IsChildOf(mount.Current.transform)).OrderByDescending(s => s.sharedMesh.vertexCount).First();
    r.src = r.body.sharedMesh;
    if (r.src.name.EndsWith("_HLM"))
    {
      var fbx = Directory.GetFiles(Path.GetDirectoryName(AssetDatabase.GetAssetPath(r.src)), "*.fbx").First().Replace('\\', '/');
      r.src = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().First(m => m.vertexCount == r.src.vertexCount);
    }
    return r;
  }
  // unscaled head frame in metres (Meshy FBX bones carry a x100 scale)
  static Matrix4x4 Frame(Transform h) => Matrix4x4.TRS(h.position, h.rotation, Vector3.one).inverse;
  static Vector3[] HelmWorld(Rig r) { var m = r.helm.transform.localToWorldMatrix; return r.helm.sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray(); }

  static Dictionary<string, (int, int)> MeasureAll(Rig r, Field f, bool[] mask)
  {
    var o = new Dictionary<string, (int, int)>(); var hr = r.head.rotation; var nr = r.neck.rotation; var right = r.go.transform.right;
    foreach (var (n, ny, hy, hp) in Poses)
    {
      r.neck.rotation = Quaternion.AngleAxis(ny, Vector3.up) * nr; r.head.rotation = Quaternion.AngleAxis(hp, right) * Quaternion.AngleAxis(hy, Vector3.up) * hr;
      o[n] = Poke(f, RigidRegionRepair.BakeWorld(r.body), Frame(r.head), mask);
      r.neck.rotation = nr; r.head.rotation = hr;
    }
    return o;
  }

  /// <summary>Measures BEFORE (source weights) and AFTER (rigid skull under the helmet, nape guard band in metres), applies when asked.</summary>
  public static string Run(string outJson, float band, float gap, bool withFace, bool apply)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var r = Open(); var sb = new StringBuilder();
    try
    {
      r.body.sharedMesh = r.src;
      var toHead = Frame(r.head); var f = Build(HelmWorld(r), toHead);
      // metal on the body (gorget, collar, pauldron rims) never joins the skull or the blend band: metal does not bend with the head (R of MetallicSmoothness)
      var mtex = RigidRegionRepair.ReadableCopy(r.body.sharedMaterial ? r.body.sharedMaterial.GetTexture("_MetallicGlossMap") : null);
      var uv = r.src.uv; int metalKept = 0;
      bool Metal(int i) => mtex != null && uv != null && uv.Length > i && mtex.GetPixelBilinear(uv[i].x, uv[i].y).r > 0.5f;
      // covered skull: body vertices under the inner helmet surface at rest, without body metal (the collar edge tucked under the rim stays with the body)
      var rest = RigidRegionRepair.BakeWorld(r.body); var mask = Under(f, rest, toHead); int metalUnder = 0;
      for (int i = 0; i < mask.Length; i++) if (mask[i] && Metal(i)) { mask[i] = false; metalUnder++; }
      int covered = mask.Count(x => x);
      var src = r.src.boneWeights; var bonesN = r.body.bones;
      var neckChain = new HashSet<int>(Enumerable.Range(0, bonesN.Length).Where(i => bonesN[i] && Under(bonesN[i], r.neck)));
      // share of the source weights already on the neck and head: the repair only redistributes weights the source rig gave to the neck and head;
      // body armour on the spine and clavicles (chest plate, pauldron rims) keeps its weights
      float NeckShare(int i) => Inf(src[i]).Where(x => neckChain.Contains(x.b)).Sum(x => x.w);
      // the open face under the helmet rim belongs to the skull too (whole face rigid down to the jaw, as RigidRegionRepair head mode 3)
      float Hb = rest.Max(p => p.y) - rest.Min(p => p.y); var pH = r.head.position; float hl = RigidRegionRepair.HeadLength(rest, pH, Hb); var fw = r.go.transform.forward;
      var rigidMask = (bool[])mask.Clone(); int face = 0;
      if (withFace) for (int i = 0; i < rest.Length; i++)
      {
        if (rigidMask[i]) continue; var d = rest[i] - pH; var hz = new Vector2(d.x, d.z).magnitude;
        // CP023: the whole face down to the jaw (narrower masks - helmet cavity, neck share, metal - tore the face: this Meshy rig weights the
        // face to the clavicles). Pauldron rims and the chest plate fused into the body follow it in extreme poses: separate geometry, not weights.
        if (Vector3.Dot(d, fw) > 0f && d.y >= -0.45f * hl && hz < 1.1f * hl) { rigidMask[i] = true; face++; }
      }
      var before = MeasureAll(r, f, mask);
      var bones = r.body.bones; int hi = System.Array.IndexOf(bones, r.head);
      var headChain = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(i => bones[i] && Under(bones[i], r.head)));
      var lA = r.an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var rA = r.an.GetBoneTransform(HumanBodyBones.RightUpperArm);
      var arm = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(i => bones[i] && (Under(bones[i], lA) || Under(bones[i], rA))));
      var lS = r.an.GetBoneTransform(HumanBodyBones.LeftShoulder) ?? lA; var rS = r.an.GetBoneTransform(HumanBodyBones.RightShoulder) ?? rA;
      var shoulder = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(i => bones[i] && (Under(bones[i], lS) || Under(bones[i], rS))));
      var W = (BoneWeight[])src.Clone(); int rigid = 0, blended = 0;
      var metalPts = Enumerable.Range(0, rest.Length).Where(i => !rigidMask[i] && rest[i].y > r.head.position.y - 0.45f && Metal(i)).Select(i => rest[i]).ToArray();
      var mpts = Enumerable.Range(0, rest.Length).Where(i => rigidMask[i]).Select(i => rest[i]).ToArray();
      // the skull under the helmet is rigid; outside it the Head share falls off with the distance to the covered skull (nape guard, beard, hair ends)
      for (int i = 0; i < rest.Length; i++)
      {
        float t;
        if (rigidMask[i]) t = 1f;
        else
        {
          if (rest[i].y < r.head.position.y - 0.35f) continue;
          float dmin = float.MaxValue; foreach (var q in mpts) { float dd = (q - rest[i]).sqrMagnitude; if (dd < dmin) dmin = dd; }
          t = 1f - Smooth(0f, band, Mathf.Sqrt(dmin));
          t *= Smooth(0.05f, 0.35f, NeckShare(i));
          if (t > 0.001f)
          {
            if (Metal(i)) { metalKept++; continue; }
            float dm = float.MaxValue; foreach (var q in metalPts) { float dd = (q - rest[i]).sqrMagnitude; if (dd < dm) dm = dd; }
            t *= Smooth(0.015f, gap, Mathf.Sqrt(dm));                            // metal edge texels (within 1.5 cm) count as metal; fade to zero before it: no seam at the collar
          }
        }
        // inside the skull and face only the real arm is protected (Meshy weights the jaw to the clavicles); in the blend band the whole shoulder
        float armShare = Inf(src[i]).Where(x => (rigidMask[i] ? arm : shoulder).Contains(x.b)).Sum(x => x.w); t *= 1f - Mathf.Clamp01(armShare);
        if (t <= 0.001f) continue;
        var dct = new Dictionary<int, float>();
        foreach (var (b, w) in Inf(src[i])) { int k = headChain.Contains(b) ? hi : b; dct[k] = (dct.TryGetValue(k, out var x) ? x : 0) + w * (1 - t); }
        dct[hi] = (dct.TryGetValue(hi, out var y) ? y : 0) + t; W[i] = Pack(dct); if (t >= 0.999f) rigid++; else blended++;
      }
      var copy = Object.Instantiate(r.src); copy.name = r.src.name + "_HLM"; copy.boneWeights = W; r.body.sharedMesh = copy;
      var after = MeasureAll(r, f, mask);
      // the no-hidden-regression strain gate on the same mesh (face, crown, neck, shoulders), reported next to the poke counts
      r.body.sharedMesh = r.src; var sB = RigStrain.Measure(r.go, r.body, r.an); r.body.sharedMesh = copy; var sA = RigStrain.Measure(r.go, r.body, r.an);
      string F(float v) => v.ToString("0.000", IC);
      string Z(RigStrain.Metrics m) => "{" + string.Join(",", RigStrain.Metrics.Zones.Where(z => z != "plate").Select(z => $"\"{z}\":{F(m.Zone(z))}")) + "}";
      string P(Dictionary<string, (int, int)> m) => "{" + string.Join(",", m.Select(kv => $"\"{kv.Key}\":{{\"visible\":{kv.Value.Item1},\"wall\":{kv.Value.Item2}}}")) + "}";
      string saved = "";
      if (apply)
      {
        var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(r.src)).Replace('\\', '/'); var path = dir + "/SK_HERO_TANK_B_HLM.asset";
        var ex = AssetDatabase.LoadAssetAtPath<Mesh>(path); Mesh assign;
        if (ex) { EditorUtility.CopySerialized(copy, ex); assign = ex; } else { AssetDatabase.CreateAsset(copy, path); assign = copy; }
        var root = PrefabUtility.LoadPrefabContents(Pf);
        try { root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.name == r.body.name).sharedMesh = assign; PrefabUtility.SaveAsPrefabAsset(root, Pf); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets(); saved = path;
      }
      var json = $"{{\"id\":\"HERO-TANK-B\",\"band_m\":{F(band)},\"covered_verts\":{covered},\"face_rigid\":{(withFace ? "true" : "false")},\"face_verts\":{face},\"metal_kept\":{metalKept},\"metal_under_rim_excluded\":{metalUnder},\"metal_gap_m\":{F(gap)},\"rigid_verts\":{rigid},\"blended_verts\":{blended},\"poke_before\":{P(before)},\"poke_after\":{P(after)},\"strain_before\":{Z(sB)},\"strain_after\":{Z(sA)},\"applied\":{(apply ? "true" : "false")},\"mesh\":\"{saved}\",\"method\":\"helmet shell height field (48x24 direction bins in the head frame): visible = vertex outside the outer shell within 6 cm, wall = inside the shell wall\"}}";
      if (!string.IsNullOrEmpty(outJson)) { Directory.CreateDirectory(Path.GetDirectoryName(outJson)); File.WriteAllText(outJson, json); }
      sb.Append(json);
    }
    finally { Object.DestroyImmediate(r.go); }
    return sb.ToString();
  }

  static void Shot(Camera cam, string path, Vector3 from, Vector3 at)
  {
    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
    var rt = new RenderTexture(900, 900, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(900, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); t.Apply();
    File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
  }

  /// <summary>Stills with the helmet worn: views back / q3 / side x poses turnA / down35 / up30. Camera from the rest head position (identical for BEFORE and AFTER).</summary>
  public static string Stills(string outDir, string tag)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.36f, 0.37f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.22f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.08f);
    foreach (var (n, e, i) in new[] { ("Key", new Vector3(30, -35, 0), 1.5f), ("Fill", new Vector3(20, 140, 0), 0.7f) }) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.transform.eulerAngles = e; }
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.09f, 0.1f, 0.12f); cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.02f; cam.fieldOfView = 24;
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    Directory.CreateDirectory(outDir);
    var r = Open();
    try
    {
      if (tag == "BEFORE") r.body.sharedMesh = r.src;
      var at = r.head.position + Vector3.up * 0.05f; var hr = r.head.rotation; var nr = r.neck.rotation; var right = r.go.transform.right;
      var views = new (string n, Vector3 o)[] { ("back", new Vector3(-0.3f, 0.12f, -0.75f)), ("q3", new Vector3(0.5f, 0.08f, 0.65f)), ("side", new Vector3(0.8f, 0.04f, 0)) };
      foreach (var (pn, ny, hy, hp) in Poses.Where(p => p.n != "rest" && p.n != "turnB"))
      {
        r.neck.rotation = Quaternion.AngleAxis(ny, Vector3.up) * nr; r.head.rotation = Quaternion.AngleAxis(hp, right) * Quaternion.AngleAxis(hy, Vector3.up) * hr;
        foreach (var s in r.go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
        foreach (var (vn, o) in views) Shot(cam, Path.Combine(outDir, $"TANK_B_{tag}_{pn}_{vn}.png"), at + o, at);
        r.neck.rotation = nr; r.head.rotation = hr;
      }
    }
    finally { Object.DestroyImmediate(r.go); }
    return outDir;
  }
}

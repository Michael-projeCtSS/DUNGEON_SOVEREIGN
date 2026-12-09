using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Dev; using DungeonSovereign.Characters;
/// U09 · DS mesh diagnosis reels (owner: DS-CAPE-V3-B REJECT_ART). Three close views side by side (front | side | back,
/// 640x1080 each, the character fills the height), real Play Mode Animator + WeaponGrip. Options: no cape (renderer and
/// Cloth removed: test A), no weapon, cape only (test B, Cloth constraints drawn as gizmo spheres).
public static class U09DSDiag {
  public static readonly (string st, float len, float speed)[] Seq = {
    ("Boss_Idle", 2.0f, 0), ("Boss_Locomotion", 4.0f, 1.64f), ("Boss_Locomotion", 2.5f, 5.74f), ("Boss_Locomotion", 1.2f, 1.64f), ("Boss_CombatStance", 1.2f, 0),
    ("Boss_Attack2H_Sweep", 1.6f, 0), ("Boss_Attack2H_Overhead", 1.5f, 0), ("Boss_Attack2H_Combo", 2.1f, 0), ("Boss_HeavyStrike", 2.4f, 0),
    ("Boss_CastIce", 2.6f, 0), ("Boss_Summon", 3.6f, 0), ("Boss_Aura", 3.6f, 0), ("Boss_Turn180", 1.6f, 0), ("Boss_CombatStance", 1.0f, 0) };
  public static string Stage(string prefab, bool noCape, bool noWeapon, bool noBody) {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.55f, 0.57f, 0.62f); RenderSettings.ambientEquatorColor = new Color(0.32f, 0.32f, 0.35f);
    var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.eulerAngles = new Vector3(35, -25, 0); key.shadows = LightShadows.Soft;
    var fill = new GameObject("Fill").AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = 0.9f; fill.transform.eulerAngles = new Vector3(25, 150, 0);
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 8;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.16f, 0.165f, 0.175f)); gm.SetFloat("_Smoothness", 0.05f); ground.GetComponent<Renderer>().sharedMaterial = gm;
    var lm = new Material(gm); lm.SetColor("_BaseColor", new Color(0.32f, 0.33f, 0.36f));
    for (int i = -40; i <= 40; i++) foreach (bool x in new[] { true, false }) {
      var l = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(l.GetComponent<Collider>());
      l.transform.position = x ? new Vector3(i, 0.002f, 0) : new Vector3(0, 0.002f, i); l.transform.localScale = x ? new Vector3(0.02f, 0.002f, 80) : new Vector3(80, 0.002f, 0.02f); l.GetComponent<Renderer>().sharedMaterial = lm; }
    var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab)); hero.name = "Subject";
    PrefabUtility.UnpackPrefabInstance(hero, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    hero.transform.position = new Vector3(0, 0, -14);
    var smrs = hero.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    if (noCape) {
      foreach (var r in smrs.Where(r => r.name.Contains("Cape"))) { var c = r.GetComponent<Cloth>(); if (c) Object.DestroyImmediate(c); r.gameObject.SetActive(false); }
      foreach (var c in hero.GetComponentsInChildren<CapeClothRig>(true)) Object.DestroyImmediate(c);
      foreach (var c in hero.GetComponentsInChildren<CapeChain>(true)) Object.DestroyImmediate(c);
      foreach (var c in hero.GetComponentsInChildren<CapsuleCollider>(true)) Object.DestroyImmediate(c);
    }
    if (noBody) foreach (var r in smrs.Where(r => !r.name.Contains("Cape"))) r.enabled = false;
    if (noWeapon) { var w = hero.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("PF_U09_DS_Greatsword")); if (w) w.gameObject.SetActive(false); }
    return $"stage noCape={noCape} noWeapon={noWeapon} noBody={noBody}";
  }
  public static string Record(string outDir, float dist, float lookH) => RecordV(outDir, dist, lookH, false);
  /// viz: Cloth particles as dots coloured by their max distance (red = pinned, green = free at 0.5 m) and the cloth
  /// collision capsules as translucent bodies (test B).
  public static string RecordV(string outDir, float dist, float lookH, bool viz) {
    if (!Application.isPlaying) return "not in Play Mode";
    var hero = GameObject.Find("Subject");
    Cloth cloth = null; var dots = new List<(Transform t, int i)>(); var caps = new List<(Transform t, CapsuleCollider c)>();
    if (viz) {
      cloth = hero.GetComponentInChildren<Cloth>();
      var co = cloth.coefficients; var mats = new Material[6];
      for (int m = 0; m < 6; m++) { mats[m] = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mats[m].SetColor("_BaseColor", Color.Lerp(new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.3f), m / 5f)); }
      for (int i = 0; i < co.Length; i += 3) {
        var d = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.localScale = Vector3.one * 0.03f;
        d.GetComponent<Renderer>().sharedMaterial = mats[Mathf.Clamp(Mathf.RoundToInt(co[i].maxDistance / 0.5f * 5), 0, 5)]; dots.Add((d.transform, i)); }
      var cm = new Material(Shader.Find("Universal Render Pipeline/Lit")); cm.SetColor("_BaseColor", new Color(0.35f, 0.55f, 0.9f, 0.35f));
      cm.SetFloat("_Surface", 1); cm.SetFloat("_Blend", 0); cm.SetOverrideTag("RenderType", "Transparent"); cm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      cm.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); cm.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); cm.SetInt("_ZWrite", 0); cm.renderQueue = 3000;
      foreach (var c in cloth.capsuleColliders) { var g = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial = cm; caps.Add((g.transform, c)); }
    } var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    foreach (var s in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
    var hips = an.GetBoneTransform(HumanBodyBones.Hips);
    var cams = new List<Camera>();
    for (int i = 0; i < 3; i++) {
      var c = new GameObject("Cam" + i).AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 32; c.nearClipPlane = 0.1f; c.farClipPlane = 80;
      c.rect = new Rect(i / 3f, 0, 1 / 3f, 1); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
      c.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cams.Add(c); }
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; var starts = new List<int>(); int acc = 0;
    foreach (var s in Seq) { starts.Add(acc); acc += Mathf.RoundToInt(s.len * fps); }
    File.WriteAllLines(Path.Combine(outDir, "..", "chapters.txt"), Seq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}{(b.speed > 0 ? $" {b.speed:0.00} m/s" : "")}"));
    an.Play(Seq[0].st, 0, 0f); float spd = 0, camYaw = 0;
    FrameRecorder.Begin(cams.ToArray(), outDir, acc, fps, 1920, 1080, i => {
      int k = starts.FindLastIndex(x => x <= i);
      if (k > 0 && i == starts[k] && Seq[k].st != Seq[k - 1].st) an.CrossFade(Seq[k].st, 0.25f, 0, 0f);
      spd = Mathf.MoveTowards(spd, Seq[k].speed, 12f / fps); if (Seq[k].st != "Boss_Locomotion") spd = 0;
      an.SetFloat("Speed", spd); hero.transform.position += hero.transform.forward * spd / fps;
      camYaw = i == 0 ? hero.transform.eulerAngles.y : Mathf.LerpAngle(camYaw, hero.transform.eulerAngles.y, 1f - Mathf.Exp(-1.6f / fps));
      var q = Quaternion.Euler(0, camYaw, 0); Vector3 p = new Vector3(hips.position.x, 0, hips.position.z);
      Vector3[] dirs = { Quaternion.Euler(0, 15, 0) * Vector3.forward, Vector3.right, Vector3.back };
      if (viz) {
        var vs = cloth.vertices; var rb = cloth.GetComponent<SkinnedMeshRenderer>().rootBone;   // cloth particles live in root-bone space
        foreach (var (t, vi) in dots) t.position = rb.position + rb.rotation * vs[vi];
        foreach (var (t, c) in caps) { var ct = c.transform; t.position = ct.TransformPoint(c.center); t.rotation = ct.rotation;
          float r = c.radius * ct.lossyScale.x, h = c.height * ct.lossyScale.y; t.localScale = new Vector3(2 * r, h / 2, 2 * r); }
      }
      for (int c = 0; c < 3; c++) { var o = q * dirs[c] * dist + Vector3.up * lookH; cams[c].transform.SetPositionAndRotation(p + o, Quaternion.LookRotation(p + Vector3.up * lookH - (p + o))); }
    });
    return $"recording {acc} frames -> {outDir}";
  }
  public static string Probe() {
    var cl = Object.FindAnyObjectByType<Cloth>(); var smr = cl.GetComponent<SkinnedMeshRenderer>(); var m = new Mesh(); smr.BakeMesh(m, true);
    var v = cl.vertices; int i = v.Length / 2;
    return $"cloth {v[i]} | TransformPoint {cl.transform.TransformPoint(v[i])} | baked local {m.vertices[i]} -> world {cl.transform.TransformPoint(m.vertices[i])} | root {smr.rootBone?.name} {smr.rootBone?.position} | t {cl.transform.position} {cl.transform.lossyScale}";
  }
  public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

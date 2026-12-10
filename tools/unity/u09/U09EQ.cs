using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Characters; using DungeonSovereign.Dev;
/// U09 · GLOBAL CHARACTER EQUIPMENT STANDARD · representative demo (HERO-TANK).
/// BEFORE: PF_U09_HERO_TANK (Meshy, helmet fused into the head mesh, skinned to neck+head).
/// AFTER : PF_U09_HERO_TANK_B (Meshy body generated without the helmet: full skull and short hair) + PF_U09_HELM_TANK,
///         an independent rigid helmet (Meshy prop, fitted in Blender by tools/blender/u09_helmet_fit.py) on the Head socket
///         through HeadgearMount (equip / unequip / swap).
/// Import() -> Stage() (edit mode, saves U09_EquipmentGate.unity) -> Play Mode -> Record(outDir) -> Status().
/// ART REVIEW REQUIRED: working assets, ACCEPT_ART only by the owner.
public static class U09EQ {
  const string Dir = "Assets/DungeonSovereign/Art/Characters/Heroes/HERO-TANK-B/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/";
  const string HelmPf = Pf + "PF_U09_HELM_TANK.prefab", BodyB = Pf + "PF_U09_HERO_TANK_B.prefab", BodyA = Pf + "PF_U09_HERO_TANK.prefab";
  const string Scene = "Assets/DungeonSovereign/Scenes/Characters/U09_EquipmentGate.unity";
  static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));

  public static string Import() {
    // body first: U09LDR.ImportKind("Heroes", <repo>/.local/meshy/heroes/rig, <repo>/.local/meshy/heroes/tex, "HERO-TANK-B")
    string r = "body: " + (AssetDatabase.LoadAssetAtPath<GameObject>(BodyB) != null ? "ok" : "MISSING");
    string fit = Root + "/.local/meshy/equipment/HERO-TANK/fit/";
    string hf = Dir + "SM_HERO_TANK_HELM.fbx"; File.Copy(fit + "HERO-TANK_HELM.fbx", hf, true);
    var tex = new Dictionary<string, string>();
    foreach (var k in new[] { "BaseColor", "Normal", "MetallicSmoothness" }) { string d = Dir + $"T_HERO_TANK_HELM_{k}.png"; File.Copy(fit + $"T_HERO-TANK_HELM_{k}.png", d, true); tex[k] = d; }
    AssetDatabase.Refresh();
    foreach (var kv in tex) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(kv.Value);
      ti.textureType = kv.Key == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = kv.Key == "BaseColor"; ti.maxTextureSize = 2048; ti.mipmapEnabled = true;
      if (kv.Key == "MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput;
      ti.SaveAndReimport(); }
    var mi = (ModelImporter)AssetImporter.GetAtPath(hf);
    mi.animationType = ModelImporterAnimationType.None; mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.None;
    mi.importCameras = mi.importLights = false; mi.globalScale = 1f; mi.useFileScale = true; mi.SaveAndReimport();
    string matPath = Dir + "M_HERO_TANK_HELM.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["BaseColor"])); mat.SetColor("_BaseColor", Color.white);
    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["Normal"])); mat.EnableKeyword("_NORMALMAP");
    mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["MetallicSmoothness"])); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
    mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f); EditorUtility.SetDirty(mat);
    // rest-pose placement: the helmet FBX is normalised (origin at the Head joint, 1 unit = body height, see
    // tools/blender/u09_helmet_fit.py); scale it by the body height measured here, put it on the Head joint, and turn it
    // so the open face points forward (+Z): the lower third of a helmet with an open face has its centroid at the back.
    var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "SK_HERO_TANK_B_Rig.fbx"));
    var helm = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(hf));
    var head = body.GetComponentsInChildren<Transform>().First(t => t.name == "mixamorig:Head");
    var smr = body.GetComponentInChildren<SkinnedMeshRenderer>(); var baked = new Mesh(); smr.BakeMesh(baked);
    var bw = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
    var ys = baked.vertices.Select(v => bw.MultiplyPoint3x4(v).y).ToArray(); float bodyH = ys.Max() - ys.Min();
    var mf = helm.GetComponentInChildren<MeshFilter>();
    Matrix4x4 Place(bool flip) => Matrix4x4.TRS(head.position, Quaternion.Euler(0, flip ? 180 : 0, 0), Vector3.one * bodyH) * mf.transform.localToWorldMatrix;
    float BackZ(Matrix4x4 W) { var p = mf.sharedMesh.vertices.Select(v => W.MultiplyPoint3x4(v)).ToArray(); float lo = p.Min(q => q.y), hi = p.Max(q => q.y);
      var band = p.Where(q => q.y < lo + 0.35f * (hi - lo)).ToArray(); return band.Average(q => q.z) - p.Average(q => q.z); }
    bool flip = BackZ(Place(false)) > 0f;
    Matrix4x4 rel = head.worldToLocalMatrix * Place(flip);
    var root = new GameObject("PF_U09_HELM_TANK");
    var child = new GameObject("SM_HERO_TANK_HELM"); child.transform.SetParent(root.transform, false);
    child.transform.localPosition = rel.GetColumn(3); child.transform.localRotation = rel.rotation; child.transform.localScale = rel.lossyScale;
    child.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
    var mr = child.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
    PrefabUtility.SaveAsPrefabAsset(root, HelmPf);
    Object.DestroyImmediate(root); Object.DestroyImmediate(body); Object.DestroyImmediate(helm);
    // body prefab: headgear slot
    var pf = PrefabUtility.LoadPrefabContents(BodyB);
    var hm = pf.GetComponent<HeadgearMount>(); if (hm == null) hm = pf.AddComponent<HeadgearMount>();
    hm.startHeadgear = AssetDatabase.LoadAssetAtPath<GameObject>(HelmPf); hm.covers = BodyCoverage.Hair | BodyCoverage.Ears;
    PrefabUtility.SaveAsPrefabAsset(pf, BodyB); PrefabUtility.UnloadPrefabContents(pf);
    AssetDatabase.SaveAssets();
    bool rigid = HeadgearMount.IsRigid(AssetDatabase.LoadAssetAtPath<GameObject>(HelmPf), out var why);
    return r + $"\nhelmet: bodyH={bodyH:0.000} flip={flip} rigid={rigid} {why} local pos={rel.GetColumn(3)} rot={rel.rotation.eulerAngles} scale={rel.lossyScale}";
  }

  static Light Sun(string n, Vector3 e, float i, Color c) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }

  /// edit mode: BEFORE (left) and AFTER (right) side by side, neutral studio light
  public static string Stage() {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight;
    RenderSettings.ambientSkyColor = new Color(0.34f, 0.34f, 0.35f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
    Sun("Key", new Vector3(32, -35, 0), 1.6f, new Color(1f, 0.95f, 0.88f));
    Sun("Rim", new Vector3(20, 160, 0), 0.9f, new Color(0.92f, 0.93f, 1f)).shadows = LightShadows.None;
    Sun("Fill", new Vector3(50, 120, 0), 0.45f, new Color(0.9f, 0.9f, 0.92f)).shadows = LightShadows.None;
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 4;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); gm.SetFloat("_Smoothness", 0.2f);
    ground.GetComponent<Renderer>().sharedMaterial = gm;
    var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/DungeonSovereign/Animation/AC_DS_Humanoid_Test.controller");
    foreach (var (p, x, n) in new[] { (BodyA, -1.1f, "BEFORE"), (BodyB, 1.1f, "AFTER") }) {
      var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
      g.name = "EQ_" + n; g.transform.position = new Vector3(x, 0, 0);
      var an = g.GetComponent<Animator>(); an.runtimeAnimatorController = ctrl; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
      foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
      var probe = g.AddComponent<HeadTurnProbe>(); probe.weight = 0f;
    }
    EditorSceneManager.SaveScene(scene, Scene);
    return Scene;
  }

  // timeline (seconds): head program, helmet off/on, combat, walk
  static readonly (float t, string what)[] Chapters = {
    (0f, "Obrót / pochylenie / przechył głowy od pozy spoczynkowej (hełm)"), (6f, "Zdjęcie hełmu (Unequip) · ta sama głowa"), (10f, "Założenie hełmu (Equip)"),
    (12.5f, "Atak"), (14.5f, "Zaklęcie"), (17f, "Trafienie"), (18.4f, "Chód") };
  const float Total = 21.4f;

  public static string Record(string outDir, int w, int h) {
    if (!Application.isPlaying) return "not in Play Mode";
    var A = GameObject.Find("EQ_BEFORE"); var B = GameObject.Find("EQ_AFTER");
    var ans = new[] { A.GetComponent<Animator>(), B.GetComponent<Animator>() };
    var probes = new[] { A.GetComponent<HeadTurnProbe>(), B.GetComponent<HeadTurnProbe>() };
    var mount = B.GetComponent<HeadgearMount>();
    foreach (var a in ans) a.Play("Locomotion", 0, 0f);
    Camera Cam(string n, Rect r, float fov) { var c = new GameObject(n).AddComponent<Camera>(); c.enabled = false; c.rect = r; c.fieldOfView = fov; c.nearClipPlane = 0.03f;
      c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
      c.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; return c; }
    // top: head close-ups 3/4 front; bottom: full body
    var cams = new List<(Camera c, GameObject g, bool close)>();
    cams.Add((Cam("A_close", new Rect(0, 0.5f, 0.5f, 0.5f), 24), A, true)); cams.Add((Cam("B_close", new Rect(0.5f, 0.5f, 0.5f, 0.5f), 24), B, true));
    cams.Add((Cam("A_full", new Rect(0, 0, 0.5f, 0.5f), 30), A, false)); cams.Add((Cam("B_full", new Rect(0.5f, 0, 0.5f, 0.5f), 30), B, false));
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; int frames = Mathf.RoundToInt(Total * fps);
    File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"), Chapters.Select(c => $"{c.t:0.00} {c.what}"));
    float spd = 0;
    FrameRecorder.Begin(cams.Select(c => c.c).ToArray(), outDir, frames, fps, w, h, i => {
      float t = i / (float)fps;
      foreach (var p in probes) { p.weight = t < 12.2f ? Mathf.Clamp01(t * 2f) * Mathf.Clamp01((12.2f - t) * 2f) : 0f; p.restBase = p.weight; }
      if (i == Mathf.RoundToInt(6.5f * fps)) mount.Unequip();
      if (i == Mathf.RoundToInt(10.3f * fps)) mount.Equip(mount.startHeadgear);
      if (i == Mathf.RoundToInt(12.5f * fps)) foreach (var a in ans) a.CrossFade("Attack", 0.2f, 0, 0f);
      if (i == Mathf.RoundToInt(14.5f * fps)) foreach (var a in ans) a.CrossFade("Cast", 0.2f, 0, 0f);
      if (i == Mathf.RoundToInt(17f * fps)) foreach (var a in ans) a.CrossFade("Hit", 0.15f, 0, 0f);
      if (i == Mathf.RoundToInt(18.4f * fps)) foreach (var a in ans) a.CrossFade("Locomotion", 0.25f, 0, 0f);
      spd = Mathf.MoveTowards(spd, t >= 18.6f ? 1.4f : 0f, 6f / fps);
      foreach (var a in ans) a.SetFloat("Speed", spd);
      foreach (var (c, g, close) in cams) {
        var an = g.GetComponent<Animator>();
        if (close) { var hd = an.GetBoneTransform(HumanBodyBones.Head); var at = hd.position + Vector3.up * 0.06f; var from = at + g.transform.rotation * new Vector3(0.28f, 0.06f, 0.85f);
          c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); }
        else { var at = g.transform.position + Vector3.up * 0.6f; var from = at + g.transform.rotation * new Vector3(0.55f, 0.15f, 1.95f);
          c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); }
      }
    });
    return $"recording {frames} frames -> {outDir}";
  }

  public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }

  /// edit mode stills: BEFORE/AFTER head close-ups with the head posed (yaw 40, pitch 20), helmet on / off, 4 angles
  public static string Stills(string outDir) {
    Directory.CreateDirectory(outDir);
    var A = GameObject.Find("EQ_BEFORE"); var B = GameObject.Find("EQ_AFTER");
    var mount = B.GetComponent<HeadgearMount>();
    var cam = new GameObject("StillCam").AddComponent<Camera>(); cam.fieldOfView = 24; cam.nearClipPlane = 0.03f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var rt = new RenderTexture(900, 900, 24) { antiAliasing = 4 }; var tex = new Texture2D(900, 900, TextureFormat.RGB24, false);
    var outs = new List<string>();
    void Shot(GameObject g, string name, Vector3 off) {
      var an = g.GetComponent<Animator>(); var hd = an.GetBoneTransform(HumanBodyBones.Head); var at = hd.position + Vector3.up * 0.05f; var from = at + g.transform.rotation * off;
      cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
      RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
      var f = Path.Combine(outDir, name + ".png"); File.WriteAllBytes(f, tex.EncodeToPNG()); outs.Add(f); }
    var views = new (string n, Vector3 o)[] { ("front", new Vector3(0, 0.04f, 0.8f)), ("q3", new Vector3(0.5f, 0.08f, 0.65f)), ("side", new Vector3(0.8f, 0.04f, 0)), ("back", new Vector3(-0.3f, 0.12f, -0.75f)) };
    foreach (var pose in new[] { ("rest", Vector3.zero), ("turn", new Vector3(20, 40, 10)) }) {
      var saved = new Dictionary<Transform, Quaternion>();
      foreach (var g in new[] { A, B }) { var an = g.GetComponent<Animator>(); foreach (var hb in new[] { HumanBodyBones.Neck, HumanBodyBones.Head }) { var t = an.GetBoneTransform(hb); saved[t] = t.localRotation; }
        var q = Quaternion.AngleAxis(pose.Item2.y, g.transform.up) * Quaternion.AngleAxis(pose.Item2.x, g.transform.right) * Quaternion.AngleAxis(pose.Item2.z, g.transform.forward);
        var nk = an.GetBoneTransform(HumanBodyBones.Neck); var h = an.GetBoneTransform(HumanBodyBones.Head);
        nk.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.35f) * nk.rotation; h.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.65f) * h.rotation; }
      foreach (var v in views) {
        Shot(A, $"A_{pose.Item1}_{v.n}", v.o);
        if (!mount.IsWorn) mount.Equip(mount.startHeadgear);
        Shot(B, $"B_{pose.Item1}_{v.n}_helm", v.o);
        mount.Unequip(); Shot(B, $"B_{pose.Item1}_{v.n}_bare", v.o);
      }
      foreach (var kv in saved) kv.Key.localRotation = kv.Value;
    }
    Object.DestroyImmediate(cam.gameObject); rt.Release();
    return string.Join("\n", outs.Select(Path.GetFileName));
  }
}

// U09 · Armory / Weapon Factory (Meshy image_to_3d static props) -> Unity URP prefabs + review renders.
// unity command --project-path . script run --file AgentScripts/U09ARM.cs --entry U09ARM.ImportAll --args '["<abs src dir>", "ARM-SWORD,ARM-AXE"]'
// unity command --project-path . script run --file AgentScripts/U09ARM.cs --entry U09ARM.Display --args '["armory_v1"]'
// Sizes are real-world longest dimensions (metres, ESTIMATE from the class of item); grip points are ESTIMATES for later socket work.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class U09ARM {
  const string Art = "Assets/DungeonSovereign/Art/Equipment/U09/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Equipment/U09/";
  // longest dimension (m), grip height as fraction of the upright item (-1 = no grip: armour / book / shield handled by its own strap)
  static readonly Dictionary<string, (float size, float grip)> S = new Dictionary<string, (float, float)> {
    { "ARM-SWORD", (1.05f, 0.12f) }, { "ARM-AXE", (1.10f, 0.15f) }, { "ARM-HAMMER", (1.00f, 0.15f) }, { "ARM-DAGGER", (0.42f, 0.14f) },
    { "ARM-BOW", (1.45f, 0.50f) }, { "ARM-ARCANE_STAFF", (1.90f, 0.45f) }, { "ARM-SHADOW_STAFF", (1.85f, 0.45f) }, { "ARM-TRIBAL_TOTEM", (1.80f, 0.40f) },
    { "ARM-KINGDOM_SHIELD", (0.95f, 0.50f) }, { "ARM-TRIBAL_SHIELD", (0.80f, 0.50f) }, { "ARM-CRYPT_SHIELD", (1.25f, 0.50f) }, { "ARM-RUNE_SHIELD", (0.80f, 0.50f) },
    { "ARM-HELM_A", (0.36f, -1) }, { "ARM-HELM_B", (0.50f, -1) }, { "ARM-SHOULDERS", (0.40f, -1) }, { "ARM-CHEST_ARMOR", (0.72f, -1) }, { "ARM-SPELLBOOK", (0.32f, -1) },
  };
  static string Safe(string id) => id.Replace("-", "_");

  public static string ImportAll(string srcDir, string ids) {
    var res = new List<string>();
    foreach (var id in ids.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0)) {
      try { res.Add(Import(id, Path.Combine(srcDir, id))); } catch (System.Exception e) { res.Add(id + ": FAIL " + e.Message); }
    }
    AssetDatabase.SaveAssets();
    return string.Join("\n", res);
  }

  static string Import(string id, string src) {
    string dir = Art + id + "/"; Directory.CreateDirectory(dir); Directory.CreateDirectory(Pf);
    string fbx = dir + $"SM_{Safe(id)}.fbx"; File.Copy(Path.Combine(src, id + ".fbx"), fbx, true);
    var tex = new Dictionary<string, string>();
    foreach (var k in new[] { "BaseColor", "Normal", "MetallicSmoothness" }) {
      string s = Path.Combine(src, $"T_{id}_{k}.png"); if (!File.Exists(s)) continue;
      string d = dir + $"T_{Safe(id)}_{k}.png"; File.Copy(s, d, true); tex[k] = d; }
    AssetDatabase.Refresh();
    foreach (var kv in tex) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(kv.Value);
      ti.textureType = kv.Key == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = kv.Key == "BaseColor"; ti.maxTextureSize = 2048; ti.mipmapEnabled = true;
      if (kv.Key == "MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput;
      ti.SaveAndReimport(); }
    var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
    mi.animationType = ModelImporterAnimationType.None; mi.importAnimation = false;
    mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = false;
    mi.globalScale = 1f; mi.useFileScale = true; mi.isReadable = false; mi.SaveAndReimport();
    string matPath = dir + $"M_{Safe(id)}.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
    if (tex.ContainsKey("BaseColor")) mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["BaseColor"]));
    mat.SetColor("_BaseColor", Color.white);
    if (tex.ContainsKey("Normal")) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["Normal"])); mat.EnableKeyword("_NORMALMAP"); }
    if (tex.ContainsKey("MetallicSmoothness")) { mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["MetallicSmoothness"])); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); }
    mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f);
    EditorUtility.SetDirty(mat);
    // root (pivot: bottom centre, upright) -> Mesh (scaled FBX instance) + Grip
    var root = new GameObject("PF_U09_" + Safe(id));
    var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    m.name = "Mesh"; m.transform.SetParent(root.transform, false);
    int tris = 0;
    foreach (var r in m.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; }
    foreach (var f in m.GetComponentsInChildren<MeshFilter>()) tris += f.sharedMesh.triangles.Length / 3;
    var b = Bounds(m); float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
    var (size, grip) = S.TryGetValue(id, out var v) ? v : (1f, -1f);
    float sc = size / Mathf.Max(longest, 1e-4f); m.transform.localScale *= sc;
    b = Bounds(m); m.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
    b = Bounds(m);
    if (grip >= 0) { var g = new GameObject("Grip"); g.transform.SetParent(root.transform, false); g.transform.localPosition = new Vector3(0, b.size.y * grip, 0); }
    string prefab = Pf + root.name + ".prefab";
    PrefabUtility.SaveAsPrefabAsset(root, prefab); Object.DestroyImmediate(root);
    return $"{id}: tris={tris} srcLongest={longest:0.000} scale={sc:0.000} size={b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00} -> {prefab}";
  }

  static Bounds Bounds(GameObject g) {
    var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

  // ---------- review renders ----------
  static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/review/meshy/armory"));
  static void Render(Camera cam, string name, int w, int h) {
    var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    Directory.CreateDirectory(OutDir); File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); }
  static Light Sun(string n, Vector3 e, float i, Color c) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }

  /// every armory prefab in one row next to the human base body (scale), neutral studio light; plus per-item 3/4 close-ups.
  public static string Display(string name) {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight;
    RenderSettings.ambientSkyColor = new Color(0.34f, 0.34f, 0.35f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
    Sun("Key", new Vector3(38, -30, 0), 1.6f, new Color(1f, 0.96f, 0.9f));
    Sun("Rim", new Vector3(20, 160, 0), 0.9f, new Color(0.92f, 0.93f, 1f)).shadows = LightShadows.None;   // near-neutral rim (night QA: blue rim made metals read cold)
    Sun("Fill", new Vector3(55, 120, 0), 0.4f, new Color(0.9f, 0.9f, 0.92f)).shadows = LightShadows.None;
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 6;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); gm.SetFloat("_Smoothness", 0.2f);
    ground.GetComponent<Renderer>().sharedMaterial = gm;
    var paths = new List<string> { "Assets/DungeonSovereign/Prefabs/Characters/U03F/PF_U03F_HumanMale.prefab" };
    paths.AddRange(S.Keys.Select(id => Pf + "PF_U09_" + Safe(id) + ".prefab"));
    float x = 0; var placed = new List<GameObject>();
    foreach (var p in paths) {
      var a = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!a) continue;
      var g = (GameObject)PrefabUtility.InstantiatePrefab(a);
      var b = Bounds(g); float w = Mathf.Max(0.3f, b.size.x) ; x += w / 2; g.transform.position = new Vector3(-x, 0, 0); x += w / 2 + 0.12f;
      placed.Add(g); }
    float mid = -x / 2, span = x;
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.02f; cam.fieldOfView = 20;
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    float dist = span * 0.5f / Mathf.Tan(Mathf.Deg2Rad * 20f * 0.5f * 3.2f) + 2f;
    void Shot(string n, Vector3 from, Vector3 at, int w, int h) { cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Render(cam, n, w, h); }
    Shot(name + "_front", new Vector3(mid, 1.1f, dist), new Vector3(mid, 0.8f, 0), 3600, 1000);
    for (int i = 1; i < placed.Count; i++) { var g = placed[i]; var b = Bounds(g); float hh = Mathf.Max(b.size.x, b.size.y, b.size.z);
      cam.fieldOfView = 30; var c = b.center; Shot($"{name}_{i:00}_{g.name.Replace("(Clone)", "")}", c + new Vector3(hh * 0.8f, hh * 0.25f, hh * 1.9f), c, 900, 1100); }
    Directory.CreateDirectory("Assets/DungeonSovereign/Scenes/Characters");
    EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Characters/U09_ArmoryDisplay.unity");
    return OutDir + " placed=" + placed.Count + " width=" + span.ToString("0.0");
  }
}

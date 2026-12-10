using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
/// U09 · Night production · Legendary Leaders / Crypt Lords (Meshy multi-view → remesh 100k → Meshy rig mixamo+fingers).
/// Generic importer (same rules as U09DSM): Humanoid avatar with every finger bone the rig has, URP Lit material from the
/// 2K baked PBR maps (metallic-smoothness converted from metal + roughness), prefab scaled to the race height, idle controller.
/// ART REVIEW REQUIRED: these are working assets; ACCEPT_ART only by the owner.
public static class U09LDR {
  public const string Art = "Assets/DungeonSovereign/Art/Characters/Leaders/";
  public const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Leaders/";
  const string P = "mixamorig:";
  static readonly string[] HF = { "Thumb", "Index", "Middle", "Ring", "Little" }, MF = { "Thumb", "Index", "Middle", "Ring", "Pinky" }, PH = { "Proximal", "Intermediate", "Distal" };
  static HumanBone HB(string h, string b) => new HumanBone { humanName = h, boneName = P + b, limit = new HumanLimit { useDefaultValues = true } };
  public static HumanBone[] Map() {
    var m = new List<HumanBone> { HB("Hips", "Hips"), HB("Spine", "Spine"), HB("Chest", "Spine1"), HB("UpperChest", "Spine2"), HB("Neck", "Neck"), HB("Head", "Head") };
    foreach (var s in new[] { "Left", "Right" }) {
      m.Add(HB(s + "Shoulder", s + "Shoulder")); m.Add(HB(s + "UpperArm", s + "Arm")); m.Add(HB(s + "LowerArm", s + "ForeArm")); m.Add(HB(s + "Hand", s + "Hand"));
      m.Add(HB(s + "UpperLeg", s + "UpLeg")); m.Add(HB(s + "LowerLeg", s + "Leg")); m.Add(HB(s + "Foot", s + "Foot")); m.Add(HB(s + "Toes", s + "ToeBase"));
      for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) m.Add(HB($"{s} {HF[f]} {PH[j]}", $"{s}Hand{MF[f]}{j + 1}"));
    }
    return m.ToArray();
  }
  const string Ctrl = "Assets/DungeonSovereign/Animation/AC_DS_Humanoid_Test.controller";
  /// height in metres per asset (race data where it exists: Human 1.85, Dwarf 1.35, HighElf 1.95, Orc 2.2, Troll 2.4, Undead 1.8, Werewolf 2.35)
  public static readonly Dictionary<string, float> H = new Dictionary<string, float> {
    {"LDR-HUMAN",1.85f},{"LDR-DWARF",1.35f},{"LDR-GNOME",1.05f},{"LDR-HELF",1.95f},{"LDR-ORC",2.2f},{"LDR-TROLL",2.4f},{"LDR-GOBLIN",1.15f},
    {"LDR-OGRE",2.9f},{"LDR-WELF",1.9f},{"LDR-UNDEAD",1.8f},{"LDR-WEREWOLF",2.35f},{"LDR-BULLKIN",2.5f},
    {"CRYPT-002",2.0f},{"CRYPT-003",2.1f},{"CRYPT-004",2.0f},{"CRYPT-005",2.1f},{"CRYPT-006",1.95f} };
  static float Height(GameObject go) { var b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
    foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); } return b.size.y; }
  static string Safe(string id) => id.Replace("-", "_");

  /// rigDir: absolute folder with <ID>.fbx; texDir: absolute folder with <ID>/T_<ID>_{BaseColor,Normal,MetallicSmoothness}.png; ids: comma list or "" for all present
  public static string ImportAll(string rigDir, string texDir, string ids) {
    var list = string.IsNullOrEmpty(ids) ? Directory.GetFiles(rigDir, "*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(s => s).ToList() : ids.Split(',').ToList();
    var res = new List<string>();
    foreach (var id in list) { try { res.Add(Import(id, Path.Combine(rigDir, id + ".fbx"), Path.Combine(texDir, id), H.TryGetValue(id, out var h) ? h : 1.9f)); } catch (System.Exception e) { res.Add(id + " FAIL " + e.Message); } }
    return string.Join("\n", res);
  }

  public static string Import(string id, string srcFbx, string texDir, float height) {
    string dir = Art + id + "/"; Directory.CreateDirectory(dir); Directory.CreateDirectory(Pf);
    string fbx = dir + $"SK_{Safe(id)}_Rig.fbx"; File.Copy(srcFbx, fbx, true);
    var tex = new Dictionary<string, string>();
    foreach (var k in new[] { "BaseColor", "Normal", "MetallicSmoothness" }) { string d = dir + $"T_{Safe(id)}_{k}.png"; File.Copy(Path.Combine(texDir, $"T_{id}_{k}.png"), d, true); tex[k] = d; }
    AssetDatabase.Refresh();
    foreach (var kv in tex) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(kv.Value);
      ti.textureType = kv.Key == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = kv.Key == "BaseColor"; ti.maxTextureSize = 2048; ti.mipmapEnabled = true;
      if (kv.Key == "MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput;
      ti.SaveAndReimport(); }
    var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = false;
    mi.globalScale = 1f; mi.useFileScale = true;
    var hd = ((ModelImporter)AssetImporter.GetAtPath("Assets/DungeonSovereign/Art/Characters/U03F/UndeadMale/SK_UndeadMale.fbx")).humanDescription;
    var names = new HashSet<string>(AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Transform>().Select(t => t.name));
    // a finger is mapped only with its whole chain from the proximal joint (Unity rejects gaps)
    var map = Map().Where(h => names.Contains(h.boneName)).ToList();
    map = map.Where(h => { if (!h.humanName.Contains("Intermediate") && !h.humanName.Contains("Distal")) return true;
      string prox = h.humanName.Replace("Intermediate", "Proximal").Replace("Distal", "Proximal"), inter = h.humanName.Replace("Distal", "Intermediate");
      return map.Any(m => m.humanName == prox) && map.Any(m => m.humanName == inter); }).ToList();
    var missing = Map().Where(h => !names.Contains(h.boneName) && !h.humanName.Contains("Proximal") && !h.humanName.Contains("Intermediate") && !h.humanName.Contains("Distal")).Select(h => h.boneName).ToList();
    hd.human = map.ToArray(); hd.skeleton = new SkeletonBone[0];
    mi.humanDescription = hd; mi.SaveAndReimport();
    var avatar = DungeonSovereign.EditorTools.AvatarTPose.Apply(fbx, new DungeonSovereign.EditorTools.AvatarTPose.Options { legs = true, spine = false, arms = true, hands = true });
    string matPath = dir + $"M_{Safe(id)}.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["BaseColor"])); mat.SetColor("_BaseColor", Color.white);
    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["Normal"])); mat.EnableKeyword("_NORMALMAP");
    mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["MetallicSmoothness"])); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
    mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f);
    EditorUtility.SetDirty(mat);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    go.name = "PF_U09_" + Safe(id);
    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = false; }
    float h0 = Height(go); go.transform.localScale = Vector3.one * (height / h0);
    var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>();
    an.avatar = avatar; an.applyRootMotion = false; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    string prefab = Pf + go.name + ".prefab";
    PrefabUtility.SaveAsPrefabAsset(go, prefab); Object.DestroyImmediate(go); AssetDatabase.SaveAssets();
    int fingers = map.Count(h => h.humanName.Contains("Proximal") || h.humanName.Contains("Intermediate") || h.humanName.Contains("Distal"));
    return $"{id}: avatar valid={avatar?.isValid} human={avatar?.isHuman} mapped={map.Count} fingers={fingers} missing=[{string.Join(",", missing)}] h0={h0:0.000} h={height} -> {prefab}";
  }

  // ---------- lineup ----------
  static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/review/meshy/leaders"));
  static void Render(Camera cam, string name, int w, int h) {
    var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    Directory.CreateDirectory(OutDir); File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); }
  static Light Sun(string n, Vector3 e, float i, Color c) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }

  /// all leader prefabs in one row with the human base body and the Death Sovereign (Meshy) for scale, same studio light as U08.
  /// ids: comma list (order) or "" for every prefab in Pf. name: output file prefix.
  public static string Lineup(string ids, string name) {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight;
    RenderSettings.ambientSkyColor = new Color(0.32f, 0.34f, 0.38f); RenderSettings.ambientEquatorColor = new Color(0.18f, 0.18f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.06f, 0.06f, 0.065f);
    Sun("Key", new Vector3(38, -30, 0), 1.6f, new Color(1f, 0.95f, 0.88f));
    Sun("Rim", new Vector3(20, 160, 0), 1.3f, new Color(0.65f, 0.8f, 1f)).shadows = LightShadows.None;
    Sun("Fill", new Vector3(55, 120, 0), 0.35f, new Color(0.75f, 0.78f, 0.9f)).shadows = LightShadows.None;
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 8;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); gm.SetFloat("_Smoothness", 0.2f);
    ground.GetComponent<Renderer>().sharedMaterial = gm;
    var paths = new List<string> { "Assets/DungeonSovereign/Prefabs/Characters/U03F/PF_U03F_HumanMale.prefab" };
    var order = string.IsNullOrEmpty(ids) ? Directory.GetFiles(Pf, "PF_U09_*.prefab").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList() : ids.Split(',').Select(i => Pf + "PF_U09_" + Safe(i) + ".prefab").ToList();
    paths.AddRange(order); paths.Add("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DSM_Body.prefab");
    float x = 0; var placed = new List<GameObject>();
    foreach (var p in paths) {
      var a = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!a) continue;
      var g = (GameObject)PrefabUtility.InstantiatePrefab(a);
      float w = Mathf.Max(0.9f, Height(g) * 0.62f); x += w / 2; g.transform.position = new Vector3(-x, 0, 0); x += w / 2 + 0.15f;
      var an = g.GetComponent<Animator>(); if (an) { an.Update(0f); }
      placed.Add(g); }
    float mid = -x / 2, span = x;
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.05f; cam.fieldOfView = 20;
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    float dist = span * 0.5f / Mathf.Tan(Mathf.Deg2Rad * 20f * 0.5f * 3.2f) + 3f;
    void Shot(string n, Vector3 from, Vector3 at, int w, int h) { cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Render(cam, n, w, h); }
    Shot(name + "_front", new Vector3(mid, 1.6f, dist), new Vector3(mid, 1.3f, 0), 3200, 1000);
    foreach (var g in placed) g.transform.rotation = Quaternion.Euler(0, 180, 0) * g.transform.rotation;
    Shot(name + "_back", new Vector3(mid, 1.6f, dist), new Vector3(mid, 1.3f, 0), 3200, 1000);
    foreach (var g in placed) g.transform.rotation = Quaternion.Euler(0, 180, 0) * g.transform.rotation;
    // per-character close portraits (same light), 3/4 front
    for (int i = 0; i < placed.Count; i++) { var g = placed[i]; float hh = Height(g); var c = g.transform.position + Vector3.up * hh * 0.55f;
      cam.fieldOfView = 30; Shot($"{name}_{i:00}_{g.name.Replace("(Clone)", "")}", c + new Vector3(hh * 0.9f, hh * 0.1f, hh * 1.9f), c, 900, 1200); }
    Directory.CreateDirectory("Assets/DungeonSovereign/Scenes/Characters");
    EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Characters/U09_LeadersLineup.unity");
    return OutDir + " placed=" + placed.Count + " width=" + span.ToString("0.0");
  }
}

using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Dev;
/// U09 · Night production · Legendary Leaders / Crypt Lords (Meshy multi-view → remesh 100k → Meshy rig mixamo+fingers).
/// Generic importer (same rules as U09DSM): Humanoid avatar with every finger bone the rig has, URP Lit material from the
/// 2K baked PBR maps (metallic-smoothness converted from metal + roughness), prefab scaled to the race height, idle controller.
/// ART REVIEW REQUIRED: these are working assets; ACCEPT_ART only by the owner.
public static class U09LDR {
  public static string Art = "Assets/DungeonSovereign/Art/Characters/Leaders/";
  public static string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Leaders/";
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
  // CP022: upright shared hero clips (the orc test controller drooped every head ~39 deg)
  const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_Hero_Shared.controller";
  /// height in metres per asset (race data where it exists: Human 1.85, Dwarf 1.35, HighElf 1.95, Orc 2.2, Troll 2.4, Undead 1.8, Werewolf 2.35)
  public static readonly Dictionary<string, float> H = new Dictionary<string, float> {
    {"LDR-HUMAN",1.85f},{"LDR-DWARF",1.35f},{"LDR-GNOME",1.05f},{"LDR-HELF",1.95f},{"LDR-ORC",2.2f},{"LDR-TROLL",2.4f},{"LDR-GOBLIN",1.15f},
    {"LDR-OGRE",2.9f},{"LDR-WELF",1.9f},{"LDR-UNDEAD",1.8f},{"LDR-WEREWOLF",2.35f},{"LDR-BULLKIN",2.5f},
    {"CRYPT-002",2.0f},{"HERO-TANK",1.35f},{"HERO-TANK-B",1.35f},{"HERO-HEALER",1.3f},{"HERO-ROGUE",1.72f},{"HERO-MAGE",1.85f},{"HERO-HUNTER",1.9f},{"CRE-SKEL-SWORD",1.85f},{"CRE-SKEL-ARCHER",1.85f},{"CRE-ARMORED-ELITE",2.2f},{"CRE-GHOUL",1.7f},{"CRE-NECROMANCER",1.9f},{"CRE-UNDEAD-GUARD",2.0f},{"CRE-FROST-KNIGHT",2.1f},{"CRE-STITCHED-BRUTE",2.6f},{"CRE-ICE-CONSTRUCT",3.0f},{"CRE-STONE-CONSTRUCT",3.2f},{"CRE-GARGOYLE",2.2f},{"CRYPT-003",2.1f},{"CRYPT-004",2.0f},{"CRYPT-005",2.1f},{"CRYPT-006",1.95f},{"CRYPT-007",2.0f} };
  // CP022: height from the baked skinned mesh. Renderer.bounds of an unanimated SkinnedMeshRenderer is the importer's padded AABB
  // (~1.2x the body), which made every Meshy prefab 10-23 % too short. On Unity 6000.6 BakeMesh(m, false) returns vertices in the
  // renderer's world scale (verified against the head bone height), so they only need the unscaled renderer TRS.
  static float Height(GameObject go) { float lo = float.MaxValue, hi = float.MinValue;
    foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); s.BakeMesh(m, false);
      var tr = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
      foreach (var v in m.vertices) { float y = tr.MultiplyPoint3x4(v).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } Object.DestroyImmediate(m); }
    if (hi < lo) { var b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
      foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); } return b.size.y; }
    return hi - lo; }
  // CP023: one source of truth for heights (Data/Races/race_heights.json, GD canonical table). The old H table is only a fallback.
  // The import scales by visual height; U09HGT2 then corrects the anatomical height (helmets, horns and crowns excluded).
  public static float TargetHeight(string id) {
    var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(DungeonSovereign.Characters.RaceHeightTable.AssetPath);
    if (ta != null) { var t = DungeonSovereign.Characters.RaceHeightTable.Parse(ta.text); var c = t.FindCharacter(id); if (c != null) return t.Target(c); }
    return H.TryGetValue(id, out var h) ? h : 1.9f; }
  static string Safe(string id) => id.Replace("-", "_");

  /// rigDir: absolute folder with <ID>.fbx; texDir: absolute folder with <ID>/T_<ID>_{BaseColor,Normal,MetallicSmoothness}.png; ids: comma list or "" for all present
  /// kind: "Leaders" or "Creatures" (art + prefab folder)
  public static void Kind(string kind) { Art = $"Assets/DungeonSovereign/Art/Characters/{kind}/"; Pf = $"Assets/DungeonSovereign/Prefabs/Characters/{kind}/"; }
  public static string ImportKind(string kind, string rigDir, string texDir, string ids) { Kind(kind); try { return ImportAll(rigDir, texDir, ids); } finally { Kind("Leaders"); } }
  public static string LineupKind(string kind, string ids, string name) { Kind(kind); try { return Lineup(ids, name); } finally { Kind("Leaders"); } }
  public static string ImportAll(string rigDir, string texDir, string ids) {
    var list = string.IsNullOrEmpty(ids) ? Directory.GetFiles(rigDir, "*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(s => s).ToList() : ids.Split(',').ToList();
    var res = new List<string>();
    foreach (var id in list) { try { res.Add(Import(id, Path.Combine(rigDir, id + ".fbx"), Path.Combine(texDir, id), TargetHeight(id))); } catch (System.Exception e) { res.Add(id + " FAIL " + e.Message); } }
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
    if (!go.GetComponent<DungeonSovereign.Characters.HeadPosture>()) go.AddComponent<DungeonSovereign.Characters.HeadPosture>();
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
  /// Neutral=true (default since night QA): near-neutral rim/fill/ambient; false = the original cold U08 studio light (blue rim) for before/after.
  public static bool Neutral = true;
  public static string LineupLight(string kind, string ids, string name, bool neutral) { Neutral = neutral; try { return LineupKind(kind, ids, name); } finally { Neutral = true; } }
  public static string Lineup(string ids, string name) {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight;
    if (Neutral) { RenderSettings.ambientSkyColor = new Color(0.34f, 0.34f, 0.35f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f); }
    else { RenderSettings.ambientSkyColor = new Color(0.32f, 0.34f, 0.38f); RenderSettings.ambientEquatorColor = new Color(0.18f, 0.18f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.06f, 0.06f, 0.065f); }
    Sun("Key", new Vector3(38, -30, 0), 1.6f, new Color(1f, 0.95f, 0.88f));
    Sun("Rim", new Vector3(20, 160, 0), Neutral ? 0.9f : 1.3f, Neutral ? new Color(0.92f, 0.93f, 1f) : new Color(0.65f, 0.8f, 1f)).shadows = LightShadows.None;
    Sun("Fill", new Vector3(55, 120, 0), Neutral ? 0.4f : 0.35f, Neutral ? new Color(0.9f, 0.9f, 0.92f) : new Color(0.75f, 0.78f, 0.9f)).shadows = LightShadows.None;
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

  // ---------- Play Mode animation lineup (Animator on AC_DS_Humanoid_Test, in place) ----------
  public static readonly (string st, float len, float speed)[] Seq = {
    ("Locomotion", 2.0f, 0f), ("Locomotion", 3.0f, 1.6f), ("Locomotion", 2.0f, 4.5f), ("Locomotion", 1.0f, 0f), ("Attack", 2.0f, 0f), ("Cast", 2.4f, 0f), ("Hit", 1.4f, 0f), ("Death", 3.0f, 0f) };
  /// edit mode: row of leaders (same light as Lineup), saved as U09_LeadersAnim.unity; then enter Play Mode and call RecordAnim
  public static string AnimStageKind(string kind, string ids) { Kind(kind); try { return AnimStage(ids); } finally { Kind("Leaders"); } }
  public static string AnimStage(string ids) {
    var r = Lineup(ids, "anim_stage_tmp");
    foreach (var c in Object.FindObjectsByType<Camera>()) Object.DestroyImmediate(c.gameObject);
    foreach (var a in Object.FindObjectsByType<Animator>()) a.gameObject.name = "LDR_" + a.gameObject.name.Replace("(Clone)", "");
    EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/DungeonSovereign/Scenes/Characters/U09_LeadersLineup.unity");
    foreach (var f in Directory.GetFiles(OutDir, "anim_stage_tmp*")) File.Delete(f);
    return r;
  }
  public static string RecordAnim(string outDir, int w, int h) {
    if (!Application.isPlaying) return "not in Play Mode";
    var ans = Object.FindObjectsByType<Animator>().Where(a => a.runtimeAnimatorController != null && a.runtimeAnimatorController.name == "AC_DS_Humanoid_Test").ToList();
    foreach (var a in ans) { a.cullingMode = AnimatorCullingMode.AlwaysAnimate; foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true; a.Play(Seq[0].st, 0, 0f); }
    float minX = ans.Min(a => a.transform.position.x), maxX = ans.Max(a => a.transform.position.x), mid = (minX + maxX) / 2, span = maxX - minX + 2f;
    var cam = new GameObject("RecCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 20; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200;
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    float dist = span * 0.5f / Mathf.Tan(Mathf.Deg2Rad * 20f * 0.5f * w / h) + 2f;
    var from = new Vector3(mid + span * 0.08f, 1.8f, dist); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(mid, 1.3f, 0) - from));
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; var starts = new List<int>(); int acc = 0;
    foreach (var q in Seq) { starts.Add(acc); acc += Mathf.RoundToInt(q.len * fps); }
    File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"), Seq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}{(b.speed > 0 ? $" {b.speed:0.0} m/s (in place)" : "")}"));
    float spd = 0;
    FrameRecorder.Begin(new[] { cam }, outDir, acc, fps, w, h, i => {
      int k = starts.FindLastIndex(x => x <= i);
      if (k > 0 && i == starts[k] && Seq[k].st != Seq[k - 1].st) foreach (var a in ans) a.CrossFade(Seq[k].st, 0.25f, 0, 0f);
      spd = Mathf.MoveTowards(spd, Seq[k].speed, 8f / fps); if (Seq[k].st != "Locomotion") spd = 0;
      foreach (var a in ans) a.SetFloat("Speed", spd);
    });
    return $"recording {acc} frames, {ans.Count} animators -> {outDir}";
  }
  public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

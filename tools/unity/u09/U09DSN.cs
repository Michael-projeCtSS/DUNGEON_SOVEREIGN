using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Dev; using DungeonSovereign.Characters;
/// U09 · Death Sovereign NEW (Character Factory V2). Import of a gated, rigged body (tools/blender/u09_dsn_rig.py): Humanoid avatar
/// WITH the 30 finger bones (Mixamo names), retarget reference = upright T-pose with straight hands, URP material from the
/// exported textures, body-only prefab (no cape, no weapon) on the existing DS controller (Animation Factory, no re-import).
public static class U09DSN {
  public const string Dir = "Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereignN/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
  const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DS_V2.controller";
  static readonly string[] HF = { "Thumb", "Index", "Middle", "Ring", "Little" }, MF = { "Thumb", "Index", "Middle", "Ring", "Pinky" }, PH = { "Proximal", "Intermediate", "Distal" };
  static HumanBone HB(string h, string b) => new HumanBone { humanName = h, boneName = b, limit = new HumanLimit { useDefaultValues = true } };
  public static HumanBone[] Map() {
    var m = new List<HumanBone> { HB("Hips", "Hips"), HB("Spine", "Spine"), HB("Chest", "Spine1"), HB("UpperChest", "Spine2"), HB("Neck", "Neck"), HB("Head", "Head") };
    foreach (var s in new[] { "Left", "Right" }) {
      m.Add(HB(s + "Shoulder", s + "Shoulder")); m.Add(HB(s + "UpperArm", s + "Arm")); m.Add(HB(s + "LowerArm", s + "ForeArm")); m.Add(HB(s + "Hand", s + "Hand"));
      m.Add(HB(s + "UpperLeg", s + "UpLeg")); m.Add(HB(s + "LowerLeg", s + "Leg")); m.Add(HB(s + "Foot", s + "Foot")); m.Add(HB(s + "Toes", s + "ToeBase"));
      for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) m.Add(HB($"{s} {HF[f]} {PH[j]}", $"{s}Hand{MF[f]}{j + 1}"));
    }
    return m.ToArray();
  }
  /// id: candidate folder under .local/u09/dsn/rig (e.g. DSN-H), stem: file stem written by the rig script (e.g. SK_DSN_H_Rig)
  public static string Import(string id, string stem, string ver) {
    string src = Path.GetFullPath($"../../.local/u09/dsn/rig/{id}/"); Directory.CreateDirectory(Dir);
    string fbx = Dir + $"SK_DSN_{ver}_Rig.fbx";
    File.Copy(src + stem + ".fbx", fbx, true);
    var tex = new Dictionary<string, string>();
    foreach (var f in Directory.GetFiles(src, "T_*.png")) {
      string kind = Path.GetFileNameWithoutExtension(f).Split('_').Last(); string dst = Dir + $"T_DSN_{ver}_{kind}.png";
      File.Copy(f, dst, true); tex[kind] = dst; }
    AssetDatabase.Refresh();
    foreach (var kv in tex) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(kv.Value);
      ti.textureType = kv.Key == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = kv.Key == "BaseColor" || kv.Key == "Emission"; ti.maxTextureSize = 2048;
      if (kv.Key == "MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
    var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = false;
    mi.globalScale = 1f; mi.useFileScale = true;
    var hd = ((ModelImporter)AssetImporter.GetAtPath("Assets/DungeonSovereign/Art/Characters/U03F/UndeadMale/SK_UndeadMale.fbx")).humanDescription;
    var names = new HashSet<string>(AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Transform>().Select(t => t.name));
    var map = Map(); var missing = map.Where(h => !names.Contains(h.boneName)).Select(h => h.boneName).ToList();
    hd.human = map.Where(h => names.Contains(h.boneName)).ToArray(); hd.skeleton = new SkeletonBone[0];
    mi.humanDescription = hd; mi.SaveAndReimport();
    var avatar = DungeonSovereign.EditorTools.AvatarTPose.Apply(fbx, new DungeonSovereign.EditorTools.AvatarTPose.Options { legs = true, spine = false, arms = true, hands = true });
    // spine kept from the bind pose: the DSN body is generated upright (straightening a section-centroid chain bent it, body test v1)
    string matPath = Dir + $"M_DSN_{ver}.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
    if (tex.TryGetValue("BaseColor", out var bc)) mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bc));
    if (tex.TryGetValue("Normal", out var nm)) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nm)); mat.EnableKeyword("_NORMALMAP"); }
    mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Metallic", 0.55f); mat.SetFloat("_Smoothness", 0.42f);
    // glTF metallic-roughness converted by the pipeline to URP metallic (R) + smoothness (A)
    if (tex.TryGetValue("MetallicSmoothness", out var ms)) { mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ms)); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); }
    EditorUtility.SetDirty(mat);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    go.name = $"PF_U09_DSN_{ver}_Body";
    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = false; }
    var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
    an.avatar = avatar; an.applyRootMotion = false; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    string prefab = Pf + $"PF_U09_DSN_{ver}_Body.prefab";
    PrefabUtility.SaveAsPrefabAsset(go, prefab); Object.DestroyImmediate(go); AssetDatabase.SaveAssets();
    int fingers = hd.human.Count(h => h.humanName.Contains("Proximal") || h.humanName.Contains("Intermediate") || h.humanName.Contains("Distal"));
    return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} mapped={hd.human.Length} finger bones={fingers} missing=[{string.Join(",", missing)}] textures={string.Join(",", tex.Keys)} -> {prefab}";
  }

  /// Body-only animation test (owner section 8: without equipment first). Real Play Mode Animator on the DS controller,
  /// three close views (front 3/4 | side | back), neutral light, grid floor. Representative set incl. Death.
  public static readonly (string st, float len, float speed)[] Seq = {
    ("Boss_Idle", 2.4f, 0), ("Boss_Locomotion", 3.2f, 1.64f), ("Boss_Locomotion", 2.2f, 5.74f), ("Boss_Locomotion", 1.0f, 1.64f), ("Boss_CombatStance", 1.4f, 0),
    ("Boss_Attack2H_Sweep", 1.6f, 0), ("Boss_HeavyStrike", 2.4f, 0), ("Boss_CastIce", 2.6f, 0), ("Boss_Summon", 3.6f, 0), ("Boss_Turn180", 1.6f, 0),
    ("Boss_CombatStance", 0.8f, 0), ("Death", 3.4f, 0) };
  /// neutral stage: trilight ambient, key + fill, dark grid floor (same look as the U09DSDiag reels), subject at z -14
  public static string Stage(string prefab) {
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
    return "stage " + prefab;
  }
  public static string Record(string outDir, float dist, float lookH) {
    if (!Application.isPlaying) return "not in Play Mode";
    var Seq = useSword ? SeqSword : U09DSN.Seq;
    var hero = GameObject.Find("Subject"); var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    foreach (var s in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
    var hips = an.GetBoneTransform(HumanBodyBones.Hips); var cams = new List<Camera>();
    for (int i = 0; i < 3; i++) {
      var c = new GameObject("Cam" + i).AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 32; c.nearClipPlane = 0.1f; c.farClipPlane = 80;
      c.rect = new Rect(i / 3f, 0, 1 / 3f, 1); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
      c.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cams.Add(c); }
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; var starts = new List<int>(); int acc = 0;
    foreach (var s in Seq) { starts.Add(acc); acc += Mathf.RoundToInt(s.len * fps); }
    File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"), Seq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}{(b.speed > 0 ? $" {b.speed:0.00} m/s" : "")}"));
    an.Play(Seq[0].st, 0, 0f); float spd = 0;
    FrameRecorder.Begin(cams.ToArray(), outDir, acc, fps, 1920, 1080, i => {
      int k = starts.FindLastIndex(x => x <= i);
      if (k > 0 && i == starts[k] && Seq[k].st != Seq[k - 1].st) an.CrossFade(Seq[k].st, 0.25f, 0, 0f);
      spd = Mathf.MoveTowards(spd, Seq[k].speed, 12f / fps); if (Seq[k].st != "Boss_Locomotion") spd = 0;
      an.SetFloat("Speed", spd); hero.transform.position += hero.transform.forward * spd / fps;
      var q = Quaternion.Euler(0, hero.transform.eulerAngles.y, 0); Vector3 p = new Vector3(hips.position.x, 0, hips.position.z);
      Vector3[] dirs = { Quaternion.Euler(0, 15, 0) * Vector3.forward, Vector3.right, Vector3.back };
      for (int c = 0; c < 3; c++) { var o = q * dirs[c] * dist + Vector3.up * lookH; cams[c].transform.SetPositionAndRotation(p + o, Quaternion.LookRotation(p + Vector3.up * lookH - (p + o))); }
    });
    return $"recording {acc} frames -> {outDir}";
  }
  /// DS V4 (REJECT_ART, archived fallback) beside the new body, same light and cameras, edit mode bind pose, no weapon.
  public static string Compare(string outDir, string newPrefab, string oldPrefab) {
    Stage(newPrefab); var a = GameObject.Find("Subject"); a.name = "DSN"; a.transform.position = new Vector3(1.6f, 0, 0);
    var b = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(oldPrefab)); b.name = "DS_V4";
    PrefabUtility.UnpackPrefabInstance(b, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); b.transform.position = new Vector3(-1.6f, 0, 0);
    foreach (var t in b.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("PF_U09_DS_Greatsword")).ToList()) t.gameObject.SetActive(false);
    Directory.CreateDirectory(outDir); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var rt = new RenderTexture(1920, 1080, 24); cam.targetTexture = rt; var res = new List<string>();
    foreach (var (n, yaw) in new[] { ("front", 0f), ("q_front", 35f), ("back", 180f) }) {
      var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var tgt = new Vector3(0, 1.5f, 0);
      cam.transform.position = tgt + dir * 10.5f + Vector3.up * 0.4f; cam.transform.LookAt(tgt);
      cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
      string f = Path.Combine(outDir, $"DS_V4_vs_DSN_v1_{n}.png"); File.WriteAllBytes(f, tex.EncodeToPNG()); res.Add(f); RenderTexture.active = null; }
    cam.targetTexture = null; Object.DestroyImmediate(rt);
    return string.Join("; ", res);
  }
  /// Palette variant B (tools/art/u09_dsn_palette.py): its own material, the original stays as A. Renders V4 | A | B.
  public static string PaletteB(string outDir, string ver) {
    AssetDatabase.Refresh();
    string bc = Dir + $"T_DSN_{ver}_BaseColor_PB.png", ms = Dir + $"T_DSN_{ver}_MetallicSmoothness_PB.png";
    var t1 = (TextureImporter)AssetImporter.GetAtPath(bc); t1.sRGBTexture = true; t1.maxTextureSize = 2048; t1.SaveAndReimport();
    var t2 = (TextureImporter)AssetImporter.GetAtPath(ms); t2.sRGBTexture = false; t2.alphaSource = TextureImporterAlphaSource.FromInput; t2.maxTextureSize = 2048; t2.SaveAndReimport();
    var a = AssetDatabase.LoadAssetAtPath<Material>(Dir + $"M_DSN_{ver}.mat"); string bPath = Dir + $"M_DSN_{ver}_PaletteB.mat";
    if (AssetDatabase.LoadAssetAtPath<Material>(bPath) == null) AssetDatabase.CreateAsset(new Material(a), bPath);
    var b = AssetDatabase.LoadAssetAtPath<Material>(bPath); b.CopyPropertiesFromMaterial(a);
    b.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bc)); b.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ms)); b.EnableKeyword("_METALLICSPECGLOSSMAP");
    EditorUtility.SetDirty(b); AssetDatabase.SaveAssets();
    string body = Pf + $"PF_U09_DSN_{ver}_Body.prefab";
    Stage(body); var ga = GameObject.Find("Subject"); ga.name = "DSN_A"; ga.transform.position = new Vector3(0, 0, 0);
    var gb = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(body)); gb.name = "DSN_B"; PrefabUtility.UnpackPrefabInstance(gb, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    gb.transform.position = new Vector3(-2.6f, 0, 0); foreach (var r in gb.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterial = b;
    var gv = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pf + "PF_U09_DeathSovereign_v4_Rig.prefab")); gv.name = "DS_V4"; PrefabUtility.UnpackPrefabInstance(gv, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    gv.transform.position = new Vector3(2.6f, 0, 0);
    Directory.CreateDirectory(outDir); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var rt = new RenderTexture(1920, 1080, 24); cam.targetTexture = rt; var res = new List<string>();
    foreach (var (n, yaw) in new[] { ("front", 0f), ("q_front", 30f), ("back", 180f) }) {
      var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var tgt = new Vector3(0, 1.5f, 0);
      cam.transform.position = tgt + dir * 12.5f + Vector3.up * 0.4f; cam.transform.LookAt(tgt);
      cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
      string f = Path.Combine(outDir, $"DSN_{ver}_palette_A_B_V4_{n}.png"); File.WriteAllBytes(f, tex.EncodeToPNG()); res.Add(f); RenderTexture.active = null; }
    cam.targetTexture = null; Object.DestroyImmediate(rt);
    return string.Join("; ", res);
  }
  /// Owner section 7: the EXISTING greatsword v2 (separate model, never skinned) on the new body. Socket under the left hand,
  /// planted anchor (blade measured grip -> tip), WeaponGrip refs. The socket pose is then solved from the source clips by
  /// U09DSAnimV2.BuildKeepCtrl (run that file next), which keeps the controller.
  public static string Arm(string ver) {
    AssetDatabase.Refresh();
    const string Sword = Pf + "PF_U09_DS_Greatsword_v2.prefab";
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pf + $"PF_U09_DSN_{ver}_Body.prefab"));
    PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    var an = rig.GetComponent<Animator>(); var hand = an.GetBoneTransform(HumanBodyBones.LeftHand);
    var sock = new GameObject("Socket_Weapon_Main").transform; sock.SetParent(hand, false);
    var sword = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Sword)); sword.transform.SetParent(sock, false);
    Transform F(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var r = F(c, n); if (r) return r; } return null; }
    var plant = new GameObject("Anchor_Weapon_Planted").transform; plant.SetParent(rig.transform, false);
    var gT = F(sword.transform, "Grip_Main"); var tT = F(sword.transform, "Tip"); float bladeLen = Vector3.Distance(gT.position, tT.position);
    Vector3 want = Quaternion.AngleAxis(6f, Vector3.right) * Vector3.down; var swR = sword.transform.rotation; var swP = sword.transform.position;
    Quaternion best = Quaternion.identity; float bestW = -1;
    var bladeR = sword.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("Steel") && !r.name.Contains("Dark")) ?? sword.GetComponentInChildren<Renderer>();
    for (int a = 0; a < 360; a += 15) {
      sword.transform.rotation = swR; var q = Quaternion.AngleAxis(a, want) * (Quaternion.FromToRotation(tT.position - gT.position, want) * swR);
      sword.transform.rotation = q; float wX = bladeR.bounds.size.x - bladeR.bounds.size.z; if (wX > bestW) { bestW = wX; best = q; } }
    sword.transform.SetPositionAndRotation(swP, swR);
    float gripH = bladeLen * Mathf.Cos(6f * Mathf.Deg2Rad) + 0.03f;
    plant.localPosition = new Vector3(-0.05f, gripH, 0.75f - bladeLen * Mathf.Sin(6f * Mathf.Deg2Rad)); plant.rotation = best;
    var g = rig.AddComponent<WeaponGrip>();
    g.weapon = sword.transform; g.mainSocket = sock; g.plantedAnchor = plant; g.mainGrip = gT; g.offGrip = F(sword.transform, "Grip_Off");
    g.tip = tT; g.pommel = F(sword.transform, "Pommel"); g.mainHand = HumanBodyBones.LeftHand; g.offHand = HumanBodyBones.RightHand; g.palmOffset = 0.11f;
    g.defaultMode = WeaponGripMode.OneHand;
    string outP = Pf + $"PF_U09_DSN_{ver}_ArmedBase.prefab"; rig.name = Path.GetFileNameWithoutExtension(outP);
    PrefabUtility.SaveAsPrefabAsset(rig, outP); Object.DestroyImmediate(rig); AssetDatabase.SaveAssets();
    return $"{outP}: blade {bladeLen:0.00} m, planted grip {gripH:0.00} m";
  }
  /// owner section 8: sword test sequence (draw, two-hand attacks, block, one-hand cast, sword put down for the summon / command)
  public static readonly (string st, float len, float speed)[] SeqSword = {
    ("Boss_Idle", 2.0f, 0), ("Boss_Locomotion", 3.0f, 1.64f), ("Boss_Locomotion", 2.0f, 5.74f), ("Boss_Locomotion", 0.8f, 1.64f), ("Boss_DrawSword", 2.2f, 0),
    ("Boss_CombatStance", 1.4f, 0), ("Boss_Attack2H_Sweep", 1.6f, 0), ("Boss_Attack2H_Overhead", 2.0f, 0), ("Boss_HeavyStrike", 2.4f, 0), ("Boss_Block", 1.6f, 0),
    ("Boss_CastIce", 2.6f, 0), ("Boss_Summon", 3.6f, 0), ("Boss_Command", 2.6f, 0), ("Boss_Turn180", 1.6f, 0), ("Boss_CombatStance", 0.8f, 0), ("Death", 3.4f, 0) };
  public static bool useSword;
  public static string RecordSword(string outDir, float dist, float lookH) { useSword = true; try { return Record(outDir, dist, lookH); } finally { useSword = false; } }
  public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Characters;
/// U09 CP024 · HERO-TANK-B modular pattern (GD review CP023, P0). Imports tools/blender/u09_modular_hero.py output
/// (complete body + separate armour pieces on one mixamo skeleton, Jaw + eye bones, body submeshes BODY__<piece>)
/// and builds PF_U09_HERO_TANK_B_MOD with ModularOutfit. Meshy-derived: Art/Prefabs Heroes folders are gitignored.
/// ART REVIEW REQUIRED: ACCEPT_ART only by the owner.
public static class U09MOD {
  const string P = "mixamorig:";
  const string Dir = "Assets/DungeonSovereign/Art/Characters/Heroes/HERO-TANK-B-MOD/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/";
  const string Out = Pf + "PF_U09_HERO_TANK_B_MOD.prefab", Ref = Pf + "PF_U09_HERO_TANK_B.prefab";
  const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_Hero_Shared.controller";
  static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
  static readonly string[] HF = { "Thumb", "Index", "Middle", "Ring", "Little" }, MF = { "Thumb", "Index", "Middle", "Ring", "Pinky" }, PH = { "Proximal", "Intermediate", "Distal" };
  static HumanBone HB(string h, string b) => new HumanBone { humanName = h, boneName = P + b, limit = new HumanLimit { useDefaultValues = true } };
  static List<HumanBone> Map() {
    var m = new List<HumanBone> { HB("Hips", "Hips"), HB("Spine", "Spine"), HB("Chest", "Spine1"), HB("UpperChest", "Spine2"), HB("Neck", "Neck"), HB("Head", "Head"),
      HB("Jaw", "Jaw"), HB("LeftEye", "LeftEye"), HB("RightEye", "RightEye") };
    foreach (var s in new[] { "Left", "Right" }) {
      m.Add(HB(s + "Shoulder", s + "Shoulder")); m.Add(HB(s + "UpperArm", s + "Arm")); m.Add(HB(s + "LowerArm", s + "ForeArm")); m.Add(HB(s + "Hand", s + "Hand"));
      m.Add(HB(s + "UpperLeg", s + "UpLeg")); m.Add(HB(s + "LowerLeg", s + "Leg")); m.Add(HB(s + "Foot", s + "Foot")); m.Add(HB(s + "Toes", s + "ToeBase"));
      for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) m.Add(HB($"{s} {HF[f]} {PH[j]}", $"{s}Hand{MF[f]}{j + 1}"));
    }
    return m;
  }
  public static readonly Dictionary<string, (EquipmentSlot slot, EquipmentRigidity rig)> Slots = new() {
    {"CUIRASS", (EquipmentSlot.Chest, EquipmentRigidity.Rigid)}, {"MAIL_L", (EquipmentSlot.Chest, EquipmentRigidity.Skinned)}, {"MAIL_R", (EquipmentSlot.Chest, EquipmentRigidity.Skinned)},
    {"PAULDRON_L", (EquipmentSlot.Shoulders, EquipmentRigidity.Rigid)}, {"PAULDRON_R", (EquipmentSlot.Shoulders, EquipmentRigidity.Rigid)},
    {"BRACER_L", (EquipmentSlot.Wrists, EquipmentRigidity.Rigid)}, {"BRACER_R", (EquipmentSlot.Wrists, EquipmentRigidity.Rigid)},
    {"GAUNTLET_L", (EquipmentSlot.Hands, EquipmentRigidity.Skinned)}, {"GAUNTLET_R", (EquipmentSlot.Hands, EquipmentRigidity.Skinned)},
    {"BELT_TASSETS", (EquipmentSlot.Waist, EquipmentRigidity.Rigid)}, {"CUISSES", (EquipmentSlot.Legs, EquipmentRigidity.Skinned)},
    {"GREAVE_L", (EquipmentSlot.Legs, EquipmentRigidity.Rigid)}, {"GREAVE_R", (EquipmentSlot.Legs, EquipmentRigidity.Rigid)},
    {"SABATON_L", (EquipmentSlot.Feet, EquipmentRigidity.Skinned)}, {"SABATON_R", (EquipmentSlot.Feet, EquipmentRigidity.Skinned)} };

  /// lists the components / non-bone children of the existing TANK-B prefab (weapons, headgear, posture profile)
  public static string Inspect(string path) {
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(string.IsNullOrEmpty(path) ? Ref : path); if (!go) return "missing";
    var s = new List<string> { "root: " + string.Join(",", go.GetComponents<Component>().Select(c => c.GetType().Name)) + " scale=" + go.transform.localScale.x.ToString("0.0000") };
    foreach (var t in go.GetComponentsInChildren<Transform>(true)) {
      var cs = t.GetComponents<Component>().Where(c => !(c is Transform)).Select(c => c.GetType().Name).ToList();
      if (t != go.transform && (cs.Count > 0 || !t.name.StartsWith(P))) s.Add(AnimationUtility.CalculateTransformPath(t, go.transform) + " : " + string.Join(",", cs)); }
    foreach (var c in go.GetComponents<MonoBehaviour>()) s.Add(c.GetType().Name + " " + EditorJsonUtility.ToJson(c).Substring(0, Mathf.Min(400, EditorJsonUtility.ToJson(c).Length)));
    return string.Join("\n", s);
  }

  static float Height(GameObject go) { float lo = float.MaxValue, hi = float.MinValue;
    foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!s.name.EndsWith("_BODY")) continue; var m = new Mesh(); s.BakeMesh(m, false);
      var tr = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
      foreach (var v in m.vertices) { float y = tr.MultiplyPoint3x4(v).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } Object.DestroyImmediate(m); }
    return hi - lo; }

  static Material Mat(string path, Dictionary<string, string> tex) {
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["BaseColor"])); mat.SetColor("_BaseColor", Color.white);
    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["Normal"])); mat.EnableKeyword("_NORMALMAP");
    mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["MetallicSmoothness"])); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
    mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f); EditorUtility.SetDirty(mat); return mat;
  }

  [System.Serializable] public class SlotSig { public string slot; public int tris; public float cx; }
  [System.Serializable] public class PartsJson { public SlotSig[] body_slots; }

  public static string Import() {
    string src = Root + "/.local/u09/cp024/mod/"; Directory.CreateDirectory(Dir); Directory.CreateDirectory(Pf);
    // the "_Rig.fbx" suffix selects the Humanoid contract in CharacterArtPostprocessor (other names import as static meshes)
    AssetDatabase.DeleteAsset(Dir + "SK_HERO_TANK_B_MOD.fbx");
    string fbx = Dir + "SK_HERO_TANK_B_MOD_Rig.fbx"; File.Copy(src + "SK_HERO_TANK_B_MOD.fbx", fbx, true);
    var tex = new Dictionary<string, Dictionary<string, string>>();
    foreach (var tag in new[] { "BODY", "ARMOR" }) { tex[tag] = new Dictionary<string, string>();
      foreach (var k in new[] { "BaseColor", "Normal", "MetallicSmoothness" }) { string d = Dir + $"T_HERO_TANK_B_{tag}_{k}.png"; File.Copy(src + $"T_HERO_TANK_B_{tag}_{k}.png", d, true); tex[tag][k] = d; } }
    AssetDatabase.Refresh();
    foreach (var kv in tex.SelectMany(t => t.Value)) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(kv.Value);
      ti.textureType = kv.Key == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = kv.Key == "BaseColor"; ti.maxTextureSize = 2048; ti.mipmapEnabled = true;
      if (kv.Key == "MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput;
      ti.SaveAndReimport(); }
    var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    mi.importAnimation = false; mi.importCameras = mi.importLights = false; mi.globalScale = 1f; mi.useFileScale = true;
    var hd = ((ModelImporter)AssetImporter.GetAtPath("Assets/DungeonSovereign/Art/Characters/U03F/UndeadMale/SK_UndeadMale.fbx")).humanDescription;
    var names = new HashSet<string>(AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Transform>().Select(t => t.name));
    var map = Map().Where(h => names.Contains(h.boneName)).ToList();
    hd.human = map.ToArray(); hd.skeleton = new SkeletonBone[0];
    mi.humanDescription = hd; mi.SaveAndReimport();
    var avatar = DungeonSovereign.EditorTools.AvatarTPose.Apply(fbx, new DungeonSovereign.EditorTools.AvatarTPose.Options { legs = true, spine = false, arms = true, hands = true });
    var mBody = Mat(Dir + "M_HERO_TANK_B_MOD_BODY.mat", tex["BODY"]); var mArmor = Mat(Dir + "M_HERO_TANK_B_MOD_ARMOR.mat", tex["ARMOR"]);

    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    go.name = "PF_U09_HERO_TANK_B_MOD";
    var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    var body = smrs.First(s => s.name.EndsWith("_BODY"));
    // body submesh -> slot: Unity orders FBX submeshes by first use, not by slot index, so match by triangle count
    // (parts.json body_slots from u09_modular_hero.py); equal counts are split by side (L = the LeftUpperArm side)
    var pj = new PartsJson { body_slots = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(src + "parts.json"),
      "\"slot\":\\s*\"([^\"]+)\",\\s*\"tris\":\\s*(\\d+)").Cast<System.Text.RegularExpressions.Match>()
      .Select(m => new SlotSig { slot = m.Groups[1].Value, tris = int.Parse(m.Groups[2].Value) }).ToArray() };
    var bm = body.sharedMesh; var slotNames = new string[bm.subMeshCount];
    if (pj.body_slots.Length != bm.subMeshCount) throw new System.Exception($"body submeshes {bm.subMeshCount} != slots {pj.body_slots.Length}");
    var verts = bm.vertices; var hips = Bone(go, "Hips").position; float leftSign = Mathf.Sign(Bone(go, "LeftArm").position.x - hips.x);
    var used = new HashSet<string>();
    for (int si = 0; si < bm.subMeshCount; si++) {
      int t3 = (int)(bm.GetIndexCount(si) / 3);
      var cands = pj.body_slots.Where(x => x.tris == t3 && !used.Contains(x.slot)).ToList();
      if (cands.Count > 1) {
        var idx = bm.GetIndices(si); var c = Vector3.zero; foreach (var k in idx) c += verts[k]; c /= Mathf.Max(1, idx.Length);
        float side = Mathf.Sign(body.transform.TransformPoint(c).x - hips.x) * leftSign;    // +1 = left
        var pick = cands.Where(x => x.slot.EndsWith(side > 0 ? "_L" : "_R")).ToList(); if (pick.Count > 0) cands = pick; }
      if (cands.Count == 0) throw new System.Exception($"submesh {si} tris={t3}: no slot");
      slotNames[si] = cands[0].slot; used.Add(cands[0].slot); }
    var outfit = go.AddComponent<ModularOutfit>(); outfit.body = body; outfit.bodyMaterial = mBody;
    var log = new List<string> { "body submeshes: " + string.Join(",", slotNames.Select((n, i) => i + "=" + n)) };
    foreach (var s in smrs) {
      s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = false;
      if (s == body) { s.sharedMaterials = Enumerable.Repeat(mBody, s.sharedMesh.subMeshCount).ToArray(); continue; }
      if (s.name.EndsWith("_BEARD")) { s.sharedMaterial = mBody; continue; }
      string id = s.name.Replace("SK_HERO_TANK_B_", "");
      s.sharedMaterial = mArmor;
      if (!Slots.TryGetValue(id, out var sr)) { log.Add("unknown piece " + s.name); continue; }
      int cov = System.Array.FindIndex(slotNames, n => n == "BODY__" + id);
      outfit.pieces.Add(new ModularOutfit.Piece { id = id, slot = sr.slot, rigidity = sr.rig, renderer = s, coveredSubmeshes = cov >= 0 ? new[] { cov } : new int[0], equipped = true });
      log.Add($"{id}: slot={sr.slot} rig={sr.rig} covers={cov} tris={s.sharedMesh.triangles.Length / 3} bones={s.bones.Length}");
    }
    // height: same canonical character as HERO-TANK-B (race_heights.json is the single source of truth)
    var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(RaceHeightTable.AssetPath);
    var table = RaceHeightTable.Parse(ta.text); var ch = table.FindCharacter("HERO-TANK-B"); float target = ch != null ? table.Target(ch) : 1.45f;
    float h0 = Height(go); go.transform.localScale = Vector3.one * (target / h0);
    var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>();
    an.avatar = avatar; an.applyRootMotion = false; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    // posture profile and headgear slot copied from the approved-direction TANK-B prefab
    var refGo = AssetDatabase.LoadAssetAtPath<GameObject>(Ref);
    foreach (var t in new[] { typeof(HeadPosture), typeof(HeadgearMount), typeof(AttachmentSockets) }) {
      var rc = refGo ? refGo.GetComponent(t) : null; if (rc == null) continue;
      var c = go.GetComponent(t) ?? go.AddComponent(t); EditorUtility.CopySerialized(rc, c); log.Add("copied " + t.Name); }
    var hm = go.GetComponent<HeadgearMount>(); if (hm) hm.startHeadgear = null;     // helmet refit for the new head is a separate step
    int tris = smrs.Sum(s => s.sharedMesh.triangles.Length / 3);
    PrefabUtility.SaveAsPrefabAsset(go, Out); Object.DestroyImmediate(go); AssetDatabase.SaveAssets();
    return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} mapped={map.Count} jaw={map.Any(h => h.humanName == "Jaw")} eyes={map.Count(h => h.humanName.EndsWith("Eye"))} h0={h0:0.000} target={target:0.000} tris={tris} pieces={outfit.pieces.Count}\n" + string.Join("\n", log);
  }
  // ---------- gate scene: naked | partial | full combat set (same prefab, same light, same camera) ----------
  const string Scene = "Assets/DungeonSovereign/Scenes/Characters/U09_ModularGate.unity";
  public static readonly string[] Partial = { "CUIRASS", "MAIL_L", "MAIL_R", "BRACER_L", "BRACER_R", "BELT_TASSETS" };
  static Light Sun(string n, Vector3 e, float i, Color c) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }
  static Transform Bone(GameObject g, string n) => g.GetComponentsInChildren<Transform>(true).First(t => t.name == P + n);

  /// weapons fitted in the rest (T) pose from the hand landmarks: hammer haft across the fist (pinky -> index), grip point in the palm;
  /// shield on the outer left forearm, face toward the back of the hand. ESTIMATE fit for the gate board (WeaponGrip IK is the game path).
  static string Arm(GameObject g) {
    var hammer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Equipment/U09/PF_U09_ARM_HAMMER.prefab");
    var shield = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Equipment/U09/PF_U09_ARM_KINGDOM_SHIELD.prefab");
    var r = new List<string>();
    if (hammer) {
      Transform hand = Bone(g, "RightHand"), idx = Bone(g, "RightHandIndex1"), pky = Bone(g, "RightHandPinky1"), mid = Bone(g, "RightHandMiddle1");
      Vector3 across = (idx.position - pky.position).normalized, finger = (mid.position - hand.position).normalized;
      Vector3 palm = Vector3.Cross(finger, across).normalized; if (Vector3.Dot(palm, Vector3.down) < 0) palm = -palm;   // T-pose palms face down
      var w = (GameObject)PrefabUtility.InstantiatePrefab(hammer); w.name = "Weapon_Hammer";
      // long axis = prefab Y; the head is the wider end (vertex spread in the top vs bottom 15 % of the length)
      var pts = new List<Vector3>(); foreach (var mf in w.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) pts.Add(w.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
      float lo = pts.Min(q => q.y), hi = pts.Max(q => q.y), L = hi - lo;
      float Spread(System.Func<Vector3, bool> f) { var b = pts.Where(f).ToList(); return b.Count == 0 ? 0 : (b.Max(q => q.x) - b.Min(q => q.x)) + (b.Max(q => q.z) - b.Min(q => q.z)); }
      bool headUp = Spread(q => q.y > hi - 0.15f * L) >= Spread(q => q.y < lo + 0.15f * L);
      Vector3 gripLocal = new Vector3(0, headUp ? lo + 0.22f * L : hi - 0.22f * L, 0);
      w.transform.SetParent(hand, true); w.transform.localScale = Vector3.one * (1f / hand.lossyScale.x);
      w.transform.rotation = Quaternion.LookRotation(finger, headUp ? across : -across);
      Vector3 palmC = hand.position + (mid.position - hand.position) * 0.55f + palm * 0.035f * g.transform.localScale.x;
      w.transform.position += palmC - w.transform.TransformPoint(gripLocal);
      r.Add($"hammer headUp={headUp} L={L:0.00}");
    }
    if (shield) {
      Transform fa = Bone(g, "LeftForeArm"), hand = Bone(g, "LeftHand");
      Vector3 along = (hand.position - fa.position); var s = (GameObject)PrefabUtility.InstantiatePrefab(shield); s.name = "Shield_Kingdom";
      s.transform.SetParent(fa, true); s.transform.localScale = Vector3.one * (0.8f / fa.lossyScale.x);   // 0.76 m shield for a 1.45 m tank
      s.transform.rotation = Quaternion.LookRotation(Vector3.up, along.normalized);
      var rs = s.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
      Vector3 centre = fa.position + along * 0.55f + Vector3.up * (0.075f * g.transform.localScale.x);
      s.transform.position += centre - b.center + Vector3.up * (b.extents.y * 0.0f);
      r.Add($"shield size={b.size}");
    }
    return string.Join(" ", r);
  }

  public static string Stage() {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight;
    RenderSettings.ambientSkyColor = new Color(0.34f, 0.34f, 0.35f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
    Sun("Key", new Vector3(32, -35, 0), 1.6f, new Color(1f, 0.95f, 0.88f));
    Sun("Rim", new Vector3(20, 160, 0), 0.9f, new Color(0.92f, 0.93f, 1f)).shadows = LightShadows.None;
    Sun("Fill", new Vector3(55, 120, 0), 0.4f, new Color(0.9f, 0.9f, 0.92f)).shadows = LightShadows.None;
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 6;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); gm.SetFloat("_Smoothness", 0.2f);
    ground.GetComponent<Renderer>().sharedMaterial = gm;
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Out); var log = new List<string>();
    string[] names = { "MOD_NAKED", "MOD_PARTIAL", "MOD_FULL" };
    for (int i = 0; i < 3; i++) {
      var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); g.name = names[i]; g.transform.position = new Vector3((i - 1) * 1.25f, 0, 0);
      var o = g.GetComponent<ModularOutfit>();
      foreach (var p in o.pieces) p.equipped = i == 2 || (i == 1 && Partial.Contains(p.id));
      foreach (var p in o.pieces) if (p.renderer) p.renderer.enabled = p.equipped;      // edit-mode preview only; Awake rebuilds the body
      if (i == 2) log.Add(Arm(g));
      var an = g.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
      PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
    Directory.CreateDirectory(Path.GetDirectoryName(Scene)); EditorSceneManager.SaveScene(scene, Scene);
    return "staged " + Scene + " " + string.Join(" | ", log);
  }

  static string ReviewDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/review/modular"));
  static Camera Cam() { var cam = new GameObject("RecCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 24; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100;
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; return cam; }
  static void Shot(Camera cam, string name, Vector3 from, Vector3 at, int w, int h) {
    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
    var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    Directory.CreateDirectory(ReviewDir); File.WriteAllBytes(Path.Combine(ReviewDir, name + ".png"), t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); }

  /// Play Mode: stills of the three states (front, back, 3/4, close-ups) after ModularOutfit.Awake rebuilt the bodies
  public static string Stills() {
    if (!Application.isPlaying) return "not in Play Mode";
    var os = Object.FindObjectsByType<ModularOutfit>().OrderBy(o => o.transform.position.x).ToList();
    var cam = Cam(); var c = new Vector3(0, 0.75f, 0);
    Shot(cam, "states_front", new Vector3(0, 1.0f, 7.2f), c, 2400, 1200);
    Shot(cam, "states_back", new Vector3(0, 1.0f, -7.2f), c, 2400, 1200);
    Shot(cam, "states_q3", new Vector3(4.2f, 1.2f, 5.8f), c, 2400, 1200);
    foreach (var o in os) { var p = o.transform.position + Vector3.up * 1.05f;
      Shot(cam, "close_" + o.name, p + new Vector3(0.55f, 0.4f, 1.45f), p, 1000, 1200); }
    var info = os.Select(o => $"{o.name}: worn={o.pieces.Count(p => p.equipped)}/{o.pieces.Count} bodyTris={o.VisibleBodyTriangles}");
    Object.DestroyImmediate(cam.gameObject);
    return ReviewDir + "\n" + string.Join("\n", info);
  }

  /// Play Mode: motion range + runtime equip/unequip/swap on the middle character. 30 fps frames -> ffmpeg.
  public static readonly (string st, float len, float speed)[] Seq = {
    ("Locomotion", 2.0f, 0f), ("Locomotion", 3.0f, 1.6f), ("Locomotion", 2.0f, 4.5f), ("Locomotion", 1.0f, 0f), ("Attack", 2.2f, 0f), ("Cast", 2.4f, 0f), ("Hit", 1.4f, 0f), ("Locomotion", 4.0f, 0f), ("Death", 3.0f, 0f) };
  public static string Record(string outDir, int w, int h) {
    if (!Application.isPlaying) return "not in Play Mode";
    var os = Object.FindObjectsByType<ModularOutfit>().OrderBy(o => o.transform.position.x).ToList();
    var ans = os.Select(o => o.GetComponent<Animator>()).ToList();
    foreach (var a in ans) { foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true; a.Play("Locomotion", 0, 0f); }
    var cam = Cam(); var from = new Vector3(1.2f, 1.25f, 7.0f); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(0, 0.8f, 0) - from));
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; var starts = new List<int>(); int acc = 0;
    foreach (var q in Seq) { starts.Add(acc); acc += Mathf.RoundToInt(q.len * fps); }
    var mid = os[1]; int swapStart = starts[7];
    // runtime loadout changes on the middle character during the idle block (equip / unequip / swap)
    var steps = new (int f, string what, System.Action act)[] {
      (swapStart + 0,  "partial", () => mid.SetLoadout(Partial)),
      (swapStart + 20, "+PAULDRON_L/R", () => mid.SetSlot(EquipmentSlot.Shoulders, true)),
      (swapStart + 45, "-CUIRASS", () => mid.Unequip("CUIRASS")),
      (swapStart + 70, "swap BRACER_L->GAUNTLET_L", () => mid.Swap("BRACER_L", "GAUNTLET_L")),
      (swapStart + 95, "full", () => mid.SetLoadout(mid.pieces.Select(p => p.id))) };
    var chapters = Seq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}{(b.speed > 0 ? $" {b.speed:0.0} m/s (in place)" : "")}").ToList();
    chapters.AddRange(steps.Select(s => $"{s.f / (float)fps:0.00} MID {s.what}"));
    File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"), chapters);
    float spd = 0;
    DungeonSovereign.Dev.FrameRecorder.Begin(new[] { cam }, outDir, acc, fps, w, h, i => {
      int k = starts.FindLastIndex(x => x <= i);
      if (k > 0 && i == starts[k] && Seq[k].st != Seq[k - 1].st) foreach (var a in ans) a.CrossFade(Seq[k].st, 0.25f, 0, 0f);
      spd = Mathf.MoveTowards(spd, Seq[k].speed, 8f / fps); if (Seq[k].st != "Locomotion") spd = 0;
      foreach (var a in ans) a.SetFloat("Speed", spd);
      foreach (var s in steps) if (s.f == i) s.act();
    });
    return $"recording {acc} frames -> {outDir}";
  }
  public static string Status() { var r = Object.FindAnyObjectByType<DungeonSovereign.Dev.FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
  /// Play Mode diagnostic: drop the coverage mask on one character (pieces stay as worn) to tell mask holes from geometry gaps
  public static string NoMask(string who) {
    var o = Object.FindObjectsByType<ModularOutfit>().FirstOrDefault(x => x.name == who); if (!o) return "missing " + who;
    foreach (var p in o.pieces) p.coveredSubmeshes = new int[0]; o.Apply(); return who + " bodyTris=" + o.VisibleBodyTriangles; }
}

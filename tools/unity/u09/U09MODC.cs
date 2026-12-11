using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.RegularExpressions; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Characters;
/// U09 CP025 · HERO-TANK-C exemplary modular dwarf (GD CP024 pipeline). Imports tools/blender/u09_tankc_assemble.py
/// output: new Meshy base body (gambeson) + independent parts (local TRELLIS.2, Meshy pauldron), every part with its own
/// material, Jaw + eye bones, helmet as a rigid mesh on the Head bone, body submeshes BODY__<piece>; builds
/// PF_U09_HERO_TANK_C_MOD with ModularOutfit, hammer on WeaponGrip (right hand) and shield on the left forearm.
/// Meshy/TRELLIS-derived: Art/Prefabs Heroes folders are gitignored. ART REVIEW REQUIRED: ACCEPT_ART only by the owner.
public static class U09MODC {
  const string P = "mixamorig:", ID = "HERO_TANK_C";
  const string Dir = "Assets/DungeonSovereign/Art/Characters/Heroes/HERO-TANK-C-MOD/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/";
  const string Out = Pf + "PF_U09_HERO_TANK_C_MOD.prefab", Ref = Pf + "PF_U09_HERO_TANK_B.prefab";
  const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_Hero_Shared.controller";
  static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
  static string Src => Root + "/.local/u09/cp026/tankc/";
  static readonly string[] HF = { "Thumb", "Index", "Middle", "Ring", "Little" }, MF = { "Thumb", "Index", "Middle", "Ring", "Pinky" }, PH = { "Proximal", "Intermediate", "Distal" };
  static HumanBone HB(string h, string b) => new HumanBone { humanName = h, boneName = P + b, limit = new HumanLimit { useDefaultValues = true } };
  static List<HumanBone> Map() {
    var m = new List<HumanBone> { HB("Hips", "Hips"), HB("Spine", "Spine"), HB("Chest", "Spine1"), HB("UpperChest", "Spine2"), HB("Neck", "Neck"), HB("Head", "Head"),
      };
    // CP025: no Jaw / eyes in the Humanoid avatar: clips without jaw curves drive the jaw muscle to 0, which turned
    // the jaw 10.3 deg off the bind pose (chin and beard dropped). The Blender jaw bone is named LowerFace so the
    // importer's auto-mapper does not add it back; it stays skinned and is driven directly (lip-sync in LateUpdate).
    foreach (var s in new[] { "Left", "Right" }) {
      m.Add(HB(s + "Shoulder", s + "Shoulder")); m.Add(HB(s + "UpperArm", s + "Arm")); m.Add(HB(s + "LowerArm", s + "ForeArm")); m.Add(HB(s + "Hand", s + "Hand"));
      m.Add(HB(s + "UpperLeg", s + "UpLeg")); m.Add(HB(s + "LowerLeg", s + "Leg")); m.Add(HB(s + "Foot", s + "Foot")); m.Add(HB(s + "Toes", s + "ToeBase"));
      for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) m.Add(HB($"{s} {HF[f]} {PH[j]}", $"{s}Hand{MF[f]}{j + 1}"));
    }
    return m;
  }
  public static readonly Dictionary<string, (EquipmentSlot slot, EquipmentRigidity rig)> Slots = new() {
    {"HELM", (EquipmentSlot.Head, EquipmentRigidity.Rigid)}, {"CUIRASS", (EquipmentSlot.Chest, EquipmentRigidity.Rigid)},
    {"PAULDRON_L", (EquipmentSlot.Shoulders, EquipmentRigidity.Rigid)}, {"PAULDRON_R", (EquipmentSlot.Shoulders, EquipmentRigidity.Rigid)},
    {"BRACER_L", (EquipmentSlot.Wrists, EquipmentRigidity.Rigid)}, {"BRACER_R", (EquipmentSlot.Wrists, EquipmentRigidity.Rigid)},
    {"GAUNTLET_L", (EquipmentSlot.Hands, EquipmentRigidity.Rigid)}, {"GAUNTLET_R", (EquipmentSlot.Hands, EquipmentRigidity.Rigid)},
    {"FAULD", (EquipmentSlot.Waist, EquipmentRigidity.Rigid)},
    {"GREAVE_L", (EquipmentSlot.Legs, EquipmentRigidity.Rigid)}, {"GREAVE_R", (EquipmentSlot.Legs, EquipmentRigidity.Rigid)},
    {"SABATON_L", (EquipmentSlot.Feet, EquipmentRigidity.Skinned)}, {"SABATON_R", (EquipmentSlot.Feet, EquipmentRigidity.Skinned)} };
  public static readonly string[] Partial = { "CUIRASS", "BRACER_L", "BRACER_R", "FAULD", "GAUNTLET_L", "GAUNTLET_R" };

  static float Height(GameObject go) { float lo = float.MaxValue, hi = float.MinValue;
    foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!s.name.EndsWith("_BODY")) continue; var m = new Mesh(); s.BakeMesh(m, false);
      var tr = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
      foreach (var v in m.vertices) { float y = tr.MultiplyPoint3x4(v).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } Object.DestroyImmediate(m); }
    return hi - lo; }

  static Material Mat(string path, Dictionary<string, string> tex) {
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
    mat.SetTexture("_BaseMap", tex.TryGetValue("BaseColor", out var b) ? AssetDatabase.LoadAssetAtPath<Texture2D>(b) : null); mat.SetColor("_BaseColor", Color.white);
    bool hair = path.Contains("_HAIR") || path.Contains("_BEARD");          // hair: never metallic (image-to-3D maps guess metal)
    // hair: no normal map either: the image-to-3D hair normal map breaks the sculpted strands into blotches (CP025 A/B)
    if (!hair && tex.TryGetValue("Normal", out var n)) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(n)); mat.EnableKeyword("_NORMALMAP"); }
    else { mat.SetTexture("_BumpMap", null); mat.DisableKeyword("_NORMALMAP"); }
    if (!hair && tex.TryGetValue("MetallicSmoothness", out var ms)) {
      mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ms)); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f);
    } else { mat.SetTexture("_MetallicGlossMap", null); mat.DisableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", hair ? 0.22f : 0.35f); }
    EditorUtility.SetDirty(mat); return mat;
  }
  static Transform Bone(GameObject g, string n) => g.GetComponentsInChildren<Transform>(true).First(t => t.name == P + n);
  class SlotSig { public string slot; public int tris; }

  public static string Import() {
    Directory.CreateDirectory(Dir); Directory.CreateDirectory(Pf);
    string fbx = Dir + $"SK_{ID}_MOD_Rig.fbx"; File.Copy(Src + $"SK_{ID}_MOD.fbx", fbx, true);     // "_MOD_" = readable body (ModularOutfit), "_Rig" = Humanoid
    // textures: T_<ID>_<TAG>_<ROLE>.png for every material tag written by the assembler
    var tex = new Dictionary<string, Dictionary<string, string>>();
    foreach (var f in Directory.GetFiles(Src, $"T_{ID}_*.png")) {
      var m = Regex.Match(Path.GetFileNameWithoutExtension(f), $"^T_{ID}_(.+)_(BaseColor|Normal|MetallicSmoothness)$"); if (!m.Success) continue;
      string d = Dir + Path.GetFileName(f); File.Copy(f, d, true);
      if (!tex.ContainsKey(m.Groups[1].Value)) tex[m.Groups[1].Value] = new Dictionary<string, string>();
      tex[m.Groups[1].Value][m.Groups[2].Value] = d; }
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
    var mats = tex.ToDictionary(kv => kv.Key, kv => Mat(Dir + $"M_{ID}_MOD_{kv.Key}.mat", kv.Value));
    var mBody = mats["BODY"];

    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    go.name = "PF_U09_HERO_TANK_C_MOD";
    var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    var body = smrs.First(s => s.name.EndsWith("_BODY"));
    // body submesh -> slot by triangle count (Unity orders FBX submeshes by first use); equal counts split by side
    var pjText = File.ReadAllText(Src + "parts.json");
    var sigs = Regex.Matches(pjText, "\"slot\":\\s*\"([^\"]+)\",\\s*\"tris\":\\s*(\\d+)").Cast<Match>().Select(m => new SlotSig { slot = Regex.Replace(m.Groups[1].Value, @"\.\d+$", ""), tris = int.Parse(m.Groups[2].Value) }).ToArray();
    var bm = body.sharedMesh; var slotNames = new string[bm.subMeshCount];
    if (sigs.Length != bm.subMeshCount) throw new System.Exception($"body submeshes {bm.subMeshCount} != slots {sigs.Length}");
    var verts = bm.vertices; var hips = Bone(go, "Hips").position; float leftSign = Mathf.Sign(Bone(go, "LeftArm").position.x - hips.x);
    var used = new HashSet<string>();
    for (int si = 0; si < bm.subMeshCount; si++) {
      int t3 = (int)(bm.GetIndexCount(si) / 3);
      var cands = sigs.Where(x => x.tris == t3 && !used.Contains(x.slot)).ToList();
      if (cands.Count > 1) {
        var idx = bm.GetIndices(si); var c = Vector3.zero; foreach (var k in idx) c += verts[k]; c /= Mathf.Max(1, idx.Length);
        float side = Mathf.Sign(body.transform.TransformPoint(c).x - hips.x) * leftSign;
        var pick = cands.Where(x => x.slot.EndsWith(side > 0 ? "_L" : "_R")).ToList(); if (pick.Count > 0) cands = pick; }
      if (cands.Count == 0) throw new System.Exception($"submesh {si} tris={t3}: no slot");
      slotNames[si] = cands[0].slot; used.Add(cands[0].slot); }
    var outfit = go.AddComponent<ModularOutfit>(); outfit.body = body; outfit.bodyMaterial = mBody;
    var log = new List<string> { "body submeshes: " + string.Join(",", slotNames.Select((n, i) => i + "=" + n)) };
    string Tag(string id) => Regex.Replace(id, "_(L|R)$", "") switch { var t => t };
    foreach (var s in smrs) {
      s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = false;
      if (s == body) { s.sharedMaterials = Enumerable.Repeat(mBody, s.sharedMesh.subMeshCount).ToArray(); continue; }
      string id = s.name.Replace($"SK_{ID}_", "");
      s.sharedMaterial = mats.TryGetValue(Tag(id), out var pm) ? pm : mBody;
      if (id == "BEARD" || id == "HAIR") { log.Add($"{id} tris={s.sharedMesh.triangles.Length / 3} bones={s.bones.Length}"); continue; }
      if (!Slots.TryGetValue(id, out var sr)) { log.Add("unknown piece " + s.name); continue; }
      int cov = System.Array.FindIndex(slotNames, n => n == "BODY__" + id);
      outfit.pieces.Add(new ModularOutfit.Piece { id = id, slot = sr.slot, rigidity = sr.rig, renderer = s, coveredSubmeshes = cov >= 0 ? new[] { cov } : new int[0], equipped = true });
      log.Add($"{id}: slot={sr.slot} rig={sr.rig} covers={cov} tris={s.sharedMesh.triangles.Length / 3} bones={s.bones.Length} mat={s.sharedMaterial.name}");
    }
    // helmet: rigid mesh exported on the Head bone
    var helm = go.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.Contains("HELM"));
    if (helm) { helm.sharedMaterial = mats.TryGetValue("HELM", out var hm) ? hm : mBody;
      outfit.pieces.Add(new ModularOutfit.Piece { id = "HELM", slot = EquipmentSlot.Head, rigidity = EquipmentRigidity.Rigid, renderer = helm, coveredSubmeshes = new int[0], equipped = true,
        hides = smrs.Where(r => r.name.EndsWith("_HAIR")).Cast<Renderer>().ToArray() });          // hair under the helmet (beard stays)
      log.Add($"HELM: parent={helm.transform.parent.name} tris={helm.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3}"); }
    var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(RaceHeightTable.AssetPath);
    var table = RaceHeightTable.Parse(ta.text); var ch = table.FindCharacter("HERO-TANK-B"); float target = ch != null ? table.Target(ch) : 1.45f;
    float h0 = Height(go); go.transform.localScale = Vector3.one * (target / h0);
    var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>();
    an.avatar = avatar; an.applyRootMotion = false; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    var refGo = AssetDatabase.LoadAssetAtPath<GameObject>(Ref);
    foreach (var t in new[] { typeof(HeadPosture), typeof(AttachmentSockets) }) {
      var rc = refGo ? refGo.GetComponent(t) : null; if (rc == null) continue;
      var c = go.GetComponent(t) ?? go.AddComponent(t); EditorUtility.CopySerialized(rc, c); log.Add("copied " + t.Name); }
    log.Add(Arm(go));
    int tris = smrs.Sum(s => s.sharedMesh.triangles.Length / 3) + (helm ? helm.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 : 0);
    bool jawb = go.GetComponentsInChildren<Transform>(true).Any(t => t.name == P + "LowerFace");
    PrefabUtility.SaveAsPrefabAsset(go, Out); Object.DestroyImmediate(go); AssetDatabase.SaveAssets();
    return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} mapped={map.Count} jawBone={jawb} h0={h0:0.000} target={target:0.000} tris={tris} pieces={outfit.pieces.Count} mats={mats.Count}\n" + string.Join("\n", log);
  }

  /// LOD (GD CP024 §8): Unity 6 Mesh LOD generated by the importer on the same mesh assets (no LODGroup, no duplicated pieces), run after
  /// Import() so slot matching sees LOD0 triangle counts; reports levels and the index count of each level per renderer
  public static string Lod() {
    var fbx = Dir + "SK_HERO_TANK_C_MOD_Rig.fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
    mi.generateMeshLods = true; mi.SaveAndReimport();
    var meshes = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().ToList(); var log = new List<string>();
    long l0 = 0, lLast = 0;
    foreach (var m in meshes) {
      int n = m.lodCount; var per = new List<string>();
      for (int l = 0; l < n; l++) { long ic = 0; for (int s = 0; s < m.subMeshCount; s++) ic += m.GetIndexCount(s, l); per.Add((ic / 3).ToString()); }
      l0 += m.subMeshCount > 0 ? Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s, 0)) / 3 : 0;
      lLast += Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s, Mathf.Max(0, n - 1))) / 3;
      log.Add($"{m.name}: lods={n} tris/lod=[{string.Join(",", per)}]"); }
    return $"generateMeshLods={mi.generateMeshLods} total LOD0={l0} lastLOD={lLast}\n" + string.Join("\n", log);
  }

  /// hammer on WeaponGrip: socket under the right hand, haft across the fist (pinky -> index), grip marker in the palm;
  /// shield rigid on the outer left forearm (off hand). WeaponGrip keeps the weapon rigid and solves the off hand IK.
  static string Arm(GameObject g) {
    var hammer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Equipment/U09/PF_U09_ARM_HAMMER.prefab");
    var shield = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Equipment/U09/PF_U09_ARM_KINGDOM_SHIELD.prefab");
    var r = new List<string>();
    if (hammer) {
      Transform hand = Bone(g, "RightHand"), idx = Bone(g, "RightHandIndex1"), pky = Bone(g, "RightHandPinky1"), mid = Bone(g, "RightHandMiddle1");
      Vector3 across = (idx.position - pky.position).normalized, finger = (mid.position - hand.position).normalized;
      Vector3 palm = Vector3.Cross(finger, across).normalized; if (Vector3.Dot(palm, Vector3.down) < 0) palm = -palm;
      var sock = new GameObject("Socket_Weapon_Main").transform; sock.SetParent(hand, false); sock.localScale = Vector3.one / hand.lossyScale.x;
      var w = (GameObject)PrefabUtility.InstantiatePrefab(hammer); w.name = "Weapon_Hammer"; w.transform.SetParent(sock, false);
      var pts = new List<Vector3>(); foreach (var mf in w.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) pts.Add(w.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
      float lo = pts.Min(q => q.y), hi = pts.Max(q => q.y), L = hi - lo;
      float Spread(System.Func<Vector3, bool> f) { var b = pts.Where(f).ToList(); return b.Count == 0 ? 0 : (b.Max(q => q.x) - b.Min(q => q.x)) + (b.Max(q => q.z) - b.Min(q => q.z)); }
      bool headUp = Spread(q => q.y > hi - 0.15f * L) >= Spread(q => q.y < lo + 0.15f * L);
      float s = headUp ? 1 : -1; float pom = headUp ? lo : hi, tip = headUp ? hi : lo;
      Transform Mk(string n, float y) { var t = new GameObject(n).transform; t.SetParent(w.transform, false); t.localPosition = new Vector3(0, y, 0); return t; }
      var gMain = Mk("Grip_Main", pom + s * 0.22f * L); var gOff = Mk("Grip_Off", pom + s * 0.45f * L); var tTip = Mk("Tip", tip); var tPom = Mk("Pommel", pom);
      w.transform.rotation = Quaternion.LookRotation(finger, headUp ? across : -across);
      Vector3 palmC = hand.position + (mid.position - hand.position) * 0.55f + palm * 0.035f * g.transform.localScale.x;
      w.transform.position += palmC - gMain.position;
      var plant = new GameObject("Anchor_Weapon_Planted").transform; plant.SetParent(g.transform, false);
      plant.localPosition = new Vector3(0.25f, 0.55f * L, 0.35f) / g.transform.localScale.x; plant.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
      var wg = g.AddComponent<WeaponGrip>();
      wg.weapon = w.transform; wg.mainSocket = sock; wg.mainGrip = gMain; wg.offGrip = gOff; wg.tip = tTip; wg.pommel = tPom; wg.plantedAnchor = plant;
      wg.mainHand = HumanBodyBones.RightHand; wg.offHand = HumanBodyBones.LeftHand; wg.palmOffset = 0.06f; wg.defaultMode = WeaponGripMode.OneHand;
      r.Add($"hammer WeaponGrip OneHand headUp={headUp} L={L:0.00}");
    }
    if (shield) {
      Transform fa = Bone(g, "LeftForeArm"), hand = Bone(g, "LeftHand");
      Vector3 along = (hand.position - fa.position);
      var sock = new GameObject("Socket_Shield").transform; sock.SetParent(fa, false); sock.localScale = Vector3.one / fa.lossyScale.x;
      var sh = (GameObject)PrefabUtility.InstantiatePrefab(shield); sh.name = "Shield_Kingdom"; sh.transform.SetParent(sock, false);
      sh.transform.localScale = Vector3.one * 0.8f;
      sh.transform.rotation = Quaternion.LookRotation(Vector3.up, along.normalized);
      var rs = sh.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
      Vector3 centre = fa.position + along * 0.55f + Vector3.up * (0.09f * g.transform.localScale.x);
      sh.transform.position += centre - b.center;
      r.Add($"shield on LeftForeArm size={b.size}");
    }
    return string.Join(" | ", r);
  }

  /// tank combat set: shared hero controller overridden with Mixamo "Pro Sword and Shield" clips (one-handed weapon in the
  /// right hand, shield on the left arm), only clips that PASS the CP025 animation audit (reports/U09/data/anim_qa)
  const string Aoc = "Assets/DungeonSovereign/Animation/U09/AOC_U09_HeroTank_SS.overrideController";
  const string SS = "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/Pro Sword and Shield Pack/";
  public static readonly Dictionary<string, string> TankClips = new() {
    {"UAL_Idle_Loop", "sword and shield idle"}, {"UAL_Walk_Loop", "sword and shield walk"}, {"UAL_Jog_Fwd_Loop", "sword and shield run (2)"}, {"Armature|Jog_Fwd_Loop", "sword and shield run (2)"},
    {"UAL_Sword_Regular_A", "sword and shield slash (4)"}, {"UAL_Spell_Simple_Shoot", "sword and shield casting"},
    {"UAL_Hit_Chest", "sword and shield impact"}, {"UAL_Death01", "sword and shield death"} };
  public static string Anim() {
    var baseC = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Aoc);
    if (aoc == null) { aoc = new AnimatorOverrideController(baseC); AssetDatabase.CreateAsset(aoc, Aoc); } else aoc.runtimeAnimatorController = baseC;
    var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); aoc.GetOverrides(pairs); var log = new List<string>();
    for (int i = 0; i < pairs.Count; i++) {
      var k = pairs[i].Key; if (!TankClips.TryGetValue(k.name, out var f)) continue;
      var clip = AssetDatabase.LoadAllAssetsAtPath(SS + f + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
      pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(k, clip); log.Add($"{k.name} -> {(clip ? clip.name + $" loop={clip.isLooping} {clip.length:0.00}s" : "MISSING " + f)}"); }
    aoc.ApplyOverrides(pairs); EditorUtility.SetDirty(aoc); AssetDatabase.SaveAssets();
    var root = PrefabUtility.LoadPrefabContents(Out); root.GetComponent<Animator>().runtimeAnimatorController = aoc;
    PrefabUtility.SaveAsPrefabAsset(root, Out); PrefabUtility.UnloadPrefabContents(root);
    return string.Join("\n", log);
  }

  // ---------- gate scene + stills (same layout as CP024: naked | partial | full) ----------
  const string Scene = "Assets/DungeonSovereign/Scenes/Characters/U09_ModularGate_C.unity";
  static Light Sun(string n, Vector3 e, float i, Color c) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }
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
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Out);
    string[] names = { "MOD_BASE", "MOD_PARTIAL", "MOD_FULL" };
    for (int i = 0; i < 3; i++) {
      var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); g.name = names[i]; g.transform.position = new Vector3((i - 1) * 1.25f, 0, 0);
      var o = g.GetComponent<ModularOutfit>();
      foreach (var p in o.pieces) p.equipped = i == 2 || (i == 1 && Partial.Contains(p.id));
      foreach (var p in o.pieces) if (p.renderer) p.renderer.enabled = p.equipped;
      var wg = g.GetComponent<WeaponGrip>(); if (wg && i < 2) { wg.weapon.gameObject.SetActive(false); var sh = g.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Shield_Kingdom"); if (sh) sh.gameObject.SetActive(false); }
      g.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
      PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
    Directory.CreateDirectory(Path.GetDirectoryName(Scene)); EditorSceneManager.SaveScene(scene, Scene);
    return "staged " + Scene;
  }
  static string ReviewDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/review/modular_c"));
  static Camera Cam() { var cam = new GameObject("RecCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 24; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100;
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; return cam; }
  static void Shot(Camera cam, string name, Vector3 from, Vector3 at, int w, int h) {
    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
    var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    Directory.CreateDirectory(ReviewDir); File.WriteAllBytes(Path.Combine(ReviewDir, name + ".png"), t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); }
  public static string Stills() {
    if (!Application.isPlaying) return "not in Play Mode";
    var os = Object.FindObjectsByType<ModularOutfit>().OrderBy(o => o.transform.position.x).ToList();
    var cam = Cam(); var c = new Vector3(0, 0.75f, 0);
    Shot(cam, "states_front", new Vector3(0, 1.0f, 7.2f), c, 2400, 1200);
    Shot(cam, "states_back", new Vector3(0, 1.0f, -7.2f), c, 2400, 1200);
    Shot(cam, "states_q3", new Vector3(4.2f, 1.2f, 5.8f), c, 2400, 1200);
    foreach (var o in os) { var p = o.transform.position + Vector3.up * 1.0f;
      Shot(cam, "close_" + o.name, p + new Vector3(0.55f, 0.35f, 1.45f), p, 1000, 1200);
      Shot(cam, "close_back_" + o.name, p + new Vector3(-0.45f, 0.35f, -1.45f), p, 1000, 1200);
      // face: from where the head actually looks (the sword-and-shield stance turns the torso)
      var hd = o.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head); var f = Vector3.ProjectOnPlane(hd.forward, Vector3.up).normalized;
      var fc = hd.position + Vector3.up * 0.07f;
      Shot(cam, "face_" + o.name, fc + f * 0.95f + Vector3.up * 0.05f, fc, 1000, 1000);
      Shot(cam, "face_q3_" + o.name, fc + (Quaternion.Euler(0, 40, 0) * f) * 0.95f + Vector3.up * 0.05f, fc, 1000, 1000);
      Shot(cam, "face_side_" + o.name, fc + (Quaternion.Euler(0, 90, 0) * f) * 0.95f + Vector3.up * 0.05f, fc, 1000, 1000); }
    var info = os.Select(o => $"{o.name}: worn={o.pieces.Count(p => p.equipped)}/{o.pieces.Count} bodyTris={o.VisibleBodyTriangles}");
    Object.DestroyImmediate(cam.gameObject);
    return ReviewDir + "\n" + string.Join("\n", info);
  }
  public static readonly (string st, float len, float speed)[] Seq = {
    ("Locomotion", 2.0f, 0f), ("Locomotion", 3.0f, 1.6f), ("Locomotion", 2.0f, 4.5f), ("Locomotion", 1.0f, 0f), ("Attack", 2.6f, 0f), ("Cast", 2.4f, 0f), ("Hit", 1.4f, 0f), ("Locomotion", 4.0f, 0f), ("Death", 3.0f, 0f) };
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
    var steps = new (int f, string what, System.Action act)[] {
      (swapStart + 0,  "partial", () => mid.SetLoadout(Partial)),
      (swapStart + 20, "+PAULDRON_L/R", () => mid.SetSlot(EquipmentSlot.Shoulders, true)),
      (swapStart + 45, "+HELM", () => mid.Equip("HELM")),
      (swapStart + 70, "-CUIRASS", () => mid.Unequip("CUIRASS")),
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
}

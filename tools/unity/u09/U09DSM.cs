using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
/// U09 · Death Sovereign MESHY (night production, owner decision ACCEPT_ART_SOURCE for the Meshy body/cape/blade).
/// Import of the Meshy-rigged gameplay body (remesh 150k of the owner's 3.48M-tri master, Mixamo skeleton with fingers):
/// Humanoid avatar incl. 30 finger bones, URP material from the remesh textures (4K base / normal, metallic-smoothness
/// converted from glTF metal-roughness), body-only prefab on the existing DS controller (Animation Factory, no re-import).
public static class U09DSM {
  public const string Dir = "Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereignM/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
  const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DS_V2.controller";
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
  static float Height(GameObject go) { var b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
    foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); } return b.size.y; }
  /// heights of the existing DS prefabs, to keep the boss scale consistent
  public static string Measure() {
    var res = new List<string>();
    foreach (var p in new[] { "PF_U09_DSN_v1_Body", "PF_U09_DeathSovereign_v4_Rig", "PF_U09_DSM_Body" }) {
      var a = AssetDatabase.LoadAssetAtPath<GameObject>(Pf + p + ".prefab"); if (!a) { res.Add(p + " missing"); continue; }
      var g = (GameObject)PrefabUtility.InstantiatePrefab(a); res.Add($"{p}: h={Height(g):0.000} scale={g.transform.localScale.y:0.000}"); Object.DestroyImmediate(g); }
    return string.Join("; ", res);
  }
  /// src: absolute folder with SK fbx + T_DSM_Body_{BaseColor,Normal,MetallicSmoothness}.png; height: world height in m
  public static string Import(string srcFbx, string texDir, float height) {
    Directory.CreateDirectory(Dir);
    string fbx = Dir + "SK_DSM_Body_Rig.fbx";
    File.Copy(srcFbx, fbx, true);
    var tex = new Dictionary<string, string>();
    foreach (var k in new[] { "BaseColor", "Normal", "MetallicSmoothness" }) { string s = Path.Combine(texDir, $"T_DSM_Body_{k}.png"); string d = Dir + $"T_DSM_Body_{k}.png"; File.Copy(s, d, true); tex[k] = d; }
    AssetDatabase.Refresh();
    foreach (var kv in tex) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(kv.Value);
      ti.textureType = kv.Key == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = kv.Key == "BaseColor"; ti.maxTextureSize = 4096; ti.mipmapEnabled = true;
      if (kv.Key == "MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput;
      ti.SaveAndReimport(); }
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
    string matPath = Dir + "M_DSM_Body.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["BaseColor"])); mat.SetColor("_BaseColor", Color.white);
    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["Normal"])); mat.EnableKeyword("_NORMALMAP");
    mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex["MetallicSmoothness"])); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
    mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 0.85f);
    EditorUtility.SetDirty(mat);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    go.name = "PF_U09_DSM_Body";
    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = false; }
    float h0 = Height(go); go.transform.localScale = Vector3.one * (height / h0);
    var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
    an.avatar = avatar; an.applyRootMotion = false; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    string prefab = Pf + "PF_U09_DSM_Body.prefab";
    PrefabUtility.SaveAsPrefabAsset(go, prefab); Object.DestroyImmediate(go); AssetDatabase.SaveAssets();
    int fingers = hd.human.Count(h => h.humanName.Contains("Proximal") || h.humanName.Contains("Intermediate") || h.humanName.Contains("Distal"));
    return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} mapped={hd.human.Length} fingers={fingers} missing=[{string.Join(",", missing)}] h0={h0:0.000} scale={height / h0:0.000} -> {prefab}";
  }
}

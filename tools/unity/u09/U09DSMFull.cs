using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
using DungeonSovereign.Characters;
/// U09 continuation P0 · Death Sovereign MESHY complete character (owner: ACCEPT_ART_SOURCE body / cape / blade; no re-generation).
/// * SK_DSM_Full_Rig.fbx (tools/blender/u09_dsm_assemble.py): Meshy-rigged body + the HP Meshy cape decimated to 14k
///   (UVs kept, original 4K embroidery), fitted on the back, top band on Spine2/shoulders -> Unity Cloth (CapeClothRig);
/// * material pass v2 (tools/art/u09_dsm_textures.py): dark royal steel + navy plates, silver filigree, ice emission;
/// * Meshy blade decimated 24k + LOD1 9.6k, markers Grip_Main / Grip_Off / Guard / Pommel / Tip measured from the mesh
///   width profile (guard = widest section near the hilt end), never skinned;
/// * ArmedBase: socket under the LEFT hand + planted anchor (same scheme as U09DSN.Arm); the grip solve and the per-state
///   grip table then come from U09DSAnimV2.BuildKeepCtrl (existing controller AC_U09_DS_V2 kept).
public static class U09DSMFull {
  public const string Dir = "Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereignM/";
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
  const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DS_V2.controller";
  const string P = "mixamorig:";
  static readonly string[] HF = { "Thumb", "Index", "Middle", "Ring", "Little" }, MF = { "Thumb", "Index", "Middle", "Ring", "Pinky" }, PH = { "Proximal", "Intermediate", "Distal" };
  static HumanBone HB(string h, string b) => new HumanBone { humanName = h, boneName = P + b, limit = new HumanLimit { useDefaultValues = true } };
  static HumanBone[] Map() {
    var m = new List<HumanBone> { HB("Hips", "Hips"), HB("Spine", "Spine"), HB("Chest", "Spine1"), HB("UpperChest", "Spine2"), HB("Neck", "Neck"), HB("Head", "Head") };
    foreach (var s in new[] { "Left", "Right" }) {
      m.Add(HB(s + "Shoulder", s + "Shoulder")); m.Add(HB(s + "UpperArm", s + "Arm")); m.Add(HB(s + "LowerArm", s + "ForeArm")); m.Add(HB(s + "Hand", s + "Hand"));
      m.Add(HB(s + "UpperLeg", s + "UpLeg")); m.Add(HB(s + "LowerLeg", s + "Leg")); m.Add(HB(s + "Foot", s + "Foot")); m.Add(HB(s + "Toes", s + "ToeBase"));
      for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) m.Add(HB($"{s} {HF[f]} {PH[j]}", $"{s}Hand{MF[f]}{j + 1}"));
    }
    return m.ToArray();
  }
  static Bounds RB(IEnumerable<Renderer> rs) { Bounds b = default; bool f = true; foreach (var r in rs) { if (f) { b = r.bounds; f = false; } else b.Encapsulate(r.bounds); } return b; }
  static Texture2D Tex(string p, string kind) {
    var ti = (TextureImporter)AssetImporter.GetAtPath(p);
    ti.textureType = kind == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
    ti.sRGBTexture = kind == "BaseColor" || kind == "Emission"; ti.maxTextureSize = 4096; ti.mipmapEnabled = true;
    ti.alphaSource = kind == "MetallicSmoothness" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static Material Mat(string name, string bc, string n, string ms, string em, Color emColor, bool twoSided) {
    string path = Dir + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
    m.SetTexture("_BaseMap", Tex(bc, "BaseColor")); m.SetColor("_BaseColor", Color.white);
    m.SetTexture("_BumpMap", Tex(n, "Normal")); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f);
    m.SetTexture("_MetallicGlossMap", Tex(ms, "MetallicSmoothness")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 1f);
    if (em != null) { m.SetTexture("_EmissionMap", Tex(em, "Emission")); m.SetColor("_EmissionColor", emColor); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
    else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
    m.SetFloat("_Cull", twoSided ? 0f : 2f); m.doubleSidedGI = twoSided;
    EditorUtility.SetDirty(m); return m;
  }

  /// fullFbx: SK_DSM_Full_Rig.fbx; texDir: tex_v2; bladeDir: folder with SM_DSM_Blade(.fbx,_LOD1.fbx); height: world metres
  public static string Import(string fullFbx, string texDir, string bladeDir, float height, float bladeLength) {
    Directory.CreateDirectory(Dir); Directory.CreateDirectory(Dir + "Blade/");
    string fbx = Dir + "SK_DSM_Full_Rig.fbx"; File.Copy(fullFbx, fbx, true);
    foreach (var f in Directory.GetFiles(texDir, "T_DSM_*.png")) File.Copy(f, Dir + Path.GetFileName(f), true);
    foreach (var f in Directory.GetFiles(bladeDir, "SM_DSM_Blade*.fbx")) File.Copy(f, Dir + "Blade/" + Path.GetFileName(f), true);
    AssetDatabase.Refresh();
    // ---- humanoid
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
    // ---- materials
    var mBody = Mat("M_DSM_Body_v2", Dir + "T_DSM_Body_BaseColor_v2.png", Dir + "T_DSM_Body_Normal.png", Dir + "T_DSM_Body_MetallicSmoothness_v2.png", Dir + "T_DSM_Body_Emission.png", new Color(0.55f, 0.95f, 1.6f) * 1.6f, false);
    var mCape = Mat("M_DSM_Cape", Dir + "T_DSM_Cape_BaseColor.png", Dir + "T_DSM_Cape_Normal.png", Dir + "T_DSM_Cape_MetallicSmoothness.png", null, Color.black, true);
    var mBlade = Mat("M_DSM_Blade", Dir + "T_DSM_Blade_BaseColor.png", Dir + "T_DSM_Blade_Normal.png", Dir + "T_DSM_Blade_MetallicSmoothness.png", Dir + "T_DSM_Blade_Emission.png", new Color(0.5f, 0.9f, 1.6f) * 2.2f, false);
    // ---- character prefab
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    go.name = "PF_U09_DSM_Full";
    SkinnedMeshRenderer body = null, cape = null;
    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      bool isCape = r.name.Contains("Cape"); r.sharedMaterial = isCape ? mCape : mBody; r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = isCape;
      if (isCape) cape = r; else body = r; }
    float h0 = RB(new Renderer[] { body }).size.y; go.transform.localScale = Vector3.one * (height / h0);
    var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
    an.avatar = avatar; an.applyRootMotion = false; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
    float k = height / 1.87f;                                       // Blender metres -> game metres
    var cr = go.AddComponent<CapeClothRig>(); cr.cape = cape; cr.pinBand = 0.13f * k; cr.maxDistance = 0.42f * k; cr.torsoClearance = 0.03f * k; cr.maxTorsoRadius = 0.6f * k;
    cr.stretching = 0.95f; cr.bending = 0.2f; cr.damping = 0.18f; cr.friction = 0.5f; cr.wind = new Vector3(0.2f, 0f, -0.6f); cr.randomWind = 0.35f;
    int bodyTris = body.sharedMesh.triangles.Length / 3, capeTris = cape ? cape.sharedMesh.triangles.Length / 3 : 0;
    var gc = go.AddComponent<GroundContact>(); gc.body = body;               // Death: lowest body surface on the floor
    string prefab = Pf + "PF_U09_DSM_Full.prefab"; PrefabUtility.SaveAsPrefabAsset(go, prefab); Object.DestroyImmediate(go);
    // ---- blade prefab
    string bladeRes = Blade(mBlade, bladeLength);
    AssetDatabase.SaveAssets();
    int fingers = hd.human.Count(h => h.humanName.Contains("Proximal") || h.humanName.Contains("Intermediate") || h.humanName.Contains("Distal"));
    return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} mapped={hd.human.Length} fingers={fingers} missing=[{string.Join(",", missing)}] body tris={bodyTris} cape tris={capeTris} h0={h0:0.000} scale={height / h0:0.000} -> {prefab}\n{bladeRes}";
  }

  /// blade root = main grip, +Y = toward the tip (same convention as PF_U09_DS_Greatsword_v2)
  static string Blade(Material mat, float length) {
    string f0 = Dir + "Blade/SM_DSM_Blade.fbx", f1 = Dir + "Blade/SM_DSM_Blade_LOD1.fbx";
    foreach (var f in new[] { f0, f1 }) { var mi = (ModelImporter)AssetImporter.GetAtPath(f); if (mi == null) continue;
      mi.animationType = ModelImporterAnimationType.None; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.isReadable = true; mi.SaveAndReimport(); }
    var mesh0 = AssetDatabase.LoadAllAssetsAtPath(f0).OfType<Mesh>().First(); var mesh1 = AssetDatabase.LoadAllAssetsAtPath(f1).OfType<Mesh>().FirstOrDefault();
    var v = mesh0.vertices;                                                             // raw mesh space (the FBX node transform is not used)
    var bb = new Bounds(v[0], Vector3.zero); foreach (var x in v) bb.Encapsulate(x);
    int ax = bb.size.x > bb.size.y ? (bb.size.x > bb.size.z ? 0 : 2) : (bb.size.y > bb.size.z ? 1 : 2);
    float lo = bb.min[ax], hi = bb.max[ax], L = hi - lo; const int N = 60; var width = new float[N];
    foreach (var x in v) { int i = Mathf.Clamp((int)((x[ax] - lo) / L * N), 0, N - 1); float w = 0; for (int c = 0; c < 3; c++) if (c != ax) w = Mathf.Max(w, Mathf.Abs(x[c] - bb.center[c])); width[i] = Mathf.Max(width[i], w); }
    int g = 0; for (int i = 0; i < N; i++) if (width[i] > width[g]) g = i;          // crossguard: the widest section
    bool hiltAtHi = g > N / 2;                                                          // the guard sits near the hilt end
    float guard = lo + (g + 0.5f) * L / N, pommel = hiltAtHi ? hi : lo, tip = hiltAtHi ? lo : hi;
    float main = guard + (pommel - guard) * 0.22f, off = guard + (pommel - guard) * 0.58f;
    Vector3 A = Vector3.zero; A[ax] = Mathf.Sign(tip - pommel);                          // unit axis toward the tip
    float s = length / L;
    var root = new GameObject("PF_U09_DSM_Blade");
    var meshGo = new GameObject("Blade_Steel");                                         // "Steel": U09DSN/U09DSAnimV2 measure the blade width on it
    meshGo.transform.SetParent(root.transform, false);
    var rot = Quaternion.FromToRotation(A, Vector3.up);
    Vector3 c0 = bb.center; c0[ax] = main;
    meshGo.transform.localRotation = rot; meshGo.transform.localScale = Vector3.one * s; meshGo.transform.localPosition = -(rot * (c0 * s));
    meshGo.AddComponent<MeshFilter>().sharedMesh = mesh0; var mr = meshGo.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
    GameObject lod1 = null;
    if (mesh1 != null) { lod1 = Object.Instantiate(meshGo, root.transform); lod1.name = "Blade_Steel_LOD1"; lod1.GetComponent<MeshFilter>().sharedMesh = mesh1; }
    var lg = root.AddComponent<LODGroup>();
    lg.SetLODs(lod1 != null ? new[] { new LOD(0.12f, new Renderer[] { mr }), new LOD(0.02f, new Renderer[] { lod1.GetComponent<Renderer>() }) } : new[] { new LOD(0.02f, new Renderer[] { mr }) });
    void M(string n, float along) { var t = new GameObject(n).transform; t.SetParent(root.transform, false); t.localPosition = Vector3.up * (along - main) * Mathf.Sign(tip - pommel) * s; }
    M("Grip_Main", main); M("Grip_Off", off); M("Guard", guard); M("Pommel", pommel); M("Tip", tip);
    string prefab = Pf + "PF_U09_DSM_Blade.prefab"; PrefabUtility.SaveAsPrefabAsset(root, prefab); Object.DestroyImmediate(root);
    return $"blade: axis {"XYZ"[ax]}, mesh length {L:0.000} -> {length:0.00} m (x{s:0.000}), guard bin {g}/{N} hilt at {(hiltAtHi ? "max" : "min")}, " +
           $"grip main->tip {(tip - main) * Mathf.Sign(tip - pommel) * s:0.00} m, main->pommel {(main - pommel) * Mathf.Sign(tip - pommel) * s:0.00} m, tris {mesh0.triangles.Length / 3} / LOD1 {mesh1?.triangles.Length / 3} -> {prefab}";
  }

  /// U09DSN.Arm for the Meshy character + Meshy blade -> PF_U09_DSM_ArmedBase (then U09DSAnimV2.BuildKeepCtrl)
  public static string Arm() {
    AssetDatabase.Refresh();
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pf + "PF_U09_DSM_Full.prefab"));
    PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    var an = rig.GetComponent<Animator>(); var hand = an.GetBoneTransform(HumanBodyBones.LeftHand);
    var sock = new GameObject("Socket_Weapon_Main").transform; sock.SetParent(hand, false);
    sock.localScale = Vector3.one / hand.lossyScale.x;                                  // FBX bones carry a unit scale: the blade keeps its world size
    var sword = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pf + "PF_U09_DSM_Blade.prefab")); sword.transform.SetParent(sock, false);
    Transform F(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var r = F(c, n); if (r) return r; } return null; }
    var plant = new GameObject("Anchor_Weapon_Planted").transform; plant.SetParent(rig.transform, false);
    var gT = F(sword.transform, "Grip_Main"); var tT = F(sword.transform, "Tip"); float bladeLen = Vector3.Distance(gT.position, tT.position);
    Vector3 want = Quaternion.AngleAxis(6f, Vector3.right) * Vector3.down; var swR = sword.transform.rotation; var swP = sword.transform.position;
    Quaternion best = Quaternion.identity; float bestW = -1; var bladeR = F(sword.transform, "Blade_Steel").GetComponent<Renderer>();
    for (int a = 0; a < 360; a += 15) {
      sword.transform.rotation = swR; var q = Quaternion.AngleAxis(a, want) * (Quaternion.FromToRotation(tT.position - gT.position, want) * swR);
      sword.transform.rotation = q; float wX = bladeR.bounds.size.x - bladeR.bounds.size.z; if (wX > bestW) { bestW = wX; best = q; } }
    sword.transform.SetPositionAndRotation(swP, swR);
    float gripH = bladeLen * Mathf.Cos(6f * Mathf.Deg2Rad) + 0.03f;
    plant.localPosition = new Vector3(-0.05f, gripH, 0.75f - bladeLen * Mathf.Sin(6f * Mathf.Deg2Rad)) / rig.transform.localScale.x; plant.rotation = best;
    var g = rig.AddComponent<WeaponGrip>();
    g.weapon = sword.transform; g.mainSocket = sock; g.plantedAnchor = plant; g.mainGrip = gT; g.offGrip = F(sword.transform, "Grip_Off");
    g.tip = tT; g.pommel = F(sword.transform, "Pommel"); g.mainHand = HumanBodyBones.LeftHand; g.offHand = HumanBodyBones.RightHand; g.palmOffset = 0.11f;
    g.defaultMode = WeaponGripMode.OneHand;
    string outP = Pf + "PF_U09_DSM_ArmedBase.prefab"; rig.name = Path.GetFileNameWithoutExtension(outP);
    PrefabUtility.SaveAsPrefabAsset(rig, outP); Object.DestroyImmediate(rig); AssetDatabase.SaveAssets();
    return $"{outP}: hand lossyScale {hand.lossyScale.x:0.000}; blade grip->tip {bladeLen:0.00} m, planted grip {gripH:0.00} m";
  }
  /// rest anchor after U09DSAnimV2 (its offset is in prefab-local units, tuned for scale 1): sword standing in the floor
  /// beside the left leg, blade sunk ~0.15 m, in world metres for this prefab scale
  public static string FixRest(float x, float y, float z) {
    string p = Pf + "PF_U09_DSM_Armed.prefab"; var root = PrefabUtility.LoadPrefabContents(p);
    var g = root.GetComponent<WeaponGrip>(); float sc = root.transform.localScale.x;
    g.restAnchor.localPosition = g.plantedAnchor.localPosition + new Vector3(x, y, z) / sc; g.restAnchor.localRotation = g.plantedAnchor.localRotation;
    string r = $"rest local {g.restAnchor.localPosition} (scale {sc:0.000})";
    PrefabUtility.SaveAsPrefabAsset(root, p); PrefabUtility.UnloadPrefabContents(root); return r;
  }
  /// add GroundContact to an existing prefab (body = the largest non-cloth skinned mesh)
  public static string AddGround(string prefab) {
    var root = PrefabUtility.LoadPrefabContents(prefab);
    var gc = root.GetComponent<GroundContact>() ?? root.AddComponent<GroundContact>(); gc.body = null;
    int best = -1; foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>()) if (!r.name.Contains("Cape") && r.sharedMesh.vertexCount > best) { best = r.sharedMesh.vertexCount; gc.body = r; }
    string n = gc.body.name; PrefabUtility.SaveAsPrefabAsset(root, prefab); PrefabUtility.UnloadPrefabContents(root); return prefab + " body=" + n;
  }
}

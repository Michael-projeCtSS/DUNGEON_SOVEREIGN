using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using DungeonSovereign.Characters; using System.Threading.Tasks; using System.Globalization;
// Catalogue renders (owner request CP024 review §9): every current character, four views (front, back, side, 3/4), idle pose from its own Animator
// (game path, not clip sampling), neutral studio light, same camera rules for all. Output reports/catalog/renders/<ID>/*.png + tech.json.
public static class U09CAT {
  const string P = "Assets/DungeonSovereign/Prefabs/Characters/";
  static readonly string[,] List = {
    {"HERO-TANK-C-MOD", "Heroes/PF_U09_HERO_TANK_C_MOD"}, {"HERO-TANK-B", "Heroes/PF_U09_HERO_TANK_B"}, {"HERO-TANK", "Heroes/PF_U09_HERO_TANK"},
    {"HERO-HEALER", "Heroes/PF_U09_HERO_HEALER"}, {"HERO-HUNTER", "Heroes/PF_U09_HERO_HUNTER"}, {"HERO-MAGE", "Heroes/PF_U09_HERO_MAGE"}, {"HERO-ROGUE", "Heroes/PF_U09_HERO_ROGUE"},
    {"DSM", "Unique/PF_U09_DSM_Armed"}, {"DS-V4", "Unique/PF_U09_DeathSovereign_v4_Anim"},
    // CP051: isolated reconstruction candidates (Claude, local) - full path under Assets/DungeonSovereign/
    {"BORIN-RECON-v3", "@Prefabs/Reconstruction/PF_U09_BORIN_RECON_v3"}, {"BORIN-RECON-v3_1", "@Prefabs/Reconstruction/PF_U09_BORIN_RECON_v3_1"}, {"ALDA-RECON-v1", "@Prefabs/Reconstruction/PF_U09_ALDA_RECON_v1"}, {"ALDA-RECON-v1_1", "@Prefabs/Reconstruction/PF_U09_ALDA_RECON_v1_1"},
    {"KESH-RECON-v1", "@Prefabs/Reconstruction/PF_U09_KESH_RECON_v1"}, {"KESH-RECON-v1_1", "@Prefabs/Reconstruction/PF_U09_KESH_RECON_v1_1"},
    {"SYLWEN-RECON-v1", "@Prefabs/Reconstruction/PF_U09_SYLWEN_RECON_v1"}, {"ILMAR-STAFF-v1", "@Prefabs/Reconstruction/PF_U09_ILMAR_STAFF_v1"},
    {"LDR-BULLKIN", "Leaders/PF_U09_LDR_BULLKIN"}, {"LDR-DWARF", "Leaders/PF_U09_LDR_DWARF"}, {"LDR-GNOME", "Leaders/PF_U09_LDR_GNOME"}, {"LDR-GOBLIN", "Leaders/PF_U09_LDR_GOBLIN"},
    {"LDR-HELF", "Leaders/PF_U09_LDR_HELF"}, {"LDR-HUMAN", "Leaders/PF_U09_LDR_HUMAN"}, {"LDR-OGRE", "Leaders/PF_U09_LDR_OGRE"}, {"LDR-ORC", "Leaders/PF_U09_LDR_ORC"},
    {"LDR-TROLL", "Leaders/PF_U09_LDR_TROLL"}, {"LDR-UNDEAD", "Leaders/PF_U09_LDR_UNDEAD"}, {"LDR-WELF", "Leaders/PF_U09_LDR_WELF"}, {"LDR-WEREWOLF", "Leaders/PF_U09_LDR_WEREWOLF"},
    {"CRYPT-002", "Leaders/PF_U09_CRYPT_002"}, {"CRYPT-003", "Leaders/PF_U09_CRYPT_003"}, {"CRYPT-004", "Leaders/PF_U09_CRYPT_004"}, {"CRYPT-005", "Leaders/PF_U09_CRYPT_005"},
    {"CRYPT-006", "Leaders/PF_U09_CRYPT_006"}, {"CRYPT-007", "Leaders/PF_U09_CRYPT_007"},
    {"CRE-ARMORED-ELITE", "Creatures/PF_U09_CRE_ARMORED_ELITE"}, {"CRE-FROST-KNIGHT", "Creatures/PF_U09_CRE_FROST_KNIGHT"}, {"CRE-GARGOYLE", "Creatures/PF_U09_CRE_GARGOYLE"},
    {"CRE-GHOUL", "Creatures/PF_U09_CRE_GHOUL"}, {"CRE-ICE-CONSTRUCT", "Creatures/PF_U09_CRE_ICE_CONSTRUCT"}, {"CRE-NECROMANCER", "Creatures/PF_U09_CRE_NECROMANCER"},
    {"CRE-SKEL-ARCHER", "Creatures/PF_U09_CRE_SKEL_ARCHER"}, {"CRE-SKEL-SWORD", "Creatures/PF_U09_CRE_SKEL_SWORD"}, {"CRE-STITCHED-BRUTE", "Creatures/PF_U09_CRE_STITCHED_BRUTE"},
    {"CRE-STONE-CONSTRUCT", "Creatures/PF_U09_CRE_STONE_CONSTRUCT"}, {"CRE-UNDEAD-GUARD", "Creatures/PF_U09_CRE_UNDEAD_GUARD"},
  };
  static string Out => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/catalog/renders"));

  public static string Prepare() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); return "empty scene"; }
  public static async Task<string> Run(string only, int w, int h) {
    if (!Application.isPlaying) return "enter Play Mode first (Prepare, editor.playmode start)";

    foreach (var o in Object.FindObjectsByType<GameObject>()) if (o.transform.parent == null) Object.Destroy(o);
    await Task.Delay(100);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.37f, 0.40f);
    RenderSettings.ambientEquatorColor = new Color(0.20f, 0.20f, 0.21f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
    var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.55f; key.shadows = LightShadows.Soft; key.transform.eulerAngles = new Vector3(38, -32, 0);
    var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 0.55f; rim.color = new Color(0.75f, 0.82f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
    var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.transform.localScale = new Vector3(6, 0.005f, 6); floor.transform.position = new Vector3(0, -0.005f, 0);
    var fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); fm.SetColor("_BaseColor", new Color(0.13f, 0.135f, 0.15f)); fm.SetFloat("_Smoothness", 0.15f); floor.GetComponent<Renderer>().sharedMaterial = fm;
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 22; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200;
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.075f, 0.08f, 0.10f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var tech = new StringBuilder("{\n"); int done = 0; var log = new StringBuilder();
    for (int i = 0; i < List.GetLength(0); i++) {
      string id = List[i, 0], path = (List[i, 1].StartsWith("@") ? "Assets/DungeonSovereign/" + List[i, 1].Substring(1) : P + List[i, 1]) + ".prefab";
      if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(id)) continue;
      var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (pf == null) { log.Append(id + ": MISSING; "); continue; }
      var g = Object.Instantiate(pf, Vector3.zero, Quaternion.identity);
      var mo = g.GetComponentInChildren<ModularOutfit>();
      var an = g.GetComponentInChildren<Animator>();
      string pose = an != null && an.runtimeAnimatorController != null ? "idle (Play Mode, Animator)" : "bind (no controller)";
      foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
      await Task.Delay(1800);
      var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)).ToArray();
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      float hgt = b.max.y; float fit = Mathf.Max(hgt * 1.10f, Mathf.Max(b.size.x, b.size.z) * 1.02f * h / w);
      float dist = fit * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z);
      var aim = new Vector3(b.center.x, Mathf.Max(hgt * 0.5f, b.center.y), b.center.z);
      string dir = Path.Combine(Out, id); Directory.CreateDirectory(dir);
      // CP025: views follow where the upper body faces in the idle (combat stances turn the torso; HERO-TANK-C's
      // sword-and-shield idle by ~60 deg): facing = shoulder line x up, used when it differs from the root by > 20 deg
      float face = 0f;
      if (an != null && an.isHuman) { var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var ra = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
        if (la && ra) { var f = Vector3.Cross(ra.position - la.position, Vector3.up); f.y = 0; if (f.sqrMagnitude > 1e-4) { float a = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; if (Mathf.Abs(Mathf.DeltaAngle(0, a)) > 20f) face = a; } } }
      foreach (var (name, yaw) in new[] { ("front", 0f), ("q3", 35f), ("side", 90f), ("back", 180f) }) {
        var off = Quaternion.Euler(0, face + yaw, 0) * new Vector3(0, 0, dist);
        cam.transform.position = aim + off + Vector3.up * hgt * 0.04f; cam.transform.rotation = Quaternion.LookRotation(aim - cam.transform.position);
        var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(rt);
      }
      int tris = 0, bones = 0, mats = 0;
      foreach (var r in rs) {
        Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (m == null) continue;
        for (int s = 0; s < m.subMeshCount; s++) tris += (int)m.GetIndexCount(s) / 3;
        if (r is SkinnedMeshRenderer sk2) bones = Mathf.Max(bones, sk2.bones.Length); mats += r.sharedMaterials.Length;
      }
      if (done > 0) tech.Append(",\n");
      tech.Append($"  \"{id}\": {{\"prefab\": \"{path.Replace("Assets/DungeonSovereign/", "")}\", \"height_visual_m\": {hgt.ToString("0.000", CultureInfo.InvariantCulture)}, \"width_m\": {b.size.x.ToString("0.000", CultureInfo.InvariantCulture)}, \"tris\": {tris}, \"bones\": {bones}, \"materials\": {mats}, \"renderers\": {rs.Length}, \"modular_pieces\": {(mo != null ? mo.pieces.Count : 0)}, \"pose\": \"{pose}\"}}");
      Object.Destroy(g); await Task.Delay(150); done++;
    }
    tech.Append("\n}\n");
    if (string.IsNullOrEmpty(only)) File.WriteAllText(Path.Combine(Out, "tech.json"), tech.ToString());
    else File.WriteAllText(Path.Combine(Out, "tech_partial.json"), tech.ToString());
    return $"rendered {done}; {log}";
  }
}

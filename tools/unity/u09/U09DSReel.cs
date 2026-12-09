using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using DungeonSovereign.Dev;
/// U09 · Death Sovereign V2 Play Mode reel: real Animator + WeaponGrip + RootMotionPolicy + Unity Cloth cape, four views
/// at once (front 3/4, side, back, strategic). The body moves at exactly the clip's natural speed (Speed = speed), so
/// any foot sliding on the grid is a real defect. chapters.txt lists the states for the labels.
public static class U09DSReel {
  const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v3_Anim.prefab";
  public const float VWalk = 1.64f, VRun = 5.86f;
  public static readonly (string st, float len, float speed)[] Seq = {
    ("Boss_Idle", 3.0f, 0), ("Boss_CombatStance", 1.5f, 0), ("Boss_Locomotion", 4.0f, VWalk), ("Boss_Locomotion", 2.0f, VRun), ("Boss_Locomotion", 1.5f, VWalk),
    ("Boss_CombatStance", 1.5f, 0), ("Boss_Turn90L", 1.4f, 0), ("Boss_Turn90R", 1.4f, 0), ("Boss_Turn180", 1.6f, 0), ("Boss_CombatStance", 1.0f, 0),
    ("Boss_Attack2H_Sweep", 1.6f, 0), ("Boss_Attack2H_Overhead", 1.5f, 0), ("Boss_Attack2H_Combo", 2.1f, 0), ("Boss_HeavyStrike", 2.4f, 0),
    ("Boss_Block", 1.4f, 0), ("Hit", 1.6f, 0), ("Boss_CastIce", 5.0f, 0), ("Boss_Aura", 3.6f, 0), ("Speech", 4.0f, 0), ("Boss_Summon", 3.6f, 0), ("Boss_CombatStance", 1.5f, 0), ("Death", 3.4f, 0) };
  public static string Stage() {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.42f, 0.44f, 0.5f); RenderSettings.ambientEquatorColor = new Color(0.24f, 0.24f, 0.27f);
    var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.7f; key.transform.eulerAngles = new Vector3(40, -30, 0); key.shadows = LightShadows.Soft;
    var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.2f; rim.color = new Color(0.65f, 0.8f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Ground"; ground.transform.localScale = Vector3.one * 8;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.14f, 0.145f, 0.155f)); gm.SetFloat("_Smoothness", 0.05f); ground.GetComponent<Renderer>().sharedMaterial = gm;
    var lm = new Material(gm); lm.SetColor("_BaseColor", new Color(0.3f, 0.31f, 0.34f));
    for (int i = -40; i <= 40; i++) foreach (bool x in new[] { true, false }) {
      var l = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(l.GetComponent<Collider>());
      l.transform.position = x ? new Vector3(i, 0.002f, 0) : new Vector3(0, 0.002f, i); l.transform.localScale = x ? new Vector3(0.02f, 0.002f, 80) : new Vector3(80, 0.002f, 0.02f);
      l.GetComponent<Renderer>().sharedMaterial = lm; }
    var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pf)); hero.name = "Subject";
    hero.transform.position = new Vector3(0, 0, -12);
    return "stage";
  }
  public static string Record(string outDir) {
    if (!Application.isPlaying) return "not in Play Mode";
    var hero = GameObject.Find("Subject"); var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    foreach (var s in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
    var hips = an.GetBoneTransform(HumanBodyBones.Hips);
    var cams = new List<Camera>();
    for (int i = 0; i < 4; i++) {
      var c = new GameObject("Cam" + i).AddComponent<Camera>(); c.enabled = false; c.fieldOfView = i == 3 ? 40 : 32; c.nearClipPlane = 0.1f; c.farClipPlane = 120;
      c.rect = new Rect((i % 2) * 0.5f, i < 2 ? 0.5f : 0f, 0.5f, 0.5f); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.1f, 0.11f, 0.13f);
      c.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cams.Add(c); }
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; var starts = new List<int>(); int acc = 0;
    foreach (var s in Seq) { starts.Add(acc); acc += Mathf.RoundToInt(s.len * fps); }
    File.WriteAllLines(Path.Combine(outDir, "..", "chapters.txt"), Seq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}{(b.speed > 0 ? $" {b.speed:0.00} m/s" : "")}"));
    an.Play(Seq[0].st, 0, 0f); float spd = 0, camYaw = 0;
    FrameRecorder.Begin(cams.ToArray(), outDir, acc, fps, 1920, 1080, i => {
      int k = starts.FindLastIndex(x => x <= i);
      if (k > 0 && i == starts[k] && Seq[k].st != Seq[k - 1].st) an.CrossFade(Seq[k].st, 0.25f, 0, 0f);
      // speed eases between targets (0.4 s), the body moves exactly at the blend tree's speed
      spd = Mathf.MoveTowards(spd, Seq[k].speed, 12f / fps);
      if (Seq[k].st != "Boss_Locomotion") spd = 0;
      an.SetFloat("Speed", spd);
      hero.transform.position += hero.transform.forward * spd / fps;
      Vector3 p = new Vector3(hips.position.x, 0, hips.position.z); var f = hero.transform.forward; var r = hero.transform.right;
      void Aim(Camera c, Vector3 off, float lookH) { c.transform.SetPositionAndRotation(p + off, Quaternion.LookRotation(p + Vector3.up * lookH - (p + off))); }
      // views follow the body's facing smoothly (a turn still reads as a turn: the camera lags 0.6 s)
      camYaw = i == 0 ? hero.transform.eulerAngles.y : Mathf.LerpAngle(camYaw, hero.transform.eulerAngles.y, 1f - Mathf.Exp(-1.6f / fps));
      var q = Quaternion.Euler(0, camYaw, 0);
      Aim(cams[0], q * (Quaternion.Euler(0, 25, 0) * Vector3.forward * 9f) + Vector3.up * 2.0f, 1.5f);   // front 3/4
      Aim(cams[1], q * (Vector3.right * 9f) + Vector3.up * 1.6f, 1.4f);                                 // side
      Aim(cams[2], q * (Vector3.back * 9f) + Vector3.up * 2.0f, 1.5f);                                  // back
      Aim(cams[3], q * new Vector3(-9f, 13f, 9f), 0.8f);                                                // strategic
    });
    return $"recording {acc} frames -> {outDir}";
  }
  public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

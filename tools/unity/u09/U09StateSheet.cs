using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using DungeonSovereign.Characters;
/// Game-path review (Animator Play + Update, skin matrices recomputed per render): every state of a controller on a
/// character, K frames per state, front 3/4 and side, plus a per-state hand-gap timeline (two-hand grip detection).
public static class U09StateSheet {
  static Vector3 Palm(Animator an, bool left) {
    var h = an.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
    var m = an.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
    return m ? Vector3.Lerp(h.position, m.position, 0.55f) : h.position;
  }
  public static string Run(string prefab, string ctrl, string outDir, bool hideWeapon, string onlyStates) => RunZ(prefab, ctrl, outDir, hideWeapon, onlyStates, 1f);
  public static string RunZ(string prefab, string ctrl, string outDir, bool hideWeapon, string onlyStates, float zoom) {
    Directory.CreateDirectory(outDir);
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.55f,0.57f,0.62f); RenderSettings.ambientEquatorColor = new Color(0.35f,0.35f,0.38f);
    var key = new GameObject("K").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.4f; key.transform.eulerAngles = new Vector3(35, 200, 0);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
    foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
    foreach (var c in go.GetComponentsInChildren<Cloth>()) c.enabled = false;
    if (hideWeapon) { var w = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("PF_U09_DS_Greatsword")); if (w) w.gameObject.SetActive(false); }
    foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
    var grip = go.GetComponent<WeaponGrip>(); var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrl); an.runtimeAnimatorController = ac;
    var states = ac.layers[0].stateMachine.states.Select(s => s.state.name).Where(n => string.IsNullOrEmpty(onlyStates) || onlyStates.Split('|').Contains(n)).ToList();
    var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.17f,0.18f,0.2f);
    int W = 260, H = 380, K = 5; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
    var csv = new StringBuilder("state;hand_gap_by_t(10 samples);two_hand_fraction\n");
    const int PerPage = 6; int page = 0;
    for (int p0 = 0; p0 < states.Count; p0 += PerPage) {
      var chunk = states.Skip(p0).Take(PerPage).ToList();
      var canvas = new Texture2D(W * K * 2, H * chunk.Count, TextureFormat.RGB24, false);
      for (int r = 0; r < chunk.Count; r++) {
        string st = chunk[r]; var gaps = new List<float>();
        for (int i = 0; i < 10; i++) { an.Rebind(); an.SetFloat("Speed", st.Contains("Locomotion") ? 1.6f : 0f); an.SetFloat("MoveScale", 1f); an.Play(st, 0, i / 10f); an.Update(0f); gaps.Add(Vector3.Distance(Palm(an, true), Palm(an, false))); }
        csv.Append($"{st};{string.Join(" ", gaps.Select(g => g.ToString("0.00")))};{gaps.Count(g => g < 0.45f) / 10f:0.0}\n");
        for (int k = 0; k < K; k++) {
          an.Rebind(); an.SetFloat("Speed", st.Contains("Locomotion") ? 1.6f : 0f); an.SetFloat("MoveScale", 1f); an.Play(st, 0, k / (float)K + 0.05f); an.Update(0f); if (grip && !hideWeapon) grip.Step(10f);
          var c = an.GetBoneTransform(HumanBodyBones.Hips).position;
          for (int v = 0; v < 2; v++) {
            cam.transform.position = c + (v == 0 ? new Vector3(1.8f, 0.3f, 6.6f) : new Vector3(6.8f, 0.3f, 0.4f)) / zoom + Vector3.up * (zoom > 1 ? 0.5f : 0); cam.transform.LookAt(c + Vector3.up * (zoom > 1 ? 0.45f : 0.05f));
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            canvas.SetPixels((k * 2 + v) * W, (chunk.Count - 1 - r) * H, W, H, tex.GetPixels());
          }
        }
      }
      canvas.Apply(); File.WriteAllBytes(Path.Combine(outDir, $"states_{page:D2}.png"), canvas.EncodeToPNG()); page++;
    }
    File.WriteAllText(Path.Combine(outDir, "states.csv"), csv.ToString() + "order: " + string.Join(",", states), new UTF8Encoding(false));
    return csv.ToString() + "order: " + string.Join(",", states);
  }
}

using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Animations; using UnityEngine.Playables; using UnityEngine.Rendering;
public static class U09HandView {
  public static string Run(string prefab, string clipsCsv, string outPng) {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.55f,0.57f,0.6f); RenderSettings.ambientEquatorColor = new Color(0.35f,0.35f,0.37f);
    var key = new GameObject("K").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.5f; key.transform.eulerAngles = new Vector3(35, 200, 0);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
    foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
    var w = go.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("PF_U09_DS_Greatsword")); if (w) w.gameObject.SetActive(false);
    var an = go.GetComponent<Animator>();
    var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 28; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.17f,0.18f,0.2f);
    const int W = 320, H = 440; var clips = clipsCsv.Split('|'); const int K = 4;
    var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
    var canvas = new Texture2D(W * K * 2, H * clips.Length, TextureFormat.RGB24, false);
    for (int r = 0; r < clips.Length; r++) {
      var clip = AssetDatabase.LoadAllAssetsAtPath(clips[r]).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
      var g = PlayableGraph.Create(); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
      var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(true); var o = AnimationPlayableOutput.Create(g, "o", an); o.SetSourcePlayable(cp);
      for (int k = 0; k < K; k++) {
        cp.SetTime(clip.length * k / (K - 1) * 0.98f); g.Evaluate(0);
        var c = an.GetBoneTransform(HumanBodyBones.Hips).position;
        for (int v = 0; v < 2; v++) {
          cam.transform.position = c + (v == 0 ? new Vector3(0.6f, 0.2f, 6.2f) : new Vector3(6.2f, 0.2f, 0.6f)); cam.transform.LookAt(c + Vector3.up * 0.1f);
          cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
          canvas.SetPixels((k * 2 + v) * W, (clips.Length - 1 - r) * H, W, H, tex.GetPixels());
        }
      }
      g.Destroy();
    }
    canvas.Apply(); File.WriteAllBytes(outPng, canvas.EncodeToPNG());
    return outPng;
  }
}

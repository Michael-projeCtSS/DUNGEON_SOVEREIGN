using System.IO; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class U09LegBlock {
  public static string Run() {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.45f,0.47f,0.5f); RenderSettings.ambientEquatorColor = new Color(0.3f,0.3f,0.32f);
    var key = new GameObject("K").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.eulerAngles = new Vector3(30, 200, 0);
    var g = GameObject.CreatePrimitive(PrimitiveType.Plane); g.transform.localScale = Vector3.one * 4;
    var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 30; cam.backgroundColor = new Color(0.16f,0.17f,0.19f); cam.clearFlags = CameraClearFlags.SolidColor;
    var rt = new RenderTexture(900, 1000, 24) { antiAliasing = 4 }; var tex = new Texture2D(900, 1000, TextureFormat.RGB24, false);
    string outDir = "../../reports/U09/unity/cape_v3/"; string res = "";
    foreach (var v in new[] { "v2", "v3" }) {
      var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_{v}_Rig.prefab"));
      var an = go.GetComponent<Animator>(); an.Rebind(); an.Play("Boss_Idle", 0, 0.3f); an.Update(0);
      foreach (var (tag, pos, look) in new[] { ("front", new Vector3(0, 0.9f, 4.2f), new Vector3(0, 0.75f, 0)), ("front_low", new Vector3(0, 0.35f, 2.6f), new Vector3(0, 0.6f, 0)) }) {
        cam.transform.position = pos; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 1000), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(outDir + $"legs_{v}_{tag}.png", tex.EncodeToPNG()); res += $"{v}_{tag} ";
      }
      Object.DestroyImmediate(go);
    }
    return res;
  }
}

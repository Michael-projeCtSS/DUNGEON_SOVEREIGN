using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class U09MODref {
  public static string Run(string prefab, string name) {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.34f, 0.34f, 0.35f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
    var l = new GameObject("Key").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; l.transform.eulerAngles = new Vector3(32, -35, 0);
    var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
    var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 24; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var p = Vector3.up * 1.05f; var from = p + new Vector3(0.55f, 0.1f, 1.55f); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(p - from));
    var rt = new RenderTexture(1000, 1200, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1000, 1200, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1000, 1200), 0, 0); t.Apply();
    string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/review/modular")); Directory.CreateDirectory(dir);
    File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null;
    return dir;
  }
}

using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class U09Lineup { public static string Run(string names, string outPng) {
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
  RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.6f,0.62f,0.66f); RenderSettings.ambientEquatorColor = new Color(0.4f,0.4f,0.42f);
  var key = new GameObject("K").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.3f; key.transform.eulerAngles = new Vector3(30, 200, 0);
  var list = names.Split('|'); const int W = 420, H = 640; var canvas = new Texture2D(W * list.Length * 2, H, TextureFormat.RGB24, false);
  var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
  var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f,0.21f,0.23f);
  for (int i = 0; i < list.Length; i++) {
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/" + list[i] + ".prefab"));
    var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
    for (int v = 0; v < 2; v++) {
      var d = v == 0 ? new Vector3(0.3f, 0.1f, 1f) : new Vector3(1f, 0.1f, 0.1f);
      cam.transform.position = b.center + d.normalized * b.size.y * 2.1f; cam.transform.LookAt(b.center);
      cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
      canvas.SetPixels((i * 2 + v) * W, 0, W, H, tex.GetPixels()); }
    Object.DestroyImmediate(go); }
  canvas.Apply(); File.WriteAllBytes(outPng, canvas.EncodeToPNG()); return outPng; } }

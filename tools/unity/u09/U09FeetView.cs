using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class U09FeetView { public static string Run(string pf, string outPng) {
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
  RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.8f, 0.8f, 0.85f);
  var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pf));
  foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
  var cape = go.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.Contains("Cape")); cape.enabled = false;
  var w = go.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("PF_U09_DS_Greatsword")); w.gameObject.SetActive(false);
  var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 35; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.2f, 0.22f);
  const int W = 600, H = 500; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
  var canvas = new Texture2D(W * 4, H, TextureFormat.RGB24, false);
  for (int v = 0; v < 4; v++) {
    var dir = Quaternion.Euler(0, v * 90, 0) * Vector3.forward;
    cam.transform.position = new Vector3(0, 0.8f, 0) + dir * 2.6f; cam.transform.LookAt(new Vector3(0, 0.25f, 0));
    cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
    canvas.SetPixels(v * W, 0, W, H, tex.GetPixels()); }
  canvas.Apply(); File.WriteAllBytes(outPng, canvas.EncodeToPNG());
  // vertices below 0.45 m grouped by dominant bone
  var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.Contains("NoSword")); var m = smr.sharedMesh; var bw = m.boneWeights; var vs = m.vertices;
  var mtx = smr.transform.localToWorldMatrix;
  var low = Enumerable.Range(0, vs.Length).Where(i => mtx.MultiplyPoint3x4(vs[i]).y < 0.45f).GroupBy(i => smr.bones[bw[i].boneIndex0].name)
     .Select(g => $"{g.Key}:{g.Count()} x[{g.Min(i => mtx.MultiplyPoint3x4(vs[i]).x):0.00},{g.Max(i => mtx.MultiplyPoint3x4(vs[i]).x):0.00}] z[{g.Min(i => mtx.MultiplyPoint3x4(vs[i]).z):0.00},{g.Max(i => mtx.MultiplyPoint3x4(vs[i]).z):0.00}] y[{g.Min(i => mtx.MultiplyPoint3x4(vs[i]).y):0.00}]");
  var res = string.Join("\n", low.ToList()); Object.DestroyImmediate(go); return res; } }

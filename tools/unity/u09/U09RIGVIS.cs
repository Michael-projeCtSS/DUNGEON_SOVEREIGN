// U09 CP022 · BEFORE/AFTER stills of the rigid-region repair: same prefab twice (FBX source mesh vs repaired _EQR mesh),
// same pose (head yaw 40 / pitch 25 / neck 15, arms lowered 75 deg from the T-pose), same cameras.
using System.IO;
using System.Linq;
using DungeonSovereign.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class U09RIGVIS
{
  static Light Sun(string n, Vector3 e, float i) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }

  static void Pose(GameObject g, bool turn)
  {
    var an = g.GetComponentInChildren<Animator>(); an.enabled = false;
    Transform B(HumanBodyBones h) => an.GetBoneTransform(h);
    var fwd = g.transform.forward; var right = g.transform.right;
    foreach (var (arm, sgn) in new[] { (B(HumanBodyBones.LeftUpperArm), 1f), (B(HumanBodyBones.RightUpperArm), -1f) })
      if (arm) arm.rotation = Quaternion.AngleAxis(75 * sgn, fwd) * arm.rotation;
    if (turn)
    {
      var neck = B(HumanBodyBones.Neck); var head = B(HumanBodyBones.Head);
      if (neck) neck.rotation = Quaternion.AngleAxis(15, Vector3.up) * neck.rotation;
      head.rotation = Quaternion.AngleAxis(25, right) * Quaternion.AngleAxis(40, Vector3.up) * head.rotation;
    }
    foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
  }

  static void Shot(Camera cam, string path, Vector3 from, Vector3 at, int w, int h)
  {
    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
    var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
  }

  /// <summary>Writes <outDir>/<id>_{BEFORE,AFTER}_{head,headturn,shoulder}.png</summary>
  public static string Stills(string prefab, string outDir)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.36f, 0.37f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.22f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.08f);
    Sun("Key", new Vector3(30, -35, 0), 1.5f); Sun("Fill", new Vector3(20, 140, 0), 0.7f).shadows = LightShadows.None;
    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab); string id = asset.name.Replace("PF_U09_", "");
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.09f, 0.1f, 0.12f); cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.02f; cam.fieldOfView = 24;
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    Directory.CreateDirectory(outDir);
    foreach (var tag in new[] { "BEFORE", "AFTER" })
      foreach (var turn in new[] { false, true })
      {
        var g = (GameObject)Object.Instantiate(asset); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First();
        if (tag == "BEFORE" && smr.sharedMesh.name.EndsWith("_EQR"))
        {
          var fbx = Directory.GetFiles(Path.GetDirectoryName(AssetDatabase.GetAssetPath(smr.sharedMesh)), "*.fbx").First().Replace('\\', '/');
          smr.sharedMesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().First(m => m.vertexCount == smr.sharedMesh.vertexCount);
        }
        var an = g.GetComponentInChildren<Animator>();
        var head = an.GetBoneTransform(HumanBodyBones.Head); var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var bw = RigidRegionRepair.BakeWorld(smr); float H = bw.Max(p => p.y) - bw.Min(p => p.y);
        Pose(g, turn);
        var hc = head.position + Vector3.up * 0.06f * H; var fwd = g.transform.forward;
        string b = Path.Combine(outDir, $"{id}_{tag}");
        if (turn) Shot(cam, b + "_headturn.png", hc + (fwd * 1.0f + Vector3.right * 0.55f + Vector3.up * 0.1f).normalized * 0.75f * H / 1.8f * 1.6f, hc, 900, 900);
        else
        {
          Shot(cam, b + "_head.png", hc + (fwd + Vector3.right * 0.6f).normalized * 0.75f * H / 1.8f * 1.6f, hc, 900, 900);
          var sc = la.position; // character's left shoulder, seen from its front-left
          Shot(cam, b + "_shoulder.png", sc + (fwd * 0.8f - Vector3.right * 0.9f + Vector3.up * 0.3f).normalized * 0.95f * H / 1.8f * 1.6f, sc + Vector3.down * 0.05f * H, 900, 900);
        }
        Object.DestroyImmediate(g);
      }
    return outDir;
  }
}

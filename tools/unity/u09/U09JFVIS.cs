// U09 CP023 · head-joint fix stills (dwarf, ice construct, two-headed ogre). The camera is anchored to the top of the rest mesh and the
// head column, not to the head joint (the joint is what the fix moves), so BEFORE and AFTER use an identical frame, pose and light.
using System.IO;
using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class U09JFVIS
{
  static Light Sun(string n, Vector3 e, float i) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }
  static void Shot(Camera cam, string path, Vector3 from, Vector3 at, int w, int h)
  {
    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
    var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
  }

  /// <summary>Writes <outDir>/<id>_<tag>_{rest,turnA,turnB}.png. turnA: neck 15, yaw 40, pitch 25 down; turnB: neck -10, yaw -30, pitch 20 up.</summary>
  public static string Stills(string prefab, string outDir, string tag)
  {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.36f, 0.37f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.22f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.08f);
    Sun("Key", new Vector3(30, -35, 0), 1.5f); Sun("Fill", new Vector3(20, 140, 0), 0.7f).shadows = LightShadows.None;
    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab); string id = asset.name.Replace("PF_U09_", "");
    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.09f, 0.1f, 0.12f); cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.02f; cam.fieldOfView = 24;
    cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    Directory.CreateDirectory(outDir);
    foreach (var pose in new[] { "rest", "turnA", "turnB" })
    {
      var g = (GameObject)Object.Instantiate(asset); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First();
      var an = g.GetComponentInChildren<Animator>(); an.enabled = false;
      var head = an.GetBoneTransform(HumanBodyBones.Head); var neck = an.GetBoneTransform(HumanBodyBones.Neck);
      var bw = RigidRegionRepair.BakeWorld(smr); float top = bw.Max(p => p.y), H = top - bw.Min(p => p.y);
      bool big = id.Contains("CONSTRUCT"); var hc = new Vector3(0, top - (big ? 0.24f : 0.11f) * H, 0);
      var mh = g.GetComponentInChildren<MultiHeadRig>(); if (mh) { mh.desyncYaw = mh.desyncPitch = 0; mh.Bind(); }
      var fwd = g.transform.forward; var right = g.transform.right;
      foreach (var (arm, sgn) in new[] { (an.GetBoneTransform(HumanBodyBones.LeftUpperArm), 1f), (an.GetBoneTransform(HumanBodyBones.RightUpperArm), -1f) })
        if (arm) arm.rotation = Quaternion.AngleAxis(75 * sgn, fwd) * arm.rotation;
      if (pose != "rest")
      {
        bool a = pose == "turnA";
        if (neck) neck.rotation = Quaternion.AngleAxis(a ? 15 : -10, Vector3.up) * neck.rotation;
        head.rotation = Quaternion.AngleAxis(a ? 25 : -20, right) * Quaternion.AngleAxis(a ? 40 : -30, Vector3.up) * head.rotation;
      }
      if (mh) mh.Apply(0);
      foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
      float d = 0.95f * H / 1.8f * 1.6f * (big ? 1.5f : Mathf.Max(1f, H / 2.4f));
      Shot(cam, Path.Combine(outDir, $"{id}_{tag}_{pose}.png"), hc + (fwd * 1.0f + Vector3.right * 0.55f + Vector3.up * 0.1f).normalized * d, hc, 900, 900);
      Object.DestroyImmediate(g);
    }
    return outDir;
  }
}

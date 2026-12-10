// U09 CP022 · Play Mode BEFORE/AFTER video: same characters, same animation timeline.
// BEFORE = pre-CP022 state (orc test controller, FBX source mesh, old root scale, no HeadPosture);
// AFTER  = AC_U09_Hero_Shared + HeadPosture + rigid-region repaired mesh + corrected height.
// Stage(specs) in edit mode -> editor.playmode start -> Record(outDir,w,h) -> poll Status().
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class U09CP22VID
{
  const string Orc = "Assets/DungeonSovereign/Animation/AC_DS_Humanoid_Test.controller";
  public const float Total = 16f;
  public static readonly (float t, string what)[] Chapters = {
    (0f, "Idle — BEFORE (góra) kontroler orka, stara skala i wagi · AFTER (dół) AC_U09_Hero_Shared + HeadPosture + naprawa wag"),
    (4f, "Attack"), (6.5f, "Cast"), (9f, "Hit"), (10.5f, "Walk"), (14f, "Idle") };

  static Light Sun(string n, Vector3 e, float i) { var l = new GameObject(n).AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.transform.eulerAngles = e; l.shadows = LightShadows.Soft; return l; }

  /// <summary>specs: "prefabPath|oldRootScale;..." (max 4)</summary>
  public static string Stage(string specs)
  {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.36f, 0.37f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.22f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.08f);
    Sun("Key", new Vector3(32, -30, 0), 1.5f); Sun("Fill", new Vector3(20, 150, 0), 0.7f).shadows = LightShadows.None;
    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 10;
    var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
    var orc = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Orc);
    int k = 0;
    foreach (var s in specs.Split(';').Where(x => x.Length > 0))
    {
      var p = s.Split('|'); var a = AssetDatabase.LoadAssetAtPath<GameObject>(p[0]); float oldScale = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
      foreach (var before in new[] { true, false })
      {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a);
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = $"V{k}_{(before ? "BEFORE" : "AFTER")}";
        g.transform.position = new Vector3((before ? 0 : 1) * 30f + k * 6f, 0, 0);
        if (before)
        {
          g.GetComponent<Animator>().runtimeAnimatorController = orc;
          var hp = g.GetComponent<HeadPosture>(); if (hp) Object.DestroyImmediate(hp);
          var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
          if (smr.sharedMesh.name.Contains("_EQR"))
          {
            var fbx = Directory.GetFiles(Path.GetDirectoryName(AssetDatabase.GetAssetPath(smr.sharedMesh)), "*.fbx").First().Replace('\\', '/');
            smr.sharedMesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().First(m => m.vertexCount == smr.sharedMesh.vertexCount);
          }
          g.transform.localScale = Vector3.one * oldScale;
        }
      }
      k++;
    }
    Directory.CreateDirectory("Assets/DungeonSovereign/Scenes/Characters");
    EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Characters/U09_RigRepairGate.unity");
    return $"staged {k} pairs";
  }

  public static string Record(string outDir, int w, int h)
  {
    if (!Application.isPlaying) return "not in Play Mode";
    var subs = new List<(GameObject g, int col, bool before)>();
    for (int k = 0; k < 4; k++)
      foreach (var b in new[] { true, false }) { var g = GameObject.Find($"V{k}_{(b ? "BEFORE" : "AFTER")}"); if (g) subs.Add((g, k, b)); }
    int cols = subs.Max(s => s.col) + 1;
    var cams = new List<(Camera c, GameObject g)>();
    foreach (var (g, col, b) in subs)
    {
      var c = new GameObject("Cam_" + g.name).AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 26; c.nearClipPlane = 0.03f;
      c.rect = new Rect(col / (float)cols, b ? 0.5f : 0f, 1f / cols, 0.5f);
      c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
      c.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
      cams.Add((c, g));
    }
    var ans = subs.Select(s => s.g.GetComponent<Animator>()).ToArray();
    foreach (var a in ans) a.Play("Locomotion", 0, 0f);
    if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
    const int fps = 30; int frames = Mathf.RoundToInt(Total * fps);
    File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"), Chapters.Select(c => $"{c.t:0.00} {c.what}"));
    float spd = 0;
    FrameRecorder.Begin(cams.Select(c => c.c).ToArray(), outDir, frames, fps, w, h, i =>
    {
      float t = i / (float)fps;
      if (i == Mathf.RoundToInt(4f * fps)) foreach (var a in ans) a.CrossFade("Attack", 0.2f, 0, 0f);
      if (i == Mathf.RoundToInt(6.5f * fps)) foreach (var a in ans) a.CrossFade("Cast", 0.2f, 0, 0f);
      if (i == Mathf.RoundToInt(9f * fps)) foreach (var a in ans) a.CrossFade("Hit", 0.15f, 0, 0f);
      if (i == Mathf.RoundToInt(10.4f * fps)) foreach (var a in ans) a.CrossFade("Locomotion", 0.25f, 0, 0f);
      spd = Mathf.MoveTowards(spd, t >= 10.5f && t < 14f ? 1.4f : 0f, 6f / fps);
      foreach (var a in ans) a.SetFloat("Speed", spd);
      foreach (var (c, g) in cams)
      {
        var an = g.GetComponent<Animator>(); var hd = an.GetBoneTransform(HumanBodyBones.Head);
        var root = g.transform.position; float hh = hd.position.y - root.y;
        var at = new Vector3(root.x, root.y + hh * 0.80f, root.z); // waist-up framing: head and pauldrons
        var from = at + g.transform.rotation * new Vector3(0.6f, 0.12f, 2.1f) * (hh / 1.55f);
        c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
      }
    });
    return $"recording {frames} frames -> {outDir}";
  }

  public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

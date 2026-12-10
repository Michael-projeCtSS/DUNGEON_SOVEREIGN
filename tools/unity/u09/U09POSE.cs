// U09 CP022 · pose audit: torso / neck / head pitch of humanoid prefabs under several controllers (game path:
// Animator + controller, Rebind, Play(state,0,t), Update(0)). Angles in degrees, + = forward (toward the face).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09POSE
{
  public const string A = "Assets/DungeonSovereign/";
  public static readonly (string name, string path, (string st, float speed)[] states)[] Ctrls = {
    ("ORC_SHARED", A + "Animation/AC_DS_Humanoid_Test.controller", new[] { ("Locomotion", 0f), ("Locomotion", 1.5f), ("Attack", 0f), ("Cast", 0f), ("Hit", 0f) }),
    ("U03F_HUMAN", A + "Animation/U03F/AC_U03F_HumanMale.controller", new[] { ("Locomotion", 0f), ("Locomotion", 1.5f), ("Attack", 0f), ("Cast", 0f), ("Hit", 0f) }),
    ("QUATERNIUS", A + "Data/Animation/AC_Library.controller", new[] { ("Idle", 0f), ("Walk", 0f), ("Attack", 0f), ("CastOffense", 0f), ("Hit", 0f) }),
    ("HERO_SHARED", A + "Animation/U09/AC_U09_Hero_Shared.controller", new[] { ("Locomotion", 0f), ("Locomotion", 1.5f), ("Attack", 0f), ("Cast", 0f), ("Hit", 0f) }),
    ("MIXAMO_DSM", A + "Animation/U09/AC_U09_DSM.controller", new[] { ("Locomotion", 0f), ("Locomotion", 1.5f), ("Attack", 0f), ("Cast", 0f), ("Hit", 0f) }),
  };

  static string F(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
  public class Row { public string id, ctrl, state; public float torso, neck, head, gaze; }

  static float Pitch(Vector3 v, Transform root)
  { // angle of v from root.up toward root.forward, in the sagittal plane
    float f = Vector3.Dot(v, root.forward), u = Vector3.Dot(v, root.up);
    return Mathf.Atan2(f, u) * Mathf.Rad2Deg;
  }

  static Row Measure(Animator an, Quaternion headBindInv, string id, string ctrl, string state)
  {
    var t = an.transform;
    Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
    var hips = B(HumanBodyBones.Hips); var neck = B(HumanBodyBones.Neck) ?? B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest); var head = B(HumanBodyBones.Head);
    var fwdHead = head.rotation * (headBindInv * t.forward);
    float gaze = -Mathf.Asin(Mathf.Clamp(Vector3.Dot(fwdHead.normalized, t.up), -1, 1)) * Mathf.Rad2Deg; // + = looking down
    float neckP = Pitch(head.position - neck.position, t);
    float torso = Pitch(neck.position - hips.position, t);
    return new Row { id = id, ctrl = ctrl, state = state, torso = torso, neck = neckP, head = gaze - 0f, gaze = gaze };
  }

  public static string Run(string prefabsCsv, string outJson) => RunX(prefabsCsv, outJson, false, "");
  public static string RunX(string prefabsCsv, string outJson, bool lookAt, string only)
  {
    if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var rows = new List<Row>();
    foreach (var p in prefabsCsv.Split(';').Where(s => s.Length > 0))
    {
      var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
      if (!asset) { rows.Add(new Row { id = Path.GetFileNameWithoutExtension(p), ctrl = "MISSING" }); continue; }
      var go = (GameObject)Object.Instantiate(asset); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      var an = go.GetComponentInChildren<Animator>();
      string id = asset.name;
      if (!an || !an.avatar || !an.avatar.isHuman) { rows.Add(new Row { id = id, ctrl = "NOT_HUMANOID" }); Object.DestroyImmediate(go); continue; }
      var orig = an.runtimeAnimatorController;
      var head = an.GetBoneTransform(HumanBodyBones.Head);
      // bind pose: animator off, prefab transforms
      an.enabled = false;
      var headBindInv = Quaternion.Inverse(head.rotation);
      rows.Add(Measure(an, headBindInv, id, "BIND", "bind"));
      an.enabled = true; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = false;
      DungeonSovereign.Characters.HeadPosture look = null;
      if (lookAt) { look = an.gameObject.AddComponent<DungeonSovereign.Characters.HeadPosture>(); look.Bind(); }
      foreach (var c in Ctrls)
      {
        if (only.Length > 0 && !only.Split(',').Contains(c.name)) continue;
        var rc = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(c.path);
        if (!rc) continue;
        an.runtimeAnimatorController = rc;
        foreach (var (st, sp) in c.states)
        {
          var acc = new List<Row>();
          foreach (var k in new[] { 0.2f, 0.45f, 0.7f })
          {
            an.Rebind(); an.SetFloat("Speed", sp); an.Play(st, 0, k); an.Update(0f); if (look) look.Apply();
            acc.Add(Measure(an, headBindInv, id, c.name + (look ? "+POSTURE" : ""), st + (sp > 0 ? "_walk" : "")));
          }
          rows.Add(new Row { id = id, ctrl = acc[0].ctrl, state = acc[0].state, torso = acc.Average(r => r.torso), neck = acc.Average(r => r.neck), head = acc.Max(r => r.gaze), gaze = acc.Average(r => r.gaze) });
        }
      }
      an.runtimeAnimatorController = orig;
      Object.DestroyImmediate(go);
    }
    var sb = new StringBuilder("[\n");
    sb.Append(string.Join(",\n", rows.Select(r => $"{{\"id\":\"{r.id}\",\"ctrl\":\"{r.ctrl}\",\"state\":\"{r.state}\",\"torso\":{F(r.torso)},\"neck\":{F(r.neck)},\"gaze\":{F(r.gaze)},\"gaze_max\":{F(r.head)}}}")));
    sb.Append("\n]\n");
    File.WriteAllText(outJson, sb.ToString());
    return $"rows={rows.Count} -> {outJson}";
  }
}

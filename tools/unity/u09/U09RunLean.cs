using System.Linq; using System.Text; using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement; using UnityEngine;
/// Torso lean of run candidates retargeted on DS v4 (game path: Animator + controller), mirrored like the DS set.
public static class U09RunLean {
  const string L = "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/";
  static readonly string[] C = { "Great Sword Pack/great sword run (2).fbx", "Great Sword Pack/great sword walk.fbx", "Pro Sword and Shield Pack/sword and shield run.fbx",
    "Male Locomotion Pack/standard run.fbx", "Pro Magic Pack/Standing Run Forward.fbx", "Magic Locomotion Pack/standing run forward.fbx" };
  public static string Go() {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v4_Anim.prefab"));
    var an = go.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = false; foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false; var sb = new StringBuilder();
    string tmp = "Assets/DungeonSovereign/Animation/U09/_tmp_runlean.controller";
    foreach (var f in C) {
      var p = L + f; var clip = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__"));
      if (!clip) { sb.AppendLine($"{f}: missing"); continue; }
      var ac = AnimatorController.CreateAnimatorControllerAtPath(tmp); var st = ac.layers[0].stateMachine.AddState("S"); st.motion = clip; st.mirror = true;
      AssetDatabase.SaveAssets(); an.runtimeAnimatorController = ac; an.Rebind(); an.Update(0f);
      var hips = an.GetBoneTransform(HumanBodyBones.Hips); var head = an.GetBoneTransform(HumanBodyBones.Head); var chest = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
      float lean = 0, leanMax = 0, bob = 0; float minY = 9, maxY = -9;
      for (int k = 0; k < 16; k++) { an.Rebind(); an.Play("S", 0, k / 16f); an.Update(0f);
        var v = go.transform.InverseTransformVector(head.position - hips.position); float a = Mathf.Atan2(v.z, v.y) * Mathf.Rad2Deg; lean += a / 16; leanMax = Mathf.Max(leanMax, a);
        float y = hips.position.y; minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
      float v_ = new Vector2(clip.averageSpeed.x, clip.averageSpeed.z).magnitude * an.humanScale;
      sb.AppendLine($"{f}: speed {v_:0.00} m/s, torso lean mean {lean:0.0} max {leanMax:0.0} deg, hips bob {(maxY - minY):0.00} m");
      AssetDatabase.DeleteAsset(tmp);
    }
    Object.DestroyImmediate(go); return sb.ToString();
  } }

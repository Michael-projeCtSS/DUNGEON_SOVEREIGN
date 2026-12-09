using System.Linq; using UnityEditor; using UnityEngine; using UnityEditor.SceneManagement;
public static class U09DSDbg {
  public static string Motion() {
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    string s = "";
    foreach (var p in new[] { "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v1_Rig.prefab", "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U08_HeroTank_v1_Rig.prefab" }) {
      var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
      if (go == null) { s += p + " missing; "; continue; }
      var an = go.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
      var leg = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var arm = an.GetBoneTransform(HumanBodyBones.RightLowerArm); var hand = an.GetBoneTransform(HumanBodyBones.RightHand);
      s += go.name + " human=" + an.isHuman + ": ";
      foreach (var (st, sp) in new[] { ("Locomotion", 1.5f), ("Attack", 0f) }) {
        s += st + "[";
        for (int k = 0; k < 4; k++) { an.Rebind(); an.SetFloat("Speed", sp); an.Play(st, 0, k / 4f); an.Update(0f); s += (leg ? leg.position.ToString("F2") : "-") + "/" + (hand ? hand.position.ToString("F2") : "-") + " "; }
        s += "] ";
      }
      Object.DestroyImmediate(go); s += " || ";
    }
    return s;
  }
}

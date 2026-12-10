// U09 CP022 · shared hero controller. AC_DS_Humanoid_Test plays the legacy SK_OrcMale clips (hunched orc idle: head ~39° down on
// every retargeted body, 47-52° in Attack/Cast). AC_U09_Hero_Shared keeps the same states, parameters, transitions and blend
// thresholds (game code unchanged) but plays upright Quaternius UAL clips (CC0, local animation library).
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class U09HERO
{
  const string Src = "Assets/DungeonSovereign/Animation/AC_DS_Humanoid_Test.controller";
  public const string Dst = "Assets/DungeonSovereign/Animation/U09/AC_U09_Hero_Shared.controller";
  const string UAL1 = "Assets/DungeonSovereign/Art/Animation/Library/Quaternius/UAL1_Standard.fbx";
  const string UAL2 = "Assets/DungeonSovereign/Art/Animation/Library/Quaternius/UAL2_Standard.fbx";

  const string ClipDir = "Assets/DungeonSovereign/Animation/U09/HeroShared/";

  /// <summary>Own copy of a UAL clip (CC0) with the root baked into the pose and oriented by the body: the UAL clips carry a
  /// root rotated ~180 deg (body turned away from the Animator forward), which in-place game characters must not inherit.</summary>
  static AnimationClip Clip(string fbx, string name)
  {
    var src = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().First(c => c.name == "Armature|" + name);
    System.IO.Directory.CreateDirectory(ClipDir);
    string path = ClipDir + "UAL_" + name + ".anim";
    var copy = Object.Instantiate(src); copy.name = "UAL_" + name;
    var st = AnimationUtility.GetAnimationClipSettings(src);
    st.loopBlendOrientation = true; st.keepOriginalOrientation = false; st.orientationOffsetY = 0;
    st.loopBlendPositionY = true; st.keepOriginalPositionY = false; st.heightFromFeet = true;
    st.loopBlendPositionXZ = true; st.keepOriginalPositionXZ = false;
    st.loopTime = name.EndsWith("_Loop");
    AnimationUtility.SetAnimationClipSettings(copy, st);
    var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    if (existing) { EditorUtility.CopySerialized(copy, existing); Object.DestroyImmediate(copy); return existing; }
    AssetDatabase.CreateAsset(copy, path); return copy;
  }

  static string Key(string clip) => clip switch { "UAL_Idle_Loop" or "Armature|Idle_Loop" => "Idle", "UAL_Walk_Loop" or "Armature|Walk_Loop" => "Walk", "UAL_Jog_Fwd_Loop" or "Armature|Jog_Fwd_Loop" => "Run", _ => clip };

  public static string Build()
  {
    if (AssetDatabase.LoadAssetAtPath<Object>(Dst) == null && !AssetDatabase.CopyAsset(Src, Dst)) return "copy failed";
    var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(Dst);
    var map = new System.Collections.Generic.Dictionary<string, AnimationClip> {
      ["Idle"] = Clip(UAL1, "Idle_Loop"), ["Walk"] = Clip(UAL1, "Walk_Loop"), ["Run"] = Clip(UAL1, "Jog_Fwd_Loop"),
      ["Attack"] = Clip(UAL2, "Sword_Regular_A"), ["Cast"] = Clip(UAL1, "Spell_Simple_Shoot"),
      ["Hit"] = Clip(UAL1, "Hit_Chest"), ["Death"] = Clip(UAL1, "Death01"),
    };
    var log = new System.Text.StringBuilder();
    foreach (var cs in c.layers[0].stateMachine.states)
    {
      var st = cs.state;
      if (st.motion is BlendTree bt)
      {
        var ch = bt.children;
        for (int i = 0; i < ch.Length; i++) if (ch[i].motion && map.TryGetValue(Key(ch[i].motion.name), out var m)) ch[i].motion = m;
        bt.children = ch; EditorUtility.SetDirty(bt);
        log.Append($"{st.name}=[{string.Join(",", ch.Select(x => x.motion.name + "@" + x.threshold))}] ");
      }
      else if (map.TryGetValue(st.name, out var m)) { st.motion = m; st.writeDefaultValues = true; log.Append($"{st.name}={m.name} "); }
    }
    EditorUtility.SetDirty(c); AssetDatabase.SaveAssets();
    return log.ToString();
  }

  /// <summary>Points the Animator of each prefab (';'-separated paths) at the shared hero controller.</summary>
  public static string Assign(string prefabs) => AssignWith(prefabs, Dst);
  /// <summary>Adds HeadPosture and, when ctrl is not empty, sets the controller.</summary>
  public static string AssignWith(string prefabs, string ctrl)
  {
    var rc = ctrl.Length > 0 ? AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrl) : null;
    int n = 0;
    foreach (var p in prefabs.Split(';').Where(s => s.Length > 0))
    {
      var root = PrefabUtility.LoadPrefabContents(p);
      try
      {
        var an = root.GetComponentInChildren<Animator>();
        if (!an) continue;
        if (rc) an.runtimeAnimatorController = rc;
        if (an.isHuman && !an.GetComponent<DungeonSovereign.Characters.HeadPosture>()) an.gameObject.AddComponent<DungeonSovereign.Characters.HeadPosture>();
        PrefabUtility.SaveAsPrefabAsset(root, p); n++;
      }
      finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    return $"assigned {n}";
  }
}

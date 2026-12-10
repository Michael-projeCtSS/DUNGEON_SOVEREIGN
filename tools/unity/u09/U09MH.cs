// U09 CP023 · add MultiHeadRig to the two-headed ogre prefab (rig re-exported with HeadL_twin / HeadR_twin by tools/blender/u09_rig_head_fix.py)
using System.Linq;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEngine;
public static class U09MH
{
  public static string Add(string prefab)
  {
    var root = PrefabUtility.LoadPrefabContents(prefab);
    try
    {
      var mh = root.GetComponent<MultiHeadRig>() ?? root.AddComponent<MultiHeadRig>();
      var an = root.GetComponent<Animator>(); mh.mainHead = an.GetBoneTransform(HumanBodyBones.Head);
      mh.heads = mh.mainHead.Cast<Transform>().Where(t => t.name.EndsWith("_twin")).ToArray();
      PrefabUtility.SaveAsPrefabAsset(root, prefab);
      return $"{prefab}: main={mh.mainHead.name} heads=[{string.Join(",", mh.heads.Select(h => h.name + h.localPosition.ToString("F3")))}]";
    }
    finally { PrefabUtility.UnloadPrefabContents(root); }
  }
}

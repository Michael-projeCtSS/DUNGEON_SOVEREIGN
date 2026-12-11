using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// CP026 (GD CP025 §4): the shared hero controller used UAL_Jog_Fwd_Loop, rated WARN by the clip audit (feet 5-6 cm
// under the floor). Replace it with the PASS source clip Jog_Fwd_Loop (Quaternius UAL) in every blend tree.
public static class U09JogSwap
{
    public static string Run(bool apply)
    {
        const string path = "Assets/DungeonSovereign/Animation/U09/AC_U09_Hero_Shared.controller";
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        var candidates = new[] { "Assets/DungeonSovereign/Art/Animation/Library/Quaternius/UAL1_Standard.fbx" }
            .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c => c.name == "Jog_Fwd_Loop" || c.name == "Armature|Jog_Fwd_Loop").Select(c => (p, c))).ToList();
        var s = $"candidates: {string.Join(", ", candidates.Select(x => x.p))}\n";
        if (candidates.Count == 0) return s + "no PASS clip";
        var pass = candidates[0].c;
        int swapped = 0;
        foreach (var layer in ac.layers)
            foreach (var st in layer.stateMachine.states)
            {
                s += $"state {st.state.name}: {st.state.motion?.name}\n";
                if (st.state.motion is BlendTree bt)
                {
                    var kids = bt.children;
                    for (int i = 0; i < kids.Length; i++)
                    {
                        s += $"  child {kids[i].motion?.name} th {kids[i].threshold}\n";
                        if (kids[i].motion && kids[i].motion.name == "UAL_Jog_Fwd_Loop") { kids[i].motion = pass; swapped++; }
                    }
                    if (apply) { bt.children = kids; EditorUtility.SetDirty(bt); }
                }
                else if (st.state.motion && st.state.motion.name == "UAL_Jog_Fwd_Loop") { if (apply) st.state.motion = pass; swapped++; }
            }
        if (apply) { EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets(); }
        return s + $"swapped {swapped} (apply {apply}) with {AssetDatabase.GetAssetPath(pass)}";
    }
}

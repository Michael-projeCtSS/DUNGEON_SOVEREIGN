using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// CP026: after the shared controller's jog clip changed (U09JogSwap), override controllers that replaced the old
// UAL_Jog_Fwd_Loop keep an orphan entry. Find it in the serialized overrides and move it onto the new base clip.
public static class U09AocJogFix
{
    public static string Run(bool apply)
    {
        var s = "";
        var jog = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/DungeonSovereign/Animation/U09/HeroShared/UAL_Jog_Fwd_Loop.anim");
        foreach (var g in AssetDatabase.FindAssets("t:AnimatorOverrideController", new[] { "Assets/DungeonSovereign" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (aoc.runtimeAnimatorController == null || !AssetDatabase.GetAssetPath(aoc.runtimeAnimatorController).EndsWith("AC_U09_Hero_Shared.controller")) continue;
            var so = new SerializedObject(aoc); var arr = so.FindProperty("m_Clips");
            AnimationClip oldOverride = null; int oldIdx = -1;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("m_OriginalClip").objectReferenceValue == jog) { oldOverride = e.FindPropertyRelative("m_OverrideClip").objectReferenceValue as AnimationClip; oldIdx = i; }
            }
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); aoc.GetOverrides(pairs);
            var newKey = pairs.FirstOrDefault(p => p.Key.name.Contains("Jog_Fwd_Loop"));
            s += $"{path}: old override {(oldOverride ? oldOverride.name : "none")}, new key {newKey.Key?.name} -> {(newKey.Value ? newKey.Value.name : "none")}\n";
            if (apply && oldOverride && newKey.Key && newKey.Value == null)
            {
                for (int i = 0; i < pairs.Count; i++) if (pairs[i].Key == newKey.Key) pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(newKey.Key, oldOverride);
                aoc.ApplyOverrides(pairs);
                so = new SerializedObject(aoc); arr = so.FindProperty("m_Clips");
                for (int i = arr.arraySize - 1; i >= 0; i--)
                    if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("m_OriginalClip").objectReferenceValue == jog) arr.DeleteArrayElementAtIndex(i);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(aoc); s += "  moved\n";
            }
        }
        if (apply) AssetDatabase.SaveAssets();
        return s;
    }
}

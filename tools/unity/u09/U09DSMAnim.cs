using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// U09 · DSM ANIMATION QUALITY GATE fixes (GD CP19 critical). The DSM gets its own controller AC_U09_DSM (copy of
/// AC_U09_DS_V2, which DS V4 / DSN keep): rejected clips are replaced or retired there, never in the shared one.
///  - locomotion: no sprint (magic-pack run: light, sword flails one-handed) -> heavy stride = great sword walk x1.6
///  - Boss_DrawSword: DSM has no scabbard (the draw clip spins the blade out of nowhere) -> retired, plays the guard idle
///  - Speech / Command / Summon: the weapon no longer teleports to the Rest anchor; it is planted in front of the king
///    and the main hand rests on the grip (PlantedOneHand, animated plant/lift through plantBlendSpeed)
///  - Boss_Block: chosen from the gate candidates (Gate_* temporary states)
///  - throne sit / stand: Meshy library transitions on the DSM rig (ImportMeshy) instead of the static Mixamo clip
public static class U09DSMAnim
{
    const string Src = "Assets/DungeonSovereign/Animation/U09/AC_U09_DS_V2.controller";
    public const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DSM.controller";
    const string Aoc = "Assets/DungeonSovereign/Animation/U09/AOC_U09_DSM.overrideController";
    const string GS = "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/Great Sword Pack/";
    const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    static readonly string[] Prefabs = { "PF_U09_DSM_Full", "PF_U09_DSM_ArmedBase", "PF_U09_DSM_Armed" };
    static AnimationClip Clip(string fbx) => AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
    static AnimatorState State(AnimatorController ac, string n) => ac.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == n);

    public static string Build()
    {
        var log = new List<string>();
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl) == null) { AssetDatabase.CopyAsset(Src, Ctrl); log.Add("copied controller"); }
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl);
        var walk = Clip(GS + "great sword walk.fbx");
        // ---- locomotion: heavy stride instead of the sprint
        foreach (var n in new[] { "Boss_Locomotion", "Locomotion" })
        {
            var st = State(ac, n); if (st == null || !(st.motion is BlendTree bt)) continue;
            var ch = bt.children;
            for (int i = 0; i < ch.Length; i++)
                if (ch[i].motion != null && ch[i].motion.name.Contains("Run")) { ch[i].motion = walk; ch[i].timeScale = 1.6f; ch[i].threshold = 1.64f * 1.6f; ch[i].mirror = true; log.Add($"{n}: run -> walk x1.6"); }
            bt.children = ch; EditorUtility.SetDirty(bt);
        }
        // ---- draw: retired (no scabbard)
        var draw = State(ac, "Boss_DrawSword"); if (draw != null) { draw.motion = Clip(GS + "great sword idle (2).fbx"); draw.mirror = true; log.Add("DrawSword retired -> guard idle"); }
        // ---- gate candidates for the block (temporary)
        foreach (var (n, f) in new[] { ("Gate_Block1", "great sword blocking.fbx"), ("Gate_Block3", "great sword blocking (3).fbx") })
        {
            var st = State(ac, n) ?? ac.layers[0].stateMachine.AddState(n);
            st.motion = Clip(GS + f); st.mirror = true;
        }
        EditorUtility.SetDirty(ac);
        // ---- throne override controller on the DSM controller
        var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Aoc);
        if (aoc != null && aoc.runtimeAnimatorController != ac)
        {
            var ov = new List<KeyValuePair<AnimationClip, AnimationClip>>(); aoc.GetOverrides(ov);
            var keep = ov.Where(k => k.Value != null).ToDictionary(k => k.Key.name, k => k.Value);
            aoc.runtimeAnimatorController = ac;
            ov.Clear(); aoc.GetOverrides(ov);
            for (int i = 0; i < ov.Count; i++) if (keep.TryGetValue(ov[i].Key.name, out var v)) ov[i] = new KeyValuePair<AnimationClip, AnimationClip>(ov[i].Key, v);
            aoc.ApplyOverrides(ov); EditorUtility.SetDirty(aoc); log.Add($"AOC base -> AC_U09_DSM (kept {keep.Count} overrides)");
        }
        // ---- prefabs: controller + grip table
        foreach (var p in Prefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(Pf + p + ".prefab");
            var an = root.GetComponent<Animator>(); if (an) an.runtimeAnimatorController = ac;
            var wg = root.GetComponent<WeaponGrip>(); bool hasWg = wg != null;
            if (wg)
            {
                wg.plantBlendSpeed = 2.4f;
                var list = wg.states.Where(s => !s.state.StartsWith("Gate_")).ToList();
                for (int i = 0; i < list.Count; i++)
                    if (list[i].state == "Speech" || list[i].state == "Boss_Command")
                        list[i] = new WeaponGrip.StateGrip { state = list[i].state, mode = WeaponGripMode.PlantedOneHand };
                list.Add(new WeaponGrip.StateGrip { state = "Gate_Block1", mode = WeaponGripMode.TwoHand });
                list.Add(new WeaponGrip.StateGrip { state = "Gate_Block3", mode = WeaponGripMode.TwoHand });
                wg.states = list;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Pf + p + ".prefab"); PrefabUtility.UnloadPrefabContents(root);
            log.Add($"{p}: ctrl AC_U09_DSM, grip {(hasWg ? "updated" : "none")}");
        }
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    const string MeshyDir = "Assets/DungeonSovereign/Art/Animation/Library/Meshy/DSM/";
    /// Meshy animation library clips generated on the DSM rig (task 01a25d70, actions 53 / 57 / 33), stripped to the
    /// armature (tools/blender/u09_anim_strip.py). Same skeleton and rest pose as the DSM -> avatar copied from it.
    public static string ImportMeshy()
    {
        var log = new List<string>();
        AssetDatabase.Refresh();
        var dsmAvatar = AssetDatabase.LoadAllAssetsAtPath("Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereignM/SK_DSM_Full_Rig.fbx").OfType<Avatar>().First();
        foreach (var (f, loop) in new[] { ("DSM_SitToStand_M_a53", false), ("DSM_StandToSit_M_a57", false), ("DSM_ChairSitIdle_M_a33", true) })
        {
            string path = MeshyDir + f + ".fbx";
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = dsmAvatar;
            mi.importAnimation = true; mi.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = mi.defaultClipAnimations;
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].name = f; clips[i].loopTime = loop; clips[i].loopPose = loop;
                clips[i].lockRootRotation = true; clips[i].lockRootHeightY = true; clips[i].lockRootPositionXZ = true;   // bake into pose
                clips[i].keepOriginalOrientation = true; clips[i].keepOriginalPositionY = true; clips[i].keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips; mi.SaveAndReimport();
            var c = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(x => !x.name.StartsWith("__preview__"));
            log.Add($"{f}: {c.length:0.00}s human={c.humanMotion}");
        }
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl);
        AnimationClip M(string f) => AssetDatabase.LoadAllAssetsAtPath(MeshyDir + f + ".fbx").OfType<AnimationClip>().First(x => !x.name.StartsWith("__preview__"));
        foreach (var (n, f) in new[] { ("Gate_SitToStand", "DSM_SitToStand_M_a53"), ("Gate_StandToSit", "DSM_StandToSit_M_a57"), ("Gate_ChairSit", "DSM_ChairSitIdle_M_a33") })
        {
            var st = State(ac, n) ?? ac.layers[0].stateMachine.AddState(n); st.motion = M(f); st.mirror = false;
        }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        foreach (var p in new[] { "PF_U09_DSM_ArmedBase", "PF_U09_DSM_Armed" })
        {
            var root = PrefabUtility.LoadPrefabContents(Pf + p + ".prefab"); var wg = root.GetComponent<WeaponGrip>();
            var list = wg.states.Where(s => s.state != "Gate_SitToStand" && s.state != "Gate_StandToSit" && s.state != "Gate_ChairSit").ToList();
            list.Add(new WeaponGrip.StateGrip { state = "Gate_SitToStand", mode = WeaponGripMode.Planted });
            list.Add(new WeaponGrip.StateGrip { state = "Gate_StandToSit", mode = WeaponGripMode.Planted });
            list.Add(new WeaponGrip.StateGrip { state = "Gate_ChairSit", mode = WeaponGripMode.Planted });
            wg.states = list; PrefabUtility.SaveAsPrefabAsset(root, Pf + p + ".prefab"); PrefabUtility.UnloadPrefabContents(root);
        }
        return string.Join("\n", log);
    }

    /// Gate g2 verdict wired into AC_U09_DSM (the Gate_* candidate states are removed):
    ///  - Boss_Block      <- great sword blocking (horizontal parry, readable from the front; blocking (3) rejected: blade hidden behind the body)
    ///  - Boss_ThroneSit  <- Meshy Chair Sit Idle (both hands on the pommel of the planted sword, knees together)
    ///  - Boss_ThroneStand<- Meshy Sit to Stand (pushes up on the pommel, feet stay under the knees)
    ///  - Boss_ThroneSitDown (new) <- Meshy Stand to Sit
    /// The AOC keeps no overrides (the old static stand-up override is rejected).
    public static string Finalize()
    {
        var log = new List<string>();
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl);
        var sm = ac.layers[0].stateMachine;
        AnimationClip M(string f) => AssetDatabase.LoadAllAssetsAtPath(MeshyDir + f + ".fbx").OfType<AnimationClip>().First(x => !x.name.StartsWith("__preview__"));
        foreach (var cs in sm.states.Where(s => s.state.name.StartsWith("Gate_")).ToArray()) { string nm = cs.state.name; sm.RemoveState(cs.state); log.Add("removed " + nm); }
        var blk = State(ac, "Boss_Block"); log.Add($"Boss_Block {blk.motion?.name} -> great sword blocking"); blk.motion = Clip(GS + "great sword blocking.fbx"); blk.mirror = true;
        var sit = State(ac, "Boss_ThroneSit"); log.Add($"Boss_ThroneSit {sit.motion?.name} -> ChairSitIdle"); sit.motion = M("DSM_ChairSitIdle_M_a33"); sit.mirror = false;
        var stand = State(ac, "Boss_ThroneStand"); log.Add($"Boss_ThroneStand {stand.motion?.name} -> SitToStand"); stand.motion = M("DSM_SitToStand_M_a53"); stand.mirror = false;
        var down = State(ac, "Boss_ThroneSitDown") ?? sm.AddState("Boss_ThroneSitDown", new Vector3(stand == null ? 0 : 600, 420, 0));
        down.motion = M("DSM_StandToSit_M_a57"); down.mirror = false; down.writeDefaultValues = sit.writeDefaultValues;
        if (!down.transitions.Any(t => t.destinationState == sit))
        {
            var tr = down.AddTransition(sit); tr.hasExitTime = true; tr.exitTime = 0.92f; tr.duration = 0.3f; tr.hasFixedDuration = true;
        }
        EditorUtility.SetDirty(ac);
        var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Aoc);
        if (aoc != null)
        {
            var ov = new List<KeyValuePair<AnimationClip, AnimationClip>>(); aoc.GetOverrides(ov);
            int n = ov.Count(k => k.Value != null);
            for (int i = 0; i < ov.Count; i++) ov[i] = new KeyValuePair<AnimationClip, AnimationClip>(ov[i].Key, null);
            aoc.ApplyOverrides(ov); EditorUtility.SetDirty(aoc); log.Add($"AOC overrides cleared ({n})");
        }
        AssetDatabase.SaveAssets();
        foreach (var p in Prefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(Pf + p + ".prefab"); var wg = root.GetComponent<WeaponGrip>(); bool has = wg != null;
            if (has)
            {
                var set = new Dictionary<string, WeaponGripMode>
                {
                    ["Boss_Block"] = WeaponGripMode.TwoHand, ["Boss_ThroneSit"] = WeaponGripMode.Planted,
                    ["Boss_ThroneStand"] = WeaponGripMode.Planted, ["Boss_ThroneSitDown"] = WeaponGripMode.Planted,
                };
                var list = wg.states.Where(s => !s.state.StartsWith("Gate_") && !set.ContainsKey(s.state)).ToList();
                foreach (var kv in set) list.Add(new WeaponGrip.StateGrip { state = kv.Key, mode = kv.Value });
                wg.states = list; wg.plantHandLock = true;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Pf + p + ".prefab"); PrefabUtility.UnloadPrefabContents(root);
            log.Add($"{p}: grip {(has ? "set" : "none")}");
        }
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }
    /// Planted anchor follows the knees (throne: seated legs reach ~0.5 m in front of the root). Reference = knees midpoint
    /// of the standing Speech pose, in which the anchor was placed. Offsets: Planted (both hands, seated / standing up)
    /// slightly toward the main hand and back toward the body; PlantedOneHand beside the main hand (face stays readable).
    /// Boss_Summon: OneHand (the body turns 90 deg away from a planted sword; he summons with the sword in hand instead).
    public static string GripKnees(float side2, float back2, float side1, float back1)
    {
        var log = new List<string>();
        foreach (var p in new[] { "PF_U09_DSM_ArmedBase", "PF_U09_DSM_Armed" })
        {
            var root = PrefabUtility.LoadPrefabContents(Pf + p + ".prefab");
            var an = root.GetComponent<Animator>(); var wg = root.GetComponent<WeaponGrip>();
            an.Rebind(); an.Play("Speech", 0, 0.3f); an.Update(0f);
            var mid = (an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position + an.GetBoneTransform(HumanBodyBones.RightLowerLeg).position) * 0.5f;
            var loc = root.transform.InverseTransformPoint(mid); loc.y = 0f;
            float sx = Mathf.Sign(root.transform.InverseTransformPoint(an.GetBoneTransform(wg.mainHand).position).x);
            wg.plantFollowKnees = true; wg.plantKneeRef = loc; wg.plantHandLock = true; wg.plantBlendSpeed = 2.4f; wg.plantWorldLock = false;
            wg.plantOffset = new Vector3(sx * side2, 0f, -back2); wg.plantOneHandOffset = new Vector3(sx * side1, 0f, -back1);
            var list = wg.states.Where(s => s.state != "Boss_Summon").ToList();
            list.Add(new WeaponGrip.StateGrip { state = "Boss_Summon", mode = WeaponGripMode.OneHand }); wg.states = list;
            log.Add($"{p}: kneeRef {loc:F3} planted {wg.plantOffset:F2} oneHand {wg.plantOneHandOffset:F2}");
            PrefabUtility.SaveAsPrefabAsset(root, Pf + p + ".prefab"); PrefabUtility.UnloadPrefabContents(root);
        }
        return string.Join("\n", log);
    }
}

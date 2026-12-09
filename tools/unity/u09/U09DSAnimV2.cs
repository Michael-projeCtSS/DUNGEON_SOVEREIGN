using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// U09 · Death Sovereign animations V2 from the professional libraries (owner: placeholders REJECT_ART).
/// Controller AC_U09_DS_V2 (state names compatible with BossIntroSequence). Mixamo Great Sword clips are MIRRORED so the
/// sword stays in the LEFT hand of the approved concept.
/// Grip: Humanoid retargeting transfers rotations, not hand positions, so on the 3 m armoured DS the two fists of a
/// two-handed Mixamo guard land ~0.6 m apart. The grip is therefore solved from the SOURCE skeleton:
///  - the sword axis = the line through the source's two closed hands (where they hold together), expressed in the DS
///    main hand's local frame and averaged over all two-hand frames -> one fixed socket (the weapon is rigid);
///  - the blade edge lies in the plane of the forearm (hammer grip);
///  - per state an off-hand weight curve from the source hand gap (1 = both hands on the grip) drives the IK.
public static class U09DSAnimV2
{
    const string Lib = "Assets/DungeonSovereign/Art/Animation/Library/";
    const string GS = Lib + "Mixamo/Great Sword Pack/";
    const string SG = Lib + "Mixamo/Singles/";
    const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    public const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DS_V2.controller";
    public const string Prefab = Pf + "PF_U09_DeathSovereign_v3_Anim.prefab";
    const string SourceSkeleton = GS + "great sword idle (2).fbx";

    public static AnimationClip Clip(string fbx) =>
        AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"))
        ?? throw new FileNotFoundException(fbx);

    // state, clip, mirror, root position, root rotation. Grip comes from the source analysis (Curve), except listed overrides.
    public static readonly (string state, string clip, bool mirror, bool rootPos, bool rootRot)[] States =
    {
        ("Boss_Idle", GS + "great sword idle.fbx", true, false, false),   // idle (5) lets go with the off hand: sword sticks out sideways
        ("Boss_CombatStance", GS + "great sword idle (2).fbx", true, false, false),
        ("Boss_Turn90L", GS + "great sword turn.fbx", true, false, true),
        ("Boss_Turn90R", GS + "great sword turn (2).fbx", true, false, true),
        ("Boss_Turn180", GS + "great sword 180 turn.fbx", true, true, true),
        ("Boss_DrawSword", GS + "draw a great sword 2.fbx", true, false, false),
        ("Boss_Attack2H_Sweep", GS + "great sword slash.fbx", true, false, false),
        ("Boss_Attack2H_Overhead", GS + "great sword attack.fbx", true, false, false),
        ("Boss_Attack2H_Combo", GS + "great sword slash (3).fbx", true, false, false),
        ("Boss_HeavyStrike", GS + "great sword high spin attack.fbx", true, true, true),
        ("Boss_Block", GS + "great sword blocking (2).fbx", true, false, false),
        ("Hit", GS + "great sword impact (3).fbx", true, false, false),
        // upright one-hand cast, NOT mirrored: the free (right) hand casts, the sword stays in the left (great sword casting crouches)
        ("Boss_CastIce", Lib + "Mixamo/Pro Magic Pack/standing 1H cast spell 01.fbx", false, false, false),
        ("Cast", GS + "spell cast.fbx", true, false, false),
        ("Boss_Aura", GS + "great sword power up.fbx", true, false, false),
        ("Boss_Summon", SG + "Wide Arm Spell Casting.fbx", true, false, false),
        ("Speech", SG + "Talking (3).fbx", true, false, false),
        ("Boss_Command", SG + "Talking (5).fbx", true, false, false),
        ("Boss_ThroneSit", SG + "Sitting Idle.fbx", true, false, false),
        ("Boss_ThroneStand", SG + "Sitting.fbx", true, false, false),
        ("Boss_Victory", GS + "great sword power up.fbx", true, false, false),
        ("Death", GS + "two handed sword death.fbx", true, false, false),
    };
    // forward-travelling loops (measured: "walk (2)" and "run" travel backwards)
    const string Walk = GS + "great sword walk.fbx", Run = Lib + "Mixamo/Pro Magic Pack/Standing Run Forward.fbx"   /* U09 V4: upright run (torso lean 17.7 deg vs 30.1 deg of great sword run (2), owner: unnatural sprint) */, IdleLoco = GS + "great sword idle (3).fbx";
    static readonly Dictionary<string, WeaponGripMode> Fixed = new()
    {
        ["Boss_ThroneSit"] = WeaponGripMode.Planted, ["Boss_ThroneStand"] = WeaponGripMode.Planted,
        ["Death"] = WeaponGripMode.Free, ["Speech"] = WeaponGripMode.Rest, ["Boss_Command"] = WeaponGripMode.Rest,
        ["Boss_Summon"] = WeaponGripMode.Rest, ["Boss_CastIce"] = WeaponGripMode.OneHand,
    };

    static float NaturalSpeed(AnimationClip c, float humanScale) => new Vector3(c.averageSpeed.x, 0, c.averageSpeed.z).magnitude * humanScale;

    public static string Build(string basePrefab) => BuildTo(basePrefab, basePrefab.Contains("_v4") ? basePrefab.Replace("_ClothB", "_Anim") : Prefab);
    /// U09 Character Factory V2: same grip solve and state table for another body, but the EXISTING controller is kept
    /// (DS V4 and DSN prefabs reference its GUID; Build/BuildTo recreate it).
    static bool keepCtrl; static string gripReport = "../../reports/U09/data/ds_anim_v2_grip.txt";
    public static string BuildKeepCtrl(string basePrefab, string outPrefab, string report)
    {
        keepCtrl = true; gripReport = report;
        try { return BuildTo(basePrefab, outPrefab); } finally { keepCtrl = false; gripReport = "../../reports/U09/data/ds_anim_v2_grip.txt"; }
    }
    public static string BuildTo(string basePrefab, string outPrefab)
    {
        AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePrefab));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var an = go.GetComponent<Animator>();
        float hs = an.humanScale;
        var walk = Clip(Walk); var run = Clip(Run); var idleL = Clip(IdleLoco);
        float vWalk = NaturalSpeed(walk, hs), vRun = NaturalSpeed(run, hs);

        // ---- controller
        var kept = keepCtrl ? AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl) : null;
        AnimatorController ac;
        if (kept != null) ac = kept; else {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl) != null) AssetDatabase.DeleteAsset(Ctrl);
        ac = AnimatorController.CreateAnimatorControllerAtPath(Ctrl);
        foreach (var p in new[] { "Speed", "MoveScale", "OffHandIK", "WeaponPlant" }) ac.AddParameter(p, AnimatorControllerParameterType.Float);
        ac.parameters = ac.parameters.Select(p => { if (p.name == "MoveScale") p.defaultFloat = 1f; return p; }).ToArray();
        var sm = ac.layers[0].stateMachine;
        var bt = new BlendTree { name = "Boss_Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(bt, ac);
        bt.AddChild(idleL, 0f); bt.AddChild(walk, vWalk); bt.AddChild(run, vRun);
        var ch = bt.children; for (int i = 0; i < ch.Length; i++) ch[i].mirror = true; bt.children = ch;
        var loco = sm.AddState("Boss_Locomotion"); loco.motion = bt; loco.speedParameterActive = true; loco.speedParameter = "MoveScale";
        var made = new Dictionary<string, AnimatorState> { ["Boss_Locomotion"] = loco };
        foreach (var s in States) { var st = sm.AddState(s.state); st.motion = Clip(s.clip); st.mirror = s.mirror; made[s.state] = st; }
        var loco2 = sm.AddState("Locomotion"); loco2.motion = bt; loco2.speedParameterActive = true; loco2.speedParameter = "MoveScale";
        sm.defaultState = made["Boss_Idle"];
        foreach (var n in new[] { "Boss_Turn90L", "Boss_Turn90R", "Boss_Turn180", "Boss_DrawSword", "Boss_Attack2H_Sweep", "Boss_Attack2H_Overhead",
                                  "Boss_Attack2H_Combo", "Boss_HeavyStrike", "Boss_Block", "Hit", "Boss_CastIce", "Cast", "Boss_Aura", "Boss_Summon" })
        { var tr = made[n].AddTransition(made["Boss_CombatStance"]); tr.hasExitTime = true; tr.exitTime = 0.92f; tr.duration = 0.25f; tr.hasFixedDuration = true; }
        { var tr = made["Boss_ThroneStand"].AddTransition(made["Boss_Idle"]); tr.hasExitTime = true; tr.exitTime = 0.95f; tr.duration = 0.3f; }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        }

        // ---- character
        an.runtimeAnimatorController = ac;
        var rp = go.GetComponent<RootMotionPolicy>(); if (!rp) rp = go.AddComponent<RootMotionPolicy>();
        rp.slowestClipSpeed = vWalk;
        rp.states = States.Where(s => s.rootPos || s.rootRot).Select(s => new RootMotionPolicy.StateRoot { state = s.state, position = s.rootPos, rotation = s.rootRot }).ToList();
        var grip = go.GetComponent<WeaponGrip>();
        string report = SolveGrip(go, an, grip, ac, out var curves, out var offSide);
        grip.defaultMode = WeaponGripMode.OneHand;
        grip.states = new List<WeaponGrip.StateGrip>();
        foreach (var s in States.Select(x => x.state).Concat(new[] { "Boss_Locomotion", "Locomotion" }))
        {
            if (Fixed.TryGetValue(s, out var m)) grip.states.Add(new WeaponGrip.StateGrip { state = s, mode = m });
            else grip.states.Add(new WeaponGrip.StateGrip { state = s, mode = WeaponGripMode.Curve, offHand = curves[s] });
        }
        // rest anchor: the planted pose moved beside the left leg, so gestures pass in front of the body, not through the blade
        var rest = go.transform.Find("Anchor_Weapon_Rest"); if (!rest) { rest = new GameObject("Anchor_Weapon_Rest").transform; rest.SetParent(go.transform, false); }
        rest.localPosition = grip.plantedAnchor.localPosition + new Vector3(-0.95f, -0.25f, -0.25f);
        rest.localRotation = grip.plantedAnchor.localRotation;
        grip.restAnchor = rest;
        go.name = Path.GetFileNameWithoutExtension(outPrefab);
        PrefabUtility.SaveAsPrefabAsset(go, outPrefab); Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        File.WriteAllText(gripReport, report, new UTF8Encoding(false));
        return $"humanScale {hs:0.000}; walk {vWalk:0.00} m/s, run {vRun:0.00} m/s; states {States.Length + 2}\n{report}";
    }

    static Vector3 SrcPalm(Animator a, bool left)
    {
        var h = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var m = a.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        return m ? Vector3.Lerp(h.position, m.position, 0.6f) : h.position;
    }

    static void Pose(Animator a, string state, float t, float speed)
    {
        a.Rebind(); a.SetFloat("Speed", speed); a.SetFloat("MoveScale", 1f); a.Play(state, 0, t); a.Update(0f);
    }

    /// Socket from the source skeleton's two-hand frames; per-state off-hand curves from the source hand gap.
    static string SolveGrip(GameObject go, Animator an, WeaponGrip grip, AnimatorController ac, out Dictionary<string, AnimationCurve> curves, out Dictionary<string, float> offSide)
    {
        offSide = null;
        var src = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SourceSkeleton));
        src.transform.position = new Vector3(10, 0, 0);
        var sa = src.GetComponent<Animator>(); if (!sa) sa = src.AddComponent<Animator>();
        sa.avatar = AssetDatabase.LoadAllAssetsAtPath(SourceSkeleton).OfType<Avatar>().First();
        sa.runtimeAnimatorController = ac; sa.applyRootMotion = false; an.applyRootMotion = false;
        var dHand = an.GetBoneTransform(HumanBodyBones.LeftHand); var dFore = an.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        float srcScale = sa.humanScale, dsScale = an.humanScale;
        Vector3 axisSum = Vector3.zero, edgeSum = Vector3.zero; int nTwo = 0;
        var samples = new List<(string st, Vector3 a, Vector3 e, Vector3 k)>();
        var sIdx = sa.GetBoneTransform(HumanBodyBones.LeftIndexProximal); var sLit = sa.GetBoneTransform(HumanBodyBones.LeftLittleProximal); var sHand = sa.GetBoneTransform(HumanBodyBones.LeftHand);
        curves = new Dictionary<string, AnimationCurve>();
        var sb = new StringBuilder($"source humanScale {srcScale:0.000}, DS {dsScale:0.000}\nstate | source hand gap (normalized human units) at 0..1 | two-hand share\n");
        const int N = 40;
        foreach (var state in States.Select(s => s.state).Concat(new[] { "Boss_Locomotion", "Locomotion" }))
        {
            float speed = state.Contains("Locomotion") ? 1.6f : 0f;
            var keys = new List<Keyframe>(); int two = 0; var gaps = new List<float>();
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                Pose(sa, state, Mathf.Min(t, 0.999f), speed); Pose(an, state, Mathf.Min(t, 0.999f), speed);
                Vector3 L = SrcPalm(sa, true), R = SrcPalm(sa, false);
                float gap = Vector3.Distance(L, R) / srcScale;
                gaps.Add(gap);
                float w = Mathf.Clamp01(Mathf.InverseLerp(0.30f, 0.17f, gap));
                keys.Add(new Keyframe(t, w));
                if (gap < 0.17f)
                {
                    two++;
                    Vector3 axisW = (L - R).normalized;
                    Vector3 forearm = (dHand.position - dFore.position).normalized;
                    Vector3 edgeW = Vector3.ProjectOnPlane(forearm, axisW).normalized;
                    var inv = Quaternion.Inverse(dHand.rotation);
                    // knuckle line of the source fist (little -> index), carried into the DS hand frame through the source hand frame
                    Vector3 knW = sIdx && sLit ? (sIdx.position - sLit.position).normalized : axisW;
                    Vector3 knDs = inv * (dHand.rotation * (Quaternion.Inverse(sHand.rotation) * knW));
                    samples.Add((state, inv * axisW, inv * edgeW, Quaternion.Inverse(an.GetBoneTransform(HumanBodyBones.RightHand).rotation) * axisW));
                    axisSum += inv * axisW; edgeSum += inv * edgeW; nTwo++;
                }
            }
            var c = new AnimationCurve(keys.ToArray());
            for (int k = 0; k < c.length; k++) c.SmoothTangents(k, 0f);
            curves[state] = c;
            sb.Append($"{state} | {string.Join(" ", gaps.Where((g, i) => i % 4 == 0).Select(g => g.ToString("0.00")))} | {two / (float)(N + 1):0.00}\n");
        }
        Object.DestroyImmediate(src);
        if (nTwo == 0) return sb + "no two-hand frames: socket unchanged";
        // The prop is fixed in the MAIN hand; the off hand sits sometimes on the pommel side, sometimes on the guard side,
        // so the hand line gives the sword axis only up to its sign: principal axis of a*a^T (sign-free), then a robust mean.
        Vector3 aL = axisSum.sqrMagnitude > 1e-6f ? axisSum.normalized : samples[0].a;
        for (int it = 0; it < 30; it++)
        {
            Vector3 acc = Vector3.zero; foreach (var x in samples) acc += x.a * Vector3.Dot(x.a, aL);
            aL = acc.normalized;
        }
        Vector3 Flip(Vector3 v) => Vector3.Dot(v, aL) < 0 ? -v : v;
        var kept = samples;
        for (int it = 0; it < 4; it++)
        {
            kept = samples.Where(x => Vector3.Angle(Flip(x.a), aL) < 30f).ToList();
            if (kept.Count < 10) break;
            aL = kept.Aggregate(Vector3.zero, (acc, x) => acc + Flip(x.a)).normalized;
        }
        // sign: in the two-hand guard (combat stance) the blade points up and forward, away from the floor
        var stance = samples.Where(x => x.st == "Boss_CombatStance").ToList();
        Pose(an, "Boss_CombatStance", 0.2f, 0f);
        if (Vector3.Dot(dHand.rotation * aL, Vector3.up + go.transform.forward) < 0) aL = -aL;
        Vector3 eL = Vector3.ProjectOnPlane(kept.Aggregate(Vector3.zero, (acc, x) => acc + x.e), aL).normalized;
        sb.Append($"two-hand samples {nTwo}; kept {kept.Count} within 30 deg of the line (sign-free), mean deviation {kept.Average(x => Vector3.Angle(Flip(x.a), aL)):0.0} deg\n");
        {   // diagnostic: the same line in the OTHER (right) hand frame
            Vector3 r = samples[0].k; for (int it = 0; it < 30; it++) { Vector3 acc = Vector3.zero; foreach (var x in samples) acc += x.k * Vector3.Dot(x.k, r); r = acc.normalized; }
            float dev(Vector3 v) => Vector3.Angle(Vector3.Dot(v, r) < 0 ? -v : v, r);
            sb.Append($"right-hand frame: mean deviation {samples.Average(x => dev(x.k)):0.0} deg; per state " + string.Join(", ", samples.GroupBy(x => x.st).Select(g => $"{g.Key} {g.Average(x => dev(x.k)):0}")) + "\n");
            sb.Append($"left-hand frame (all samples): mean deviation {samples.Average(x => Vector3.Angle(Flip(x.a), aL)):0.0} deg\n");
        }
        offSide = new Dictionary<string, float>();
        foreach (var g in samples.GroupBy(x => x.st))
        {
            float side = g.Average(x => Mathf.Sign(Vector3.Dot(x.a, aL)));   // +1: main hand nearer the tip (off hand on the pommel side)
            offSide[g.Key] = side;
            sb.Append($"  {g.Key}: line deviation mean {g.Average(x => Vector3.Angle(Flip(x.a), aL)):0} deg, max {g.Max(x => Vector3.Angle(Flip(x.a), aL)):0}; off hand side {(side >= 0 ? "pommel" : "guard")} ({side:+0.00;-0.00})\n");
        }
        var sword = grip.weapon; var sock = grip.mainSocket;
        Vector3 gM = sword.InverseTransformPoint(grip.mainGrip.position), tp = sword.InverseTransformPoint(grip.tip.position);
        Vector3 aS = (tp - gM).normalized;
        var blade = sword.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m => m.name.Contains("Steel") && !m.name.Contains("Dark")) ?? sword.GetComponentInChildren<MeshFilter>();
        var toSword = sword.worldToLocalMatrix * blade.transform.localToWorldMatrix; var verts = blade.sharedMesh.vertices;
        Vector3 perp0 = Vector3.Cross(aS, Mathf.Abs(aS.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 wS = perp0; float best = -1;
        for (int a = 0; a < 180; a += 3)
        {
            Vector3 d = Quaternion.AngleAxis(a, aS) * perp0; float lo = 1e9f, hi = -1e9f;
            for (int i = 0; i < verts.Length; i += 5) { float v = Vector3.Dot(toSword.MultiplyPoint3x4(verts[i]), d); lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
            if (hi - lo > best) { best = hi - lo; wS = d; }
        }
        Quaternion swordInHand = Quaternion.LookRotation(aL, eL) * Quaternion.Inverse(Quaternion.LookRotation(aS, wS));

        Pose(an, "Boss_CombatStance", 0.2f, 0f);
        Vector3 palmW = dHand.position + (dHand.position - dFore.position).normalized * grip.palmOffset * dsScale / 1.6f;
        sword.SetParent(null, true);
        sword.rotation = dHand.rotation * swordInHand;
        sword.position += palmW - grip.mainGrip.position;
        sock.SetParent(dHand, true);
        sock.SetPositionAndRotation(sword.position, sword.rotation);
        sword.SetParent(sock, true); sword.localPosition = Vector3.zero; sword.localRotation = Quaternion.identity;
        float Along(Transform t) => Vector3.Dot(t.position - grip.mainGrip.position, (grip.tip.position - grip.mainGrip.position).normalized);
        sb.Append($"sword along axis from main grip: off {Along(grip.offGrip):0.00}, guard {Along(sword.GetComponentsInChildren<Transform>().First(t => t.name == "Guard")):0.00}, pommel {Along(grip.pommel):0.00}, tip {Along(grip.tip):0.00} m\n");
        sb.Append($"blade width {best:0.000} m; socket local pos {sock.localPosition}, rot {sock.localEulerAngles}\n");
        return sb.ToString();
    }
}

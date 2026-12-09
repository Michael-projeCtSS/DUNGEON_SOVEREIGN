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

/// U09 Animation Quality Gate · Warrior (plate, sword + shield) and Mage (robe, staff) on the professional libraries.
/// One controller per role with the same state vocabulary as the DS (Idle, CombatStance, Locomotion blend from the
/// clips' measured forward speeds, turns, attacks, cast, block, hit, death). Weapons are rigid props (never skinned):
///  - one-hand weapon (sword, staff) under the hand bone, its axis along the fist's grip channel: the knuckle line
///    (little -> index proximal) tilted toward the fingers (the handle runs diagonally from the heel of the palm to the
///    index knuckle), the blade edge in the plane of the forearm;
///  - shield under the forearm, solved in the block pose so its face looks forward and its top up.
/// Props: U07 equipment (EQUIP-U07 REJECT_ART) used ONLY as technical placeholders for the motion test.
public static class U09QualityGate
{
    const string Lib = "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/";
    const string SS = Lib + "Pro Sword and Shield Pack/sword and shield ";
    const string PM = Lib + "Pro Magic Pack/";
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Eq = "Assets/DungeonSovereign/Prefabs/Equipment/U07/";

    public sealed class Role
    {
        public string name, prefab, weapon, shield; public HumanBodyBones weaponHand = HumanBodyBones.RightHand;
        public (string state, string clip)[] states; public string[] walkCandidates, runCandidates; public string idleLoco;
        public string[] turnL, turnR; public string blockPose;
    }

    public static readonly Role Warrior = new()
    {
        name = "Warrior", prefab = Uni + "PF_U08_HeroTank_v1_Rig.prefab", weapon = Eq + "PF_U07_ARM_SWORD_WARDEN.prefab", shield = Eq + "PF_U07_ARM_SHIELD_DAWN.prefab",
        states = new[] {
            ("Idle", SS + "idle.fbx"), ("CombatStance", SS + "idle (2).fbx"), ("Turn180", SS + "180 turn.fbx"),
            ("Attack1", SS + "slash.fbx"), ("Attack2", SS + "attack.fbx"), ("Attack3", SS + "slash (2).fbx"),
            ("Block", SS + "block idle.fbx"), ("Hit", SS + "impact.fbx"), ("Cast", SS + "casting.fbx"), ("PowerUp", SS + "power up.fbx"),
            ("Draw", Lib + "Pro Sword and Shield Pack/draw sword 1.fbx"), ("Death", SS + "death.fbx") },
        walkCandidates = new[] { SS + "walk.fbx", SS + "walk (2).fbx" }, runCandidates = new[] { SS + "run.fbx", SS + "run (2).fbx" },
        idleLoco = SS + "idle.fbx", turnL = new[] { SS + "turn.fbx", SS + "turn (2).fbx" }, turnR = new[] { SS + "turn.fbx", SS + "turn (2).fbx" },
        blockPose = "Block",
    };

    public static readonly Role Mage = new()
    {
        name = "Mage", prefab = Uni + "PF_U08_HeroMage_v1_Rig.prefab", weapon = Eq + "PF_U07_ARM_STAFF_ORRERY.prefab", weaponHand = HumanBodyBones.LeftHand,
        states = new[] {
            ("Idle", PM + "standing idle.fbx"), ("CombatStance", PM + "Standing Idle 03.fbx"),
            ("Attack1", PM + "Standing 1H Magic Attack 01.fbx"), ("Attack2", PM + "Standing 2H Magic Attack 01.fbx"), ("Attack3", PM + "Standing 2H Magic Area Attack 01.fbx"),
            ("Block", PM + "Standing Block Idle.fbx"), ("Hit", PM + "Standing React Small From Front.fbx"), ("Cast", PM + "standing 1H cast spell 01.fbx"),
            ("PowerUp", PM + "Standing 2H Cast Spell 01.fbx"), ("Death", PM + "Standing React Death Backward.fbx") },
        walkCandidates = new[] { PM + "Standing Walk Forward.fbx" }, runCandidates = new[] { PM + "Standing Run Forward.fbx" },
        idleLoco = PM + "standing idle.fbx", turnL = new[] { PM + "Standing Turn Left 90.fbx" }, turnR = new[] { PM + "Standing Turn Right 90.fbx" },
    };

    static AnimationClip Clip(string fbx) =>
        AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__")) ?? throw new FileNotFoundException(fbx);

    public static string BuildAll() => Build(Warrior) + "\n" + Build(Mage);

    public static string Build(Role role)
    {
        var sb = new StringBuilder($"== {role.name}\n");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(role.prefab));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var an = go.GetComponent<Animator>(); float hs = an.humanScale;
        // forward travelling loops and the turn direction are measured, not assumed from the names
        AnimationClip Pick(string[] c) => c.Select(Clip).Where(x => x.averageSpeed.z > 0.05f).OrderByDescending(x => x.averageSpeed.z).FirstOrDefault() ?? Clip(c[0]);
        var walk = Pick(role.walkCandidates); var run = Pick(role.runCandidates);
        float vWalk = new Vector3(walk.averageSpeed.x, 0, walk.averageSpeed.z).magnitude * hs, vRun = new Vector3(run.averageSpeed.x, 0, run.averageSpeed.z).magnitude * hs;
        var tl = role.turnL.Select(Clip).OrderBy(x => x.averageAngularSpeed).First();          // most negative yaw = left
        var tr = role.turnR.Select(Clip).OrderByDescending(x => x.averageAngularSpeed).First();
        sb.Append($"humanScale {hs:0.00}; walk '{walk.name}' {vWalk:0.00} m/s, run '{run.name}' {vRun:0.00} m/s; turnL '{tl.name}' {tl.averageAngularSpeed * tl.length * Mathf.Rad2Deg:0} deg, turnR '{tr.name}' {tr.averageAngularSpeed * tr.length * Mathf.Rad2Deg:0} deg\n");

        string ctrl = $"Assets/DungeonSovereign/Animation/U09/AC_U09_QG_{role.name}.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrl) != null) AssetDatabase.DeleteAsset(ctrl);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ctrl);
        foreach (var p in new[] { "Speed", "MoveScale" }) ac.AddParameter(p, AnimatorControllerParameterType.Float);
        ac.parameters = ac.parameters.Select(p => { if (p.name == "MoveScale") p.defaultFloat = 1f; return p; }).ToArray();
        var sm = ac.layers[0].stateMachine;
        var bt = new BlendTree { name = "Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(bt, ac);
        bt.AddChild(Clip(role.idleLoco), 0f); bt.AddChild(walk, vWalk); bt.AddChild(run, vRun);
        var loco = sm.AddState("Locomotion"); loco.motion = bt; loco.speedParameterActive = true; loco.speedParameter = "MoveScale";
        loco.iKOnFeet = true;
        var made = new Dictionary<string, AnimatorState> { ["Locomotion"] = loco };
        foreach (var (st, clip) in role.states) { var s = sm.AddState(st); s.motion = Clip(clip); made[st] = s; }
        made["Turn90L"] = sm.AddState("Turn90L"); made["Turn90L"].motion = tl;
        made["Turn90R"] = sm.AddState("Turn90R"); made["Turn90R"].motion = tr;
        sm.defaultState = made["Idle"];
        foreach (var n in made.Keys.Where(k => k.StartsWith("Attack") || k.StartsWith("Turn") || k is "Hit" or "Cast" or "PowerUp" or "Draw"))
        { var t = made[n].AddTransition(made["CombatStance"]); t.hasExitTime = true; t.exitTime = 0.92f; t.duration = 0.2f; t.hasFixedDuration = true; }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        an.runtimeAnimatorController = ac; an.applyRootMotion = false;
        var rp = go.GetComponent<RootMotionPolicy>(); if (!rp) rp = go.AddComponent<RootMotionPolicy>();
        rp.slowestClipSpeed = vWalk;
        rp.states = new List<RootMotionPolicy.StateRoot> {
            new() { state = "Turn90L", rotation = true }, new() { state = "Turn90R", rotation = true }, new() { state = "Turn180", position = true, rotation = true } };

        // ---- weapon in the hand: grip channel of the fist
        var hand = an.GetBoneTransform(role.weaponHand);
        bool left = role.weaponHand == HumanBodyBones.LeftHand;
        Transform B(HumanBodyBones l, HumanBodyBones r) => an.GetBoneTransform(left ? l : r);
        var idx = B(HumanBodyBones.LeftIndexProximal, HumanBodyBones.RightIndexProximal);
        var lit = B(HumanBodyBones.LeftLittleProximal, HumanBodyBones.RightLittleProximal);
        var mid = B(HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal);
        var fore = hand.parent;
        an.Rebind(); an.Play("CombatStance", 0, 0.2f); an.Update(0f);
        Vector3 fingers = ((mid ? mid.position : hand.position + hand.up * 0.08f) - hand.position).normalized;
        Vector3 knuckles = idx && lit ? (idx.position - lit.position).normalized : Vector3.Cross(fingers, (hand.position - fore.position).normalized);
        Vector3 axis = (knuckles + 0.45f * fingers).normalized;                       // ~24 deg toward the fingers
        Vector3 edge = Vector3.ProjectOnPlane((hand.position - fore.position).normalized, axis).normalized;
        Vector3 palm = Vector3.Lerp(hand.position, mid ? mid.position : hand.position + fingers * 0.08f, 0.55f);
        // into the palm (away from the back of the hand): the fist closes around the handle, ~2 cm below the knuckle plane
        Vector3 palmNormal = Vector3.Cross(knuckles, fingers).normalized * (left ? -1f : 1f);
        palm += palmNormal * 0.02f * hs;
        var weapon = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(role.weapon));
        var wmf = weapon.GetComponentInChildren<MeshFilter>();
        Vector3 aS = Vector3.up, wS = Vector3.right;                                  // U07 props: blade/shaft +Y, width X, pivot at the grip
        var sock = new GameObject("Socket_Weapon_Main").transform; sock.SetParent(hand, false);
        sock.rotation = Quaternion.LookRotation(axis, edge) * Quaternion.Inverse(Quaternion.LookRotation(aS, wS));
        sock.position = palm;
        // staff: hold it at ~40 % of its length from the foot (the head well above the hand)
        if (role.name == "Mage")
        {
            var b = wmf.sharedMesh.bounds; float foot = b.min.y, len = b.size.y;
            sock.position = palm - sock.rotation * Vector3.up * (foot + 0.42f * len);
        }
        weapon.transform.SetParent(sock, false); weapon.transform.localPosition = Vector3.zero; weapon.transform.localRotation = Quaternion.identity;
        sb.Append($"weapon {Path.GetFileNameWithoutExtension(role.weapon)} in {role.weaponHand}: fingers {(mid ? "yes" : "no")}, socket local {sock.localPosition} {sock.localEulerAngles}\n");

        // ---- shield on the forearm, solved in the block pose
        if (role.shield != null)
        {
            var fa = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); var lh = an.GetBoneTransform(HumanBodyBones.LeftHand);
            an.Rebind(); an.Play(role.blockPose, 0, 0.5f); an.Update(0f);
            Vector3 armDir = (lh.position - fa.position).normalized;
            Vector3 face = Vector3.ProjectOnPlane(go.transform.forward, armDir).normalized;   // look forward, across the arm
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, face).normalized;
            var sh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(role.shield));
            var ssock = new GameObject("Socket_Shield").transform; ssock.SetParent(fa, false);
            ssock.rotation = Quaternion.LookRotation(face, up);                       // prop: face +Z, top +Y (checked on the sheet)
            var smf = sh.GetComponentInChildren<MeshFilter>(); var sb0 = smf.sharedMesh.bounds;
            ssock.position = Vector3.Lerp(fa.position, lh.position, 0.55f) + face * (0.07f * hs + sb0.extents.z);
            sh.transform.SetParent(ssock, false); sh.transform.localPosition = -sb0.center; sh.transform.localRotation = Quaternion.identity;
            sb.Append($"shield {Path.GetFileNameWithoutExtension(role.shield)} on LeftLowerArm, socket local {ssock.localPosition} {ssock.localEulerAngles}\n");
        }
        var grip = go.GetComponent<WeaponGrip>(); if (!grip) grip = go.AddComponent<WeaponGrip>();
        grip.weapon = weapon.transform; grip.mainSocket = sock; grip.mainHand = role.weaponHand;
        grip.offHand = left ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand; grip.defaultMode = WeaponGripMode.OneHand; grip.floorGuard = true;
        // the weapon hangs on the socket (WeaponGrip keeps it there; no second-hand IK for one-hand weapons)
        weapon.transform.SetParent(go.transform, true);
        string outPf = Uni + $"PF_U09_QG_{role.name}.prefab";
        go.name = Path.GetFileNameWithoutExtension(outPf);
        PrefabUtility.SaveAsPrefabAsset(go, outPf); Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        sb.Append($"-> {outPf}, {ctrl}\n");
        return sb.ToString();
    }
}

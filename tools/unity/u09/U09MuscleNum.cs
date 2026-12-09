using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class U09MuscleNum
{
    public static string Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v2_Rig.prefab"));
        var an = go.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.Play("Locomotion", 0, 0f); an.Update(0f);
        var h = new HumanPoseHandler(an.avatar, go.transform); var pose = new HumanPose(); h.GetHumanPose(ref pose);
        var b0 = (float[])pose.muscles.Clone(); var bp = pose.bodyPosition; var br = pose.bodyRotation; an.enabled = false;
        (string m, HumanBodyBones b)[] tests = {
            ("Spine Front-Back", HumanBodyBones.Head), ("UpperChest Front-Back", HumanBodyBones.Head), ("Neck Nod Down-Up", HumanBodyBones.Head), ("Chest Left-Right", HumanBodyBones.Head), ("Chest Twist Left-Right", HumanBodyBones.LeftUpperArm), ("Spine Left-Right", HumanBodyBones.Head), ("Spine Twist Left-Right", HumanBodyBones.LeftShoulder),
            ("Chest Front-Back", HumanBodyBones.Head), ("Head Nod Down-Up", HumanBodyBones.Head), ("Head Turn Left-Right", HumanBodyBones.Head),
            ("Left Shoulder Down-Up", HumanBodyBones.LeftUpperArm), ("Left Shoulder Front-Back", HumanBodyBones.LeftUpperArm),
            ("Left Arm Down-Up", HumanBodyBones.LeftHand), ("Left Arm Front-Back", HumanBodyBones.LeftHand), ("Left Arm Twist In-Out", HumanBodyBones.LeftHand),
            ("Left Forearm Stretch", HumanBodyBones.LeftHand), ("Left Forearm Twist In-Out", HumanBodyBones.LeftHand), ("Left Hand Down-Up", HumanBodyBones.LeftMiddleProximal), ("Left Hand In-Out", HumanBodyBones.LeftMiddleProximal),
            ("Right Arm Down-Up", HumanBodyBones.RightHand), ("Right Arm Front-Back", HumanBodyBones.RightHand),
            ("Left Upper Leg Front-Back", HumanBodyBones.LeftFoot), ("Left Upper Leg In-Out", HumanBodyBones.LeftFoot), ("Left Lower Leg Stretch", HumanBodyBones.LeftFoot), ("Left Foot Up-Down", HumanBodyBones.LeftToes),
        };
        var sb = new StringBuilder();
        Vector3 P(HumanBodyBones b) { var t = an.GetBoneTransform(b); return t ? t.position : new Vector3(float.NaN, 0, 0); }
        pose.muscles = b0; pose.bodyPosition = bp; pose.bodyRotation = br; h.SetHumanPose(ref pose);
        sb.Append($"toes {P(HumanBodyBones.LeftToes)} foot {P(HumanBodyBones.LeftFoot)} knee {P(HumanBodyBones.LeftLowerLeg)} elbow {P(HumanBodyBones.LeftLowerArm)} idle LHand {P(HumanBodyBones.LeftHand)} RHand {P(HumanBodyBones.RightHand)} Head {P(HumanBodyBones.Head)} hips {P(HumanBodyBones.Hips)} bodyPos {bp} || ");
        foreach (var (m, b) in tests)
        {
            int i = Array.IndexOf(HumanTrait.MuscleName, m);
            pose.muscles = (float[])b0.Clone(); pose.bodyPosition = bp; pose.bodyRotation = br; h.SetHumanPose(ref pose); var a = P(b);
            var mm = (float[])b0.Clone(); mm[i] += 0.5f; pose.muscles = mm; pose.bodyPosition = bp; pose.bodyRotation = br; h.SetHumanPose(ref pose);
            var d = P(b) - a; sb.Append($"{m}[{b0[i]:0.00}] d{b}=({d.x:0.00},{d.y:0.00},{d.z:0.00}); ");
        }
        // finger: fist
        return sb.ToString();
    }
}

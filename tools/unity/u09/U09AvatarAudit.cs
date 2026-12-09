using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// U09 animation audit: is the "all muscles = 0" pose of every Humanoid avatar a neutral upright T-pose?
/// If the avatar reference (bind pose) has bent knees / a hunched spine / arms down, every retargeted clip inherits it.
public static class U09AvatarAudit
{
    static float Ang(Vector3 a, Vector3 b) => Vector3.Angle(a, b);

    static Dictionary<string, float> Metrics(Animator an)
    {
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        var r = an.transform; Vector3 up = Vector3.up;
        float Knee(HumanBodyBones u, HumanBodyBones l, HumanBodyBones f) => Ang(B(u).position - B(l).position, B(f).position - B(l).position);
        float Elbow(HumanBodyBones u, HumanBodyBones l, HumanBodyBones h) => Ang(B(u).position - B(l).position, B(h).position - B(l).position);
        var hips = B(HumanBodyBones.Hips).position; var head = B(HumanBodyBones.Head).position; var neck = (B(HumanBodyBones.Neck) ?? B(HumanBodyBones.Head)).position;
        float h = head.y - Mathf.Min(B(HumanBodyBones.LeftFoot).position.y, B(HumanBodyBones.RightFoot).position.y);
        Vector3 armL = B(HumanBodyBones.LeftLowerArm).position - B(HumanBodyBones.LeftUpperArm).position;
        return new Dictionary<string, float>
        {
            ["knee_L"] = Knee(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
            ["knee_R"] = Knee(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot),
            ["spine_incl"] = Vector3.SignedAngle(up, Vector3.ProjectOnPlane(neck - hips, r.right), r.right),
            ["head_fwd_pct"] = Vector3.Dot(head - hips, r.forward) / Mathf.Max(0.01f, h) * 100f,
            ["armL_below_horiz"] = Vector3.Angle(Vector3.ProjectOnPlane(armL, r.forward), -r.right) * Mathf.Sign(-armL.y),
            ["elbow_L"] = Elbow(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
            ["height"] = h,
        };
    }

    public static string Run()
    {
        var sb = new StringBuilder("prefab | bind: kneeL kneeR spine headFwd armL elbowL | muscles=0: kneeL kneeR spine headFwd armL elbowL\n");
        var rows = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/DungeonSovereign/Prefabs/Characters" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var an0 = pf.GetComponentInChildren<Animator>();
            if (!an0 || !an0.avatar || !an0.avatar.isHuman) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var an = go.GetComponentInChildren<Animator>(); an.enabled = false;
            var bind = Metrics(an);
            var hph = new HumanPoseHandler(an.avatar, an.transform);
            var hp = new HumanPose(); hph.GetHumanPose(ref hp);
            hp.muscles = new float[HumanTrait.MuscleCount]; hp.bodyRotation = Quaternion.identity; hp.bodyPosition = new Vector3(0, hp.bodyPosition.y, 0);
            hph.SetHumanPose(ref hp);
            var zero = Metrics(an);
            hph.Dispose();
            string F(Dictionary<string, float> m) => string.Join(" ", new[] { "knee_L", "knee_R", "spine_incl", "head_fwd_pct", "armL_below_horiz", "elbow_L" }.Select(k => m[k].ToString("0")));
            rows.Add($"{Path.GetFileNameWithoutExtension(path)} | {F(bind)} | {F(zero)} | h {bind["height"]:0.00} | avatar {AssetDatabase.GetAssetPath(an.avatar).Replace("Assets/DungeonSovereign/Art/Characters/", "")}");
            Object.DestroyImmediate(go);
        }
        sb.Append(string.Join("\n", rows.OrderBy(x => x)));
        File.WriteAllText("../../reports/U09/data/anim_audit_avatars.txt", sb.ToString(), new UTF8Encoding(false));
        return sb.ToString();
    }
}

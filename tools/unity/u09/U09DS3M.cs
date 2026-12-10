using System.Linq;
using System.Text;
using UnityEditor;
using System.Threading.Tasks;
using UnityEngine;

/// CP024 (GD decision): Death Sovereign at 3,00 m anatomical. U09HGT2 rescales PF_U09_DSM_Full (the table entry);
/// this propagates the same root factor to the other DSM prefabs (Body, ArmedBase, Armed) used by the throne and the lineup.
public static class U09DS3M
{
    const string U = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    public static string Root(string n) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(U + n + ".prefab"); return n + " " + g.transform.localScale.ToString("F4"); }
    public static string Report() => string.Join(" | ", new[] { "PF_U09_DSM_Body", "PF_U09_DSM_ArmedBase", "PF_U09_DSM_Armed", "PF_U09_DSM_Full" }.Select(Root));
    public static string Apply(float factor)
    {
        var sb = new StringBuilder();
        foreach (var n in new[] { "PF_U09_DSM_Body", "PF_U09_DSM_ArmedBase", "PF_U09_DSM_Armed" })
        {
            var root = PrefabUtility.LoadPrefabContents(U + n + ".prefab");
            try { var s0 = root.transform.localScale; root.transform.localScale = s0 * factor; PrefabUtility.SaveAsPrefabAsset(root, U + n + ".prefab"); sb.Append($"{n} {s0.y:0.0000}->{root.transform.localScale.y:0.0000}; "); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return sb.ToString();
    }
}

/// Play Mode probe for the throne scene: seat / step contact, sword in hand, cape and NavMesh agent of the scaled DSM.
public static class U09DS3MProbe
{
    public static string Now()
    {
        var an = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).FirstOrDefault(a => a.name.StartsWith("PF_U09_DSM"));
        if (!an) return "no DSM";
        var hips = an.GetBoneTransform(HumanBodyBones.Hips).position;
        float butt = float.MaxValue, minY = float.MaxValue;
        foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.GetComponent<Cloth>() || smr.name.Contains("Cape")) continue;
            var m = new Mesh(); smr.BakeMesh(m, true);
            foreach (var x in m.vertices)
            {
                var w = smr.transform.TransformPoint(x); minY = Mathf.Min(minY, w.y);
                var d = w - hips; if (Mathf.Abs(d.x) < 0.3f && d.z > -0.05f && d.z < 0.45f) butt = Mathf.Min(butt, w.y);
            }
            Object.DestroyImmediate(m);
        }
        var st = an.GetCurrentAnimatorStateInfo(0);
        string state = new[] { "Boss_ThroneSit", "Boss_ThroneStand", "Speech", "Boss_Idle", "Summon", "Command" }.FirstOrDefault(s => st.IsName(s)) ?? st.fullPathHash.ToString();
        var lf = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var rf = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
        var rh = an.GetBoneTransform(HumanBodyBones.RightHand).position;
        var blade = an.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("Blade"));
        var agent = an.GetComponent<UnityEngine.AI.NavMeshAgent>();
        var cloth = an.GetComponentInChildren<Cloth>();
        return $"t {Time.timeSinceLevelLoad:0.0} {state} {st.normalizedTime:0.00} scale {an.transform.lossyScale.y:0.000} root {an.transform.position.y:0.00}/{an.transform.position.z:0.00} hips {hips.y:0.00} buttock {butt:0.00} (seat 12.69) feet {lf.y:0.00}/{rf.y:0.00} (step 11.89) minY {minY:0.00} hand-blade {(blade ? (blade.position - rh).magnitude : -1):0.00} agent {(agent ? $"{agent.radius:0.00}/{agent.height:0.00}/{agent.isOnNavMesh}" : "none")} cloth {(cloth ? cloth.enabled.ToString() : "none")}";
    }

    /// Samples Now() every dt seconds of game time for dur seconds (Play Mode must be running); writes the log to path.
    public static async Task<string> Sample(string path, float dur, float dt)
    {
        var sb = new StringBuilder(); float next = 0f, t0 = Time.timeSinceLevelLoad;
        while (Time.timeSinceLevelLoad - t0 < dur)
        {
            if (Time.timeSinceLevelLoad - t0 >= next) { sb.AppendLine(Now()); next += dt; }
            await Task.Delay(20);
        }
        System.IO.File.WriteAllText(path, sb.ToString()); return sb.ToString();
    }
}

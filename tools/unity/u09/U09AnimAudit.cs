using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using DungeonSovereign.Characters;

/// U09 animation audit (owner correction): measures WHY the DS looks hunched and the cape glued, instead of guessing.
public static class U09AnimAudit
{
    const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/";
    const string Out = "../../reports/U09/data/anim_audit_ds.json";

    static GameObject Spawn(string path, Vector3 at)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.transform.SetPositionAndRotation(at, Quaternion.identity);
        var an = go.GetComponentInChildren<Animator>(); if (an) { an.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        return go;
    }

    // posture: spine incline from vertical (+ = forward), knee angle (180 = straight), head forward of hips / height, hip height / leg length
    static Dictionary<string, float> Posture(Animator an)
    {
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        var root = an.transform; Vector3 fwd = root.forward, up = Vector3.up;
        var hips = B(HumanBodyBones.Hips).position; var neck = (B(HumanBodyBones.Neck) ?? B(HumanBodyBones.Head)).position; var head = B(HumanBodyBones.Head).position;
        Vector3 sp = neck - hips;
        float incline = Vector3.SignedAngle(up, Vector3.ProjectOnPlane(sp, root.right), root.right);
        float Knee(HumanBodyBones u, HumanBodyBones l, HumanBodyBones f) => Vector3.Angle(B(u).position - B(l).position, B(f).position - B(l).position);
        float leg = Vector3.Distance(B(HumanBodyBones.LeftUpperLeg).position, B(HumanBodyBones.LeftLowerLeg).position) + Vector3.Distance(B(HumanBodyBones.LeftLowerLeg).position, B(HumanBodyBones.LeftFoot).position);
        float height = head.y - Mathf.Min(B(HumanBodyBones.LeftFoot).position.y, B(HumanBodyBones.RightFoot).position.y);
        float chestInc = B(HumanBodyBones.Chest) ? Vector3.SignedAngle(up, Vector3.ProjectOnPlane(neck - B(HumanBodyBones.Chest).position, root.right), root.right) : 0;
        return new Dictionary<string, float>
        {
            ["spine_incline_deg"] = incline, ["upper_chest_neck_incline_deg"] = chestInc,
            ["knee_L_deg"] = Knee(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
            ["knee_R_deg"] = Knee(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot),
            ["head_fwd_of_hips_pct_height"] = Vector3.Dot(head - hips, fwd) / Mathf.Max(0.01f, height) * 100f,
            ["hip_height_over_leg"] = (B(HumanBodyBones.LeftUpperLeg).position.y - B(HumanBodyBones.LeftFoot).position.y) / Mathf.Max(0.01f, leg),
            ["height_m"] = height,
        };
    }

    static Dictionary<string, float> Sample(Animator an, string state, float t, float speed = 0)
    {
        an.Rebind(); an.SetFloat("Speed", speed); an.Play(state, 0, 0); an.Update(0); an.Update(t);
        return Posture(an);
    }

    static string J(object o)
    {
        switch (o)
        {
            case null: return "null";
            case string s: return "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
            case float f: return f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            case int i: return i.ToString();
            case bool b: return b ? "true" : "false";
            case IDictionary<string, float> d: return "{" + string.Join(",", d.Select(kv => J(kv.Key) + ":" + J(kv.Value))) + "}";
            case IDictionary<string, object> d2: return "{" + string.Join(",", d2.Select(kv => J(kv.Key) + ":" + J(kv.Value))) + "}";
            case System.Collections.IEnumerable e: return "[" + string.Join(",", e.Cast<object>().Select(J)) + "]";
            default: return J(o.ToString());
        }
    }

    public static string Run()
    {
        var res = new Dictionary<string, object>();
        // ---------------- posture
        var ds = Spawn(Pf + "Unique/PF_U09_DeathSovereign_v2.prefab", Vector3.zero);
        var an = ds.GetComponent<Animator>();
        an.enabled = false; res["ds_bind_pose"] = Posture(an); an.enabled = true;
        var ac = an.runtimeAnimatorController;
        res["ds_controller_clips"] = ac.animationClips.Select(c => c.name + " <- " + AssetDatabase.GetAssetPath(c)).Distinct().ToList();
        var post = new Dictionary<string, object>();
        foreach (var (st, t, sp) in new[] { ("Idle", 1.0f, 0f), ("Boss_Idle", 1.0f, 0f), ("Boss_Locomotion", 0.6f, 1.1f), ("Boss_CombatStance", 1.0f, 0f), ("Boss_Speech", 1.5f, 0f) })
            post[st] = an.HasState(0, Animator.StringToHash(st)) ? Sample(an, st, t, sp) : (object)"no state";
        res["ds_clip_posture"] = post;
        var refs = new Dictionary<string, object>();
        foreach (var p in new[] { "U03F/PF_U03F_HumanMale.prefab", "U03F/PF_U03F_UndeadMale.prefab" })
        {
            var full = Pf + p; if (!File.Exists(full)) { refs[p] = "missing"; continue; }
            var g = Spawn(full, new Vector3(5, 0, 0)); var a2 = g.GetComponentInChildren<Animator>();
            a2.enabled = false; var bind = Posture(a2); a2.enabled = true;
            var st = a2.runtimeAnimatorController.animationClips.Select(c => c.name).ToList();
            refs[p] = new Dictionary<string, object> { ["bind"] = bind, ["idle"] = Sample(a2, a2.HasState(0, Animator.StringToHash("Locomotion")) ? "Locomotion" : "Idle", 1f, 0f), ["clips"] = st };
            Object.DestroyImmediate(g);
        }
        res["reference_bodies"] = refs;

        // ---------------- does any clip write cape / weapon transforms (Animator overriding the simulation)?
        int capeCurves = 0, genericCurves = 0;
        foreach (var c in ac.animationClips.Distinct())
            foreach (var b in AnimationUtility.GetCurveBindings(c))
            {
                if (b.type == typeof(Animator)) continue;
                genericCurves++; if (b.path.Contains("Cape")) capeCurves++;
            }
        res["clip_curves_on_cape_bones"] = capeCurves; res["clip_generic_transform_curves"] = genericCurves;

        // ---------------- skin weights
        var smrs = ds.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var cape = smrs.FirstOrDefault(s => s.sharedMaterials.Any(m => m && m.name.Contains("Cape")));
        var bodies = smrs.Where(s => s != cape).ToList();
        res["renderers"] = smrs.Select(s => $"{s.name}: {s.sharedMesh.vertexCount} v, {s.bones.Length} bones, mats {string.Join("/", s.sharedMaterials.Select(m => m ? m.name : "-"))}").ToList();
        Dictionary<string, object> Weights(SkinnedMeshRenderer s, System.Func<string, bool> own)
        {
            var bpv = s.sharedMesh.GetBonesPerVertex(); var bw = s.sharedMesh.GetAllBoneWeights();
            int idx = 0, foreignVerts = 0; float foreign = 0, total = 0; var byBone = new Dictionary<string, float>();
            for (int v = 0; v < bpv.Length; v++)
            {
                float f = 0;
                for (int k = 0; k < bpv[v]; k++, idx++)
                {
                    var w = bw[idx]; string n = s.bones[w.boneIndex] ? s.bones[w.boneIndex].name : "?"; total += w.weight;
                    if (!own(n)) { foreign += w.weight; f += w.weight; byBone[n] = byBone.GetValueOrDefault(n) + w.weight; }
                }
                if (f > 0.1f) foreignVerts++;
            }
            return new Dictionary<string, object> { ["verts"] = bpv.Length, ["foreign_weight_pct"] = total > 0 ? foreign / total * 100f : 0f, ["verts_with_foreign_gt_10pct"] = foreignVerts,
                ["top_foreign_bones"] = byBone.OrderByDescending(kv => kv.Value).Take(8).Select(kv => $"{kv.Key} {kv.Value / Mathf.Max(1e-6f, total) * 100f:0.0}%").ToList() };
        }
        if (cape)
        {
            res["cape_weights (foreign = not Cape_*)"] = Weights(cape, n => n.StartsWith("Cape_"));
            foreach (var b in bodies) res[$"body_weights_on_cape_bones ({b.name})"] = Weights(b, n => !n.StartsWith("Cape_"));
            // rest shape: how close does the cape sheet lie on the body surface (glued look = sheet follows the leg contour)
            var cm = new Mesh(); cape.BakeMesh(cm, true); var cv = cm.vertices.Select(v => cape.transform.TransformPoint(v)).ToArray();
            var bv = new List<Vector3>();
            foreach (var b in bodies) { var m = new Mesh(); b.BakeMesh(m, true); bv.AddRange(m.vertices.Select(v => b.transform.TransformPoint(v))); }
            var grid = new Dictionary<Vector3Int, List<Vector3>>(); const float cs = 0.1f;
            foreach (var p in bv) { var k = Vector3Int.FloorToInt(p / cs); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Vector3>(); l.Add(p); }
            var dist = new List<float>();
            foreach (var p in cv)
            {
                var k0 = Vector3Int.FloorToInt(p / cs); float best = 9;
                for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
                    if (grid.TryGetValue(k0 + new Vector3Int(x, y, z), out var l)) foreach (var q in l) best = Mathf.Min(best, (p - q).sqrMagnitude);
                dist.Add(Mathf.Sqrt(best));
            }
            dist.Sort();
            float hemY = cv.Min(p => p.y);
            res["cape_rest_gap_to_body_m"] = new Dictionary<string, float> { ["p10"] = dist[dist.Count / 10], ["median"] = dist[dist.Count / 2], ["p90"] = dist[dist.Count * 9 / 10],
                ["pct_within_5cm"] = dist.Count(d => d < 0.05f) * 100f / dist.Count, ["pct_within_10cm"] = dist.Count(d => d < 0.10f) * 100f / dist.Count, ["hem_height_m"] = hemY };
            // cape bone chains
            res["cape_bones"] = ds.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Cape_C"));
        }

        // ---------------- dynamics: identical motion with and without CapeSpring; hem deviation = what the simulation adds
        Object.DestroyImmediate(ds);
        var simGo = Spawn(Pf + "Unique/PF_U09_DeathSovereign_v2.prefab", Vector3.zero);
        var refGo = Spawn(Pf + "Unique/PF_U09_DeathSovereign_v2.prefab", Vector3.zero);
        var A = simGo.GetComponent<Animator>(); var R = refGo.GetComponent<Animator>();
        var capeA = simGo.GetComponent<CapeSpring>(); refGo.GetComponent<CapeSpring>().enabled = false;
        var gripA = simGo.GetComponent<WeaponGrip>(); var gripR = refGo.GetComponent<WeaponGrip>();
        var hemA = simGo.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Cape_C") && t.name.EndsWith("_4")).OrderBy(t => t.name).ToArray();
        var hemR = refGo.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Cape_C") && t.name.EndsWith("_4")).OrderBy(t => t.name).ToArray();
        foreach (var x in new[] { A, R }) { x.Rebind(); x.SetFloat("Speed", 0); x.Play("Boss_Locomotion", 0, 0); x.Update(0); }
        capeA.Build(); capeA.ResetPose();
        const float dt = 1f / 30f; var phases = new List<object>(); var trace = new List<float>();
        void Phase(string name, float seconds, float speed, float yawRate)
        {
            float maxDev = 0, sumDev = 0; int n = 0;
            for (float t = 0; t < seconds; t += dt)
            {
                foreach (var (an2, go2) in new[] { (A, simGo), (R, refGo) })
                {
                    an2.SetFloat("Speed", speed); an2.Update(dt);
                    go2.transform.rotation = Quaternion.Euler(0, go2.transform.eulerAngles.y + yawRate * dt, 0);
                    go2.transform.position += go2.transform.forward * speed * dt;
                }
                gripA?.Step(dt); gripR?.Step(dt); capeA.Step(dt);
                float dev = 0;
                for (int i = 0; i < hemA.Length; i++)
                    dev += Vector3.Distance(simGo.transform.InverseTransformPoint(hemA[i].position), refGo.transform.InverseTransformPoint(hemR[i].position));
                dev /= Mathf.Max(1, hemA.Length); maxDev = Mathf.Max(maxDev, dev); sumDev += dev; n++; trace.Add(dev);
            }
            phases.Add(new Dictionary<string, float> { ["seconds"] = seconds, ["speed"] = speed, ["yaw_deg_s"] = yawRate, ["hem_dev_max_m"] = maxDev, ["hem_dev_mean_m"] = sumDev / Mathf.Max(1, n) });
            ((List<object>)phases).Add(name);
        }
        Phase("idle", 2f, 0, 0); Phase("start+march", 3f, 1.1f, 0); Phase("stop", 1.5f, 0, 0); Phase("turn 180 in 1 s", 1f, 0, 180); Phase("settle", 1.5f, 0, 0);
        res["cape_dynamics_vs_pure_skinning"] = phases;
        res["cape_params"] = new Dictionary<string, float> { ["stiffness"] = capeA.stiffness, ["hemStiffness"] = capeA.hemStiffness, ["rootStiffness"] = capeA.rootStiffness, ["damping"] = capeA.damping, ["wind"] = capeA.windStrength };
        Object.DestroyImmediate(simGo); Object.DestroyImmediate(refGo);

        var json = "{" + string.Join(",\n", res.Select(kv => J(kv.Key) + ":" + J(kv.Value))) + "}";
        File.WriteAllText(Out, json, new UTF8Encoding(false));
        return json.Length > 6000 ? json.Substring(0, 6000) : json;
    }
}

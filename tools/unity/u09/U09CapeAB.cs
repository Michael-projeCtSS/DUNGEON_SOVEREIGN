using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// U09 cape V3 A/B: v2 (CapeSpring, rejected) | v3 A (CapeChain bone cloth) | v3 B (Unity Cloth), identical scripted motion.
public static class U09CapeAB
{
    const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Scene = "Assets/DungeonSovereign/Scenes/Lab/U09_CapeAB.unity";
    static readonly (string tag, string path, float x)[] Subjects =
    {
        ("v2 CapeSpring (odrzucona)", Pf + "PF_U09_DeathSovereign_v2.prefab", -30f),
        ("V3-A lancuch kosci", Pf + "PF_U09_DeathSovereign_v3.prefab", 0f),
        ("V3-B Unity Cloth", Pf + "PF_U09_DeathSovereign_v3_ClothB.prefab", 30f),
    };
    public const int Fps = 30;
    public const float Length = 11f;

    /// Prefabs: v3 = CapeChain (A), v3_ClothB = CapeClothRig (B); both drop the old CapeSpring.
    public static string Build()
    {
        string a = Pf + "PF_U09_DeathSovereign_v3.prefab", b = Pf + "PF_U09_DeathSovereign_v3_ClothB.prefab";
        var go = PrefabUtility.LoadPrefabContents(a);
        foreach (var s in go.GetComponents<CapeSpring>()) Object.DestroyImmediate(s);
        foreach (var s in go.GetComponents<CapeChain>()) Object.DestroyImmediate(s);
        go.AddComponent<CapeChain>();
        foreach (var s in go.GetComponents<CapeClothRig>()) Object.DestroyImmediate(s);
        PrefabUtility.SaveAsPrefabAsset(go, a);
        Object.DestroyImmediate(go.GetComponent<CapeChain>());
        go.AddComponent<CapeClothRig>();
        PrefabUtility.SaveAsPrefabAsset(go, b);
        PrefabUtility.UnloadPrefabContents(go);
        return $"A {a} | B {b}";
    }

    public static string Setup()
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.40f, 0.42f, 0.46f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.24f); RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.1f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.7f; key.shadows = LightShadows.Soft; key.transform.eulerAngles = new Vector3(42, -35, 0);
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.0f; rim.color = new Color(0.7f, 0.8f, 1f); rim.transform.eulerAngles = new Vector3(25, 150, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Ground"; ground.transform.localScale = new Vector3(12, 1, 6);
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.36f, 0.37f, 0.39f)); gm.SetFloat("_Smoothness", 0.1f);
        ground.GetComponent<Renderer>().sharedMaterial = gm;
        // floor grid lines: reference for sliding feet / lag
        for (int i = -12; i <= 12; i++)
        {
            var l = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(l.GetComponent<Collider>());
            l.transform.position = new Vector3(0, 0.002f, i * 2f); l.transform.localScale = new Vector3(110, 0.002f, 0.03f);
            l.GetComponent<Renderer>().sharedMaterial = gm; l.name = "Line";
            var lm = new Material(gm); lm.SetColor("_BaseColor", new Color(0.22f, 0.23f, 0.25f)); l.GetComponent<Renderer>().sharedMaterial = lm;
        }
        foreach (var (tag, path, x) in Subjects)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            g.name = "S_" + tag; g.transform.position = new Vector3(x, 0, 0);
            g.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Scene));
        EditorSceneManager.SaveScene(sc, Scene);
        return Scene;
    }

    // ---- scripted motion, same for every subject: idle, start + march, stop, turn 180 deg, settle
    public static (float speed, float yaw) Motion(float t)
    {
        if (t < 2f) return (0, 0);
        if (t < 5.5f) return (1.1f, 0);
        if (t < 7f) return (0, 0);
        if (t < 8.2f) return (0, 150f);
        return (0, 0);
    }
    public static string Phase(float t) => t < 2f ? "idle" : t < 5.5f ? "start+march" : t < 7f ? "stop" : t < 8.2f ? "turn 180" : "settle";

    static List<GameObject> Find() => Subjects.Select(s => GameObject.Find("S_" + s.tag)).ToList();

    static void ResetAll(List<GameObject> gs)
    {
        for (int i = 0; i < gs.Count; i++)
        {
            var g = gs[i];
            g.transform.SetPositionAndRotation(new Vector3(Subjects[i].x, 0, 0), Quaternion.identity);
            var an = g.GetComponent<Animator>(); an.SetFloat("Speed", 0); an.Play("Boss_Locomotion", 0, 0);
            g.GetComponent<CapeChain>()?.ResetPose();
            g.GetComponent<CapeSpring>()?.ResetPose();
            var cr = g.GetComponent<CapeClothRig>();
            if (cr && cr.Cloth) cr.Cloth.ClearTransformMotion();
        }
    }

    static void Drive(List<GameObject> gs, float t, float dt)
    {
        var (speed, yaw) = Motion(t);
        foreach (var g in gs)
        {
            g.GetComponent<Animator>().SetFloat("Speed", speed);
            g.transform.rotation = Quaternion.Euler(0, g.transform.eulerAngles.y + yaw * dt, 0);
            g.transform.position += g.transform.forward * speed * dt;
        }
    }

    /// Play Mode: one composited video per view (back / side / front), the three subjects side by side.
    public static string Record(string view, string outDir)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var gs = Find();
        if (gs.Any(g => !g)) return "subjects missing";
        ResetAll(gs);
        Vector3 off = view == "back" ? new Vector3(0, 1.7f, -5.2f) : view == "side" ? new Vector3(5.2f, 1.7f, 0.6f) : new Vector3(0, 1.7f, 5.2f);
        var cams = new List<Camera>();
        for (int i = 0; i < gs.Count; i++)
        {
            var c = new GameObject("Cam" + i).AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 34; c.nearClipPlane = 0.1f; c.farClipPlane = 80;
            c.rect = new Rect(i / 3f, 0, 1 / 3f, 1); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.16f, 0.17f, 0.19f);
            var ud = c.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ud.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cams.Add(c);
        }
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        int frames = Mathf.RoundToInt(Length * Fps);
        DungeonSovereign.Dev.FrameRecorder.Begin(cams.ToArray(), outDir, frames, Fps, 1920, 720, i =>
        {
            float t = i / (float)Fps;
            if (i > 0) Drive(gs, t, 1f / Fps);
            for (int k = 0; k < gs.Count; k++)
            {
                // camera follows the subject's position, not its rotation (the turn is seen as a turn)
                Vector3 p = new Vector3(gs[k].transform.position.x, 0, gs[k].transform.position.z);
                cams[k].transform.SetPositionAndRotation(p + off, Quaternion.LookRotation(p + new Vector3(0, 1.15f, 0) - (p + off)));
            }
        });
        return $"recording {frames} frames -> {outDir}";
    }

    // ---- measurement (Play Mode): cape vertices in world space for each variant
    static Vector3[] CapeWorld(GameObject g, Mesh tmp)
    {
        var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.Contains("Cape"));
        var cloth = smr.GetComponent<Cloth>();
        if (cloth && cloth.enabled)
        {
            var v = cloth.vertices;                                  // cloth particles are in the root bone's space
            var m = (smr.rootBone ? smr.rootBone : smr.transform).localToWorldMatrix;
            return v.Select(p => m.MultiplyPoint3x4(p)).ToArray();
        }
        smr.BakeMesh(tmp, true);
        var tr = smr.transform; var mm = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
        return tmp.vertices.Select(p => mm.MultiplyPoint3x4(p)).ToArray();
    }

    static float InsideBody(Animator an, Vector3[] w)
    {
        var caps = CapeChain.DefaultBody();
        int inside = 0;
        foreach (var p in w)
            foreach (var c in caps)
            {
                var a = an.GetBoneTransform(c.from).position; var b = an.GetBoneTransform(c.to).position;
                Vector3 ab = b - a; float tt = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                if ((p - (a + ab * tt)).magnitude < c.radius - 0.03f) { inside++; break; }
            }
        return inside * 100f / Mathf.Max(1, w.Length);
    }

    static string J(object o) => o switch
    {
        string s => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"",
        float f => f.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
        int i => i.ToString(),
        IDictionary<string, object> d => "{" + string.Join(",", d.Select(kv => J(kv.Key) + ":" + J(kv.Value))) + "}",
        System.Collections.IEnumerable e => "[" + string.Join(",", e.Cast<object>().Select(J)) + "]",
        _ => "null",
    };

    public static async Task<string> Measure(string outJson)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var gs = Find();
        // no camera during the measurement: Unity Cloth pauses for invisible renderers, so keep every cape updating
        foreach (var g in gs) foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        Time.captureFramerate = Fps;
        ResetAll(gs);
        var tmp = new Mesh();
        int frames = Mathf.RoundToInt(Length * Fps);
        var hemIdx = new List<int[]>(); var rest = new List<Vector3>();
        var res = new Dictionary<string, object>();
        var per = gs.Select(_ => new Dictionary<string, (float max, float sum, int n, float pen)>()).ToList();
        var trace = gs.Select(_ => new List<float>()).ToList();
        var settle = new float[gs.Count];
        async Task NextFrame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
        for (int i = 0; i < frames; i++)
        {
            float t = i / (float)Fps;
            if (i > 0) Drive(gs, t, 1f / Fps);
            await NextFrame();
            for (int k = 0; k < gs.Count; k++)
            {
                var w = CapeWorld(gs[k], tmp);
                if (hemIdx.Count <= k)
                {
                    float lo = w.Min(p => p.y), hi = w.Max(p => p.y), cut = lo + (hi - lo) * 0.12f;
                    hemIdx.Add(Enumerable.Range(0, w.Length).Where(j => w[j].y <= cut).ToArray());
                    rest.Add(Vector3.zero);
                }
                Vector3 c = Vector3.zero; foreach (int j in hemIdx[k]) c += w[j]; c /= Mathf.Max(1, hemIdx[k].Length);
                Vector3 local = gs[k].transform.InverseTransformPoint(c);
                if (t >= 1.5f && t < 2f) rest[k] = local;                     // settled idle drape = reference
                if (t < 2f) continue;
                float dev = (local - rest[k]).magnitude;
                trace[k].Add(dev);
                string ph = Phase(t);
                per[k].TryGetValue(ph, out var acc);
                float pen = i % 5 == 0 ? InsideBody(gs[k].GetComponent<Animator>(), w) : 0f;
                per[k][ph] = (Mathf.Max(acc.max, dev), acc.sum + dev, acc.n + 1, Mathf.Max(acc.pen, pen));
                if (ph == "stop" || ph == "settle") { if (dev > 0.02f) settle[k] = t; }
            }
        }
        Time.captureFramerate = 0;
        // CPU cost: A and v2 measured by stepping the solver directly (component disabled); B from profiler markers
        var cost = new Dictionary<string, object>();
        foreach (var g in gs)
        {
            var chain = g.GetComponent<CapeChain>(); var spring = g.GetComponent<CapeSpring>();
            if (!chain && !spring) continue;
            if (chain) chain.enabled = false; if (spring) spring.enabled = false;
            var sw = Stopwatch.StartNew();
            for (int n = 0; n < 300; n++) { if (chain) chain.Step(1f / 30f); else spring.Step(1f / 30f); }
            sw.Stop();
            cost[g.name] = (float)(sw.Elapsed.TotalMilliseconds * 1000.0 / 300.0);
            if (chain) chain.enabled = true; if (spring) spring.enabled = true;
        }
        var handles = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
        Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
        var clothMarkers = handles.Select(h => Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h))
            .Where(d => d.Name.IndexOf("Cloth", System.StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        var recs = clothMarkers.Select(d => (d.Name, r: Unity.Profiling.ProfilerRecorder.StartNew(d.Category, d.Name, 90))).ToList();
        for (int n = 0; n < 90; n++) await NextFrame();
        foreach (var (name, r) in recs)
        {
            double sum = 0; int cnt = r.Count; for (int j = 0; j < cnt; j++) sum += r.GetSample(j).Value;
            cost["marker " + name + " (us/frame avg)"] = cnt > 0 ? (float)(sum / cnt / 1000.0) : -1f;
            r.Dispose();
        }
        for (int k = 0; k < gs.Count; k++)
        {
            var d = new Dictionary<string, object>();
            foreach (var kv in per[k]) d[kv.Key] = new Dictionary<string, object> { ["hem_dev_max_m"] = kv.Value.max, ["hem_dev_mean_m"] = kv.Value.sum / Mathf.Max(1, kv.Value.n), ["cape_verts_inside_body_pct_max"] = kv.Value.pen };
            d["settled_at_s"] = settle[k];
            d["hem_vertices"] = hemIdx[k].Length;
            d["trace_hem_dev_m"] = trace[k].Where((_, j) => j % 3 == 0).ToList();
            res[Subjects[k].tag] = d;
        }
        res["cpu_cost_us_per_frame"] = cost;
        res["motion"] = "idle 2 s; start + march 1.1 m/s 3.5 s; stop 1.5 s; turn 180 deg in 1.2 s; settle 2.8 s; 30 fps; reference = settled idle drape (t 1.5-2 s), hem = lowest 12 % of cape vertices";
        var json = J(res);
        File.WriteAllText(outJson, json, new UTF8Encoding(false));
        return json.Length > 5000 ? json.Substring(0, 5000) : json;
    }
}

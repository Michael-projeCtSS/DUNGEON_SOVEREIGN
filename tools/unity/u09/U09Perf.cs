using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Unity.Profiling;

// CP026 render cost of the modular hero (GD CP025 §3): N copies in Play Mode, Game view stats (batches, SetPass,
// triangles) and frame time. Editor numbers (ESTIMATE for a player build).
public static class U09Perf
{
    public static async Task<string> Run(string prefab, string outJson)
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        // one camera, nothing else in the scene but the catalog lights and floor (U09CAT scene)
        foreach (var c in Object.FindObjectsByType<Camera>()) Object.Destroy(c.gameObject);
        foreach (var a in Object.FindObjectsByType<Animator>()) Object.Destroy(a.transform.root.gameObject);
        var cam = new GameObject("PerfCam").AddComponent<Camera>(); cam.farClipPlane = 300;
        var root = new GameObject("PerfCrowd").transform;
        var sb = new StringBuilder("{\n \"prefab\": \"" + prefab + "\",\n \"note\": \"Editor Play Mode, Game view 1600x900, URP; ESTIMATE for a player build\",\n \"runs\": [\n");
        var rows = new System.Collections.Generic.List<string>();
        ProfilerRecorder Rec(string s) => ProfilerRecorder.StartNew(ProfilerCategory.Render, s);
        using var setpass = Rec("SetPass Calls Count"); using var draws = Rec("Draw Calls Count");
        using var tris = Rec("Triangles Count"); using var verts = Rec("Vertices Count");
        foreach (int n in new[] { 0, 1, 5, 10, 20, 40 })
        {
            foreach (Transform c in root) Object.Destroy(c.gameObject);
            await Task.Yield();
            int side = Mathf.CeilToInt(Mathf.Sqrt(n));
            for (int i = 0; i < n; i++) Object.Instantiate(p, new Vector3((i % side) * 1.8f, 0, (i / side) * 1.8f), Quaternion.Euler(0, 180, 0), root);
            var center = new Vector3((side - 1) * 0.9f, 1f, (side - 1) * 0.9f);
            cam.transform.SetPositionAndRotation(center + new Vector3(0, 4 + side, -6 - side * 1.6f), Quaternion.LookRotation(center - (center + new Vector3(0, 4 + side, -6 - side * 1.6f))));
            for (int k = 0; k < 30; k++) await Task.Yield();
            float t0 = Time.realtimeSinceStartup; int frames = 0;
            while (Time.realtimeSinceStartup - t0 < 3f) { await Task.Yield(); frames++; }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / frames;
            rows.Add(System.FormattableString.Invariant($"  {{\"count\": {n}, \"frame_ms\": {ms:0.0}, \"setpass\": {setpass.LastValue}, \"draw_calls\": {draws.LastValue}, \"triangles\": {tris.LastValue}, \"vertices\": {verts.LastValue}}}"));
        }
        Object.Destroy(root.gameObject);
        sb.Append(string.Join(",\n", rows)).Append("\n ]\n}\n");
        File.WriteAllText(outJson, sb.ToString());
        return sb.ToString();
    }
}

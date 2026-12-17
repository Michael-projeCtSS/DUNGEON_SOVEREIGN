// U09-CP057 modular hole audit (editor script; tools/unity/u09, copied to AgentScripts to run).
// For a prefab with ModularOutfit: bakes the body and every piece in the prefab pose, welds the body by position and
// finds its boundary edges for these states: naked (all body submeshes), each piece worn alone, all pieces worn.
// A boundary edge that the naked body does not have is an opening made by hiding covered submeshes; it is "covered"
// when its midpoint lies within TOL of a worn piece's triangles, otherwise it is a visible hole.
// Run: unity command ... script run --file AgentScripts/U09ModAudit.cs --entry U09ModAudit.Run --args '["<prefab>", "<out json>"]'
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using DungeonSovereign.Characters;

public static class U09ModAudit
{
    const float TOL = 0.02f, WELD = 1e-4f;

    struct Tri { public Vector3 a, b, c; }

    static List<Tri> Bake(Renderer r)
    {
        var m = new Mesh(); var list = new List<Tri>();
        if (r is SkinnedMeshRenderer s && s.sharedMesh) s.BakeMesh(m, true);
        else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) m = Object.Instantiate(mf.sharedMesh);
        else return list;
        var v = m.vertices; var t = m.triangles; var M = r.transform.localToWorldMatrix;
        // BakeMesh(.., true) returns the posed mesh in the renderer's local units: the full localToWorld applies (pieces x88)
        for (int i = 0; i < t.Length; i += 3) list.Add(new Tri { a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i + 1]]), c = M.MultiplyPoint3x4(v[t[i + 2]]) });
        Object.DestroyImmediate(m);
        return list;
    }

    static Vector3 Closest(Vector3 p, Tri t)
    {   // Ericson, Real-Time Collision Detection 5.1.5
        Vector3 a = t.a, b = t.b, c = t.c, ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
    }

    static bool Ray(Vector3 o, Vector3 d, Tri t, float maxT)
    {   // Moller-Trumbore, both faces
        Vector3 e1 = t.b - t.a, e2 = t.c - t.a, h = Vector3.Cross(d, e2); float a = Vector3.Dot(e1, h);
        if (Mathf.Abs(a) < 1e-9f) return false;
        float f = 1f / a; Vector3 s = o - t.a; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) return false;
        Vector3 q = Vector3.Cross(s, e1); float v = f * Vector3.Dot(d, q); if (v < 0 || u + v > 1) return false;
        float tt = f * Vector3.Dot(e2, q); return tt > 1e-4f && tt < maxT;
    }

    static Vector3[] cone;
    /// <summary>CP057 visibility test: every ray of a 60 deg cone around the outward normal hits a worn piece within RAYLEN.</summary>
    static bool Occluded(Vector3 p, Vector3 n, List<Tri> tris)
    {
        const float RAYLEN = 0.35f;
        if (cone == null)
        {
            var l = new List<Vector3> { Vector3.forward };
            for (int i = 0; i < 6; i++) l.Add(Quaternion.AngleAxis(i * 60f, Vector3.forward) * Quaternion.AngleAxis(30f, Vector3.right) * Vector3.forward);
            for (int i = 0; i < 6; i++) l.Add(Quaternion.AngleAxis(i * 60f + 30f, Vector3.forward) * Quaternion.AngleAxis(60f, Vector3.right) * Vector3.forward);
            cone = l.ToArray();
        }
        var near = tris.Where(t => { var mn = Vector3.Min(t.a, Vector3.Min(t.b, t.c)); var mx = Vector3.Max(t.a, Vector3.Max(t.b, t.c)); return (Vector3.Max(mn - p, Vector3.Max(Vector3.zero, p - mx))).magnitude < RAYLEN; }).ToList();
        if (near.Count == 0) return false;
        var rot = Quaternion.FromToRotation(Vector3.forward, n.normalized);
        var o = p + n.normalized * 0.002f;
        foreach (var c in cone) { var d = rot * c; if (!near.Any(t => Ray(o, d, t, RAYLEN))) return false; }
        return true;
    }

    static bool Covered(Vector3 p, List<Tri> tris)
    {
        foreach (var t in tris)
        {
            var mn = Vector3.Min(t.a, Vector3.Min(t.b, t.c)) - Vector3.one * TOL; var mx = Vector3.Max(t.a, Vector3.Max(t.b, t.c)) + Vector3.one * TOL;
            if (p.x < mn.x || p.y < mn.y || p.z < mn.z || p.x > mx.x || p.y > mx.y || p.z > mx.z) continue;
            if ((Closest(p, t) - p).sqrMagnitude <= TOL * TOL) return true;
        }
        return false;
    }

    public static string Run(string prefab, string outJson)
    {
        var culture = System.Threading.Thread.CurrentThread.CurrentCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // "0.02" in the json
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        try
        {
            var o = go.GetComponentInChildren<ModularOutfit>(true);
            if (!o || !o.body || !o.body.sharedMesh) return "no ModularOutfit body";
            var src = o.body.sharedMesh;
            var baked = new Mesh(); o.body.BakeMesh(baked, true);
            var M = o.body.transform.localToWorldMatrix;
            var wv = baked.vertices.Select(v => M.MultiplyPoint3x4(v)).ToArray();
            // weld by position
            var key = new Dictionary<Vector3Int, int>(); var weld = new int[wv.Length];
            for (int i = 0; i < wv.Length; i++)
            {
                var k = Vector3Int.RoundToInt(wv[i] / WELD);
                if (!key.TryGetValue(k, out var id)) { id = key.Count; key[k] = id; }
                weld[i] = id;
            }
            var wpos = new Vector3[key.Count]; for (int i = 0; i < wv.Length; i++) wpos[weld[i]] = wv[i];
            var bn = baked.normals; var wnrm = new Vector3[key.Count];
            for (int i = 0; i < wv.Length && i < bn.Length; i++) wnrm[weld[i]] += M.MultiplyVector(bn[i]).normalized;
            int lods = Mathf.Max(1, src.lodCount);
            var subTris = Enumerable.Range(0, src.subMeshCount).Select(s => lods > 1 ? src.GetTriangles(s, 0, true) : src.GetTriangles(s)).ToArray();
            HashSet<(int, int)> Boundary(IEnumerable<int> subs)
            {
                var cnt = new Dictionary<(int, int), int>();
                foreach (var s in subs)
                {
                    var t = subTris[s];
                    for (int i = 0; i < t.Length; i += 3)
                        for (int e = 0; e < 3; e++)
                        {
                            int a = weld[t[i + e]], b = weld[t[i + (e + 1) % 3]]; if (a == b) continue;
                            var k = a < b ? (a, b) : (b, a); cnt[k] = cnt.TryGetValue(k, out var n) ? n + 1 : 1;
                        }
                }
                return new HashSet<(int, int)>(cnt.Where(kv => kv.Value == 1).Select(kv => kv.Key));
            }
            var all = Enumerable.Range(0, src.subMeshCount).ToList();
            var naked = Boundary(all);
            var pieceTris = o.pieces.ToDictionary(p => p.id, p => p.renderer ? Bake(p.renderer) : new List<Tri>());
            float Len((int, int) e) => (wpos[e.Item1] - wpos[e.Item2]).magnitude;
            var rows = new List<string>(); int worstUncovered = 0, worstVisible = 0; float holeLenTotal = 0, visLenTotal = 0;
            void State(string name, List<ModularOutfit.Piece> worn)
            {
                var vis = ModularOutfit.VisibleSubmeshes(src.subMeshCount, worn.Select(p => new ModularOutfit.Piece { id = p.id, coveredSubmeshes = p.coveredSubmeshes, equipped = true }));
                var b = Boundary(vis); b.ExceptWith(naked);
                var cover = worn.SelectMany(p => pieceTris[p.id]).ToList();
                int unc = 0, hv = 0; float uncLen = 0, visLen = 0;
                foreach (var e in b)
                {
                    var mid = (wpos[e.Item1] + wpos[e.Item2]) * 0.5f;
                    if (Covered(mid, cover)) continue;
                    unc++; uncLen += Len(e);                                 // not within TOL of a piece (plate stands off)
                    if (!Occluded(mid, wnrm[e.Item1] + wnrm[e.Item2], cover)) { hv++; visLen += Len(e); }   // and seen from outside
                }
                worstUncovered = Mathf.Max(worstUncovered, unc); holeLenTotal += uncLen;
                rows.Add($"{{\"state\":\"{name}\",\"worn\":[{string.Join(",", worn.Select(p => "\"" + p.id + "\""))}],\"visible_submeshes\":{vis.Count},\"new_boundary_edges\":{b.Count},\"uncovered_edges\":{unc},\"uncovered_len_m\":{uncLen:0.000},\"visible_hole_edges\":{hv},\"visible_hole_len_m\":{visLen:0.000}}}"); worstVisible = Mathf.Max(worstVisible, hv); visLenTotal += visLen;
            }
            State("naked", new List<ModularOutfit.Piece>());
            foreach (var p in o.pieces) State("only:" + p.id, new List<ModularOutfit.Piece> { p });
            State("all", o.pieces.ToList());
            var json = $"{{\"prefab\":\"{prefab}\",\"body\":\"{src.name}\",\"submeshes\":{src.subMeshCount},\"pieces\":{o.pieces.Count},\"welded_verts\":{key.Count},\"naked_boundary_edges\":{naked.Count},\"naked_boundary_len_m\":{naked.Sum(Len):0.000},\"tol_m\":{TOL},\"worst_uncovered_edges\":{worstUncovered},\"uncovered_len_total_m\":{holeLenTotal:0.000},\"worst_visible_hole_edges\":{worstVisible},\"visible_hole_len_total_m\":{visLenTotal:0.000},\"states\":[\n{string.Join(",\n", rows)}]}}";
            Directory.CreateDirectory(Path.GetDirectoryName(outJson)); File.WriteAllText(outJson, json);
            Object.DestroyImmediate(baked);
            return $"{Path.GetFileName(prefab)}: pieces {o.pieces.Count} submeshes {src.subMeshCount} naked boundary {naked.Count} beyond {TOL} m {worstUncovered} / visible holes (worst state) {worstVisible} edges, {visLenTotal:0.000} m";
        }
        finally { Object.DestroyImmediate(go); System.Threading.Thread.CurrentThread.CurrentCulture = culture; }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U09 CP022 · automated repair of rigid regions on fused, auto-skinned characters (Meshy / mixamo rigs), on the skin
    /// weights only. The source FBX, bones, bind poses and avatar stay untouched: the result is a copy of the mesh with new
    /// weights, saved as its own asset and assigned to the prefab (reassigning the FBX mesh reverts it).
    ///   head      skull, face, fused helmet / crown: rigid to the head bone above the jaw line (lower in front: chin, beard),
    ///             with a smooth band into the neck; vertices driven mostly by the shoulders / arms are left alone
    ///   shoulders metal plates near the upper-arm joint (metal mask from the URP MetallicSmoothness texture, R = metallic):
    ///             each connected plate gets one averaged weight set, so it moves as a rigid piece between shoulder and arm
    ///             (a 50 % helper bone in effect) instead of stretching; two rings around a plate blend back to the skin
    /// This is the interim repair the equipment standard allows. Independent geometry stays the target for headgear.
    /// </summary>
    public static class RigidRegionRepair
    {
        public struct Options
        {
            public bool head, shoulders;
            public float metalThreshold;
            /// <summary>Crown-only head repair (CP023): the ramp starts crownStart head lengths above the head joint and ends crownWidth higher.
            /// Nothing below the ramp (face, jaw, neck, beard, braids) is touched; the CP022 full-skull band tore the jaw/neck seam and was withdrawn.</summary>
            public float crownStart, crownWidth;
            /// <summary>Shoulder plates: blend band (x body height / 1.8 m) and how far the plate weights move to the plate average (1 = rigid).</summary>
            public float plateBand, plateMix;
            /// <summary>Head mode 1 = crown-only ramp; 2 = whole skull rigid with a long neck gradient; 3 (CP023) = whole face rigid down to the jaw (0.45 head lengths below the joint), gradient only under the jaw and in the neck (neckLow head lengths below the neck joint),
            /// smoothed over the welded mesh graph (smoothIter passes) so no vertex jumps against its neighbours (no seams at collars or braids).</summary>
            public int headMode, smoothIter; public float neckLow;
            public static Options Default => new() { head = true, shoulders = true, metalThreshold = 0.5f, crownStart = 0.40f, crownWidth = 0.25f, plateBand = 0.07f, plateMix = 1f, headMode = 1, smoothIter = 20, neckLow = 0.3f };
        }

        public class Result
        {
            public BoneWeight[] weights;
            public int headVerts, headRigid, plates, plateVerts, ringVerts;
            public float headLen, metalShare;
            public bool headJointAtNeck;
            public bool[] plateMask;
            public string note = "";
        }

        // ---------- shared geometry helpers (also used by RigStrain) ----------
        public static Vector3[] BakeWorld(SkinnedMeshRenderer smr)
        {
            // Unity 6000.6: BakeMesh(m, false) returns vertices already in the renderer's world scale (verified against the
            // head bone height in CP022), so they only need the unscaled renderer TRS
            var m = new Mesh(); smr.BakeMesh(m, false);
            var tr = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = tr.MultiplyPoint3x4(v[i]);
            Object.DestroyImmediate(m); return v;
        }

        /// <summary>Union of vertices sharing a position (UV / normal seams split them).</summary>
        public static int[] Weld(Vector3[] v)
        {
            var map = new Dictionary<(long, long, long), int>(); var root = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var k = ((long)Mathf.Round(v[i].x * 1e5f), (long)Mathf.Round(v[i].y * 1e5f), (long)Mathf.Round(v[i].z * 1e5f));
                if (map.TryGetValue(k, out var r)) root[i] = r; else { map[k] = i; root[i] = i; }
            }
            return root;
        }

        public static List<int>[] Adjacency(int[] tris, int[] weld, int n)
        {
            var adj = new List<int>[n];
            for (int i = 0; i < n; i++) adj[i] = new List<int>(6);
            for (int t = 0; t < tris.Length; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = weld[tris[t + e]], b = weld[tris[t + (e + 1) % 3]];
                    if (a == b) continue;
                    adj[a].Add(b); adj[b].Add(a);
                }
            return adj;
        }

        static float Smooth(float a, float b, float x) { if (b == a) return x >= b ? 1 : 0; float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        static IEnumerable<(int b, float w)> Inf(BoneWeight w)
        {
            if (w.weight0 > 0) yield return (w.boneIndex0, w.weight0);
            if (w.weight1 > 0) yield return (w.boneIndex1, w.weight1);
            if (w.weight2 > 0) yield return (w.boneIndex2, w.weight2);
            if (w.weight3 > 0) yield return (w.boneIndex3, w.weight3);
        }

        static BoneWeight Pack(Dictionary<int, float> d)
        {
            var top = d.Where(kv => kv.Value > 1e-5f).OrderByDescending(kv => kv.Value).Take(4).ToArray();
            float s = top.Sum(kv => kv.Value); if (s <= 0) s = 1;
            var w = new BoneWeight();
            if (top.Length > 0) { w.boneIndex0 = top[0].Key; w.weight0 = top[0].Value / s; }
            if (top.Length > 1) { w.boneIndex1 = top[1].Key; w.weight1 = top[1].Value / s; }
            if (top.Length > 2) { w.boneIndex2 = top[2].Key; w.weight2 = top[2].Value / s; }
            if (top.Length > 3) { w.boneIndex3 = top[3].Key; w.weight3 = top[3].Value / s; }
            return w;
        }

        static bool Under(Transform t, Transform root) { for (; t; t = t.parent) if (t == root) return true; return false; }

        public static float HeadLength(Vector3[] v, Vector3 head, float bodyH)
        {
            float top = head.y;
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i]; if (p.y <= head.y) continue;
                float dx = p.x - head.x, dz = p.z - head.z;
                if (dx * dx + dz * dz < 0.0625f * bodyH * bodyH) top = Mathf.Max(top, p.y);
            }
            return Mathf.Max(top - head.y, 0.06f * bodyH);
        }

        /// <summary>
        /// Computes the repaired weights for an instance in its bind pose (Animator disabled). metal may be null.
        /// </summary>
        public static Result Compute(GameObject go, SkinnedMeshRenderer smr, Animator an, Texture2D metal, Options o)
        {
            var mesh = smr.sharedMesh; var res = new Result();
            var src = mesh.boneWeights; var W = (BoneWeight[])src.Clone(); bool[] plateMask = null;
            var v = BakeWorld(smr); int n = v.Length;
            var bones = smr.bones;
            Transform B(HumanBodyBones h) => an.GetBoneTransform(h);
            var head = B(HumanBodyBones.Head); var neck = B(HumanBodyBones.Neck) ? B(HumanBodyBones.Neck) : B(HumanBodyBones.UpperChest) ? B(HumanBodyBones.UpperChest) : B(HumanBodyBones.Chest);
            var lS = B(HumanBodyBones.LeftShoulder) ? B(HumanBodyBones.LeftShoulder) : B(HumanBodyBones.LeftUpperArm);
            var rS = B(HumanBodyBones.RightShoulder) ? B(HumanBodyBones.RightShoulder) : B(HumanBodyBones.RightUpperArm);
            var lA = B(HumanBodyBones.LeftUpperArm); var rA = B(HumanBodyBones.RightUpperArm);
            float lo = v.Min(p => p.y), hi = v.Max(p => p.y), H = hi - lo;
            var fwd = go.transform.forward; fwd.y = 0; fwd.Normalize();
            int headIdx = System.Array.IndexOf(bones, head);
            // extra per-head bones of multi-headed rigs (HeadL_twin / HeadR_twin) keep their own weights
            var headChain = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(i => bones[i] && Under(bones[i], head) && !bones[i].name.EndsWith("_twin")));
            var armChain = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(i => bones[i] && ((lS && Under(bones[i], lS)) || (rS && Under(bones[i], rS)))));
            float ArmShare(BoneWeight w) => Inf(w).Where(x => armChain.Contains(x.b)).Sum(x => x.w);
            // CP023 (GD review CP022, P0-2): Meshy auto-rigs weight the jaw and lower face to the clavicles (LeftShoulder / RightShoulder) and Spine1.
            // Protecting clavicle weights inside the head region kept the face anchored to the shoulders, so the head repair could never make the
            // face rigid. Head mode 3 protects only the real arm (upper arm and below).
            var upperArmChain = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(i => bones[i] && ((lA && Under(bones[i], lA)) || (rA && Under(bones[i], rA)))));
            float UpperArmShare(BoneWeight w) => Inf(w).Where(x => upperArmChain.Contains(x.b)).Sum(x => x.w);

            // ---------------- head ----------------
            if (o.head && head && neck && headIdx >= 0)
            {
                var pH = head.position; var pN = neck.position;
                float hl = HeadLength(v, pH, H); res.headLen = hl;
                // mode 3 covers the whole face: the nose and beard of a forward-set face lie beyond 0.75 head lengths from the joint
                float R = (o.headMode == 3 ? 1.1f : 0.75f) * hl;
                // some auto-rigs put the head joint on the neck joint (no neck length): the jaw line is then above the joint
                res.headJointAtNeck = pH.y - pN.y < 0.15f * hl;
                if (res.headJointAtNeck) res.note += "head joint at the neck joint (rig: move the head joint to the skull base); ";
                if (o.headMode == 2 || o.headMode == 3)
                {
                    // whole skull rigid, gradient over the neck, then Laplacian smoothing of the rigid share on the welded graph
                    float yHigh = pH.y - (o.headMode == 3 ? 0.45f : 0.05f) * hl + (res.headJointAtNeck ? 0.25f * hl : 0f), yLow = Mathf.Min(pN.y, yHigh - 0.3f * hl) - o.neckLow * hl;
                    var tf = new float[n]; var fixedTop = new bool[n];
                    for (int i = 0; i < n; i++)
                    {
                        var p = v[i]; if (p.y < yLow) continue;
                        var d = p - pH; d.y = 0; float tr = 1f - Smooth(R, 1.27f * R, d.magnitude); if (tr <= 0) continue;
                        tf[i] = Smooth(yLow, yHigh, p.y) * tr * (1f - Mathf.Clamp01(o.headMode == 3 ? UpperArmShare(src[i]) : ArmShare(src[i])));
                        // CP023: pin every fully rigid vertex. CP022 pinned only the crown (y > pH + 0.2 hl), so 20-150 smoothing passes drained the
                        // rigid share out of the face into the zero-weight neighbourhood and the "rigid skull" deformed the face (GD review CP022, P0-2).
                        fixedTop[i] = tf[i] >= 0.999f;
                    }
                    var tr2 = mesh.triangles; var wl = Weld(v); var ad = Adjacency(tr2, wl, n);
                    var root = new float[n]; for (int i = 0; i < n; i++) root[wl[i]] = Mathf.Max(root[wl[i]], tf[i]);
                    var fr = new bool[n]; for (int i = 0; i < n; i++) if (fixedTop[i]) fr[wl[i]] = true;
                    for (int it = 0; it < o.smoothIter; it++)
                    {
                        var nx = (float[])root.Clone();
                        for (int a = 0; a < n; a++)
                        {
                            if (wl[a] != a || fr[a] || ad[a].Count == 0) continue;
                            float sum = 0; foreach (var b in ad[a]) sum += root[b];
                            nx[a] = 0.5f * root[a] + 0.5f * sum / ad[a].Count;
                        }
                        root = nx;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        float t = root[wl[i]]; if (t <= 0.001f) continue;
                        res.headVerts++;
                        var dct = new Dictionary<int, float>();
                        foreach (var (b, w) in Inf(src[i])) { int k = headChain.Contains(b) ? headIdx : b; dct[k] = (dct.TryGetValue(k, out var x) ? x : 0) + w * (1 - t); }
                        dct[headIdx] = (dct.TryGetValue(headIdx, out var y3) ? y3 : 0) + t;
                        W[i] = Pack(dct); if (t >= 0.999f) res.headRigid++;
                    }
                }
                else
                {
                // crown-only: verts above the brow line move with the Head bone; below the ramp the source weights stay as they are
                float y0 = pH.y + o.crownStart * hl + (res.headJointAtNeck ? 0.25f * hl : 0f), y1 = y0 + Mathf.Max(0.05f, o.crownWidth) * hl;
                for (int i = 0; i < n; i++)
                {
                    var p = v[i]; if (p.y <= y0) continue;
                    var d = p - pH; d.y = 0; float r = d.magnitude;
                    float tr = 1f - Smooth(R, 1.27f * R, r); if (tr <= 0) continue;
                    float t = Smooth(y0, y1, p.y) * tr;
                    if (t <= 0) continue;
                    if (ArmShare(src[i]) > 0.5f) continue;
                    res.headVerts++;
                    var dct = new Dictionary<int, float>();
                    foreach (var (b, w) in Inf(src[i]))
                    {
                        int k = headChain.Contains(b) ? headIdx : b;
                        dct[k] = (dct.TryGetValue(k, out var x) ? x : 0) + w * (1 - t);
                    }
                    dct[headIdx] = (dct.TryGetValue(headIdx, out var y2) ? y2 : 0) + t;
                    W[i] = Pack(dct);
                    if (t >= 0.999f) res.headRigid++;
                }
                }
            }

            // ---------------- shoulder plates ----------------
            if (o.shoulders && lA && rA)
            {
                var uv = mesh.uv; var tris = mesh.triangles; var weld = Weld(v); var adj = Adjacency(tris, weld, n);
                float sw = Vector3.Distance(lA.position, rA.position); var center = (lA.position + rA.position) * 0.5f;
                var right = Vector3.Cross(Vector3.up, fwd).normalized;
                var mask = new bool[n]; int region = 0, metalCount = 0; plateMask = new bool[n];
                foreach (var (arm, sgn) in new[] { (lA, -1f), (rA, 1f) })
                {
                    var pA = arm.position;
                    for (int i = 0; i < n; i++)
                    {
                        var p = v[i];
                        // the plate sits on top of the shoulder: near the joint, not down the arm, not over the chest
                        if ((p - pA).magnitude > 0.5f * sw) continue;
                        if (p.y < pA.y - 0.10f * sw) continue;
                        if (Vector3.Dot(p - pA, right) * sgn > 0.30f * sw) continue;
                        if (Vector3.Dot(p - center, right) * sgn < 0.18f * sw) continue;
                        region++;
                        bool isMetal = metal && uv.Length == n && metal.GetPixelBilinear(uv[i].x, uv[i].y).r >= o.metalThreshold;
                        if (!isMetal || ArmShare(W[i]) < 0.1f) continue;
                        mask[i] = true; metalCount++;
                    }
                }
                res.metalShare = region > 0 ? (float)metalCount / region : 0;
                if (!metal) res.note += "no metallic texture; ";
                // components on the welded graph, restricted to the mask
                var comp = new int[n]; for (int i = 0; i < n; i++) comp[i] = -1;
                int nc = 0;
                // propagate mask over welded duplicates
                for (int i = 0; i < n; i++) if (mask[i]) mask[weld[i]] = true;
                for (int i = 0; i < n; i++) if (mask[weld[i]]) mask[i] = true;
                var members = new List<List<int>>();
                for (int s = 0; s < n; s++)
                {
                    if (weld[s] != s || !mask[s] || comp[s] >= 0) continue;
                    var list = new List<int>(); var st = new Stack<int>(); st.Push(s); comp[s] = nc;
                    while (st.Count > 0) { int a = st.Pop(); list.Add(a); foreach (var b in adj[a]) if (mask[b] && comp[b] < 0) { comp[b] = nc; st.Push(b); } }
                    members.Add(list); nc++;
                }
                var all = Enumerable.Range(0, n).ToArray();
                var byRoot = all.GroupBy(i => weld[i]).ToDictionary(g => g.Key, g => g.ToArray());
                foreach (var list in members)
                {
                    if (list.Count < 40) continue;
                    var acc = new Dictionary<int, float>();
                    foreach (var r0 in list) foreach (var i in byRoot[r0]) foreach (var (b, w) in Inf(W[i])) acc[b] = (acc.TryGetValue(b, out var x) ? x : 0) + w;
                    var pw = Pack(acc);
                    var inComp = new HashSet<int>(list);
                    float mix = Mathf.Clamp01(o.plateMix <= 0 ? 1f : o.plateMix);
                    foreach (var r0 in list) foreach (var i in byRoot[r0])
                    {
                        if (mix >= 0.999f) { W[i] = pw; continue; }
                        var dm = new Dictionary<int, float>();
                        foreach (var (b, w) in Inf(W[i])) dm[b] = (dm.TryGetValue(b, out var x) ? x : 0) + w * (1 - mix);
                        foreach (var (b, w) in Inf(pw)) dm[b] = (dm.TryGetValue(b, out var x) ? x : 0) + w * mix;
                        W[i] = Pack(dm);
                    }
                    res.plates++; res.plateVerts += list.Count;
                    // blend band measured in metres along the surface (a ring count is ~1 cm on a 100k mesh)
                    float band = (o.plateBand > 0 ? o.plateBand : 0.07f) * H / 1.8f;
                    var dist = new Dictionary<int, float>(); var pq = new SortedSet<(float, int)>();
                    foreach (var r0 in list) foreach (var b in adj[r0]) if (!inComp.Contains(b) && !mask[b])
                    { float d0 = (v[b] - v[r0]).magnitude; if (!dist.TryGetValue(b, out var x) || d0 < x) { if (dist.ContainsKey(b)) pq.Remove((x, b)); dist[b] = d0; pq.Add((d0, b)); } }
                    while (pq.Count > 0)
                    {
                        var (d, a2) = pq.Min; pq.Remove(pq.Min);
                        foreach (var b in adj[a2])
                        {
                            if (inComp.Contains(b) || mask[b]) continue;
                            float nd = d + (v[b] - v[a2]).magnitude; if (nd > band) continue;
                            if (!dist.TryGetValue(b, out var x) || nd < x) { if (dist.ContainsKey(b)) pq.Remove((x, b)); dist[b] = nd; pq.Add((nd, b)); }
                        }
                    }
                    foreach (var kv in dist)
                    {
                        float k = (1f - Smooth(0, band, kv.Value)) * mix;
                        foreach (var i in byRoot[kv.Key])
                        {
                            var d = new Dictionary<int, float>();
                            foreach (var (b, w) in Inf(W[i])) d[b] = (d.TryGetValue(b, out var x) ? x : 0) + w * (1 - k);
                            foreach (var (b, w) in Inf(pw)) d[b] = (d.TryGetValue(b, out var x) ? x : 0) + w * k;
                            W[i] = Pack(d); res.ringVerts++;
                        }
                    }
                    foreach (var r0 in list) foreach (var i in byRoot[r0]) plateMask[i] = true;
                }
            }
            res.weights = W; res.plateMask = plateMask;
            return res;
        }

        /// <summary>Reads a texture file from disk as a readable copy (the imported asset is not readable).</summary>
        public static Texture2D ReadableCopy(Texture tex)
        {
            if (!tex) return null;
            var path = AssetDatabase.GetAssetPath(tex); if (string.IsNullOrEmpty(path)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            t.LoadImage(System.IO.File.ReadAllBytes(path)); t.wrapMode = TextureWrapMode.Repeat; return t;
        }
    }

    /// <summary>
    /// Edge-strain probe (game skinning, Unity): p95 of |len/len0 - 1| per zone, worst of two head poses
    /// (A: neck yaw 15, head yaw 40 + pitch 25 down; B: neck yaw -10, head yaw -30 + pitch 20 up) and two arm poses (lowered 50 / raised 40).
    /// CP023: zones are reported separately so that a better crown cannot hide a torn face, jaw, throat or nape (GD review CP022).
    /// </summary>
    public static class RigStrain
    {
        public class Metrics
        {
            public float crownP95, headP95, faceP95, faceUpperP95, faceLowerP95, throatP95, napeP95, shoulderP95, shoulderRestP95, plateP95;
            public int crownEdges, headEdges, shoulderEdges, plateEdges;
            public static readonly string[] Zones = { "crown", "face_upper", "face_lower", "throat", "nape", "head", "shoulder_rest", "plate" };
            public float Zone(string z) => z switch
            {
                "crown" => crownP95, "face_upper" => faceUpperP95, "face_lower" => faceLowerP95, "throat" => throatP95, "nape" => napeP95,
                "head" => headP95, "shoulder_rest" => shoulderRestP95, "plate" => plateP95, "face" => faceP95, "shoulder" => shoulderP95, _ => 0
            };
        }

        static float P95(List<float> s) { if (s.Count == 0) return 0; s.Sort(); return s[(int)(s.Count * 0.95f)]; }

        /// <summary>No-hidden-regression rule: a zone is worse when after > before * (1 + rel) + abs.</summary>
        public static List<string> Worse(Metrics before, Metrics after, IEnumerable<string> zones, float rel = 0.10f, float abs = 0.01f)
            => zones.Where(z => after.Zone(z) > before.Zone(z) * (1 + rel) + abs).ToList();

        public static Metrics Measure(GameObject go, SkinnedMeshRenderer smr, Animator an, bool[] plate = null)
        {
            var m = new Metrics(); var tris = smr.sharedMesh.triangles;
            Transform B(HumanBodyBones h) => an.GetBoneTransform(h);
            var head = B(HumanBodyBones.Head); var neck = B(HumanBodyBones.Neck);
            var rest = RigidRegionRepair.BakeWorld(smr); int n = rest.Length;
            float lo = rest.Min(p => p.y), hi = rest.Max(p => p.y), H = hi - lo;
            var fwd = go.transform.forward; var right = go.transform.right;
            var edges = new HashSet<(int, int)>();
            for (int t = 0; t < tris.Length; t += 3) for (int e = 0; e < 3; e++) { int a = tris[t + e], b = tris[t + (e + 1) % 3]; edges.Add(a < b ? (a, b) : (b, a)); }
            List<float> Strain(Vector3[] posed, System.Func<int, bool> sel)
            {
                var o = new List<float>();
                foreach (var (a, b) in edges) { if (!sel(a) || !sel(b)) continue; float l0 = (rest[a] - rest[b]).magnitude; if (l0 < 1e-6f) continue; o.Add(Mathf.Abs((posed[a] - posed[b]).magnitude / l0 - 1)); }
                return o;
            }
            if (head && neck)
            {
                var pH = head.position; float hl = RigidRegionRepair.HeadLength(rest, pH, H);
                float R = 0.75f * hl;
                var f0 = go.transform.forward;
                float Fz(int i) => Vector3.Dot(rest[i] - pH, f0);
                float Rh(int i) { var d = rest[i] - pH; d.y = 0; return d.magnitude; }
                float Y(int i) => rest[i].y - pH.y;
                bool HeadSel(int i) => Y(i) > -0.10f * hl && Rh(i) < R;
                bool CrownSel(int i) => HeadSel(i) && Y(i) > 0.35f * hl;
                bool FaceSel(int i) => Fz(i) > 0.15f * hl && Rh(i) < 1.1f * hl && Y(i) > -1.0f * hl && Y(i) < 0.1f * hl;   // CP022 definition
                bool UpperSel(int i) => Fz(i) > 0.15f * hl && Rh(i) < 1.1f * hl && Y(i) >= -0.05f * hl && Y(i) < 0.35f * hl;
                bool LowerSel(int i) => Fz(i) > 0.15f * hl && Rh(i) < 1.1f * hl && Y(i) >= -0.45f * hl && Y(i) < -0.05f * hl;
                bool ThroatSel(int i) => Fz(i) > 0f && Rh(i) < 1.1f * hl && Y(i) >= -1.0f * hl && Y(i) < -0.45f * hl;
                bool NapeSel(int i) => Fz(i) < 0f && Rh(i) < 1.1f * hl && Y(i) >= -0.8f * hl && Y(i) < 0.1f * hl;
                var hr = head.rotation; var nr = neck.rotation;
                foreach (var (ny, hy, hp) in new[] { (15f, 40f, 25f), (-10f, -30f, -20f) })
                {
                    neck.rotation = Quaternion.AngleAxis(ny, Vector3.up) * nr;
                    head.rotation = Quaternion.AngleAxis(hp, right) * Quaternion.AngleAxis(hy, Vector3.up) * hr;
                    var posed = RigidRegionRepair.BakeWorld(smr);
                    neck.rotation = nr; head.rotation = hr;
                    var hs = Strain(posed, HeadSel); var cs = Strain(posed, CrownSel);
                    m.headEdges = Mathf.Max(m.headEdges, hs.Count); m.crownEdges = Mathf.Max(m.crownEdges, cs.Count);
                    m.headP95 = Mathf.Max(m.headP95, P95(hs)); m.crownP95 = Mathf.Max(m.crownP95, P95(cs));
                    m.faceP95 = Mathf.Max(m.faceP95, P95(Strain(posed, FaceSel)));
                    m.faceUpperP95 = Mathf.Max(m.faceUpperP95, P95(Strain(posed, UpperSel)));
                    m.faceLowerP95 = Mathf.Max(m.faceLowerP95, P95(Strain(posed, LowerSel)));
                    m.throatP95 = Mathf.Max(m.throatP95, P95(Strain(posed, ThroatSel)));
                    m.napeP95 = Mathf.Max(m.napeP95, P95(Strain(posed, NapeSel)));
                }
            }
            var lA = B(HumanBodyBones.LeftUpperArm); var rA = B(HumanBodyBones.RightUpperArm);
            if (lA && rA)
            {
                float worst = 0, pw = 0, rw = 0; int cnt = 0, pc = 0;
                foreach (var (arm, sgn) in new[] { (lA, 1f), (rA, -1f) })
                {
                    var pA = arm.position;
                    bool Sel(int i) { var p = rest[i]; return (p - pA).magnitude < 0.20f * H / 1.8f && p.y > pA.y - 0.06f * H / 1.8f; }
                    foreach (var ang in new[] { 50f, -40f })
                    {
                        var r0 = arm.rotation;
                        arm.rotation = Quaternion.AngleAxis(ang * sgn, fwd) * arm.rotation;
                        var posed = RigidRegionRepair.BakeWorld(smr); arm.rotation = r0;
                        var s = Strain(posed, Sel); cnt = Mathf.Max(cnt, s.Count); worst = Mathf.Max(worst, P95(s));
                        rw = Mathf.Max(rw, P95(Strain(posed, i => Sel(i) && (plate == null || !plate[i]))));
                        if (plate != null) { var ps = Strain(posed, i => plate[i] && Sel(i)); pc = Mathf.Max(pc, ps.Count); pw = Mathf.Max(pw, P95(ps)); }
                    }
                }
                m.shoulderP95 = worst; m.shoulderEdges = cnt; m.plateP95 = pw; m.plateEdges = pc; m.shoulderRestP95 = rw;
            }
            return m;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Architect.View;

/// CP029 · world graphics fix (deterministic; recipe after any rebuild of the necropolis: Textures(), Geometry(true) ×3,
/// Separate(true) until it reports 0 pairs or stops improving):
///  Textures(): NecroKit normal maps were imported as Default + sRGB (gamma-bent normals → wrong, shimmering
///              highlights), metallic/smoothness maps as sRGB. Fix import types, linear data, anisotropy 16 on
///              floors/stone/trim (grazing 2.5D view).
///  Geometry(apply): z-fighting causes in the scene itself —
///    A) co-located duplicate modules (same mesh, same bounds, only rotated: piers at shared bay corners, doubled
///       vault segments) → the duplicate is removed;
///    B) coplanar faces of different renderers (Δd < 2 mm, same facing, overlapping triangles) → the subordinate
///       renderer (smaller face; never a staircase) is inset by 1.5 cm: scaled if it conflicts on both sides of
///       an axis, otherwise moved inward along the normal.
public static class U09WorldFix
{
    const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity";
    const float Inset = 0.013f;   // not a round number: the kit's own offsets are whole centimetres
    class Face { public Renderer r; public Vector3 n; public float d; public Bounds b; public float area; public List<Vector3> tris = new(); }

    public static string Textures()
    {
        var sb = new StringBuilder(); int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/DungeonSovereign/Art/Environment/NecroKit/Textures" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (!imp) continue;
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            bool normal = name.EndsWith("_Normal"), ms = name.EndsWith("_MS");
            bool grazing = name.Contains("Floor") || name.Contains("Stone") || name.Contains("Trim") || name.Contains("Marble");
            int aniso = grazing ? 16 : 8;
            bool changed = false;
            if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; changed = true; }
            if ((normal || ms) && imp.sRGBTexture) { imp.sRGBTexture = false; changed = true; }
            if (imp.anisoLevel != aniso) { imp.anisoLevel = aniso; changed = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; changed = true; }
            if (changed) { imp.SaveAndReimport(); n++; sb.Append($"{name}(normal {normal}, ms {ms}, aniso {aniso}) "); }
        }
        return $"{n} textures fixed: {sb}";
    }

    public static string Geometry(bool apply)
    {
        EditorSceneManager.OpenScene(Scene);
        var sb = new StringBuilder();
        var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.GetComponent<MeshFilter>()?.sharedMesh).ToList();

        // A) co-located duplicates
        var groups = rends.GroupBy(r => (r.GetComponent<MeshFilter>().sharedMesh, Vector3Int.RoundToInt(r.bounds.center * 100), Vector3Int.RoundToInt(r.bounds.size * 100))).Where(g => g.Count() > 1).ToList();
        int removed = 0;
        foreach (var g in groups)
            foreach (var r in g.Skip(1))
            {
                sb.AppendLine($"DUP  {Path(r)} == {Path(g.First())}");
                removed++;
                if (!apply) continue;
                rends.Remove(r);
                if (r.transform.childCount == 0) Object.DestroyImmediate(r.gameObject);
                else { r.enabled = false; foreach (var c in r.GetComponents<Collider>()) c.enabled = false; }
            }
        if (!apply) { var gone = new HashSet<Renderer>(groups.SelectMany(g => g.Skip(1))); rends = rends.Where(r => !gone.Contains(r)).ToList(); }

        var faces = Faces(rends);
        // One graph of exactly coplanar (Δd < 2 mm) and near-coplanar (< 12 mm) overlapping faces. Levels by greedy
        // colouring (staircases first, then the biggest surfaces stay at level 0). A renderer at level L moves by
        // L × 2 cm on each face it shares with a lower-level neighbour, always in the direction that increases the
        // separation: exact pairs are inset (−n), a near pair's front face moves forward (+n), its back face back (−n).
        // Two-sided conflicts on one axis become a centred scale inset. Single pass — no iteration, no drift.
        var edges = new List<(Renderer a, Renderer b, Vector3 n, float gap)>();      // a lies behind b (or equal)
        var faceArea = new Dictionary<Renderer, float>();
        int pairs = 0; float total = 0;
        foreach (var g in faces.GroupBy(f => (Mathf.RoundToInt(f.n.x * 20), Mathf.RoundToInt(f.n.y * 20), Mathf.RoundToInt(f.n.z * 20))))
        {
            var list = g.OrderBy(f => f.d).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count && list[j].d - list[i].d < 0.012f; j++)
                {
                    var A = list[i]; var B = list[j];
                    if (A.r == B.r) continue;
                    var ib = Intersect(A.b, B.b, 0.01f); if (ib == null) continue;
                    float ov = Covered(A, B, ib.Value); if (ov < 0.1f) continue;
                    pairs++; total += ov;
                    edges.Add((A.r, B.r, A.n, B.d - A.d));
                }
        }
        foreach (var f in faces) faceArea[f.r] = faceArea.TryGetValue(f.r, out var x) ? x + f.area : f.area;
        var nodes = edges.SelectMany(e => new[] { e.a, e.b }).Distinct()
            .OrderBy(r => Stairs(r) ? 0 : 1).ThenByDescending(r => Mathf.Round(faceArea[r] * 10)).ThenBy(Order).ToList();
        var adj = nodes.ToDictionary(r => r, r => new List<(Renderer o, Vector3 dir)>());
        foreach (var e in edges)
        {
            bool exact = e.gap < 0.002f;
            adj[e.a].Add((e.b, -e.n));                   // a (behind) moves back
            adj[e.b].Add((e.a, exact ? -e.n : e.n));     // b moves forward unless exactly coplanar (then inset)
        }
        var level = new Dictionary<Renderer, int>();
        foreach (var r in nodes)
        {
            var used = new HashSet<int>(adj[r].Where(o => level.ContainsKey(o.o)).Select(o => level[o.o]));
            int L = 0; while (used.Contains(L)) L++;
            level[r] = L;
        }
        int moved = 0;
        foreach (var r in nodes.Where(r => level[r] > 0).OrderBy(Path))
        {
            var dirs = new List<Vector3>();
            foreach (var (o, dir) in adj[r]) if (level[o] < level[r] && !dirs.Any(x => Vector3.Dot(x, dir) > 0.99f)) dirs.Add(dir);
            if (dirs.Count == 0) continue;
            moved++;
            sb.AppendLine($"MOVE L{level[r]} {Path(r)} dirs {string.Join(" ", dirs.Select(n => n.ToString("F1")))}");
            if (apply) InsetRenderer(r.transform, r, dirs, Inset * level[r]);
        }
        int gapMoved = edges.Count(e => e.gap >= 0.002f);
        sb.Insert(0, $"pairs {pairs} ({total:0} m², near-coplanar {gapMoved}), {nodes.Count} renderers in conflict, levels max {(level.Count > 0 ? level.Values.Max() : 0)}, moved {moved}\n");
        if (apply) { EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
        File.WriteAllText("../../.local/cp029_worldfix.txt", sb.ToString());
        return $"apply {apply}: duplicates {removed} ({groups.Count} groups), coplanar pairs {pairs} ({total:0} m²), inset renderers {moved}, near-coplanar {gapMoved}, max level {(level.Count > 0 ? level.Values.Max() : 0)}";
    }

    /// CP029 light grade: the necropolis was lit almost only in saturated blue, with +1.15…+1.3 EV post exposure and
    /// bloom 1.3–1.9 → blue cast and blown highlights. Architectural lights are desaturated (soul/crystal VFX lights
    /// keep their colour), exposure −0.45 EV, bloom ×0.55 with a higher threshold, room ambient and fog toward a
    /// neutral cool grey, warm braziers doubled for warm/cool contrast, camera near plane 0.3 → 1.0 m.
    /// Idempotent: a marker on the scene root stops a second application.
    public static string Lighting()
    {
        EditorSceneManager.OpenScene(Scene);
        var sb = new StringBuilder();
        if (GameObject.Find("CP029_LightGrade")) return "already graded";
        string[] vfx = { "SoulFire", "Crystal", "CrownFire", "Colossus_Rim", "DS_ColdRim", "Gate_Glow" };
        int n = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            Undo.RecordObject(l, "grade");
            Color.RGBToHSV(l.color, out var h, out var sat, out var v);
            if ((l.name.Contains("Brazier") || l.name.Contains("Torch")) && !(h > 0.45f && h < 0.8f)) { l.intensity *= 2f; n++; continue; }   // warm fire only, not soul braziers
            bool blue = h > 0.5f && h < 0.75f;
            if (!blue) continue;
            if (vfx.Any(x => l.name.Contains(x))) { if (l.name.Contains("Gate_Glow")) l.intensity *= 0.6f; else { l.color = Color.HSVToRGB(h, sat * 0.6f, v); l.intensity *= 0.75f; } continue; }
            l.color = Color.HSVToRGB(h, sat * 0.45f, v);
            l.intensity *= 0.85f; n++;
        }
        sb.Append($"lights {n}; ");
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        if (w)
        {
            Undo.RecordObject(w, "grade");
            foreach (var r in w.rooms) { r.ambient = Neutral(r.ambient, 0.5f, 0.88f); r.fog = Neutral(r.fog, 0.5f, 0.9f); }
            EditorUtility.SetDirty(w);
            sb.Append($"rooms {w.rooms.Count}; ");
        }
        foreach (var vol in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
        {
            var prof = vol.sharedProfile; if (!prof) continue;
            if (prof.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.value -= 0.25f; ca.contrast.value += 4f; }
            if (prof.TryGet<Bloom>(out var bl)) { bl.intensity.value *= 0.55f; bl.threshold.value = 1.1f; }
            EditorUtility.SetDirty(prof);
            sb.Append($"{prof.name} ");
        }
        var cam = Camera.main; if (cam) { Undo.RecordObject(cam, "grade"); cam.nearClipPlane = 1.0f; }
        new GameObject("CP029_LightGrade").tag = "EditorOnly";
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return sb.ToString();
    }

    /// Delta from the first CP029 grade (−0.45 EV, VFX lights untouched) to the final one (−0.25 EV, soul/crystal light
    /// colours 40 % less saturated and −25 %): with correct normal maps the floors finally catch light, and the twenty
    /// blue crown-fire lights flooded the Great Hall.
    public static string LightingDelta()
    {
        EditorSceneManager.OpenScene(Scene);
        if (GameObject.Find("CP029_LightGrade_b")) return "already";
        string[] vfx = { "SoulFire", "Crystal", "CrownFire", "Colossus_Rim", "DS_ColdRim" };
        int n = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (!vfx.Any(x => l.name.Contains(x))) continue;
            Color.RGBToHSV(l.color, out var h, out var sat, out var v);
            if (!(h > 0.45f && h < 0.8f)) continue;
            Undo.RecordObject(l, "grade b"); l.color = Color.HSVToRGB(h, sat * 0.6f, v); l.intensity *= 0.75f; n++;
        }
        foreach (var vol in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            if (vol.sharedProfile && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.value += 0.2f; EditorUtility.SetDirty(vol.sharedProfile); }
        new GameObject("CP029_LightGrade_b").tag = "EditorOnly";
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return $"vfx lights {n}";
    }

    /// The Great Hall — the representative combat hall — relit for correct normal maps (absolute values, re-runnable):
    /// a neutral key/fill from the vault, warm flame light at every brazier, the soul fire kept as a cool accent.
    public static string HallRelight()
    {
        EditorSceneManager.OpenScene(Scene);
        var hall = new Bounds(new Vector3(0, 10, 76), new Vector3(60, 40, 76));
        int n = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (!hall.Contains(l.transform.position)) continue;
            Undo.RecordObject(l, "hall");
            if (l.name.StartsWith("Hall_Fill")) { l.color = new Color(0.82f, 0.83f, 0.86f); l.intensity = 170f; l.range = 52f; n++; }
            else if (l.name == "Brazier") { l.color = new Color(0.62f, 0.77f, 0.91f); l.intensity = 28f; l.range = 14f; n++; }
            else if (l.name == "Light" && l.color.r > l.color.b) { l.color = new Color(1f, 0.62f, 0.32f); l.intensity = 14f; l.range = 12f; n++; }
        }
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        var room = w ? w.rooms.FirstOrDefault(r => r.name == "Wielka Hala") : null;
        if (room != null) { Undo.RecordObject(w, "hall"); room.ambient = new Color(0.30f, 0.31f, 0.35f); room.fog = new Color(0.10f, 0.11f, 0.13f); EditorUtility.SetDirty(w); }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return $"hall lights {n}, ambient {(room != null)}";
    }

    static Color Neutral(Color c, float satScale, float valScale)
    {
        Color.RGBToHSV(c, out var h, out var s, out var v);
        return Color.HSVToRGB(h, s * satScale, v * valScale);
    }

    static List<Face> Faces(List<MeshRenderer> rends)
    {
        var faces = new List<Face>();
        foreach (var r in rends)
        {
            var m = r.GetComponent<MeshFilter>().sharedMesh; if (!m.isReadable) continue;
            var v = m.vertices; var t = m.triangles; var M = r.transform.localToWorldMatrix;
            var planes = new Dictionary<(int, int, int, int), Face>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i + 1]]), c = M.MultiplyPoint3x4(v[t[i + 2]]);
                var cr = Vector3.Cross(b - a, c - a); float area = cr.magnitude * 0.5f;
                if (area < 0.02f) continue;
                var n = cr.normalized; float d = Vector3.Dot(n, a);
                var key = (Mathf.RoundToInt(n.x * 50), Mathf.RoundToInt(n.y * 50), Mathf.RoundToInt(n.z * 50), Mathf.RoundToInt(d * 50));
                var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(c);
                if (!planes.TryGetValue(key, out var p)) planes[key] = p = new Face { r = r, n = n, d = d, b = tb };
                p.b.Encapsulate(tb); p.area += area; p.tris.Add(a); p.tris.Add(b); p.tris.Add(c);
            }
            foreach (var p in planes.Values) if (p.area > 0.25f && p.n.y > -0.9f) faces.Add(p);   // down-facing faces are never seen from the 2.5D camera
        }
        return faces;
    }

    static List<MeshRenderer> Renderers() => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)
        .Where(r => r.enabled && r.gameObject.activeInHierarchy && r.GetComponent<MeshFilter>()?.sharedMesh).ToList();

    /// Final sweep after Geometry(): every remaining overlapping pair closer than 12 mm is separated to 2 cm by moving
    /// the face that lies behind further back (a staircase never moves — its partner moves forward instead). Moves
    /// are accumulated as the maximum per direction and applied once; re-run until it reports 0.
    /// Same module placed twice in (almost) the same volume — mirrored walls, doubled balustrades. Bounds IoU > 0.8 with
    /// the same mesh → the later one in the hierarchy is removed.
    public static string Overlapping(bool apply)
    {
        EditorSceneManager.OpenScene(Scene);
        var rends = Renderers().OrderBy(Order).ToList();
        var gone = new HashSet<Renderer>(); var sb = new StringBuilder();
        foreach (var g in rends.GroupBy(r => r.GetComponent<MeshFilter>().sharedMesh))
        {
            var l = g.ToList();
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    if (gone.Contains(l[i]) || gone.Contains(l[j])) continue;
                    var a = l[i].bounds; var b = l[j].bounds;
                    var ib = Intersect(a, b, 0); if (ib == null) continue;
                    float vi = Vol(ib.Value), iou = vi / (Vol(a) + Vol(b) - vi + 1e-6f);
                    if (iou < 0.8f) continue;
                    gone.Add(l[j]); sb.AppendLine($"OVERLAP {Path(l[j])} ≈ {Path(l[i])} IoU {iou:0.00}");
                }
        }
        if (apply)
        {
            foreach (var r in gone) { if (r.transform.childCount == 0) Object.DestroyImmediate(r.gameObject); else { r.enabled = false; foreach (var c in r.GetComponents<Collider>()) c.enabled = false; } }
            if (gone.Count > 0) { EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
        }
        File.WriteAllText("../../.local/cp029_overlapping.txt", sb.ToString());
        return $"apply {apply}: {gone.Count} overlapping duplicates";
    }

    static float Vol(Bounds b) => Mathf.Max(b.size.x, 0.01f) * Mathf.Max(b.size.y, 0.01f) * Mathf.Max(b.size.z, 0.01f);

    public static string Separate(bool apply)
    {
        EditorSceneManager.OpenScene(Scene);
        var faces = Faces(Renderers());
        var pushes = new Dictionary<Renderer, List<(Vector3 n, float d)>>();
        void Push(Renderer r, Vector3 n, float d)
        {
            if (!pushes.TryGetValue(r, out var l)) pushes[r] = l = new List<(Vector3, float)>();
            int k = l.FindIndex(x => Vector3.Dot(x.n, n) > 0.99f);
            if (k < 0) l.Add((n, d)); else if (d > l[k].d) l[k] = (n, d);
        }
        int pairs = 0; float total = 0;
        foreach (var g in faces.GroupBy(f => (Mathf.RoundToInt(f.n.x * 20), Mathf.RoundToInt(f.n.y * 20), Mathf.RoundToInt(f.n.z * 20))))
        {
            var list = g.OrderBy(f => f.d).ThenBy(f => Order(f.r)).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count && list[j].d - list[i].d < 0.012f; j++)
                {
                    var A = list[i]; var B = list[j];
                    if (A.r == B.r) continue;
                    if (A.r.name.Contains("Vault") && B.r.name.Contains("Vault")) continue;   // interpenetrating curved vaults: hidden over the party by the fader; sliding them only drifts the roof
                    var ib = Intersect(A.b, B.b, 0.01f); if (ib == null) continue;
                    float ov = Covered(A, B, ib.Value); if (ov < 0.1f) continue;
                    pairs++; total += ov;
                    float push = 0.02f - (B.d - A.d);
                    if (!Stairs(A.r)) Push(A.r, -A.n, push); else Push(B.r, B.n, push);
                }
        }
        var sb = new StringBuilder($"separate: pairs {pairs} ({total:0} m²) → {pushes.Count} renderers\n");
        foreach (var kv in pushes.OrderBy(k => Path(k.Key)))
        {
            var delta = Vector3.zero; foreach (var (n, d) in kv.Value) delta += n * d;
            sb.AppendLine($"SEP  {Path(kv.Key)} move {delta * 100:F1} cm");
            if (apply) { Undo.RecordObject(kv.Key.transform, "separate"); kv.Key.transform.position += delta; }
        }
        if (apply && pushes.Count > 0) { EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
        File.WriteAllText("../../.local/cp029_separate.txt", sb.ToString());
        return $"apply {apply}: pairs {pairs} ({total:0} m²), moved {pushes.Count}";
    }

    static bool Stairs(Renderer r) => r.name.StartsWith("PF_NK_Stairs");

    static Face Subordinate(Face A, Face B)
    {
        if (Stairs(A.r) != Stairs(B.r)) return Stairs(A.r) ? B : A;
        if (Mathf.Abs(A.area - B.area) > 0.05f * Mathf.Max(A.area, B.area)) return A.area < B.area ? A : B;
        return string.CompareOrdinal(Order(A.r), Order(B.r)) > 0 ? A : B;   // deterministic tie-break: later in hierarchy
    }

    static string Order(Renderer r)
    {
        var t = r.transform; var s = "";
        while (t) { s = t.GetSiblingIndex().ToString("D5") + "." + s; t = t.parent; }
        return s;
    }

    static void InsetRenderer(Transform t, Renderer r, List<Vector3> normals, float inset)
    {
        Undo.RecordObject(t, "CP029 inset");
        var free = new List<Vector3>(normals);
        for (int a = 0; a < 3; a++)
        {
            var axis = Vector3.zero; axis[a] = 1;
            bool plus = free.Any(n => Vector3.Dot(n, axis) > 0.99f), minus = free.Any(n => Vector3.Dot(n, axis) < -0.99f);
            if (!(plus && minus)) continue;
            free.RemoveAll(n => Mathf.Abs(Vector3.Dot(n, axis)) > 0.99f);
            float ext = r.bounds.size[a]; if (ext < 4 * inset) continue;
            var c0 = r.bounds.center;
            int k = 0; float best = -1;
            for (int i = 0; i < 3; i++) { var la = Vector3.zero; la[i] = 1; float dd = Mathf.Abs(Vector3.Dot(t.TransformDirection(la), axis)); if (dd > best) { best = dd; k = i; } }
            var s = t.localScale; s[k] *= (ext - 2 * inset) / ext; t.localScale = s;
            t.position += c0 - r.bounds.center;
        }
        // remaining directions: one translation of at most `inset` (curved vault faces fan out — summing them drifted
        // segments by decimetres); if they cancel out, a small uniform scale about the centre insets every face.
        if (free.Count > 0)
        {
            var sum = Vector3.zero; foreach (var n in free) sum += n;
            if (sum.magnitude > 0.3f * free.Count) t.position += sum.normalized * inset;
            else
            {
                var c0 = r.bounds.center; float ext = Mathf.Max(r.bounds.size.x, r.bounds.size.y, r.bounds.size.z);
                t.localScale *= (ext - 2 * inset) / ext;
                t.position += c0 - r.bounds.center;
            }
        }
    }

    /// Area (m²) of the intersection box region covered by triangles of BOTH faces, by sampling a 12x12 grid in the plane.
    static float Covered(Face A, Face B, Bounds ib)
    {
        var n = A.n; var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var v = Vector3.Cross(n, u);
        var c = ib.center; var e = ib.extents;
        float hu = Mathf.Abs(Vector3.Dot(u, new Vector3(e.x, 0, 0))) + Mathf.Abs(Vector3.Dot(u, new Vector3(0, e.y, 0))) + Mathf.Abs(Vector3.Dot(u, new Vector3(0, 0, e.z)));
        float hv = Mathf.Abs(Vector3.Dot(v, new Vector3(e.x, 0, 0))) + Mathf.Abs(Vector3.Dot(v, new Vector3(0, e.y, 0))) + Mathf.Abs(Vector3.Dot(v, new Vector3(0, 0, e.z)));
        if (hu < 0.02f || hv < 0.02f) return 0;
        int hit = 0, N = 12;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                var p = c + u * hu * ((i + 0.5f) / N * 2 - 1) + v * hv * ((j + 0.5f) / N * 2 - 1);
                if (In(A, p) && In(B, p)) hit++;
            }
        return hit / (float)(N * N) * (4 * hu * hv);
    }

    static bool In(Face f, Vector3 p)
    {
        var t = f.tris;
        for (int i = 0; i < t.Count; i += 3)
        {
            Vector3 a = t[i], b = t[i + 1], c = t[i + 2];
            var q = p - f.n * Vector3.Dot(f.n, p - a);
            Vector3 v0 = c - a, v1 = b - a, v2 = q - a;
            float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d02 = Vector3.Dot(v0, v2), d11 = Vector3.Dot(v1, v1), d12 = Vector3.Dot(v1, v2);
            float inv = 1 / (d00 * d11 - d01 * d01 + 1e-12f);
            float uu = (d11 * d02 - d01 * d12) * inv, vv = (d00 * d12 - d01 * d02) * inv;
            if (uu >= -0.001f && vv >= -0.001f && uu + vv <= 1.001f) return true;
        }
        return false;
    }

    static Bounds? Intersect(Bounds a, Bounds b, float pad)
    {
        var min = Vector3.Max(a.min, b.min); var max = Vector3.Min(a.max, b.max);
        if (max.x < min.x - pad || max.y < min.y - pad || max.z < min.z - pad) return null;
        var bb = new Bounds(); bb.SetMinMax(min, Vector3.Max(min, max)); return bb;
    }

    static string Path(Renderer r)
    {
        var t = r.transform; var s = t.name; int k = 0;
        while (t.parent && k++ < 3) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}

// U09-CP057 visible-hole test for ModularOutfit (editor script; tools/unity/u09 -> AgentScripts).
// The body gets a second material that draws its BACK faces in flat magenta (URP Unlit, Cull Front). Where the body is
// closed, its front faces hide them; through any opening that a worn piece does not cover, the inside of the body shows
// as magenta. For each outfit state (naked, every piece alone, all pieces) the hero is rendered from 8 directions and the
// magenta pixels are counted (inside the hero silhouette only, background is dark). Frames with holes are saved.
// Run: ... --entry U09ModHoles.Run --args '["<prefab>", "<out dir>", 512]'
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Characters;

public static class U09ModHoles
{
    public static string Run(string prefab, string outDir, int size = 512, int rings = -1)
    {
        var culture = System.Threading.Thread.CurrentThread.CurrentCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Directory.CreateDirectory(outDir);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        go.transform.position = new Vector3(500, 0, 500);            // away from anything in the open scene
        var camGo = new GameObject("HoleCam"); var cam = camGo.AddComponent<Camera>();
        var light = new GameObject("HoleKey").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f; light.transform.eulerAngles = new Vector3(40, -30, 0);
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
        var rows = new List<string>();
        try
        {
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f); cam.nearClipPlane = 0.02f; cam.fieldOfView = 30;
            cam.targetTexture = rt; camGo.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.None;
            var o = go.GetComponentInChildren<ModularOutfit>(true);
            if (!o || !o.body) return "no ModularOutfit";
            if (rings >= 0) o.borderRings = rings;      // CP057: test the border rings without touching the prefab
            var back = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            back.SetColor("_BaseColor", Color.magenta); back.SetFloat("_Cull", 1f); back.SetInt("_Cull", 1);   // Cull Front = draw back faces
            var anim = go.GetComponentInChildren<Animator>();
            var states = new List<(string, string[])> { ("naked", new string[0]) };
            states.AddRange(o.pieces.Select(p => ("only_" + p.id, new[] { p.id })));
            states.Add(("all", o.pieces.Select(p => p.id).ToArray()));
            int worst = 0; string worstName = "";
            foreach (var (name, ids) in states)
            {
                o.SetLoadout(ids);
                var mats = o.body.sharedMaterials.ToList(); mats.Add(back); o.body.sharedMaterials = mats.ToArray();
                // other renderers not part of the outfit (head, beard, hair, eyes) stay as they are
                var b = o.body.bounds; foreach (var p in o.pieces) if (p.renderer && p.renderer.enabled) b.Encapsulate(p.renderer.bounds);
                var c = b.center; float d = b.size.y * 0.5f / Mathf.Tan(15f * Mathf.Deg2Rad) * 1.08f;
                int total = 0; var perView = new List<int>();
                for (int v = 0; v < 8; v++)
                {
                    float yaw = v * 45f, pitch = v % 2 == 0 ? 8f : -12f;
                    cam.transform.position = c + Quaternion.Euler(pitch, yaw, 0) * Vector3.back * d; cam.transform.LookAt(c);
                    cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tx = new Texture2D(size, size, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, size, size), 0, 0); tx.Apply(); RenderTexture.active = prev;
                    var px = tx.GetPixels32(); int n = 0;
                    for (int i = 0; i < px.Length; i++) { var q = px[i]; if (q.r > 200 && q.b > 200 && q.g < 60) n++; }
                    perView.Add(n); total += n;
                    if (n > 0 || name == "all") File.WriteAllBytes(Path.Combine(outDir, $"{name}_v{v}.png"), tx.EncodeToPNG());
                    Object.DestroyImmediate(tx);
                }
                o.body.sharedMaterials = mats.Take(mats.Count - 1).ToArray();
                if (total > worst) { worst = total; worstName = name; }
                rows.Add($"{{\"state\":\"{name}\",\"magenta_px\":{total},\"per_view\":[{string.Join(",", perView)}]}}");
            }
            File.WriteAllText(Path.Combine(outDir, "holes.json"), $"{{\"prefab\":\"{prefab}\",\"size\":{size},\"views\":8,\"states\":[\n{string.Join(",\n", rows)}]}}");
            o.SetLoadout(o.pieces.Select(p => p.id));
            return $"{Path.GetFileName(prefab)}: {states.Count} states x 8 views, worst {worstName} {worst} px; " + string.Join(" ", rows.Select(r => r.Split(',')[0].Split(':')[1].Trim('"') + "=" + r.Split(',')[1].Split(':')[1]));
        }
        finally
        {
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(light.gameObject); rt.Release();
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
        }
    }
}

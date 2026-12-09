using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Linq;
public static class U09Probe
{
    // which renderer/material is seen through given screen pixels of a scene camera (diagnostic)
    public static string Hit(string scene, float cx, float cy, float cz, float tx, float ty, float tz, float fov, string pixels)
    {
        EditorSceneManager.OpenScene(scene);
        Physics.SyncTransforms();
        var go = new GameObject("ProbeCam"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = fov; cam.aspect = 16f / 9f;
        var from = new Vector3(cx, cy, cz); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(tx, ty, tz) - from));
        var rends = Object.FindObjectsByType<Renderer>().Where(r => r.enabled).ToArray();
        string res = "";
        foreach (var px in pixels.Split(';'))
        {
            var xy = px.Split(','); var ray = cam.ViewportPointToRay(new Vector3(float.Parse(xy[0]) / 1920f, 1f - float.Parse(xy[1]) / 1080f, 0));
            float best = 1e9f; string name = "none";
            foreach (var r in rends)
            {
                if (!r.bounds.IntersectRay(ray, out float d) || d > best) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                // precise: temporary MeshCollider
                var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; Physics.SyncTransforms();
                if (mc.Raycast(ray, out var hit, 1000f) && hit.distance < best) { best = hit.distance; name = r.name + " [" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null")) + "] parent " + (r.transform.parent ? r.transform.parent.name : "") + $" d={hit.distance:0.0}"; }
                Object.DestroyImmediate(mc);
            }
            res += px + " -> " + name + " | ";
        }
        Object.DestroyImmediate(go);
        return res;
    }
}

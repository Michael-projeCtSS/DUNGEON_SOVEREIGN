using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class U09ColProbe
{
    public static string Run(string scene, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
        Physics.SyncTransforms();
        var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        var sb = new StringBuilder();
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).Where(c => c.bounds.Intersects(b)))
            sb.AppendLine($"{c.transform.parent?.name}/{c.name} {c.GetType().Name} trig {c.isTrigger} min {c.bounds.min:F1} max {c.bounds.max:F1}");
        return sb.ToString();
    }
}

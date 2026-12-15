using System.Linq;
using System.Text;
using UnityEngine;
public static class U09StairProbe
{
    public static string Run(string nameContains)
    {
        var sb = new StringBuilder();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.Contains(nameContains) && t.parent && t.parent.name.StartsWith("W_")))
        {
            sb.AppendLine($"{t.parent.name}/{t.name} pos {t.position:F1} rot {t.eulerAngles:F0}");
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) sb.AppendLine($"   {c.name} {c.GetType().Name} en {c.enabled} {c.gameObject.activeInHierarchy} min {c.bounds.min:F1} max {c.bounds.max:F1}");
            foreach (var r in t.GetComponentsInChildren<Renderer>(true).Take(2)) sb.AppendLine($"   R {r.name} min {r.bounds.min:F1} max {r.bounds.max:F1}");
        }
        return sb.ToString();
    }
}

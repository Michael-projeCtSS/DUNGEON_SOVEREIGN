using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Architect.View;

public static class U09LightProbe
{
    public static string Run()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        var sb = new StringBuilder();
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        foreach (var r in w.rooms) sb.AppendLine($"room {r.name}: fog {ColorUtility.ToHtmlStringRGB(r.fog)} d {r.fogDensity} ambient {ColorUtility.ToHtmlStringRGB(r.ambient)}");
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
        {
            sb.AppendLine($"volume {v.name} global {v.isGlobal} w {v.weight} prio {v.priority} profile {v.sharedProfile?.name}");
            if (v.sharedProfile) foreach (var c in v.sharedProfile.components)
                {
                    var parts = c.parameters.Select((p, i) => p.overrideState ? $"{c.GetType().GetFields()[i].Name}={p.GetType().GetProperty("value")?.GetValue(p)}" : null).Where(x => x != null);
                    sb.AppendLine($"   {c.GetType().Name} active {c.active}: {string.Join(", ", parts)}");
                }
        }
        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        var byColor = lights.GroupBy(l => (l.type, ColorUtility.ToHtmlStringRGB(l.color))).OrderByDescending(g => g.Sum(l => l.intensity));
        foreach (var g in byColor.Take(20)) sb.AppendLine($"lights {g.Key.type} #{g.Key.Item2} ×{g.Count()} I≈{g.Average(l => l.intensity):0.0} range≈{g.Average(l => l.range):0} e.g. {g.First().name}");
        return sb.ToString();
    }
}

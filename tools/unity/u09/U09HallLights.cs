using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class U09HallLights
{
    public static string Run(float zmin, float zmax, float xmin, float xmax)
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        var sb = new StringBuilder();
        sb.AppendLine($"ambient mode {RenderSettings.ambientMode} sky {RenderSettings.ambientSkyColor} intensity {RenderSettings.ambientIntensity} refl {RenderSettings.defaultReflectionMode} reflI {RenderSettings.reflectionIntensity} probes {Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude).Length} lightmaps {LightmapSettings.lightmaps.Length}");
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type == LightType.Directional || (l.transform.position.z > zmin && l.transform.position.z < zmax && l.transform.position.x > xmin && l.transform.position.x < xmax)).OrderByDescending(l => l.intensity))
            sb.AppendLine($"{l.name} {l.type} #{ColorUtility.ToHtmlStringRGB(l.color)} I {l.intensity:0.0} range {l.range:0} angle {l.spotAngle:0} pos {l.transform.position:F0} fwd {l.transform.forward:F1} shadows {l.shadows} mode {l.lightmapBakeType}");
        return sb.ToString();
    }
}

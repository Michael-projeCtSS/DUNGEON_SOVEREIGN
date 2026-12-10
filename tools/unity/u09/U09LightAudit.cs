using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class U09LightAudit
{
    public static string Run(string scene)
    {
        EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
        var sb = new System.Text.StringBuilder();
        sb.Append($"ambient {RenderSettings.ambientMode} sky {RenderSettings.ambientSkyColor} eq {RenderSettings.ambientEquatorColor} gr {RenderSettings.ambientGroundColor} int {RenderSettings.ambientIntensity} refl {RenderSettings.reflectionIntensity} fog {RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogDensity}\n");
        var groups = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .GroupBy(l => $"{l.type} {ColorUtility.ToHtmlStringRGB(l.color)} i{l.intensity:0.#} r{l.range:0} {(l.gameObject.activeInHierarchy ? "" : "OFF")}");
        foreach (var g in groups.OrderByDescending(g => g.Count())) sb.Append($"{g.Count()}x {g.Key} e.g. {g.First().name} <- {g.First().transform.parent?.name}\n");
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            sb.Append($"volume {v.name} global {v.isGlobal} w {v.weight} profile {v.sharedProfile?.name}: {string.Join(",", v.sharedProfile.components.Select(c => c.GetType().Name))}\n");
        sb.Append($"reflection probes {Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length}\n");
        return sb.ToString();
    }
}

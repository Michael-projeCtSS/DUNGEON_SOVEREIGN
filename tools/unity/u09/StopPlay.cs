// Leaves Play Mode after recordings/captures (Run), then - once the editor is out of Play Mode - restores the global
// settings the recorders touch and saves them (Save): runInBackground off (PlayerSettings), Time.timeScale 1 (TimeManager).
// Saving while still in Play Mode wrote the frozen timeScale 0 into ProjectSettings (CP035).
using UnityEditor;
using UnityEngine;
public static class StopPlay
{
    public static string Run() { Time.timeScale = 1f; EditorApplication.isPlaying = false; return "stopping"; }

    public static string Save()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "still playing - call again";
        Time.timeScale = 1f; PlayerSettings.runInBackground = false; AssetDatabase.SaveAssets();
        return $"saved: runInBackground={PlayerSettings.runInBackground}, timeScale={Time.timeScale}";
    }
}

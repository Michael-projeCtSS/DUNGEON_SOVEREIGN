using UnityEditor;
public static class StopPlay
{
    public static string Run() { EditorApplication.isPlaying = false; PlayerSettings.runInBackground = false; AssetDatabase.SaveAssets(); return "stopped, runInBackground=" + PlayerSettings.runInBackground; }
}

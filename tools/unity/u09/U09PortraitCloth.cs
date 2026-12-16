// CP042 (ISS-007) A/B of the portrait clone's PhysX Cloth (versioned copy: tools/unity/u09/U09PortraitCloth.cs). Play Mode,
// U09 world: once the defenders stand, the Death King's live portrait is built three times per variant (portraitCloth
// true = before CP042, false = CP042) with the HUD's size; per build: ClothScene.Update and frame time of the 10 frames
// after Acquire (the creation hitch), ClothScene.Update average of the next 120 frames (the ongoing cost), and the
// portrait RenderTexture after 2 s to <dir>/portrait_<variant>.png (visual check).
// Play() -> Arm(dir) -> Status() until "done" -> StopPlay.Run / StopPlay.Save.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.UI.Portraits;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09PortraitCloth
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir)
    {
        Directory.CreateDirectory(dir);
        var go = new GameObject("PortraitCloth"); Object.DontDestroyOnLoad(go);
        go.AddComponent<PortraitClothHost>().Init(dir);
        return "armed";
    }

    public static string Status()
    {
        var h = GameObject.Find("PortraitCloth");
        return h ? h.GetComponent<PortraitClothHost>().state : "no host";
    }
}

public sealed class PortraitClothHost : MonoBehaviour
{
    public string state = "waiting";
    string dir;
    public void Init(string d) { dir = d; StartCoroutine(Run()); }

    IEnumerator Run()
    {
        var ci = CultureInfo.InvariantCulture;
        Transform king = null;
        for (float t = 0; t < 30 && !king; t += Time.unscaledDeltaTime)
        {
            king = FindObjectsByType<Cloth>(FindObjectsInactive.Exclude).Select(c => c.GetComponentInParent<Animator>()?.transform).FirstOrDefault(x => x && x.name.StartsWith("Enemy"));
            yield return null;
        }
        if (!king) { state = "done: no cloaked enemy"; yield break; }
        var cloth = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "ClothScene.Update", 1);
        if (!cloth.Valid) cloth = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "ClothScene.Update", 1);
        var rows = new List<string>();
        bool keep0 = PortraitStudio.portraitCloth;
        foreach (bool keep in new[] { true, false, true, false, true, false })
        {
            state = $"variant cloth={keep}";
            PortraitStudio.portraitCloth = keep;
            yield return new WaitForSeconds(0.5f);
            var h = PortraitStudio.Instance.Acquire(king, 256);
            h.Priority = PortraitPriority.High;
            int clones = h.Valid ? h.Actor ? FindObjectsByType<Cloth>(FindObjectsInactive.Include).Length : 0 : 0;
            double clothMax = 0, frameMax = 0;
            for (int i = 0; i < 10; i++) { yield return null; clothMax = System.Math.Max(clothMax, cloth.LastValue * 1e-6); frameMax = System.Math.Max(frameMax, Time.unscaledDeltaTime * 1000.0); }
            double sum = 0; for (int i = 0; i < 120; i++) { yield return null; sum += cloth.LastValue * 1e-6; }
            yield return new WaitForSeconds(1.5f);
            string file = $"portrait_cloth_{(keep ? "on_before" : "off_cp042")}.png";
            var rt = h.Texture; var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = old; File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG()); Destroy(tex);
            rows.Add($"  {{\"portrait_cloth\": {(keep ? "true" : "false")}, \"cloth_components_in_scene\": {clones}, \"cloth_update_max_ms_first10\": {clothMax.ToString("0.00", ci)}, \"frame_max_ms_first10\": {frameMax.ToString("0.0", ci)}, \"cloth_update_avg_ms_next120\": {(sum / 120).ToString("0.000", ci)}, \"png\": \"{file}\"}}");
            PortraitStudio.Instance.Release(h);
            yield return new WaitForSeconds(0.5f);
        }
        PortraitStudio.portraitCloth = keep0;
        cloth.Dispose();
        File.WriteAllText(Path.Combine(dir, "portrait_cloth.json"), $"{{\"actor\": \"{king.name}\", \"runs\": [\n" + string.Join(",\n", rows) + "\n]}\n");
        state = "done";
    }
}

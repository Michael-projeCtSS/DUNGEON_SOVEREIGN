using System.Collections;
using System.Collections.Generic;
using System.IO;
using DungeonSovereign.Architect.View;
using DungeonSovereign.UI.Portraits;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// VIS-05 evidence: live portraits of three slice heroes in the real necropolis scene, BEFORE (pre-VIS-05 motion) and
/// AFTER (reactions): idle, glance, low HP, casting, dead - frames read from the portrait RenderTexture itself, plus a
/// 40-portrait raid budget count. Play() -> Arm(dir) -> wait for portraits.txt -> StopPlay
public static class U09PortraitReact
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        Directory.CreateDirectory(dir);
        new GameObject("PortraitReactProbe").AddComponent<PortraitReactHost>().Init(r, dir);
        return "armed";
    }
}

public sealed class PortraitReactHost : MonoBehaviour
{
    PartyRunner r; string dir; readonly List<string> log = new();
    public void Init(PartyRunner runner, string d) { r = runner; dir = d; StartCoroutine(Go()); }

    IEnumerator Go()
    {
        while (r.heroes.Count < 5) yield return null;
        yield return new WaitForSeconds(1f);
        var studio = PortraitStudio.Instance;
        int[] pick = { 0, 1, 4 };
        foreach (bool on in new[] { false, true })
        {
            PortraitStudio.reactions = on;
            foreach (int i in pick)
            {
                // fresh rig on a copy (the HUD already shares a rig for the hero itself): framing is decided at build
                var copy = Instantiate(r.heroes[i].gameObject, r.heroes[i].transform.position + Vector3.right * 300, r.heroes[i].transform.rotation);
                foreach (var ag in copy.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>()) ag.enabled = false;
                copy.name = r.heroes[i].name;
                var h = studio.Acquire(copy.transform, 256);
                h.Priority = PortraitPriority.High;
                string tag = (on ? "on" : "off") + "_" + i;
                log.Add($"{tag} {r.heroes[i].name} canBlink {h.CanBlink}");
                h.SetHealth(1); h.SetCasting(false); h.SetDead(false);
                yield return new WaitForSecondsRealtime(0.8f); Grab(h, tag + "_a_idle");
                yield return new WaitForSecondsRealtime(2.6f); Grab(h, tag + "_b_glance");
                h.SetHealth(0.15f); yield return new WaitForSecondsRealtime(1.0f); Grab(h, tag + "_c_low");
                h.SetHealth(1); h.SetCasting(true, new Color(0.4f, 0.85f, 1f)); yield return new WaitForSecondsRealtime(0.6f); Grab(h, tag + "_d_cast");
                h.SetCasting(false); h.SetDead(true); yield return new WaitForSecondsRealtime(1.0f); Grab(h, tag + "_e_dead");
                h.SetDead(false);
                studio.Release(h);
                Destroy(copy);
                yield return null;
            }
        }
        PortraitStudio.reactions = true;
        // raid budget: 40 handles on the heroes and world enemies (shared rigs per actor) + temporary copies
        var temp = new List<GameObject>(); var hs = new List<PortraitHandle>();
        for (int k = 0; k < 40; k++)
        {
            var src = r.heroes[k % 5].gameObject;
            var g = Instantiate(src, src.transform.position + Vector3.right * 200 + Vector3.forward * k, src.transform.rotation);
            foreach (var b in g.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>()) b.enabled = false;
            temp.Add(g);
            var h = studio.Acquire(g.transform, 128); h.Priority = k < 2 ? PortraitPriority.High : PortraitPriority.Normal; hs.Add(h);
        }
        foreach (int budget in new[] { 999, 8 })
        {
            PortraitStudio.renderBudget = budget;
            for (int w = 0; w < 30; w++) yield return null;
            float t0 = Time.realtimeSinceStartup; int frames = 0, maxRender = 0, sumRender = 0;
            while (frames < 120) { yield return null; frames++; maxRender = Mathf.Max(maxRender, studio.RenderingCount); sumRender += studio.RenderingCount; }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / frames;
            log.Add($"raid 40 portraits: rigs {studio.RigCount} budget {budget} max rendered/frame {maxRender} avg {sumRender / (float)frames:0.0} frame {ms:0.0} ms (editor, 40 hero copies also in the world view)");
        }
        PortraitStudio.renderBudget = 8;
        foreach (var h in hs) studio.Release(h);
        foreach (var g in temp) Destroy(g);
        File.WriteAllText(Path.Combine(dir, "portraits.txt"), string.Join("\n", log));
    }

    void Grab(PortraitHandle h, string name)
    {
        var rt = h.Texture; if (!rt) return;
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
    }
}

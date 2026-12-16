using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// CP044 VIS-D/E: BEFORE/AFTER of the class presentation on the five slice heroes in the real necropolis scene -
/// same camera (3/4 front, own camera, RenderTexture), rest pose and mid-action (Attack/Cast state the combat uses),
/// loadout off then on. Play() → Arm(dir) → wait for loadout.txt → StopPlay
public static class U09LoadoutProbe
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
        new GameObject("LoadoutProbe").AddComponent<LoadoutProbeHost>().Init(r, dir);
        return "armed";
    }
}

public sealed class LoadoutProbeHost : MonoBehaviour
{
    PartyRunner r; string dir; readonly List<string> log = new();
    public void Init(PartyRunner runner, string d) { r = runner; dir = d; StartCoroutine(Go()); }

    IEnumerator Go()
    {
        while (r.heroes.Count < 5) yield return null;
        yield return new WaitForSeconds(0.5f);
        foreach (var a in r.heroes) if (a && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
        var rt = new RenderTexture(900, 1100, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var cam = new GameObject("ProbeCam").AddComponent<Camera>();
        cam.targetTexture = rt; cam.fieldOfView = 32; cam.nearClipPlane = 0.05f; cam.enabled = false;
        var light = new GameObject("ProbeKey").AddComponent<Light>();
        light.type = LightType.Spot; light.range = 8; light.spotAngle = 60; light.intensity = 6; light.color = new Color(1f, 0.95f, 0.88f);
        foreach (bool on in new[] { false, true })
        {
            ClassLoadouts.SetAll(on);
            yield return null; yield return null;
            for (int i = 0; i < r.heroes.Count; i++)
            {
                var h = r.heroes[i]; if (!h) continue;
                var anim = h.GetComponentInChildren<Animator>();
                var t = h.transform;
                // only this hero renders (other heroes, enemies, props with animators off)
                foreach (var an in FindObjectsByType<Animator>(FindObjectsSortMode.None))
                    foreach (var rr in an.GetComponentsInChildren<Renderer>(true)) rr.forceRenderingOff = !an.transform.IsChildOf(t);
                var rs = t.GetComponentsInChildren<Renderer>().Where(x => x is SkinnedMeshRenderer || x is MeshRenderer).ToArray();
                var bb = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position + Vector3.up, Vector3.one);
                foreach (var x in rs) bb.Encapsulate(x.bounds);
                float hgt = Mathf.Clamp(bb.size.y, 1.0f, 3.0f);
                var look = new Vector3(bb.center.x, bb.min.y + hgt * 0.55f, bb.center.z);
                var fwd = t.forward; fwd.y = 0; fwd.Normalize();
                var pos = look + Quaternion.AngleAxis(25, Vector3.up) * fwd * (hgt * 1.75f) + Vector3.up * hgt * 0.12f;
                cam.transform.position = pos; cam.transform.LookAt(look);
                light.transform.position = pos + Vector3.up * 1.2f; light.transform.LookAt(look);
                log.Add($"hero {i} {h.name} agent {t.position} bounds {bb.center} size {bb.size}");
                if (anim) anim.CrossFadeInFixedTime("Locomotion", 0.05f, 0);
                yield return new WaitForSeconds(0.6f);
                Grab(cam, rt, $"{(on ? "on" : "off")}_{i}_rest.png");
                string st = i is 1 or 4 ? "Cast" : "Attack";
                if (anim && anim.HasState(0, Animator.StringToHash(st)))
                {
                    anim.CrossFadeInFixedTime(st, 0.05f, 0);
                    yield return null;
                    var len = anim.GetNextAnimatorClipInfo(0).FirstOrDefault().clip ?? anim.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip;
                    float wait = len ? len.length * 0.45f : 0.3f;
                    yield return new WaitForSeconds(wait);
                    log.Add($"{(on ? "on" : "off")} hero {i} {h.name} {st} clip {(len ? len.name : "-")} {wait:0.00}s · controller {anim.runtimeAnimatorController?.name}");
                    Grab(cam, rt, $"{(on ? "on" : "off")}_{i}_action.png");
                }
            }
        }
        ClassLoadouts.SetAll(false);
        foreach (var rr in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) rr.forceRenderingOff = false;
        File.WriteAllText(Path.Combine(dir, "loadout.txt"), string.Join("\n", log));
        Destroy(cam.gameObject); Destroy(light.gameObject); rt.Release();
    }

    void Grab(Camera cam, RenderTexture rt, string name)
    {
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
        Destroy(tex);
    }
}

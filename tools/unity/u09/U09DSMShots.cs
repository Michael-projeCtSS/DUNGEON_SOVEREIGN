using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Characters;

/// U09 · DSM cape fit + beauty shots in Play Mode (cloth settled, real Animator + WeaponGrip + Cloth).
/// Cameras are given in the subject root's local space (+Z = where he faces).
public static class U09DSMShots
{
    static readonly (string name, Vector3 pos, Vector3 look, float fov)[] Stage =
    {
        ("full_q3front_R", new Vector3(2.7f, 2.0f, 4.6f),  new Vector3(0, 1.5f, 0), 34f),
        ("full_q3front_L", new Vector3(-2.7f, 2.0f, 4.6f), new Vector3(0, 1.5f, 0), 34f),
        ("full_side",      new Vector3(5.2f, 1.8f, 0.2f),  new Vector3(0, 1.45f, 0), 34f),
        ("full_q3back",    new Vector3(2.9f, 2.1f, -4.4f), new Vector3(0, 1.5f, 0), 34f),
        ("full_back",      new Vector3(0.0f, 1.9f, -5.3f), new Vector3(0, 1.45f, 0), 34f),
        ("cu_front",       new Vector3(0.25f, 2.45f, 2.5f), new Vector3(0, 2.05f, 0), 30f),
        ("cu_q3",          new Vector3(1.85f, 2.5f, 1.85f), new Vector3(0, 2.05f, 0), 30f),
        ("cu_side",        new Vector3(2.6f, 2.4f, 0.05f), new Vector3(0, 2.0f, 0), 30f),
        ("cu_q3back",      new Vector3(1.85f, 2.5f, -1.85f), new Vector3(0, 2.0f, 0), 30f),
        ("cu_back",        new Vector3(0.0f, 2.45f, -2.6f), new Vector3(0, 1.95f, 0), 32f),
    };
    static readonly (string name, Vector3 pos, Vector3 look, float fov)[] Seated =
    {
        ("seated_q3_R",  new Vector3(2.0f, 1.95f, 3.2f), new Vector3(0, 1.45f, 0.3f), 36f),
        ("seated_q3_L",  new Vector3(-2.0f, 1.95f, 3.2f), new Vector3(0, 1.45f, 0.3f), 36f),
        ("seated_low",   new Vector3(0.6f, 0.9f, 4.4f),  new Vector3(0, 1.75f, 0.2f), 36f),
        ("seated_cu_q3", new Vector3(1.3f, 2.1f, 2.0f),  new Vector3(0, 1.8f, 0.15f), 32f),
    };
    static readonly (string name, Vector3 pos, Vector3 look, float fov)[] Standing =
    {
        ("throne_stand_q3_R", new Vector3(2.3f, 2.0f, 3.6f), new Vector3(0, 1.65f, 0), 36f),
        ("throne_stand_q3_L", new Vector3(-2.3f, 2.0f, 3.6f), new Vector3(0, 1.65f, 0), 36f),
        ("throne_stand_cu",   new Vector3(1.2f, 2.45f, 2.1f), new Vector3(0, 2.1f, 0), 32f),
    };

    static Camera Cam(bool post)
    {
        var c = new GameObject("ShotCam").AddComponent<Camera>(); c.enabled = false; c.nearClipPlane = 0.05f; c.farClipPlane = 300f;
        var main = Camera.main;
        if (main && post) c.CopyFrom(main); else { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.12f, 0.13f, 0.15f); }
        c.enabled = false;
        var ud = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = post; ud.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return c;
    }

    static void Shoot(Camera c, Transform root, (string name, Vector3 pos, Vector3 look, float fov) s, string dir, int w, int h)
    {
        var p = root.position + root.rotation * s.pos; var l = root.position + root.rotation * s.look;   // metres, unscaled (the DSM root is scaled 1.465)
        c.fieldOfView = s.fov; c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p));
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render(); c.targetTexture = null;
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG()); Object.Destroy(tex);
    }

    /// Neutral stage (U09DSN.Stage): the subject idles until the cloth settles, then the shot list renders.
    public static async Task<string> StageShots(string dir, float settle)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        Directory.CreateDirectory(dir);
        var hero = GameObject.Find("Subject"); var an = hero.GetComponent<Animator>(); an.Play("Boss_Idle", 0, 0f);
        await Task.Delay((int)(settle * 1000));
        an.speed = 0f; await Task.Delay(300);                     // hold the pose for all cameras (cloth keeps its last state)
        var c = Cam(false);
        foreach (var s in Stage) Shoot(c, hero.transform, s, dir, 1600, 1200);
        an.speed = 1f; Object.Destroy(c.gameObject);
        return $"{Stage.Length} stage shots -> {dir}";
    }

    /// Throne scene: plays the intro, seated shots at tSeat, standing shots at tStand (scene post-processing on).
    public static async Task<string> ThroneShots(string dir, float tSeat, float tStand)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        Directory.CreateDirectory(dir);
        var seq = Object.FindAnyObjectByType<BossIntroSequence>(); var an = seq.boss; seq.Play();
        var c = Cam(true); int n = 0;
        while (seq.Elapsed < tSeat) await Task.Delay(30);
        an.speed = 0f; await Task.Delay(200);
        foreach (var s in Seated) { Shoot(c, an.transform, s, dir, 1600, 1200); n++; }
        an.speed = 1f;
        while (seq.Elapsed < tStand) await Task.Delay(30);
        an.speed = 0f; await Task.Delay(200);
        foreach (var s in Standing) { Shoot(c, an.transform, s, dir, 1600, 1200); n++; }
        an.speed = 1f; Object.Destroy(c.gameObject);
        return $"{n} throne shots -> {dir}";
    }
}

using System.Threading.Tasks;
using UnityEngine;
using DungeonSovereign.Characters;

public static class U09ThroneProbe
{
    public static async Task<string> Run(float seconds, float every)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var seq = Object.FindAnyObjectByType<BossIntroSequence>(); var an = seq.boss;
        var gc = an.GetComponent<GroundContact>(); var fp = an.GetComponent<FootPlant>();
        var sg = Object.FindAnyObjectByType<SummonGroup>(FindObjectsInactive.Include);
        var cl = an.GetComponentInChildren<Cloth>();
        seq.Play();
        var sb = new System.Text.StringBuilder();
        float next = 0;
        while (seq.Elapsed < seconds && seq.Running)
        {
            await Task.Delay(40);
            if (seq.Elapsed < next) continue; next += every;
            var st = an.GetCurrentAnimatorStateInfo(0);
            string name = st.IsName("Boss_ThroneSit") ? "Sit" : st.IsName("Boss_ThroneStand") ? "Stand" : st.IsName("Boss_Speech") ? "Speech" : st.IsName("Boss_Aura") ? "Aura" : st.IsName("Boss_Summon") ? "Summon" : st.IsName("Boss_CombatStance") ? "Combat" : st.IsName("Boss_Locomotion") ? "Loco" : "?";
            var h = an.GetBoneTransform(HumanBodyBones.Hips).position; var l = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
            sb.Append($"t{seq.Elapsed:0.0} {name} {st.normalizedTime:0.00} root {an.transform.position.y:0.00}/{an.transform.position.z:0.00} hips {h.y:0.00}/{h.z:0.00} L {l.y:0.00}/{l.z:0.00} R {r.y:0.00}/{r.z:0.00} lift {gc.LiftNow:0.00} gaps {fp.LeftGap:0.00}/{fp.RightGap:0.00} summoned {sg.Summoned} spheres {cl.sphereColliders.Length} caps {cl.capsuleColliders.Length}\n");
        }
        return sb.ToString();
    }

    static readonly (float t0, Vector3 a, Vector3 b, Vector3 look, float fov)[] Shots =
    {
        (0f,    new Vector3(7.5f, 12.6f, 38.0f), new Vector3(4.5f, 12.9f, 42.5f), new Vector3(0, 13.6f, 53.0f), 40f),
        (6.2f,  new Vector3(3.0f, 14.0f, 46.0f), new Vector3(2.0f, 14.2f, 47.2f), new Vector3(0, 14.6f, 52.2f), 34f),
        (16.2f, new Vector3(-3.8f, 12.0f, 45.2f), new Vector3(-2.6f, 11.9f, 46.6f), new Vector3(0, 14.4f, 52.2f), 42f),
        (25.6f, new Vector3(0.0f, 12.6f, 39.5f), new Vector3(0.0f, 12.9f, 37.5f), new Vector3(0, 11.6f, 50.5f), 46f),
    };
    public const float Length = 36f;

    public static string Record(string outDir)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var seq = Object.FindAnyObjectByType<BossIntroSequence>();
        var cam = new GameObject("DemoCam").AddComponent<Camera>();
        var main = Camera.main; if (main) { cam.CopyFrom(main); main.enabled = false; }
        var ud = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        ud.renderPostProcessing = true; ud.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
        if (System.IO.Directory.Exists(outDir)) System.IO.Directory.Delete(outDir, true);
        seq.Play();
        const int fps = 30; int frames = Mathf.RoundToInt(Length * fps);
        DungeonSovereign.Dev.FrameRecorder.Begin(cam, outDir, frames, fps, 1280, 720, i =>
        {
            float t = i / (float)fps;
            int k = 0; for (int s = 0; s < Shots.Length; s++) if (Shots[s].t0 <= t) k = s;
            float t1 = k + 1 < Shots.Length ? Shots[k + 1].t0 : Length;
            float u = Mathf.SmoothStep(0, 1, (t - Shots[k].t0) / (t1 - Shots[k].t0));
            var p = Vector3.Lerp(Shots[k].a, Shots[k].b, u);
            cam.fieldOfView = Shots[k].fov;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Shots[k].look - p));
        });
        return $"recording {frames} frames -> {outDir}";
    }
    public static string Status() { var r = Object.FindAnyObjectByType<DungeonSovereign.Dev.FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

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
            string name = st.IsName("Boss_ThroneSit") ? "Sit" : st.IsName("Boss_ThroneStand") ? "Stand" : st.IsName("Speech") ? "Speech" : st.IsName("Boss_Aura") ? "Aura" : st.IsName("Boss_Summon") ? "Summon" : st.IsName("Boss_CombatStance") ? "Combat" : st.IsName("Boss_Locomotion") ? "Loco" : st.IsName("Boss_Command") ? "Command" : "?";
            var h = an.GetBoneTransform(HumanBodyBones.Hips).position; var l = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
            var wg = an.GetComponent<WeaponGrip>(); var mhb = an.GetBoneTransform(wg.mainHand); var ohb = an.GetBoneTransform(wg.offHand);
            float gm = (mhb.position + (mhb.position - mhb.parent.position).normalized * wg.palmOffset - wg.mainGrip.position).magnitude;
            float go = wg.offGrip ? (ohb.position + (ohb.position - ohb.parent.position).normalized * wg.palmOffset - wg.offGrip.position).magnitude : 0f;
            sb.Append($"grip {gm:0.00}/{go:0.00} ");
            sb.Append($"t{seq.Elapsed:0.0} {name} {st.normalizedTime:0.00} root {an.transform.position.y:0.00}/{an.transform.position.z:0.00} hips {h.y:0.00}/{h.z:0.00} L {l.y:0.00}/{l.z:0.00} R {r.y:0.00}/{r.z:0.00} lift {gc.LiftNow:0.00} gaps {fp.LeftGap:0.00}/{fp.RightGap:0.00} summoned {sg.Summoned} spheres {cl.sphereColliders.Length} caps {cl.capsuleColliders.Length}\n");
        }
        return sb.ToString();
    }

    // GD review CP19: framing for majesty: low hero angles, face + crown close-up during the speech, the weapon, the throne behind
    static readonly (float t0, Vector3 a, Vector3 b, Vector3 look, float fov)[] Shots =
    {
        (0f,    new Vector3(2.6f, 10.4f, 43.6f), new Vector3(1.3f, 10.8f, 46.2f), new Vector3(0, 14.4f, 53.4f), 38f),   // low, monumental throne + seated boss
        (6.2f,  new Vector3(1.1f, 14.05f, 49.3f), new Vector3(0.7f, 14.15f, 49.8f), new Vector3(0, 14.25f, 52.8f), 32f), // face and crown
        (11.2f, new Vector3(-2.3f, 13.1f, 49.1f), new Vector3(-1.5f, 13.3f, 49.5f), new Vector3(0, 13.9f, 52.8f), 36f),  // three quarter, weapon
        (16.2f, new Vector3(-3.0f, 11.3f, 47.6f), new Vector3(-2.2f, 11.5f, 48.4f), new Vector3(0, 14.1f, 52.8f), 40f),  // low, aura
        (25.6f, new Vector3(0.0f, 12.4f, 39.5f), new Vector3(0.0f, 12.8f, 38.2f), new Vector3(0, 12.1f, 50.5f), 48f),   // summon, wide
        (30.6f, new Vector3(0.9f, 12.5f, 46.8f), new Vector3(0.4f, 13.1f, 48.5f), new Vector3(0, 14.5f, 52.8f), 34f),   // push in, throne behind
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

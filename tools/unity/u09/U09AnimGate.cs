using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Characters;
using DungeonSovereign.Dev;

/// U09 · DSM ANIMATION QUALITY GATE (GD CP19 critical fix). Every state the DSM can play, in the real game path
/// (Play Mode Animator + WeaponGrip + GroundContact + FootPlant + Cloth), one after another on the neutral stage
/// (U09DSN.Stage), recorded in 3 views and measured per frame:
///   grip gap      main-hand palm centre to the weapon main grip (and off hand to the off grip when the off hand holds it)
///   sword slip    speed of the weapon relative to the main hand (teleport / glide of the weapon)
///   knee splay    lateral knee distance / hip-joint distance (knees opening sideways)
///   foot slide    horizontal speed of a planted foot (ankle low) while the character does not travel
///   hip jump      hips displacement per frame
/// Writes <out>/gate_metrics.json + <out>_chapters.txt; frames for contact sheets (tools/anim_gate_sheet.py).
public static class U09AnimGate
{
    public static string Inventory()
    {
        var sb = new StringBuilder();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DSM_Armed.prefab");
        var an = go.GetComponentInChildren<Animator>(); var rc = an.runtimeAnimatorController;
        var ac = rc as AnimatorController;
        foreach (var l in ac.layers) foreach (var s in l.stateMachine.states)
        {
            var m = s.state.motion; string desc;
            if (m is BlendTree bt) desc = "BT " + string.Join(", ", bt.children.Select(c => $"{c.motion?.name}@{c.threshold:0.##}"));
            else desc = m ? $"{m.name} {((AnimationClip)m).length:0.00}s [{AssetDatabase.GetAssetPath(m)}]" : "NONE";
            sb.AppendLine($"{s.state.name}: {desc}");
        }
        var wg = go.GetComponentInChildren<WeaponGrip>();
        if (wg) sb.AppendLine("grip: default " + wg.defaultMode + "; " + string.Join(", ", wg.states.Select(s => s.state + "=" + s.mode)));
        return sb.ToString();
    }

    public struct Seg { public string st; public float len, speed; }
    static List<Seg> Plan()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DSM_Armed.prefab");
        var ac = (AnimatorController)go.GetComponentInChildren<Animator>().runtimeAnimatorController;
        var list = new List<Seg>();
        foreach (var s in ac.layers[0].stateMachine.states)
        {
            string n = s.state.name;
            if (n == "Locomotion") continue;                              // duplicate of Boss_Locomotion
            if (n == "Boss_Locomotion") { list.Add(new Seg { st = n, len = 3.0f, speed = 1.64f }); list.Add(new Seg { st = n, len = 3.0f, speed = 5.74f }); continue; }
            float len = s.state.motion is AnimationClip c ? c.length : 2f;
            list.Add(new Seg { st = n, len = Mathf.Min(len, 6f) + 0.5f, speed = 0 });
        }
        return list;
    }

    class Acc { public string st; public float speed; public int n; public float gripMax, gripSum, offMax, slipMax, slipP95, kneeMax, kvfMax, slideMax, hipJump; public List<float> slips = new(); public int gripBad, slipBad; }

    public static string Run(string outDir)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var seq = Plan();
        var hero = GameObject.Find("Subject"); var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var s in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
        var wg = hero.GetComponent<WeaponGrip>();
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        var hips = B(HumanBodyBones.Hips); var lk = B(HumanBodyBones.LeftLowerLeg); var rk = B(HumanBodyBones.RightLowerLeg);
        var lu = B(HumanBodyBones.LeftUpperLeg); var ru = B(HumanBodyBones.RightUpperLeg);
        var lf = B(HumanBodyBones.LeftFoot); var rf = B(HumanBodyBones.RightFoot);
        var mh = B(wg.mainHand); var oh = B(wg.offHand);
        var cams = new List<Camera>();
        for (int i = 0; i < 3; i++)
        {
            var c = new GameObject("GateCam" + i).AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 32; c.nearClipPlane = 0.1f; c.farClipPlane = 80;
            c.rect = new Rect(i / 3f, 0, 1 / 3f, 1); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
            c.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cams.Add(c);
        }
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
        const int fps = 30; var starts = new List<int>(); int total = 0;
        foreach (var s in seq) { starts.Add(total); total += Mathf.RoundToInt(s.len * fps); }
        File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"), seq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}{(b.speed > 0 ? $" {b.speed:0.00} m/s" : "")}"));
        var accs = seq.Select(s => new Acc { st = s.st, speed = s.speed }).ToList();
        float s0 = hero.transform.lossyScale.y;
        float palm = wg.palmOffset;
        Vector3 Palm(Transform h) => h.position + (h.position - h.parent.position).normalized * palm;
        Vector3 lastHip = hips.position, lastLf = lf.position, lastRf = rf.position, lastRelW = Vector3.zero; bool haveLast = false;
        float floorY = hero.transform.position.y;
        an.Play(seq[0].st, 0, 0f); float spd = 0;
        Vector3 startPos = hero.transform.position; Quaternion startRot = hero.transform.rotation;
        FrameRecorder.Begin(cams.ToArray(), outDir, total, fps, 1440, 540, i =>
        {
            int k = starts.FindLastIndex(x => x <= i);
            bool first = i == starts[k];
            // ---- metrics on the pose produced by the previous frame (Animator + LateUpdate constraints done)
            if (i > 0 && haveLast)
            {
                int kp = starts.FindLastIndex(x => x <= i - 1); var a = accs[kp];
                float g = (Palm(mh) - (wg.mainGrip ? wg.mainGrip.position : wg.weapon.position)).magnitude;
                float og = wg.OffWeight > 0.5f && wg.offGrip ? (Palm(oh) - wg.offGrip.position).magnitude : 0f;
                Vector3 relW = mh.InverseTransformPoint(wg.weapon.position + wg.weapon.up * 0.6f * s0);   // a point 0.6 m up the blade, hand space
                float slip = (mh.TransformVector(relW - lastRelW)).magnitude * fps;                      // m/s relative to the hand
                Vector3 hr = hips.right; float kw = Mathf.Abs(Vector3.Dot(lk.position - rk.position, hr)), hw = Mathf.Abs(Vector3.Dot(lu.position - ru.position, hr));
                float knee = kw / Mathf.Max(0.01f, hw);
                float fw = Mathf.Abs(Vector3.Dot(lf.position - rf.position, hr)); float kvf = fw > 0.12f * s0 / 1.465f ? kw / fw : 0f;   // knees wider than the feet = knees opening
                float slide = 0f;
                if (a.speed == 0)
                {
                    float ank = 0.245f * s0 / 1.465f * 1.465f;
                    foreach (var (f, last) in new[] { (lf, lastLf), (rf, lastRf) })
                        if (f.position.y - floorY < 0.32f * s0 / 1.465f)
                        {
                            Vector3 d = f.position - last; d.y = 0; slide = Mathf.Max(slide, d.magnitude * fps);
                        }
                }
                float hj = (hips.position - lastHip).magnitude - a.speed / fps;
                if (!first || kp == k)
                {
                    a.n++; a.gripSum += g; a.gripMax = Mathf.Max(a.gripMax, g); a.offMax = Mathf.Max(a.offMax, og);
                    a.slips.Add(slip); a.slipMax = Mathf.Max(a.slipMax, slip); a.kneeMax = Mathf.Max(a.kneeMax, knee); a.kvfMax = Mathf.Max(a.kvfMax, kvf);
                    a.slideMax = Mathf.Max(a.slideMax, slide); a.hipJump = Mathf.Max(a.hipJump, hj);
                    if (g > 0.05f) a.gripBad++; if (slip > 2.0f) a.slipBad++;
                }
                lastRelW = relW;
            }
            else if (wg.weapon) lastRelW = mh.InverseTransformPoint(wg.weapon.position + wg.weapon.up * 0.6f * s0);
            haveLast = true; lastHip = hips.position; lastLf = lf.position; lastRf = rf.position;
            // ---- drive
            if (first && k > 0)
            {
                hero.transform.SetPositionAndRotation(startPos, startRot);                     // every clip from the same spot
                an.CrossFade(seq[k].st, 0.2f, 0, 0f);
            }
            spd = Mathf.MoveTowards(spd, seq[k].speed, 12f / fps); if (seq[k].st != "Boss_Locomotion") spd = 0;
            an.SetFloat("Speed", spd); hero.transform.position += hero.transform.forward * spd / fps;
            var q = Quaternion.Euler(0, hero.transform.eulerAngles.y, 0); Vector3 p = new Vector3(hips.position.x, 0, hips.position.z);
            Vector3[] dirs = { Quaternion.Euler(0, 15, 0) * Vector3.forward, Vector3.right, Vector3.back };
            for (int c = 0; c < 3; c++) { var o = q * dirs[c] * 7.5f + Vector3.up * 1.55f; cams[c].transform.SetPositionAndRotation(p + o, Quaternion.LookRotation(p + Vector3.up * 1.55f - (p + o))); }
            if (i == total - 1)
            {
                var js = new StringBuilder("[\n");
                for (int j = 0; j < accs.Count; j++)
                {
                    var a = accs[j]; var sl = a.slips.OrderBy(x => x).ToList(); float p95 = sl.Count > 0 ? sl[(int)(sl.Count * 0.95f)] : 0;
                    js.Append(System.FormattableString.Invariant($"{{\"state\":\"{a.st}\",\"speed\":{a.speed:0.00},\"start\":{starts[j] / (float)fps:0.00},\"frames\":{a.n},\"grip_mean\":{(a.n > 0 ? a.gripSum / a.n : 0):0.000},\"grip_max\":{a.gripMax:0.000},\"grip_bad_frames\":{a.gripBad},\"offgrip_max\":{a.offMax:0.000},\"sword_slip_max\":{a.slipMax:0.00},\"sword_slip_p95\":{p95:0.00},\"slip_bad_frames\":{a.slipBad},\"knee_splay_max\":{a.kneeMax:0.00},\"knee_over_feet_max\":{a.kvfMax:0.00},\"foot_slide_max\":{a.slideMax:0.00},\"hip_jump_max\":{a.hipJump:0.000}}}"));
                    js.Append(j < accs.Count - 1 ? ",\n" : "\n");
                }
                js.Append("]");
                File.WriteAllText(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_metrics.json"), js.ToString());
            }
        });
        return $"gate: {seq.Count} segments, {total} frames -> {outDir}";
    }
    public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}

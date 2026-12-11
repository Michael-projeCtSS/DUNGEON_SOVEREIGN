using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

/// U09 CP025 · Animation Factory quality audit (GD CP024: "sprawdź stopy, kolana, biodra, głowę, chwyt broni, przejścia, clipping").
/// Every humanoid clip installed in the project is played through a PlayableGraph (the runtime evaluation path, foot IK
/// on) on a reference character of a given anatomy and measured at N samples:
///   ground   lowest ankle / toe height against the bind pose (negative = through the floor)
///   slide    foot speed while in floor contact, in the ground frame (in-place clips: ground moves at -averageSpeed)
///   knee     frames where a bent knee points backwards (inverted joint)
///   head     largest head-to-spine angle (neck break)
///   hips     hips height range (crouch / fall depth)
///   loop     pose difference between the first and last frame for looping clips
///   hands    palm distance (two-handed grips must keep both hands on the weapon)
/// Output: reports/U09/data/anim_qa/<tag>.jsonl (one record per clip). Classification is joined in Python with
/// art/animation_catalog.json (tools/anim_factory/qa_report.py).
public static class U09AnimQA
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static string F(float v) => v.ToString("0.###", IC);

    static Vector3 Palm(Animator an, bool left)
    {
        var h = an.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var m = an.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        return m ? Vector3.Lerp(h.position, m.position, 0.55f) : h.position;
    }

    static IEnumerable<(string path, AnimationClip clip)> Clips()
    {
        var roots = new[] { "Assets/DungeonSovereign/Art/Animation", "Assets/DungeonSovereign/Animation" };
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", roots))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                if (!c.name.StartsWith("__preview__")) yield return (p, c);
        }
    }

    public static string Run(string prefab, string tag, int samples)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
        var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // no camera: a culled Animator would not evaluate
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        // bind pose references (character stands on y = 0)
        float ankleRest = Mathf.Min(B(HumanBodyBones.LeftFoot).position.y, B(HumanBodyBones.RightFoot).position.y);
        var lt = B(HumanBodyBones.LeftToes); var rt = B(HumanBodyBones.RightToes);
        float toeRest = lt && rt ? Mathf.Min(lt.position.y, rt.position.y) : ankleRest;
        float height = B(HumanBodyBones.Head).position.y;
        var outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/data/anim_qa"));
        Directory.CreateDirectory(outDir);
        var sb = new StringBuilder(); int n = 0, generic = 0;
        var seen = new HashSet<AnimationClip>();
        foreach (var (path, clip) in Clips())
        {
            if (!seen.Add(clip)) continue;
            if (!clip.humanMotion)
            {
                generic++;
                sb.Append("{\"tag\":\"" + tag + "\",\"path\":\"" + path + "\",\"clip\":\"" + Esc(clip.name) + "\",\"humanoid\":false,\"length_s\":" + F(clip.length) + "}\n");
                continue;
            }
            var g = PlayableGraph.Create("qa"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(true);
            var o = AnimationPlayableOutput.Create(g, "o", an); o.SetSourcePlayable(cp);
            float len = Mathf.Max(clip.length, 1e-3f); int N = samples; float dt = len / N;
            Vector3 vRoot = clip.averageSpeed * an.humanScale; vRoot.y = 0;
            var feet = new List<(Vector3 l, Vector3 r)>(); var hips = new List<Vector3>();
            float groundMin = 99, hipsMin = 99, hipsMax = -99, headMax = 0, gapMin = 99, gapSum = 0; int kneeInv = 0, kneeFrames = 0;
            Vector3[] first = null; float loopErr = 0;
            HumanBodyBones[] cmp = { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.Head, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };
            for (int k = 0; k <= N; k++)
            {
                cp.SetTime(Mathf.Min(k * dt, len - 1e-4f)); g.Evaluate(0f);
                Vector3 h = B(HumanBodyBones.Hips).position; hips.Add(h);
                hipsMin = Mathf.Min(hipsMin, h.y); hipsMax = Mathf.Max(hipsMax, h.y);
                Vector3 fl = B(HumanBodyBones.LeftFoot).position, fr = B(HumanBodyBones.RightFoot).position; feet.Add((fl, fr));
                float gy = Mathf.Min(fl.y - ankleRest, fr.y - ankleRest);
                if (lt && rt) gy = Mathf.Min(gy, Mathf.Min(lt.position.y, rt.position.y) - toeRest);
                groundMin = Mathf.Min(groundMin, gy);
                // knees: a bent knee must point forward (the character's forward from the hip line)
                Vector3 right = (B(HumanBodyBones.RightUpperLeg).position - B(HumanBodyBones.LeftUpperLeg).position).normalized;
                Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized;
                foreach (var (up, lo, ft) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
                {
                    Vector3 a = B(up).position, kn = B(lo).position, f = B(ft).position;
                    float bend = 180f - Vector3.Angle(a - kn, f - kn);
                    if (bend < 25f) continue;                                   // nearly straight legs: direction is noise
                    kneeFrames++;
                    Vector3 axis = (f - a).normalized; Vector3 off = (kn - a) - axis * Vector3.Dot(kn - a, axis);
                    if (Vector3.Dot(off, fwd) < -0.02f) kneeInv++;
                }
                Vector3 spine = B(HumanBodyBones.Neck).position - h, head = B(HumanBodyBones.Head).position - B(HumanBodyBones.Neck).position;
                var hd = B(HumanBodyBones.Head); var hdEnd = hd.childCount > 0 ? hd.GetChild(0).position - hd.position : head;
                headMax = Mathf.Max(headMax, Vector3.Angle(spine, hdEnd));
                float gap = Vector3.Distance(Palm(an, true), Palm(an, false)); gapMin = Mathf.Min(gapMin, gap); gapSum += gap;
                var pose = cmp.Select(b => B(b).position - h).ToArray();
                if (k == 0) first = pose; else if (k == N) loopErr = pose.Zip(first, (x, y) => Vector3.Distance(x, y)).Average();
            }
            g.Destroy();
            // ground frame: an in-place clip (hips do not travel) moves the ground at -averageSpeed under the character
            Vector3 drift = hips[N] - hips[0]; drift.y = 0;
            Vector3 groundVel = drift.magnitude < 0.3f * vRoot.magnitude * len ? -vRoot : Vector3.zero;
            var slides = new List<float>();
            for (int k = 1; k <= N; k++)
            {
                foreach (var side in new[] { 0, 1 })
                {
                    Vector3 p0 = side == 0 ? feet[k - 1].l : feet[k - 1].r, p1 = side == 0 ? feet[k].l : feet[k].r;
                    if (Mathf.Max(p0.y, p1.y) > ankleRest + 0.025f) continue;           // foot in the air
                    Vector3 v = (p1 - p0) / dt; v.y = 0; slides.Add((v - groundVel).magnitude);
                }
            }
            slides.Sort(); float slideMed = slides.Count > 0 ? slides[slides.Count / 2] : -1; float contact = slides.Count / (2f * N);
            sb.Append("{\"tag\":\"" + tag + "\",\"path\":\"" + path + "\",\"clip\":\"" + Esc(clip.name) + "\",\"humanoid\":true" +
                      ",\"length_s\":" + F(clip.length) + ",\"loop\":" + (clip.isLooping ? "true" : "false") +
                      ",\"speed_m_s\":" + F(vRoot.magnitude) + ",\"in_place\":" + (groundVel != Vector3.zero ? "true" : "false") +
                      ",\"ground_min_m\":" + F(groundMin) + ",\"slide_med_m_s\":" + F(slideMed) + ",\"contact_share\":" + F(contact) +
                      ",\"knee_inverted_frames\":" + kneeInv + ",\"knee_bent_frames\":" + kneeFrames +
                      ",\"head_spine_max_deg\":" + F(headMax) + ",\"hips_min_m\":" + F(hipsMin) + ",\"hips_max_m\":" + F(hipsMax) +
                      ",\"loop_err_m\":" + F(loopErr) + ",\"hand_gap_min_m\":" + F(gapMin) + ",\"hand_gap_mean_m\":" + F(gapSum / (N + 1)) +
                      ",\"ref_height_m\":" + F(height) + "}\n");
            n++;
        }
        Object.DestroyImmediate(go);
        File.WriteAllText(Path.Combine(outDir, tag + ".jsonl"), sb.ToString(), new UTF8Encoding(false));
        return $"{tag}: humanoid {n}, generic {generic} -> {outDir}";
    }

    static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}

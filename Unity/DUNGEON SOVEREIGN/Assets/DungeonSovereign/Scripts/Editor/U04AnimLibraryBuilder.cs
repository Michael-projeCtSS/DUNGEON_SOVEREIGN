using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U04 animation library trial: catalogue every humanoid clip found under Art/Animation/Library/, map logical
    /// motions by name, build one shared AnimatorController and measure the retarget on six race bases
    /// (feet vs ground, hips drop, hand reach). Numbers flag problems; natural motion is judged by a person.
    /// </summary>
    public static class U04AnimLibraryBuilder
    {
        public const string Library = AnimationLibraryPostprocessor.Root;
        public const string DataRoot = "Assets/DungeonSovereign/Data/Animation/";
        public const string CatalogPath = DataRoot + "AnimationCatalog_Library.asset";
        public const string ControllerPath = DataRoot + "AC_Library.controller";
        public static readonly string[] TrialRaces =
        {
            "U03F/PF_U03F_HumanMale", "U03/PF_U03_OrcMale", "U03F/PF_U03F_TrollMale", "U03/PF_U03_DwarfMale",
            "U03F/PF_U03F_MinotaurMale", "U03F/PF_U03F_WerewolfMale",
        };

        /// Name hints per logical motion, most specific first (matched case-insensitively against clip names).
        static readonly Dictionary<string, string[]> Hints = new()
        {
            [MotionId.Idle] = new[] { "idle_loop", "idle" },
            [MotionId.Walk] = new[] { "walk_loop", "walk_fwd", "walk_forward", "walk" },
            [MotionId.Run] = new[] { "jog_fwd", "run_loop", "run_fwd", "jog", "run", "sprint" },
            [MotionId.Attack1H] = new[] { "sword_regular_a", "sword_attack", "sword", "slash", "punch" },
            [MotionId.Attack2H] = new[] { "sword_regular_c", "sword_heavy", "2h", "heavy", "sword_regular_b" },
            [MotionId.CastOffense] = new[] { "spell_simple_shoot", "spell_shoot", "spell", "cast" },
            [MotionId.CastHeal] = new[] { "spell_simple_idle", "spell_simple_enter", "heal", "spell" },
            [MotionId.Hit] = new[] { "hit_chest", "hit_head", "hit", "knockback" },
            [MotionId.Death] = new[] { "death01", "death_01", "death" },
            [MotionId.Block] = new[] { "block", "shield" },
            [MotionId.Interact] = new[] { "interact", "pickup", "pick_up", "use" },
        };

        public static List<AnimationClip> LibraryClips()
        {
            if (!AssetDatabase.IsValidFolder(Library.TrimEnd('/'))) return new List<AnimationClip>();
            return AssetDatabase.FindAssets("t:AnimationClip", new[] { Library.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                // U04 trial = the CC0 Quaternius libraries only; Mixamo (U09, local-only licence) has its own catalogue
                .Where(p => !p.Contains("/Mixamo/"))
                .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__preview__") && c.isHumanMotion).ToList();
        }

        static string LibraryName(AnimationClip c)
        {
            var p = AssetDatabase.GetAssetPath(c).ToLowerInvariant();
            return p.Contains("library_2") || p.Contains("ual2") || p.Contains("library 2") ? "Quaternius UAL2 Standard" : "Quaternius UAL1 Standard";
        }

        public static string BuildCatalog()
        {
            var clips = LibraryClips();
            if (clips.Count == 0) return "NOT RUN: no humanoid clips under " + Library + " (owner download pending)";
            Directory.CreateDirectory(DataRoot);
            var cat = AssetDatabase.LoadAssetAtPath<AnimationCatalog>(CatalogPath);
            if (cat == null) { cat = ScriptableObject.CreateInstance<AnimationCatalog>(); AssetDatabase.CreateAsset(cat, CatalogPath); }
            cat.entries.Clear();
            var used = new HashSet<AnimationClip>();
            foreach (var m in MotionId.All)
            {
                AnimationClip hit = null;
                foreach (var h in Hints[m])
                {
                    hit = clips.Where(c => !used.Contains(c) || m == MotionId.CastHeal).FirstOrDefault(c => c.name.ToLowerInvariant().Contains(h));
                    if (hit != null) break;
                }
                if (hit != null) used.Add(hit);
                cat.entries.Add(new CatalogEntry
                {
                    motion = m, clip = hit, sourceClip = hit != null ? hit.name : "", library = hit != null ? LibraryName(hit) : "",
                    license = hit != null ? "CC0 1.0 (verify LICENSE in the downloaded zip)" : "",
                    status = ClipStatus.LibraryTrial, notes = hit != null ? "" : "no matching clip name: map by hand",
                });
            }
            EditorUtility.SetDirty(cat);
            BuildController(cat);
            AssetDatabase.SaveAssets();
            var sb = new StringBuilder($"catalog: {clips.Count} clips; ");
            foreach (var e in cat.entries) sb.Append($"{e.motion}={(e.clip != null ? e.clip.name : "-")}; ");
            return sb.ToString();
        }

        static void BuildController(AnimationCatalog cat)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ac.layers[0].stateMachine;
            foreach (var e in cat.entries.Where(e => e.clip != null))
            {
                var s = sm.AddState(e.motion);
                s.motion = e.clip;
                s.iKOnFeet = MotionId.Loops.Contains(e.motion);
                if (e.motion == MotionId.Idle) sm.defaultState = s;
            }
        }

        /// Six race bases play every catalogued clip; per frame we measure sole height, hips height and hand reach.
        public static string Trial(string outJson)
        {
            var cat = AssetDatabase.LoadAssetAtPath<AnimationCatalog>(CatalogPath);
            if (cat == null || cat.entries.All(e => e.clip == null)) return "NOT RUN: catalogue empty";
            var sb = new StringBuilder("{\"races\":[");
            bool firstRace = true;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var key in TrialRaces)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/Characters/{key}.prefab");
                if (pf == null) continue;
                var go = Object.Instantiate(pf);
                var an = go.GetComponentInChildren<Animator>();
                if (an == null || an.avatar == null || !an.avatar.isHuman) { Object.DestroyImmediate(go); continue; }
                Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
                float bindHips = B(HumanBodyBones.Hips).position.y;
                float bindSole = Mathf.Min(B(HumanBodyBones.LeftFoot).position.y, B(HumanBodyBones.RightFoot).position.y);
                float arm = Vector3.Distance(B(HumanBodyBones.RightUpperArm).position, B(HumanBodyBones.RightLowerArm).position)
                          + Vector3.Distance(B(HumanBodyBones.RightLowerArm).position, B(HumanBodyBones.RightHand).position);
                sb.Append(firstRace ? "" : ",").Append($"{{\"race\":\"{key.Split('/')[1]}\",\"bind_hips\":{bindHips:F3},\"bind_sole\":{bindSole:F3},\"clips\":[");
                firstRace = false;
                bool firstClip = true;
                foreach (var e in cat.entries.Where(e => e.clip != null))
                {
                    var graph = PlayableGraph.Create("trial");
                    var output = AnimationPlayableOutput.Create(graph, "o", an);
                    var play = AnimationClipPlayable.Create(graph, e.clip);
                    play.SetApplyFootIK(MotionId.Loops.Contains(e.motion));
                    output.SetSourcePlayable(play);
                    float minSole = 99, maxSoleMin = -99, minHips = 99, maxReach = 0;
                    int n = 30;
                    for (int i = 0; i <= n; i++)
                    {
                        play.SetTime(e.clip.length * i / n);
                        graph.Evaluate();
                        float l = B(HumanBodyBones.LeftFoot).position.y, r = B(HumanBodyBones.RightFoot).position.y;
                        minSole = Mathf.Min(minSole, Mathf.Min(l, r));
                        maxSoleMin = Mathf.Max(maxSoleMin, Mathf.Min(l, r));
                        minHips = Mathf.Min(minHips, B(HumanBodyBones.Hips).position.y);
                        maxReach = Mathf.Max(maxReach, Vector3.Distance(B(HumanBodyBones.RightUpperArm).position, B(HumanBodyBones.RightHand).position) / arm);
                    }
                    graph.Destroy();
                    // flags: sole below bind sole (ground penetration), lowest foot floating in a grounded loop, arm over-extension
                    var flags = new List<string>();
                    if (minSole < bindSole - 0.04f) flags.Add("foot_below_ground");
                    if (MotionId.Loops.Contains(e.motion) && maxSoleMin > bindSole + 0.10f) flags.Add("both_feet_off_ground");
                    if (maxReach > 1.02f) flags.Add("arm_overextended");
                    sb.Append(firstClip ? "" : ",").Append($"{{\"motion\":\"{e.motion}\",\"clip\":\"{e.clip.name}\",\"length\":{e.clip.length:F2},");
                    sb.Append($"\"min_sole\":{minSole - bindSole:F3},\"max_lowest_sole\":{maxSoleMin - bindSole:F3},\"min_hips_ratio\":{minHips / bindHips:F3},\"max_reach\":{maxReach:F3},");
                    sb.Append($"\"flags\":[{string.Join(",", flags.Select(f => $"\"{f}\""))}]}}");
                    firstClip = false;
                }
                sb.Append("]}");
                Object.DestroyImmediate(go);
            }
            sb.Append("]}");
            File.WriteAllText(outJson, sb.ToString());
            return sb.ToString();
        }
    }
}

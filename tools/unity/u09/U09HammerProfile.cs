using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// CP026 Animation Factory: weapon profile "one-handed hammer + shield" (GD CP025 §3-4: hammer animations, not sword).
// Every attack candidate is sampled on the real character (HERO-TANK-C-MOD, its Humanoid avatar) and classified by the
// path of the weapon hand relative to the body: OVERHEAD (hammer: the hand rises above the head and comes down through
// the shoulder line), DIAGONAL, HORIZONTAL (sword cut) or THRUST. Only PASS clips (anim_qa.csv) may enter the profile.
public static class U09HammerProfile
{
    const string Prefab = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_TANK_C_MOD.prefab";
    static readonly string[] Libs = {
        "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/Pro Sword and Shield Pack/",
        "Assets/DungeonSovereign/Art/Animation/Library/Quaternius/",
        "Assets/DungeonSovereign/Animation/U09/" };

    public static string Run(string csv, string outJson, bool apply)
    {
        var verdict = new Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(csv).Skip(1)) { var c = line.Split(';'); if (c.Length >= 14) verdict[c[0]] = c[13]; }
        var want = new[] { "sword and shield attack", "sword and shield slash", "sword and shield kick", "Sword_Regular", "Sword_Heavy", "Boss_Attack2H", "Shield_OneShot", "Punch_" };
        var clips = new List<(string path, AnimationClip clip)>();
        foreach (var lib in Libs)
            foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { lib.TrimEnd('/') }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                {
                    if (c.name.StartsWith("__")) continue;
                    var n = c.name.Replace("Armature|", "");
                    if (want.Any(w => n.StartsWith(w)) && !clips.Any(x => x.clip.name == c.name)) clips.Add((p, c));
                }
            }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        var an = go.GetComponentInChildren<Animator>();
        var hand = an.GetBoneTransform(HumanBodyBones.RightHand); var head = an.GetBoneTransform(HumanBodyBones.Head);
        var rs = an.GetBoneTransform(HumanBodyBones.RightUpperArm); var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        var rows = new List<(string name, string path, string v, string kind, float score, string json)>();
        AnimationMode.StartAnimationMode();
        try
        {
            foreach (var (path, clip) in clips)
            {
                if (!clip.humanMotion) continue;
                int N = Mathf.Max(24, Mathf.RoundToInt(clip.length * 30));
                var hp = new List<Vector3>(); float headY = 0, shY = 0;
                for (int i = 0; i <= N; i++)
                {
                    AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(go, clip, clip.length * i / N); AnimationMode.EndSampling();
                    var local = go.transform.InverseTransformPoint(hand.position) - go.transform.InverseTransformPoint(hips.position);
                    hp.Add(local); headY += go.transform.InverseTransformPoint(head.position).y - go.transform.InverseTransformPoint(hips.position).y; shY += go.transform.InverseTransformPoint(rs.position).y - go.transform.InverseTransformPoint(hips.position).y;
                }
                headY /= N + 1; shY /= N + 1;
                // strike = the fastest stretch of the hand path; its direction decides the kind
                int bi = 1; float bv = 0;
                for (int i = 1; i < hp.Count; i++) { float v = (hp[i] - hp[i - 1]).magnitude; if (v > bv) { bv = v; bi = i; } }
                int a = Mathf.Max(0, bi - 4), b = Mathf.Min(hp.Count - 1, bi + 4);
                var stroke = hp[b] - hp[a];
                float peak = hp.Max(p => p.y);
                float drop = Mathf.Max(0, hp.Take(b + 1).Skip(Mathf.Max(0, bi - 15)).Max(p => p.y) - hp.Skip(bi).Take(15).Min(p => p.y));
                float horiz = new Vector2(stroke.x, stroke.z).magnitude, vert = -stroke.y;
                string kind = peak > headY - 0.02f && drop > 0.35f && vert > 0.6f * horiz ? "OVERHEAD"
                            : vert > 0.35f * horiz && drop > 0.2f ? "DIAGONAL"
                            : Mathf.Abs(stroke.z) > Mathf.Abs(stroke.x) * 1.4f ? "THRUST" : "HORIZONTAL";
                float score = (peak - shY) * 1.5f + drop + Mathf.Max(0, vert - horiz) * 0.5f;
                var nm = clip.name.Replace("Armature|", "");
                verdict.TryGetValue(nm, out var vd); if (vd == null) verdict.TryGetValue(clip.name, out vd);
                rows.Add((clip.name, path, vd ?? "NOT AUDITED", kind, score,
                    System.FormattableString.Invariant($"{{\"clip\": \"{clip.name}\", \"source\": \"{path}\", \"qa\": \"{vd ?? "NOT AUDITED"}\", \"kind\": \"{kind}\", \"hammer_score\": {score:0.00}, \"hand_peak_over_head_m\": {peak - headY:0.00}, \"drop_m\": {drop:0.00}, \"length_s\": {clip.length:0.00}}}")));
            }
        }
        finally { AnimationMode.StopAnimationMode(); Object.DestroyImmediate(go); }
        rows = rows.OrderByDescending(r => r.kind == "OVERHEAD").ThenByDescending(r => r.kind == "DIAGONAL").ThenByDescending(r => r.score).ToList();
        var chosen = rows.Where(r => r.v == "PASS" && (r.kind == "OVERHEAD" || r.kind == "DIAGONAL") && !r.name.Contains("2H")).ToList();
        var sb = new StringBuilder("{\n \"profile\": \"one-handed hammer + shield (HERO-TANK-C-MOD, dwarf anatomy)\",\n \"method\": \"weapon-hand path sampled on the character's Humanoid avatar; OVERHEAD = hand above the head then a drop > 0.35 m in the fastest stroke; only qa PASS clips may be chosen\",\n");
        sb.Append($" \"chosen_attack\": {(chosen.Count > 0 ? "\"" + chosen[0].name + "\"" : "null")},\n \"chosen_alternates\": [{string.Join(", ", chosen.Skip(1).Take(3).Select(r => "\"" + r.name + "\""))}],\n \"candidates\": [\n  ");
        sb.Append(string.Join(",\n  ", rows.Select(r => r.json))).Append("\n ]\n}\n");
        File.WriteAllText(outJson, sb.ToString());
        string applied = "";
        if (apply && chosen.Count > 0)
        {
            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>("Assets/DungeonSovereign/Animation/U09/AOC_U09_HeroTank_SS.overrideController");
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); aoc.GetOverrides(pairs);
            var pick = AssetDatabase.LoadAllAssetsAtPath(chosen[0].path).OfType<AnimationClip>().First(c => c.name == chosen[0].name);
            for (int i = 0; i < pairs.Count; i++) if (pairs[i].Key.name == "UAL_Sword_Regular_A") { applied = $"Attack: {pairs[i].Value?.name} -> {pick.name}"; pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, pick); }
            aoc.ApplyOverrides(pairs); EditorUtility.SetDirty(aoc); AssetDatabase.SaveAssets();
        }
        return string.Join("\n", rows.Select(r => $"{r.kind,-10} {r.score,5:0.00} {r.v,-5} {r.name}")) + "\n" + applied;
    }
}

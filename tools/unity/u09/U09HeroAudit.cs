using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// VIS-D/E (U09): data audit of the five vertical-slice heroes - meshes (separate weapon/helmet/cape?), triangles,
/// materials and texture slots, avatar, and the animation library against the directive's required motion list.
///   U09HeroAudit.Run(outJson)
public static class U09HeroAudit
{
    static readonly string[] Heroes =
    {
        "Characters/Heroes/PF_U09_HERO_TANK_C_MOD", "Characters/Heroes/PF_U09_HERO_HEALER", "Characters/Heroes/PF_U09_HERO_ROGUE",
        "Characters/Heroes/PF_U09_HERO_HUNTER", "Characters/Heroes/PF_U09_HERO_MAGE",
    };

    // required library (OPERATION VISUAL OVERHAUL, phase E) → keywords matched in state and clip names
    static readonly (string need, string[] keys)[] Need =
    {
        ("idle", new[] { "idle" }), ("combat idle", new[] { "combatidle", "combat_idle", "ready", "battleidle", "fightidle" }),
        ("walk", new[] { "walk" }), ("run", new[] { "run", "jog", "sprint" }), ("start", new[] { "start" }), ("stop", new[] { "stop" }),
        ("turn", new[] { "turn" }), ("melee", new[] { "attack", "melee", "slash", "swing", "strike", "stab" }),
        ("heavy", new[] { "heavy", "power", "slam" }), ("ranged", new[] { "shoot", "bow", "ranged", "throw", "fire" }),
        ("cast start", new[] { "caststart", "cast_start", "castin", "cast_in" }), ("cast loop", new[] { "castloop", "cast_loop", "channel" }),
        ("cast release", new[] { "castrelease", "cast_release", "castout", "release", "cast" }), ("heal", new[] { "heal" }),
        ("block", new[] { "block", "parry" }), ("hit", new[] { "hit", "impact", "react" }), ("stagger", new[] { "stagger", "stun" }),
        ("dodge", new[] { "dodge", "roll", "evade" }), ("death", new[] { "death", "die", "dead" }),
    };

    public static string Run(string outPath)
    {
        var sb = new StringBuilder();
        var rows = new List<string>();
        foreach (var path in Heroes)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/" + path + ".prefab");
            if (!go) { rows.Add($"{{\"prefab\":\"{path}\",\"missing\":true}}"); continue; }
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var mr = go.GetComponentsInChildren<MeshRenderer>(true);
            int tris = smr.Sum(s => s.sharedMesh ? s.sharedMesh.triangles.Length / 3 : 0) + mr.Sum(m => m.GetComponent<MeshFilter>()?.sharedMesh is Mesh me ? me.triangles.Length / 3 : 0);
            var parts = smr.Select(s => s.name + ":" + (s.sharedMesh ? s.sharedMesh.triangles.Length / 3 : 0) + ":b" + s.bones.Length)
                .Concat(mr.Select(m => m.name + ":static")).ToList();
            string Kind(string n)
            {
                n = n.ToLowerInvariant();
                if (new[] { "sword", "hammer", "mace", "axe", "dagger", "bow", "staff", "wand", "crossbow", "weapon", "spear" }.Any(n.Contains)) return "weapon";
                if (n.Contains("shield")) return "shield";
                if (new[] { "helm", "hood", "hat", "cowl" }.Any(n.Contains)) return "head";
                if (new[] { "cape", "cloak", "robe", "mantle" }.Any(n.Contains)) return "cape";
                return null;
            }
            var kinds = smr.Select(s => s.name).Concat(mr.Select(m => m.name)).Concat(go.GetComponentsInChildren<Transform>(true).Select(t => t.name))
                .Select(Kind).Where(k => k != null).Distinct().ToList();
            var mats = smr.SelectMany(s => s.sharedMaterials).Concat(mr.SelectMany(m => m.sharedMaterials)).Where(m => m).Distinct().ToList();
            var matInfo = mats.Select(m => $"{m.name}|{m.shader.name}|alb:{(m.HasTexture("_BaseMap") && m.GetTexture("_BaseMap") ? 1 : 0)}|nrm:{(m.HasTexture("_BumpMap") && m.GetTexture("_BumpMap") ? 1 : 0)}|mask:{(m.HasTexture("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") ? 1 : 0)}").ToList();
            var anim = go.GetComponentInChildren<Animator>(true);
            var ctrl = anim ? anim.runtimeAnimatorController : null;
            var clips = ctrl ? ctrl.animationClips.Where(c => c).Select(c => c.name).Distinct().ToList() : new List<string>();
            var states = new List<string>();
            if (ctrl is UnityEditor.Animations.AnimatorController ac)
                foreach (var l in ac.layers) Walk(l.stateMachine, states);
            var hay = clips.Concat(states).Select(x => x.ToLowerInvariant().Replace(" ", "")).ToList();
            var have = Need.Where(n => n.keys.Any(k => hay.Any(h => h.Contains(k)))).Select(n => n.need).ToList();
            var miss = Need.Select(n => n.need).Except(have).ToList();
            rows.Add("{" + $"\"prefab\":\"{path}\",\"tris\":{tris},\"renderers\":{smr.Length + mr.Length},\"separate\":[{string.Join(",", kinds.Select(Q))}]," +
                $"\"parts\":[{string.Join(",", parts.Select(Q))}],\"materials\":[{string.Join(",", matInfo.Select(Q))}]," +
                $"\"avatar\":\"{(anim && anim.avatar ? (anim.avatar.isHuman ? "humanoid" : "generic") + ":" + anim.avatar.name : "none")}\",\"controller\":\"{(ctrl ? ctrl.name : "none")}\"," +
                $"\"clips\":[{string.Join(",", clips.Select(Q))}],\"states\":[{string.Join(",", states.Distinct().Select(Q))}],\"have\":[{string.Join(",", have.Select(Q))}],\"missing\":[{string.Join(",", miss.Select(Q))}]" + "}");
        }
        File.WriteAllText(outPath, "[\n" + string.Join(",\n", rows) + "\n]\n");
        return outPath;
    }

    static void Walk(UnityEditor.Animations.AnimatorStateMachine sm, List<string> outList)
    {
        foreach (var s in sm.states) outList.Add(s.state.name);
        foreach (var c in sm.stateMachines) Walk(c.stateMachine, outList);
    }

    static string Q(string s) => "\"" + (s ?? "").Replace("\\", "/").Replace("\"", "'") + "\"";
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// U09 · dedicated Death Sovereign boss animations, authored as Humanoid muscle clips from keyposes.
/// Keys are deltas from the DS rest stance (first frame of the base idle), written with semantic helpers whose signs
/// were measured on the DS avatar (U09MuscleNum: Front-Back + = backward, Down-Up + = up, Stretch + = straighter,
/// In-Out + = outward). Each key inherits the previous key and overrides what it names. Every boss clip also carries
/// the Animator curves OffHandIK / WeaponPlant (WeaponGrip Curve mode) and may move the planted-sword anchor.
public static class U09BossAnim
{
    const string Dir = "Assets/DungeonSovereign/Animation/U09/Boss/";
    const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DeathSovereign.controller";
    const string Prefab = "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v2.prefab";
    const string BaseIdle = "Idle";
    const float HumanScale = 1.602823f;
    const string Out = "../../reports/U09/unity/ds_boss_anim/";

    sealed class Spec
    {
        public string name; public float len; public bool loop; public string keys; public string note;
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clip specs. Units: muscle deltas (about +-1 = full range); dy/dz/dx metres; yaw/pitch/roll degrees (pitch + = bow);
    // off/plant 0..1 (grip curves); ax/ay/az planted-anchor local position (metres, default -0.05 1.98 0.75).
    // L = character's left (sword hand), R = right (free hand).
    static readonly Spec[] Specs =
    {
        new() { name = "Boss_Idle", len = 4.0f, loop = true, note = "majestic idle: chest up, slow breath, head sweeps the room",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15 R.fwd=0.05 L.spread=0.06 R.spread=0.06 turn=0
                     1.0: lean=-0.13 R.shrug=0.04 L.shrug=0.04 dy=0.012 turn=0.12
                     2.0: lean=-0.10 R.shrug=0 L.shrug=0 dy=0 turn=0.05
                     3.0: lean=-0.13 R.shrug=0.04 L.shrug=0.04 dy=0.012 turn=-0.10" },

        new() { name = "Boss_March", len = 1.8f, loop = true, note = "slow heavy march, in place (2 steps / cycle, about 1.1 m/s)",
            keys = @"0: lean=0.06 L.hip=0.32 L.knee=0.05 L.ankle=0.10 R.hip=-0.26 R.knee=0.18 R.ankle=-0.05 dy=-0.05 twist=0.05 R.fwd=-0.18 L.fwd=0.12 L.bend=0.15 R.bend=0.2 side=0
                     0.45: L.hip=0.05 L.knee=0.08 L.ankle=0 R.hip=0.20 R.knee=0.75 R.ankle=0.15 dy=0.03 twist=0 R.fwd=0 L.fwd=0.06 side=-0.06
                     0.9: L.hip=-0.26 L.knee=0.18 L.ankle=-0.05 R.hip=0.32 R.knee=0.05 R.ankle=0.10 dy=-0.05 twist=-0.05 R.fwd=0.18 L.fwd=0.0 side=0
                     1.35: L.hip=0.20 L.knee=0.75 L.ankle=0.15 R.hip=0.05 R.knee=0.08 R.ankle=0 dy=0.03 twist=0 R.fwd=0 L.fwd=0.06 side=0.06" },

        new() { name = "Boss_RestSword", len = 4.0f, loop = true, note = "standing, sword planted in front, both hands on the pommel",
            keys = @"0: plant=1 off=1 lean=-0.06 nod=0.05 L.fwd=0.45 R.fwd=0.45 L.bend=0.45 R.bend=0.45 L.raise=-0.05 R.raise=-0.05 L.spread=0.08 R.spread=0.08
                     2.0: lean=-0.09 dy=0.01 nod=0.02
                     4.0: lean=-0.06 dy=0 nod=0.05" },

        new() { name = "Boss_RaiseSword", len = 3.0f, loop = false, note = "from the planted rest: pulls the sword up, lifts it overhead, settles into the two-handed guard",
            keys = @"0: plant=1 off=1 lean=-0.06 nod=0.05 L.fwd=0.45 R.fwd=0.45 L.bend=0.45 R.bend=0.45 L.raise=-0.05 R.raise=-0.05 L.spread=0.08 R.spread=0.08
                     0.5: plant=1 lean=0.10 nod=0.10 dy=-0.06 L.knee=0.12 R.knee=0.12
                     1.0: plant=0 off=1 lean=-0.12 nod=-0.15 dy=0.02 L.fwd=0.95 R.fwd=0.95 L.bend=0.35 R.bend=0.35 L.raise=0.15 R.raise=0.15 L.knee=0 R.knee=0
                     1.6: lean=-0.18 nod=-0.25 L.fwd=1.25 R.fwd=1.25 L.bend=0.25 R.bend=0.25
                     2.3: lean=0.04 nod=0 dy=-0.04 L.fwd=0.55 R.fwd=0.55 L.bend=0.75 R.bend=0.75 L.raise=0.05 R.raise=0.05 L.wrist=0.8 L.hip=0.15 R.hip=-0.12 L.knee=0.10 R.knee=0.10 twist=0.10
                     3.0: lean=0.06" },

        new() { name = "Boss_CombatStance", len = 2.6f, loop = true, note = "royal guard: wide stance, sword two-handed diagonally in front",
            keys = @"0: off=1 lean=0.05 twist=0.10 dy=-0.05 L.hip=0.15 R.hip=-0.12 L.knee=0.10 R.knee=0.12 L.spread=0.12 R.spread=0.12 L.fwd=0.55 R.fwd=0.55 L.bend=0.75 R.bend=0.75 L.raise=0.05 R.raise=0.05 L.wrist=0.8
                     1.3: dy=-0.07 lean=0.07 twist=0.12
                     2.6: dy=-0.05 lean=0.05 twist=0.10" },

        new() { name = "Boss_Attack2H_Overhead", len = 2.2f, loop = false, note = "two-handed overhead cleave: slow wind-up, heavy fall, recovery",
            keys = @"0: off=1 lean=0.05 twist=0.10 dy=-0.05 L.hip=0.15 R.hip=-0.12 L.knee=0.10 R.knee=0.12 L.spread=0.12 R.spread=0.12 L.fwd=0.55 R.fwd=0.55 L.bend=0.75 R.bend=0.75 L.raise=0.05 R.raise=0.05 L.wrist=0.8
                     0.7: lean=-0.22 twist=0.0 dy=0.02 L.fwd=1.30 R.fwd=1.30 L.bend=0.45 R.bend=0.45 L.raise=0.25 R.raise=0.25 nod=-0.2 L.knee=0 R.knee=0
                     0.95: lean=0.25 dy=-0.10 L.fwd=0.70 R.fwd=0.70 L.bend=0.05 R.bend=0.05 L.raise=0.0 R.raise=0.0 nod=0.15 L.knee=0.25 R.knee=0.25 L.hip=0.30
                     1.15: lean=0.38 dy=-0.18 L.fwd=0.35 R.fwd=0.35 L.bend=0.0 R.bend=0.0 nod=0.25 L.knee=0.35 R.knee=0.30
                     1.6: lean=0.30 dy=-0.15
                     2.2: lean=0.05 twist=0.10 dy=-0.05 L.fwd=0.55 R.fwd=0.55 L.bend=0.75 R.bend=0.75 L.raise=0.05 R.raise=0.05 L.wrist=0.8 nod=0 L.knee=0.10 R.knee=0.12 L.hip=0.15" },

        new() { name = "Boss_Attack2H_Sweep", len = 2.2f, loop = false, note = "two-handed horizontal sweep from the left shoulder across the front",
            keys = @"0: off=1 lean=0.05 twist=0.10 dy=-0.05 L.hip=0.15 R.hip=-0.12 L.knee=0.10 R.knee=0.12 L.spread=0.12 R.spread=0.12 L.fwd=0.55 R.fwd=0.55 L.bend=0.75 R.bend=0.75 L.raise=0.05 R.raise=0.05 L.wrist=0.8
                     0.8: twist=-0.55 yaw=-25 lean=0.0 L.raise=0.55 R.raise=0.15 L.fwd=0.35 R.fwd=0.85 L.bend=0.55 R.bend=0.60 dy=-0.03
                     1.1: twist=0.10 yaw=0 L.raise=0.40 R.raise=0.40 L.fwd=0.85 R.fwd=0.85 L.bend=0.10 R.bend=0.10 lean=0.12 dy=-0.10
                     1.35: twist=0.65 yaw=30 L.raise=0.20 R.raise=0.55 L.fwd=0.80 R.fwd=0.35 L.bend=0.25 R.bend=0.35 lean=0.15 dy=-0.12
                     1.8: twist=0.55 yaw=22 dy=-0.10
                     2.2: lean=0.05 twist=0.10 yaw=0 dy=-0.05 L.fwd=0.55 R.fwd=0.55 L.bend=0.75 R.bend=0.75 L.raise=0.05 R.raise=0.05 L.wrist=0.8" },

        new() { name = "Boss_Summon", len = 3.2f, loop = false, note = "summon undead: free hand rises palm up, then drives down to the floor; the dead answer",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     0.9: R.raise=0.75 R.fwd=0.35 R.bend=0.25 R.twist=-0.3 lean=-0.20 nod=-0.25 dy=0.02
                     1.5: R.raise=0.95 R.fwd=0.45 R.bend=0.10 lean=-0.25 nod=-0.30
                     1.9: R.raise=0.10 R.fwd=0.95 R.bend=0.05 lean=0.40 nod=0.30 dy=-0.32 L.knee=0.45 R.knee=0.45 L.hip=0.35 R.hip=0.20 R.wrist=-0.4
                     2.5: dy=-0.30 lean=0.36
                     3.2: lean=-0.10 nod=-0.05 R.raise=0.08 R.fwd=0 R.bend=0.15 R.twist=0 R.wrist=0 dy=0 L.knee=0 R.knee=0 L.hip=0 R.hip=0" },

        new() { name = "Boss_CastIce", len = 2.4f, loop = false, note = "frost bolt: free hand draws back by the shoulder, then thrusts forward palm out",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     0.7: twist=-0.30 R.raise=0.35 R.fwd=-0.10 R.bend=0.95 R.wrist=0.4 lean=-0.04 L.hip=0.12 R.hip=-0.10
                     1.05: twist=0.25 R.raise=0.30 R.fwd=0.95 R.bend=0.0 R.wrist=0.7 lean=0.12 dy=-0.05 L.knee=0.12
                     1.6: twist=0.20 lean=0.10
                     2.4: twist=0 R.raise=0.08 R.fwd=0 R.bend=0.15 R.wrist=0 lean=-0.10 dy=0 L.hip=0 R.hip=0 L.knee=0" },

        new() { name = "Boss_CastSoul", len = 2.6f, loop = false, note = "soul drain: claw reaches out, then pulls the soul back to the chest",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     0.6: R.raise=0.45 R.fwd=1.20 R.bend=0.05 R.wrist=0.7 lean=0.18 twist=0.25 nod=0.10 dy=-0.05 L.knee=0.12 R.knee=0.12
                     1.3: R.raise=0.40 R.fwd=1.15 R.bend=0.10 R.wrist=0.8 lean=0.20
                     1.8: R.raise=0.30 R.fwd=0.55 R.bend=1.25 R.wrist=-0.3 lean=-0.25 twist=-0.15 nod=-0.20 dy=0.02 L.knee=0 R.knee=0
                     2.6: R.raise=0.08 R.fwd=0 R.bend=0.15 R.wrist=0 lean=-0.10 twist=0 nod=-0.05 dy=0" },

        new() { name = "Boss_Aura", len = 3.0f, loop = false, note = "aura of the frozen crown: arms open wide, chest lifts, head back",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     0.6: lean=0.12 nod=0.25 dy=-0.08 L.raise=0.0 R.raise=0.0 L.fwd=0.25 R.fwd=0.25 L.bend=0.6 R.bend=0.6 L.knee=0.15 R.knee=0.15
                     1.3: lean=-0.35 nod=-0.40 dy=0.04 L.raise=0.70 R.raise=0.80 L.fwd=0.15 R.fwd=0.15 L.bend=0.10 R.bend=0.05 L.knee=0 R.knee=0 R.wrist=0.4
                     2.2: lean=-0.32 nod=-0.35
                     3.0: lean=-0.10 nod=-0.05 dy=0 L.raise=0.05 R.raise=0.08 L.fwd=0.10 R.fwd=0 L.bend=0.10 R.bend=0.15 R.wrist=0" },

        new() { name = "Boss_ThroneSit", len = 5.0f, loop = true, note = "seated on the throne, sword planted between the knees, both hands on the pommel",
            keys = @"0: plant=1 off=1 ax=-0.02 ay=1.65 az=0.58 dy=-0.45 dz=0.05 L.hip=1.10 R.hip=1.10 L.knee=1.85 R.knee=1.85 L.spread=0.15 R.spread=0.15 L.ankle=0.10 R.ankle=0.10 lean=-0.08 nod=0.05 L.fwd=0.55 R.fwd=0.55 L.bend=0.55 R.bend=0.55
                     2.5: lean=-0.11 dy=-0.44 nod=0.02 turn=0.06
                     5.0: lean=-0.08 dy=-0.45 nod=0.05 turn=0" },

        new() { name = "Boss_ThroneStand", len = 3.2f, loop = false, note = "rises from the throne: leans in, pushes up on the sword, stands to full height, lifts the blade",
            keys = @"0: plant=1 off=1 ax=-0.02 ay=1.65 az=0.58 dy=-0.45 dz=0.05 L.hip=1.10 R.hip=1.10 L.knee=1.85 R.knee=1.85 L.spread=0.15 R.spread=0.15 L.ankle=0.10 R.ankle=0.10 lean=-0.08 nod=0.05 L.fwd=0.55 R.fwd=0.55 L.bend=0.55 R.bend=0.55
                     0.7: lean=0.35 nod=0.15 dz=0.18 L.hip=1.15 R.hip=1.15
                     1.5: dy=-0.18 dz=0.22 lean=0.25 L.hip=0.65 R.hip=0.65 L.knee=1.10 R.knee=1.10 ax=-0.02 ay=1.80 az=0.55 L.ankle=0.05 R.ankle=0.05
                     2.2: plant=1 dy=0 dz=0 lean=-0.08 nod=0.0 L.hip=0 R.hip=0 L.knee=0 R.knee=0 L.ankle=0 R.ankle=0 L.spread=0.08 R.spread=0.08 ax=-0.05 ay=1.97 az=0.55 L.fwd=0.45 R.fwd=0.45 L.bend=0.45 R.bend=0.45
                     2.7: plant=0 off=0 L.fwd=0.10 R.fwd=0 L.bend=0.10 R.bend=0.15 L.raise=0.05 R.raise=0.08 lean=-0.12 nod=-0.08
                     3.2: lean=-0.10 nod=-0.05 L.spread=0.06 R.spread=0.06" },

        new() { name = "Boss_Speech", len = 5.0f, loop = false, note = "address to the heroes: free hand opens toward them, then sweeps the hall, ends with a pointing judgment",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     1.0: R.raise=0.45 R.fwd=0.85 R.bend=0.55 R.wrist=0.4 R.twist=-0.45 nod=0.08 lean=-0.02 twist=0.10
                     2.0: R.raise=0.85 R.fwd=0.55 R.bend=0.20 twist=-0.25 turn=-0.30 nod=-0.08
                     3.0: R.raise=0.70 R.fwd=0.75 twist=0.25 turn=0.30
                     3.8: R.raise=0.35 R.fwd=1.25 R.bend=0.0 R.twist=0 R.wrist=0 twist=0.10 turn=0 lean=0.10 nod=0.15
                     5.0: lean=-0.10 nod=-0.05 R.raise=0.08 R.fwd=0 R.bend=0.15 twist=0" },

        new() { name = "Boss_Victory", len = 3.0f, loop = false, note = "victory: the sword is raised high in one hand, head thrown back",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     0.6: lean=0.08 L.fwd=0.40 L.bend=0.60 L.raise=0.15 dy=-0.05
                     1.2: lean=-0.30 nod=-0.35 L.raise=1.05 L.fwd=0.45 L.bend=0.05 L.wrist=0.9 R.raise=0.35 R.bend=0.4 dy=0.03
                     2.4: lean=-0.28 nod=-0.30
                     3.0: lean=-0.25 nod=-0.25" },

        new() { name = "Boss_Defeat", len = 3.6f, loop = false, note = "defeat: staggers back, falls to one knee, leans on the planted sword, head bowed",
            keys = @"0: lean=-0.10 nod=-0.05 L.raise=0.05 L.fwd=0.10 L.bend=0.10 R.raise=0.08 R.bend=0.15
                     0.5: lean=-0.30 nod=-0.30 dz=-0.15 R.raise=0.35 L.raise=0.20 R.hip=-0.15
                     1.3: lean=0.25 nod=0.30 dy=-0.25 dz=-0.05 L.hip=0.55 L.knee=0.75 R.hip=-0.05 R.knee=0.45 R.raise=0.10
                     2.0: plant=0.6 off=0 ax=-0.10 ay=1.25 az=0.55 dy=-0.62 L.hip=0.95 L.knee=1.10 R.hip=0.15 R.knee=1.30 R.ankle=0.4 lean=0.35 nod=0.40 L.fwd=0.55 L.bend=0.40 R.fwd=0.25 R.bend=0.50
                     2.6: plant=1 dy=-0.64 lean=0.40 nod=0.45
                     3.6: dy=-0.63 lean=0.42 nod=0.50" },
    };

    // semantic helper -> (muscle, sign); X = Left / Right
    static readonly Dictionary<string, (string m, float s)[]> Body = new()
    {
        ["lean"] = new[] { ("Spine Front-Back", -0.6f), ("Chest Front-Back", -1f), ("UpperChest Front-Back", -1f) },
        ["side"] = new[] { ("Spine Left-Right", 0.6f), ("Chest Left-Right", 1f), ("UpperChest Left-Right", 1f) },
        ["twist"] = new[] { ("Spine Twist Left-Right", 0.6f), ("Chest Twist Left-Right", 1f), ("UpperChest Twist Left-Right", 1f) },
        ["nod"] = new[] { ("Neck Nod Down-Up", -0.6f), ("Head Nod Down-Up", -1f) },
        ["turn"] = new[] { ("Neck Turn Left-Right", 0.5f), ("Head Turn Left-Right", 1f) },
        ["tilt"] = new[] { ("Head Tilt Left-Right", 1f) },
    };
    static readonly Dictionary<string, (string m, float s)> Limb = new()
    {
        ["raise"] = ("Arm Down-Up", 1f), ["fwd"] = ("Arm Front-Back", -1f), ["twist"] = ("Arm Twist In-Out", 1f),
        ["bend"] = ("Forearm Stretch", -1f), ["ftw"] = ("Forearm Twist In-Out", 1f), ["wrist"] = ("Hand Down-Up", 1f),
        ["win"] = ("Hand In-Out", 1f), ["shrug"] = ("Shoulder Down-Up", 1f), ["shfwd"] = ("Shoulder Front-Back", -1f),
        ["hip"] = ("Upper Leg Front-Back", -1f), ["spread"] = ("Upper Leg In-Out", 1f), ["ltw"] = ("Upper Leg Twist In-Out", 1f),
        ["knee"] = ("Lower Leg Stretch", -1f), ["ankle"] = ("Foot Up-Down", 1f), ["toe"] = ("Toes Up-Down", 1f),
    };
    static readonly string[] Special = { "dx", "dy", "dz", "yaw", "pitch", "roll", "off", "plant", "ax", "ay", "az" };
    static Dictionary<string, float> SpecialDefault = new() { ["ax"] = -0.05f, ["ay"] = 1.97f, ["az"] = 0.55f };

    static List<(float t, Dictionary<string, float> v)> ParseKeys(Spec sp)
    {
        var keys = new List<(float, Dictionary<string, float>)>();
        var cur = new Dictionary<string, float>();
        foreach (var raw in sp.keys.Split('\n'))
        {
            var line = raw.Trim(); if (line.Length == 0) continue;
            int c = line.IndexOf(':');
            float t = float.Parse(line.Substring(0, c), CultureInfo.InvariantCulture);
            foreach (var tok in line.Substring(c + 1).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = tok.Split('=');
                if (kv.Length != 2) throw new Exception($"{sp.name}: bad token '{tok}'");
                string k = kv[0];
                if (!Body.ContainsKey(k) && !Special.Contains(k) && !(k.Length > 2 && (k[0] == 'L' || k[0] == 'R') && k[1] == '.' && Limb.ContainsKey(k.Substring(2))))
                    throw new Exception($"{sp.name}: unknown helper '{k}'");
                cur[k] = float.Parse(kv[1], CultureInfo.InvariantCulture);
            }
            keys.Add((t, new Dictionary<string, float>(cur)));
        }
        if (sp.loop && keys[^1].Item1 < sp.len - 1e-3f) keys.Add((sp.len, new Dictionary<string, float>(keys[0].Item2)));
        return keys;
    }

    static Dictionary<string, float> Muscles(Dictionary<string, float> v)
    {
        var d = new Dictionary<string, float>();
        void Add(string m, float x) { d[m] = (d.TryGetValue(m, out var o) ? o : 0f) + x; }
        foreach (var (k, x) in v)
        {
            if (Body.TryGetValue(k, out var list)) { foreach (var (m, s) in list) Add(m, s * x); continue; }
            if (k.Length > 2 && k[1] == '.' && Limb.TryGetValue(k.Substring(2), out var lm))
                Add((k[0] == 'L' ? "Left " : "Right ") + lm.m, lm.s * x);
        }
        return d;
    }

    public static string Build()
    {
        Directory.CreateDirectory(Dir);
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl);
        var idle = ac.animationClips.First(c => c.name == BaseIdle);
        var bindings = AnimationUtility.GetCurveBindings(idle);
        var baseVal = bindings.ToDictionary(b => b.propertyName, b => AnimationUtility.GetEditorCurve(idle, b).Evaluate(0f));
        var muscleSet = new HashSet<string>(HumanTrait.MuscleName);
        foreach (var n in new[] { "OffHandIK", "WeaponPlant" })
            if (!ac.parameters.Any(p => p.name == n)) ac.AddParameter(n, AnimatorControllerParameterType.Float);
        var sm = ac.layers[0].stateMachine;
        // planted anchor defaults from the prefab; a lower grip tilts the blade so the tip stays on the floor
        var pf0 = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var anc = pf0.transform.Find("Anchor_Weapon_Planted"); var gw = pf0.GetComponent<WeaponGrip>();
        float bladeL = Vector3.Distance(gw.mainGrip.position, gw.tip.position);
        SpecialDefault = new() { ["ax"] = anc.localPosition.x, ["ay"] = anc.localPosition.y, ["az"] = anc.localPosition.z };
        Quaternion ancRot = anc.localRotation;
        float theta0 = Mathf.Acos(Mathf.Clamp((anc.localPosition.y - 0.03f) / bladeL, -1, 1)) * Mathf.Rad2Deg;
        var log = new List<string>();
        int x = 0;
        foreach (var sp in Specs)
        {
            var keys = ParseKeys(sp);
            var clip = new AnimationClip { name = sp.name, frameRate = 30 };
            var perKey = keys.Select(k => Muscles(k.v)).ToList();
            var unknown = perKey.SelectMany(d => d.Keys).Distinct().Where(m => !muscleSet.Contains(m)).ToList();
            if (unknown.Count > 0) throw new Exception(sp.name + ": muscles not found " + string.Join(",", unknown));
            foreach (var b in bindings)
            {
                string pn = b.propertyName;
                if (pn.StartsWith("RootT") || pn.StartsWith("RootQ")) continue;
                var curve = new AnimationCurve();
                for (int i = 0; i < keys.Count; i++)
                {
                    float v = baseVal[pn] + (perKey[i].TryGetValue(pn, out var dv) ? dv : 0f);
                    if (muscleSet.Contains(pn)) v = Mathf.Clamp(v, -1.4f, 1.4f);
                    curve.AddKey(keys[i].t, v);
                }
                Smooth(curve); AnimationUtility.SetEditorCurve(clip, b, curve);
            }
            // root: body position / rotation (normalised by the human scale)
            var bt = new Vector3(baseVal["RootT.x"], baseVal["RootT.y"], baseVal["RootT.z"]);
            var bq = new Quaternion(baseVal["RootQ.x"], baseVal["RootQ.y"], baseVal["RootQ.z"], baseVal["RootQ.w"]);
            var rc = new AnimationCurve[7]; for (int i = 0; i < 7; i++) rc[i] = new AnimationCurve();
            Quaternion prev = bq;
            foreach (var (t, v) in keys)
            {
                float G(string k) => v.TryGetValue(k, out var o) ? o : 0f;
                var p = bt + new Vector3(G("dx"), G("dy"), G("dz")) / HumanScale;
                var q = Quaternion.Euler(G("pitch"), G("yaw"), G("roll")) * bq;
                if (Quaternion.Dot(q, prev) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                prev = q;
                rc[0].AddKey(t, p.x); rc[1].AddKey(t, p.y); rc[2].AddKey(t, p.z);
                rc[3].AddKey(t, q.x); rc[4].AddKey(t, q.y); rc[5].AddKey(t, q.z); rc[6].AddKey(t, q.w);
            }
            string[] rn = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            for (int i = 0; i < 7; i++) { Smooth(rc[i]); AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), rn[i]), rc[i]); }
            // grip curves (Animator parameters) and the planted anchor
            foreach (var (k, prop, path, type) in new[] {
                ("off", "OffHandIK", "", typeof(Animator)), ("plant", "WeaponPlant", "", typeof(Animator)),
                ("ax", "m_LocalPosition.x", "Anchor_Weapon_Planted", typeof(Transform)), ("ay", "m_LocalPosition.y", "Anchor_Weapon_Planted", typeof(Transform)),
                ("az", "m_LocalPosition.z", "Anchor_Weapon_Planted", typeof(Transform)) })
            {
                var c = new AnimationCurve();
                foreach (var (t, v) in keys) c.AddKey(t, v.TryGetValue(k, out var o) ? o : (SpecialDefault.TryGetValue(k, out var dd) ? dd : 0f));
                Smooth(c); AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), c);
            }
            // root handling exactly as the base idle (bake-into-pose / original offsets), only the loop flag differs
            {   // anchor rotation: tilt about the character's right axis so the tip stays on the floor at the keyed grip height
                var ex = new AnimationCurve(); var ey = new AnimationCurve(); var ez = new AnimationCurve();
                Vector3 prevE = ancRot.eulerAngles;
                foreach (var (t, v) in keys)
                {
                    float ay = v.TryGetValue("ay", out var o) ? o : SpecialDefault["ay"];
                    float th = Mathf.Acos(Mathf.Clamp((ay - 0.03f) / bladeL, -1, 1)) * Mathf.Rad2Deg;
                    var e = (Quaternion.AngleAxis(theta0 - th, Vector3.right) * ancRot).eulerAngles;
                    for (int i = 0; i < 3; i++) e[i] = prevE[i] + Mathf.DeltaAngle(prevE[i], e[i]);
                    prevE = e; ex.AddKey(t, e.x); ey.AddKey(t, e.y); ez.AddKey(t, e.z);
                }
                Smooth(ex); Smooth(ey); Smooth(ez);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Anchor_Weapon_Planted", typeof(Transform), "localEulerAnglesRaw.x"), ex);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Anchor_Weapon_Planted", typeof(Transform), "localEulerAnglesRaw.y"), ey);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Anchor_Weapon_Planted", typeof(Transform), "localEulerAnglesRaw.z"), ez);
            }
            var set = AnimationUtility.GetAnimationClipSettings(idle);
            set.loopTime = sp.loop; set.loopBlend = false; set.startTime = 0; set.stopTime = sp.len;
            AnimationUtility.SetAnimationClipSettings(clip, set);
            string path0 = Dir + sp.name + ".anim";
            var old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path0);
            if (old != null) { EditorUtility.CopySerialized(clip, old); clip = old; } else AssetDatabase.CreateAsset(clip, path0);
            var st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == sp.name)
                     ?? sm.AddState(sp.name, new Vector3(520 + 220 * (x % 3), 40 + 60 * (x / 3), 0));
            st.motion = clip; st.writeDefaultValues = true; x++;
            if (x == 1) { var si = AnimationUtility.GetAnimationClipSettings(idle); log.Add($"idle settings: origY={si.keepOriginalPositionY} origXZ={si.keepOriginalPositionXZ} origQ={si.keepOriginalOrientation} bakeY={si.loopBlendPositionY} bakeXZ={si.loopBlendPositionXZ} bakeQ={si.loopBlendOrientation} offY={si.level} rootT.y={baseVal["RootT.y"]:0.000}"); }
            log.Add($"{sp.name} {sp.len}s {(sp.loop ? "loop" : "once")} keys={keys.Count} human={clip.humanMotion}");
        }
        {
            var loco = sm.states.Select(q => q.state).FirstOrDefault(q => q.name == "Boss_Locomotion");
            if (loco == null) loco = sm.AddState("Boss_Locomotion", new Vector3(300, 300, 0));
            var bt = loco.motion as BlendTree;
            if (bt == null) { bt = new BlendTree { name = "Boss_Locomotion", blendParameter = "Speed", useAutomaticThresholds = false }; AssetDatabase.AddObjectToAsset(bt, ac); loco.motion = bt; }
            bt.children = new ChildMotion[0];
            bt.AddChild(AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "Boss_Idle.anim"), 0f);
            bt.AddChild(AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "Boss_March.anim"), 1.1f);
            loco.writeDefaultValues = true;
            sm.defaultState = loco;
            log.Add("Boss_Locomotion (Idle 0 / March 1.1 m/s) default");
        }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        // every boss state lets its clip drive the grip
        var pf = PrefabUtility.LoadPrefabContents(Prefab);
        var g = pf.GetComponent<WeaponGrip>();
        g.states.RemoveAll(s => s.state.StartsWith("Boss_"));
        foreach (var sp in Specs) g.states.Add(new WeaponGrip.StateGrip { state = sp.name, mode = WeaponGripMode.Curve });
        g.states.Add(new WeaponGrip.StateGrip { state = "Boss_Locomotion", mode = WeaponGripMode.Curve });
        PrefabUtility.SaveAsPrefabAsset(pf, Prefab); PrefabUtility.UnloadPrefabContents(pf);
        return string.Join(" | ", log);
    }

    static void Smooth(AnimationCurve c)
    {
        for (int i = 0; i < c.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
        }
    }

    // ---------------------------------------------------------------------------------------------------------------
    /// Review sheets through the game path (Animator + controller, WeaponGrip, CapeSpring): one row per clip,
    /// phases across, front 3/4 (row a) and side (row b). names = comma list or "all".
    public static string Sheets(string names)
    {
        var list = names == "all" ? Specs.Select(s => s.name).ToArray() : names.Split(',');
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f); RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.45f); RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.2f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 2.2f; key.shadows = LightShadows.Soft; key.transform.eulerAngles = new Vector3(40, 150, 0);
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.2f; rim.color = new Color(0.6f, 0.75f, 1f); rim.transform.eulerAngles = new Vector3(20, -30, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = Vector3.one * 3;
        var fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); fm.SetColor("_BaseColor", new Color(0.55f, 0.57f, 0.6f)); floor.GetComponent<Renderer>().sharedMaterial = fm;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.30f, 0.32f, 0.36f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 30;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        var an = go.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
        var g = go.GetComponent<WeaponGrip>(); var cs = go.GetComponent<CapeSpring>();
        const int W = 300, H = 380; float[] ph = { 0f, 0.2f, 0.4f, 0.55f, 0.7f, 0.85f, 0.99f };
        Directory.CreateDirectory(Out);
        var outs = new List<string>(); var dbg = new List<string>();
        foreach (var name in list)
        {
            var sp = Specs.First(s => s.name == name);
            var sheet = new Texture2D(W * ph.Length, H * 2, TextureFormat.RGB24, false);
            for (int k = 0; k < ph.Length; k++)
            {
                // run the state from 0 to the phase with real steps (grip blends and the cape settle as in play)
                an.Rebind(); an.Play(name, 0, 0f); an.Update(0f); g.Step(10f); cs.Build(); cs.ResetPose();
                float T = ph[k] * sp.len; int n = Mathf.Max(1, Mathf.CeilToInt(T / (1f / 30f)));
                for (int i = 0; i < n; i++) { an.Update(T / n); g.Step(T / n); cs.Step(T / n); }
                if (k == 2) dbg.Add($"{name}: mode={g.Mode} plant={an.GetFloat("WeaponPlant"):0.0} off={an.GetFloat("OffHandIK"):0.0} wpos={g.weapon.position} wrot={g.weapon.eulerAngles:F0}");
                for (int v = 0; v < 2; v++)
                {
                    var c = new Vector3(0, 1.45f, 0);
                    var from = c + Quaternion.Euler(0, v == 0 ? 28 : 90, 0) * new Vector3(0, 0.5f, 8.8f);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
                    var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply();
                    sheet.SetPixels(k * W, (1 - v) * H, W, H, tx.GetPixels()); RenderTexture.active = null; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tx);
                }
            }
            string p = Out + name + "_sheet.png"; File.WriteAllBytes(p, sheet.EncodeToPNG()); outs.Add(p);
        }
        return string.Join(" ", outs) + " || " + string.Join(" | ", dbg);
    }
}

public static class U09BossAnimDbg
{
    public static string Run(string state, float T)
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v2.prefab"));
        var an = go.GetComponent<Animator>(); var g = go.GetComponent<WeaponGrip>();
        an.Rebind(); an.Play(state, 0, 0f); an.Update(0f); g.Step(10f);
        for (int i = 0; i < 30; i++) { an.Update(T / 30); g.Step(T / 30); }
        var anchor = go.transform.Find("Anchor_Weapon_Planted");
        var info = an.GetCurrentAnimatorStateInfo(0);
        return $"tip={g.tip.position} grip={g.mainGrip.position} weaponRoot={g.weapon.position} pommel={g.pommel.position} params=[{string.Join(",", an.parameters.Select(p => p.name))}] plant={an.GetFloat("WeaponPlant"):0.00} off={an.GetFloat("OffHandIK"):0.00} mode={g.Mode} offW={g.OffWeight:0.00} state={info.IsName(state)} anchor={anchor?.localPosition} rot={anchor?.eulerAngles} weapon={g.weapon.position} wrot={g.weapon.eulerAngles} states={g.states.Count} isHuman={an.isHuman} hasCurves={an.hasBoundPlayables}";
    }
}

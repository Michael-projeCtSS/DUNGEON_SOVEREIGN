using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.Presentation;
using UnityEditor;
using UnityEngine;

/// CP044 VIS-D/E: builds Resources/Presentation/ClassLoadouts.asset - the U07 kit weapon of each slice hero's class set
/// and class clips already in the project (UAL CC0 in the repo; Mixamo packs local/gitignored - missing clips are
/// skipped at runtime, the shared clip stays). Run again after a library reinstall. U09BuildLoadouts.Run()
public static class U09BuildLoadouts
{
    const string Eq = "Assets/DungeonSovereign/Art/Equipment/U07/";
    const string Lib = "Assets/DungeonSovereign/Art/Animation/Library/";

    static ClassLoadouts.Weapon W(string id, AttachmentPoint p, Vector3 pos = default, Vector3 eul = default) => new()
    {
        id = id, model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Eq}{id}/SM_{id}.fbx"),
        material = AssetDatabase.LoadAssetAtPath<Material>($"{Eq}{id}/M_U07_ARM_{id}.mat"), point = p, position = pos, euler = eul,
    };

    static AnimationClip Clip(string file, string name = null)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(Lib + file).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
        return name == null ? all.FirstOrDefault() : all.FirstOrDefault(c => c.name == name);
    }

    static ClassLoadouts.ClipSwap S(string baseClip, AnimationClip c) => new() { baseClip = baseClip, clip = c };

    public static string Run()
    {
        const string dir = "Assets/DungeonSovereign/Resources/Presentation";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/DungeonSovereign/Resources", "Presentation");
        var path = dir + "/ClassLoadouts.asset";
        var a = AssetDatabase.LoadAssetAtPath<ClassLoadouts>(path);
        if (!a) { a = ScriptableObject.CreateInstance<ClassLoadouts>(); AssetDatabase.CreateAsset(a, path); }
        a.entries.Clear();
        const string idle = "UAL_Idle_Loop", walk = "UAL_Walk_Loop", jog = "Armature|Jog_Fwd_Loop", atk = "UAL_Sword_Regular_A", cast = "UAL_Spell_Simple_Shoot", hit = "UAL_Hit_Chest", death = "UAL_Death01";
        const string bow = "Mixamo/Pro Longbow Pack/", magic = "Mixamo/Pro Magic Pack/";
        var e = new ClassLoadouts.Entry { prefabKey = "Characters/Heroes/PF_U09_HERO_HUNTER", set = "hunter_tracker" };
        e.weapons.Add(W("BOW_TRACKER", AttachmentPoint.HandLeft));
        e.clips.AddRange(new[] { S(idle, Clip(bow + "standing idle 01.fbx")), S(walk, Clip(bow + "standing walk forward.fbx")), S(jog, Clip(bow + "standing run forward.fbx")),
            S(atk, Clip(bow + "standing draw arrow.fbx")), S(hit, Clip(bow + "standing react small from front.fbx")), S(death, Clip(bow + "standing death backward 01.fbx")) });
        a.entries.Add(e);
        e = new ClassLoadouts.Entry { prefabKey = "Characters/Heroes/PF_U09_HERO_MAGE", set = "mage_orrery" };
        e.weapons.Add(W("STAFF_ORRERY", AttachmentPoint.BackDiagonal));   // stow (kit.json): an idle arm lays a fist-held staff flat
        const string mloco = "Mixamo/Magic Locomotion Pack/";
        e.clips.AddRange(new[] { S(idle, Clip(mloco + "standing idle.fbx")), S(walk, Clip(mloco + "Standing Walk Forward.fbx")), S(jog, Clip(mloco + "Standing Run Forward.fbx")),
            S(cast, Clip(magic + "Standing 1H Magic Attack 01.fbx")), S(atk, Clip(magic + "Standing 2H Magic Attack 01.fbx")),
            S(hit, Clip(magic + "Standing React Small From Front.fbx")), S(death, Clip(magic + "Standing React Death Backward.fbx")) });
        a.entries.Add(e);
        e = new ClassLoadouts.Entry { prefabKey = "Characters/Heroes/PF_U09_HERO_HEALER", set = "priest_vigil" };
        e.weapons.Add(W("WAND_VIGIL", AttachmentPoint.HandRight));
        e.clips.AddRange(new[] { S(cast, Clip(magic + "Standing 2H Cast Spell 01.fbx")), S(atk, Clip(magic + "standing 1H cast spell 01.fbx")) });
        a.entries.Add(e);
        e = new ClassLoadouts.Entry { prefabKey = "Characters/Heroes/PF_U09_HERO_ROGUE", set = "rogue_nightglass" };
        e.weapons.Add(W("DAGGER_NIGHTGLASS", AttachmentPoint.HandRight));
        e.weapons.Add(W("DAGGER_NIGHTGLASS", AttachmentPoint.HandLeft));
        e.clips.Add(S(atk, Clip("Quaternius/UAL2_Standard.fbx", "Armature|Sword_Regular_B")));
        a.entries.Add(e);
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        return string.Join("\n", a.entries.Select(x => $"{x.set}: weapons {string.Join(",", x.weapons.Select(w => w.id + (w.model ? "" : "(MISSING)")))} · clips {string.Join(",", x.clips.Select(c => c.baseClip + "→" + (c.clip ? c.clip.name : "MISSING")))}"));
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U07F: rigid equipment from tools/blender/u07_arms_kit.py (Art/Equipment/U07/&lt;ID&gt;/kit.json): URP materials, prefabs at the
    /// grip/socket origin, EquipmentDefinition data (slot, weapon kind, hands, sockets, rarity, stats) linked into the nine sets,
    /// and a lineup scene of equipped heroes. Status of every piece: ART REVIEW REQUIRED until the owner accepts it.
    /// </summary>
    public static class U07ArmsContent
    {
        public const string ArtRoot = "Assets/DungeonSovereign/Art/Equipment/U07/";
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Equipment/U07/";
        public const string DataRoot = "Assets/DungeonSovereign/Data/Characters/Equipment/U07/";
        public const string SetRoot = "Assets/DungeonSovereign/Data/Characters/Equipment/Sets/";
        public const string Scene = "Assets/DungeonSovereign/Scenes/Characters/U07_ArmsLineup.unity";

        [Serializable] class Kit { public string id; public string kind; public string hand; public string attach; public string stow; public float length; public string[] sets; public string[] materials; public int tris; }

        public static IEnumerable<string> Ids() =>
            Directory.Exists(ArtRoot) ? Directory.GetDirectories(ArtRoot).Select(Path.GetFileName).Where(d => File.Exists(ArtRoot + d + "/kit.json")).OrderBy(d => d)
                                      : Enumerable.Empty<string>();

        static Kit Read(string id) => JsonUtility.FromJson<Kit>(File.ReadAllText(ArtRoot + id + "/kit.json"));

        static AttachmentPoint Point(string s) => s switch
        {
            "UpperArmRight" => AttachmentPoint.ShoulderRight,
            _ => Enum.TryParse<AttachmentPoint>(s, out var p) ? p : AttachmentPoint.None,
        };

        public static string Build()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(PrefabRoot); Directory.CreateDirectory(DataRoot);
            var iceRune = AssetDatabase.LoadAssetAtPath<Material>(U07ThroneBuilder.Shared + "M_U07_IceRune.mat");
            var crystal = AssetDatabase.LoadAssetAtPath<Material>(U04CryptBuilder.Shared + "M_U04_Crystal.mat");
            var items = new List<EquipmentDefinition>();
            foreach (var id in Ids())
            {
                var kit = Read(id);
                string dir = ArtRoot + id + "/";
                var nrmPath = dir + $"T_{id}_Normal.png";
                if (AssetImporter.GetAtPath(nrmPath) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
                { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                var mat = U04CryptBuilder.LoadOrCreate(dir + $"M_U07_ARM_{id}.mat", "Universal Render Pipeline/Lit");
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + $"T_{id}_BaseColor.png"));
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath)); mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_Metallic", 0.35f); mat.SetFloat("_Smoothness", 0.45f);
                EditorUtility.SetDirty(mat);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + $"SM_{id}.fbx") ?? throw new Exception("missing FBX " + id);
                var root = new GameObject($"PF_U07_ARM_{id}");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var t in inst.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("SOCKET_")).ToList()) Object.DestroyImmediate(t.gameObject);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
                    r.sharedMaterials = r.sharedMaterials.Select(m => m == null ? mat : m.name.Contains("IceRune") && iceRune ? iceRune : m.name.Contains("Crystal") && crystal ? crystal : mat).ToArray();
                var pf = PrefabUtility.SaveAsPrefabAsset(root, PrefabRoot + $"PF_U07_ARM_{id}.prefab");
                GameObject mirrored = null;
                if (kit.kind == "Pauldron")
                {
                    inst.transform.localScale = new Vector3(-1, 1, 1);                       // left shoulder: mirrored across the body plane
                    root.name = $"PF_U07_ARM_{id}_L";
                    mirrored = PrefabUtility.SaveAsPrefabAsset(root, PrefabRoot + $"PF_U07_ARM_{id}_L.prefab");
                }
                Object.DestroyImmediate(root);
                items.Add(Item(id, kit, pf, mirrored));
            }
            // link pieces into sets
            int linked = 0;
            foreach (var set in AssetDatabase.FindAssets("t:EquipmentSetDefinition", new[] { SetRoot }).Select(g => AssetDatabase.LoadAssetAtPath<EquipmentSetDefinition>(AssetDatabase.GUIDToAssetPath(g))))
            {
                string key = set.setId.Replace("set.", "");
                set.pieces = items.Where(i => i.setId == set.setId).ToList();
                if (set.pieces.Count > 0) { set.status = "ART REVIEW REQUIRED"; linked += set.pieces.Count; }
                EditorUtility.SetDirty(set);
                _ = key;
            }
            AssetDatabase.SaveAssets();
            return $"arms: {items.Count} items, {linked} linked into sets -> {PrefabRoot}";
        }

        static EquipmentDefinition Item(string id, Kit kit, GameObject prefab, GameObject mirrored)
        {
            var path = DataRoot + $"Item_U07_{id}.asset";
            var a = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<EquipmentDefinition>(); AssetDatabase.CreateAsset(a, path); }
            string set = kit.sets != null && kit.sets.Length > 0 ? kit.sets[0] : "";
            var kind = Enum.TryParse<WeaponKind>(kit.kind, out var w) ? w : WeaponKind.None;
            a.itemId = $"item.{set}.{id.ToLowerInvariant()}";
            a.assetId = kit.id; a.setId = "set." + set; a.prefab = prefab; a.mirroredPrefab = mirrored;
            a.displayNamePl = NamePl(id, kit.kind);
            a.weaponKind = kind;
            a.handedness = kit.hand switch { "OneHand" => Handedness.OneHand, "TwoHand" => Handedness.TwoHand, "OffHand" => Handedness.OffHandOnly, _ => Handedness.None };
            a.slot = kit.kind switch { "Helm" => EquipmentSlot.Head, "Pauldron" => EquipmentSlot.Shoulders, "Shield" => EquipmentSlot.OffHand, "Bow" => EquipmentSlot.MainHand, _ => EquipmentSlot.MainHand };
            a.attachment = AttachmentMode.RigidBone;
            a.equipPoint = Point(kit.attach); a.stowPoint = Point(kit.stow);
            a.covers = kit.kind == "Helm" ? BodyCoverage.Hair : BodyCoverage.None;
            a.armorWeight = kit.kind is "Helm" or "Pauldron" ? (set.Contains("mage") || set.Contains("priest") ? ArmorWeight.Cloth : set.Contains("rogue") || set.Contains("hunter") ? ArmorWeight.Leather : ArmorWeight.Plate) : ArmorWeight.None;
            a.rarity = set == "sovereign_elite_guard" ? ItemRarity.Epic : set.StartsWith("undead") ? ItemRarity.Rare : ItemRarity.Uncommon;
            a.itemLevel = a.rarity switch { ItemRarity.Epic => 30, ItemRarity.Rare => 22, _ => 15 };
            a.tier = a.rarity switch { ItemRarity.Epic => 3, ItemRarity.Rare => 2, _ => 1 };
            a.stats = Stats(kind, kit.kind, a.itemLevel);
            a.archetypes = new List<ClassArchetype>();
            EditorUtility.SetDirty(a);
            return a;
        }

        static List<StatValue> Stats(WeaponKind w, string kind, int ilvl)
        {
            float k = ilvl / 15f;
            return kind switch
            {
                "Helm" => new() { new(StatId.Armor, 40 * k), new(StatId.Stamina, 8 * k) },
                "Pauldron" => new() { new(StatId.Armor, 30 * k), new(StatId.Stamina, 6 * k) },
                "Shield" => new() { new(StatId.Armor, 120 * k), new(StatId.Stamina, 8 * k) },
                _ => w switch
                {
                    WeaponKind.Staff or WeaponKind.Wand => new() { new(StatId.Intellect, 12 * k), new(StatId.SpellPower, 20 * k) },
                    WeaponKind.Bow or WeaponKind.Crossbow or WeaponKind.Dagger => new() { new(StatId.Agility, 12 * k), new(StatId.Stamina, 6 * k) },
                    _ => new() { new(StatId.Strength, 12 * k), new(StatId.Stamina, 8 * k) },
                },
            };
        }

        static string NamePl(string id, string kind)
        {
            string baseName = kind switch
            {
                "Sword" => "Miecz", "Greatsword" => "Miecz dwuręczny", "Axe" => "Topór", "Mace" => "Buzdygan", "Dagger" => "Sztylet",
                "Staff" => "Kostur", "Wand" => "Różdżka", "Bow" => "Łuk", "Crossbow" => "Kusza", "Shield" => "Tarcza", "Helm" => "Hełm", "Pauldron" => "Naramienniki", _ => kind,
            };
            string tail = id.Contains("_") ? id[(id.IndexOf('_') + 1)..] : id;
            return tail switch
            {
                "WARDEN" => baseName + " Strażnika", "BASTION" => baseName + " Bastionu", "DAWN" => baseName + " Świtu", "ORRERY" => baseName + " Planetarium",
                "VIGIL" => baseName + " Czuwania", "TRACKER" => baseName + " Tropiciela", "NIGHTGLASS" => baseName + " Nocnego Szkła",
                "GRAVESTEEL" => baseName + " z Grobowej Stali", "ASHVEIL" => baseName + " Popielnej Zasłony", "ELITE" => baseName + " Gwardii Władcy",
                _ => baseName,
            };
        }

        // ------------------------------------------------------------------ lineup
        static readonly (string set, string gen, string body)[] Lineup =
        {
            ("warrior_bastion", "U03F", "HumanMale"), ("paladin_dawnward", "U03F", "HumanFemale"), ("mage_orrery", "U03", "HighElfFemale"),
            ("priest_vigil", "U03F", "DwarfFemale"), ("hunter_tracker", "U03F", "TrollMale"), ("rogue_nightglass", "U03F", "GnomeMale"),
            ("undead_warrior_gravesteel", "U03F", "UndeadMale"), ("undead_mage_ashveil", "U03F", "UndeadFemale"), ("sovereign_elite_guard", "U03F", "OgreMale"),
        };

        public static string BuildLineup()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Scene));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sets = AssetDatabase.FindAssets("t:EquipmentSetDefinition", new[] { SetRoot }).Select(g => AssetDatabase.LoadAssetAtPath<EquipmentSetDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToDictionary(s => s.setId);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Floor"; floor.transform.localScale = new Vector3(3.2f, 1, 1.2f);
            var fm = U04CryptBuilder.LoadOrCreate("Assets/DungeonSovereign/Scenes/Characters/M_U07_LineupFloor.mat", "Universal Render Pipeline/Lit");
            fm.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.19f)); fm.SetFloat("_Smoothness", 0.2f); floor.GetComponent<Renderer>().sharedMaterial = fm;
            float refHead = 0; int placed = 0, attached = 0;
            for (int i = 0; i < Lineup.Length; i++)
            {
                var (setKey, gen, body) = Lineup[i];
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/Characters/{gen}/PF_{gen}_{body}.prefab");
                if (pf == null || !sets.TryGetValue("set." + setKey, out var set)) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                go.name = $"{body} · {set.displayNamePl}";
                go.transform.SetPositionAndRotation(new Vector3((i - 4) * 1.9f, 0, 0), Quaternion.Euler(0, 180, 0));
                var anim = go.GetComponentInChildren<Animator>();
                Transform Bone(HumanBodyBones b) => anim != null && anim.isHuman ? anim.GetBoneTransform(b) : null;
                var sockets = go.GetComponent<AttachmentSockets>() ?? go.AddComponent<AttachmentSockets>();
                var head = Bone(HumanBodyBones.Head); var neck = Bone(HumanBodyBones.Neck);
                float hs = head && neck ? Vector3.Distance(head.position, neck.position) : 0;
                if (i == 0) refHead = hs;
                float fit = refHead > 0 && hs > 0 ? Mathf.Clamp(hs / refHead, 0.7f, 1.7f) : 1f;      // per-body fit of head and shoulder gear
                sockets.overrides = new List<AttachmentSockets.Socket>
                {
                    new() { point = AttachmentPoint.Head, bone = HumanBodyBones.Head, scale = fit },
                    new() { point = AttachmentPoint.ShoulderRight, bone = HumanBodyBones.RightUpperArm, scale = fit },
                    new() { point = AttachmentPoint.ShoulderLeft, bone = HumanBodyBones.LeftUpperArm, scale = fit },
                };
                var gear = set.pieces.Where(x => x.weaponKind is WeaponKind.None or WeaponKind.Shield)
                                     .Concat(set.pieces.Where(x => x.weaponKind is not (WeaponKind.None or WeaponKind.Shield)).Take(1));   // one main weapon in hand
                foreach (var item in gear)
                {
                    var s = sockets.Get(item.equipPoint, Bone); if (s == null || item.prefab == null) continue;
                    PrefabUtility.InstantiatePrefab(item.prefab, s); attached++;
                    if (item.mirroredPrefab != null) { var m = sockets.Get(AttachmentSockets.Mirror(item.equipPoint), Bone); if (m) { PrefabUtility.InstantiatePrefab(item.mirroredPrefab, m); attached++; } }
                }
                placed++;
            }
            // neutral studio light: equipment must read, not the scene mood
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.44f, 0.48f); RenderSettings.ambientEquatorColor = new Color(0.25f, 0.25f, 0.26f); RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.1f);
            var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.4f; key.color = new Color(1f, 0.97f, 0.92f);
            key.shadows = LightShadows.Soft; key.transform.rotation = Quaternion.Euler(40, 160, 0);
            var rim = new GameObject("Rim (cold)").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 0.8f; rim.color = new Color(0.6f, 0.75f, 1f); rim.transform.rotation = Quaternion.Euler(25, -20, 0);
            var camGo = new GameObject("Main Camera", typeof(Camera)); camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.055f, 0.065f);
            cam.fieldOfView = 30; cam.allowHDR = true; cam.transform.SetPositionAndRotation(new Vector3(0, 1.6f, -14.5f), Quaternion.Euler(4, 0, 0));
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            EditorSceneManager.SaveScene(scene, Scene);
            return $"lineup: {placed} heroes, {attached} attachments -> {Scene}";
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Characters;
using DungeonSovereign.Lab;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U02: rigged bodies -> URP materials, shared test Animator, prefabs with LODGroup, body definitions,
    /// appearance parts, equipment, catalog and the Character Lab scene. Idempotent; run through the Unity CLI.
    /// </summary>
    public static class U02CharacterBuilder
    {
        public const string Art = "Assets/DungeonSovereign/Art/Characters/";
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Characters/";
        public const string DataRoot = "Assets/DungeonSovereign/Data/Characters/";
        public const string AnimRoot = "Assets/DungeonSovereign/Animation/";
        public const string ControllerPath = AnimRoot + "AC_DS_Humanoid_Test.controller";
        public const string CatalogPath = DataRoot + "CharacterCatalog.asset";
        public const string LabScene = "Assets/DungeonSovereign/Scenes/Lab/U02_CharacterLab.unity";
        public const string ClipSource = Art + "Bodies/OrcMale/SK_OrcMale.fbx";
        public static readonly string[] OneShots = { "Attack", "Cast", "Hit", "Death" };

        public sealed class BodySpec
        {
            public string Key, Race, BodyId, DisplayPl;
            public BodySex Sex;
            public AnatomyFamily Family;
            public float Height;
            public string[] Tones = { "", "_Clay", "_Ash" };
            public string[] ToneNames = { "Oliwkowa", "Gliniana", "Popielata" };
            public string Fbx => Art + $"Bodies/{Key}/SK_{Key}.fbx";
            public string Folder => Art + $"Bodies/{Key}/";
        }

        public static readonly BodySpec[] Bodies =
        {
            new BodySpec { Key = "OrcMale", Race = "Orc", BodyId = "body.orc.male", DisplayPl = "Ork · mężczyzna", Sex = BodySex.Male, Family = AnatomyFamily.Massive, Height = 2.2f },
            new BodySpec { Key = "OrcFemale", Race = "Orc", BodyId = "body.orc.female", DisplayPl = "Ork · kobieta", Sex = BodySex.Female, Family = AnatomyFamily.Massive, Height = 2.05f },
            new BodySpec { Key = "Troll", Race = "Troll", BodyId = "body.troll.male", DisplayPl = "Troll · mężczyzna", Sex = BodySex.Male, Family = AnatomyFamily.Gaunt, Height = 2.4f,
                           Tones = new[] { "" }, ToneNames = new[] { "Turkusowa" } },
            new BodySpec { Key = "Dwarf", Race = "Dwarf", BodyId = "body.dwarf.male", DisplayPl = "Krasnolud · mężczyzna", Sex = BodySex.Male, Family = AnatomyFamily.Short, Height = 1.35f,
                           Tones = new[] { "" }, ToneNames = new[] { "Rumiana" } },
            new BodySpec { Key = "HighElf", Race = "HighElf", BodyId = "body.highelf.male", DisplayPl = "Wysoki elf · mężczyzna", Sex = BodySex.Male, Family = AnatomyFamily.Slender, Height = 1.95f,
                           Tones = new[] { "" }, ToneNames = new[] { "Jasna" } },
            new BodySpec { Key = "DarkElf", Race = "DarkElf", BodyId = "body.darkelf.female", DisplayPl = "Mroczna elfka", Sex = BodySex.Female, Family = AnatomyFamily.Slender, Height = 2.0f,
                           Tones = new[] { "" }, ToneNames = new[] { "Fioletowa" } },
            new BodySpec { Key = "Goblin", Race = "Goblin", BodyId = "body.goblin.male", DisplayPl = "Goblin · mężczyzna", Sex = BodySex.Male, Family = AnatomyFamily.Short, Height = 1.05f,
                           Tones = new[] { "" }, ToneNames = new[] { "Żółtozielona" } },
            new BodySpec { Key = "HumanMale", Race = "Human", BodyId = "body.human.male.u01", DisplayPl = "Człowiek (baza U01, test retargetu)", Sex = BodySex.Male, Family = AnatomyFamily.Humanoid, Height = 1.85f,
                           Tones = new[] { "" }, ToneNames = new[] { "Bazowa U01" } },
        };

        [MenuItem("Dungeon Sovereign/U02/Build bodies, catalog and lab")]
        public static void BuildAllMenu() => Debug.Log(BuildAll());

        public static string BuildAll()
        {
            var report = new List<string> { BuildBodies(), BuildParts(), BuildItems(), BuildCatalog(), BuildLab(), BuildLineup() };
            return string.Join("\n", report);
        }

        // ------------------------------------------------------------------ bodies

        public static string BuildBodies()
        {
            foreach (var f in new[] { PrefabRoot + "Bodies", DataRoot + "Bodies", AnimRoot }) RaceStagingBuilder.EnsureFolder(f);
            var controller = BuildController();
            var lines = new List<string>();
            foreach (var spec in Bodies)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.Fbx);
                if (model == null) { lines.Add($"{spec.Key}: NOT BUILT (no FBX)"); continue; }
                var avatar = AssetDatabase.LoadAllAssetsAtPath(spec.Fbx).OfType<Avatar>().FirstOrDefault();
                var material = Lit(spec.Folder + $"M_{spec.Key}.mat", Tex(spec.Folder + $"T_{spec.Key}_BaseColor.png"),
                                   Tex(spec.Folder + $"T_{spec.Key}_Normal.png"), Tex(spec.Folder + $"T_{spec.Key}_MetallicSmoothness.png"));
                var raw = Tex(spec.Folder + $"T_{spec.Key}_BaseColor_Raw.png");
                if (raw != null) Lit(spec.Folder + $"M_{spec.Key}_RawAlbedo.mat", raw, Tex(spec.Folder + $"T_{spec.Key}_Normal.png"),
                                     Tex(spec.Folder + $"T_{spec.Key}_MetallicSmoothness.png"));
                var prefab = BuildBodyPrefab(spec, model, material, controller);
                var def = RaceStagingBuilder.LoadOrCreate<BodyVariantDefinition>(DataRoot + $"Bodies/Body_{spec.Key}.asset");
                def.bodyVariantId = spec.BodyId;
                def.race = EnsureRace(spec);
                def.sex = spec.Sex;
                def.anatomyFamily = spec.Family;
                def.heightMeters = RaceHeightSync.For(spec.Race, spec.Sex == BodySex.Female, spec.Height);   // race_heights.json (CP023)
                def.assetId = $"U02-BODY-{spec.Key.ToUpperInvariant()}";
                def.riggedPrefab = prefab;
                def.humanoid = avatar != null && avatar.isValid && avatar.isHuman;
                var tones = new List<SkinToneOption>();
                for (int i = 0; i < spec.Tones.Length; i++)
                {
                    var t = Tex(spec.Folder + $"T_{spec.Key}_BaseColor{spec.Tones[i]}.png");
                    if (t != null) tones.Add(new SkinToneOption { id = $"skin.{spec.Key.ToLowerInvariant()}{spec.Tones[i].ToLowerInvariant()}", displayNamePl = spec.ToneNames[i], baseMap = t });
                }
                def.skinTones = tones.ToArray();
                var lod0 = prefab.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).First();
                def.faceBlendShapes = Enumerable.Range(0, lod0.sharedMesh.blendShapeCount).Select(i => lod0.sharedMesh.GetBlendShapeName(i)).ToArray();
                def.rigReady = false;          // owner review of deformation pending
                def.ownerApproved = false;
                def.productionNotes = "U02: QuadriFlow retopo + Cycles bake + landmark rig + heat weights + procedural test clips. Not owner approved.";
                EditorUtility.SetDirty(def);
                if (def.race != null)
                {
                    var list = def.race.bodyVariants.Where(b => b != null && b != def).ToList();
                    list.Add(def);
                    def.race.bodyVariants = list.OrderBy(b => b.bodyVariantId).ToArray();
                    if (def.race.hairColors.Length == 0)
                        def.race.hairColors = new[] { new Color(0.12f, 0.10f, 0.09f), new Color(0.55f, 0.30f, 0.14f), new Color(0.72f, 0.70f, 0.66f) };
                    if (def.race.eyeColors.Length == 0)
                        def.race.eyeColors = new[] { new Color(0.85f, 0.55f, 0.1f), new Color(0.75f, 0.12f, 0.08f) };
                    EditorUtility.SetDirty(def.race);
                }
                var lods = prefab.GetComponent<LODGroup>().GetLODs();
                lines.Add($"{spec.Key}: avatar valid={avatar != null && avatar.isValid} human={def.humanoid} lods=[{string.Join(",", lods.Select(l => l.renderers.Sum(r => ((SkinnedMeshRenderer)r).sharedMesh.triangles.Length / 3)))}] tones={tones.Count} face={string.Join("/", def.faceBlendShapes)}");
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", lines);
        }

        static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        public static Material Lit(string path, Texture2D baseMap, Texture2D normal, Texture2D ms, float smoothness = 1f)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 0f);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            if (ms != null)
            {
                m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", smoothness); m.SetFloat("_GlossMapScale", smoothness);
                m.SetTexture("_OcclusionMap", ms); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
            }
            else m.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static AnimatorController BuildController()
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(ClipSource).OfType<AnimationClip>()
                                     .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["Idle"], 0f);
            tree.AddChild(clips["Walk"], 1.5f);
            tree.AddChild(clips["Run"], 4.5f);
            sm.defaultState = loco;
            foreach (var name in OneShots)
            {
                var st = sm.AddState(name);
                st.motion = clips[name];
                if (name == "Death") continue;
                var back = st.AddTransition(loco);
                back.hasExitTime = true; back.exitTime = 0.88f; back.duration = 0.15f;
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        /// <summary>
        /// Bodies play the clips authored on their own rig (same rest pose). Cross-body Humanoid retargeting is
        /// tested separately because A-pose binds need a T-pose definition first.
        /// </summary>
        static readonly Dictionary<string, string> RaceNamesPl = new Dictionary<string, string>
        {
            { "Troll", "Troll" }, { "Dwarf", "Krasnolud" }, { "HighElf", "Wysoki elf" }, { "DarkElf", "Mroczny elf" }, { "Goblin", "Goblin" },
        };

        /// <summary>U01 races keep their asset; U02 races get a minimal RaceBaseDefinition (not owner approved).</summary>
        static RaceBaseDefinition EnsureRace(BodySpec spec)
        {
            var path = $"Assets/DungeonSovereign/Data/Races/Race_{spec.Race}.asset";
            var race = AssetDatabase.LoadAssetAtPath<RaceBaseDefinition>(path);
            if (race != null) return race;
            race = RaceStagingBuilder.LoadOrCreate<RaceBaseDefinition>(path);
            race.raceId = "race." + spec.Race.ToLowerInvariant();
            race.displayNamePl = RaceNamesPl.TryGetValue(spec.Race, out var pl) ? pl : spec.Race;
            race.assetId = $"U02-RACE-{spec.Race.ToUpperInvariant()}";
            race.heightMeters = RaceHeightSync.For(spec.Race, false, spec.Height);   // race_heights.json (CP023)
            race.anatomyFamily = spec.Family;
            race.productionNotes = "U02: created with the first neutral body; concept/reference approval pending.";
            EditorUtility.SetDirty(race);
            return race;
        }

        static RuntimeAnimatorController OverrideFor(BodySpec spec, AnimatorController controller)
        {
            var own = AssetDatabase.LoadAllAssetsAtPath(spec.Fbx).OfType<AnimationClip>()
                                   .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            if (own.Count == 0 || spec.Fbx == ClipSource) return controller;
            var path = AnimRoot + $"AOC_{spec.Key}.overrideController";
            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (aoc == null) { aoc = new AnimatorOverrideController(controller); AssetDatabase.CreateAsset(aoc, path); }
            aoc.runtimeAnimatorController = controller;
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            foreach (var clip in controller.animationClips.Distinct())
                pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(clip, own.TryGetValue(clip.name, out var o) ? o : null));
            aoc.ApplyOverrides(pairs);
            EditorUtility.SetDirty(aoc);
            return aoc;
        }

        static GameObject BuildBodyPrefab(BodySpec spec, GameObject model, Material material, AnimatorController controller)
        {
            var root = new GameObject($"PF_Body_{spec.Key}");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var animator = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = OverrideFor(spec, controller);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var renderers = inst.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
            foreach (var r in renderers) { r.sharedMaterial = material; r.updateWhenOffscreen = false; }
            // U03F fix: the FBX importer already creates a LODGroup on the model root for *_LOD0.._LOD2 meshes; a second
            // group on the prefab root registered every renderer twice ("registered with more than one LODGroup",
            // U02 PlayMode failure). Keep one group, on the prefab root (U02CharacterSystemTests expects it there).
            foreach (var imported in inst.GetComponentsInChildren<LODGroup>(true)) UnityEngine.Object.DestroyImmediate(imported);
            var group = root.AddComponent<LODGroup>();
            var levels = new[] { 0.32f, 0.10f, 0.012f };
            group.SetLODs(renderers.Select((r, i) => new LOD(levels[Mathf.Min(i, 2)], new Renderer[] { r })).ToArray());
            group.RecalculateBounds();
            var path = PrefabRoot + $"Bodies/PF_Body_{spec.Key}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ catalog

        // ------------------------------------------------------------------ appearance parts

        static readonly Dictionary<string, string> PartNamesPl = new Dictionary<string, string>
        {
            { "Hair_Mohawk", "Irokez" }, { "Hair_Topknot", "Kok z kitką" },
            { "Beard_Short", "Broda krótka" }, { "Beard_Braided", "Broda z warkoczykami" },
        };

        /// <summary>Art/Characters/Parts/&lt;BodyKey&gt;/SM_&lt;BodyKey&gt;_&lt;Kind_Name&gt;.fbx -> prefab + AppearancePartDefinition.</summary>
        public static string BuildParts()
        {
            RaceStagingBuilder.EnsureFolder(PrefabRoot + "Parts");
            RaceStagingBuilder.EnsureFolder(DataRoot + "Parts");
            var mat = Lit(Art + "Parts/Shared/M_Hair_Strands.mat", Tex(Art + "Parts/Shared/T_Hair_Strands.png"), null, null);
            mat.SetFloat("_Smoothness", 0.22f);
            var ids = new List<string>();
            foreach (var spec in Bodies)
            {
                var folder = Art + $"Parts/{spec.Key}";
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                var body = AssetDatabase.LoadAssetAtPath<BodyVariantDefinition>(DataRoot + $"Bodies/Body_{spec.Key}.asset");
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var name = Path.GetFileNameWithoutExtension(path).Replace($"SM_{spec.Key}_", "");
                    var kind = name.StartsWith("Beard") ? AppearanceKind.FacialHair : AppearanceKind.Hair;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                    var prefab = PrefabUtility.SaveAsPrefabAsset(inst, PrefabRoot + $"Parts/PF_Part_{spec.Key}_{name}.prefab");
                    UnityEngine.Object.DestroyImmediate(inst);
                    var def = RaceStagingBuilder.LoadOrCreate<AppearancePartDefinition>(DataRoot + $"Parts/Part_{spec.Key}_{name}.asset");
                    def.partId = $"{(kind == AppearanceKind.Hair ? "hair" : "beard")}.{spec.Race.ToLowerInvariant()}." +
                                 $"{spec.Sex.ToString().ToLowerInvariant()}.{name.Substring(name.IndexOf('_') + 1).ToLowerInvariant()}";
                    def.displayNamePl = PartNamesPl.TryGetValue(name, out var pl) ? pl : name;
                    def.kind = kind;
                    def.prefab = prefab;
                    def.bone = HumanBodyBones.Head;
                    def.compatibleBodies = body != null ? new[] { body } : new BodyVariantDefinition[0];
                    def.tintWithHairColor = true;
                    def.assetId = $"DS-PART-{spec.Key.ToUpperInvariant()}-{name.ToUpperInvariant().Replace('_', '-')}";
                    EditorUtility.SetDirty(def);
                    ids.Add(def.partId);
                }
            }
            AssetDatabase.SaveAssets();
            return $"parts: {ids.Count} [{string.Join(", ", ids)}]";
        }

        // ------------------------------------------------------------------ equipment

        public sealed class ItemSpec
        {
            public string Id, Pl; public EquipmentSlot Slot; public int Tier; public HumanBodyBones Bone;
            public HumanBodyBones MirrorBone = HumanBodyBones.RightUpperArm; public BodyCoverage Covers;
        }

        public static readonly ItemSpec[] Items =
        {
            new ItemSpec { Id = "EQ-H2-CHEST-T1", Pl = "Napierśnik z surowego żelaza", Slot = EquipmentSlot.Chest, Tier = 1, Bone = HumanBodyBones.Chest, Covers = BodyCoverage.Torso },
            new ItemSpec { Id = "EQ-H2-CHEST", Pl = "Napierśnik z patynowanego brązu", Slot = EquipmentSlot.Chest, Tier = 3, Bone = HumanBodyBones.Chest, Covers = BodyCoverage.Torso },
            new ItemSpec { Id = "EQ-H2-HELM", Pl = "Rogaty hełm z brązu", Slot = EquipmentSlot.Head, Tier = 3, Bone = HumanBodyBones.Head, Covers = BodyCoverage.Hair },
            new ItemSpec { Id = "EQ-H2-SHOULDER", Pl = "Naramienniki z brązu", Slot = EquipmentSlot.Shoulders, Tier = 3, Bone = HumanBodyBones.LeftUpperArm, MirrorBone = HumanBodyBones.RightUpperArm },
            new ItemSpec { Id = "EQ-W1-AXE", Pl = "Topór bojowy", Slot = EquipmentSlot.MainHand, Tier = 2, Bone = HumanBodyBones.RightHand },
            new ItemSpec { Id = "EQ-W1-SHIELD", Pl = "Okrągła tarcza", Slot = EquipmentSlot.OffHand, Tier = 2, Bone = HumanBodyBones.LeftLowerArm },
        };

        /// <summary>Art/Characters/Equipment/&lt;ID&gt;/SM_&lt;ID&gt;_&lt;BodyKey&gt;[_R].fbx -> prefab + EquipmentDefinition per body.</summary>
        public static string BuildItems()
        {
            RaceStagingBuilder.EnsureFolder(PrefabRoot + "Equipment");
            RaceStagingBuilder.EnsureFolder(DataRoot + "Equipment");
            var rows = new List<string>();
            foreach (var it in Items)
            {
                var folder = Art + $"Equipment/{it.Id}/";
                var mat = Lit(folder + $"M_{it.Id}.mat", Tex(folder + $"T_{it.Id}_BaseColor.png"), null, Tex(folder + $"T_{it.Id}_MetallicSmoothness.png"));
                foreach (var spec in Bodies)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + $"SM_{it.Id}_{spec.Key}.fbx");
                    if (model == null) continue;
                    var body = AssetDatabase.LoadAssetAtPath<BodyVariantDefinition>(DataRoot + $"Bodies/Body_{spec.Key}.asset");
                    GameObject Save(GameObject m, string suffix)
                    {
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(m);
                        foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                        var pf = PrefabUtility.SaveAsPrefabAsset(inst, PrefabRoot + $"Equipment/PF_Item_{it.Id}_{spec.Key}{suffix}.prefab");
                        UnityEngine.Object.DestroyImmediate(inst);
                        return pf;
                    }
                    var def = RaceStagingBuilder.LoadOrCreate<EquipmentDefinition>(DataRoot + $"Equipment/Item_{it.Id}_{spec.Key}.asset");
                    def.itemId = $"{it.Id.ToLowerInvariant()}.{spec.Key.ToLowerInvariant()}";
                    def.displayNamePl = it.Pl;
                    def.slot = it.Slot; def.tier = it.Tier; def.bone = it.Bone; def.covers = it.Covers;
                    bool skinned = model.GetComponentInChildren<SkinnedMeshRenderer>() != null;
                    def.attachment = skinned ? AttachmentMode.Skinned : AttachmentMode.RigidBone;
                    def.prefab = Save(model, "");
                    var mirror = AssetDatabase.LoadAssetAtPath<GameObject>(folder + $"SM_{it.Id}_{spec.Key}_R.fbx");
                    def.mirroredPrefab = mirror != null ? Save(mirror, "_R") : null;
                    def.mirroredBone = it.MirrorBone;
                    def.compatibleBodies = body != null ? new[] { body } : new BodyVariantDefinition[0];
                    def.assetId = $"DS-{it.Id}-{spec.Key.ToUpperInvariant()}";
                    EditorUtility.SetDirty(def);
                    rows.Add($"{def.itemId}({def.attachment}{(def.mirroredPrefab ? "+R" : "")})");
                }
            }
            AssetDatabase.SaveAssets();
            return $"items: {rows.Count} [{string.Join(", ", rows)}]";
        }

        // ------------------------------------------------------------------ lineup (owner review board)

        public const string LineupScene = "Assets/DungeonSovereign/Scenes/Lab/U02_Lineup.unity";

        /// <summary>
        /// Every character side by side in the editor: row 0 all U02 bodies bare, row 1 orc personalization,
        /// row 2 orc equipment progression, row 3 the U01 race bases. Bodies are built in edit mode so the scene can
        /// be inspected without entering Play Mode; Play Mode adds the free strategy camera.
        /// </summary>
        public static string BuildLineup()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cat = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogPath);   // after NewScene (it unloads unused assets)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(6, 1, 4);
            ground.transform.position = new Vector3(0, 0, 8);
            ground.GetComponent<Renderer>().sharedMaterial = RaceStagingBuilder.StageMaterial("M_Lab_Ground", new Color(0.36f, 0.35f, 0.34f), 0.15f);
            var key = new GameObject("Light_Key").AddComponent<Light>();
            key.type = LightType.Directional; key.shadows = LightShadows.Soft; key.intensity = 2f;
            key.transform.rotation = Quaternion.Euler(40, 150, 0);
            var rim = new GameObject("Light_Rim").AddComponent<Light>();
            rim.type = LightType.Directional; rim.intensity = 0.5f; rim.color = new Color(0.85f, 0.9f, 1f);
            rim.transform.rotation = Quaternion.Euler(25, -30, 0);
            var volume = new GameObject("Volume_Global").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RaceStagingBuilder.StageRoot + "VP_U01_Staging.asset");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.56f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.44f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.20f);
            int count = 0;
            void Row(int row, string title, IList<(string label, CharacterAppearance look)> looks)
            {
                var parent = new GameObject($"Row{row}_{title}").transform;
                float spacing = 2.6f, x0 = -(looks.Count - 1) * spacing / 2f, z = row * 5f;
                Label(parent, title, new Vector3(x0 - 2.6f, 0.05f, z), 0.5f, true);
                for (int i = 0; i < looks.Count; i++)
                {
                    var go = new GameObject(looks[i].label.Replace("\n", " · "));
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(x0 + i * spacing, 0, z);
                    go.transform.rotation = Quaternion.Euler(0, 180, 0);            // faces the -Z camera side
                    var ci = go.AddComponent<CharacterInstance>();
                    ci.catalog = cat; ci.appearance = looks[i].look; ci.buildOnStart = true;
                    Label(go.transform, looks[i].label, new Vector3(0, 0.02f, -0.9f), 0.22f, false);
                    count++;
                }
            }
            CharacterAppearance Look(string body, string hair = "", string beard = "", int skin = 0, int hc = 0, params string[] items)
            {
                var b = cat.Body(body);
                var a = new CharacterAppearance { raceId = b?.race?.raceId ?? "", bodyVariantId = body, hairId = hair, facialHairId = beard, skinTone = skin, hairColor = hc };
                foreach (var id in items) { var it = cat.Item(id); if (it != null) a.SetItem(it.slot, it.itemId); }
                return a;
            }
            Row(0, "Bazy U02 (neutralne)", cat.bodies.Where(b => b != null && b.riggedPrefab != null).Select(b => (b.name.Replace("Body_", "") + "\n" + (b.ownerApproved ? "" : "do oceny"), Look(b.bodyVariantId))).ToList());
            Row(1, "Personalizacja orka", new List<(string, CharacterAppearance)>
            {
                ("Irokez + broda krótka\noliwkowa", Look("body.orc.male", "hair.orc.male.mohawk", "beard.orc.male.short", 0, 0)),
                ("Kok + warkoczyki\ngliniana", Look("body.orc.male", "hair.orc.male.topknot", "beard.orc.male.braided", 1, 2)),
                ("Bez fryzury\npopielata", Look("body.orc.male", "", "", 2, 0)),
                ("Orczyca irokez\noliwkowa", Look("body.orc.female", "hair.orc.female.mohawk", "", 0, 3)),
                ("Orczyca kok\npopielata", Look("body.orc.female", "hair.orc.female.topknot", "", 2, 1)),
            });
            Row(2, "Ekwipunek orka", new List<(string, CharacterAppearance)>
            {
                ("Bez ekwipunku", Look("body.orc.male", "hair.orc.male.mohawk", "beard.orc.male.short")),
                ("Bazowy T1\nnapierśnik + topór", Look("body.orc.male", "hair.orc.male.mohawk", "beard.orc.male.short", 0, 0, "eq-h2-chest-t1.orcmale", "eq-w1-axe.orcmale")),
                ("Ulepszony T3\nbrąz + hełm + tarcza", Look("body.orc.male", "hair.orc.male.mohawk", "beard.orc.male.short", 0, 0, "eq-h2-chest.orcmale", "eq-h2-helm.orcmale",
                                                             "eq-h2-shoulder.orcmale", "eq-w1-axe.orcmale", "eq-w1-shield.orcmale")),
            });
            // U01 race bases (static staging prefabs, not rigged)
            var u01 = new GameObject("Row3_Bazy U01").transform;
            var races = cat.races.Where(r => r.basePrefab != null).ToList();
            Label(u01, "Bazy U01 (statyczne)", new Vector3(-(races.Count - 1) * 1.3f - 2.6f, 0.05f, 15f), 0.5f, true);
            for (int i = 0; i < races.Count; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(races[i].basePrefab);
                go.transform.SetParent(u01, false);
                go.transform.position = new Vector3(-(races.Count - 1) * 1.3f + i * 2.6f, 0, 15f);
                go.transform.rotation = Quaternion.Euler(0, 180, 0);
                Label(go.transform, races[i].displayNamePl + " (U01)", new Vector3(0, 0.02f, -0.9f), 0.22f, false);
                count++;
            }
            var cam = RaceStagingBuilder.MakeCamera("CAM_Lineup", new Vector3(0, 6, -10), new Vector3(0, 1, 6), 40f, true);
            cam.farClipPlane = 400f;
            var ctrl = cam.gameObject.AddComponent<StrategyCameraController>();
            ctrl.yaw = 0f; ctrl.pitch = 30f; ctrl.distance = 22f;
            ctrl.pivot = new Vector3(0, 0, 7);
            RaceStagingBuilder.EnsureFolder("Assets/DungeonSovereign/Scenes/Lab");
            EditorSceneManager.SaveScene(scene, LineupScene);
            // reopen so the catalog reference resolves from disk, then build every body in edit mode and save again
            scene = EditorSceneManager.OpenScene(LineupScene);
            foreach (var ci in UnityEngine.Object.FindObjectsByType<CharacterInstance>()) ci.Rebuild();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(sc => sc.path == LineupScene)) { scenes.Add(new EditorBuildSettingsScene(LineupScene, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
            return $"lineup: {LineupScene} characters={count}";
        }

        static void Label(Transform parent, string text, Vector3 localPos, float size, bool left)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.position = parent.position + localPos;
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = size * 0.1f; tm.fontSize = 64;
            tm.anchor = left ? TextAnchor.MiddleRight : TextAnchor.UpperCenter;
            tm.alignment = TextAlignment.Center; tm.color = new Color(0.95f, 0.92f, 0.85f);
        }

        public static string BuildCatalog()
        {
            var cat = RaceStagingBuilder.LoadOrCreate<CharacterCatalog>(CatalogPath);
            T[] All<T>() where T : UnityEngine.Object =>
                AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/DungeonSovereign/Data" })
                             .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(a => a != null).OrderBy(a => a.name).ToArray();
            cat.races = All<RaceBaseDefinition>();
            cat.bodies = All<BodyVariantDefinition>();
            cat.parts = All<AppearancePartDefinition>();
            cat.equipment = All<EquipmentDefinition>();
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            return $"catalog: races={cat.races.Length} bodies={cat.bodies.Length} parts={cat.parts.Length} items={cat.equipment.Length}";
        }

        // ------------------------------------------------------------------ lab scene

        public static string BuildLab()
        {
            RaceStagingBuilder.EnsureFolder("Assets/DungeonSovereign/Scenes/Lab");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.GetComponent<Renderer>().sharedMaterial = RaceStagingBuilder.StageMaterial("M_Lab_Ground", new Color(0.36f, 0.35f, 0.34f), 0.15f);
            var grid = RaceStagingBuilder.StageMaterial("M_Lab_Marker", new Color(0.55f, 0.48f, 0.32f), 0.2f);
            for (int i = -5; i <= 5; i++)
            {
                if (i == 0) continue;
                var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                m.name = $"Marker_{i}"; UnityEngine.Object.DestroyImmediate(m.GetComponent<Collider>());
                m.transform.position = new Vector3(i * 4f, 0.01f, 0f); m.transform.localScale = new Vector3(0.06f, 0.02f, 60f);
                m.GetComponent<Renderer>().sharedMaterial = grid;
            }
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "ScalePole_2m"; UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.position = new Vector3(-1.6f, 1f, 0.6f); pole.transform.localScale = new Vector3(0.05f, 1f, 0.05f);
            pole.GetComponent<Renderer>().sharedMaterial = grid;

            var key = new GameObject("Light_Key").AddComponent<Light>();
            key.type = LightType.Directional; key.shadows = LightShadows.Soft; key.shadowStrength = 0.8f;
            var fill = new GameObject("Light_Rim").AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.35f; fill.color = new Color(0.85f, 0.9f, 1f); fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(25f, 150f, 0f);

            var volume = new GameObject("Volume_Global").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RaceStagingBuilder.StageRoot + "VP_U01_Staging.asset");

            var heroGo = new GameObject("Hero");
            var hero = heroGo.AddComponent<CharacterInstance>();
            hero.catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogPath);
            var first = hero.catalog.bodies.FirstOrDefault(b => b.bodyVariantId == "body.orc.male") ?? hero.catalog.bodies.FirstOrDefault();
            hero.appearance = new CharacterAppearance { raceId = first?.race?.raceId ?? "", bodyVariantId = first?.bodyVariantId ?? "" };
            heroGo.transform.rotation = Quaternion.identity;               // model front is +Z; camera starts on +Z (yaw 180)

            var cam = RaceStagingBuilder.MakeCamera("CAM_Gameplay", new Vector3(0, 3, -6), new Vector3(0, 1, 0), 34f, true);
            cam.farClipPlane = 400f;
            var ctrl = cam.gameObject.AddComponent<StrategyCameraController>();
            ctrl.pivot = Vector3.zero; ctrl.yaw = 180f; ctrl.pitch = 14f; ctrl.distance = 4.2f;
            ctrl.groundMask = ~0;

            var lab = new GameObject("CharacterLab").AddComponent<CharacterLab>();
            lab.hero = hero; lab.cameraController = ctrl; lab.keyLight = key;
            lab.lighting = new[]
            {
                new LightingPreset { name = "Ocena", keyEuler = new Vector3(38, -32, 0), keyColor = new Color(1f, 0.97f, 0.92f), keyIntensity = 2.0f,
                                     ambientSky = new Color(0.56f, 0.56f, 0.58f), ambientEquator = new Color(0.46f, 0.44f, 0.42f), ambientGround = new Color(0.24f, 0.22f, 0.20f) },
                new LightingPreset { name = "Dzień", keyEuler = new Vector3(55, -40, 0), keyColor = new Color(1f, 0.93f, 0.8f), keyIntensity = 2.6f,
                                     ambientSky = new Color(0.55f, 0.65f, 0.8f), ambientEquator = new Color(0.5f, 0.5f, 0.48f), ambientGround = new Color(0.3f, 0.27f, 0.22f) },
                new LightingPreset { name = "Loch", keyEuler = new Vector3(18, 60, 0), keyColor = new Color(1f, 0.6f, 0.3f), keyIntensity = 1.6f,
                                     ambientSky = new Color(0.12f, 0.14f, 0.2f), ambientEquator = new Color(0.1f, 0.1f, 0.12f), ambientGround = new Color(0.05f, 0.05f, 0.06f) },
                new LightingPreset { name = "Kontra", keyEuler = new Vector3(20, 160, 0), keyColor = new Color(0.8f, 0.9f, 1f), keyIntensity = 2.4f,
                                     ambientSky = new Color(0.3f, 0.3f, 0.34f), ambientEquator = new Color(0.22f, 0.21f, 0.2f), ambientGround = new Color(0.1f, 0.1f, 0.1f) },
            };
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var p0 = lab.lighting[0];
            key.transform.rotation = Quaternion.Euler(p0.keyEuler); key.color = p0.keyColor; key.intensity = p0.keyIntensity;
            RenderSettings.ambientSkyColor = p0.ambientSky; RenderSettings.ambientEquatorColor = p0.ambientEquator; RenderSettings.ambientGroundColor = p0.ambientGround;

            EditorSceneManager.SaveScene(scene, LabScene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == LabScene)) { scenes.Add(new EditorBuildSettingsScene(LabScene, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
            return $"lab: {LabScene} hero={hero.appearance.bodyVariantId}";
        }
    }
}

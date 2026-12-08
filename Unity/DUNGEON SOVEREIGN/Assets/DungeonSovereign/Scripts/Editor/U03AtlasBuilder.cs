using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Lab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U03 · final Race Lab / Character Atlas: all 12 races x 2 sexes in one scene, the best produced version of each
    /// base (U03F F2 if it exists, otherwise U03), an explicit marker where a base is missing, a height ruler,
    /// identical light, unlimited zoom. Matrix status per base comes from Assets/DungeonSovereign/Data/u03_atlas_status.json.
    /// No base is marked as owner approved.
    /// </summary>
    public static class U03AtlasBuilder
    {
        public const string Scene = "Assets/DungeonSovereign/Scenes/Lab/U03_CharacterAtlas.unity";
        public const string StatusJson = "Assets/DungeonSovereign/Data/u03_atlas_status.json";
        public static readonly (string race, string pl)[] Races =
        {
            ("Human", "Człowiek"), ("Orc", "Ork"), ("Undead", "Nieumarły"), ("Troll", "Troll"), ("Dwarf", "Krasnolud"), ("HighElf", "Wysoki elf"),
            ("DarkElf", "Mroczny elf"), ("Goblin", "Goblin"), ("Gnome", "Gnom"), ("Minotaur", "Bykolud (tauren)"), ("Werewolf", "Wilkołak"), ("Ogre", "Ogr"),
        };

        [System.Serializable] sealed class StatusRow { public string key, readiness, note; }
        [System.Serializable] sealed class StatusFile { public StatusRow[] rows = new StatusRow[0]; }

        [MenuItem("Dungeon Sovereign/U03/Build Character Atlas")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build(bool rebuildFinal = true)
        {
            if (rebuildFinal) U03RaceLabBuilder.BuildFinal();            // U03F prefabs (+ modules), U03F comparison scene
            var status = File.Exists(StatusJson) ? JsonUtility.FromJson<StatusFile>(File.ReadAllText(StatusJson)).rows.ToDictionary(r => r.key) : new Dictionary<string, StatusRow>();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageFromAnimLab();
            var entries = new List<RaceLabEntry>();
            var slots = new List<(string key, string pl, U03RaceLabBuilder.BaseInfo info, GameObject prefab, string gen, string folder)>();
            foreach (var (race, pl) in Races)
                foreach (var (sex, spl) in new[] { ("Male", "mężczyzna"), ("Female", "kobieta") })
                {
                    string key = race + sex;
                    string gen = null, folder = null;
                    GameObject prefab = null;
                    foreach (var g in new[] { U03RaceLabBuilder.U03F, U03RaceLabBuilder.U03 })
                    {
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(g.prefabRoot + $"PF_{g.tag}_{key}.prefab");
                        if (prefab != null) { gen = g.tag; folder = g.art + key + "/"; break; }
                    }
                    U03RaceLabBuilder.BaseInfo info = null;
                    if (folder != null && File.Exists(folder + "u03_base.json")) info = JsonUtility.FromJson<U03RaceLabBuilder.BaseInfo>(File.ReadAllText(folder + "u03_base.json"));
                    slots.Add((key, $"{pl} · {spl}", info, prefab, gen, folder));
                }
            var widths = slots.Select(s => Mathf.Max(1.5f, (s.info?.height ?? 2f) * 0.75f)).ToList();
            float total = widths.Sum(), x = -total / 2f;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                var pos = new Vector3(x + widths[i] / 2f, 0f, 0f);
                x += widths[i];
                status.TryGetValue(s.key, out var row);
                string readiness = row?.readiness ?? (s.prefab == null ? "BLOCKED" : "REVISE");
                if (s.prefab == null)
                {
                    var marker = Marker(s.key, pos);
                    Label(marker.transform, $"{s.pl}\nBRAK BAZY · {readiness}\n{row?.note ?? "brak referencji"}", new Vector3(0, 0.02f, 0.9f));
                    entries.Add(new RaceLabEntry { key = s.key, displayPl = s.pl + " (BRAK)", status = readiness, instance = marker, height = 2f });
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(s.prefab);
                go.transform.position = pos;
                var tones = new List<Material>();
                var m0 = AssetDatabase.LoadAssetAtPath<Material>(s.folder + $"M_{s.key}.mat");
                if (m0 != null) tones.Add(m0);
                for (int t = 0; ; t++)
                {
                    var mt = AssetDatabase.LoadAssetAtPath<Material>(s.folder + $"M_{s.key}_Tone{t}.mat");
                    if (mt == null) break;
                    tones.Add(mt);
                }
                string src = s.gen == "U03F" ? "U03F F2" : "U03";
                Label(go.transform, $"{s.pl}\n{readiness} · {src}\n{s.info?.height:0.00} m", new Vector3(0, 0.02f, 0.9f));
                entries.Add(new RaceLabEntry
                {
                    key = s.key, displayPl = $"{s.pl} [{src}]", status = readiness, instance = go, height = s.info?.height ?? 2f,
                    animator = go.GetComponentInChildren<Animator>(), body = go.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name.StartsWith("SK_")),
                    tones = tones.ToArray(), toneNames = new[] { "Generator" }.Concat(s.info?.toneNames ?? new string[0]).Take(tones.Count).ToArray(),
                });
            }
            Ruler(-total / 2f - 1.2f);
            Ruler(total / 2f + 1.2f);
            var cam = RaceStagingBuilder.MakeCamera("CAM_Atlas", new Vector3(0, 3, 30), new Vector3(0, 1, 0), 34f, true);
            cam.farClipPlane = 600f; cam.nearClipPlane = 0.02f;
            var ctrl = cam.gameObject.AddComponent<StrategyCameraController>();
            ctrl.pivot = Vector3.zero; ctrl.yaw = 180f; ctrl.pitch = 12f; ctrl.distance = total * 0.75f;
            ctrl.minDistance = 0.25f; ctrl.minPitch = -10f; ctrl.maxDistance = 200f; ctrl.groundClearance = 0.02f;   // no artificial zoom limit
            var lab = new GameObject("RaceLab").AddComponent<RaceLab>();
            lab.entries = entries.ToArray(); lab.cameraController = ctrl;
            lab.title = "CHARACTER ATLAS · U03 (24 bazy, narzędzie oceny, nic nie jest zatwierdzone)";
            EditorSceneManager.SaveScene(scene, Scene);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(e => e.path == Scene)) { list.Add(new EditorBuildSettingsScene(Scene, true)); EditorBuildSettings.scenes = list.ToArray(); }
            return $"atlas: {Scene} slots={slots.Count} present={slots.Count(s => s.prefab != null)} missing=[{string.Join(", ", slots.Where(s => s.prefab == null).Select(s => s.key))}] " +
                   $"u03f=[{string.Join(", ", slots.Where(s => s.gen == "U03F").Select(s => s.key))}]";
        }

        static void StageFromAnimLab()
        {
            var m = typeof(U03FAnimLabBuilder).GetMethod("Stage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            m.Invoke(null, null);
            var ground = GameObject.Find("Ground");
            ground.transform.localScale = new Vector3(8f, 1f, 2f);
        }

        static GameObject Marker(string key, Vector3 pos)
        {
            var root = new GameObject($"MISSING_{key}");
            root.transform.position = pos;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Marker"; post.transform.SetParent(root.transform, false);
            post.transform.localScale = new Vector3(0.5f, 2.0f, 0.08f); post.transform.localPosition = new Vector3(0, 1.0f, 0);
            post.GetComponent<Renderer>().sharedMaterial = RaceStagingBuilder.StageMaterial("M_Atlas_Missing", new Color(0.55f, 0.18f, 0.16f), 0.1f);
            Object.DestroyImmediate(post.GetComponent<Collider>());
            return root;
        }

        static void Ruler(float x)
        {
            var root = new GameObject("HeightRuler");
            root.transform.position = new Vector3(x, 0, 0);
            var mat = RaceStagingBuilder.StageMaterial("M_Atlas_Ruler", new Color(0.85f, 0.82f, 0.74f), 0.1f);
            for (int m = 0; m <= 3; m++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = new Vector3(0, m, 0); bar.transform.localScale = new Vector3(0.5f, 0.015f, 0.015f);
                bar.GetComponent<Renderer>().sharedMaterial = mat; Object.DestroyImmediate(bar.GetComponent<Collider>());
                var t = new GameObject($"{m} m").AddComponent<TextMesh>();
                t.transform.SetParent(root.transform, false); t.transform.localPosition = new Vector3(0, m + 0.04f, 0); t.transform.rotation = Quaternion.Euler(0, 180, 0);
                t.text = $"{m} m"; t.characterSize = 0.03f; t.fontSize = 64; t.anchor = TextAnchor.LowerCenter; t.color = new Color(0.95f, 0.92f, 0.85f);
            }
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0, 1.5f, 0); pole.transform.localScale = new Vector3(0.02f, 3f, 0.02f);
            pole.GetComponent<Renderer>().sharedMaterial = mat; Object.DestroyImmediate(pole.GetComponent<Collider>());
        }

        static void Label(Transform parent, string text, Vector3 localPos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.position = parent.position + localPos;
            go.transform.rotation = Quaternion.Euler(90, 180, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = 0.02f; tm.fontSize = 64;
            tm.anchor = TextAnchor.UpperCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.95f, 0.92f, 0.85f);
        }
    }
}

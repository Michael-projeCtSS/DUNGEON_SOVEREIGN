using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace DungeonSovereign.Dev
{
    /// <summary>
    /// Scaling benchmark: spawns N copies of an animated character prefab in a grid, waits for warm-up, samples
    /// frame times and render/memory counters, then moves to the next count. Results are written as JSON.
    /// Works in the Editor (Play Mode) and in a Player build; the JSON records which one ran.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        public GameObject unitPrefab;
        public int[] counts = { 1, 20, 50, 100, 200 };
        public float spacing = 2.6f;
        public int warmupFrames = 90;
        public int sampleFrames = 300;
        public string[] animatorStates = { "Locomotion" };
        public string outputPath = "";
        public bool runOnStart;
        public bool quitWhenDone;

        public bool Done { get; private set; }
        public string ResultJson { get; private set; } = "";

        void Start()
        {
            if (runOnStart) StartCoroutine(Run());
        }

        public void Begin() => StartCoroutine(Run());

        static long Last(ProfilerRecorder r) => r.Valid ? r.LastValue : -1;

        public IEnumerator Run()
        {
            Done = false;
            var rows = new List<string>();
            var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var used = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            var system = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            var gfx = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            try
            {
                foreach (int count in counts)
                {
                    var spawned = Spawn(count);
                    for (int i = 0; i < warmupFrames; i++) yield return null;
                    var frames = new float[sampleFrames];
                    long triMax = 0, drawMax = 0, batchMax = 0, passMax = 0;
                    for (int i = 0; i < sampleFrames; i++)
                    {
                        yield return null;
                        frames[i] = Time.unscaledDeltaTime * 1000f;
                        triMax = Math.Max(triMax, Last(tris));
                        drawMax = Math.Max(drawMax, Last(draws));
                        batchMax = Math.Max(batchMax, Last(batches));
                        passMax = Math.Max(passMax, Last(setPass));
                    }
                    Array.Sort(frames);
                    float mean = 0f;
                    foreach (var f in frames) mean += f;
                    mean /= frames.Length;
                    var ci = System.Globalization.CultureInfo.InvariantCulture;
                    rows.Add(string.Format(ci,
                        "{{\"units\":{0},\"fps_mean\":{1:F1},\"frametime_ms_mean\":{2:F2},\"frametime_ms_p50\":{3:F2},\"frametime_ms_p95\":{4:F2},\"frametime_ms_max\":{5:F2},\"triangles\":{6},\"draw_calls\":{7},\"batches\":{8},\"setpass\":{9},\"total_used_mb\":{10:F0},\"system_used_mb\":{11:F0},\"gfx_used_mb\":{12:F0}}}",
                        count, 1000f / mean, mean, frames[frames.Length / 2], frames[(int)(frames.Length * 0.95f)],
                        frames[frames.Length - 1], triMax, drawMax, batchMax, passMax,
                        Last(used) / 1048576.0, Last(system) / 1048576.0, Last(gfx) / 1048576.0));
                    foreach (var s in spawned) Destroy(s);
                    yield return null;
                }
            }
            finally
            {
                tris.Dispose(); draws.Dispose(); batches.Dispose(); setPass.Dispose();
                used.Dispose(); system.Dispose(); gfx.Dispose();
            }
            var sb = new StringBuilder();
            sb.Append("{\"runtime\":\"").Append(Application.isEditor ? "editor" : "player").Append("\",");
            sb.Append("\"unity\":\"").Append(Application.unityVersion).Append("\",");
            sb.Append("\"gpu\":\"").Append(SystemInfo.graphicsDeviceName.Replace("\"", "'")).Append("\",");
            sb.Append("\"vram_total_mb\":").Append(SystemInfo.graphicsMemorySize).Append(',');
            sb.Append("\"screen\":\"").Append(Screen.width).Append('x').Append(Screen.height).Append("\",");
            sb.Append("\"vsync\":").Append(QualitySettings.vSyncCount).Append(',');
            sb.Append("\"rows\":[").Append(string.Join(",", rows)).Append("]}");
            ResultJson = sb.ToString();
            if (!string.IsNullOrEmpty(outputPath)) File.WriteAllText(outputPath, ResultJson);
            Done = true;
            if (quitWhenDone && !Application.isEditor) Application.Quit();
        }

        List<GameObject> Spawn(int count)
        {
            var list = new List<GameObject>(count);
            int side = Mathf.CeilToInt(Mathf.Sqrt(count));
            var rng = new Characters.DeterministicRandom((ulong)count * 7919UL);
            for (int i = 0; i < count; i++)
            {
                var pos = transform.position + new Vector3((i % side - (side - 1) * 0.5f) * spacing, 0f,
                                                           (i / side - (side - 1) * 0.5f) * spacing);
                var go = Instantiate(unitPrefab, pos, Quaternion.Euler(0f, rng.Range(360), 0f));
                var hero = go.GetComponent<Characters.CharacterInstance>();
                if (hero != null) { hero.buildOnStart = false; hero.Rebuild(); }
                var animator = go.GetComponentInChildren<Animator>();
                if (animator != null && animatorStates.Length > 0)
                {
                    animator.Play(animatorStates[rng.Range(animatorStates.Length)], 0, rng.Value());
                    animator.SetFloat("Speed", rng.Value() * 4.5f);
                }
                list.Add(go);
            }
            return list;
        }
    }
}

#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DungeonSovereign.UI.Portraits;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace DungeonSovereign.Tests.PlayMode
{
    // Stage under Tests/PlayMode for a dedicated graphics-enabled Editor run.
    public sealed class PerfPortraitFrames
    {
        [UnityTest, Explicit("Isolated URP benchmark")]
        public IEnumerator MeasurePortraitFrames()
        {
            Assert.IsFalse(PortraitStudio.Exists);
            Assert.AreEqual(8, PortraitStudio.renderBudget);
            var bodies = new[] { "HighElf", "OrcFemale", "OrcMale", "Troll" };
            var path = Path.Combine(Application.temporaryCachePath, "portrait_frames.csv");
            Debug.Log("Portrait samples " + path + " / " + Application.unityVersion + " / " +
                SystemInfo.graphicsDeviceName + " / vSync " + QualitySettings.vSyncCount +
                " / target " + Application.targetFrameRate);
            using var output = new StreamWriter(path, false);
            output.WriteLine("count,frame,ms,scheduled,rendered,mask,msaa4");
            foreach (int count in new[] { 5, 20, 40 })
            {
                var studio = PortraitStudio.Instance;
                var actors = new List<GameObject>();
                var handles = new List<PortraitHandle>();
                var targets = new Dictionary<RenderTexture, ulong>();
                var rows = new (double ms, int scheduled, int rendered, ulong mask)[600];
                int rendered = 0, full = 0;
                ulong mask = 0;
                void Observe(ScriptableRenderContext context, Camera camera)
                {
                    if (camera.targetTexture && targets.TryGetValue(camera.targetTexture, out var bit))
                    {
                        mask |= bit;
                        rendered++;
                    }
                }
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                            $"Assets/DungeonSovereign/Prefabs/Characters/Bodies/PF_Body_{bodies[i % bodies.Length]}.prefab");
                        Assert.IsNotNull(prefab);
                        var actor = Object.Instantiate(prefab);
                        actors.Add(actor);
                        Assert.IsNotNull(actor.GetComponentInChildren<Renderer>());
                        var handle = studio.Acquire(actor.transform, 256);
                        handles.Add(handle);
                        handle.Priority = i == 0 ? PortraitPriority.High : PortraitPriority.Normal;
                        Assert.IsTrue(handle.Texture.IsCreated());
                        targets.Add(handle.Texture, 1UL << i);
                        if (handle.Texture.antiAliasing == 4) full++;
                        actor.SetActive(false);
                    }
                    RenderPipelineManager.endCameraRendering += Observe;
                    for (int i = 0; i < 120; i++) yield return null;
                    for (int i = 0; i < rows.Length; i++)
                    {
                        rendered = 0;
                        mask = 0;
                        double start = Time.realtimeSinceStartupAsDouble;
                        yield return null;
                        rows[i] = ((Time.realtimeSinceStartupAsDouble - start) * 1000,
                            studio.RenderingCount, rendered, mask);
                    }
                    for (int i = 0; i < rows.Length; i++)
                    {
                        var r = rows[i];
                        output.WriteLine(string.Format(CultureInfo.InvariantCulture,
                            "{0},{1},{2:R},{3},{4},{5},{6}", count, i, r.ms, r.scheduled, r.rendered, r.mask, full));
                    }
                    output.Flush();
                }
                finally
                {
                    RenderPipelineManager.endCameraRendering -= Observe;
                    foreach (var h in handles) studio.Release(h);
                    foreach (var actor in actors) Object.Destroy(actor);
                    Object.Destroy(studio.gameObject);
                }
                yield return null;
            }
        }
    }
}
#endif

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DungeonSovereign.Cameras
{
    public enum AaMode { Off, FXAA, SMAA, MSAA4, TAA }

    /// <summary>
    /// CP029: the game's graphics profile — anti-aliasing and render scale for the gameplay camera, applied at runtime.
    /// The shared URP asset is only changed while the game runs; in the editor the original values are restored when
    /// this component goes away, so project defaults (shared with the character factory) never change on disk.
    /// Default from the CP029 comparison (1080p and 1440p, same camera): SMAA High at render scale 1.5 (supersampling) —
    /// the smoothest thin-geometry edges at full sharpness; TAA was the softest and kept jitter shimmer, MSAA only
    /// smooths geometry edges, 1.25 blurred through the non-integer downsample.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class GraphicsProfile : MonoBehaviour
    {
        public AaMode aa = AaMode.SMAA;
        [Range(0.5f, 2f)] public float renderScale = 1.5f;
        [Tooltip("TAA only: contrast adaptive sharpening 0–1.")]
        [Range(0f, 1f)] public float taaSharpening = 0.35f;
        public bool applyOnStart = true;

        static bool saved; static float origScale; static int origMsaa;
        public static string Describe(AaMode m, float s) => $"{m} × {s:0.00}";
        public string Current => Describe(aa, renderScale);

        void Start() { if (applyOnStart) Apply(aa, renderScale); }

        public void Apply(AaMode mode, float scale)
        {
            aa = mode; renderScale = scale;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var cd = GetComponent<Camera>().GetUniversalAdditionalCameraData();
            if (urp)
            {
                if (!saved) { origScale = urp.renderScale; origMsaa = urp.msaaSampleCount; saved = true; }
                urp.msaaSampleCount = mode == AaMode.MSAA4 ? 4 : 1;          // TAA requires MSAA off
                urp.renderScale = scale;
            }
            cd.antialiasingQuality = AntialiasingQuality.High;
            cd.antialiasing = mode switch
            {
                AaMode.FXAA => AntialiasingMode.FastApproximateAntialiasing,
                AaMode.SMAA => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                AaMode.TAA => AntialiasingMode.TemporalAntiAliasing,
                _ => AntialiasingMode.None,
            };
            if (mode == AaMode.TAA)
            {
                ref var taa = ref cd.taaSettings;
                taa.quality = TemporalAAQuality.High;
                taa.contrastAdaptiveSharpening = taaSharpening;
            }
        }

        public static void RestoreShared()
        {
            if (!saved) return;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp) { urp.renderScale = origScale; urp.msaaSampleCount = origMsaa; }
            saved = false;
        }

        void OnDestroy() => RestoreShared();
        void OnApplicationQuit() => RestoreShared();
    }
}

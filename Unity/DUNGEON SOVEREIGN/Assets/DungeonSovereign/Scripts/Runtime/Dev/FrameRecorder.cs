using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DungeonSovereign.Dev
{
    /// <summary>
    /// Records a real Play Mode sequence as numbered PNG frames from one camera at a fixed capture frame rate
    /// (Time.captureFramerate), so animation time advances exactly 1/fps per frame regardless of render speed.
    /// The frames are joined into a video outside Unity (ffmpeg). Development tool, not gameplay.
    /// </summary>
    public sealed class FrameRecorder : MonoBehaviour
    {
        public bool Done { get; private set; }
        public int Written { get; private set; }

        public static FrameRecorder Begin(Camera camera, string directory, int frames, int fps = 30,
                                          int width = 1280, int height = 720, Action<int> onFrame = null)
        {
            var go = new GameObject("FrameRecorder");
            var r = go.AddComponent<FrameRecorder>();
            r.StartCoroutine(r.Run(new[] { camera }, directory, frames, fps, width, height, onFrame));
            return r;
        }

        /// <summary>Several cameras composited into one frame, each through its own normalised viewport (camera.rect).</summary>
        public static FrameRecorder Begin(Camera[] cameras, string directory, int frames, int fps = 30,
                                          int width = 1920, int height = 720, Action<int> onFrame = null)
        {
            var go = new GameObject("FrameRecorder");
            var r = go.AddComponent<FrameRecorder>();
            r.StartCoroutine(r.Run(cameras, directory, frames, fps, width, height, onFrame));
            return r;
        }

        /// <summary>The whole screen (Game view) including IMGUI overlays such as the combat HUD, as JPEG frames
        /// (long gameplay recordings). Stops early when <paramref name="stop"/> returns true.</summary>
        public static FrameRecorder BeginScreen(string directory, int frames, int fps = 30, Action<int> onFrame = null, Func<bool> stop = null)
        {
            var go = new GameObject("FrameRecorder");
            var r = go.AddComponent<FrameRecorder>();
            r.StartCoroutine(r.RunScreen(directory, frames, fps, onFrame, stop));
            return r;
        }

        IEnumerator RunScreen(string directory, int frames, int fps, Action<int> onFrame, Func<bool> stop)
        {
            Directory.CreateDirectory(directory);
            int previous = Time.captureFramerate;
            Time.captureFramerate = fps;
            try
            {
                for (int i = 0; i < frames && !(stop?.Invoke() ?? false); i++)
                {
                    onFrame?.Invoke(i);
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(directory, $"f_{i:D4}.jpg"), tex.EncodeToJPG(88));
                    Destroy(tex);
                    Written = i + 1;
                }
            }
            finally
            {
                Time.captureFramerate = previous;
                Done = true;
            }
            Destroy(gameObject);
        }

        IEnumerator Run(Camera[] cameras, string directory, int frames, int fps, int width, int height, Action<int> onFrame)
        {
            Directory.CreateDirectory(directory);
            int previous = Time.captureFramerate;
            Time.captureFramerate = fps;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                for (int i = 0; i < frames; i++)
                {
                    onFrame?.Invoke(i);
                    yield return new WaitForEndOfFrame();
                    foreach (var camera in cameras)
                    {
                        var old = camera.targetTexture;
                        camera.targetTexture = rt;
                        camera.Render();
                        camera.targetTexture = old;
                    }
                    var active = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply(false);
                    RenderTexture.active = active;
                    File.WriteAllBytes(Path.Combine(directory, $"f_{i:D4}.png"), tex.EncodeToPNG());
                    Written = i + 1;
                }
            }
            finally
            {
                Time.captureFramerate = previous;
                rt.Release();
                Destroy(rt);
                Destroy(tex);
                Done = true;
            }
            Destroy(gameObject);
        }
    }
}

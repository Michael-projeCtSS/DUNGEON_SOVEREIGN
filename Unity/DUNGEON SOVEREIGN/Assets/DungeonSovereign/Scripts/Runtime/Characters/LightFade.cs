using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// Fades the child lights of a one-shot effect to zero over duration (summon flash, impact).
    public sealed class LightFade : MonoBehaviour
    {
        public float duration = 1f;
        Light[] lights; float[] start; float t;

        void OnEnable()
        {
            lights = GetComponentsInChildren<Light>(); start = new float[lights.Length]; t = 0f;
            for (int i = 0; i < lights.Length; i++) start[i] = lights[i].intensity;
        }

        void Update()
        {
            t += Time.deltaTime; float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            for (int i = 0; i < lights.Length; i++) if (lights[i]) lights[i].intensity = start[i] * k * k;
        }
    }
}

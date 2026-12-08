using UnityEngine;

namespace DungeonSovereign.Dungeon
{
    /// <summary>Warm fire light: smooth noise on intensity and a slight position wobble; flame meshes pulse.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class TorchFlicker : MonoBehaviour
    {
        public float amount = 0.18f;
        public float speed = 7f;
        public Transform[] flames;
        Light lightSource;
        float baseIntensity, seed;
        Vector3 basePos;
        Vector3[] flameScale;

        void Awake()
        {
            lightSource = GetComponent<Light>();
            baseIntensity = lightSource.intensity;
            basePos = transform.localPosition;
            seed = Random.value * 100f;
            flameScale = new Vector3[flames?.Length ?? 0];
            for (int i = 0; i < flameScale.Length; i++) flameScale[i] = flames[i] != null ? flames[i].localScale : Vector3.one;
        }

        void Update()
        {
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) * 2f - 1f;
            lightSource.intensity = baseIntensity * (1f + n * amount);
            transform.localPosition = basePos + new Vector3(Mathf.PerlinNoise(seed, t) - 0.5f, 0f, Mathf.PerlinNoise(t, t) - 0.5f) * 0.04f;
            for (int i = 0; i < flameScale.Length; i++)
                if (flames[i] != null) flames[i].localScale = Vector3.Scale(flameScale[i], new Vector3(1f, 1f + n * 0.12f, 1f));
        }
    }
}

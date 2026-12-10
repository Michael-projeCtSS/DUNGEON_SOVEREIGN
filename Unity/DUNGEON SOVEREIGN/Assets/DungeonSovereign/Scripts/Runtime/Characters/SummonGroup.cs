using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Boss summon (U09 throne): units placed in the scene stay hidden until Summon(); then each one, after a stagger,
    /// gets a burst VFX at its feet and rises from below the floor to its placed position. Data only, no gameplay rules:
    /// the encounter (or the intro timeline) decides when to call it.
    /// </summary>
    public sealed class SummonGroup : MonoBehaviour
    {
        public List<GameObject> units = new();
        public GameObject burstVfx;              // instantiated at each unit's feet (prefab or scene template)
        public float stagger = 0.35f;
        public float riseDepth = 1.6f;           // metres below the floor at the start of the rise
        public float riseTime = 1.4f;
        public float vfxLifetime = 4f;

        public int Summoned { get; private set; }

        void Awake()
        {
            foreach (var u in units) if (u) u.SetActive(false);
        }

        public void Summon()
        {
            StopAllCoroutines();
            Summoned = 0;
            for (int i = 0; i < units.Count; i++) if (units[i]) StartCoroutine(Rise(units[i], i * stagger));
        }

        IEnumerator Rise(GameObject u, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            var t = u.transform; var end = t.position; var start = end - Vector3.up * riseDepth;
            if (burstVfx)
            {
                var fx = Instantiate(burstVfx, end, Quaternion.identity);
                fx.SetActive(true);
                Destroy(fx, vfxLifetime);
            }
            t.position = start; u.SetActive(true); Summoned++;
            for (float k = 0; k < 1f; k += Time.deltaTime / Mathf.Max(0.01f, riseTime))
            {
                t.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, k));
                yield return null;
            }
            t.position = end;
        }
    }
}

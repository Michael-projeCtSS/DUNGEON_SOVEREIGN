using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.Cameras
{
    /// <summary>
    /// CP027: keeps the fight readable under the 2.5D camera in monumental, roofed architecture. Every frame it hides
    /// (renders shadows only, so the light stays the same) the architecture that stands between the camera and the
    /// focus, the ceilings, vaults and upper floors above the focus, and any building mass the focus is inside of.
    /// Floors and everything below the focus' head stay visible. Works on any scene: give it the architecture roots.
    /// </summary>
    public sealed class OcclusionFader : MonoBehaviour
    {
        public Transform focus;
        public Transform[] roots;
        [Tooltip("Radius of the camera → focus corridor kept clear (metres).")]
        public float corridor = 3.5f;
        [Tooltip("Anything whose bottom is this far above the focus is a ceiling (metres).")]
        public float ceiling = 5.5f;
        [Tooltip("Ceilings within this horizontal distance of the focus are hidden (metres).")]
        public float ceilingRadius = 48f;
        [Tooltip("Walls and pillars this tall above the focus' feet are candidates (metres).")]
        public float wallHeight = 2.6f;
        public bool active = true;
        public int Hidden { get; private set; }

        struct Entry { public Renderer r; public ShadowCastingMode mode; public bool hidden; }
        readonly List<Entry> entries = new();

        public void Collect()
        {
            Restore();
            entries.Clear();
            if (roots == null) return;
            foreach (var root in roots)
            {
                if (!root) continue;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var s = r.bounds.size;
                    if (Mathf.Max(s.x, s.y, s.z) < 1.5f) continue;            // small props never hide the fight
                    entries.Add(new Entry { r = r, mode = r.shadowCastingMode });
                }
            }
        }

        void OnEnable() { if (entries.Count == 0) Collect(); }
        void OnDisable() => Restore();

        public void Restore()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.r && e.hidden) e.r.shadowCastingMode = e.mode;
                e.hidden = false; entries[i] = e;
            }
            Hidden = 0;
        }

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (!focus || !active) { if (Hidden > 0) Restore(); return; }
            Vector3 f = focus.position, cam = transform.position;
            var head = f + Vector3.up * 1.6f;
            var dir = cam - head; float len = dir.magnitude; dir /= Mathf.Max(len, 0.001f);
            var ray = new Ray(head + dir * 2.5f, dir);             // start on the camera side: walls behind the party stay
            len -= 2.5f;
            int hidden = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!e.r) continue;
                var b = e.r.bounds;
                bool hide = false;
                if (b.max.y > f.y + wallHeight)
                {
                    float dx = Mathf.Max(0, Mathf.Max(b.min.x - f.x, f.x - b.max.x)), dz = Mathf.Max(0, Mathf.Max(b.min.z - f.z, f.z - b.max.z));
                    if (b.min.y > f.y + ceiling) hide = dx * dx + dz * dz < ceilingRadius * ceilingRadius;    // vaults, roofs, galleries above
                    else if (b.Contains(head) && b.size.y > 6f) hide = true;                                     // building mass the party is inside of
                    else
                    {
                        b.Expand(corridor);
                        hide = b.IntersectRay(ray, out float d) && d < len;
                    }
                }
                if (hide != e.hidden)
                {
                    e.r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : e.mode;
                    e.hidden = hide; entries[i] = e;
                }
                if (hide) hidden++;
            }
            Hidden = hidden;
        }
    }
}
